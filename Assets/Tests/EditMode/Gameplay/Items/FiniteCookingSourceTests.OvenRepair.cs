using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FiniteCookingSourceTests
    {
        const string OvenGuide = "OvenBuildersGuide";
        const string OvenClay = "FireClay";

        [Test]
        public void MendingBookNamesTheOvenAndTheFarmerWhoCanAcceptTheRite()
        {
            var book = factory.CreateEntity("MendingRiteGrimoire");
            var rite = book.GetPart<GrimoirePart>();
            Assert.AreEqual(SettlementSiteDefinitions.OvenKnowledgeProperty, rite.KnowledgeProperty);
            StringAssert.Contains("oven", book.GetPart<ExaminablePart>().GetDescriptionText());
            StringAssert.Contains("farmer", rite.LearnMessage);
            StringAssert.Contains("oven", rite.LearnMessage);
        }

        [TestCase(RepairStage.Fouled)]
        [TestCase(RepairStage.TemporarilyPurified)]
        [TestCase(RepairStage.StableRepair)]
        public void OvenDirectsTheMendingRiteToTheFarmerOnlyWhileCracked(RepairStage stage)
        {
            var (oven, site) = PlaceVillageCookingOven(stage);
            string text = ExamineDocumentBuilder.BuildWorld(oven, zone, zone.GetEntityCell(oven), actor).ToPlainText();
            Assert.AreEqual(stage == RepairStage.Fouled, text.Contains("farmer"));
            if (stage == RepairStage.Fouled)
            {
                StringAssert.Contains("mending rite", text);
                StringAssert.Contains("oven builder's guide", text);
            }
            Assert.AreEqual(stage, site.Stage);
        }

        [TestCase(RepairStage.Fouled, 3)]
        [TestCase(RepairStage.TemporarilyPurified, 1)]
        public void RebuildingAtTheOvenConsumesOneClayKeepsTheGuideAndCannotReplay(RepairStage start, int quantity)
        {
            var (oven, site) = PlaceVillageCookingOven(start);
            var guide = CarryOvenSupply(OvenGuide);
            var clay = CarryOvenSupply(OvenClay, quantity);
            var row = ReadyOvenRepairRows(oven).Single();
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));

            Assert.True(InventorySystem.PerformAction(actor, oven, row.Command, zone));
            Assert.That(site.Stage, Is.EqualTo(RepairStage.StableRepair));
            Assert.That(site.ResolvedByMethod, Is.EqualTo(RepairMethodId.OvenRebuild));
            Assert.That(site.OutcomeTier, Is.EqualTo(RepairOutcomeTier.Stable));
            Assert.That(site.RelapseAtTurn, Is.Null);
            Assert.That(guide.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            Assert.That(Units(OvenGuide), Is.EqualTo(1));
            Assert.That(Units(OvenClay), Is.EqualTo(quantity - 1));
            if (quantity == 1) Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.Null);
            else Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            Assert.That(ReadyOvenRepairRows(oven), Is.Empty);

            Assert.False(InventorySystem.PerformAction(actor, oven, row.Command, zone));
            Assert.That(Units(OvenClay), Is.EqualTo(quantity - 1));
            Assert.That(Units(OvenGuide), Is.EqualTo(1));
        }

        [TestCase(RepairStage.StableRepair, true, true)]
        [TestCase((RepairStage)99, true, true)]
        [TestCase(RepairStage.Fouled, false, true)]
        [TestCase(RepairStage.Fouled, true, false)]
        public void OvenRebuildIsUnavailableForInvalidStagesOrMissingLooseSupplies(RepairStage stage, bool hasGuide, bool hasClay)
        {
            var (oven, site) = PlaceVillageCookingOven(stage);
            if (hasGuide) CarryOvenSupply(OvenGuide);
            if (hasClay) CarryOvenSupply(OvenClay);

            Assert.That(ReadyOvenRepairRows(oven), Is.Empty);
            Assert.That(site.Stage, Is.EqualTo(stage));
            Assert.That(Units(OvenGuide), Is.EqualTo(hasGuide ? 1 : 0));
            Assert.That(Units(OvenClay), Is.EqualTo(hasClay ? 1 : 0));
        }

        [TestCase(true, "fire clay")]
        [TestCase(false, "oven builder's guide")]
        public void OvenRebuildNamesTheMissingSupplyInTheMenu(bool hasGuide, string missing)
        {
            var (oven, _) = PlaceVillageCookingOven(RepairStage.Fouled);
            CarryOvenSupply(hasGuide ? OvenGuide : OvenClay);
            var cell = zone.GetEntityCell(oven);
            var row = WorldInteractionSystem.GatherCellActions(WorldInteractionSystem.ResolveTarget(cell, actor), cell, actor)
                .Single(action => action.Name == "RebuildOven");
            Assert.That(row.IsDisabled, Is.True);
            Assert.That(row.DisabledReason, Does.Contain(missing));
            Assert.That(row.DisabledReason.Contains("elder"), Is.EqualTo(!hasGuide));
        }

        [TestCase(OvenGuide)]
        [TestCase(OvenClay)]
        public void OvenRebuildCannotSpendSuppliesBookedForFreight(string booked)
        {
            var (oven, site) = PlaceVillageCookingOven(RepairStage.Fouled);
            var guide = CarryOvenSupply(OvenGuide);
            var clay = CarryOvenSupply(OvenClay, 2);
            var command = ReadyOvenRepairRows(oven).Single().Command;
            (booked == OvenGuide ? guide : clay).AddPart(new LocalPorterReservationPart());

            Assert.That(ReadyOvenRepairRows(oven), Is.Empty);
            Assert.False(InventorySystem.PerformAction(actor, oven, command, zone));
            Assert.That(site.Stage, Is.EqualTo(RepairStage.Fouled));
            Assert.That(Units(OvenClay), Is.EqualTo(2));
        }

        [TestCase("guide removed")]
        [TestCase("actor moves")]
        [TestCase("actor stunned")]
        [TestCase("observer fails")]
        public void OvenRebuildRollsBackOnlyItsPaymentWhenTheStagedActionLosesAuthority(string change)
        {
            var (oven, site) = PlaceVillageCookingOven(RepairStage.Fouled);
            var guide = CarryOvenSupply(OvenGuide);
            var clay = CarryOvenSupply(OvenClay, 3);
            var row = ReadyOvenRepairRows(oven).Single();
            int tick = WorldClock.CurrentTick;
            if (change == "actor stunned") actor.AddPart(new StatusEffectsPart());
            var observer = new VillageOvenActionObserver { Change = () =>
            {
                if (change == "guide removed")
                {
                    Assert.True(actor.GetPart<InventoryPart>().RemoveObject(guide));
                    Assert.True(zone.AddEntity(guide, 10, 11));
                }
                else if (change == "actor moves") Assert.True(zone.MoveEntity(actor, 8, 10));
                else if (change == "actor stunned") Assert.True(actor.ApplyEffect(new StunnedEffect(2)));
                else throw new InvalidOperationException("Oven rebuild late action probe");
            } };
            actor.AddPart(observer);

            Assert.False(InventorySystem.PerformAction(actor, oven, row.Command, zone));
            Assert.That(observer.Calls, Is.EqualTo(1));
            Assert.That(WorldClock.CurrentTick, Is.EqualTo(tick));
            Assert.That(site.Stage, Is.EqualTo(RepairStage.Fouled));
            Assert.That(site.ResolvedByMethod, Is.EqualTo(RepairMethodId.None));
            Assert.That(Units(OvenClay), Is.EqualTo(3));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            if (change == "guide removed") Assert.That(zone.GetEntityPosition(guide), Is.EqualTo((10, 11)));
            else Assert.That(guide.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            Assert.That(zone.GetEntityPosition(actor), Is.EqualTo(change == "actor moves" ? (8, 10) : (10, 10)));
        }

        [Test]
        public void TheExistingSettlementRepairInvalidatesAnOlderOvenRebuildQuote()
        {
            var (oven, site) = PlaceVillageCookingOven(RepairStage.Fouled);
            var guide = CarryOvenSupply(OvenGuide);
            CarryOvenSupply(OvenClay, 3);
            var row = ReadyOvenRepairRows(oven).Single();
            var settlement = WorldLocationContext.For(zone).SettlementManager;

            Assert.True(settlement.ApplyRepairMethod(zone.ZoneID, SettlementSiteDefinitions.VillageOvenSiteId,
                RepairMethodId.OvenRebuild, actor));
            Assert.That(site.Stage, Is.EqualTo(RepairStage.StableRepair));
            Assert.That(Units(OvenClay), Is.EqualTo(2));
            Assert.False(InventorySystem.PerformAction(actor, oven, row.Command, zone));
            Assert.That(Units(OvenClay), Is.EqualTo(2));
            Assert.That(guide.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
        }

        Entity CarryOvenSupply(string blueprint, int quantity = 1)
        {
            var item = factory.CreateEntity(blueprint);
            item.GetPart<StackerPart>().StackCount = quantity;
            Assert.True(actor.GetPart<InventoryPart>().AddObject(item));
            Assert.That(item.GetPart<PhysicsPart>().InInventory, Is.SameAs(actor));
            return item;
        }

        InventoryAction[] ReadyOvenRepairRows(Entity oven)
        {
            var cell = zone.GetEntityCell(oven);
            var target = WorldInteractionSystem.ResolveTarget(cell, actor);
            return WorldInteractionSystem.GatherCellActions(target, cell, actor).Where(row => !row.IsDisabled
                && (row.Name?.IndexOf("rebuild", StringComparison.OrdinalIgnoreCase) >= 0
                    || row.Display?.IndexOf("rebuild", StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
        }
    }
}
