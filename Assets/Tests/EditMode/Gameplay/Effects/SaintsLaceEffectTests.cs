using System.Collections.Generic;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SaintsLaceEffectTests
    {
        Zone zone;
        Entity wearer, east;
        SaintsLaceEffect lace;

        [SetUp]
        public void Setup()
        {
            zone = new Zone("Overworld.8.8.0");
            foreach (var cell in zone.Cells) cell.IsVisible = cell.Explored = true;
            wearer = Body(10, 10);
            wearer.SetTag("Player");
            wearer.BlueprintName = "Player";
            east = Body(11, 10);
            lace = new SaintsLaceEffect();
            Assert.True(wearer.ApplyEffect(lace, wearer, zone));
        }

        Entity Body(int x, int y)
        {
            var body = new Entity { ID = $"lace-{x}-{y}", BlueprintName = "Creature" };
            body.SetTag("Creature");
            body.AddPart(new RenderPart { Visible = true, DisplayName = body.ID, RenderString = "c" });
            body.AddPart(new PhysicsPart { Solid = true });
            foreach (var stat in new[] { "Speed", "Hitpoints" })
                body.Statistics[stat] = new Stat { Owner = body, Name = stat, BaseValue = 100, Min = 0, Max = 100 };
            Assert.True(zone.AddEntity(body, x, y));
            return body;
        }

        void Hit(int amount) => CombatSystem.ApplyDamage(wearer, amount, east, zone);
        static void End(Entity actor) => actor.FireEventAndRelease(GameEvent.New("EndTurn"));

        [Test]
        public void DamageAndBreaksAreReportedOnlyOnceEvenWhenCompletelyBlocked()
        {
            var breaks = new List<(Entity, Zone, int, int, Entity)>();
            var incoming = new List<int>();
            int blocked = 0;
            wearer.AddPart(new EventCaptureProbe { OnEvent = e =>
            {
                if (e.ID == "DamageFullyResisted") blocked++;
                if (e.ID == "TakeDamage") incoming.Add(e.GetIntParameter("Amount"));
            } });
            void Report(Entity actor, Zone area, int i, int amount, Entity attacker)
                => breaks.Add((actor, area, i, amount, attacker));
            SaintsLaceEffect.Broken += Report;
            try
            {
                Hit(1);
                Assert.AreEqual(13, lace.Mask);
                Hit(9);
            }
            finally { SaintsLaceEffect.Broken -= Report; }
            Assert.AreEqual(1, blocked);
            CollectionAssert.AreEqual(new[] { 5 }, incoming);
            Assert.AreEqual(95, wearer.GetStatValue("Hitpoints"));
            Assert.AreEqual(2, lace.Remaining);
            StringAssert.Contains("2/4 fronds", EffectDescriber.Describe(lace));
            CollectionAssert.AreEqual(new[] { (wearer, zone, 1, 1, east), (wearer, zone, 2, 4, east) }, breaks);
        }

        [Test]
        public void ZeroVetoAndEarlierMitigationLeaveLaceIntact()
        {
            Hit(0);
            wearer.Statistics["HeatResistance"] = new Stat
                { Name = "HeatResistance", Owner = wearer, BaseValue = 100, Max = 100 };
            CombatSystem.ApplyDamage(wearer, 10, "Heat", east, zone);
            wearer.AddPart(new BeforeTakeDamageReducerProbe { ReduceBy = 2 });
            Hit(2);
            wearer.AddPart(new BeforeTakeDamageVetoProbe());
            Hit(20);
            Assert.AreEqual(100, wearer.GetStatValue("Hitpoints"));
            Assert.AreEqual(15, lace.Mask);
            Assert.False(lace.Interrupted);
        }

        [Test]
        public void ResistancePrecedesLaceAndSharedWoundSeesOnlyActualLoss()
        {
            var caster = Body(10, 8);
            Assert.True(SharedWoundEffect.TryLink(caster, wearer, zone));
            wearer.Statistics["HeatResistance"] = new Stat
                { Name = "HeatResistance", Owner = wearer, BaseValue = 50, Max = 100 };
            CombatSystem.ApplyDamage(wearer, 28, "Heat", east, zone);
            Hit(2);
            Assert.AreEqual(90, wearer.GetStatValue("Hitpoints"));
            Assert.AreEqual(97, east.GetStatValue("Hitpoints"));
            Assert.AreEqual(2, lace.Remaining);
        }

        [Test]
        public void QuietTurnsRestoreOneNeighbourAtATimeFromLivingTissue()
        {
            var growth = new List<int>();
            void Grow(Entity actor, Zone area, int index) => growth.Add(index);
            SaintsLaceEffect.Regrown += Grow;
            try
            {
                Hit(1);
                Hit(1);
                End(east);
                End(wearer);
                Assert.AreEqual(9, lace.Mask);
                End(wearer);
                Assert.AreEqual(11, lace.Mask);
                End(wearer);
                Assert.AreEqual(15, lace.Mask);
                End(wearer);
            }
            finally { SaintsLaceEffect.Regrown -= Grow; }
            CollectionAssert.AreEqual(new[] { 1, 2 }, growth);
            Assert.AreEqual(4, lace.Duration);
        }

        [Test]
        public void FinalFrondCannotReviveAndRecastingCannotRefillAHole()
        {
            Hit(1);
            Assert.False(wearer.ApplyEffect(new SaintsLaceEffect(), wearer, zone));
            Assert.AreEqual(3, lace.Remaining);
            for (int i = 0; i < 3; i++) Hit(1);
            Assert.False(wearer.HasEffect<SaintsLaceEffect>());
            End(wearer);
            End(wearer);
            Hit(5);
            Assert.AreEqual(95, wearer.GetStatValue("Hitpoints"));
        }

        [Test]
        public void EightOwnerTurnsExpireTheLaceWithoutLastMomentRegrowth()
        {
            for (int i = 0; i < 6; i++) End(wearer);
            CombatSystem.ApplyDamage(wearer, 3, null, null);
            End(wearer);
            Assert.AreEqual(1, lace.Duration);
            Assert.AreEqual(14, lace.Mask);
            End(wearer);
            Assert.False(wearer.HasEffect<SaintsLaceEffect>());
            Assert.AreEqual(14, lace.Mask);
        }

        [Test]
        public void TravelAndSaveRetainHolesAndInterruptedTurnWithoutCastingAgain()
        {
            using var scope = new HotbarSaveFixture(false, false);
            var other = new Zone("Overworld.9.8.0");
            var active = new List<SaintsLaceEffect>();
            SaintsLaceEffect.Collect(zone, active);
            CollectionAssert.AreEqual(new[] { lace }, active);
            End(wearer);
            Hit(3);
            Assert.True(zone.TryTransferEntityTo(wearer, other, 4, 5));
            SaintsLaceEffect.Collect(zone, active);
            Assert.IsEmpty(active);
            SaintsLaceEffect.Collect(other, active);
            CollectionAssert.AreEqual(new[] { lace }, active);
            var manager = OverworldZoneManager.CreateDetached(null, 64);
            manager.SetActiveZone(other);
            var state = GameSessionState.Capture("lace", "test", manager, new TurnManager(), wearer);
            int castCount = 0;
            void Cast(Entity actor, Zone area) => castCount++;
            SaintsLaceEffect.Cast += Cast;
            GameSessionState loaded;
            try { loaded = HotbarSaveFixture.RoundTrip(state); }
            finally { SaintsLaceEffect.Cast -= Cast; }
            Assert.Zero(castCount);
            SaintsLaceEffect.Collect(loaded.ZoneManager.ActiveZone, active);
            Assert.AreEqual(1, active.Count);
            Assert.AreSame(loaded.Player, active[0].Owner);
            Assert.AreEqual(7, active[0].Duration);
            End(loaded.Player);
            Assert.AreEqual(13, active[0].Mask);
            End(loaded.Player);
            Assert.AreEqual(15, active[0].Mask);
        }
    }
}
