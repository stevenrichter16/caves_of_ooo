using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Public blueprint parameter contract, independent of the new pallet.</summary>
    public sealed class ConnectedHarvestActionTextTests
    {
        [Test]
        public void HarvestingTwoCordNamesTheYieldOnceEvenAfterItStacks()
        {
            using var scope = new DensityLootTestScope();
            var previous = HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory = scope.Factory;
                var zone = new Zone("field");
                var bundle = scope.Factory.CreateEntity("RepairCordBundle");
                var actor = scope.Factory.CreateEntity("Player");
                Assert.True(zone.AddEntity(actor, 10, 10));
                Assert.True(zone.AddEntity(bundle, 11, 10));
                Assert.True(DensityHarvestSecurityTests.Act(bundle, actor, zone));
                var product = actor.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "KnotflaxCord");
                Assert.That(product.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
                Assert.That(MessageLog.GetLast(), Is.EqualTo("You harvest dry knotflax bundle: 2 x knotflax cord."));
            }
            finally { HarvestablePart.Factory = previous; }
        }

        [TestCase(false)] [TestCase(true)]
        public void ConfiguredDisplayUsesTheExistingHarvestCommandAndSurvivesSave(bool custom)
        {
            using (var scope = new DensityLootTestScope())
            {
                string expected = custom ? "dismantle for timber (2)" : "harvest";
                if (custom) scope.Factory.Blueprints["RepairClayBank"].Parts["Harvestable"]["ActionText"] = expected;
                var owner = scope.Factory.CreateEntity("RepairClayBank");
                var actor = scope.Factory.CreateEntity("Player");
                foreach (var source in new[] { owner, PartRoundTripHelper.RoundTripEntity(owner) })
                {
                    var action = WorldInteractionSystem.GatherActions(source, actor).Single(a => a.Command == "Harvest");
                    Assert.AreEqual(expected, action.Display);
                    Assert.AreEqual("Harvest", action.Name); Assert.AreEqual('h', action.Key);
                    source.GetPart<HarvestablePart>().Harvested = true;
                    Assert.False(WorldInteractionSystem.GatherActions(source, actor).Any(a => a.Command == "Harvest"));
                }
            }
        }
    }
}
