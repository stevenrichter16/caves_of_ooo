using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexRepairPaymentAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/RepairPaymentPreview20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = Base + "/runs/CompatibleRepairStock20261128/archives/OneClay3170/" + Game;

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var pack = state.Player.GetPart<InventoryPart>();
        var rig = zone.GetReadOnlyEntities().Single(item => item.ID == "13167" && item.BlueprintName == "AbandonedFieldWorkRig");
        var clay = pack.Objects.Single(item => item.ID == "15153" && item.BlueprintName == "FireClay");
        if (state.TurnManager.TickCount != 3170 || rig.GetPart<RepairablePart>()?.Repaired != false
            || rig.HasPart<DraggedPart>() || (clay.GetPart<StackerPart>()?.StackCount ?? 1) != 1
            || pack.Objects.Count(item => item.BlueprintName == "FireClay") != 1
            || pack.Objects.Any(item => item.BlueprintName == "PreparedLiningClay"))
            throw new InvalidOperationException("Unexpected contents of the earned Peat Works archive.");
        var prepared = factory.CreateEntity("PreparedLiningClay");
        if (!pack.AddObject(prepared) || !pack.Objects.Contains(prepared))
            throw new InvalidOperationException("The private prepared measure could not be placed in the pack.");
        string folder = Path.Combine(Run, "prepared", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { rig = rig.ID, exact = clay.ID,
            alternate = prepared.ID, tick = state.TurnManager.TickCount, original = Original }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
