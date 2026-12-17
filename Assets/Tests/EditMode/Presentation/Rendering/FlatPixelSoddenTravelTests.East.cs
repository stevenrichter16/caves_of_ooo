using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        const string OilCut = "Overworld.16.6.0";

        void AtOilCut()
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,2,true);
            zone=Attach(OilCut);
            Assert.True(FlatPixelSoddenTravelCatalog.IsSupportedZone(zone));
        }

        [TestCase("Reedfrog")]
        [TestCase("Viper")]
        [TestCase("Greatdew")]
        [TestCase("HollowLog")]
        [TestCase("Sack")]
        [TestCase("Crate")]
        [TestCase("Player")]
        [TestCase("Reeds")]
        public void EastCutSubjectStaysOnTheVisiblePhysicalObject(string bp)
        {
            AtOilCut();
            Add("Grass");var owner=Add(bp);
            using var paint=new Paint(world,zone);paint.Step();
            var shown=paint.At(X,Y);
            Assert.True(PeatArt(shown),bp);
            Assert.AreSame(owner,View().Owner);
            if (bp is "Reedfrog" or "Viper" or "Greatdew" or "HollowLog" or "Sack")
            {
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                Assert.True(env.TryGetFlatSubjectSprite(zone,owner,X,Y,out var sprite,out _));
                Assert.AreSame(shown.sprite,sprite);
                owner.GetPart<RenderPart>().VisualID="special";
                paint.Dirty(X,Y);paint.Step();
                Assert.AreNotSame(shown,paint.At(X,Y));
                owner.GetPart<RenderPart>().VisualID=null;
                paint.Dirty(X,Y);paint.Step();
                Assert.AreSame(shown,paint.At(X,Y));
            }
            zone.GetCell(X,Y).IsVisible=false;paint.Dirty(X,Y);paint.Step();
            var memory=FogCell(paint);
            Assert.AreNotSame(shown,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(X,Y);paint.Step();
            CollectionAssert.AreEqual(memory,FogCell(paint));
            zone.GetCell(X,Y).IsVisible=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(shown,paint.At(X,Y));
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
        }

        [Test] public void EastCutKeepsTheTravelerInFrontAndRestoresThePlantOnStepOff()
        {
            AtOilCut();Add("Grass");Add("Grass",X+1,Y);
            var trap=Add("Greatdew");
            using var paint=new Paint(world,zone);paint.Step();
            var fan=paint.At(X,Y);
            var player=Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(player,View().Owner);
            Assert.AreNotSame(fan,paint.At(X,Y));
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
            Assert.AreSame(zone.GetCell(X,Y),zone.GetEntityCell(trap));
            Assert.True(zone.MoveEntity(player,X+1,Y));
            paint.Dirty(X,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(fan,paint.At(X,Y));
        }

        [Test] public void EastCutCargoDoesNotGetAnIdentifierInTheArtwork()
        {
            AtOilCut();Add("Grass");Add("Grass",X+1,Y);
            var bag=Add("Sack");
            Add("Sack",X+1,Y);
            using var paint=new Paint(world,zone);paint.Step();
            var plain=paint.At(X+1,Y);
            bag.RemovePart(bag.GetPart<ContainerPart>());
            bag.GetPart<PhysicsPart>().Takeable=true;
            bag.AddPart(new RegionalCargoPart());
            bag.GetPart<RenderPart>().DisplayName="sealed lamp-oil consignment";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(plain,paint.At(X,Y));
        }

        [Test] public void EastCutOnlyBorrowsDryGrassForAnActualVisibleGreatdew()
        {
            AtOilCut();Add("Grass");
            var trap=Add("Greatdew");
            Assert.True(View().LocalGround);
            trap.GetPart<RenderPart>().VisualID="different";
            Assert.False(View().LocalGround);
            trap.GetPart<RenderPart>().VisualID=null;
            Add("MirePool");
            Assert.False(View().LocalGround);
        }

        [Test] public void EastCutBankAndWaterAreDistinctWithoutChangingTheShore()
        {
            AtOilCut();
            var ground=Add("Grass");
            Add("Grass",X+1,Y);var water=Add("MirePool",X+1,Y);
            using var paint=new Paint(world,zone);paint.Step();
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
            Assert.True(PeatArt(paint.At(X+1,Y)));
            Assert.AreNotSame(paint.GroundAt(X,Y),paint.At(X+1,Y));
            Assert.AreSame(ground,zone.GetCell(X,Y).GetTopVisibleObject());
            Assert.AreSame(water,zone.GetCell(X+1,Y).GetTopVisibleObject());
        }
    }
}
