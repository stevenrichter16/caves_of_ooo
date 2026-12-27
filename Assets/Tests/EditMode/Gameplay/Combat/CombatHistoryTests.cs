using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory;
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
        public void SoloConditionUsesItsWitnessedSiteAndDurationWithoutStealingAnAttackersPosition()
        {
            var zone = new Zone();
            var bog = Actor(zone, 54, 20, "peat bog");
            using (CombatHistory.Begin("Peat bog  /  Electrified", bog))
                CombatHistory.Add(CombatChange.Applied, "Electrified (2 turns)", "peat bog");
            var mark = CombatHistory.At(CombatHistory.Count - 1);
            Assert.AreEqual("At 54,4   2 turns", CombatLogView.Summary(mark, 1, 25).Single().Text);
            Assert.AreEqual("Electrified (2 turns)", mark.Facts.Single().Text);
            using (CombatHistory.Begin("Arc Bolt", Actor(zone, 50, 20, "wizard")))
                CombatHistory.Add(CombatChange.Applied, "Electrified (2 turns)", "peat bog");
            var cast = CombatHistory.At(CombatHistory.Count - 1);
            StringAssert.DoesNotContain("50,4", CombatLogView.Summary(cast, 1, 25).Single().Text);
            using (CombatHistory.Begin("Peat bog  /  Electrified"))
                CombatHistory.Add(CombatChange.Applied, "Electrified (2 turns)", "peat bog");
            var unknown = CombatHistory.At(CombatHistory.Count - 1);
            StringAssert.Contains("Electrified", CombatLogView.Summary(unknown, 1, 25).Single().Text);
        }

        [Test]
        public void VillagerDeathAndWitnessReactionKeepTheirOwnSubjects()
        {
            const string villager = "Nerrel Reedfall, villager";
            using (CombatHistory.Begin("Marlback scrabbler attacks " + villager))
            {
                CombatHistory.Add(CombatChange.Damage, "", villager, 4, 0);
                CombatHistory.Add(CombatChange.Detail, "8 damage, limited to 4 HP remaining", villager);
                CombatHistory.Add(CombatChange.Death, "marlback scrabbler", villager);
                CombatHistory.Add(CombatChange.Applied, "Shaken (20 turns)", "dog");
            }
            var entry = CombatHistory.At(0);
            var lines = CombatLogView.Summary(entry, 3, 26);
            Assert.That(lines[0].Text, Does.Contain("-4 HP"));
            Assert.That(lines[1].Text, Does.StartWith("Nerrel").And.EndWith("died"));
            Assert.That(lines[2].Text, Does.StartWith("dog").And.Contain("Shaken"));
            var rows = new System.Collections.Generic.List<CombatLogView.Row>();
            CombatLogView.BuildRows(entry, rows);
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual("8 damage on 4 HP", rows[0].Source);
            Assert.AreEqual("Killed by marlback scrabbler", CombatLogView.Detail(rows[1].Fact));
            Assert.AreEqual(4, entry.Facts.Count);
        }

        [Test]
        public void FlurryCountsDistinctStrikesAndNamesTheTargetOfAMiss()
        {
            using (var cast = CombatHistory.Begin("Your Flurry"))
            {
                cast.Power = "ShortBlades_Flurry";
                CombatHistory.Add(CombatChange.Strike, "Hit    You -> viper", "Flurry");
                CombatHistory.Add(CombatChange.Damage, "", "viper", 5, 1);
                for (int n = 0; n < 2; n++)
                {
                    CombatHistory.Add(CombatChange.Miss, "You miss viper", "Flurry");
                    CombatHistory.Add(CombatChange.Accuracy, "Roll " + n, "Accuracy");
                }
            }
            var lines = CombatLogView.Summary(CombatHistory.At(0), 3, 26);
            Assert.AreEqual("Flurry", lines[0].Text);
            Assert.That(lines[1].Text, Does.StartWith("viper").And.Contain("-4 HP"));
            Assert.AreEqual("You miss viper x2", lines[2].Text);
            using (var cast = CombatHistory.Begin("Your Flurry"))
            {
                cast.Power = "ShortBlades_Flurry";
                for (int hp = 3; hp > 0; hp--)
                {
                    CombatHistory.Add(CombatChange.Strike, "Hit    You -> marlback scrabbler", "Flurry");
                    CombatHistory.Add(CombatChange.Damage, "", "marlback scrabbler", hp, hp - 1);
                }
                CombatHistory.Add(CombatChange.Death, "You", "marlback scrabbler");
            }
            var next = CombatHistory.At(1);
            lines = CombatLogView.Summary(next, 3, 26);
            Assert.AreEqual("Flurry (3 hits)", lines[0].Text);
            Assert.That(lines[1].Text, Does.EndWith("-3 HP"));
            Assert.That(lines[2].Text, Does.EndWith("died"));
            Assert.AreEqual("Killed by you", CombatLogView.Detail(next.Facts.Last()));
        }

        [Test]
        public void SplashDoesNotCountDamageToOtherTargetsAsYourLoss()
        {
            using (CombatHistory.Begin("You throw"))
            {
                CombatHistory.Add(CombatChange.Damage, "", "viper", 7, 1);
                CombatHistory.Add(CombatChange.Damage, "", "You", 40, 37);
            }
            var lines = CombatLogView.Summary(CombatHistory.At(0), 1, 26);
            Assert.That(lines.Single().Text, Does.StartWith("You").And.EndWith("-3 HP"));
        }

        [Test]
        public void SourceNamesSurviveWithoutRecordNumbersEvenInExistingSaves()
        {
            using (CombatHistory.Begin("Your Flurry"))
                CombatHistory.Add(CombatChange.Applied, "Bleeding", "scorpion");
            using (CombatHistory.Begin("Scorpion  /  blood loss"))
            {
                CombatHistory.Add(CombatChange.Detail, "From #1    Your Flurry", "scorpion", origin: 1);
                CombatHistory.Add(CombatChange.Damage, "blood loss", "scorpion", 4, 2);
            }
            var entry = CombatHistory.At(1);
            Assert.AreEqual("Source    Your Flurry", CombatLogView.Detail(entry.Facts[0]));
            Assert.False(CombatLogView.Summary(entry, 3, 26).Any(line => line.Text.Contains("#")));
            using (CombatHistory.Begin("Your rite"))
            {
                CombatHistory.Add(CombatChange.Spent, "Bleeding", "scorpion");
                CombatHistory.Add(CombatChange.Detail, "Changed by #1    Your Flurry", "scorpion", origin: 1);
            }
            var rows = new System.Collections.Generic.List<CombatLogView.Row>();
            CombatLogView.BuildRows(CombatHistory.At(2), rows);
            Assert.AreEqual("Changed by    Your Flurry", rows.Single().Source);
            Assert.AreEqual(1, entry.Facts[0].Origin);
        }

        [Test]
        public void WeaponAndHitLocationAreDistinctEvenInOlderRecords()
        {
            using (CombatHistory.Begin("Viper attacks you"))
            {
                CombatHistory.Add(CombatChange.Strike, "Hit in the left hand    viper -> you", "right hand: fangs");
                CombatHistory.Add(CombatChange.Damage, "", "You", 40, 37);
            }
            var entry = CombatHistory.At(0);
            var rows = new System.Collections.Generic.List<CombatLogView.Row>();
            CombatLogView.BuildRows(entry, rows);
            Assert.AreEqual("fangs", rows[0].Fact.Subject);
            Assert.AreEqual("Viper hits your left hand", CombatLogView.Detail(rows[0].Fact));
            Assert.AreEqual("fangs", CombatLogView.Summary(entry, 3, 26)[0].Text);
            Assert.AreEqual("right hand: fangs", entry.Facts[0].Subject);
            string raw = "viper [left hand: fangs] hits you in the right arm for 3 damage!";
            Assert.AreEqual("viper [fangs] hits you in the right arm for 3 damage!", CombatLogView.WorldText(raw));
            Assert.AreEqual("note [left hand: fangs] archived", CombatLogView.WorldText("note [left hand: fangs] archived"));
        }

        [Test]
        public void ReapplyingPoisonOnlyExtendsItsDuration()
        {
            var zone = new Zone("Fight");
            var victim = Actor(zone, 5, 20, "prey");
            var viper = Actor(zone, 4, 10, "viper");
            var dose = new PoisonedEffect(2, "1d2");
            victim.ApplyEffect(dose, viper, zone);
            victim.ApplyEffect(new PoisonedEffect(4, "1d8"), viper, zone);
            Assert.AreEqual("1d2", dose.DamageDice);
            var fact = CombatHistory.At(1).Facts.Single();
            Assert.AreEqual("Poison extended to 4 turns", CombatLogView.Detail(fact));
            var prior = new CombatFact(CombatChange.Applied, "You", "Poisoned strengthened (4 turns)", 0, 0, 0);
            Assert.AreEqual(CombatLogView.Detail(fact), CombatLogView.Detail(prior));
        }

        [Test]
        public void AQuietRoadReturnsToWorldUnlessYouAreReading()
        {
            var old = MessageLog.TickProvider;
            int now = 100;
            try
            {
                MessageLog.TickProvider = () => now;
                using (CombatHistory.Begin("You attack viper"))
                    CombatHistory.Add(CombatChange.Miss, "You miss viper");
                Assert.True(CombatLogView.Combat);
                CombatLogView.Focus(true);
                now += 50;
                Assert.True(CombatLogView.Combat);
                CombatLogView.Focus(false);
                Assert.False(CombatLogView.Combat);
                CombatLogView.Show(true);
                Assert.True(CombatLogView.Combat);
            }
            finally { MessageLog.TickProvider = old; }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CarriedHealingIsReportedOnceOnlyAfterCommit(bool commit)
        {
            var zone = new Zone("Fight");
            var hero = Actor(zone, 5, 40, "hero");
            hero.SetTag("Player");
            hero.GetStat("Hitpoints").BaseValue = 37;
            hero.AddPart(new InventoryPart());
            var item = new Entity { ID = "dose", BlueprintName = "Salve" };
            item.AddPart(new RenderPart { DisplayName = "healing salve" });
            item.AddPart(new PhysicsPart());
            var tonic = new TonicPart { Healing = "1d1+9" };
            item.AddPart(tonic);
            Assert.True(hero.GetPart<InventoryPart>().AddObject(item));
            var tx = new InventoryTransaction();
            Assert.True(tonic.ApplyTo(hero, hero, zone, consumeItem: true, transaction: tx));
            Assert.AreEqual(40, hero.GetStatValue("Hitpoints"));
            Assert.Zero(CombatHistory.Count);
            if (!commit)
            {
                tx.Rollback();
                Assert.Zero(CombatHistory.Count);
                return;
            }
            tx.Commit();
            Assert.AreEqual(1, CombatHistory.Count);
            var dose = CombatHistory.At(0);
            Assert.AreEqual("You apply healing salve", dose.Title);
            var restored = dose.Facts.Single();
            Assert.AreEqual((37, 40), (restored.Before, restored.After));
        }

        [TestCase(true)] [TestCase(false)]
        public void ATravelersMealIsNotMine(bool visible)
        {
            var zone = new Zone("Fight");
            Actor(zone, 5, 40, "hero").SetTag("Player");
            var trader = Actor(zone, 4, 20, "trader");
            zone.GetCell(4, 4).IsVisible = visible;
            trader.AddPart(new InventoryPart());
            trader.GetStat("Hitpoints").BaseValue = 19;
            var food = new Entity { ID = "meal", BlueprintName = "FieldMeal" };
            food.AddPart(new PhysicsPart());
            food.AddPart(new FieldMealPart());
            Assert.True(trader.GetPart<InventoryPart>().AddObject(food));
            Assert.True(InventorySystem.PerformAction(trader, food, "Eat"));
            Assert.AreEqual(20, trader.GetStatValue("Hitpoints"));
            Assert.Zero(CombatHistory.Count);
            Assert.AreEqual(visible, MessageLog.GetMessages().Any(line => line.Contains("trader eats")));
            Assert.False(MessageLog.GetMessages().Any(line => line.Contains("You eat")));
        }

        [TestCase(true, true, 38)]
        [TestCase(true, true, 40)]
        [TestCase(true, false, 38)]
        [TestCase(false, true, 38)]
        public void FieldMealReportsItsActualHealingAndOnlyTheBleedItStopped(bool commit, bool bleeding, int hp)
        {
            var zone = new Zone("Fight");
            var hero = Actor(zone, 5, 40, "hero");
            hero.SetTag("Player");
            hero.AddPart(new InventoryPart());
            hero.GetStat("Hitpoints").BaseValue = hp;
            if (bleeding)
                Assert.True(hero.ApplyEffect(new BleedingEffect(), Actor(zone, 4, 10, "hound"), zone));
            int prior = CombatHistory.Count;
            var food = new Entity { ID = "meal", BlueprintName = "FieldMeal" };
            food.AddPart(new RenderPart { DisplayName = "wrapped field meal" });
            food.AddPart(new PhysicsPart());
            food.AddPart(new FieldMealPart());
            Assert.True(hero.GetPart<InventoryPart>().AddObject(food));
            var tx = new InventoryTransaction();
            var eat = GameEvent.New("InventoryAction");
            eat.SetParameter("Actor", (object)hero);
            eat.SetParameter("Command", "Eat");
            eat.SetParameter("InventoryTransaction", (object)tx);
            food.FireEventAndRelease(eat);
            Assert.AreEqual(40, hero.GetStatValue("Hitpoints"));
            Assert.IsNull(hero.GetEffect<BleedingEffect>());
            Assert.AreEqual(prior, CombatHistory.Count);
            Assert.False(MessageLog.GetMessages().Any(line => line.Contains("stop bleeding")));
            if (!commit)
            {
                tx.Rollback();
                Assert.AreEqual(hp, hero.GetStatValue("Hitpoints"));
                Assert.NotNull(hero.GetEffect<BleedingEffect>());
                Assert.AreEqual(prior, CombatHistory.Count);
                Assert.False(MessageLog.GetMessages().Any(line => line.Contains("eat the wrapped")));
                return;
            }
            tx.Commit();
            Assert.AreEqual(prior + 1, CombatHistory.Count);
            var action = CombatHistory.At(prior);
            Assert.AreEqual("You eat wrapped field meal", action.Title);
            var heal = action.Facts.Single(f => f.Kind == CombatChange.Healing);
            Assert.AreEqual((hp, 40), (heal.Before, heal.After));
            Assert.AreEqual(bleeding, action.Facts.Any(f => f.Kind == CombatChange.Ended && f.Text == "Bleeding ended"));
            Assert.AreEqual(bleeding, MessageLog.GetMessages().Any(line => line.Contains("stop bleeding")));
            if (bleeding) Assert.AreEqual(1, action.Facts.Single(f => f.Origin > 0).Origin);
        }

        [Test]
        public void EatingAtOneHpAndNaturalRecoveryAreSeparateEvents()
        {
            var zone = new Zone("Fight");
            var hero = Actor(zone, 5, 40, "hero");
            hero.SetTag("Player");
            hero.AddPart(new InventoryPart());
            hero.GetStat("Hitpoints").BaseValue = 1;
            Assert.True(hero.ApplyEffect(new BleedingEffect(1), Actor(zone, 4, 10, "hound"), zone));
            var food = new Entity { ID = "meal", BlueprintName = "DriedMeat" };
            food.AddPart(new RenderPart { DisplayName = "dried meat" });
            food.AddPart(new PhysicsPart());
            food.AddPart(new FoodPart { Healing = "1d1+7" });
            Assert.True(hero.GetPart<InventoryPart>().AddObject(food));
            var tx = new InventoryTransaction();
            var eat = GameEvent.New("InventoryAction");
            eat.SetParameter("Actor", (object)hero);
            eat.SetParameter("Command", "Eat");
            eat.SetParameter("InventoryTransaction", (object)tx);
            food.FireEventAndRelease(eat);
            Assert.AreEqual(1, CombatHistory.Count);
            tx.Commit();
            var meal = CombatHistory.At(1);
            Assert.AreEqual("You eat dried meat", meal.Title);
            var healing = meal.Facts.Single();
            Assert.AreEqual((1, 9), (healing.Before, healing.After));
            hero.FireEventAndRelease(GameEvent.New("EndTurn"));
            Assert.AreEqual(3, CombatHistory.Count);
            var recovery = CombatHistory.At(2).Facts;
            Assert.AreEqual("Bleeding stopped naturally", recovery[0].Text);
            Assert.AreEqual(1, recovery.Single(f => f.Origin > 0).Origin);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ADetachedLimbIsReportedOnlyWhenWitnessed(bool visible)
        {
            var zone = new Zone("Fight");
            var actor = Actor(zone, 5, 40, "hunter");
            zone.GetCell(5, 4).IsVisible = visible;
            var body = new Body();
            actor.AddPart(body);
            body.SetBody(AnatomyFactory.CreateHumanoid());
            var hand = body.GetParts().First(p => p.Type == "Hand");
            using (CombatHistory.Begin("Attack"))
                Assert.True(body.Dismember(hand, zone));
            Assert.AreEqual(visible ? 1 : 0, CombatHistory.Count);
            if (visible)
                Assert.That(CombatHistory.At(0).Facts.Single().Text, Does.StartWith("Lost ").And.Contain("hand"));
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
