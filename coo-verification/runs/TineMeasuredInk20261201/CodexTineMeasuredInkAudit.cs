using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexTineMeasuredInkAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/TineMeasuredInk20261201";
    const string MarrowGame = "c6079358f8fc4e4d83fd8416612932e3";
    const string TineGame = "c864550dcaa84202befdb13ec862055d";

    public static void BuildAndPrepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        Prepare(factory, Base + "/runs/MeasuredInk20261201/measured-prepared", "marrow-ink-control",
            MarrowGame, 17720, "Overworld.12.12.0", supplyMeasured: false);
        Prepare(factory, Run + "/tine-working-at-scribe", "tine-ink-control",
            TineGame, 2670, "Overworld.13.7.0", supplyMeasured: true);
        CodexCandidateBuild.Run();
    }

    static void Prepare(EntityFactory factory, string archive, string prepared, string game, int tick,
        string zoneId, bool supplyMeasured)
    {
        string origin = Path.Combine(archive, game);
        var state = SaveGameService.LoadState(Path.Combine(origin, "Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        var pack = actor.GetPart<InventoryPart>();
        if (state.TurnManager.TickCount != tick || zone.ZoneID != zoneId)
            throw new InvalidOperationException("Archive has a different start.");
        var supplied = new System.Collections.Generic.List<string>();
        if (supplyMeasured)
        {
            var vial = factory.CreateEntity("WritingInkVial");
            var vessel = vial.GetPart<LiquidVesselPart>();
            vessel.Volume = 25;
            vessel.LiquidId = "iron-gall-ink";
            if (!pack.AddObject(vial) || !pack.Objects.Contains(vial)) throw new InvalidOperationException("Measured vial did not fit.");
            supplied.Add(vial.ID);
        }
        var measured = pack.Objects.Single(item => item.BlueprintName == "WritingInkVial");
        var liquid = measured.GetPart<LiquidVesselPart>();
        if (liquid.Volume != 25 || liquid.LiquidId != "iron-gall-ink" || !supplyMeasured && measured.ID != "14339")
            throw new InvalidOperationException("The exact measured vial is required.");
        int SealedUnits() => pack.Objects.Where(item => item.BlueprintName == "InkVial")
            .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
        int before = SealedUnits();
        for (int i = 0; i < 2; i++)
        {
            var vial = factory.CreateEntity("InkVial");
            if (!pack.AddObject(vial)) throw new InvalidOperationException("Sealed vial did not fit.");
        }
        if (SealedUnits() != before + 2) throw new InvalidOperationException("Two sealed units are required.");
        supplied.AddRange(pack.Objects.Where(item => item.BlueprintName == "InkVial").Select(item => item.ID));
        string folder = Path.Combine(Run, prepared, game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(origin, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        var at = zone.GetEntityCell(actor);
        File.WriteAllText(Path.Combine(Run, prepared + ".json"), JsonConvert.SerializeObject(new {
            origin, player = actor.ID, measured = measured.ID, supplied, tick, zoneId, at = new { at.X, at.Y },
            ink = RentalSystem.GetInk(actor), drams = TradeSystem.GetDrams(actor)
        }, Formatting.Indented));
    }
}
