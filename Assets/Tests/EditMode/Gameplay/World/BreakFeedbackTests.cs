using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class BreakFeedbackTests : FiftyWorldFixture
    {
        private Entity Ready(string blueprint)
        {
            var target = Place(blueprint);
            var cell = Zone.GetEntityCell(target);
            cell.IsVisible = cell.Explored = true;
            target.GetPart<DestructiblePart>().HP = 1;
            return target;
        }

        private void Strike(Entity target)
            => DestructionSystem.StrikeStructure(target, Actor, Zone, new System.Random(17));

        [TestCase("Chest")]
        [TestCase("BaseChest")]
        [TestCase("LockedChest")]
        [TestCase("WoodenBarrel")]
        [TestCase("Crate")]
        public void BreakingEmptyWoodenStorageExplainsTheLossOnlyOnTheLastBlow(string blueprint)
        {
            var target = Ready(blueprint);
            var part = target.GetPart<DestructiblePart>();
            part.HP = 100;
            string hint = Actions(target).Single(row => row.Command == DestructiblePart.BreakCommand).Hint;
            Assert.That(hint, Does.Contain("ground").And.Contain("no timber"));
            Strike(target);
            Assert.That(MessageLog.GetLast(), Does.Not.Contain("splinter"));
            part.HP = 1;
            Strike(target);
            Assert.That(MessageLog.GetLast(), Does.Contain("destroyed").And.Contain("splinter")
                .And.Contain("No usable timber").And.Not.Contain("hatchet"));
            Assert.That(Zone.GetEntityCell(target), Is.Null);
            Assert.That(Count("SalvagedTimber"), Is.Zero);
            var revision = MessageLog.Revision;
            DestructionSystem.Destroy(target, Actor, Zone, "again");
            Assert.That(MessageLog.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void StoredTimberSpillsOnceAndDoesNotGetALossNotice()
        {
            var target = Ready("BaseChest");
            var cell = Zone.GetEntityCell(target);
            var plank = Factory.CreateEntity("SalvagedTimber");
            Assert.True(target.GetPart<ContainerPart>().AddItem(plank));
            Strike(target);
            Assert.That(MessageLog.GetLast(), Does.Contain("destroyed").And.Not.Contain("splinter"));
            Assert.That(Zone.GetEntityCell(plank), Is.SameAs(cell));
            Assert.That(plank.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(Count("SalvagedTimber"), Is.EqualTo(1));
        }

        [TestCase("DeadTree", "hatchet")]
        [TestCase("OverturnedCart", "Dismantle")]
        [TestCase("BerryBush", "Harvest")]
        [TestCase("DryBrush", "kindling")]
        public void AVisibleHarvestHasASpecificAlternativeToBreaking(string blueprint, string alternative)
        {
            var target = Ready(blueprint);
            var harvest = target.GetPart<HarvestablePart>();
            Strike(target);
            Assert.That(MessageLog.GetLast(), Does.Contain(alternative));
            Assert.That(Count(harvest.YieldBlueprint), Is.Zero);
        }

        [Test]
        public void NoSalvageAdviceForUnseenSpentOrIndirectDamage()
        {
            var hidden = Ready("BaseChest");
            Zone.GetEntityCell(hidden).IsVisible = false;
            Strike(hidden);
            Assert.That(MessageLog.GetLast(), Does.Not.Contain("splinter"));
            var picked = Ready("BerryBush");
            picked.GetPart<HarvestablePart>().Harvested = true;
            Strike(picked);
            Assert.That(MessageLog.GetLast(), Does.Not.Contain("Harvest"));
            var chest = Ready("BaseChest");
            DestructionSystem.RouteDamage(chest, new Damage(20), Actor, Zone);
            Assert.That(MessageLog.GetLast(), Does.Contain("destroyed").And.Not.Contain("splinter"));
        }
    }
}
