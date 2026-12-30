using System;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public class PeatWorksFogTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void WalkingFringeMatchesFreshSightIncludingEdgesAndRememberedJoins(bool cave)
        {
            var zone = new Zone(cave ? "Overworld.4.7.1" : "Overworld.4.7.0");
            var parent = new GameObject("Fringe test");
            try
            {
                using var atlas = cave ? null : new PeatWorksPalette();
                using var fog = new PeatWorksFog(parent.transform, atlas);
                fog.Begin(zone);
                foreach (var cell in zone.Cells)
                    cell.Explored = cell.IsVisible = true;
                fog.Present(zone);
                var dirty = new HashSet<int>();
                var prior = typeof(PeatWorksFog).GetField("drawn", BindingFlags.NonPublic | BindingFlags.Instance);
                var pixels = typeof(PeatWorksFog).GetField("pixels", BindingFlags.NonPublic | BindingFlags.Instance);
                for (int step = 0; step < 6; step++)
                {
                    dirty.Clear();
                    for (int y = 0; y < Zone.Height; y++)
                    for (int x = 0; x < Zone.Width; x++)
                    {
                        bool corner = (x == 0 || x == Zone.Width - 1) && (y == 0 || y == Zone.Height - 1);
                        if (!corner && (x * 13 + y * 7) % 11 != (step >= 4 ? 0 : step / 2)) continue;
                        var cell = zone.GetCell(x, y);
                        cell.Explored = step != 2;
                        cell.IsVisible = step >= 4;
                        fog.Observe(x, y, cave
                            ? step % 2 == 0 ? SeenTerrain.StoneWall : SeenTerrain.CaveBasin
                            : step % 2 == 0 ? SeenTerrain.Grass : SeenTerrain.Canal);
                        for (int j = Math.Max(0, y - 1); j <= Math.Min(Zone.Height - 1, y + 1); j++)
                        for (int i = Math.Max(0, x - 1); i <= Math.Min(Zone.Width - 1, x + 1); i++)
                            dirty.Add(j * Zone.Width + i);
                    }
                    fog.Present(zone, dirty);
                    var keys = (int[])prior.GetValue(fog);
                    foreach (int key in dirty)
                    {
                        int mask = 0;
                        for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            var cell = zone.GetCell(Mathf.Clamp(key % Zone.Width + dx, 0, Zone.Width - 1),
                                Mathf.Clamp(key / Zone.Width + dy, 0, Zone.Height - 1));
                            mask = (mask << 2) | (!cell.Explored ? 0 : cell.IsVisible ? 2 : 1);
                        }
                        Assert.AreEqual(mask, keys[key] & 0x3ffff);
                    }
                    using var fresh = new PeatWorksFog(parent.transform, atlas);
                    fresh.Begin(zone);
                    fresh.Present(zone);
                    var expected = (Color32[])pixels.GetValue(fresh);
                    var actual = (Color32[])pixels.GetValue(fog);
                    for (int i = 0; i < expected.Length; i++)
                    {
                        var a = actual[i];
                        var e = expected[i];
                        if (a.r != e.r || a.g != e.g || a.b != e.b || a.a != e.a)
                            Assert.Fail($"Step {step}, pixel {i} expected {e} and got {a}.");
                    }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
