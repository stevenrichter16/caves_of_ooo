using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S12. Grit left at the Gleaners' post
    /// serves the delivery the player paid for, whichever walk they chose.</summary>
    public sealed class PorterRecordedWalkGritTests : FiftyWorldFixture
    {
        // The post offers grit for "this delivery" whichever walk was booked. A
        // porter on the player's own recorded walk used to stand beside it and wait.
        [TestCase(true)]
        [TestCase(false)]
        public void APorterOnARecordedWalkUsesTheGritLeftForThisDelivery(bool left)
        {
            using var content = new HaulingContentScope();
            var (ledger, clay) = Arrange(content);
            var marker = ledger.ParentEntity;
            var worker = ledger.Worker;
            var post = Zone.GetEntityCell(Actor);
            Assert.True(Pack.AddObject(content.Factory.CreateEntity("CoarseGrit")));
            Assert.True(worker.GetPart<LocalPorterPart>().TryQuote(Actor, ledger.Box, ledger.Shelf, Zone, out var quote, out var refused), refused);
            var steps = quote.Steps.ToList();

            // Walk the ground and save it, as a player would.
            Assert.True(Zone.MoveEntity(Actor, steps[0].X, steps[0].Y));
            Assert.True(RouteRecording.Start(Actor, Zone));
            for (int i = 1; i < steps.Count; i++)
                Assert.True(MovementSystem.TryMove(Actor, Zone, steps[i].X - steps[i - 1].X, steps[i].Y - steps[i - 1].Y));
            Assert.True(RouteRecording.Save(Actor, Zone, "dry way"));
            Assert.True(Zone.MoveEntity(Actor, post.X, post.Y));
            var choice = Actions(marker).SingleOrDefault(row => row.Command.StartsWith("LocalPorterHireVia:saved:", StringComparison.Ordinal));
            Assert.NotNull(choice);
            Assert.True(Act(marker, choice.Command));
            Assert.That(ledger.GuidedWalk?.Route.Name, Is.EqualTo("dry way"));
            Assert.True(ledger.TryAct(Zone));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Carrying));
            if (left)
                Assert.True(Act(marker, Actions(marker).Single(row => row.Name == "LeavePorterGrit" && !row.IsDisabled).Command));

            var start = Zone.GetEntityCell(worker);
            var step = steps[0];
            foreach (var (dx, dy) in new[] { (0, -1), (1, 0), (0, 1), (-1, 0) })
            {
                var neighbor = Zone.GetCell(start.X + dx, start.Y + dy);
                if (neighbor != null && neighbor != step) Zone.TileState.AddHeat(neighbor.X, neighbor.Y, 2);
            }
            Zone.TileState.WriteCoating(step.X, step.Y, "oil", 30);

            Assert.That(ledger.TryAct(Zone), Is.EqualTo(left));
            Assert.That(Zone.GetEntityCell(worker), Is.SameAs(start), "scattering is the turn's work");
            Assert.That(Zone.TileState.HasResidue(step.X, step.Y, CombatUtilityActions.GritResidue), Is.EqualTo(left));
            if (!left) return;

            Assert.True(ledger.TryAct(Zone));
            Assert.That(Zone.GetEntityCell(worker), Is.SameAs(step), "and the booked walk goes on from the same square");
            Assert.That(ledger.GuidedWalk?.Route.Name, Is.EqualTo("dry way"));
            for (int i = 0; i < 38 && ledger.Phase != LocalPorterPhase.Delivered; i++) ledger.TryAct(Zone);
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Delivered));
            Assert.That(ledger.Box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(clay));
        }

        private (LocalPorterLedgerPart ledger, Entity clay) Arrange(HaulingContentScope content)
        {
            content.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 64, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(GleanersDistrict.SurfaceID);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var marker = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "GleanersLoadingMarker");
            var ledger = marker.GetPart<LocalPorterLedgerPart>();
            var post = Zone.GetEntityCell(marker);
            Actor = content.Factory.CreateEntity("Player");
            Assert.True(Zone.AddEntity(Actor, post.X, post.Y));
            Pack.MaxWeight = 200;
            var clay = content.Factory.CreateEntity("PreparedLiningClay");
            Assert.True(Pack.AddObject(clay));
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(ledger.Box, clay), Actor, Zone).Success);
            TradeSystem.SetDrams(Actor, 50);
            return (ledger, clay);
        }
    }
}
