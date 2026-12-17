using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        void EnterWoodland()
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,2,true);
            zone=Attach("Overworld.16.5.0");
            Assert.AreEqual(Formation.DrownedCopse,FormationSelector.For(BiomeType.Sodden,zone.ZoneID));
            Assert.True(FlatPixelSoddenTravelCatalog.IsSupportedZone(zone));
        }

        [Test] public void WoodlandTrunkCrownAndReflectionLeaveTogether()
        {
            EnterWoodland();
            for(int dy=-2;dy<=2;dy++) for(int dx=-1;dx<=1;dx++)
            {
                Add("Grass",X+dx,Y+dy);
                zone.TileState.WriteCoating(X+dx,Y+dy,"water",ZoneTileState.Permanent);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var clear=paint.GroundAt(X,Y+1);
            var tree=Add("DeadTree");paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(tree,View().Owner);
            Assert.True(PeatArt(paint.At(X,Y)),"trunk");
            Assert.True(PeatArt(clear),"water");
            Assert.True(PeatArt(paint.DecorationAt(X,Y-1)),"crown");
            Assert.AreNotSame(clear,paint.GroundAt(X,Y+1),"reflection");
            var player=Add("Player",X,Y-1);
            paint.Dirty(X,Y-1);paint.Step();
            Assert.AreSame(player,View(X,Y-1).Owner);
            Assert.AreNotSame(paint.DecorationAt(X,Y-1),paint.At(X,Y-1));
            Assert.True(zone.RemoveEntity(player));
            zone.GetCell(X,Y).IsVisible=false;paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y-1));
            Assert.AreSame(clear,paint.GroundAt(X,Y+1));
            zone.GetCell(X,Y).IsVisible=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(clear,paint.GroundAt(X,Y+1));
            Assert.True(zone.RemoveEntity(tree));paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y-1));
            Assert.AreSame(clear,paint.GroundAt(X,Y+1));
            Assert.AreEqual(FlatPixelGreyboxGround.Water,View().GroundKind);
            Assert.IsNull(paint.MarkAt(X,Y));
        }

        [Test] public void WoodlandAcidFollowsDisclosedNeighborsAndPreservesChargeAndCover()
        {
            EnterWoodland();
            Add("Grass");Add("Grass",X+1,Y);
            var acid=Add("AcidPool");
            using var paint=new Paint(world,zone);paint.Step();
            Assert.True(View().RepresentedAcid);
            var single=paint.At(X,Y);Assert.True(PeatArt(single));
            var other=Add("AcidPool",X+1,Y);paint.Dirty(X+1,Y);paint.Step();
            var pair=paint.At(X,Y);Assert.AreNotSame(single,pair);
            zone.GetCell(X+1,Y).IsVisible=false;paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(single,paint.At(X,Y));
            zone.GetCell(X+1,Y).IsVisible=true;
            other.GetPart<RenderPart>().VisualID="different";paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(single,paint.At(X,Y));
            other.GetPart<RenderPart>().VisualID=null;
            var frog=Add("Bandfrog");zone.TileState.AddCharge(X,Y,1);
            string state=zone.TileState.ToSaveString();
            paint.Dirty(X,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(frog,View().Owner);
            Assert.AreSame(pair,paint.DecorationAt(X,Y));
            Assert.NotNull(paint.MarkAt(X,Y));
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            Assert.True(zone.RemoveEntity(frog));
            Assert.True(zone.TileState.RemoveCoating(X,Y,"acid"));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(acid,View().Owner);
            Assert.False(View().RepresentedAcid);
            Assert.AreNotSame(pair,paint.At(X,Y));
        }

        [Test] public void WoodlandLargeRepaintKeepsUnsubmittedNeighborsAndReleasesOwners()
        {
            EnterWoodland();Add("Grass");Add("Grass",X+1,Y);
            var tree=Add("DeadTree",X+1,Y);
            using var paint=new Paint(world,zone);paint.Step();
            var before=paint.At(X+1,Y);
            Assert.True(PeatArt(before));
            Assert.True(zone.RemoveEntity(tree));
            var frog=Add("Bandfrog",X+1,Y);
            // Only the cell to the west and unrelated cells are submitted.
            for (int i=0;i<40;i++) paint.Dirty(i,0);
            paint.Dirty(X,Y);paint.Step();
            var shown=paint.At(X+1,Y);
            Assert.True(PeatArt(shown));Assert.AreNotSame(before,shown);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.IsNull(Read(env,"_collectWorks"));
            foreach(var cell in (FlatPixelGreyboxCell[])Read(env,"_worksPaint")) Assert.IsNull(cell.Owner);
            paint.Renderer.MarkDirty();paint.Step();
            Assert.AreSame(shown,paint.At(X+1,Y));Assert.AreSame(frog,View(X+1,Y).Owner);
        }

        [Test] public void WoodlandFallenBeamLeavesItsWaterAndRespectsAnotherAppearance()
        {
            EnterWoodland();Add("Grass");var beam=Add("FallenBeam");
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            using var paint=new Paint(world,zone);paint.Step();
            var plank=paint.At(X,Y);Assert.True(PeatArt(plank));
            Assert.AreSame(beam,View().Owner);Assert.True(View().BlocksMovement);
            var water=paint.GroundAt(X,Y);Assert.True(PeatArt(water));
            beam.GetPart<RenderPart>().VisualID="other";paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(plank,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(beam));paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(water,paint.GroundAt(X,Y));Assert.AreNotSame(plank,paint.At(X,Y));
        }

        [TestCase("Bandfrog")] [TestCase("GinFrog")] [TestCase("Reedfrog")] [TestCase("MawToad")]
        public void WoodlandFrogOnBoardKeepsSpriteAndReleasesCrossing(string bp)
        {
            EnterWoodland();
            Add("Grass");Add("Grass",X+1,Y);Add("Reeds",X+1,Y);
            var board=Add("Duckboard");var frog=Add(bp);
            using var paint=new Paint(world,zone);paint.Step();
            var shown=paint.At(X,Y);
            Assert.AreSame(frog,View().Owner);
            Assert.True(PeatArt(shown),bp);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,frog,X,Y,out var sprite,out _));
            Assert.AreSame(shown.sprite,sprite);
            var crossing=paint.DecorationAt(X,Y);
            Assert.True(PeatArt(crossing));
            Assert.True(zone.MoveEntity(frog,X+1,Y));paint.Dirty(X,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreSame(board,View().Owner);Assert.AreSame(crossing,paint.At(X,Y));
            Assert.AreSame(frog,View(X+1,Y).Owner);Assert.AreSame(shown,paint.At(X+1,Y));
            frog.GetPart<RenderPart>().VisualID="different";paint.Dirty(X+1,Y);paint.Step();
            Assert.AreNotSame(shown,paint.At(X+1,Y));
        }
    }
}
