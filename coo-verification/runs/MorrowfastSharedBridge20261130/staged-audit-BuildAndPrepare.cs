using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexMorrowfastSharedAudit
{
    const string Work = "/Users/steven/coo-verification/runs/MorrowfastSharedBridge20261130";
    const string Game = "50e670c30b6d48feb82756df64bd1cbc";
    const string Input = "/Users/steven/coo-verification/runs/SecondBowlCampBox20261130/fixture";
    static string Slot(string label) => Path.Combine(Work, label, Game);
    static EntityFactory Factory()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        return factory;
    }

    public static void BuildAndPrepare()
    {
        Prepare();
        CodexCandidateBuild.Run();
    }

    public static void Prepare()
    {
        var factory = Factory();
        var source = Path.Combine(Input, Game);
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var carried = pack.Objects.Where(e => e.BlueprintName == "Hearthbulb").ToArray();
        var fixtureBulb = carried.Length == 0 ? factory.CreateEntity("Hearthbulb") : null;
        if (fixtureBulb != null && !pack.AddObject(fixtureBulb))
            throw new InvalidOperationException("The sample bulb does not fit.");
        if (!pack.Objects.Any(e => e.ID == "71588" && e.BlueprintName == "LakePerch"))
            throw new InvalidOperationException("The original catch is missing.");
        var solid = factory.CreateEntity("TepuiStone");
        solid.GetPart<PhysicsPart>().Solid = true;
        solid.GetPart<RenderPart>().DisplayName = "fallen slab";
        if (!zone.AddEntity(solid, 24, 13)) throw new InvalidOperationException("The north deck is not available.");
        var slot = Slot("matched-start");
        Directory.CreateDirectory(slot);
        File.Copy(Path.Combine(source, "Quick.json"), Path.Combine(slot, "Quick.json"));
        using (var file = File.Create(Path.Combine(slot, "Quick.sav.gz")))
        using (var compressed = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(compressed));
        File.WriteAllText(Path.Combine(Work, "fixture-note.json"), JsonConvert.SerializeObject(new {
            source, tick = state.TurnManager.TickCount, suppliedBulb = fixtureBulb?.ID,
            bulb = pack.Objects.First(e => e.BlueprintName == "Hearthbulb").ID,
            existingBulbs = carried.Select(e => e.ID).ToArray(), northLaneBlocker = solid.ID,
            at = zone.GetEntityPosition(state.Player).ToString()
        }, Formatting.Indented));

        const string vergeSave = "/Users/steven/coo-verification/runs/TradeLoadingVerge20261130/agreement/c6079358f8fc4e4d83fd8416612932e3/Quick.sav.gz";
        var cinder = SaveGameService.LoadState(vergeSave, factory).ZoneManager.ActiveZone;
        var brinna = cinder.GetReadOnlyEntities().Single(e => e.ID == "33101");
        var order = brinna.GetPart<MerchantPickupPart>();
        var route = typeof(LocalPorterPart).GetMethod("RouteToCell", BindingFlags.Static | BindingFlags.NonPublic);
        var empty = (List<Cell>)route.Invoke(null, new object[] { order.Worker, cinder.GetEntityCell(order.ScheduleBox), cinder, null, null, 32 });
        var loaded = (List<Cell>)route.Invoke(null, new object[] { order.Worker, cinder.GetEntityCell(brinna), cinder, null, empty.Last(), 64 });
        File.WriteAllText(Path.Combine(Work, "cinder-quote-distances.json"), JsonConvert.SerializeObject(new {
            empty = empty.Count, loaded = loaded.Count, total = empty.Count + loaded.Count
        }, Formatting.Indented));
    }

    public static void Verify()
    {
        var factory = Factory();
        var states = Directory.GetDirectories(Work)
            .Select(d => Path.GetFileName(d))
            .Where(label => File.Exists(Path.Combine(Slot(label), "Quick.sav.gz")))
            .OrderBy(label => label)
            .Select(label => {
                var state = SaveGameService.LoadState(Path.Combine(Slot(label), "Quick.sav.gz"), factory);
                var zone = state.ZoneManager.ActiveZone;
                var player = state.Player;
                var buyer = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
                var fishOrder = buyer.GetPart<MerchantPickupPart>();
                var mira = fishOrder.Worker;
                var counter = zone.GetReadOnlyEntities().Single(e => e.ID == WestBankProduceOrderPart.PostID);
                var bulbOrder = counter.GetPart<WestBankProduceOrderPart>();
                var box = zone.GetReadOnlyEntities().Concat(player.GetPart<InventoryPart>().Objects)
                    .Single(e => e.ID == "71590");
                object Custody(string blueprint, string id = null)
                {
                    var owners = new[] { player, buyer, mira, counter, fishOrder.LoadingPost };
                    return owners.SelectMany(owner => owner.GetPart<InventoryPart>().Objects
                        .Select(item => (owner, item)))
                        .Concat(box.GetPart<ContainerPart>().Contents.Select(item => (owner: box, item)))
                        .Where(pair => pair.item.BlueprintName == blueprint && (id == null || pair.item.ID == id))
                        .Select(pair => new { pair.item.ID, owner = pair.owner.ID,
                            actualOwner = pair.item.GetPart<PhysicsPart>().InInventory?.ID,
                            count = pair.item.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray();
                }
                return new { label, tick = state.TurnManager.TickCount, at = zone.GetEntityPosition(player).ToString(),
                    worker = mira.ID, workerAt = zone.GetEntityPosition(mira).ToString(),
                    player = player.ID, buyer = buyer.ID, buyerAt = zone.GetEntityPosition(buyer).ToString(),
                    counter = counter.ID, counterAt = zone.GetEntityPosition(counter).ToString(),
                    workerPurse = TradeSystem.GetDrams(mira), purse = TradeSystem.GetDrams(player), buyerPurse = TradeSystem.GetDrams(buyer),
                    playerHP = player.GetStatValue("Hitpoints"), workerHP = mira.GetStatValue("Hitpoints"),
                    phase = fishOrder.Phase.ToString(), fishOrder.Note, fishOrder.OrderID, fishOrder.Escrow, fishOrder.Fare,
                    fishOrder.Price, fishOrder.Payout, fishOrder.BoxX, fishOrder.BoxY, fishOrder.LandingX, fishOrder.LandingY,
                    boxAt = zone.GetEntityPosition(box).ToString(), boxPortable = player.GetPart<InventoryPart>().Objects.Contains(box),
                    bulbOrder.Budget, bulbOrder.CourierAttempt, pending = bulbOrder.PendingCrop?.ID, received = bulbOrder.ReceivedCrop?.ID,
                    fish = Custody("LakePerch", "71588"), bulbs = Custody("Hearthbulb"), food = Custody("RoastedLakePerch"),
                    north = zone.GetCell(24,13).Objects.Where(e => e.GetPart<RenderPart>()?.DisplayName == "fallen slab").Select(e => e.ID).ToArray()
                };
            }).ToArray();
        File.WriteAllText(Path.Combine(Work, "trade-graph.json"), JsonConvert.SerializeObject(states, Formatting.Indented));
    }
}
