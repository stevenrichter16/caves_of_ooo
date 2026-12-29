using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexGrimoirePreviewAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/GrimoireInkPreview20261201";
    const string Original = "/Users/steven/caves-of-ooo/Docs/Verification/Live16x24/Fixtures/current-journey-earned-cellar242967504";
    const string Game = "2d7e9e30d7d249b3b1958bc7a3431229";

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var pack = state.Player.GetPart<InventoryPart>();
        var book = pack.Objects.Single(item => item.ID == "4749" && item.BlueprintName == "ShatteredRimeGrimoire");
        var charges = book.GetPart<GrimoireChargePart>();
        if (state.TurnManager.TickCount != 750 || charges.Charges != 10 || charges.MaxCharges != 10
            || pack.Objects.Any(item => item.BlueprintName == "InkVial"))
            throw new InvalidOperationException("Unexpected contents of the earned cellar archive.");
        var vial = factory.CreateEntity("InkVial");
        if (!pack.AddObject(vial) || !pack.Objects.Contains(vial))
            throw new InvalidOperationException("The private vial could not be placed in the pack.");
        charges.Charges = 9;
        string folder = Path.Combine(Run, "prepared", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { book = book.ID, vial = vial.ID,
            tick = state.TurnManager.TickCount, charges = charges.Charges, rentalInk = RentalSystem.GetInk(state.Player),
            source = Original }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
