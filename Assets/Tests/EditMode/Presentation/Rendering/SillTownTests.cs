using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class SillTownTests
    {
        const string Town = FlatPixelSillEnvelopeCatalog.ZoneID;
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Sill";

        [Test] public void WellAndWornStonesTrackActualRepairsAndSight()
        {
            Assert.AreEqual(TownStyle.Sill,PeatWorksRelief.TownAt(zone));
            Assert.True(manager.SettlementManager.TryGetExistingSite(Town,
                SettlementSiteDefinitions.MainWellSiteId,out var site));
            var draw=zone.GetCell(40,12).GetTopVisibleObject();
            var marker=zone.GetCell(39,12).GetTopVisibleObject();
            Assert.AreEqual("WellGroundMarker",marker.BlueprintName);
            using var p=new Paint(world,zone);
            // The stock Paint fixture opens its own private game. End-turn
            // effects in WellSitePart still consult the active registry.
            var previous=SettlementManager.Current;
            try
            {
                manager.SettlementManager.Activate();
                var poses=new System.Collections.Generic.HashSet<UnityEngine.Rect>();
                foreach(var stage in new[]{ RepairStage.Fouled, RepairStage.TemporarilyPurified,
                    RepairStage.StableRepair, RepairStage.ImprovedWithCaretaker })
                {
                    site.Stage=stage;
                    SettlementSiteVisuals.ApplyToEntity(draw,site);
                    SettlementSiteVisuals.ApplyToEntity(marker,site);
                    p.Dirty(40,12);p.Dirty(39,12);p.Step();
                    Assert.AreEqual(stage,draw.GetPart<WellSitePart>().VisualStage);
                    Assert.True(manager.SettlementManager.TryGetExistingSite(Town,
                        SettlementSiteDefinitions.MainWellSiteId,out var actual));
                    var mark=draw.GetPart<RenderPart>();
                    var painted=p.At(40,12);
                    Assert.True(TownTile(painted), $"{stage} live {actual.Stage} {mark.RenderString} {mark.ColorString} {mark.VisualID} {mark.VisualVariant} body {painted?.sprite?.name} floor {p.GroundAt(40,12)?.sprite?.name}");
                    Assert.True(TownTile(p.At(39,12)),"side "+stage);
                    Assert.True(poses.Add(p.At(40,12).sprite.rect));
                    Assert.True(poses.Add(p.At(39,12).sprite.rect));
                }
                zone.GetCell(40,12).IsVisible=false;
                p.Dirty(40,12);p.Step();
                Assert.False(TownTile(p.At(39,12)),"a hidden axle cannot leave a live support");
                zone.GetCell(40,12).IsVisible=true;
                p.Dirty(40,12);p.Step();
                Assert.True(TownTile(p.At(39,12)));
                Assert.True(zone.RemoveEntity(draw));
                p.Dirty(40,12);p.Step();
                Assert.False(TownTile(p.At(39,12)));
            }
            finally
            {
                if(previous==null) SettlementManager.ResetCurrent();
                else previous.Activate();
            }
        }

        [Test] public void PenGateShowsOnlyItsActualPosition()
        {
            var gate=content.Factory.CreateEntity("SpreadFieldGate");
            var player=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(gate,49,9));
            Assert.True(zone.AddEntity(player,49,10));
            using var paint=new Paint(world,zone);
            paint.Step();
            var closed=paint.At(49,9);
            Assert.True(TownTile(closed));
            var door=gate.GetPart<DoorPart>();
            Assert.True(door.IsClosed);
            Assert.True(door.TrySetOpen(player,zone,true));
            paint.Dirty(49,9);paint.Step();
            Assert.True(TownTile(paint.At(49,9)));
            Assert.AreNotSame(closed,paint.At(49,9));
            Assert.True(door.TrySetOpen(player,zone,false));
            paint.Dirty(49,9);paint.Step();
            Assert.AreSame(closed,paint.At(49,9));
        }

        [Test] public void BankRequiresOrdinaryLiveWater()
        {
            int x=41,y=20;
            var cell=zone.GetCell(x,y);
            Assert.True(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y));
            using var paint=new Paint(world,zone);
            paint.Step();
            var wet=paint.GroundAt(x,y-1);
            Assert.True(TownTile(wet));
            cell.IsVisible=false;
            paint.Dirty(x,y);paint.Step();
            Assert.False(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y));
            Assert.AreNotSame(wet,paint.GroundAt(x,y-1));
            cell.IsVisible=true;
            paint.Dirty(x,y);paint.Step();
            Assert.AreSame(wet,paint.GroundAt(x,y-1));
            cell.Occupants.Single(e=>e.BlueprintName=="WaterPuddle").GetPart<LiquidPoolPart>().Volume=0;
            Assert.False(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y));
            paint.Dirty(x,y);paint.Step();
            Assert.AreNotSame(wet,paint.GroundAt(x,y-1));
        }

        [Test] public void OvenAndCampBordersNeverPaintAGrassyFord()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            foreach(var cell in new[] { (25,21), (67,22),(68,22),(68,21),(68,23),(69,22) })
            {
                int x=cell.Item1, y=cell.Item2;
                Assert.True(FlatPixelSillRiverCatalog.VisibleRiver(zone,x,y),cell.ToString());
                var tile=paint.GroundAt(x,y);
                Assert.True(TownTile(tile),cell.ToString());
                Assert.True(paint.Environment.ShowsWater(zone,(Zone.Height-1-y)*Zone.Width+x));
            }
        }

        [Test] public void CarvedTipIsLostWithThePierAndNeverCoversSomeone()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var end=paint.At(38,4);
            Assert.True(TownTile(end));
            var walker=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(walker,37,4));
            paint.Dirty(37,4); paint.Step();
            Assert.AreNotSame(end,paint.At(38,4));
            Assert.True(zone.RemoveEntity(walker));
            paint.Dirty(37,4); paint.Step();
            Assert.AreSame(end,paint.At(38,4));
            var carrier=zone.GetCell(36,5);
            carrier.IsVisible=false;
            paint.Dirty(36,5);paint.Step();
            Assert.AreNotSame(end,paint.At(38,4));
            var lost=paint.At(38,4);
            paint.Renderer.MarkDirty("control");paint.Step();
            Assert.AreSame(lost,paint.At(38,4));
        }

        [TestCase("Weaponsmith")]
        [TestCase("SootGremlin")]
        [TestCase("Armorer")]
        [TestCase("WellKeeper")]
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
