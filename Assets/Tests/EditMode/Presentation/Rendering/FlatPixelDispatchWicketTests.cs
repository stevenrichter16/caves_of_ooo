using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FlatPixelDispatchWicketTests
    {
        [Test]
        public void DistantDischargeRedrawsTheVisibleBoardAndMemoryDoesNotShowItsCurrentArm()
        {
            using var content = new HaulingContentScope();
            content.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            var zone = manager.GetZone("Overworld.11.11.0");
            manager.SetActiveZone(zone);
            var board = zone.GetReadOnlyEntities().Single(e => e.HasPart<DispatchWicketIndicatorPart>());
            var link = board.GetPart<DispatchWicketIndicatorPart>();
            var wall = zone.GetEntityCell(board);
            var wicket = zone.GetCell(link.WicketX, link.WicketY);
            var beam = zone.GetEntityCell(zone.GetReadOnlyEntities().Single(e => e.GetProperty("SpreadWorksite.Role") == "haul-bypass"));
            int dx = (wicket.X - beam.X) / 6, dy = (wicket.Y - beam.Y) / 6;
            int midX = (wicket.X + beam.X) / 2, midY = (wicket.Y + beam.Y) / 2;
            FieldOfView.Compute(zone, wall.X + (wall.X - midX - dx) / 2, wall.Y + (wall.Y - midY - dy) / 2, 16);
            Assert.True(wall.IsVisible);
            Assert.False(wicket.Explored);
            using var atlas = new FlatPixelGreyboxCatalog();
            Assert.True(atlas.TryResolvePresentation(zone, wall.X, wall.Y, out var up));
            Assert.AreSame(board, up.Owner);
            Assert.True(up.NativeForeground);
            Assert.True(wall.BlocksMovement());

            var stepper = content.Factory.CreateEntity("MarlbackSoursprayer");
            Assert.True(zone.AddEntity(stepper, wicket.X + dx, wicket.Y + dy));
            bool redrawn = false;
            var previous = ZoneRenderHooks.CellDirtyCallback;
            try
            {
                ZoneRenderHooks.CellDirtyCallback += (x, y, source) =>
                {
                    if (x == wall.X && y == wall.Y && source == "DispatchWicket") redrawn = true;
                };
                Assert.True(MovementSystem.TryMoveDetailed(stepper, zone, -dx, -dy).Moved);
            }
            finally { ZoneRenderHooks.CellDirtyCallback = previous; }
            Assert.True(redrawn);
            Assert.True(atlas.TryResolvePresentation(zone, wall.X, wall.Y, out var down));
            Assert.AreSame(board, down.Owner);
            Assert.True(down.NativeForeground);
            Assert.AreNotSame(up.ForegroundTile, down.ForegroundTile);
            Assert.True(atlas.TryGetPresentationSubjectSprite(zone, board, wall.X, wall.Y, out var portrait, out _));
            Assert.AreSame(down.ForegroundTile.sprite, portrait);

            wall.IsVisible = false;
            Assert.True(atlas.TryResolvePresentation(zone, wall.X, wall.Y, out var memory));
            Assert.True(memory.Remembered);
            Assert.AreNotSame(up.ForegroundTile, memory.ForegroundTile);
            Assert.AreNotSame(down.ForegroundTile, memory.ForegroundTile);
            Assert.False(atlas.TryGetPresentationSubjectSprite(zone, board, wall.X, wall.Y, out _, out _));
        }
    }
}
