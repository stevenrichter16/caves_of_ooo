using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using Perf = CavesOfOoo.Rendering.EnvironmentSpriteRenderer.Perf;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelGrovelandsMaterialsTests
    {
        [Test]
        public void FenWaterPaintTracksTheSightEdgeAndStandingHazardThroughRealSteps()
        {
            PilotFen();
            foreach (var cell in zone.Cells) cell.IsVisible = cell.Explored = false;
            const int radius = 7;
            var player = Add("Player", X - radius, Y);
            Add("Grass");
            FenWater();
            using var paint = new Paint(world, zone);
            paint.Renderer.PlayerEntity = player;
            paint.Renderer.FovRadius = radius;
            paint.Step();
            // The center is visible exactly at the radius. Its west bank is
            // in view while both lateral banks and its east bank are beyond it.
            AssertFenFloor(paint, 8);
            long full = Perf.FullPasses;

            zone.TileState.AddCharge(X, Y, 1);
            paint.Step();
            Assert.NotNull(paint.Mark);
            AssertFenFloor(paint, 8);

            void Walk(int dx)
            {
                Assert.True(MovementSystem.TryMove(player, zone, dx, 0));
                paint.Step();
                Assert.AreEqual(full, Perf.FullPasses);
            }

            Walk(1);
            AssertFenFloor(paint, 15);
            Assert.NotNull(paint.Mark);
            Walk(-1);
            AssertFenFloor(paint, 8);
            Walk(-1);
            Assert.True(View().Remembered);
            Assert.IsNull(paint.Mark);
            Walk(1);
            AssertFenFloor(paint, 8);
            Assert.NotNull(paint.Mark);
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(full + 1, Perf.FullPasses);
            AssertFenFloor(paint, 8);
            Assert.NotNull(paint.Mark);
        }

        // The unpaired public call always takes the general path. Compare the
        // entire result, including tile references, ownership, motion and cues.
        FlatPixelGreyboxCell CheckWaterPaint(FlatPixelGreyboxCatalog.PaintArt art,
            string state, bool disclosed = true)
        {
            Assert.AreEqual(disclosed, world.TryResolvePresentation(zone, X, Y, out var expected), state);
            Assert.AreEqual(disclosed, world.TryResolvePaint(zone, X, Y, art, out var actual), state);
            Assert.AreEqual(expected, actual, state);
            return actual;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FenWaterPaintPreservesEveryBankThroughVisibilityAndCoatingChanges(bool quietSurface)
        {
            if (quietSurface) PilotFen();
            var grass = Add("Grass");
            FenWater();
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            Assert.NotNull(art.GrovelandsMaterials);
            var banks = new[] { zone.GetCell(X, Y - 1), zone.GetCell(X + 1, Y),
                zone.GetCell(X, Y + 1), zone.GetCell(X - 1, Y) };
            Add("Tree", X, Y - 1);
            Add("Grass", X + 1, Y);

            void CheckMask(int mask)
            {
                var wet = CheckWaterPaint(art, "dry bank mask " + mask);
                Assert.AreSame(grass, wet.Owner);
                Assert.IsNull(wet.ForegroundTile);
                Assert.AreEqual(FlatPixelGreyboxGround.Water, wet.GroundKind);
                NativeTile(wet.GroundTile, quietSurface ? FenSurface : WaterGround);
                Assert.AreEqual(mask, (int)wet.GroundTile.sprite.rect.x / 16 % 16);
                Assert.AreEqual(mask, ((FlatPixelGrovelandsMaterialsCatalog.FenTile)wet.GroundTile).DryEdges);
            }

            for (int mask = 0; mask < 16; ++mask)
            {
                for (int i = 0; i < banks.Length; ++i)
                    banks[i].IsVisible = (mask & (1 << i)) != 0;
                CheckMask(mask);
            }
            var east = banks[1];
            east.Explored = false;
            CheckMask(13);
            east.Explored = true;
            east.ParentZone = null;
            try { CheckMask(13); }
            finally { east.ParentZone = zone; }
            zone.TileState.AddHeat(east.X, east.Y, 1);
            CheckMask(15);
            FenWater(east.X, east.Y);
            CheckMask(13);
            zone.TileState.Get(east.X, east.Y).Coatings[0].Turns = 0;
            CheckMask(13);
            zone.TileState.Clear(east.X, east.Y);
            CheckMask(15);
        }

        [Test]
        public void FenWaterPaintKeepsCoverAndSeepOwnershipAndRestoresVacatedWater()
        {
            PilotFen();
            var grass = Add("Grass");
            FenWater();
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            var plain = CheckWaterPaint(art, "plain");
            Assert.AreSame(grass, plain.Owner);
            Assert.IsNull(plain.ForegroundTile);
            foreach (string id in new[] { "Player", "GinFrog", "Riverwarden", "StairsDown", "PaleSalt" })
            {
                var cover = Add(id);
                var covered = CheckWaterPaint(art, id);
                Assert.AreSame(cover, covered.Owner, id);
                Assert.NotNull(covered.ForegroundTile, id);
                Assert.AreSame(plain.GroundTile, covered.GroundTile, id);
                Assert.True(zone.RemoveEntity(cover));
                Assert.AreEqual(plain, CheckWaterPaint(art, "vacated " + id));
            }

            var seep = Add("GroveSeep");
            foreach (int stock in new[] { 40, 0 })
            {
                seep.GetPart<LiquidPoolPart>().Volume = stock;
                var wet = CheckWaterPaint(art, "seep stock " + stock);
                Assert.AreSame(seep, wet.Owner);
                Assert.AreSame(plain.GroundTile, wet.GroundTile);
                FamilyFrame(seep, wet.ForegroundTile);
            }
            seep.GetPart<RenderPart>().VisualVariant = "custom seep";
            Assert.AreNotEqual(FlatPixelGreyboxGround.Water, CheckWaterPaint(art, "foreign seep").GroundKind);
        }

        [Test]
        public void FenWaterPaintRechecksGrassCoatingsMemoryAndCurrentGraph()
        {
            var grass = Add("Grass");
            FenWater();
            var art = new FlatPixelGreyboxCatalog.PaintArt(world, zone);
            var plain = CheckWaterPaint(art, "plain");
            var render = grass.GetPart<RenderPart>();
            render.VisualVariant = "custom grass";
            var reskin = CheckWaterPaint(art, "reskin");
            Assert.NotNull(reskin.ForegroundTile);
            Assert.AreSame(plain.GroundTile, reskin.GroundTile);
            render.VisualVariant = "";
            zone.TileState.AddCharge(X, Y, 1);
            Assert.AreEqual(plain, CheckWaterPaint(art, "charged water"));
            var cell = zone.GetCell(X, Y);
            cell.IsVisible = false;
            var memory = CheckWaterPaint(art, "remembered");
            Assert.True(memory.Remembered);
            NativeTile(memory.GroundTile, ForestGround);
            zone.TileState.WriteCoating(X, Y, "oil", 3);
            Assert.AreEqual(memory, CheckWaterPaint(art, "unseen spill"));
            cell.Explored = false;
            CheckWaterPaint(art, "unexplored", false);
            cell.IsVisible = cell.Explored = true;
            Assert.AreNotEqual(FlatPixelGreyboxGround.Water, CheckWaterPaint(art, "mixed").GroundKind);
            zone.TileState.Clear(X, Y);
            FenWater();
            var water = zone.TileState.Get(X, Y).Coatings[0];
            water.ProjectionOwnerId = "source";
            Assert.AreNotEqual(FlatPixelGreyboxGround.Water, CheckWaterPaint(art, "projected").GroundKind);
            water.ProjectionOwnerId = null;
            water.Turns = 3;
            Assert.AreNotEqual(FlatPixelGreyboxGround.Water, CheckWaterPaint(art, "temporary").GroundKind);
            water.Turns = ZoneTileState.Permanent;
            Assert.AreEqual(plain, CheckWaterPaint(art, "restored"));
            manager.SetActiveZone(new Zone(Home));
            CheckWaterPaint(art, "stale graph", false);
            Assert.False(art.GrovelandsMaterials.TryResolveWaterGround(zone, X, Y, out _, out _));
            manager.SetActiveZone(zone);
            Assert.AreEqual(plain, CheckWaterPaint(art, "current again"));
        }
    }
}
