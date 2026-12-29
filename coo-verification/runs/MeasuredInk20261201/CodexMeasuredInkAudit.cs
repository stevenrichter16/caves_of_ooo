using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexMeasuredInkAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/MeasuredInk20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = Base + "/runs/MarrowstyeInkPreview20261130/ready/" + Game;

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var worker = zone.GetReadOnlyEntities().Single(item => item.ID == "14168");
        var book = worker.GetPart<InventoryPart>().Objects.Single(item => item.ID == "14186" && item.BlueprintName == "ShatteredRimeGrimoire");
        var charges = book.GetPart<GrimoireChargePart>();
        if (state.TurnManager.TickCount != 17710 || charges.Charges != 10 || charges.MaxCharges != 10
            || pack.Objects.Any(item => item.HasPart<LiquidVesselPart>()))
            throw new InvalidOperationException("Unexpected contents of the earned desk archive.");
        var flask = factory.CreateEntity("LiquidFlask");
        if (!pack.AddObject(flask) || !pack.Objects.Contains(flask) || flask.GetPart<LiquidVesselPart>().Volume != 0)
            throw new InvalidOperationException("The private empty flask could not be placed in the pack.");
        charges.Charges = 9;
        string folder = Path.Combine(Run, "prepared", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { book = book.ID, flask = flask.ID,
            tick = state.TurnManager.TickCount, charges = charges.Charges, rentalInk = RentalSystem.GetInk(state.Player), original = Original }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
