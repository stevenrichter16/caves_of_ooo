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
        [Test]
        public void GroveSecondWalkMistMatchesEveryUncachedPixelAcrossAnUnmarkedVisit()
        {
            var parent = new GameObject("Woodland mist");
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var grades = typeof(PeatWorksFog).GetField("groveMemory",flags);
            try
            {
                using var atlas = new PeatWorksPalette();
                using var fog = new PeatWorksFog(parent.transform,atlas);
                var surfaces = new[] { SeenTerrain.Grass, SeenTerrain.Unknown, SeenTerrain.StoneWall,
                    SeenTerrain.StoneFloor, SeenTerrain.Track, SeenTerrain.Grass };
                for (int visit=0; visit<3; visit++)
                {
                    var zone = new Zone(visit==2 ? "Overworld.7.3.0" : "Overworld.0.5.0");
                    bool marked = visit!=1;
                    fog.Begin(zone,markedGrove:marked);
                    if (marked) Assert.NotNull(grades.GetValue(fog));
                    Assert.AreEqual(marked,typeof(PeatWorksFog).GetField("woodland",flags).GetValue(fog));
                    for (int step=0; step<6; step++)
                    {
                        foreach (var cell in zone.Cells)
                        {
                            int i = cell.Y*Zone.Width+cell.X;
                            cell.Explored = step==5 || (step>0 && (i*23+cell.Y*7+visit)%5<step+1);
                            cell.IsVisible = cell.Explored && (i+2*cell.Y+step)%4<2;
                            if (cell.IsVisible)
                                fog.Observe(cell.X,cell.Y,surfaces[(i+step+visit)%surfaces.Length]);
                        }
                        fog.Present(zone);
                        using var reference = new PeatWorksFog(parent.transform,atlas);
                        reference.Begin(zone);
                        reference.Present(zone);
                        // Compare the actual submitted texture on both paths.
                        var expected = reference.Veil.GetPixelData<Color32>(0);
                        var actual = fog.Veil.GetPixelData<Color32>(0);
                        Assert.AreEqual(expected.Length,actual.Length);
                        for (int i=0; i<expected.Length; i++)
                        {
                            var a=actual[i];
                            var e=expected[i];
                            if (a.r!=e.r || a.g!=e.g || a.b!=e.b || a.a!=e.a)
                                Assert.Fail($"Visit {visit}, step {step}, pixel {i} expected {e} and got {a}.");
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void CachedSaltHazeMatchesUncachedMaterialAtTheEdgeAndAcrossVisits()
        {
            var parent=new GameObject("Salt memory test");
            const BindingFlags flags=BindingFlags.NonPublic | BindingFlags.Instance;
            var pixels=typeof(PeatWorksFog).GetField("pixels",flags);
            var grades=typeof(PeatWorksFog).GetField("saltMemory",flags);
            var surfaces=new[]
            {
                SeenTerrain.Sand,SeenTerrain.SaltPlate,SeenTerrain.SaltWater,SeenTerrain.RuinStone,
                SeenTerrain.PackedTrail,SeenTerrain.DryClay,SeenTerrain.Shingle,SeenTerrain.SaltFlat,
                SeenTerrain.Paving,SeenTerrain.Court,SeenTerrain.Dune,SeenTerrain.Unknown,
                SeenTerrain.DesertWall,SeenTerrain.GuestWall,SeenTerrain.OasisPool
            };
            try
            {
                using var atlas=new BeatingRelief(parent.transform);
                var fog=atlas.Fog;
                for (int visit=0;visit<2;visit++)
                {
                    var zone=new Zone(visit==0 ? "Overworld.19.12.0" : "Overworld.9.16.0");
                    fog.Begin(zone);
                    Assert.NotNull(grades.GetValue(fog));
                    for (int step=0;step<7;step++)
                    {
                        foreach (var cell in zone.Cells)
                        {
                            int i=cell.X+Zone.Width*cell.Y;
                            cell.Explored=step%3!=1 || (i+step)%17!=0;
                            cell.IsVisible=cell.Explored && (i+3*cell.Y+step)%5==0;
                            fog.Observe(cell.X,cell.Y,step==0 ? SeenTerrain.Sand :
                                surfaces[(cell.X/3+cell.Y/2+step*3+visit)%surfaces.Length]);
                        }
                        fog.Present(zone);
                        using var reference=new PeatWorksFog(parent.transform,null,atlas);
                        reference.Begin(zone);
                        grades.SetValue(reference,null);
                        reference.Present(zone);
                        var expected=(Color32[])pixels.GetValue(reference);
                        var actual=(Color32[])pixels.GetValue(fog);
                        for (int i=0;i<expected.Length;i++)
                        {
                            var a=actual[i];
                            var e=expected[i];
                            if (a.r!=e.r || a.g!=e.g || a.b!=e.b || a.a!=e.a)
                                Assert.Fail($"Visit {visit}, step {step}, pixel {i} expected {e} and got {a}.");
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }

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
