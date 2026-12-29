using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexStorageChestAudit
{
    const string Work = "/Users/steven/coo-verification/runs/CraftStorageAndRecipeBook20261130";
    const string Source = "/Users/steven/coo-verification/runs/CinderholdRecurringPickup20261130/workshop/";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static EntityFactory Factory()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets",
            "Wrong project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }

    static void Save(GameSessionState state, JObject metadata, string folder)
    {
        Directory.CreateDirectory(folder);
        metadata["Turn"] = state.TurnManager.TickCount;
        File.WriteAllText(Path.Combine(folder, "Quick.json"), metadata.ToString());
        File.Copy(Path.Combine(folder, "Quick.json"), Path.Combine(folder, "Quick.json.bak"), true);
        using (var file = File.Create(Path.Combine(folder, "Quick.sav.gz")))
        using (var gzip = new GZipStream(file, CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(folder, "Quick.sav.gz"), Path.Combine(folder, "Quick.sav.gz.bak"), true);
    }

    public static void Build()
    {
        var factory = Factory();
        var old = Path.Combine("/Users/steven/coo-verification/runs/CampBoxCraft20261129/archives/BuiltBoxVerified", Game);
        var state = SaveGameService.LoadState(Path.Combine(old, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var definition = PackableFixtureRegistry.Get(CampKinds.Chest);
        Check(definition != null && zone != null && HeldPlaceZones.RefusalCode(HeldPlaceZones.Classify(state.ZoneManager, zone.ZoneID)) == null,
            "Need a valid base placement zone");
        var spot = zone.GetEntityPosition(state.Player);
        var placement = new PlacementCheck.PlacementBatch(state.ZoneManager, zone);
        var options = Enumerable.Range(1, Zone.Width - 2)
            .SelectMany(x => Enumerable.Range(1, Zone.Height - 2).Select(y => (x, y)))
            .Where(at => !zone.GetCell(at.x, at.y).BlocksMovement(state.Player)
                && placement.Evaluate(at.x + 1, at.y, definition.Spec).Ok
                && zone.GetEntityPosition(state.Player) != at)
            .OrderBy(at => Math.Abs(at.x - spot.x) + Math.Abs(at.y - spot.y)).ToArray();
        Check(options.Length > 0 && zone.MoveEntity(state.Player, options[0].x, options[0].y), "No suitable test tile");
        var timber = pack.Objects.SingleOrDefault(item => item.BlueprintName == "SalvagedTimber");
        if (timber == null)
        {
            timber = factory.CreateEntity("SalvagedTimber");
            Check(pack.AddObject(timber), "Could not issue ordinary timber");
        }
        timber.GetPart<StackerPart>().StackCount = 7;
        Save(state, JObject.Parse(File.ReadAllText(Path.Combine(old, "Quick.json"))), Path.Combine(Work, "chest-fixture", Game));
        File.WriteAllText(Path.Combine(Work, "chest-setup.json"), JsonConvert.SerializeObject(new {
            tick = state.TurnManager.TickCount, x = options[0].x, y = options[0].y,
            timber = timber.ID, weight = pack.GetCarriedWeight(), zone = zone.ZoneID,
            heldBoxes = zone.GetReadOnlyEntitiesWithPart<PackableFixturePart>().Count(e=>e.BlueprintName=="CampBox")
        }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory = Factory();
        var setup = JObject.Parse(File.ReadAllText(Path.Combine(Work, "native-setup.json")));
        string satchelId = null;
        var results = new System.Collections.Generic.List<object>();
        foreach (var label in new[] { "crafted", "stored", "continued" })
        {
            var state = SaveGameService.LoadState(Path.Combine(Work, label, Game, "Quick.sav.gz"), factory);
            var pack = state.Player.GetPart<InventoryPart>();
            var cord = pack.Objects.Single(item => item.ID == (string)setup["cord"]);
            Check(cord.GetPart<StackerPart>().StackCount == 1, "Wrong amount of cord remained");
            Check(state.Player.GetPart<RecipeKnowledgePart>()?.KnowsAll == true, "The new catalogue was not learned");
            var satchel = pack.Objects.Single(item => item.BlueprintName == "FieldSatchel");
            Check(satchelId == null || satchel.ID == satchelId, "Different satchel after Continue");
            satchelId = satchel.ID;
            var contents = satchel.GetPart<ContainerPart>().Contents;
            string buried = contents.SingleOrDefault()?.ID;
            Check(label == "crafted" ? buried == null : buried == (string)setup["sand"], "Unexpected satchel contents");
            Check(pack.GetCarriedWeight() == (int)setup["weight"] - 1, "Combined carry weight differs");
            results.Add(new { label, satchelId, buried, capacity = satchel.GetPart<ContainerPart>().MaxItems,
                tick = state.TurnManager.TickCount, weight = pack.GetCarriedWeight() });
        }
        File.WriteAllText(Path.Combine(Work,"verified-native.json"), JsonConvert.SerializeObject(results, Formatting.Indented));

        var chestSetup=JObject.Parse(File.ReadAllText(Path.Combine(Work,"chest-setup.json")));
        string chestId=null;
        var chestResults=new System.Collections.Generic.List<object>();
        foreach (var label in new[] {"chest-crafted","chest-stocked","chest-after-continue","chest-taken"})
        {
            var state=SaveGameService.LoadState(Path.Combine(Work,label,Game,"Quick.sav.gz"),factory);
            var zone=state.ZoneManager.ActiveZone;
            var pack=state.Player.GetPart<InventoryPart>();
            bool installed=label is "chest-stocked" or "chest-after-continue";
            var chest=(installed ? zone.GetReadOnlyEntities().AsEnumerable() : pack.Objects.AsEnumerable())
                .Single(e=>e.BlueprintName=="BaseChest");
            var storage=chest.GetPart<ContainerPart>();
            Check(zone.ZoneID==(string)chestSetup["zone"] && (chestId==null || chest.ID==chestId), "Wrong chest or zone");
            chestId=chest.ID;
            Check(storage.MaxItems == 24 && HeldFixtureActions.IsPlayerHeld(chest)==installed, "Invalid chest capacity or ownership");
            var contents=storage.Contents.SingleOrDefault();
            var timberId=(string)chestSetup["timber"];
            int remaining=label=="chest-crafted"
                ? pack.Objects.Single(e=>e.ID==timberId).GetPart<StackerPart>().StackCount
                : contents is { } && contents.ID==timberId ? contents.GetPart<StackerPart>().StackCount : -1;
            Check(remaining==1, "Crafting or storage changed timber");
            if (installed)
                Check(zone.GetEntityPosition(chest)==((int)chestSetup["x"]+1,(int)chestSetup["y"]) &&
                    chest.GetPart<PhysicsPart>() is { Solid:true, Takeable:false }, "Placement changed");
            int expectedWeight=(int)chestSetup["weight"]-6+(installed ? -1 : 20);
            Check(pack.GetCarriedWeight()==expectedWeight, "Wrong chest and contents carry weight");
            chestResults.Add(new {label,chestId,tick=state.TurnManager.TickCount,installed,
                remaining,contents=contents?.ID,weight=pack.GetCarriedWeight(),storage.MaxItems});
        }
        File.WriteAllText(Path.Combine(Work,"verified-chest.json"),JsonConvert.SerializeObject(chestResults,Formatting.Indented));
    }
}
