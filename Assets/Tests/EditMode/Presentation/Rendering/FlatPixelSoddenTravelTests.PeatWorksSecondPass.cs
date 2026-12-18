using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test] public void PeatWorksFullPaintReleasesOwnersAndMatchesTheNextDirtyCell()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass");
            var tree = Add("DeadTree");
            using var paint = new Paint(world,zone);
            paint.Step();
            var root = paint.At(X,Y);
            Assert.True(PeatArt(root));
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.IsNull(Read(env,"_collectWorks"));
            var cells = (FlatPixelGreyboxCell[])Read(env,"_worksPaint");
            Assert.IsNull(cells[Y * Zone.Width + X].Owner);
            Assert.True(zone.RemoveEntity(tree));
            var occupant = Add("MawToad");
            paint.Dirty(X,Y);
            paint.Step();
            var body = paint.At(X,Y);
            Assert.True(PeatArt(body));
            Assert.AreNotSame(root,body);
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreSame(body,paint.At(X,Y));
            Assert.AreSame(occupant,View().Owner);
        }

        [Test] public void PeatWorksTwilightRecolorsTheSameTileAtRest()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass");
            using var paint = new Paint(world,zone);
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                var ticks = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock,11 * WorldClock.DayLengthTicks / 24);
                paint.Step();
                var tile = paint.GroundAt(X,Y);
                var sprite = tile.sprite;
                int x = (int)sprite.rect.center.x, y = (int)sprite.rect.center.y;
                var before = sprite.texture.GetPixel(x,y);
                ticks.SetValue(clock,13 * WorldClock.DayLengthTicks / 24);
                paint.Step();
                Assert.AreSame(tile,paint.GroundAt(X,Y));
                Assert.Less(sprite.texture.GetPixel(x,y).r,before.r);
                ticks.SetValue(clock,25 * WorldClock.DayLengthTicks / 24);
                paint.Step();
                Assert.AreEqual(before,sprite.texture.GetPixel(x,y));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test] public void PeatWorksTreesHaveDistinctProfilesAndStableRoots()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            var profiles = new HashSet<Tile>();
            for (int x=1;x<Zone.Width-1;x+=3) Add("DeadTree",x,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            for (int x=1;x<Zone.Width-1;x+=3)
            {
                var tile = paint.At(x,Y);
                Assert.True(PeatArt(tile));
                profiles.Add(tile);
                Assert.True(zone.GetCell(x,Y).BlocksMovement());
                Assert.False(zone.GetCell(x-1,Y).BlocksMovement());
            }
            Assert.GreaterOrEqual(profiles.Count,4);
            var first = paint.At(1,Y);
            paint.Dirty(1,Y); paint.Step();
            Assert.AreSame(first,paint.At(1,Y));
        }

        [Test] public void PeatWorksTwilightIsGradualBothWaysAndWrapsAtDawn()
        {
            var type = typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief");
            var level = type.GetMethod("LightStep",Static);
            Assert.NotNull(level);
            int At(int tick) => (int)level.Invoke(null,new object[]{tick});
            const int band = WorldClock.BandLengthTicks;
            Assert.AreEqual(0,At(band));
            Assert.GreaterOrEqual(At(3 * band),12);
            Assert.AreEqual(At(0),At(4 * band));
            for (int i=band; i<5 * band; i+=10)
            {
                int change = At(i+10)-At(i);
                Assert.That(change,Is.InRange(i<3 * band?0:-1,i<3 * band?1:0));
            }
            Assert.Greater(At(2 * band),At(band));
            Assert.Less(At(2 * band),At(3 * band));
        }

        [TestCase("SariSnake")]
        [TestCase("MawToad")]
        [TestCase("Player")]
        public void PeatWorksNewBodiesKeepTheActualOwnerAndDisappearInFog(string blueprint)
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass");
            var owner=Add(blueprint);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.AreSame(owner,View().Owner);
            Assert.True(PeatArt(paint.At(X,Y)));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
        }

        [Test] public void PeatWorksShorelineBreaksUpLongEdgesButStaysConnected()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            for(int x=1;x<Zone.Width-1;x++) Add("MirePool",x,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var tiles=new HashSet<Tile>();
            for(int x=2;x<Zone.Width-2;x++) tiles.Add(paint.At(x,Y));
            Assert.Greater(tiles.Count,8);
            var same=paint.At(X-1,Y);
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(same,paint.At(X-1,Y));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(same,paint.At(X-1,Y));
        }
    }
}
