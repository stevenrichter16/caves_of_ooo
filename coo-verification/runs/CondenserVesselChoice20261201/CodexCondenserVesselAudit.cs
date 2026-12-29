using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexCondenserVesselAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/CondenserVesselChoice20261201";
    const string Game = "d3c56928ecec4cd0a4532b3402867974";
    const string Original = Base + "/checkpoints/SettlingTrayCue20261127/Ready3610/" + Game;

    public static void Prepare()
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
        var before = pack.Objects.Select(item => new {item.ID, item.BlueprintName}).ToArray();
        if (state.TurnManager.TickCount != 3610) throw new InvalidOperationException("Wrong source tick.");
        Entity Supply(string blueprint)
        {
            var item = factory.CreateEntity(blueprint);
            if (!pack.AddObject(item) || !pack.Objects.Contains(item)) throw new InvalidOperationException(blueprint);
            return item;
        }
        var condenser = Supply("SteamCondenser");
        var garden = Supply("LiquidFlask");
        garden.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Garden water" });
        var spare = Supply("LiquidFlask");
        spare.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.ColorMark, ColorIndex = 4 });
        var local = zone.GetReadOnlyEntities().Where(item => item.BlueprintName == "SteamVent")
            .Select(item => new {item.ID, x = zone.GetEntityCell(item)?.X, y = zone.GetEntityCell(item)?.Y}).ToArray();
        string folder = Path.Combine(Run, "vent-fixture", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "fixture-ids.json"), JsonConvert.SerializeObject(new { source = Original,
            tick = state.TurnManager.TickCount, player = actor.ID, actorPosition = new[] {at.X, at.Y}, before, steam = local,
            condenser = condenser.ID, garden = garden.ID, spare = spare.ID }, Formatting.Indented));
    }
}
