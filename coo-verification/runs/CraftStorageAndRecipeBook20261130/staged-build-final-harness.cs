using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexCraftStorageAudit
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
        var source = Path.Combine(Source, Game);
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"), factory);
        Check(state.TurnManager.TickCount == 9880, "Missing expected baseline");
        var pack = state.Player.GetPart<InventoryPart>();
        Check(pack.Objects.All(item => item.BlueprintName != "FieldSatchel"), "Satchel already present");
        if (state.Player.GetPart<RecipeKnowledgePart>() is { KnowsAll: true } learned)
        {
            learned.KnowsAll = false;
            learned.KnownIds = Array.Empty<string>();
        }
        var book = pack.Objects.Single(item => item.BlueprintName == RecipeBookPart.StarterBlueprint);
        Entity cord = pack.Objects.SingleOrDefault(item => item.BlueprintName == "KnotflaxCord");
        if (cord == null)
        {
            cord = factory.CreateEntity("KnotflaxCord");
            Check(pack.AddObject(cord), "Could not seed material");
        }
        cord.GetPart<StackerPart>().StackCount = 3;
        Entity sand = pack.Objects.Single(item => item.BlueprintName == "SilverSand");
        Save(state, JObject.Parse(File.ReadAllText(Path.Combine(source, "Quick.json"))), Path.Combine(Work, "fixture", Game));
        File.WriteAllText(Path.Combine(Work, "native-setup.json"), JsonConvert.SerializeObject(new {
            tick = state.TurnManager.TickCount, cord = cord.ID, sand = sand.ID, book = book.ID,
            weight = pack.GetCarriedWeight(), tinkerReferences = TinkerRecipeRegistry.GetAllRecipes().Count(
                recipe => recipe.Type == "Mod" || recipe.Type == "Build" && factory.Blueprints.ContainsKey(recipe.Blueprint))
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
    }
}
