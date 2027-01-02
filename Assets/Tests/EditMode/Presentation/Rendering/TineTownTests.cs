using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class TineTownTests
    {
        const string Town = "Overworld.13.7.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Tine";

        [Test] public void FirstReadKeepsTheGoldHoodAndTheWorkSeparate()
        {
            Assert.AreEqual(TownStyle.Tine,PeatWorksRelief.TownAt(zone));
            var belis=zone.GetCell(8,5).GetTopVisibleObject();
            Assert.AreEqual("Villager",belis.BlueprintName);
            Assert.AreNotEqual(0,PeatWorksFigures.LocalBody(zone,belis));
            using var p=new Paint(world,zone);
            p.Step();
            foreach(var pt in new[] { (31,12),(63,12),(31,8),(37,15),(40,12),(43,15),
                (13,19),(18,17),(31,20),(48,20) })
            {
                var o=zone.GetCell(pt.Item1,pt.Item2).GetTopVisibleObject();
                var t=p.At(pt.Item1,pt.Item2);
                Assert.True(TownTile(t),pt+" "+o?.BlueprintName+" "+t?.sprite?.name);
            }
            Assert.AreNotSame(p.At(31,12),p.At(63,12));
            var loose=zone.GetCell(31,20).GetTopVisibleObject();
            Assert.AreEqual("CrunchyLocket",loose.BlueprintName);
            var old=p.At(31,20);
            Assert.True(zone.RemoveEntity(loose));
            p.Dirty(31,20);p.Step();
            Assert.AreNotSame(old,p.At(31,20));
        }

        [Test] public void PilesRespectCrossingsAndSight()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var face=p.At(31,8);
            Assert.True(TownTile(face));
            var walker=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(walker,31,8));
            p.Dirty(31,8);p.Step();
            var held=p.Decoration.GetTile<Tile>(Paint.Position(31,8));
            Assert.AreSame(face,held,"Planks underfoot");
            Assert.False(NearbyInteractionCues.TryContact(zone,zone.GetCell(31,8),walker,32,8,out _),
                "A continuous deck is not a grid of adjacent targets.");
            Assert.True(zone.RemoveEntity(walker));
            p.Dirty(31,8);p.Step();
            Assert.AreSame(face,p.At(31,8));
            var root=zone.GetCell(32,8);
            root.IsVisible=false;
            p.Dirty(32,8);p.Step();
            var edge=p.At(31,8);
            Assert.AreNotSame(face,edge);
            p.Renderer.MarkDirty("forced");p.Step();
            Assert.AreSame(edge,p.At(31,8));
            root.IsVisible=true;
            p.Dirty(32,8);p.Step();
            Assert.AreSame(face,p.At(31,8));
        }

        [Test] public void AStepOntoThePierStillReads()
        {
            var walker=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(walker,30,12));
            var here=zone.GetCell(30,12);
            Assert.True(NearbyInteractionCues.TryContact(zone,here,walker,30,11,out var board));
            Assert.AreEqual("Duckboard",board.Owner.BlueprintName);
            Assert.True(NearbyInteractionCues.TryContact(zone,here,walker,31,12,out var hull));
            Assert.AreEqual("BoatFrame",hull.Owner.BlueprintName);
        }

        [Test] public void AFrameDoesNotLeaveItsProwBehind()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var wing=p.At(62,12);
            Assert.True(TownTile(wing));
            var bearer=zone.GetCell(63,12);
            bearer.IsVisible=false;
            p.Dirty(63,12);p.Step();
            Assert.False(TownTile(p.At(62,12)));
            bearer.IsVisible=true;
            p.Dirty(63,12);p.Step();
            Assert.AreSame(wing,p.At(62,12));
            Assert.True(zone.RemoveEntity(bearer.GetTopVisibleObject()));
            p.Dirty(63,12);p.Step();
            Assert.False(TownTile(p.At(62,12)));
        }

        [TestCase(234,52,6,53,6,52,5)]
        [TestCase(1729,31,13,31,14,32,13)]
        public void RotatedPiersStayDryAndTheFrameLeavesWithItsRoot(int seed,int x,int y,
            int u,int v,int sideX,int sideY)
        {
            var game=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var at=game.GetZone(Town);
            game.SetActiveZone(at);
            foreach(var c in at.Cells)c.IsVisible=c.Explored=true;
            var root=at.GetCell(x,y).GetTopVisibleObject();
            Assert.AreEqual("BoatFrame",root.BlueprintName);
            using var p=new Paint(world,at);
            p.Step();
            var board=p.At(u,v);
            Assert.True(TownTile(board));
            Assert.True(TownTile(p.At(x,y)));
            Assert.False(p.Environment.ShowsWater(at,(Zone.Height-1-v)*Zone.Width+u));
            Assert.True(at.RemoveEntity(root));
            p.Dirty(x,y);p.Step();
            Assert.AreSame(board,p.At(u,v));
            Assert.False(TownTile(p.At(sideX,sideY)));
        }

        [Test] public void WellWeirAndDryBoardsFollowTheirSources()
        {
            using var p=new Paint(world,zone);
            var previous=SettlementManager.Current;
            try
            {
                manager.SettlementManager.Activate();
                var state=manager.SettlementManager.GetSite(Town,"Weir");
                var seen=new System.Collections.Generic.HashSet<Tile>();
                foreach(var stage in new[]{ RepairStage.Fouled,RepairStage.TemporarilyPurified,RepairStage.StableRepair })
                {
                    state.Stage=stage;
                    p.Dirty(37,15);p.Step();
                    Assert.True(TownTile(p.At(37,15)));
                    Assert.True(seen.Add(p.At(37,15)),stage.ToString());
                }
                var draw=zone.GetCell(40,12).GetTopVisibleObject().GetPart<WellPart>();
                var wet=p.At(40,12);
                draw.Stock=0;p.Dirty(40,12);p.Step();
                Assert.AreNotSame(wet,p.At(40,12));
            }
            finally
            {
                if(previous==null)SettlementManager.ResetCurrent();
                else previous.Activate();
            }
        }

        [Test] public void ReflectionsStopAtTheLastVisibleTimber()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var pos=Paint.Position(29,5);
            var d=p.Decoration;
            var mirrored=d.GetTile<Tile>(pos);
            Assert.True(TownTile(mirrored));
            int slot=(Zone.Height-6)*Zone.Width+29;
            var board=zone.GetCell(30,5);
            board.IsVisible=false;
            p.Dirty(30,5);p.Step();
            Assert.AreNotSame(mirrored,d.GetTile<Tile>(pos));
            Assert.True(p.Environment.ShowsWater(zone,slot));
            board.IsVisible=true;
            p.Dirty(30,5);p.Step();
            Assert.AreSame(mirrored,d.GetTile<Tile>(pos));
            Assert.True(zone.RemoveEntity(board.GetTopVisibleObject()));
            p.Dirty(30,5);p.Step();
            Assert.AreNotSame(mirrored,d.GetTile<Tile>(pos));
            var after=d.GetTile<Tile>(pos);
            p.Renderer.MarkDirty("after the board leaves");p.Step();
            Assert.AreSame(after,d.GetTile<Tile>(pos));
            Assert.True(p.Environment.ShowsWater(zone,slot));
        }

        [Test] public void WaterTracksARealVisiblePool()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var wet=p.GroundAt(29,5);
            Assert.True(TownTile(wet));
            int i=(Zone.Height-6)*Zone.Width+29;
            Assert.True(p.Environment.ShowsWater(zone,i));
            Assert.False(p.Environment.ShowsWater(zone,i+1));
            var water=zone.GetCell(29,5).Occupants.Single(o=>o.BlueprintName=="WaterPuddle");
            water.GetPart<LiquidPoolPart>().Volume=0;
            p.Dirty(29,5);p.Step();
            Assert.AreNotSame(wet,p.GroundAt(29,5));
            Assert.False(p.Environment.ShowsWater(zone,i));
        }

        [TestCase("VillageChild")]
        [TestCase("Scribe")]
        [TestCase("Warden")]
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
