using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class PeatWorksFrameMarkTests
    {
        const string Mark = "The timber is branded “North Shed.” A pot with a coiled tube drips into an oil lamp.";
        EntityFactory factory, oldFactory;
        Zone works, oldZone;
        OverworldZoneManager manager;
        Entity player, frame;
        Cell FrameCell => works.GetCell(27, 16);

        [SetUp]
        public void AtGeneratedFrame()
        {
            oldFactory = HarvestablePart.Factory;
            oldZone = SettlementRuntime.ActiveZone;
            factory = HarvestablePart.Factory = SoddenDistrictGenerationTests.Factory();
            manager = OverworldZoneManager.CreateDetached(factory, 65, true);
            manager.SetActiveZone(SoddenDistrictPlan.WorksZoneID);
            works = SettlementRuntime.ActiveZone = manager.ActiveZone;
            frame = FrameCell.Objects.Single(e => e.BlueprintName == "SoddenWorksSalvage");
            player = factory.CreateEntity("Player");
            Assert.True(works.AddEntity(player, 28, 15));
            FrameCell.Explored = FrameCell.IsVisible = true;
            MessageLog.Clear();
        }

        [TearDown]
        public void RestoreGlobals()
        {
            SettlementRuntime.ActiveZone = oldZone;
            HarvestablePart.Factory = oldFactory;
            MessageLog.Clear();
        }

        Entity Hatchet(Entity actor)
        {
            var hatchet = factory.CreateEntity("Hatchet");
            Assert.True(actor.GetPart<InventoryPart>().AddObject(hatchet));
            return hatchet;
        }

        bool Harvest(Entity actor) => InventorySystem.ExecuteCommand(
            new PerformInventoryActionCommand(frame, "Harvest"), actor, works).Success;

        string QuickRead() => frame.GetPart<ExaminablePart>().BuildWorldExamineLine(works, FrameCell, player);
        string FullRead() => string.Join("\n", ExamineDocumentBuilder.BuildWorld(frame, works, FrameCell, player)
            ?.Sections.Select(section => section.Text) ?? Enumerable.Empty<string>());
        static int Timber(System.Collections.Generic.IEnumerable<Entity> items) => items
            .Where(e => e.BlueprintName == "SalvagedTimber").Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1);

        [Test]
        public void RetainedFrameReadsTheSameWhenTheOriginalCaseIsFullEmptyOrGone()
        {
            string id = frame.ID;
            var state = GameSessionState.Capture("frame-mark", "traveler", manager, null, player);
            using var save = new MemoryStream();
            state.Save(new SaveWriter(save));
            save.Position = 0;
            var restored = GameSessionState.Load(new SaveReader(save, factory));
            works = SettlementRuntime.ActiveZone = restored.ZoneManager.ActiveZone;
            frame = FrameCell.Objects.Single(e => e.ID == id);
            player = restored.Player;
            FrameCell.Explored = FrameCell.IsVisible = true;
            Assert.That(frame.GetPart<ExaminablePart>().Text, Does.Not.Contain(Mark), "saved authored prose");
            var fieldCase = works.GetReadOnlyEntities().Single(e => e.BlueprintName == "PeatWorksStillCase");
            var contents = fieldCase.GetPart<ContainerPart>();
            var kit = contents.Contents.Single(e => e.BlueprintName == "CampStill");
            var rows = WorldMenuLayout.Target(WorldInteractionSystem.ResolveTarget(FrameCell, player), FrameCell, player);
            Assert.That(rows.Any(r => r.Command == "Examine"), Is.True);
            Assert.That(QuickRead(), Does.Contain("Four sound timber lengths").And.Contain("hatchet").And.Contain(Mark));
            Assert.That(FullRead(), Does.Contain(Mark));
            Assert.True(contents.RemoveItem(kit));
            Assert.That(FullRead(), Does.Contain(Mark));
            Assert.True(works.RemoveEntity(fieldCase));
            Assert.That(QuickRead(), Does.Contain(Mark));
            Assert.False(frame.GetPart<HarvestablePart>().Harvested);
        }

        [TestCase(4)] [TestCase(2)] [TestCase(0)]
        public void CommittedOrdinaryHarvestShowsOneMarkWithItsFourPackedOrDroppedBoards(int space)
        {
            Hatchet(player);
            var pack = player.GetPart<InventoryPart>();
            pack.MaxWeight = pack.GetCarriedWeight() + space;
            Assert.True(Harvest(player));
            Assert.AreEqual(space, Timber(pack.Objects));
            Assert.AreEqual(4 - space, Timber(FrameCell.Objects));
            Assert.IsNull(works.GetEntityCell(frame));
            Assert.AreEqual(1, MessageLog.GetMessages().Count(line => line.Contains(Mark)));
            Assert.False(Harvest(player));
            Assert.AreEqual(1, MessageLog.GetMessages().Count(line => line.Contains(Mark)));
        }

        [TestCase("hidden cell")] [TestCase("invisible frame")] [TestCase("wrong role")]
        [TestCase("wrong site")] [TestCase("spent")]
        public void OtherOrUndisclosedTimberDoesNotSupplyTheMark(string state)
        {
            if (state == "hidden cell") FrameCell.IsVisible = false;
            if (state == "invisible frame") frame.GetPart<RenderPart>().Visible = false;
            if (state == "wrong role") frame.Properties.Remove(SoddenDistrictBuilder.RoleKey);
            if (state == "wrong site")
            {
                Assert.True(works.RemoveEntity(frame));
                Assert.True(works.RemoveEntity(player));
                works = SettlementRuntime.ActiveZone = new Zone("Overworld.16.7.0");
                Assert.True(works.AddEntity(frame, 27, 16));
                Assert.True(works.AddEntity(player, 28, 15));
                FrameCell.Explored = FrameCell.IsVisible = true;
            }
            if (state == "spent") frame.GetPart<HarvestablePart>().Harvested = true;
            Assert.That(QuickRead(), Does.Not.Contain(Mark));
            Assert.That(FullRead(), Does.Not.Contain(Mark));
            Hatchet(player);
            Assert.AreEqual(state != "spent", Harvest(player));
            Assert.False(MessageLog.GetMessages().Any(line => line.Contains(Mark)));
        }

        [Test]
        public void NoBrandAnnouncementForAnNpcOrFailedPlayerHarvest()
        {
            Assert.False(Harvest(player));
            var worker = factory.CreateEntity("Villager");
            Assert.True(works.AddEntity(worker, 28, 16));
            Hatchet(worker);
            Assert.True(Harvest(worker));
            Assert.False(MessageLog.GetMessages().Any(line => line.Contains(Mark)));
        }

        sealed class BreakHatchetAfterAction : Part
        {
            public Entity Hatchet;
            public override bool HandleEvent(GameEvent ev)
            {
                if (ev.ID == "AfterInventoryAction") Hatchet.ApplyEffect(new BrokenEffect());
                return true;
            }
        }

        [Test]
        public void LateRejectedHarvestRestoresTheFrameWithoutAnnouncingTheMark()
        {
            player.AddPart(new BreakHatchetAfterAction { Hatchet = Hatchet(player) });
            Assert.False(Harvest(player));
            Assert.AreSame(FrameCell, works.GetEntityCell(frame));
            Assert.False(frame.GetPart<HarvestablePart>().Harvested);
            Assert.Zero(Timber(player.GetPart<InventoryPart>().Objects) + Timber(FrameCell.Objects));
            Assert.False(MessageLog.GetMessages().Any(line => line.Contains(Mark)));
        }
    }
}
