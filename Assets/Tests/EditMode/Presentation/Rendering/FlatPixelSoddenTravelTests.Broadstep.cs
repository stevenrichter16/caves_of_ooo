using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        void LoadMarket()
        {
            zone=manager.GetZone(BroadstepPlan.ZoneID);
            manager.SetActiveZone(zone);
            Reveal(zone);
            Assert.AreSame(GroveVillage.Market,GroveVillage.Current(zone));
            foreach (var pos in zone.UpperLayout.Supports.Select(s=>s.Key))
            {
                var c=zone.GetCell(pos.x,pos.y,WalkLevel.Upper);
                c.Explored=c.IsVisible=true;
            }
        }

        [Test]
        public void BroadstepEveryCartHasItsOwnVisibleSliceAndAllTenPeopleKeepTheirOwnBodies()
        {
            LoadMarket();
            var site=GroveVillage.Market;
            var atlas=Resources.Load<Texture2D>(site.Atlas);
            Assert.True(atlas);
            Assert.AreEqual(512,atlas.width);
            Assert.AreEqual(384,atlas.height);
            Assert.AreEqual(1,atlas.mipmapCount);
            Assert.AreEqual(FilterMode.Point,atlas.filterMode);
            var frames=new HashSet<Rect>();
            int tall=0, people=0;
            foreach (var e in zone.GetAllEntities())
            {
                var c=zone.GetEntityCell(e);
                if (e.BlueprintName==site.FixtureID && c.Level==WalkLevel.Upper)
                {
                    var tile=world.VillageDeckPiece(c,e);
                    Assert.True(tile && tile.sprite,$"{c.X},{c.Y}");
                    var art=tile.sprite;
                    Assert.AreSame(atlas,art.texture);
                    Assert.True(frames.Add(art.rect));
                    bool canopy=site.RaisedCanopy(site.Mark(c.X,c.Y));
                    Assert.AreEqual(new Vector2(16,canopy ? 72 : 24),art.rect.size);
                    Assert.AreEqual(new Vector2(8,12),art.pivot);
                    if (canopy) tall++;
                }
                else if (GroveVillage.Home(e)==site)
                {
                    Assert.True(world.TryGetPresentationSubjectSprite(zone,e,c.X,c.Y,out var body,out _),e.BlueprintName);
                    Assert.AreSame(atlas,body.texture,e.BlueprintName);
                    Assert.True(frames.Add(body.rect));
                    Assert.AreEqual(new Vector2(16,24),body.rect.size);
                    people++;
                }
            }
            Assert.AreEqual(41,tall);
            Assert.AreEqual(10,people);
        }

        [Test]
        public void BroadstepDirtyBackRowShortensTheRightCanvasAndCannotLeaveADanglingCart()
        {
            LoadMarket();
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var deck=(Tilemap)Read(env,"upperObjects");
            var pos=new Vector3Int(28,Zone.Height-1-7,0);
            var home=zone.GetCell(28,7,WalkLevel.Upper);
            var cart=home.Objects.Single(e=>e.BlueprintName==GroveVillage.Market.FixtureID);
            var original=deck.GetSprite(pos);
            Assert.True(original);
            Assert.AreEqual(72,original.rect.height);
            var neighbour=deck.GetSprite(pos+Vector3Int.left);
            var far=zone.GetCell(28,5);
            far.IsVisible=false;
            paint.Dirty(28,5); paint.Step();
            var shorter=deck.GetSprite(pos);
            Assert.AreEqual(48,shorter.rect.height);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(shorter,deck.GetSprite(pos));
            var near=zone.GetCell(28,6);
            near.IsVisible=false;
            paint.Dirty(28,6); paint.Step();
            Assert.AreEqual(24,deck.GetSprite(pos).rect.height);
            near.IsVisible=far.IsVisible=true;
            paint.Dirty(28,5); paint.Dirty(28,6); paint.Step();
            Assert.AreSame(original,deck.GetSprite(pos));
            zone.GetCell(28,7).IsVisible=false;
            paint.Dirty(28,7); paint.Step();
            Assert.False(deck.GetSprite(pos));
            zone.GetCell(28,7).IsVisible=true;
            Assert.True(zone.RemoveEntity(cart));
            paint.Dirty(28,7); paint.Step();
            Assert.False(deck.GetSprite(pos));
            Assert.AreSame(neighbour,deck.GetSprite(pos+Vector3Int.left));
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(deck.GetSprite(pos));
        }

        [Test]
        public void BroadstepDawnReachesTheFarTreadsClothAndBankTogether()
        {
            LoadMarket();
            using var paint=new Paint(world,zone);
            var prior=TurnManager.Active;
            try
            {
                var clock=new TurnManager();
                var ticks=typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock,400);
                Assert.AreEqual(400,WorldClock.CurrentTick);
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var bank=(Tilemap)Read(env,"masonry");
                var steps=(Tilemap)Read(env,"streetSteps");
                var cloth=(Tilemap)Read(env,"upperObjects");
                Color At(Tilemap layer,int x,int y)
                {
                    var pos=new Vector3Int(x,Zone.Height-1-y,0);
                    Assert.True(layer.HasTile(pos),layer.name);
                    return layer.GetColor(pos);
                }
                Color[] Sample()=>new[]{At(bank,51,21),At(steps,62,20),At(cloth,28,7)};
                var previous=Sample();
                foreach(int tick in new[]{460,560,660,400})
                {
                    ticks.SetValue(clock,tick);
                    int step=PeatWorksRelief.LightStep(tick);
                    Assert.True(env.RelightsFold(zone,step));
                    env.SetFoldLight(zone,step,new HashSet<int>());
                    paint.Dirty(40,12);
                    Assert.False(paint.FullDirty);
                    paint.Step();
                    var next=Sample();
                    for(int i=0;i<next.Length;i++) Assert.AreNotEqual(previous[i],next[i],$"tick {tick} sample {i}");
                    paint.Renderer.MarkDirty();
                    paint.Step();
                    CollectionAssert.AreEqual(Sample(),next);
                    previous=next;
                }
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [TestCase(41,19,1,0)]
        [TestCase(8,11,1,0)]
        [TestCase(33,9,0,-1)]
        [TestCase(62,20,0,-1)]
        public void BroadstepCameraTravelsOneCellInEachDirectionWithoutTheStairLift(int x,int y,int dx,int dy)
        {
            LoadMarket();
            var player=Add("Player",x,y);
            using var paint=new Paint(world,zone);
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var map=paint.Renderer.GetComponent<Tilemap>();
            map.layoutGrid.cellSize=new Vector3(1,1.5f,1);
            var actors=new GameObject("Follow the treads").AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init((_,__,___)=>Color.white,map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                actors.CompleteFlatCellPass();
                Assert.True(actors.NearbyBody(zone,player));
                foreach (int sign in new[]{1,-1})
                {
                    Assert.True(MovementSystem.TryMove(player,zone,sign*dx,sign*dy));
                    Assert.AreEqual(sign==1?WalkLevel.Upper:WalkLevel.Ground,zone.LevelOf(player));
                    var expected=new Vector3(-dx*sign,dy*sign*1.5f,0);
                    Assert.Less(Vector3.Distance(expected,actors.CameraOffset(zone,player)),.001f);
                    float prior=expected.magnitude;
                    bool between=false;
                    for(int n=0; n<24; n++)
                    {
                        actors.AdvancePresentation(1f/60);
                        var delta=actors.CameraOffset(zone,player);
                        Assert.Less(Vector3.Cross(expected,delta).magnitude,.001f);
                        Assert.GreaterOrEqual(Vector3.Dot(expected,delta),-.001f);
                        Assert.LessOrEqual(delta.magnitude,prior+.001f);
                        between|=delta.magnitude>.08f && delta.magnitude<expected.magnitude-.08f;
                        prior=delta.magnitude;
                    }
                    Assert.True(between);
                    Assert.AreEqual(Vector3.zero,actors.CameraOffset(zone,player));
                }
            }
            finally
            {
                env.SetFlatActorObserver(null);
                Object.DestroyImmediate(actors.gameObject);
            }
        }

        [Test]
        public void BroadstepEachLightFollowsTheDisclosedUpperLampAndStopsOnRemoval()
        {
            LoadMarket();
            var grid=new GameObject("Sail light");
            try
            {
                using var air=new RegionalAtmosphere(grid.transform);
                var home=zone.GetCell(28,7,WalkLevel.Upper);
                var cart=home.Objects.Single(e=>e.BlueprintName==GroveVillage.Market.FixtureID);
                var lamp=cart.GetPart<LightSourcePart>();
                Assert.NotNull(lamp);
                air.Present(zone,9010,1,true);
                var mask=(Texture2D)Read(air,"mask");
                Color Beam(int x,int y) => mask.GetPixel(x,Zone.Height-1-y);
                Assert.Greater(Beam(28,7).r,.3f);
                Assert.AreEqual(24,Mathf.RoundToInt(255*(Beam(28,7).b-Beam(28,6).b)));
                Assert.Greater(Beam(52,18).r,.3f);
                var behind=zone.GetCell(28,6);
                behind.IsVisible=false;
                air.Present(zone,9010,2,true);
                Assert.Zero(Beam(28,7).r);
                behind.IsVisible=true;
                lamp.Enabled=false;
                air.Present(zone,9010,3,true);
                Assert.Zero(Beam(28,7).r);
                lamp.Enabled=true;
                air.Present(zone,9010,4,true);
                Assert.Greater(Beam(28,7).r,.3f);
                Assert.True(zone.RemoveEntity(cart));
                air.Present(zone,9010,5,true);
                Assert.Zero(Beam(28,7).r);
                Assert.Greater(Beam(52,18).r,.3f);
            }
            finally { Object.DestroyImmediate(grid); }
        }

        [Test]
        public void BroadstepDrawnWaterTracksTheFreeSpringAndOnlyTheSpring()
        {
            LoadMarket();
            using var paint=new Paint(world,zone);
            var source=zone.GetCell(6,8).Objects.Single(e=>e.BlueprintName=="GroveSeep");
            var water=source.GetPart<LiquidPoolPart>();
            paint.Step();
            var wet=paint.At(6,8);
            Assert.True(wet);
            Assert.AreSame(Resources.Load<Texture2D>(GroveVillage.Market.Atlas),wet.sprite.texture);
            var stones=paint.At(5,8);
            water.Volume=0;
            paint.Dirty(6,8); paint.Step();
            Assert.AreNotSame(wet,paint.At(6,8));
            Assert.AreSame(stones,paint.At(5,8));
            water.Volume=7;
            paint.Dirty(6,8); paint.Step();
            Assert.AreSame(wet,paint.At(6,8));
            zone.RemoveEntity(source);
            paint.Dirty(6,8); paint.Step();
            Assert.AreNotSame(wet,paint.At(6,8));
        }
    }
}
