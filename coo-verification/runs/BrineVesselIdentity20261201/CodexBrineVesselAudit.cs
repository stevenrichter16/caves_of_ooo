using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexBrineVesselAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/BrineVesselIdentity20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = Base + "/runs/CMenuGroundDistil20261130/still/" + Game;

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
        var pack = actor.GetPart<InventoryPart>();
        var brine = pack.Objects.Single(item => item.ID == "10242" && item.GetPart<LiquidVesselPart>() is { LiquidId: "brine", Volume: 12 });
        var flask = pack.Objects.Single(item => item.ID == "15192" && item.GetPart<LiquidVesselPart>() is { LiquidId: "", Volume: 0 });
        var cup = factory.CreateEntity("GreybladderCup");
        if (state.TurnManager.TickCount != 5170 || at.X != 41 || at.Y != 3
            || brine.HasPart<StorageLabelPart>() || flask.HasPart<StorageLabelPart>()
            || !pack.AddObject(cup) || !pack.Objects.Contains(cup))
            throw new InvalidOperationException("Could not prepare the labeled comparison from this archive.");
        brine.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "Brine stock" });
        flask.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.ColorMark, ColorIndex = 4 });
        cup.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Camp water" });
        string folder = Path.Combine(Run, "vessel-options", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { source = Original,
            tick = state.TurnManager.TickCount, player = actor.ID, actor = new[] {at.X, at.Y}, brine = brine.ID, cup = cup.ID, flask = flask.ID,
            fire = "5af19e50c1904d1bae18f0978a67e61a" }, Formatting.Indented));
        CodexCandidateBuild.Run();
    }
}
