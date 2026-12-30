using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine;

// This partial and the sight hook live entirely in the disposable player.
// Finish all gameplay views before revealing anything, even on a revisit.
public sealed partial class GroveDepthFilm
{
    // Only the location table can opt into another seed. Preserve the
    // reference world for ordinary trials, films and performance checks.
    public static int ViewSeed =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COO_GROVE_FILM")) &&
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COO_GROVE_VIEWS")) &&
        string.IsNullOrEmpty(Environment.GetEnvironmentVariable("COO_STUDY")) &&
        int.TryParse(Environment.GetEnvironmentVariable("COO_GROVE_VIEW_SEED"), out int seed)
            ? seed : 65;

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
        if (world.WorldSeed != ViewSeed || !File.Exists(visits))
        {
            Reject("Expected a visit table for seed " + ViewSeed);
            yield break;
        }
        File.WriteAllText(Path.Combine(output, "seed.txt"), world.WorldSeed.ToString());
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
        string focus = Environment.GetEnvironmentVariable("COO_GROVE_LOOK");
        int lookX = -1, lookY = -1;
        if (!string.IsNullOrEmpty(focus))
        {
            var xy = focus.Split(',');
            if (marks.Count != 1 || xy.Length != 2 || !int.TryParse(xy[0], out lookX) ||
                !int.TryParse(xy[1], out lookY) || (uint)lookX >= Zone.Width || (uint)lookY >= Zone.Height)
            {
                Reject("Look needs one camera mark and one x,y coordinate");
                yield break;
            }
        }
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
                // A one-stop table revisits the cell under the traveler in survey mode.
                if (ground.BlocksMovement(input.PlayerEntity) || ground.IsFoundation || ground.IsInterior ||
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
                    if (Survey || lookX < 0) continue;
                    // Exercise the real Look cursor after the neutral shot.
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var owner = typeof(InputHandler);
                    if (zone.GetCell(lookX, lookY) is not { IsVisible: true, Explored: true } ||
                        !(bool)owner.GetMethod("EnterLookMode", flags).Invoke(input, null))
                    {
                        Reject("The selected object was not in sight");
                        yield break;
                    }
                    owner.GetMethod("MoveLookCursor", flags).Invoke(input, new object[] { lookX - point.x, lookY - point.y });
                    for (int k = 0; k < 6; k++) yield return null;
                    yield return end;
                    var cursor = (WorldCursorState)owner.GetField("_worldCursorState", flags).GetValue(input);
                    if (!cursor.Active || cursor.X != lookX || cursor.Y != lookY || WorldClock.CurrentTick != tick)
                    {
                        Reject("Look moved off the requested cell");
                        yield break;
                    }
                    shot = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(output, $"{point.id}-look-{tick}.png"), shot.EncodeToPNG());
                    Destroy(shot);
                    owner.GetMethod("ExitLookMode", flags).Invoke(input, null);
                }
            }
        }
        Survey = false;
        viewsComplete = true;
    }
}
