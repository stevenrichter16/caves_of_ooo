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

        [Test] public void OnlyTheActualSuspensionMayExtendAboveThePump()
        {
            var q=zone.GetAllEntities().Single(e=>e.BlueprintName=="MinePump");
            var (x,y)=zone.GetEntityPosition(q);
            using var p=new Paint(world,zone);
            p.Step();
            Tile Hook()=>p.Decoration.GetTile<Tile>(Paint.Position(x,y-1));
            var hook=Hook();
            Assert.True(TownTile(hook),"Suspension on clear ground");
            zone.GetCell(x,y).IsVisible=false;
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(hook,Hook());
            zone.GetCell(x,y).IsVisible=true;
            p.Dirty(x,y);p.Step();
            Assert.AreSame(hook,Hook());
            var actor=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor,x,y-1));
            p.Dirty(x,y-1);p.Step();
            Assert.AreNotSame(hook,Hook());
            Assert.True(zone.RemoveEntity(actor));
            p.Dirty(x,y-1);p.Step();
            Assert.AreSame(hook,Hook());
            q.GetPart<RenderPart>().VisualVariant="personal";
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(hook,Hook());
            p.Renderer.MarkDirty("pump control");p.Step();
            Assert.AreNotSame(hook,Hook());
        }

        [Test] public void TheSpikeTradeUsesItsOwnWorkerAndFixedAnvil()
        {
            const string goods="IronSpikeComponent";
            var maker=LocalSupplyPart.CreateWorker(content.Factory,LocalRecipe.For(goods));
            Assert.True(zone.AddEntity(maker,54,6));
            Assert.Zero(PeatWorksFigures.LocalBody(zone,maker));
            maker.AddPart(new LocalProducerPart{ Goods=goods });
            Assert.AreNotEqual(0,PeatWorksFigures.LocalBody(zone,maker));
            maker.GetPart<RenderPart>().VisualVariant="personal";
            Assert.Zero(PeatWorksFigures.LocalBody(zone,maker));

            var post=content.Factory.CreateEntity("SmithAnvil");
            post.SetTag("Furniture");
            var render=post.GetPart<RenderPart>();
            render.RenderString="=";
            render.RenderLayer=4;
            var bench=new ProductionBenchPart{ Goods=goods };
            post.AddPart(bench);
            Assert.True(zone.AddEntity(post,55,6));
            using var p=new Paint(world,zone);
            p.Step();
            var iron=p.At(55,6);
            Assert.True(TownTile(iron));
            bench.Goods="LampOil";
            p.Dirty(55,6);p.Step();
            Assert.AreNotSame(iron,p.At(55,6));
            bench.Goods=goods;
            p.Dirty(55,6);p.Step();
            Assert.AreSame(iron,p.At(55,6));
            render.VisualID="private";
            p.Dirty(55,6);p.Step();
            Assert.AreNotSame(iron,p.At(55,6));
        }
    }
}
