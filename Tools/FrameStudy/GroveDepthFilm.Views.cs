using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CavesOfOoo.Core;
using UnityEngine;

// This partial and the sight hook live entirely in the disposable player.
// Finish all gameplay views before revealing anything, even on a revisit.
public sealed partial class GroveDepthFilm
{
    public static bool Survey { get; private set; }
    bool viewsComplete;

    public static void Reveal(Zone zone)
    {
        foreach (var c in zone.Cells) c.IsVisible = c.Explored = true;
        if (zone.UpperLayout != null)
            foreach (var c in zone.UpperCells) c.IsVisible = c.Explored = true;
    }

    void Reject(string message)
    {
        Debug.LogError("[GroveDepthFilm] " + message);
        Application.Quit(3);
    }

    IEnumerator Views(string visits)
    {
        var world = (OverworldZoneManager)input.ZoneManager;
        if (world.WorldSeed != 65 || !File.Exists(visits))
        {
            Reject("Expected a seed-65 visit table");
            yield break;
        }
        var marks = new List<(string id, int x, int y)>();
        var ids = new HashSet<string>();
        foreach (var row in File.ReadLines(visits))
        {
            var cell = row.Split('\t');
            if (cell[0] == "zone") continue;
            var address = cell[0].Split('.');
            if (cell.Length < 3 || address.Length != 3 || address[2] != "0" ||
                !int.TryParse(address[0], out int col) || col < 0 || col >= WorldMap.Width ||
                !int.TryParse(address[1], out int line) || line < 0 || line >= WorldMap.Height ||
                world.WorldMap.GetBiome(col,line) != BiomeType.Grovelands ||
                !int.TryParse(cell[1], out int x) || x < 0 || x >= Zone.Width ||
                !int.TryParse(cell[2], out int y) || y < 0 || y >= Zone.Height ||
                !ids.Add(cell[0]) || cell[0] != $"{col}.{line}.0")
            {
                Reject("Invalid camera mark " + row);
                yield break;
            }
            marks.Add((cell[0],x,y));
        }
        if (marks.Count == 0) { Reject("Empty visit table"); yield break; }
        var end = new WaitForEndOfFrame();
        using var record = new StreamWriter(Path.Combine(output, "visits.tsv"));
        record.WriteLine("zone\tx\ty\tview\ttick\tvisible\tfile");
        foreach (var view in new[]{"player","survey"})
        {
            Survey = view == "survey";
            if (Survey) input.CameraFollow.StepGameplayZoom(false);
            foreach (var point in marks)
            {
                site = point;
                var zone = world.GetZone("Overworld." + point.id);
                var ground = zone.GetCell(point.x,point.y);
                if (ground.BlocksMovement() || ground.IsFoundation || ground.IsInterior ||
                    zone.GetCell(point.x,point.y,WalkLevel.Upper) != null)
                {
                    Reject("The mark is no longer clear in " + point.id);
                    yield break;
                }
                foreach (int tick in new[]{3010,9010})
                {
                    Enter(tick, walking:false);
                    for (int k = 0; k < 15; k++) yield return null;
                    yield return end;
                    int visible = 0;
                    foreach (var c in zone.Cells) if (c.IsVisible) ++visible;
                    if (input.CurrentZone != zone || zone.GetEntityCell(input.PlayerEntity) != ground ||
                        WorldClock.CurrentTick != tick || !ground.IsVisible ||
                        Survey && visible != Zone.Width * Zone.Height)
                    {
                        Reject("Wrong zone, time, position or sight in " + point.id);
                        yield break;
                    }
                    string file = $"{point.id}-{view}-{tick}.png";
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(output,file),shot.EncodeToPNG());
                    Destroy(shot);
                    record.WriteLine($"{point.id}\t{point.x}\t{point.y}\t{view}\t{tick}\t{visible}\t{file}");
                }
            }
        }
        Survey = false;
        viewsComplete = true;
    }
}
