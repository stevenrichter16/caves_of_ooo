using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class LegacyDispatchWicketTests
    {
        [Test]
        public void PreviousGraphicsLeavesTheBoardGlyphVisibleAndShowsItsCurrentStrokeInExamine()
        {
            using var content = new HaulingContentScope();
            content.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            var zone = manager.GetZone("Overworld.11.11.0");
            manager.SetActiveZone(zone);
            var board = zone.GetReadOnlyEntities().Single(e => e.HasPart<DispatchWicketIndicatorPart>());
            var wall = zone.GetReadOnlyEntities().First(e => e.GetProperty("SpreadWorksite.Role") == "broken-wall" && e != board);
            var cell = zone.GetEntityCell(board);
            FieldOfView.Compute(zone, cell.X, cell.Y, 8);
            var catalog = Resources.Load<SpawnRing3DLibrary>(SpawnRing3DLibrary.ResourcePath).Definition;
            var original = SpawnRing3DRecipes.Resolve(zone, wall, catalog);
            Assert.NotNull(original.ModelId, "A plain generated wall keeps its native model.");
            var fallback = SpawnRing3DRecipes.Resolve(zone, board, catalog);
            Assert.Null(fallback.ModelId, "The static 3D wall would cover the live glyph.");
            Assert.AreSame(board, fallback.Owner);
            using var reader = new ExaminePortraitRenderer();
            void CheckArm(char glyph, string color)
            {
                var document = ExamineDocumentBuilder.BuildWorld(board, zone, cell);
                Assert.NotNull(document);
                var result = reader.GetPortrait(document, null); // Previous / non-flat portrait path.
                var sprite = CP437TilesetGenerator.GetTile(glyph).sprite;
                var r = sprite.rect; var image = sprite.texture;
                Assert.False(result.IsModel);
                Assert.AreSame(image, result.Texture);
                Assert.AreEqual(new Rect(r.x / image.width, r.y / image.height, r.width / image.width,
                    r.height / image.height), result.Uv);
                Assert.AreEqual(QudColorParser.Parse(color), result.Tint);
            }
            CheckArm('|', "&Y");
            var link = board.GetPart<DispatchWicketIndicatorPart>();
            var gate = zone.GetCell(link.WicketX, link.WicketY);
            var beam = zone.GetEntityCell(zone.GetReadOnlyEntities().Single(e => e.GetProperty("SpreadWorksite.Role") == "haul-bypass"));
            int dx = (gate.X - beam.X) / 6, dy = (gate.Y - beam.Y) / 6;
            var wildlife = content.Factory.CreateEntity("MarlbackSoursprayer");
            Assert.True(zone.AddEntity(wildlife, gate.X + dx, gate.Y + dy));
            Assert.True(MovementSystem.TryMoveDetailed(wildlife, zone, -dx, -dy).Moved);
            CheckArm('_', "&c");
            var seen = ExamineDocumentBuilder.BuildWorld(board, zone, cell);
            cell.IsVisible = false;
            Assert.Null(reader.GetPortrait(seen, null).Texture);
            Assert.AreEqual(original.ModelId, SpawnRing3DRecipes.Resolve(zone, wall, catalog).ModelId);
        }
    }
}
