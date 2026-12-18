using System;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CompostingFieldLayoutTests
    {
        EntityFactory factory;
        [OneTimeSetUp] public void Load() => factory = GrovelandsCompositionTests.Factory();

        static IEnumerable<Cell> Find(Zone z, string name) =>
            z.GetAllEntities().Where(e => e.BlueprintName == name).Select(z.GetEntityCell);

        static HashSet<(int,int)> Rows(Zone z) =>
            new HashSet<(int,int)>(Find(z, "CompostRow").Select(c => (c.X, c.Y)));

        [TestCase(65)]
        [TestCase(90)]
        [TestCase(-124)]
        [TestCase(17)]
        public void FinishedFieldsKeepConnectedRowsOpenAndFindsLimited(int seed)
        {
            var m = OverworldZoneManager.CreateDetached(factory, seed, true);
            int count = 0, close = 0, baskets = 0;
            for (int wx = 0; wx < WorldMap.Width; wx++)
            for (int wy = 0; wy < WorldMap.Height; wy++)
            {
                var id = WorldMap.ToZoneID(wx, wy);
                if (!GrovelandsCompositionPlan.IsWildernessZone(id) || m.WorldMap.GetPOI(wx, wy) != null ||
                    FormationSelector.For(BiomeType.Grovelands, id) != Formation.CompostingField) continue;
                var p = GrovelandsCompositionPlan.Create(id, seed);
                var z = m.GetZone(id);
                var rows = Rows(z);
                count++;
                Assert.That(rows.Count, Is.InRange(32, 125), id);
                foreach (var (x,y) in rows)
                {
                    Assert.False(p.IsApproach(x,y), id);
                    Assert.True(rows.Contains((x-1,y)) || rows.Contains((x+1,y)), id+" lone row at "+x+","+y);
                }
                var finds = Find(z,"CompostCache").ToList();
                Assert.That(finds.Count, Is.InRange(2,4), id);
                Assert.True(finds.All(c => rows.Contains((c.X,c.Y))), id);
                foreach (var basket in Find(z,"WovenBasket").Concat(Find(z,"Sack")))
                {
                    baskets++;
                    if (rows.Any(r => Math.Abs(r.Item1-basket.X)+Math.Abs(r.Item2-basket.Y)<=4)) close++;
                }
            }
            TestContext.WriteLine($"Finished fields {count}, baskets near rows {close}/{baskets}");
            Assert.Positive(count);
            Assert.GreaterOrEqual(close, baskets/2);
        }

        [TestCase(6,2,false)]
        [TestCase(0,4,true)]
        public void AWorkingSquareAndACrossAisleGiveDifferentWalks(int wx,int wy,bool square)
        {
            var z = new Zone(WorldMap.ToZoneID(wx,wy));
            var terrain = new GrovelandsCompositionBuilder(65);
            Assert.True(terrain.BuildZone(z,factory,new Random(3)));
            Assert.True(new GrovelandsFormationBuilder { Composition = terrain }.BuildZone(z,factory,new Random(3)));
            var p = terrain.Plan;
            var rows = Rows(z);
            int cx = p.FocalX, cy = Math.Max(10, Math.Min(14, p.FocalY));
            for (int y = cy-5; y<=cy+5; y++)
            for (int x = cx-1; x<=cx+1; x++)
            {
                Assert.False(z.GetCell(x,y).BlocksMovement());
                Assert.False(rows.Contains((x,y)));
            }
            int near = rows.Count(r => Math.Abs(r.Item1-cx)<=7 && Math.Abs(r.Item2-cy)<=5);
            if (square) Assert.Zero(near);
            else Assert.GreaterOrEqual(near, 6);
            Assert.True(rows.All(r => !z.GetCell(r.Item1,r.Item2).BlocksMovement()));
            Assert.True(rows.Any(r => r.Item1<cx-8) && rows.Any(r => r.Item1>cx+8));
        }
    }
}
