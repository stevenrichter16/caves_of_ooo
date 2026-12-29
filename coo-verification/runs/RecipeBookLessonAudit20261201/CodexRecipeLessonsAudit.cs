using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexRecipeLessonsAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/RecipeBookLessonAudit20261201";
    const string Game = "c864550dcaa84202befdb13ec862055d";
    const string Original = Base + "/runs/HollowLogChop20261129/archives/AfterTree/" + Game;

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var pack = state.Player.GetPart<InventoryPart>();
        var book = pack.Objects.Single(item => item.ID == "7520" && item.BlueprintName == "GodRecipeBook");
        var timber = pack.Objects.Single(item => item.ID == "10345" && item.BlueprintName == "SalvagedTimber");
        var haft = pack.Objects.Single(item => item.ID == "7519" && item.BlueprintName == "FieldHaftComponent");
        var lessons = book.GetPart<RecipeBookPart>();
        var knowledge = state.Player.GetPart<RecipeKnowledgePart>();
        if (state.TurnManager.TickCount != 2230 || !lessons.TeachAll || !string.IsNullOrEmpty(lessons.RecipeIds)
            || knowledge == null || knowledge.KnowsAll || !knowledge.StarterBookGranted || knowledge.KnownIds.Length != 0
            || timber.GetPart<StackerPart>()?.StackCount != 3 || haft.GetPart<StackerPart>()?.StackCount != 1)
            throw new InvalidOperationException("Unexpected contents of the earned Sodden archive.");
        lessons.TeachAll = false;
        lessons.RecipeIds = "shape_haft, retired-sodden-lesson";
        string folder = Path.Combine(Run, "prepared", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { book = book.ID, timber = timber.ID,
            haft = haft.ID, tick = state.TurnManager.TickCount, original = Original }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
