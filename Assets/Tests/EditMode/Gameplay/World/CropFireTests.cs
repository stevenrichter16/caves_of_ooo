using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S20: fire on the ground reaches what grows there, and water in the bed is what stops it.</summary>
    public sealed class CropFireTests : FiftyWorldFixture
    {
        [SetUp] public void Rules()
        {
            Diag.ResetAll(); MessageLog.Clear(); TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
            for (int x = 8; x < 15; x++) for (int y = 8; y < 13; y++) { var cell = Zone.GetCell(x, y); cell.IsVisible = cell.Explored = true; }
        }
        [TearDown] public void Forget() => TileReactionSystem.ResetForTests();
        void Fire(params int[] xs) => ZoneTileStateSystem.ApplyFireToTiles(Zone, xs.Select(x => new Point(x, 10)), Actor, "Test");
        bool Stands(Entity crop) => crop.SpatialZone == Zone;

        [Test] public void ADryCropBurnsWhereTheFireIsAndNowhereElse()
        {
            var burned = Crop(1, 0, 11); var beside = Crop(1, 0, 12);
            Fire(11);
            Assert.False(Stands(burned)); Assert.True(Stands(beside));
            Assert.AreEqual(1, Zone.GetCell(11, 10).Objects.Count(e => e.HasPart<CultivatedSoilPart>()), "the bed can be planted again");
            Assert.Zero(Count("CandyCarrot") + Count("CandyCarrotSeed"));
            StringAssert.Contains("burns away", string.Join("\n", MessageLog.GetRecent(5)));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "crop", Kind = "CropBurned" }).Records.Count);
        }
        [Test] public void AWateredBedLosesItsWaterFirst()
        {
            var crop = Crop(1, 30); var part = crop.GetPart<CropPart>();
            Fire(11);
            Assert.True(Stands(crop)); Assert.Zero(part.MoistureTicks); Assert.AreEqual(1, part.GrowthStage);
            Assert.AreNotEqual(CropPart.WET_SOIL_BG, crop.GetPart<RenderPart>().BackgroundColor);
            StringAssert.Contains("dries", string.Join("\n", MessageLog.GetRecent(5)));
            Fire(11);
            Assert.False(Stands(crop));
        }
        [Test] public void StandingWaterShieldsTheBed()
        {
            var crop = Crop(1, 0); Zone.TileState.WriteCoating(11, 10, "water", 20);
            Fire(11);
            Assert.True(Stands(crop)); Assert.False(Zone.TileState.HasCoating(11, 10, "water"));
        }
        [Test] public void OilThatCatchesNextDoorCarriesTheFireToTheCrop()
        {
            var crop = Crop(1, 0, 13); Zone.TileState.WriteCoating(12, 10, "oil", 20); Zone.TileState.WriteCoating(13, 10, "oil", 20);
            Fire(12);
            Assert.False(Stands(crop));
        }
        [Test] public void ColdAndChargeLeaveItStanding()
        {
            var crop = Crop(1, 0);
            ZoneTileStateSystem.ApplyColdToTile(Zone, 11, 10, Actor, "Test");
            ZoneTileStateSystem.AddCharge(Zone, 11, 10, 1, Actor, "Test"); ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor);
            Assert.True(Stands(crop));
        }
        [Test] public void AnUnseenFireSaysNothing()
        {
            var crop = Crop(1, 0); Zone.GetCell(11, 10).IsVisible = false;
            Fire(11);
            Assert.False(Stands(crop)); StringAssert.DoesNotContain("burns away", string.Join("\n", MessageLog.GetRecent(5)));
        }
    }
}
