using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        const string Quay = SumpholdCompositionPlan.ZoneID;

        [TestCase("Floor")]
        [TestCase("RoadStone")]
        [TestCase("StoneFloor")]
        [TestCase("WaterPuddle")]
        public void QuaySurfacePreservesSubstrateAndRequiresTown(string name)
        {
            zone=Attach(Quay);
            if (name=="WaterPuddle") Add("Floor");
            var owner=Add(name);
            var view=View();
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.GroundAt(X,Y)),name);
            Assert.AreSame(owner,View().Owner);
            Assert.AreEqual(view.GroundKind,View().GroundKind);
            Assert.AreEqual(view.BlocksMovement,View().BlocksMovement);
            if (name=="WaterPuddle")
            {
                var pool=owner.GetPart<LiquidPoolPart>();
                Assert.AreEqual(120,pool.Volume);
                pool.Volume=0;
                paint.Dirty(X,Y); paint.Step();
                Assert.AreNotEqual(FlatPixelGreyboxGround.Water,View().GroundKind);
            }
            manager.WorldMap.GetPOI(15,6).Profile="Other";
            paint.Dirty(X,Y); paint.Step();
            Assert.False(PeatArt(paint.GroundAt(X,Y)));
        }

        [TestCase("Shrine")]
        [TestCase("Crate")]
        [TestCase("WoodenBarrel")]
        [TestCase("Oven")]
        [TestCase("Bed")]
        [TestCase("Chair")]
        [TestCase("WatchLantern")]
        [TestCase("SariSnake")]
        [TestCase("BoatFrame")]
        [TestCase("TollRolls")]
        [TestCase("Well")]
        [TestCase("StairsDown")]
        [TestCase("SandstoneWall")]
        [TestCase("Duckboard")]
        [TestCase("Reeds")]
        [TestCase("PeatBank")]
        public void QuayFixtureRequiresVisibleSourceAndClearsOnRemoval(string bp)
        {
            zone=Attach(Quay);
            Add("Floor"); var owner=Add(bp);
            using var paint=new Paint(world,zone);
            paint.Step();
            var shown=paint.At(X,Y);
            Assert.True(PeatArt(shown),bp);
            Assert.AreSame(owner,View().Owner);
            owner.GetPart<RenderPart>().VisualVariant="foreign";
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(shown,paint.At(X,Y));
            owner.GetPart<RenderPart>().VisualVariant=null;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(shown,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y); paint.Step();
            var before=FogCell(paint);
            Assert.AreNotSame(shown,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(X,Y); paint.Step();
            CollectionAssert.AreEqual(before,FogCell(paint));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(shown,paint.At(X,Y));
        }

        [Test] public void QuayKeepsAnIndependentHazardAndAnItemOverWater()
        {
            zone=Attach(Quay); Add("Floor"); var pool=Add("WaterPuddle");
            zone.TileState.AddCharge(X,Y,1);
            var state=zone.TileState.ToSaveString();
            using var paint=new Paint(world,zone);
            paint.Step();
            var water=paint.GroundAt(X,Y);
            Assert.True(PeatArt(water));
            Assert.AreSame(CP437TilesetGenerator.GetTile('*'),paint.Mark);
            var item=Add("Dagger");
            item.GetPart<RenderPart>().RenderLayer=100;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(item,View().Owner);
            Assert.AreSame(water,paint.GroundAt(X,Y));
            Assert.AreSame(CP437TilesetGenerator.GetTile('*'),paint.Mark);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.AreEqual(120,pool.GetPart<LiquidPoolPart>().Volume);
        }

        [Test] public void QuayWellRimAndWorldReaderAgreeWhenEmpty()
        {
            zone=Attach(Quay); Add("Floor");
            var well=Add("Well");
            using var paint=new Paint(world,zone);paint.Step();
            var full=paint.At(X,Y);
            well.GetPart<WellPart>().Stock=0;
            paint.Dirty(X,Y);paint.Step();
            var dry=paint.At(X,Y);
            Assert.AreNotSame(full,dry);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,well,X,Y,out var sprite,out _));
            Assert.AreSame(dry.sprite,sprite);
            Assert.AreEqual(0,well.GetPart<WellPart>().Stock);
        }

        [Test] public void QuayBoardsFollowCurrentLayoutUnderACreature()
        {
            zone=Attach(Quay); Add("Floor"); Add("Floor",X+1,Y);
            var board=Add("Duckboard");
            using var paint=new Paint(world,zone);
            paint.Step();
            var end=paint.At(X,Y);
            var joined=Add("Duckboard",X+1,Y);
            paint.Dirty(X+1,Y); paint.Step();
            var attached=paint.At(X,Y);
            Assert.True(PeatArt(attached));
            Assert.AreNotSame(end,attached);
            var p=Add("Player"); p.GetPart<RenderPart>().RenderLayer=100;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(p,View().Owner);
            Assert.AreSame(attached,paint.DecorationAt(X,Y));
            Assert.True(zone.RemoveEntity(joined));
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(end,paint.DecorationAt(X,Y));
            Assert.True(zone.RemoveEntity(board));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(end,paint.DecorationAt(X,Y));
        }
    }
}
