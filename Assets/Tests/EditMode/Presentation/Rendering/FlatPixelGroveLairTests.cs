using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FlatPixelGroveLairTests
    {
        [TestCase(0, 44, "StairsDown", 0)]
        [TestCase(1, 36, "StairsUp", 1)]
        [TestCase(1, 44, "StairsDown", 0)]
        [TestCase(2, 36, "StairsUp", 1)]
        public void ActualStepsHaveDistinctTreadsAndCannotShowThroughCover(int depth, int x, string expected, int frame)
        {
            using (var scope = new DensityLootTestScope())
            using (var art = new FlatPixelGreyboxCatalog())
            {
                var m = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
                var z = m.GetZone(WorldMap.ToZoneID(1, 0, depth));
                var c = z.GetCell(x, 12);
                c.IsVisible = c.Explored = true;
                Assert.True(art.TryResolvePresentation(z, x, 12, out var view));
                var stair = view.Owner;
                Assert.AreEqual(expected, stair.BlueprintName);
                Assert.True(view.NativeForeground, "actual stair body");
                Assert.True(view.LocalGround, "keep the floor behind open pixels");
                Assert.True(art.TryGetPresentationSubjectSprite(z, stair, x, 12, out var sprite, out _));
                Assert.AreEqual("grove-steps", sprite.texture.name);
                Assert.AreEqual(frame * 16, sprite.rect.x);
                Assert.AreSame(view.ForegroundTile.sprite, sprite);
                Assert.True(art.TryResolvePresentation(z, x, 12, out var again));
                Assert.AreSame(view.ForegroundTile, again.ForegroundTile);
                Assert.AreEqual(1, m.CachedZoneCount, "painting cannot fetch the other floor");
                var blocker = scope.Factory.CreateEntity("Shambler");
                Assert.True(z.AddEntity(blocker, x, 12));
                Assert.True(art.TryResolvePresentation(z, x, 12, out var covered));
                Assert.AreSame(blocker, covered.Owner);
                Assert.AreNotSame(view.ForegroundTile, covered.ForegroundTile);
                Assert.True(covered.LocalGround);
                z.RemoveEntity(blocker);
                Assert.True(art.TryResolvePresentation(z, x, 12, out var restored));
                Assert.AreSame(view.ForegroundTile, restored.ForegroundTile);
                c.IsVisible = false;
                // The generic portrait API can return a fallback glyph for a supplied item.
                // No live stair may appear either there or on the remembered map.
                if (art.TryGetPresentationSubjectSprite(z, stair, x, 12, out var portrait, out _))
                    Assert.AreNotSame(sprite, portrait);
                if (art.TryResolvePresentation(z, x, 12, out var hidden))
                    Assert.False(hidden.NativeForeground);
                c.Explored = false;
                Assert.False(art.TryResolvePresentation(z, x, 12, out _));
                using (var selector = new FlatPixelFallbackCatalog())
                using (var materials = new FlatPixelGrovelandsMaterialsCatalog(selector))
                    Assert.False(materials.TryGetSubjectSprite(z, stair, x, 12, out _));
            }
        }

        [Test]
        public void OnlyTheCommittedChamberGetsUndergroundGrass()
        {
            using (var scope = new DensityLootTestScope())
            using (var art = new FlatPixelGreyboxCatalog())
            {
                var m = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
                string id = WorldMap.ToZoneID(1, 0, 1);
                var chamber = m.GetZone(id);
                var c = chamber.GetCell(40, 12);
                c.IsVisible = c.Explored = true;
                Assert.True(art.TryResolvePresentation(chamber, 40, 12, out var view));
                Assert.True(view.LocalGround);
                Assert.AreEqual("grove-steps", view.GroundTile.sprite.texture.name);
                Assert.GreaterOrEqual(view.GroundTile.sprite.rect.x, 32);
                m.WorldMap.SetPOI(1, 0, null);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(chamber));
                var standIn = new Zone(id);
                m.SetActiveZone(standIn);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(standIn));
            }
        }

        [TestCase(1)]
        [TestCase(7)]
        public void NaturalEntranceKeepsSurfaceArtworkButNotOnAReplacement(int x)
        {
            using (var scope = new DensityLootTestScope())
            {
                var m = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
                var id = WorldMap.ToZoneID(x, 0);
                var at = m.WorldMap.GetPOI(x, 0);
                Assert.AreEqual(POIType.Lair, at?.Type);
                var surface = m.GetZone(id);
                Assert.False(LairStacks.Inspect(m, id).Legacy);
                Assert.True(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
                Assert.AreEqual(1, m.CachedZoneCount);
                m.WorldMap.SetPOI(x, 0, null);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
                m.WorldMap.SetPOI(x, 0, at);
                Assert.True(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
                var lowerId = WorldMap.ToZoneID(x, 0, 1);
                Assert.True(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(m.GetZone(lowerId)));
                var unknown = new Zone(lowerId);
                m.SetActiveZone(unknown);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(unknown));
                var replacement = new Zone(id);
                m.SetActiveZone(replacement);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(replacement));
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(surface));
            }
        }

        [Test]
        public void AMapLabelAloneCannotRepaintAnUnknownEntrance()
        {
            using (var scope = new DensityLootTestScope())
            {
                var m = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
                var z = new Zone(WorldMap.ToZoneID(1, 0));
                m.SetActiveZone(z);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(z));
                m.GetZone(z.ZoneID);
                Assert.True(LairStacks.Inspect(m, z.ZoneID).Legacy);
                Assert.False(FlatPixelGrovelandsMaterialsCatalog.IsSupportedZone(z));
            }
        }
    }
}
