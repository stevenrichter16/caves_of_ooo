using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexReservedCargoAudit
{
    const string VerifyRoot = "/Users/steven/coo-verification";
    const string Root = VerifyRoot + "/runs/ReservedCargo20261201";
    const string Original = VerifyRoot + "/runs/PickupTerms20261130/daily-start";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string BoxID = "33206", BuyerID = "33101", PorterID = "33122";
    static string Slot(string path) => Path.Combine(path, Game);
    static string Save(string path) => Path.Combine(Slot(path), "Quick.sav.gz");

    static EntityFactory Factory()
    {
        if (Application.dataPath != VerifyRoot + "/mac-82f5cc2df-20261127/Assets" || !Application.isBatchMode)
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    public static void BuildAndPrepare()
    {
        var factory = Factory();
        var state = SaveGameService.LoadState(Save(Original), factory);
        var zone = state.ZoneManager.ActiveZone;
        var box = Find(zone, BoxID);
        var order = Find(zone, BuyerID).GetPart<MerchantPickupPart>();
        var contents = box.GetPart<ContainerPart>();
        var cargo = contents.Contents.Single();
        if (state.TurnManager.TickCount != 10060 || zone.GetEntityPosition(state.Player) != (54, 8) ||
            zone.GetEntityPosition(box) != (34, 15) || order.Worker.ID != PorterID || order.ScheduleId == null ||
            LocalPorterReservationPart.Blocks(box) || cargo.BlueprintName != "FireMoss" || cargo.GetPart<StackerPart>()?.StackCount != 2)
            throw new InvalidOperationException("Expected the original two-moss, scheduled but unreserved Brinna save.");
        var spare = factory.CreateEntity("SalvagedTimber");
        if (!contents.AddItem(spare) || zone.GetEntityCell(box)?.ParentZone != zone)
            throw new InvalidOperationException("Cannot stage the single unrelated timber.");
        string prepared = Path.Combine(Root, "daily-moss-and-spare");
        Directory.CreateDirectory(Slot(prepared));
        File.Copy(Path.Combine(Slot(Original), "Quick.json"), Path.Combine(Slot(prepared), "Quick.json"));
        using (var file = File.Create(Save(prepared)))
        using (var stream = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Root, "fixture-ids.json"), JsonConvert.SerializeObject(new {
            cargo = cargo.ID, spare = spare.ID, initial = Snapshot(state, "prepared", cargo.ID, spare.ID)
        }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var fixture = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(Path.Combine(Root, "fixture-ids.json")));
        string cargo = (string)fixture["cargo"], spare = (string)fixture["spare"];
        var snapshots = new[] { Original }.Concat(Directory.GetDirectories(Root))
            .Where(path => File.Exists(Save(path))).Select(path =>
                Snapshot(SaveGameService.LoadState(Save(path), factory), Path.GetFileName(path), cargo, spare)).ToArray();
        File.WriteAllText(Path.Combine(Root, "native-outcomes.json"), JsonConvert.SerializeObject(snapshots, Formatting.Indented));
    }

    static Entity Find(Zone zone, string id) => zone.GetReadOnlyEntities().Single(entity => entity.ID == id);

    static object Snapshot(GameSessionState state, string label, string cargo, string spare)
    {
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        var buyer = Find(zone, BuyerID);
        var worker = Find(zone, PorterID);
        var box = Find(zone, BoxID);
        var order = buyer.GetPart<MerchantPickupPart>();
        var stored = box.GetPart<ContainerPart>().Contents;
        var observed = stored.Concat(actor.GetPart<InventoryPart>().Objects)
            .Concat(worker.GetPart<InventoryPart>().Objects).Concat(buyer.GetPart<InventoryPart>().Objects)
            .Where(item => item.ID == cargo || item.ID == spare).Select(item => new {
                item.ID, item.BlueprintName, quantity = item.GetPart<StackerPart>()?.StackCount ?? 1,
                owner = item.GetPart<PhysicsPart>().InInventory?.ID, reserved = LocalPorterReservationPart.Blocks(item)
            }).ToArray();
        return new { label, tick = state.TurnManager.TickCount, actor = actor.ID, zone = zone.ZoneID,
            position = zone.GetEntityPosition(actor).ToString(), hp = actor.GetStatValue("Hitpoints"),
            playerDrams = TradeSystem.GetDrams(actor), buyerDrams = TradeSystem.GetDrams(buyer), porterDrams = TradeSystem.GetDrams(worker),
            buyerAt = zone.GetEntityPosition(buyer).ToString(), porterAt = zone.GetEntityPosition(worker).ToString(),
            phase = order.Phase.ToString(), order.OrderID, order.ScheduleId, order.NextCollectionTick, order.Escrow, order.Price, order.Fare,
            order.Payout, order.LandingX, order.LandingY, boxReserved = LocalPorterReservationPart.Blocks(box), observed };
    }
}
