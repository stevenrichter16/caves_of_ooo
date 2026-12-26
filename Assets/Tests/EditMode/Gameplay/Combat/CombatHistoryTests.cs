using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CombatHistoryTests
    {
        [SetUp, TearDown] public void Clear() => MessageLog.Clear();

        static Entity Actor(Zone zone, int x, int hp, string name)
        {
            var actor = new Entity { ID = name, BlueprintName = name };
            actor.SetTag("Creature");
            actor.AddPart(new RenderPart { DisplayName = name });
            actor.AddPart(new StatusEffectsPart());
            actor.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = hp, Owner = actor, Max = hp };
            zone.AddEntity(actor, x, 4);
            zone.GetCell(x, 4).IsVisible = true;
            return actor;
        }

        [Test]
        public void CountsCommittedLossOnceAndPreservesOverkillAndDeath()
        {
            var zone = new Zone("Fight");
            var victim = Actor(zone, 5, 3, "snake");
            CombatSystem.ApplyDamage(victim, 20, Actor(zone, 4, 40, "hunter"), zone);
            Assert.AreEqual(1, CombatHistory.Count);
            var facts = CombatHistory.At(0).Facts;
            var hit = facts.Single(f => f.Kind == CombatChange.Damage);
            Assert.AreEqual((3, 0), (hit.Before, hit.After));
            Assert.True(facts.Any(f => f.Kind == CombatChange.Detail && f.Text.StartsWith("20 ")));
            Assert.AreEqual(1, facts.Count(f => f.Kind == CombatChange.Death));
        }

        [Test]
        public void RepeatedActionsRemainDistinctThroughWorldTrafficAndTravel()
        {
            var zone = new Zone("Fight");
            var actor = Actor(zone, 4, 40, "hunter");
            var victim = Actor(zone, 5, 20, "snake");
            CombatSystem.ApplyDamage(victim, 2, actor, zone);
            CombatSystem.ApplyDamage(victim, 2, actor, zone);
            for (int i = 0; i < 600; i++) MessageLog.Add("World " + i);
            zone.RemoveEntity(victim);
            victim.GetPart<RenderPart>().DisplayName = "renamed";
            Assert.AreEqual(2, CombatHistory.Count);
            Assert.AreEqual(1, CombatHistory.At(0).Number);
            Assert.AreEqual(2, CombatHistory.At(1).Number);
            Assert.That(CombatHistory.At(0).Facts.Single(f => f.Kind == CombatChange.Damage).Subject, Does.Contain("snake"));
            Assert.False(CombatLogView.Combat);
            Assert.AreEqual(1, CombatLogView.Index);
            MessageLog.Clear();
            Assert.Zero(CombatHistory.Count);
            Assert.AreEqual(-1, CombatLogView.Index);
        }

        [Test]
        public void UnseenAttackerAndWeaponStayAnonymousEvenWhenTheVictimIsYou()
        {
            var zone = new Zone("Fight");
            var hero = Actor(zone, 4, 40, "hero");
            hero.SetTag("Player");
            var ambusher = Actor(zone, 5, 10, "ambusher");
            zone.GetCell(5, 4).IsVisible = false;
            var item = new Entity();
            item.AddPart(new RenderPart { DisplayName = "secret sabre" });
            var weapon = new MeleeWeaponPart { BaseDamage = "1d2" };
            item.AddPart(weapon);
            CombatSystem.PerformSingleAttack(ambusher, hero, weapon, true, zone, new System.Random(5));
            var entry = CombatHistory.At(0);
            Assert.NotNull(entry);
            string text = entry.Title + string.Join(" ", entry.Facts.Select(f => f.Subject + f.Text));
            Assert.That(text.ToLowerInvariant(), Does.Not.Contain("ambusher").And.Not.Contain("sabre"));
            using (MessageLog.WithoutObserver()) CombatSystem.ApplyDamage(hero, 2, ambusher, zone);
            Assert.AreEqual(1, CombatHistory.Count);
        }

        [Test]
        public void FatalBleedLinksBothWoundsWithoutChargingTheirDamageAgain()
        {
            var zone = new Zone("Fight");
            var victim = Actor(zone, 5, 1, "prey");
            victim.ApplyEffect(new BleedingEffect(12, "1d2"), Actor(zone, 4, 10, "first"), zone);
            victim.ApplyEffect(new BleedingEffect(16, "1d6"), Actor(zone, 6, 10, "second"), zone);
            var tick = GameEvent.New("BeginTakeAction");
            tick.SetParameter("Zone", (object)zone);
            victim.FireEventAndRelease(tick);
            var facts = CombatHistory.At(2).Facts;
            CollectionAssert.AreEqual(new[] { 1, 2 }, facts.Where(f => f.Origin != 0).Select(f => f.Origin));
            Assert.AreEqual(1, facts.Count(f => f.Kind == CombatChange.Damage));
            Assert.That(facts.Single(f => f.Kind == CombatChange.Death).Text.ToLowerInvariant(), Is.EqualTo("blood loss"));
        }

        [Test]
        public void ReloadRestoresTheRecordAndItsActiveEffectsOriginalSource()
        {
            using var fixture = new HotbarSaveFixture(false, false);
            MessageLog.Clear();
            var start = HotbarSaveFixture.MakeState(0, 0);
            start.Player.SetTag("Creature");
            Assert.True(start.Player.ApplyEffect(new FrozenEffect(0.6f), null, start.ZoneManager.ActiveZone));
            Assert.AreEqual(1, CombatHistory.Count);
            var old = CombatHistory.At(0);
            var loaded = HotbarSaveFixture.RoundTrip(start);
            Assert.AreEqual(old.Title, CombatHistory.At(0).Title);
            CollectionAssert.AreEqual(old.Facts, CombatHistory.At(0).Facts);
            loaded.Player.GetPart<StatusEffectsPart>().RemoveEffect<FrozenEffect>();
            Assert.AreEqual(1, CombatHistory.At(1).Facts.Single(f => f.Origin > 0).Origin);
        }

        [Test]
        public void OldWorldLogWithoutACombatSectionReplacesTheEntireSession()
        {
            var zone = new Zone("Fight");
            var hero = Actor(zone, 4, 40, "hunter");
            hero.SetTag("Player");
            hero.ApplyEffect(new FrozenEffect(0.5f), null, zone);
            Assert.AreEqual(1, CombatHistory.Count);
            MessageLog.Restore(null, null, 0, 0);
            Assert.AreEqual(0, CombatHistory.Count);
            hero.GetPart<StatusEffectsPart>().RemoveEffect<FrozenEffect>();
            Assert.AreEqual(0, CombatHistory.Count, "a previous session's effect must not point into this one");
            Assert.AreEqual(-1, CombatLogView.Index);
        }

        [Test]
        public void InterruptedPreparationHasNoInventedFlightOrLanding()
        {
            var zone = new Zone("Fight");
            var hero = Actor(zone, 4, 40, "hunter");
            hero.SetTag("Player");
            var state = new ThrowingStatePart { HasPreparation = true };
            hero.AddPart(state);
            hero.FireEventAndRelease(GameEvent.New("AfterMove"));
            Assert.False(state.HasPreparation);
            Assert.AreEqual(CombatChange.Ended, CombatHistory.At(0).Facts.Single().Kind);
        }
    }
}
