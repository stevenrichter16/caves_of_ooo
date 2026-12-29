using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexInkDeskSurvey
{
    const string Work = "/Users/steven/coo-verification/runs/MarrowstyeInkPreview20261130";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";

    public static void Run()
    {
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use the isolated editor.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        string label = File.ReadAllText(Path.Combine(Work, "survey-label.txt")).Trim();
        var state = SaveGameService.LoadState(Path.Combine(Work, label, Game, "Quick.sav.gz"), factory);
        var zone = state.ZoneManager.ActiveZone;
        var player = state.Player;
        var origin = zone.GetEntityCell(player);
        var vectors = new[] { (0, -1, "Up"), (0, 1, "Down"), (-1, 0, "Left"), (1, 0, "Right"),
            (1, -1, "Keypad9"), (-1, -1, "Keypad7"), (1, 1, "Keypad3"), (-1, 1, "Keypad1") };
        var queue = new Queue<Cell>();
        var visited = new Dictionary<Cell, string[]> { [origin] = Array.Empty<string>() };
        queue.Enqueue(origin);
        while (queue.TryDequeue(out var here))
            foreach (var (dx, dy, key) in vectors.Take(4))
            {
                var next = zone.GetCell(here.X + dx, here.Y + dy);
                if (next == null || visited.ContainsKey(next) || next.BlocksMovement(player)) continue;
                visited.Add(next, visited[here].Concat(new[] { key }).ToArray());
                queue.Enqueue(next);
            }
        var places = zone.GetReadOnlyEntities().Where(item => item.BlueprintName is "BotanicalInkDesk" or "CurationJuniorIndexer" or "CurationConservationCase" or "CurationToolCabinet" or "CurationAnnexPlacard" or "SootrootCrop" || item.GetProperty(GleanersDistrict.RoleKey) == "stairs").Select(item =>
        {
            var at = zone.GetEntityCell(item);
            var options = vectors.Select(vec => (cell: zone.GetCell(at.X - vec.Item1, at.Y - vec.Item2), key: vec.Item3))
                .Where(entry => entry.cell != null && visited.ContainsKey(entry.cell)).OrderBy(entry => visited[entry.cell].Length).ToArray();
            var ready = options.FirstOrDefault();
            return new { item.ID, item.BlueprintName, itemName = item.GetDisplayName(), at.X, at.Y,
                goods = item.GetPart<ContainerPart>()?.Contents.Select(o => new { o.ID, o.BlueprintName, n = o.GetPart<StackerPart>()?.StackCount ?? 1 }).ToArray(),
                spot = ready.cell == null ? null : $"{ready.cell.X},{ready.cell.Y}", aim = ready.key,
                steps = ready.cell == null ? null : visited[ready.cell] };
        }).ToArray();
        var pack = player.GetPart<InventoryPart>();
        File.WriteAllText(Path.Combine(Work, "survey-" + label + ".json"), JsonConvert.SerializeObject(new {
            label, zone = zone.ZoneID, origin.X, origin.Y, tick = state.TurnManager.TickCount,
            version = state.ZoneManager.Exploration?.Version, pack.MaxWeight,
            items = pack.Objects.Concat(pack.EquippedItems.Values).Select(o => new { o.ID, o.BlueprintName, armor = o.GetPart<ArmorPart>()?.AV, weight = o.GetPart<PhysicsPart>()?.Weight, n = o.GetPart<StackerPart>()?.StackCount ?? 1 }),
            places
        }, Formatting.Indented));
    }
}
