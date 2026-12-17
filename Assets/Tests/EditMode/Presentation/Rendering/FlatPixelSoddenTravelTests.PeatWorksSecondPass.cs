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
        [Test] public void PeatWorksExposedBankEndsOnlyJoinVisibleNeighbors()
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("PeatBank");
            using var paint = new Paint(world,zone);
            paint.Step();
            var end = paint.At(X,Y);
            Assert.True(PeatArt(end));
            Add("PeatBank",X+1,Y);
            paint.Dirty(X+1,Y);
            paint.Step();
            Assert.AreNotSame(end,paint.At(X,Y));
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y);
            paint.Step();
            Assert.AreSame(end,paint.At(X,Y));
            Assert.True(zone.GetCell(X,Y).BlocksMovement());
        }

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
                ticks.SetValue(clock,550);
                paint.Step();
                var tile = paint.GroundAt(X,Y);
                var sprite = tile.sprite;
                int x = (int)sprite.rect.center.x, y = (int)sprite.rect.center.y;
                var before = sprite.texture.GetPixel(x,y);
                ticks.SetValue(clock,650);
                paint.Step();
                Assert.AreSame(tile,paint.GroundAt(X,Y));
                Assert.Less(sprite.texture.GetPixel(x,y).r,before.r);
                ticks.SetValue(clock,1250);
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
            Assert.AreEqual(0,At(300));
            Assert.GreaterOrEqual(At(900),12);
            Assert.AreEqual(At(0),At(1200));
            for (int i=300;i<1500;i+=10)
            {
                int change = At(i+10)-At(i);
                Assert.That(change,Is.InRange(i<900?0:-1,i<900?1:0));
            }
            Assert.Greater(At(600),At(300));
            Assert.Less(At(600),At(900));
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
