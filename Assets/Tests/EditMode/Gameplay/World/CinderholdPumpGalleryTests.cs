using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CinderholdPumpGalleryTests : FiftyWorldFixture
    {
        [TestCase(84, false)]
        [TestCase(419, true)]
        public void RepairedOrSealedGalleryHasFiniteToolsAndAnExitAfterRelapse(int seed, bool seal)
        {
            var world = OverworldZoneManager.CreateDetached(Factory, seed, true);
            Zone.ZoneID = CinderholdCompositionPlan.ZoneID;
            world.SetActiveZone(Zone);
            var settlement = world.SettlementManager.GetOrCreateSettlement(Zone.ZoneID, world.WorldMap.GetPOI(6, 6));
            var site = settlement.GetSite("Pump");
            var pump = Place("MinePump");
            var marker = pump.GetPart<PlaceSiteObjectPart>();
            marker.Place = "Cinderhold";
            marker.SiteId = "Pump";
            Assert.True(CinderholdPumpGallery.TryUse(Actor, Zone, true, world, out var blocked));
            Assert.False(blocked.Success);
            Assert.False(world.CachedZones.ContainsKey(CinderholdPumpGallery.Gallery));
            if (seal) settlement.SetCondition("Cinderhold.Sealed", true);
            else site.Stage = RepairStage.TemporarilyPurified;

            Assert.True(CinderholdPumpGallery.TryUse(Actor, Zone, true, world, out var descent));
            Assert.True(descent.Success, descent.ErrorReason);
            var gallery = descent.NewZone;
            world.SetActiveZone(gallery);
            var chest = gallery.GetReadOnlyEntitiesWithPart<ContainerPart>().Single();
            var bin = chest.GetPart<ContainerPart>();
            var axe = bin.Contents.Single();
            Assert.AreEqual("Hatchet", axe.BlueprintName);
            Assert.True(bin.RemoveItem(axe));
            Assert.True(Pack.AddObject(axe));
            site.Stage = RepairStage.Fouled;
            settlement.SetCondition("Cinderhold.Sealed", false);
            Assert.True(CinderholdPumpGallery.TryUse(Actor, gallery, false, world, out var ascent));
            Assert.True(ascent.Success, ascent.ErrorReason);
            Assert.AreSame(Zone, ascent.NewZone);
            world.SetActiveZone(Zone);
            world.UnloadZone(CinderholdPumpGallery.Gallery);
            Assert.AreSame(gallery, world.GetZone(CinderholdPumpGallery.Gallery));
            Assert.IsEmpty(bin.Contents);
            Assert.AreEqual(1, Pack.Objects.Count(item => item == axe));
            Assert.True(CinderholdPumpGallery.TryUse(Actor, Zone, true, world, out blocked));
            Assert.False(blocked.Success);
        }
    }
}
