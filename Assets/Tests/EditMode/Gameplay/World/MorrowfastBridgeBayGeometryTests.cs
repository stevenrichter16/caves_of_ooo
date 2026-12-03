using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class MorrowfastBridgeBayGeometryTests : FiftyWorldFixture
    {
        const string BridgeId = "western-footbridge";
        Entity bridge;

        [SetUp]
        public void EnterTown()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            var town = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            Assert.True(Zone.TryTransferEntityTo(Actor, town, 22, 14));
            Zone = town;
            manager.SetActiveZone(town);
            SettlementRuntime.ActiveZone = town;
            bridge = MorrowfastSceneRuntime.FindOwner(town, BridgeId);
            Assert.NotNull(bridge);
            foreach (var c in Zone.Cells) c.Explored = c.IsVisible = true;
        }

        [Test]
        public void LiftingChangesTwoOfSixCellsAndKeepsTheirOriginalWaterAndVisibleReader()
        {
            var cells = MorrowfastSceneDefinition.Load().FindOwner(BridgeId).bridgeSupport
                .Select(p => Zone.GetCell(p.x, p.y)).ToArray();
            var water = cells.Select(c => c.Objects.Single(e => e.ID == $"morrowfast-terrain:{c.X}:{c.Y}")).ToArray();
            var initialVolume = water.Select(e => e.GetPart<LiquidPoolPart>().Volume).ToArray();
            foreach (bool lifted in new[] { false, true, false })
            {
                bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = lifted;
                for (int i = 0; i < cells.Length; i++)
                {
                    var c = cells[i];
                    bool openWater = lifted && c.X == 24;
                    Assert.AreEqual(openWater, c.BlocksMovement(Actor), $"walking at {c.X},{c.Y}");
                    Assert.AreEqual(openWater, MorrowfastSceneRuntime.BlockingOwner(c, Actor) != null);
                    Assert.IsNull(MorrowfastSceneRuntime.BlockingOwner(c, Actor, opaqueOnly: true));
                    string ground = CellStatusReadout.GroundSummary(Zone, c);
                    Assert.That(ground?.Contains("bridge deck") == true, Is.EqualTo(!openWater));
                    if (openWater) Assert.That(ground, Does.Contain("water"));
                    Assert.AreSame(c, Zone.GetEntityCell(water[i]));
                    Assert.AreEqual(initialVolume[i], water[i].GetPart<LiquidPoolPart>().Volume);
                }
            }
            var north = Zone.GetCell(24, 13);
            Zone.GetCell(24, 14).IsVisible = false;
            Assert.False(CellStatusReadout.GroundSummary(Zone, north)?.Contains("bridge deck") == true);
            north.IsVisible = false;
            Assert.IsNull(CellStatusReadout.GroundSummary(Zone, north));
        }

        [TestCase(13)]
        [TestCase(14)]
        public void PlayerAndLoadedPorterKeepTheirApproachButCannotStepAcrossTheMissingBay(int lane)
        {
            var worker = Place("GleanersPorter", 22, 13);
            var shipment = Factory.CreateEntity("LiningClayParcel");
            var clay = Factory.CreateEntity("PreparedLiningClay");
            clay.GetPart<StackerPart>().StackCount = 2;
            Assert.True(shipment.GetPart<ContainerPart>().AddItem(clay));
            Assert.True(worker.GetPart<InventoryPart>().AddObject(shipment));
            var porterStep = typeof(LocalPorterPart).GetMethod("ClearStep", BindingFlags.NonPublic | BindingFlags.Static);
            bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = true;
            var missing = Zone.GetCell(24, lane);
            var west = Zone.GetCell(23, lane);
            var east = Zone.GetCell(25, lane);
            Assert.True((bool)porterStep.Invoke(null, new object[] { worker, Zone, west }));
            Assert.True((bool)porterStep.Invoke(null, new object[] { worker, Zone, east }));
            Assert.False((bool)porterStep.Invoke(null, new object[] { worker, Zone, missing }));
            var at = Zone.GetEntityCell(Actor);
            Assert.True(MovementSystem.TryMoveDetailed(Actor, Zone, west.X - at.X, west.Y - at.Y).Moved);
            Assert.False(MovementSystem.TryMoveDetailed(Actor, Zone, 1, 0).Moved);
            Assert.AreSame(west, Zone.GetEntityCell(Actor));
            Assert.True(Zone.MoveEntity(Actor, 21, 14));
            var workerAt = Zone.GetEntityCell(worker);
            Assert.True(MovementSystem.TryMoveDetailed(worker, Zone, west.X - workerAt.X, west.Y - workerAt.Y).Moved);
            Assert.False(MovementSystem.TryMoveDetailed(worker, Zone, 1, 0).Moved);
            bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = false;
            foreach (var step in new[] { missing, east, Zone.GetCell(26, lane) })
            {
                Assert.True((bool)porterStep.Invoke(null, new object[] { worker, Zone, step }));
                Assert.True(MovementSystem.TryMoveDetailed(worker, Zone, 1, 0).Moved);
                Assert.AreSame(step, Zone.GetEntityCell(worker));
                Assert.False(worker.HasEffect<WetEffect>());
                Assert.AreSame(worker, shipment.GetPart<PhysicsPart>().InInventory);
                Assert.AreSame(shipment, clay.GetPart<PhysicsPart>().InInventory);
            }
        }
    }

    public sealed class MorrowfastBridgeBayRenderingTests
    {
        const string BridgeId = "western-footbridge";
        Zone zone;
        Entity bridge;

        [SetUp]
        public void ShowTown()
        {
            var manager = OverworldZoneManager.CreateDetached(MorrowfastTestWorld.Factory(), 65, true);
            zone = manager.GetZone(MorrowfastSceneRuntime.ZoneID);
            manager.SetActiveZone(zone);
            foreach (var c in zone.Cells) c.Explored = c.IsVisible = true;
            bridge = MorrowfastSceneRuntime.FindOwner(zone, BridgeId);
        }

        [Test]
        public void FlatPixelWaterReplacesTheMiddleBoardsAndAnchorIconAndBothApproachesRemain()
        {
            using var world = new FlatPixelGreyboxCatalog();
            var art = Resources.Load<Texture2D>(FlatPixelMorrowfastRiverCatalog.ResourcePath);
            var boards = Resources.Load<Texture2D>(FlatPixelSoddenTravelCatalog.ResourcePath);
            foreach (bool lifted in new[] { false, true, false })
            {
                bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = lifted;
                for (int x = 23; x <= 25; x++)
                    for (int y = 13; y <= 14; y++)
                    {
                        Assert.True(world.TryResolvePresentation(zone, x, y, out var view));
                        Assert.AreSame(art, view.GroundTile.sprite.texture);
                        bool gap = lifted && x == 24;
                        Assert.AreEqual(gap, view.BlocksMovement);
                        Assert.AreEqual(!gap, view.GroundDecorationTile != null);
                        if (gap) Assert.AreNotSame(bridge, view.Owner);
                        else Assert.AreSame(boards, view.GroundDecorationTile.sprite.texture);
                    }
                if (lifted)
                {
                    Assert.True(world.TryGetPresentationSubjectSprite(zone, bridge, 24, 14, out var portrait, out _));
                    Assert.AreSame(boards, portrait.texture, "A visible surviving approach illustrates the bridge.");
                    Assert.False(world.TryGetPresentationSubjectSprite(zone, bridge, 21, 14, out _, out _));
                }
            }
            var hidden = zone.GetCell(24, 14);
            hidden.IsVisible = false;
            bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = true;
            Assert.True(world.TryResolvePresentation(zone, 24, 14, out var memory));
            Assert.True(memory.Remembered);
            Assert.IsNull(memory.GroundDecorationTile);
        }

        [Test]
        public void LayeredBridgeArtAndMousePickingExposeOnlyTheVisibleMiddleBay()
        {
            var root = new GameObject("Bridge bay presentation trial");
            try
            {
                var scene = root.AddComponent<MorrowfastScenePresenter>();
                scene.Bind(zone);
                Assert.True(scene.IsReady, scene.Failure);
                var layers = root.GetComponentsInChildren<SpriteRenderer>()
                    .Where(r => r.gameObject.name.StartsWith(BridgeId)).ToArray();
                Assert.AreEqual(2, layers.Length);
                Vector2 PixelOnBridge(int column)
                {
                    for (int i = 1; i < 40; i++)
                        for (int j = 1; j < 40; j++)
                        {
                            var p = new Vector2(column + i / 40f, 10 + j / 40f);
                            if (scene.TryPickWorld(p, out var e, out _, out _) && e == bridge) return p;
                        }
                    Assert.Fail("No original bridge pixel in column " + column);
                    return default;
                }
                var approach = PixelOnBridge(25);
                var middle = PixelOnBridge(24);
                var properties = new MaterialPropertyBlock();
                foreach (bool lifted in new[] { true, false })
                {
                    bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = lifted;
                    scene.Refresh();
                    foreach (var renderer in layers)
                    {
                        renderer.GetPropertyBlock(properties);
                        Assert.AreEqual(lifted ? new Vector4(24, 10, 25, 12) : Vector4.zero, properties.GetVector("_BridgeGap"));
                    }
                    Assert.True(scene.TryPickWorld(approach, out var edge, out _, out _));
                    Assert.AreSame(bridge, edge);
                    scene.TryPickWorld(middle, out var hit, out _, out _);
                    Assert.AreEqual(!lifted, hit == bridge);
                }
                zone.GetCell(24, 14).IsVisible = false;
                bridge.GetPart<MorrowfastPropPart>().MiddleBayLifted = true;
                scene.Refresh();
                layers[0].GetPropertyBlock(properties);
                Assert.AreEqual(Vector4.zero, properties.GetVector("_BridgeGap"));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
