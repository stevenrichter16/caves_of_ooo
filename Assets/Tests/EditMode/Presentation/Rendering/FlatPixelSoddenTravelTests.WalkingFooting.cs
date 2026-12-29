using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(true, 0)]
        [TestCase(false, 0)]
        [TestCase(true, 1)]
        [TestCase(false, 1)]
        public void SoddenWalkingFootingFollowsTheStrideAndResetsOnLandingOrInterruption(bool carryingLight, int dy)
        {
            zone = Attach(SoddenDistrictPlan.WorksZoneID);
            Add("Grass");
            Add("Grass", X + 1, Y);
            Add("Grass", X + 1, Y + 1);
            Add("Grass", X + 2, Y + 1);
            Add("Grass", X + 2, Y + 2);
            Add("Grass", X + 1, Y - 1);
            Add("Duckboard", X + 1, Y - 1);
            Add("Torch", X + 2, Y + 2).GetPart<LightSourcePart>().Enabled = true;
            var player = Add("Player");
            player.GetPart<LightSourcePart>().Enabled = carryingLight;
            using var paint = new Paint(world, zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors = paint.Renderer.gameObject.AddComponent<AnimatedEntityRenderer>();
            var prior = TurnManager.Active;
            try
            {
                var clock = new TurnManager();
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount))
                    .SetValue(clock, 3 * WorldClock.DayLengthTicks / 4);
                actors.Init(null);
                actors.SetZone(zone);
                actors.SetFlatPixelMode(true);
                actors.WorkTerrain = env;
                actors.TileActorMoved = env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                var layer = (Tilemap)Read(env, "_flatGroundDecorationTilemap");
                var footprint = paint.DecorationAt(X, Y);
                Assert.True(PeatArt(footprint));
                Assert.AreEqual(carryingLight, paint.DecorationAt(X + 1, Y) != null);
                var torchCell = new Vector3Int(X + 2, Zone.Height - 1 - Y - 2, 0);
                var torchGlow = layer.GetTile<Tile>(torchCell);
                var torchEdge = torchCell + Vector3Int.up;
                var fixedSpill = layer.GetTile<Tile>(torchEdge);
                Assert.True(PeatArt(fixedSpill));
                var boardCell = new Vector3Int(X + 1, Zone.Height - Y, 0);
                var board = paint.At(X + 1, Y - 1);
                var boards = (Tilemap)Read(env, "_overlayTilemap");
                var boardTransform = boards.GetTransformMatrix(boardCell);
                Assert.True(PeatArt(board));
                Assert.True(PeatArt(torchGlow));
                var pos = new Vector3Int(X + 1, Zone.Height - 1 - Y - dy, 0);
                Assert.True(MovementSystem.TryMove(player, zone, 1, dy));
                paint.Step();
                actors.CompleteFlatCellPass();
                Assert.AreSame(footprint, layer.GetTile(pos));
                float Offset() => layer.GetTransformMatrix(pos).m03 - footprint.transform.m03;
                Assert.AreEqual(-1f, Offset(), .001f, "First paint must still show the feet at the origin");
                Assert.AreEqual(dy, layer.GetTransformMatrix(pos).m13 - footprint.transform.m13, .001f);
                var origin = new Vector3Int(X, Zone.Height - 1 - Y, 0);
                var spill = layer.GetTile<Tile>(origin);
                Assert.AreEqual(carryingLight, spill != null);
                if (carryingLight)
                    Assert.AreEqual(layer.GetTransformMatrix(pos), layer.GetTransformMatrix(origin),
                        "The outer halo must leave the logical destination with the center");
                actors.AdvancePresentation(.06f);
                if (carryingLight)
                    Assert.AreEqual(layer.GetTransformMatrix(pos), layer.GetTransformMatrix(origin));
                if (dy == 0)
                {
                    Assert.AreSame(fixedSpill, layer.GetTile(torchEdge));
                    Assert.AreEqual(fixedSpill.transform, layer.GetTransformMatrix(torchEdge));
                    Assert.AreSame(board, paint.At(X + 1, Y - 1));
                    Assert.AreEqual(boardTransform, boards.GetTransformMatrix(boardCell));
                }
                Assert.AreSame(torchGlow, layer.GetTile(torchCell));
                Assert.AreEqual(torchGlow.transform, layer.GetTransformMatrix(torchCell));
                Assert.That(Offset(), Is.GreaterThan(-1f).And.LessThan(0f));
                actors.AdvancePresentation(.3f);
                Assert.AreEqual(footprint.transform, layer.GetTransformMatrix(pos));

                if (carryingLight) Assert.AreEqual(spill.transform, layer.GetTransformMatrix(origin));
                Assert.True(MovementSystem.TryMove(player, zone, -1, -dy));
                paint.Step();
                actors.CompleteFlatCellPass();
                pos.x--;
                pos.y += dy;
                Assert.AreEqual(1f, Offset(), .001f);
                actors.SetFlatPixelMode(false);
                Assert.AreEqual(footprint.transform, layer.GetTransformMatrix(pos));
                if (carryingLight)
                {
                    var edge = pos + Vector3Int.right;
                    Assert.AreEqual(layer.GetTile<Tile>(edge).transform, layer.GetTransformMatrix(edge));
                }
            }
            finally
            {
                typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, prior);
                typeof(AnimatedEntityRenderer).GetMethod("OnDestroy", I).Invoke(actors, null);
            }
        }
    }
}
