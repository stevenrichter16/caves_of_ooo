using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class LastCounterTownTests
    {
        const string Town = "Overworld.18.18.0";
        DensityLootTestScope content;
        OverworldZoneManager manager;
        Zone zone;
        FlatPixelGreyboxCatalog world;

        [SetUp] public void SetUp()
        {
            content = new DensityLootTestScope();
            manager = OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone = manager.GetZone(Town);
            manager.SetActiveZone(zone);
            foreach (var c in zone.Cells) c.IsVisible = c.Explored = true;
            world = new FlatPixelGreyboxCatalog();
        }

        [TearDown] public void Dispose() { world?.Dispose(); content?.Dispose(); }

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Last Counter · consignments";

        [TestCase(65,56,"LowerSupplyCourt")]
        [TestCase(234,57,"UpperSupplyCourt")]
        [TestCase(19,58,"SteppedPost")]
        public void BindTheLineToTheEndOfThePavementAcrossPlans(int seed,int end,string form)
        {
            var generation=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var site=generation.GetZone(Town);
            generation.SetActiveZone(site);
            foreach(var cell in site.Cells)cell.Explored=cell.IsVisible=true;
            var offices=LastCounterCompositionPlan.Create(Town,seed);
            Assert.AreEqual(form,offices.FormationName);
            using var p=new Paint(world,site);
            int version=site.EntityVersion;
            p.Step();
            var sign=site.GetAllEntities().Single(e=>e.BlueprintName=="LastCounterSign");
            Assert.AreSame(site.GetCell(end,11),site.GetEntityCell(sign));
            Assert.False(sign.HasPart<DestructiblePart>());
            Assert.True(site.GetCell(end,11).BlocksMovement());
            Assert.AreEqual("The Beating",p.At(end,11).sprite.texture.name);
            Assert.AreEqual(SeenTerrain.FreightLane,site.LastSeenTerrain[12*Zone.Width+end]);
            Assert.AreEqual(SeenTerrain.FrontierDust,site.LastSeenTerrain[12*Zone.Width+end+1]);
            for(int x=62;x<Zone.Width;x++)
            {
                Assert.False(site.GetCell(x,12).BlocksMovement());
                Assert.AreEqual(SeenTerrain.FrontierDust,site.LastSeenTerrain[12*Zone.Width+x]);
                Assert.AreEqual("The Beating",p.GroundAt(x,12).sprite.texture.name);
            }
            var rooms=offices.Rooms;
            foreach(var office in rooms)
            {
                Assert.True(TownTile(p.GroundAt(office.X+1,office.Y+1)));
                for(int dx=-1;dx<=1;dx++)
                {
                    var gate=site.GetCell(office.DoorX+dx,office.DoorY);
                    Assert.False(gate.Objects.Any(e=>e.BlueprintName=="SandstoneWall"));
                    Assert.False(TownTile(p.GroundAt(gate.X,gate.Y)));
                }
            }
            Assert.AreEqual(3,rooms.Select(t=>p.GroundAt(t.X+1,t.Y+1)).Distinct().Count());
            Assert.AreEqual(version,site.EntityVersion);
            if(seed==19)Assert.True(TownTile(p.At(7,3)),"bottles on the shelf");
            if(seed==234)Assert.True(TownTile(p.At(60,7)),"sealed barrel");
            var bill=p.At(end,11);
            sign.GetPart<RenderPart>().VisualVariant="other";
            p.Dirty(end,11);p.Step();
            Assert.AreNotSame(bill,p.At(end,11));
            var stone=p.GroundAt(end,12);
            p.Renderer.MarkDirty("compare");p.Step();
            Assert.AreSame(stone,p.GroundAt(end,12));
        }

        [Test] public void FreightRoomsKeepOnlyThePatternAfterThePackagesGo()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var here=zone.GetCell(11,19);
            var box=here.Objects.Single(e=>e.BlueprintName=="Crate");
            var bale=p.At(here.X,here.Y);
            Assert.True(TownTile(bale));
            var rug=p.GroundAt(here.X,here.Y);
            Assert.True(TownTile(rug));
            here.IsVisible=false;p.Dirty(11,19);p.Step();
            Assert.AreEqual(SeenTerrain.StoreFloor,zone.LastSeenTerrain[Zone.Width*19+11]);
            Assert.AreNotSame(bale,p.At(11,19));
            Assert.True(zone.RemoveEntity(box));
            here.IsVisible=true;p.Dirty(11,19);p.Step();
            Assert.AreSame(rug,p.GroundAt(11,19));
            Assert.AreNotSame(bale,p.At(11,19));
            p.Renderer.MarkDirty("control");p.Step();
            Assert.AreSame(rug,p.GroundAt(11,19));
            Assert.AreNotSame(bale,p.At(11,19));
        }

        [Test] public void BlanketsAreSeparateFromTheirWovenFloors()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var rest=p.At(10,3);
            var home=p.At(37,4);
            Assert.True(TownTile(rest));
            Assert.True(TownTile(home));
            Assert.AreNotSame(rest,home);
            Assert.True(TownTile(p.At(39,5)));
            Assert.True(TownTile(p.At(40,12)));
            Assert.True(TownTile(p.At(19,15)));
            Assert.True(TownTile(p.At(52,4)));
            var settled=zone.GetCell(10,3);
            var rug=p.GroundAt(10,3);
            Assert.True(zone.RemoveEntity(settled.Objects.Single(e=>e.BlueprintName=="Bed")));
            p.Dirty(10,3);p.Step();
            Assert.AreNotSame(rest,p.At(10,3));
            Assert.AreSame(rug,p.GroundAt(10,3));
        }

        [TestCase("SaccharineEnvoy")]
        [TestCase("Merchant")]
        [TestCase("Elder")]
        [TestCase("Villager")]
        [TestCase("VillageChild")]
        [TestCase("Innkeeper")]
        [TestCase("Tinker")]
        [TestCase("Scribe")]
        [TestCase("Quartermaster")]
        public void SilhouettesLeaveWithTheRealBody(string blueprint)
        {
            var worker=zone.GetAllEntities().First(e=>e.BlueprintName==blueprint);
            int body=PeatWorksFigures.LocalBody(zone,worker);
            Assert.AreNotEqual(0,body);
            using var figures=new PeatWorksFigures();
            Assert.NotNull(figures.LocalAsset(body)?.Definition);
            Assert.NotNull(figures.LocalAsset(body).GetFrame(EntityVisualState.Walk,EntityVisualFacing.East,0));
            Assert.True(zone.RemoveEntity(worker));
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
        }
    }
}
