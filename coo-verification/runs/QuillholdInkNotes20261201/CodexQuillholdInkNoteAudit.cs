using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexQuillholdInkNoteAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/QuillholdInkNotes20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = Base + "/runs/RentalReturnAudit20261201/quillhold-at-10-8/" + Game;

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        var at = zone.GetEntityCell(actor);
        var shelf = zone.GetReadOnlyEntities().Single(item => item.ID == "12591" && item.GetPart<LoanShelfPart>() != null);
        var book = shelf.GetPart<InventoryPart>().Objects.Single(item => item.ID == "12593");
        var pack = actor.GetPart<InventoryPart>();
        if (state.TurnManager.TickCount != 2240 || at.X != 10 || at.Y != 8 || RentalSystem.GetInk(actor) != 50
            || shelf.GetPart<LoanShelfPart>().InkNoteIssued || pack.Objects.Any(item => item.BlueprintName == "InkNote"))
            throw new InvalidOperationException("The old Quillhold archive differs from its receipt.");
        var vial = factory.CreateEntity("InkVial");
        if (!pack.AddObject(vial) || !pack.Objects.Contains(vial))
            throw new InvalidOperationException("The private standard sealed vial did not fit.");
        string folder = Path.Combine(Run, "sealed-vial-control", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { source = Original,
            tick = state.TurnManager.TickCount, player = actor.ID, shelf = shelf.ID, book = book.ID, suppliedVial = vial.ID,
            currentInk = RentalSystem.GetInk(actor), currentDrams = TradeSystem.GetDrams(actor) }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
