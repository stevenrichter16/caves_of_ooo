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

        [TestCase("Well","WindingWell")]
        [TestCase("Oven","Bakehouse")]
        [TestCase("WoodenBarrel","Tun")]
        [TestCase("Campfire","WoodFire")]
        [TestCase("StairsDown","Descent")]
        public void QuietBankKeepsItsWorkingFixtures(string kind,string picture)
        {
            zone=Attach("Overworld.16.1.0");
            Add("Grass");var owner=Add(kind);
            var before=View();
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.GroundAt(X,Y)),"lawn");
            var tile=paint.At(X,Y);
            Assert.True(PeatArt(tile),kind);
            Assert.AreEqual(MarshIndex(picture),MarshFrame(tile),kind);
            Assert.AreSame(before.Owner,View().Owner);
            Assert.AreEqual(before.BlocksMovement,View().BlocksMovement);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,owner,X,Y,out var icon,out _));
            Assert.AreSame(tile.sprite,icon);
            Assert.True(zone.RemoveEntity(owner));paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(tile,paint.At(X,Y));
        }

        [Test] public void QuietBankFloodedStairsStayUnderTheSelectedPool()
        {
            zone=Attach("Overworld.16.1.0");
            var steps=Add("StairsDown");
            var pool=Add("WaterPuddle");
            var render=steps.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.AreSame(pool,View().Owner);
            Assert.True(PeatArt(paint.GroundAt(X,Y)),"water");
            var sign=paint.DecorationAt(X,Y);
            Assert.True(PeatArt(sign),"steps");
            Assert.AreEqual(MarshIndex("Descent"),MarshFrame(sign));
            render.Visible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(sign,paint.DecorationAt(X,Y));
            render.Visible=true;
            render.VisualID="custom";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(sign,paint.DecorationAt(X,Y));
            render.VisualID=null;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(sign,paint.DecorationAt(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(sign,paint.DecorationAt(X,Y));
            Assert.AreEqual(120,pool.GetPart<LiquidPoolPart>().Volume);
        }

        [Test] public void QuietBankWaterFollowsOnlyTheVisibleShore()
        {
            zone=Attach("Overworld.16.1.0");
            Add("Grass");Add("WaterPuddle");
            Add("Grass",X+1,Y);
            var state=zone.TileState.ToSaveString();
            using var paint=new Paint(world,zone);
            paint.Step();
            var wet=paint.GroundAt(X,Y);
            Assert.True(PeatArt(wet),"water");
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreNotSame(wet,paint.GroundAt(X,Y));
            Assert.AreEqual(state,zone.TileState.ToSaveString());
            manager.WorldMap.GetPOI(16,1).Profile="unrelated";
            paint.Renderer.MarkDirty();paint.Step();
            Assert.False(PeatArt(paint.GroundAt(X,Y)));
        }

        [TestCase("Overworld.12.3.0")]
        [TestCase("Overworld.16.8.1")]
        public void WildBanksLeaveNamedSitesAndOtherLevelsAlone(string id)
        {
            zone=Attach(id);
            Add("Grass");Add("Reeds");
            using var paint=new Paint(world,zone);
            paint.Step();
            if (id == "Overworld.12.3.0")
            {
                // Lampwell now has its own field grass on the shared sheet.
                // It still must not be painted as a wild Sodden bank.
                Assert.False(FlatPixelSoddenTravelCatalog.IsSupportedZone(zone));
                Assert.That(MarshFrame(paint.GroundAt(X,Y)),
                    Is.InRange(MarshIndex("Pasture"), MarshIndex("Headland") - 1));
                Assert.False(PeatArt(paint.At(X,Y)));
                manager.WorldMap.GetPOI(12,3).Profile = "unrelated";
                paint.Renderer.MarkDirty();
                paint.Step();
            }
            Assert.False(PeatArt(paint.GroundAt(X,Y)));
            Assert.False(PeatArt(paint.At(X,Y)));
        }
    }
}
