using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(Formation.OpenMire,"MirePool")] [TestCase(Formation.ReedMaze,"Reeds")]
        [TestCase(Formation.PeatCuts,"PeatBank")] [TestCase(Formation.BogFace,"PeatBank")]
        public void WildBanksFollowRealFormationOwners(Formation formation,string kind)
        {
            GenerateOrdinary(formation);
            var owner=SelectedGenerated(kind);
            var cell=zone.GetEntityCell(owner);
            string state=zone.TileState.ToSaveString();
            int version=zone.EntityVersion;
            var selected=View(cell.X,cell.Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.At(cell.X,cell.Y)),kind);
            Assert.AreSame(selected.Owner,View(cell.X,cell.Y).Owner);
            Assert.AreEqual(selected.BlocksMovement,View(cell.X,cell.Y).BlocksMovement);
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            var seen=paint.At(cell.X,cell.Y);
            cell.IsVisible=false;
            paint.Dirty(cell.X,cell.Y);paint.Step();
            Assert.AreNotSame(seen,paint.At(cell.X,cell.Y));
        }

        [TestCase("Player")] [TestCase("Bandfrog")] [TestCase("Campfire")]
        [TestCase("BoatHookPost")] [TestCase("Bedroll")] [TestCase("CopperPipe")]
        public void WildBanksReuseVisibleTravelersAndFerryEquipment(string kind)
        {
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));
            Add("Grass");
            var owner=Add(kind);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
            var frame=paint.At(X,Y);
            Assert.True(PeatArt(frame),kind);
            if(kind!="Player")
            {
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                Assert.True(env.TryGetFlatSubjectSprite(zone,owner,X,Y,out var icon,out _));
                Assert.AreSame(frame.sprite,icon);
            }
            Assert.True(zone.RemoveEntity(owner));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
        }

        [TestCase("Overworld.16.4.0")] [TestCase("Overworld.16.1.0")]
        [TestCase("Overworld.16.8.1")]
        public void WildBanksLeaveNamedSitesAndOtherLevelsAlone(string id)
        {
            zone=Attach(id);
            Add("Grass");Add("Reeds");
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.False(PeatArt(paint.GroundAt(X,Y)));
            Assert.False(PeatArt(paint.At(X,Y)));
        }
    }
}
