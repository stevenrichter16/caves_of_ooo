using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexCinderholdMossAudit
{
    const string Project = "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets";
    const string Work = "/Users/steven/coo-verification/runs/CinderholdFireMoss20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Archive = "/Users/steven/coo-verification/checkpoints/ChoirIronField20261127/Mined/" + Game;
    const string Town = "Overworld.6.6.0";
    static readonly (int dx, int dy, string key)[] Moves =
        { (1,0,"Right"), (0,-1,"Up"), (0,1,"Down"), (-1,0,"Left") };

    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static EntityFactory Factory()
    {
        Check(Application.isBatchMode && Application.dataPath == Project, "Use the dedicated staging editor");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderRestockSystem.Factory = factory;
        TraderPart.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }

    static void Save(GameSessionState state)
    {
        var destination = Path.Combine(Work,"fixture",state.GameID);
        Directory.CreateDirectory(destination);
        var metadata = JObject.Parse(File.ReadAllText(Path.Combine(Archive,"Quick.json")));
        metadata["ActiveZoneID"] = Town;
        metadata["ActiveZoneDisplayLabel"] = "Cinderhold";
        File.WriteAllText(Path.Combine(destination,"Quick.json"), metadata.ToString());
        File.Copy(Path.Combine(destination,"Quick.json"),Path.Combine(destination,"Quick.json.bak"),true);
        using (var file = File.Create(Path.Combine(destination,"Quick.sav.gz")))
        using (var gzip = new GZipStream(file,CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(destination,"Quick.sav.gz"),Path.Combine(destination,"Quick.sav.gz.bak"),true);
    }

    static (string[] steps, string aim) ToNeighbor(Zone zone, Entity player, Cell from, Cell target)
    {
        var first = (from.X,from.Y);
        var previous = new Dictionary<(int,int), ((int,int) parent, string key)>();
        previous[first] = (first, "");
        var ready = new Queue<(int x, int y)>();
        ready.Enqueue(first);
        while (ready.Count > 0)
        {
            var at = ready.Dequeue();
            var neighboring = Moves.FirstOrDefault(move => at.x+move.dx == target.X && at.y+move.dy == target.Y);
            if (neighboring.key != null)
            {
                var steps = new List<string>();
                for (var route = ((int,int))at; route != first; route = previous[route].parent)
                    steps.Add(previous[route].key);
                steps.Reverse();
                return (steps.ToArray(), neighboring.key);
            }
            foreach (var (dx,dy,key) in Moves)
            {
                var step = (at.x+dx,at.y+dy);
                if (step == (target.X,target.Y) || previous.ContainsKey(step)
                    || !zone.CanPlaceFootprint(player, step.Item1, step.Item2)) continue;
                previous[step] = (at,key);
                ready.Enqueue(step);
            }
        }
        throw new InvalidOperationException("No public walking approach to buyer");
    }

    public static void Build()
    {
        var factory = Factory();
        var state = SaveGameService.LoadState(Path.Combine(Archive,"Quick.sav.gz"),factory);
        var old = state.ZoneManager.ActiveZone;
        Check(old?.ZoneID == "Overworld.5.6.0" && state.TurnManager.TickCount == 7260, "Wrong mine checkpoint");
        Check(!state.Player.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="FireMoss"),"Cannot isolate actual harvest");
        bool hadOldTown = state.ZoneManager.CachedZones.Remove(Town);
        var town = state.ZoneManager.GetZone(Town);
        Check(town != null && town.ZoneID == Town, "Could not generate a native town");
        var patch = town.GetReadOnlyEntities().Single(e=>e.BlueprintName=="CinderholdFireMossPatch");
        var smith = town.GetReadOnlyEntities().Single(e=>e.BlueprintName=="Weaponsmith" &&
            e.GetPart<TraderPart>()?.StockTable=="WeaponsmithStock");
        var (x,y) = town.GetEntityPosition(patch);
        var (sx,sy) = town.GetEntityPosition(smith);
        var enemy = town.GetReadOnlyEntities().Where(e=>e.HasTag("Creature") && FactionManager.IsHostile(e,state.Player)).ToArray();
        foreach (var actor in enemy) town.RemoveEntity(actor);
        foreach (var actor in old.GetReadOnlyEntities().Where(e=>e!=state.Player)) state.TurnManager.RemoveEntity(actor);
        foreach (var actor in town.GetReadOnlyEntities().Where(e=>e.HasTag("Creature"))) state.TurnManager.AddEntity(actor);
        Check(old.RemoveEntity(state.Player) && town.AddEntity(state.Player,x-3,y), "Could not stand in the yard");
        state.ZoneManager.SetActiveZone(town);
        state.ActiveZoneID = Town;
        Check(town.GetCell(x-2,y).IsPassable() && town.GetCell(x-1,y).IsPassable(),"Patch has no west approach");
        var (steps, aim) = ToNeighbor(town,state.Player,town.GetCell(x-1,y),town.GetCell(sx,sy));
        Check(steps.Length is > 0 and <= 32,"Unexpected workshop approach");
        var clock = state.TurnManager.TickCount;
        Check(smith.GetPart<MerchantStockPart>() != null || MerchantStockService.Reconcile(smith,town,clock),
            "Could not prepare ordinary vendor shelves");
        var shop = smith.GetPart<MerchantStockPart>();
        Check(!smith.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="FireMoss"),"Smith has preexisting moss");
        int restock = clock + (steps.Length + 11) * 10;
        shop.LastSpecialTick = restock - WorldClock.DayLengthTicks;
        var proof = new {
            state.WorldSeed, hadOldTown, start = new[] {x-3,y}, patch = new[] {x,y}, patchID = patch.ID,
            smith = new[] {sx,sy}, smithID = smith.ID, smithName = smith.GetDisplayName(), clock, restock,
            oldLot = shop.SelectionRaw, steps, aim, enemiesRemoved = enemy.Select(e=>new {e.ID,e.BlueprintName}),
            storedMoss = 0, purse = TradeSystem.GetDrams(state.Player)
        };
        File.WriteAllText(Path.Combine(Work,"native-setup.json"),JsonConvert.SerializeObject(proof,Formatting.Indented));
        Save(state);
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var setup = JObject.Parse(File.ReadAllText(Path.Combine(Work,"native-setup.json")));
        var receipt = new List<object>();
        foreach (var label in new[] { "harvested", "sold", "restocked", "continued" })
        {
            var saved = Path.Combine(Work,label,Game,"Quick.sav.gz");
            var state = SaveGameService.LoadState(saved,factory);
            var town = state.ZoneManager.ActiveZone;
            var smith = town.GetReadOnlyEntities().Single(e=>e.ID==(string)setup["smithID"]);
            var specials = smith.GetPart<MerchantStockPart>();
            int Count(Entity owner) => owner.GetPart<InventoryPart>().Objects
                .Where(e=>e.BlueprintName=="FireMoss").Sum(e=>e.GetPart<StackerPart>()?.StackCount??1);
            var tempered = specials.Specials.Where(e=>e.HasPart<WeaponTemperPart>()).Select(e=>e.GetDisplayName()).ToArray();
            Check(town.ZoneID == Town && !town.GetReadOnlyEntities().Any(e=>e.BlueprintName=="CinderholdFireMossPatch"),
                "Harvest must persist as a spent source");
            Check(specials.Specials.Count == 2,"Daily merchant slots changed");
            if (label == "harvested")
                Check(Count(state.Player)==3 && Count(smith)==0 && tempered.Length==0,"Harvest receipt");
            else if (label == "sold")
                Check(Count(state.Player)==0 && Count(smith)==3 && tempered.Length==0 && TradeSystem.GetDrams(state.Player)>(int)setup["purse"],
                    "Normal sale and pre-rotation custody");
            else
                Check(Count(state.Player)==0 && Count(smith)==2 && tempered.Length==1 && tempered[0].Contains("flame-quenched"),
                    "Exactly one moss should fund one special");
            receipt.Add(new {label,tick=state.TurnManager.TickCount, playerMoss=Count(state.Player),smithMoss=Count(smith),
                lot=specials.SelectionRaw,tempered,purse=TradeSystem.GetDrams(state.Player)});
        }
        File.WriteAllText(Path.Combine(Work,"verified-native.json"),JsonConvert.SerializeObject(receipt,Formatting.Indented));
    }
}
