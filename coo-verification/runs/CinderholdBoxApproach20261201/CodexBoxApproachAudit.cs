using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class CodexBoxApproachAudit
{
    const string Project = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
    const string Run = "/Users/steven/coo-verification/runs/CinderholdBoxApproach20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Source = "/Users/steven/coo-verification/runs/TradeLoadingVerge20261130/installed/" + Game;
    static readonly (int x, int y)[] Adjacent = { (0, -1), (1, 0), (0, 1), (-1, 0), (1,-1), (1,1), (-1,1), (-1,-1) };
    static readonly MethodInfo Search = typeof(LocalPorterPart).GetMethod("FindRoute", BindingFlags.Static | BindingFlags.NonPublic);

    static EntityFactory Factory()
    {
        Require(Application.isBatchMode && Application.dataPath == Project, "Use the isolated editor");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }

    static void Require(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    static Entity Exact(Zone zone, string id) => zone.GetReadOnlyEntities().Single(entity => entity.ID == id);
    static List<Cell> Find(Entity worker, Zone zone, Cell destination, Cell from = null,
        int limit = 32, Func<Cell, bool> usable = null)
        => (List<Cell>)Search.Invoke(null, new object[] {worker, destination, zone, from, limit, false, usable, null});
    static int[] At(Cell cell) => new[] {cell.X, cell.Y};
    static void Save(GameSessionState state)
    {
        var fixture = Path.Combine(Run, "fixture", Game);
        Directory.CreateDirectory(fixture);
        File.Copy(Path.Combine(Source,"Quick.json"), Path.Combine(fixture,"Quick.json"));
        using (var file = File.Create(Path.Combine(fixture,"Quick.sav.gz")))
        using (var compressed = new GZipStream(file,CompressionMode.Compress)) state.Save(new SaveWriter(compressed));
        foreach (var name in new[] {"Quick.json", "Quick.sav.gz"})
            File.Copy(Path.Combine(fixture,name), Path.Combine(fixture,name+".bak"));
    }

    public static void Survey()
    {
        var state = SaveGameService.LoadState(Path.Combine(Source,"Quick.sav.gz"),Factory());
        var map = state.ZoneManager.ActiveZone;
        var buyer = Exact(map, "33101");
        var worker = Exact(map, "33122");
        var box = Exact(map, "33206");
        var product = box.GetPart<ContainerPart>().Contents.Single(e => e.BlueprintName == "FireMoss");
        var order = buyer.GetPart<MerchantPickupPart>();
        var seller = state.Player;
        var originalBuyer = map.GetEntityCell(buyer);
        var originalSeller = map.GetEntityCell(seller);
        var source = map.GetEntityCell(box);
        var workerCell = map.GetEntityCell(worker);
        Require(source.X == 34 && source.Y == 15 && order.Worker == worker && HeldFixtureActions.IsPlayerHeld(box), "Wrong earned box or buyer");
        Require(order.Phase is MerchantPickupPhase.Ready or MerchantPickupPhase.Delivered && order.Payout == 0, "Existing shipment would compete");
        var cells = Enumerable.Range(3, Zone.Width-6).SelectMany(x => Enumerable.Range(3,Zone.Height-6).Select(y => map.GetCell(x,y)))
            .Where(c => c != null && map.CanPlaceFootprint(buyer,c.X,c.Y) && c.Occupants.All(e => !e.HasTag("Creature")))
            .OrderBy(c => Math.Min(Math.Abs(c.X-19)+Math.Abs(c.Y-19), Math.Abs(c.X-55)+Math.Abs(c.Y-7)))
            .Prepend(originalBuyer).ToArray();
        foreach (var counter in cells)
        {
            if (counter != originalBuyer && !map.MoveEntity(buyer,counter.X,counter.Y)) continue;
            var bystander = Adjacent.Select(d => map.GetCell(counter.X+d.x,counter.Y+d.y))
                .FirstOrDefault(c => c != null && map.CanPlaceFootprint(seller,c.X,c.Y)
                    && c != source && c != workerCell && c.Occupants.All(e => !e.HasTag("Creature") || e == seller));
            if (bystander == null || !map.MoveEntity(seller,bystander.X,bystander.Y)) continue;
            var outwalk = Find(worker,map,source);
            if (outwalk == null) continue;
            var landing = outwalk.LastOrDefault() ?? workerCell;
            var previousReturn = Find(worker,map,counter,landing,64);
            if (previousReturn is not { Count: > 32 }) continue;
            var alternative = Find(worker,map,source,usable: cell => Find(worker,map,counter,cell) != null);
            if (alternative == null) continue;
            var alt = alternative.LastOrDefault() ?? workerCell;
            var inbound = Find(worker,map,counter,alt);
            Require(inbound != null && alt != landing, "Alternative does not work");
            var corridor = alternative.Select(At).ToArray();
            var towardBuyer = inbound.Select(At).ToArray();
            var proof = new { state.WorldSeed, tick = state.TurnManager.TickCount, zone = map.ZoneID,
                source = Source, box = box.ID, boxAt = At(source), cargo = product.ID, count = product.GetPart<StackerPart>().StackCount,
                buyer = buyer.ID, buyerFrom = At(originalBuyer), buyerAt = At(counter), worker = worker.ID, workerAt = At(workerCell),
                playerFrom = At(originalSeller), playerAt = At(bystander), playerPurse = TradeSystem.GetDrams(seller),
                buyerPurse = TradeSystem.GetDrams(buyer), workerPurse = TradeSystem.GetDrams(worker),
                firstLanding = At(landing), initialOut = outwalk.Count, initialBack = previousReturn.Count,
                betterLanding = At(alt), newOut = alternative.Count, newBack = inbound.Count, corridor, towardBuyer };
            Save(state);
            File.WriteAllText(Path.Combine(Run,"survey.json"),JsonConvert.SerializeObject(proof,Formatting.Indented));
            return;
        }
        throw new InvalidOperationException("No qualifying geometry at the established verge");
    }

    public static void Probe()
    {
        var factory = Factory();
        var entries = new List<object>();
        foreach (var directory in Directory.GetDirectories(Run))
        {
            var saved = Path.Combine(directory, Game, "Quick.sav.gz");
            if (!File.Exists(saved)) continue;
            var state = SaveGameService.LoadState(saved, factory);
            var map = state.ZoneManager.ActiveZone;
            var buyer = Exact(map, "33101");
            var order = buyer.GetPart<MerchantPickupPart>();
            var playerCell = map.GetEntityCell(state.Player);
            var buyerCell = map.GetEntityCell(buyer);
            var approach = Path.GetFileName(directory) == "received"
                ? Find(state.Player,map,buyerCell,limit:120,usable: cell => Math.Abs(cell.X-buyerCell.X)+Math.Abs(cell.Y-buyerCell.Y)==1)
                : null;
            string Key(Cell from, Cell to) => (to.X-from.X,to.Y-from.Y) switch
                { (0,-1) => "Up", (0,1) => "Down", (-1,0) => "Left", (1,0) => "Right", _ => null };
            string[] steps = approach?.Select((cell, i) => Key(i == 0 ? playerCell : approach[i-1], cell)).ToArray();
            var focus = approach == null ? null : Key(approach.LastOrDefault() ?? playerCell,buyerCell);
            entries.Add(new { label = Path.GetFileName(directory), tick = state.TurnManager.TickCount,
                player = At(playerCell), buyer = At(buyerCell), steps, focus,
                worker = At(map.GetEntityCell(order.Worker)), phase = order.Phase.ToString(),
                order.Note, order.Escrow, order.Payout, cargo = order.Cargo?.ID });
        }
        File.WriteAllText(Path.Combine(Run,"latest-probe.json"),JsonConvert.SerializeObject(entries,Formatting.Indented));
    }

    public static void Verify()
    {
        var factory = Factory();
        var setup = JObject.Parse(File.ReadAllText(Path.Combine(Run,"survey.json")));
        var receipts = new List<object>();
        foreach (string label in new [] {"booked","loaded","loaded-continued","received","paid","paid-continued"})
        {
            var state = SaveGameService.LoadState(Path.Combine(Run,label,Game,"Quick.sav.gz"),factory);
            var map = state.ZoneManager.ActiveZone;
            var buyer = Exact(map,(string)setup["buyer"]);
            var worker = Exact(map,(string)setup["worker"]);
            var box = Exact(map,(string)setup["box"]);
            var order = buyer.GetPart<MerchantPickupPart>();
            var carrierMoss = worker.GetPart<InventoryPart>().Objects.FirstOrDefault(e => e.ID == (string)setup["cargo"]);
            var stockMoss = buyer.GetPart<InventoryPart>().Objects.FirstOrDefault(e => e.ID == (string)setup["cargo"]);
            var boxedMoss = box.GetPart<ContainerPart>().Contents.FirstOrDefault(e => e.ID == (string)setup["cargo"]);
            var expected = label == "booked" ? MerchantPickupPhase.Collecting : label.StartsWith("loaded")
                ? MerchantPickupPhase.Carrying : MerchantPickupPhase.Delivered;
            var cargo = expected == MerchantPickupPhase.Collecting ? boxedMoss : expected == MerchantPickupPhase.Carrying ? carrierMoss : stockMoss;
            Require(order.Phase == expected && cargo != null && cargo.GetPart<StackerPart>().StackCount == (int)setup["count"], "Wrong exact custody at "+label);
            Require(order.LandingX == (int)setup["betterLanding"][0] && order.LandingY == (int)setup["betterLanding"][1], "Wrong quoted stance at "+label);
            int sellerPurse = TradeSystem.GetDrams(state.Player);
            int porterPurse = TradeSystem.GetDrams(worker);
            bool paid = label.StartsWith("paid");
            bool received = expected == MerchantPickupPhase.Delivered;
            Require(sellerPurse == (int)setup["playerPurse"] + (paid ? order.Price : 0)
                && porterPurse == (int)setup["workerPurse"] + (received ? order.Fare : 0)
                && order.Payout == (received && !paid ? order.Price : 0)
                && order.Escrow == (received ? 0 : order.Price + order.Fare), "Wrong payment at "+label);
            Require(map.GetEntityPosition(box) == ((int)setup["boxAt"][0],(int)setup["boxAt"][1]), "Box moved");
            receipts.Add(new { label, phase = order.Phase.ToString(), tick = state.TurnManager.TickCount,
                worker = map.GetEntityPosition(worker).ToString(), buyer = map.GetEntityPosition(buyer).ToString(),
                box = box.ID, cargo = cargo.ID, units = cargo.GetPart<StackerPart>().StackCount, order.Price, order.Fare,
                order.Escrow, order.Payout, sellerPurse, porterPurse, buyerPurse = TradeSystem.GetDrams(buyer) });
        }
        File.WriteAllText(Path.Combine(Run,"live-receipts.json"),JsonConvert.SerializeObject(receipts,Formatting.Indented));
    }
}
