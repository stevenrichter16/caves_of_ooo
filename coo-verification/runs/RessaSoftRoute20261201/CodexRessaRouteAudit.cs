using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexRessaRouteAudit
{
    const string Base = "/Users/steven/coo-verification";
    const string Run = Base + "/runs/RessaSoftRoute20261201";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Original = Base + "/runs/SoftFooting20261129/site-save/" + Game;

    public static void Prepare()
    {
        if (!Application.isBatchMode || Application.dataPath != Base + "/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated verification editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var state = SaveGameService.LoadState(Path.Combine(Original, "Quick.sav.gz"), factory);
        var actor = state.Player;
        var zone = state.ZoneManager.ActiveZone;
        if (zone.ZoneID != "Overworld.17.7.0" || state.TurnManager.TickCount != 3435)
            throw new InvalidOperationException("Wrong source save.");
        var cutter = zone.GetReadOnlyEntities().Single(item => item.BlueprintName == "PeatCutter");
        var home = zone.GetEntityCell(cutter);
        var originalSoft = zone.GetReadOnlyEntitiesWithPart<WalkingFootingPart>().ToArray();
        if (originalSoft.Length != 6) throw new InvalidOperationException("Expected six authored soft tiles.");
        var items = new[] { "CampStill", "CampBox", "FireClay" }.Select(factory.CreateEntity).ToArray();
        var pack = actor.GetPart<InventoryPart>();
        if (items.Any(item => !pack.AddObject(item) || !pack.Objects.Contains(item)))
            throw new InvalidOperationException("Three exact audit items must fit.");
        var nativeRoute = typeof(LocalPorterPart).GetMethod("RouteToExactCell", BindingFlags.Static | BindingFlags.NonPublic);
        object Route(Cell from, Cell to)
        {
            var cells = (List<Cell>)nativeRoute.Invoke(null, new object[] { cutter, to, zone, 38, from });
            return cells?.Select(cell => new { cell.X, cell.Y, soft = cell.Objects.Any(item => item.HasPart<WalkingFootingPart>()) }).ToArray();
        }
        var candidates = new List<object>();
        for (int x = 52; x <= 64; x++)
        for (int y = 11; y <= 16; y++)
        {
            var at = zone.GetCell(x,y);
            var route = Route(home,at);
            if (route != null)
                candidates.Add(new { x, y, route, back = Route(at,home),
                    ground = at.Objects.Select(item => item.BlueprintName).ToArray() });
        }
        string folder = Path.Combine(Run, "controlled-gear", Game);
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Original, "Quick.json"), Path.Combine(folder, "Quick.json"));
        using (var stream = new GZipStream(File.Create(Path.Combine(folder, "Quick.sav.gz")), System.IO.Compression.CompressionLevel.Fastest))
            state.Save(new SaveWriter(stream));
        File.WriteAllText(Path.Combine(Run, "route-scout.json"), JsonConvert.SerializeObject(new {
            original = Original,
            supplied = items.Select(item => new { item.ID, item.BlueprintName }),
            soft = originalSoft.Select(item => new { item.ID, zone.GetEntityCell(item).X, zone.GetEntityCell(item).Y }),
            home = new { home.X, home.Y, cutter.ID },
            candidates
        }, Formatting.Indented));
        UnityEditor.EditorApplication.Exit(0);
    }
}
