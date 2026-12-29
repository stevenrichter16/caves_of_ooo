using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexPeatBoxBakeAudit
{
    const string Work = "/Users/steven/coo-verification/runs/PeatBoxBake20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    static void Check(bool ok, string why)
    {
        if (!ok) throw new InvalidOperationException(why);
    }

    static string FindWalk(Zone zone, Entity player, int x, int y, int bx, int by)
    {
        var directions = new[] {
            (0,-1,"Up"),(1,-1,"Keypad9"),(1,0,"Right"),(1,1,"Keypad3"),
            (0,1,"Down"),(-1,1,"Keypad1"),(-1,0,"Left"),(-1,-1,"Keypad7")
        };
        var start = (x,y);
        var finish = (bx,by-1);
        var previous = new Dictionary<(int,int),((int,int) at,string key)> { [start] = (start,null) };
        var pending = new Queue<(int,int)>();
        pending.Enqueue(start);
        while (pending.Count > 0)
        {
            var at = pending.Dequeue();
            if (at == finish)
            {
                var steps = new List<string>();
                for (var stop = at; stop != start; stop = previous[stop].at) steps.Add(previous[stop].key);
                steps.Reverse();
                return string.Join(" ",steps);
            }
            foreach (var (dx,dy,key) in directions)
            {
                var next = (at.Item1+dx,at.Item2+dy);
                var cell = zone.GetCell(next.Item1,next.Item2);
                if (cell == null || previous.ContainsKey(next) || cell.BlocksMovement(player)) continue;
                bool blocked = false;
                foreach (var other in cell.Occupants)
                    if (other.HasTag("Creature") || other.HasPart<LiquidPoolPart>()) { blocked = true; break; }
                if (blocked) continue;
                previous.Add(next,(at,key));
                pending.Enqueue(next);
            }
        }
        return "";
    }

    public static void Prepare()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets", "Wrong Unity project");
        const string sourceRoot = "/Users/steven/coo-verification/runs/PeatWorksPaidClay20261129/archives/Stocked";
        string source = Path.Combine(sourceRoot,Game);
        string output = Path.Combine(Work,"sale-fixture",Game);
        Check(!Directory.Exists(output), "Refuse to replace a private archive");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var game = SaveGameService.LoadState(Path.Combine(source,"Quick.sav.gz"), factory);
        var zone = game.ZoneManager.ActiveZone;
        Check(zone.ZoneID == "Overworld.17.7.0", "Wrong starting zone");
        Entity Find(string id) => zone.GetReadOnlyEntities().Single(e => e.ID == id);
        var still = Find("17835");
        var box = Find("17867");
        var plan = still.GetPart<FieldPickupPlanPart>();
        var buyer = zone.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().Single();
        Check(plan.Storage == box && zone.GetEntityPosition(buyer) == (55,5), "Wrong accepted setup");
        var store = box.GetPart<ContainerPart>();
        var oldClay = store.Contents.Single();
        var locker = Find("15983").GetPart<ContainerPart>();
        Check(oldClay.ID == "17868" && store.RemoveItem(oldClay) && locker.AddItem(oldClay), "Could not relocate the previous load");
        var vessel = game.Player.GetPart<InventoryPart>().Objects.Single(e => e.ID == "9873").GetPart<LiquidVesselPart>();
        var pool = Find("16178").GetPart<LiquidPoolPart>();
        Check(vessel.LiquidId == "bog-mire" && vessel.Volume == 4 && pool.Volume >= 8, "Wrong material balance");
        int poolBefore = pool.Volume;
        pool.Volume -= 8;
        vessel.Volume += 8;
        var torch = Find("2067");
        var fuel = torch.GetPart<FuelPart>();
        float fuelBefore = fuel.FuelMass;
        fuel.FuelMass = 20f;
        torch.GetPart<ThermalPart>().Temperature = 460f;
        Check(zone.MoveEntity(game.Player,55,7) && zone.GetEntityPosition(box) == (56,7)
            && zone.GetEntityPosition(still) == (54,7), "Wrong loading layout");
        Directory.CreateDirectory(output);
        foreach (var name in new[] {"Quick.json","Quick.json.bak","Quick.sav.gz.bak"})
            File.Copy(Path.Combine(source,name),Path.Combine(output,name));
        using (var file = File.Create(Path.Combine(output,"Quick.sav.gz")))
        using (var gzip = new GZipStream(file, System.IO.Compression.CompressionLevel.Fastest))
            game.Save(new SaveWriter(gzip));
        File.WriteAllText(Path.Combine(Work,"controlled-setup.json"),JsonConvert.SerializeObject(new {
            source, output, oldClay=oldClay.ID, locker=locker.ParentEntity.ID, flask=vessel.ParentEntity.ID,
            pool=pool.ParentEntity.ID, poolBefore, poolAfter=pool.Volume, torch=torch.ID, fuelBefore, fuelAfter=fuel.FuelMass,
            tick=game.TurnManager.TickCount, buyer=buyer.ID
        },Formatting.Indented));
        Verify();
    }

    public static void Verify()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets", "Wrong Unity project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var results = new List<object>();
        string clayID = null;
        float? readyFuel = null;
        foreach (var label in new[] { "fixture", "ready", "baked", "continued",
            "sale-fixture", "sale-baked", "sale-booked", "sale-held", "sale-returned", "sale-paid", "sale-repaired" })
        {
            string file = Path.Combine(Work, label, Game, "Quick.sav.gz");
            if (!File.Exists(file)) continue;
            bool sale = label.StartsWith("sale-", StringComparison.Ordinal);
            if (label == "sale-fixture") { clayID = null; readyFuel = null; }
            var game = SaveGameService.LoadState(file, factory);
            var zone = game.ZoneManager.ActiveZone;
            Check(zone.ZoneID == "Overworld.17.7.0", "Wrong field");
            var actor = game.Player;
            var still = zone.GetReadOnlyEntities().Single(e => e.ID == (sale ? "17835" : "15138"));
            var box = zone.GetReadOnlyEntities().Single(e => e.ID == (sale ? "17867" : "15190"));
            var buyer = zone.GetReadOnlyEntitiesWithPart<PeatWorksCutterPart>().SingleOrDefault();
            var ledger = zone.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().SingleOrDefault()?.GetPart<PeatWorksClayOrderPart>();
            var rig = buyer?.GetPart<PeatWorksCutterPart>().Rig;
            var pack = actor.GetPart<InventoryPart>();
            var flask = pack.Objects.Single(e => e.ID == "9873").GetPart<LiquidVesselPart>();
            var torch = zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == (sale ? "2067" : "5af19e50c1904d1bae18f0978a67e61a"));
            float? fuel = torch?.GetPart<FuelPart>()?.FuelMass;
            var plan = still.GetPart<FieldPickupPlanPart>();
            var boxStock = box.GetPart<ContainerPart>().Contents.Where(i => i.BlueprintName == "FireClay").ToArray();
            string[] buyerStock = buyer == null ? Array.Empty<string>() : buyer.GetPart<InventoryPart>().Objects.Where(i => i.BlueprintName == "FireClay").Select(i => i.ID).ToArray();
            int drams = TradeSystem.GetDrams(actor), tick = game.TurnManager.TickCount;
            if (label is "ready" or "sale-fixture")
            {
                Check(plan?.Storage == box && flask.LiquidId == "bog-mire" && flask.Volume == 12
                    && fuel >= 10 && boxStock.Length == 0, "The field setup is not ready for the comparison");
                readyFuel = fuel;
            }
            if (label is "baked" or "continued" or "sale-baked" or "sale-booked" or "sale-held")
            {
                Check(plan?.Storage == box && flask.LiquidId == "bog-mire" && flask.Volume == 4
                    && boxStock.Length == 1 && boxStock[0].GetPart<PhysicsPart>().InInventory == box
                    && boxStock[0].GetPart<StackerPart>().StackCount == 1
                    && !pack.Objects.Any(i => i.BlueprintName == "FireClay"), "New clay must be boxed");
                Check(clayID == null || clayID == boxStock[0].ID, "The box changed the unit");
                clayID = boxStock[0].ID;
                if ((label is "baked" or "sale-baked") && readyFuel.HasValue)
                    Check(fuel.HasValue && readyFuel - fuel >= 9.99f && readyFuel - fuel <= 15f, $"Wrong batch fuel: {label} {readyFuel} to {fuel}");
            }
            if (label is "sale-booked" or "sale-held")
                Check(ledger?.Cargo?.ID == clayID && ledger.Escrow == 16 && ledger.Phase == PeatClayOrderPhase.AwaitingPickup, "Wrong boxed booking");
            if (label is "sale-returned" or "sale-paid")
                Check(ledger?.Cargo?.ID == clayID && buyerStock.Contains(clayID) && boxStock.Length == 0
                    && ledger.Phase == PeatClayOrderPhase.Delivered && ledger.Escrow == 0, "The buyer did not receive the exact unit");
            if (label == "sale-paid")
                Check(ledger.Payout == 0 && drams == 16, "Wrong player payment");
            if (label == "sale-repaired")
                Check(rig.GetPart<RepairablePart>().Repaired && drams == 16 && boxStock.Length == 0, "Original rig was not repaired");
            var (x,y) = zone.GetEntityPosition(actor);
            if (label == "sale-held") Check((x,y) == (55,7), "The traveler must be occupying the loading spot");
            var (bx,by) = buyer == null ? (-1,-1) : zone.GetEntityPosition(buyer);
            if (label == "sale-fixture") File.WriteAllText(Path.Combine(Work, "approach.txt"), FindWalk(zone, actor, x, y, bx, by));

            results.Add(new { label,tick,x,y,bx,by,drams,hp=actor.GetStatValue("Hitpoints"),flask.Volume,flask.LiquidId,
                fuel,burnRate=torch?.GetPart<FuelPart>().BurnRate,clayID,boxes=boxStock.Select(i=>i.ID),buyerStock,phase=ledger?.Phase.ToString(),escrow=ledger?.Escrow,
                payout=ledger?.Payout,rig=rig?.ID,repaired=rig?.GetPart<RepairablePart>().Repaired });
        }
        File.WriteAllText(Path.Combine(Work,"save-graph.json"),JsonConvert.SerializeObject(results,Formatting.Indented));
    }
}
