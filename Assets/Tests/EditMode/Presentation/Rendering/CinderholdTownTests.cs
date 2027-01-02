using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class CinderholdTownTests
    {
        const string Town = "Overworld.6.6.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Cinderhold";

        [Test] public void OfficesLetDaylightInThroughThreeRealCells()
        {
            Assert.AreEqual(TownStyle.Cinderhold,PeatWorksRelief.TownAt(zone));
            using var p=new Paint(world,zone);
            p.Step();
            var panel=new System.Collections.Generic.HashSet<Tile>();
            foreach(var v in CinderholdCompositionPlan.Create(Town,65).Rooms)
            {
                int x=v.X+v.Width/2;
                int y=v.DoorY==v.Y?v.Y+v.Height-1:v.Y;
                Assert.True(TownTile(p.At(x,y)),v.Role);
                Assert.True(panel.Add(p.At(x,y)));
                for(int i=-2;i<=2;i++)
                {
                    int u=v.DoorX+i;
                    var present=zone.GetCell(u,v.DoorY).GetTopVisibleObject()?.BlueprintName=="SandstoneWall";
                    Assert.AreEqual(System.Math.Abs(i)==2,present,v.Role+" opening");
                    if(present)Assert.True(TownTile(p.At(u,v.DoorY)),v.Role+" jamb");
                }
                var other=zone.GetCell(x+1,y);
                var mural=p.At(x,y);
                other.IsVisible=false;
                p.Dirty(x+1,y);p.Step();
                var cut=p.At(x,y);
                Assert.AreNotSame(mural,cut);
                p.Renderer.MarkDirty("closed sight");p.Step();
                Assert.AreSame(cut,p.At(x,y));
                other.IsVisible=true;
                p.Dirty(x+1,y);p.Step();
                Assert.AreSame(mural,p.At(x,y));
            }
        }

        [Test] public void ForgeHoodAndThrowRequireTheActualHearth()
        {
            using var p=new Paint(world,zone);
            p.Step();
            int x=55,y=5;
            var fire=zone.GetCell(x,y).GetTopVisibleObject();
            Assert.AreEqual("TinkersForge",fire.BlueprintName);
            Tile Wash(int u,int v)=>p.Decoration.GetTile<Tile>(Paint.Position(u,v));
            var hood=Wash(x,y-1);var glow=Wash(x+1,y);
            Assert.True(TownTile(hood),"Throat above the flame");
            Assert.True(TownTile(glow),"Falloff");
            Assert.AreNotSame(glow,hood);
            zone.GetCell(x,y).IsVisible=false;
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(hood,Wash(x,y-1));
            Assert.AreNotSame(glow,Wash(x+1,y));
            zone.GetCell(x,y).IsVisible=true;
            p.Dirty(x,y);p.Step();
            Assert.AreSame(hood,Wash(x,y-1));
            Assert.True(zone.RemoveEntity(fire));
            p.Dirty(x,y);p.Step();
            var empty=Wash(x,y-1);
            Assert.AreNotSame(hood,empty);
            Assert.AreNotSame(glow,Wash(x+1,y));
            p.Renderer.MarkDirty("removed forge");p.Step();
            Assert.AreSame(empty,Wash(x,y-1));
        }

        [TestCase("CinderholdNoticeBoard",21,10)]
        [TestCase("ReleasedExtractionTool",62,8)]
        [TestCase("CinderholdOilRecoveryTray",58,5)]
        [TestCase("Well",40,12)]
        public void CustomAndRemovedOwnersDoNotGetFixtureArt(string name,int x,int y)
        {
            using var p=new Paint(world,zone);
            p.Step();
            var q=zone.GetCell(x,y).GetTopVisibleObject();
            Assert.AreEqual(name,q?.BlueprintName);
            var tile=p.At(x,y);
            Assert.True(TownTile(tile),name);
            var render=q.GetPart<RenderPart>();
            render.VisualVariant="other";
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(tile,p.At(x,y),name);
            render.VisualVariant="";
            p.Dirty(x,y);p.Step();
            Assert.AreSame(tile,p.At(x,y),name);
            Assert.True(zone.RemoveEntity(q));
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(tile,p.At(x,y),name);
        }

        [Test] public void CurvedWearStopsWhenTheRoadLeaves()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var c=zone.GetCell(35,12);
            var pos=Paint.Position(35,12);
            var mark=p.Decoration.GetTile<Tile>(pos);
            Assert.True(TownTile(mark));
            Assert.True(zone.RemoveEntity(c.Objects.Single(o=>o.BlueprintName=="RoadStone")));
            p.Dirty(35,12);p.Step();
            Assert.AreNotSame(mark,p.Decoration.GetTile<Tile>(pos));
        }

        [TestCase("ConcordFactor")]
        [TestCase("Weaponsmith")]
        [TestCase("CinderholdWorkshopPorter")]
        [TestCase("Scribe")]
        [TestCase("VillageChild")]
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
