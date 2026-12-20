using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase(false)] [TestCase(true)]
        public void DeathAtTheNextStopLeavesOneLotWithNoNewsOrImaginaryDischarge(bool delayed)
        {
            Open(64);
            clock.AdvanceClock(1110);
            var actor = service.Worker;
            var scene = actor.SpatialZone;
            Assert.AreNotEqual(player.SpatialZone, scene);
            var at = scene.GetEntityCell(actor);
            at.IsVisible = true; at.Explored = false;
            var shipment = FreightStopsPart.Order(service.Away, service.LastOrderID);
            var lot = shipment.Cargo;
            int drams = TradeSystem.GetDrams(service.Home);
            actor.GetStat("Hitpoints").BaseValue = 1;
            if (delayed) Assert.True(actor.ApplyEffect(new BleedingEffect(100, "1d2"), null, scene));
            MessageLog.Clear();
            int noise = player.GetIntProperty(Noise.Property, -1);
            if (!delayed) CombatSystem.ApplyDamage(actor, 10, null, scene);
            clock.AdvanceClock(21);
            Assert.True(CombatSystem.IsDeathHandled(actor));
            Assert.AreSame(scene, lot.SpatialZone);
            Assert.AreSame(at, scene.GetEntityCell(lot));
            Assert.IsNull(lot.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, at.Objects.Count(o => o.ID == lot.ID));
            Assert.NotNull(lot.GetPart<CommercialLotPart>());
            Assert.AreEqual(0, MessageLog.Count, string.Join(" ", MessageLog.GetMessages()));
            Assert.False(MessageLog.HasPendingAnnouncement);
            Assert.AreEqual(noise, player.GetIntProperty(Noise.Property, -1));
            Assert.False(at.Explored);
            Assert.IsNull(player.GetPart<WayReportsPart>());
            Assert.IsEmpty(world.GetPart<JourneySchedulePart>().Workers);
            Assert.AreEqual(drams, TradeSystem.GetDrams(service.Home));
            Assert.AreEqual(20, WorkEscrowPart.Find(service.Away, service.LastOrderID).Amount);
            Assert.AreEqual(0, TradeSystem.GetDrams(actor));
            Assert.AreEqual(CommercialPhase.InTransit, shipment.Phase);
            Reload();
            shipment = FreightStopsPart.Order(service.Away, service.LastOrderID);
            Assert.AreSame(map.CachedZones[scene.ZoneID], shipment.Cargo.SpatialZone);
            Assert.AreEqual(lot.ID, shipment.Cargo.ID);
            Assert.True(CombatSystem.IsDeathHandled(shipment.Worker));
        }
    }
}
