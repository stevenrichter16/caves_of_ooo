using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// A rite is the one spell whose result depends on what the target was
    /// already carrying. What the player reads afterwards has to be enough to
    /// predict the next cast: which marks were spent, and what really happened
    /// to hit points. Docs/SYSTEMIC-DEPTH.md §S11.
    /// </summary>
    public class RiteReportTests
    {
        private Zone zone;

        [SetUp]
        public void SetUp()
        {
            MessageLog.Clear();
            Diag.ResetAll();
            ResonanceSystem.ResetForTests();
            ResonanceSystem.Initialize(File.ReadAllText(Path.Combine(
                Application.dataPath, "Resources/Content/Data/Resonance/Resonance.json")));
            zone = new Zone("RiteReports");
            for (int x = 0; x < Zone.Width; x++)
                for (int y = 0; y < Zone.Height; y++)
                    zone.GetCell(x, y).IsVisible = zone.GetCell(x, y).Explored = true;
        }

        [TearDown]
        public void TearDown()
        {
            ResonanceSystem.ResetForTests();
            MessageLog.Clear();
        }

        private Entity Body(string name, int x, int y, int hp = 200)
        {
            var e = new Entity { ID = name, BlueprintName = name };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            foreach (var r in new[] { "ElectricResistance", "HeatResistance", "ColdResistance", "AcidResistance" })
                e.Statistics[r] = new Stat { Owner = e, Name = r, BaseValue = 0, Min = -100, Max = 100 };
            e.Statistics["Toughness"] = new Stat { Owner = e, Name = "Toughness", BaseValue = 10, Min = 1, Max = 30 };
            e.AddPart(new RenderPart { DisplayName = name });
            e.AddPart(new StatusEffectsPart());
            zone.AddEntity(e, x, y);
            return e;
        }

        private Entity Caster<T>(out GrimoireChargePart ink, bool player = true) where T : ConsumingRiteSkillBase, new()
        {
            var caster = Body("caster", 5, 5);
            if (player) caster.Tags["Player"] = "";
            caster.AddPart(new ActivatedAbilitiesPart());
            caster.AddPart(new SkillsPart());
            caster.AddPart(new InventoryPart { MaxWeight = 500 });
            var book = new Entity { ID = "book", BlueprintName = "AnyRite" };
            book.AddPart(new RenderPart { DisplayName = "a rite" });
            ink = new GrimoireChargePart { Charges = 5, MaxCharges = 5 };
            book.AddPart(ink);
            caster.GetPart<InventoryPart>().AddObject(book);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(new T()));
            return caster;
        }

        private bool Cast(Entity caster, string command, int dx = 1)
        {
            var e = GameEvent.New(command);
            e.SetParameter("Zone", (object)zone);
            e.SetParameter("RNG", (object)new System.Random(11));
            e.SetParameter("SourceCell", (object)zone.GetEntityCell(caster));
            e.SetParameter("DirectionX", dx);
            e.SetParameter("DirectionY", 0);
            caster.FireEvent(e);
            bool handled = e.Handled;
            e.Release();
            return handled;
        }

        private static string Log() => string.Join("\n", MessageLog.GetMessages());

        [TestCase(false)]
        [TestCase(true)]
        public void PlayerCanTellAMissingBookFromDryPagesWithoutPayingForEither(bool hasBook)
        {
            var caster = Caster<Rites_ShatteredRime>(out var ink);
            ink.Charges = 0;
            if (!hasBook) caster.GetPart<InventoryPart>().RemoveObject(ink.ParentEntity);
            RentalSystem.SetInk(caster, 50);
            var victim = Body("snake", 6, 5);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            MessageLog.Clear();

            Assert.False(Cast(caster, "CommandShatteredRime"));
            string hint = hasBook ? "Re-ink a grimoire" : "Carry a charged grimoire";
            StringAssert.Contains(hint, Log());
            Assert.AreEqual(1, CombatHistory.Count);
            var entry = CombatHistory.At(0);
            Assert.True(entry.Facts.Any(f => f.Kind == CombatChange.Block && f.Text.Contains(hint)));
            Assert.False(entry.Facts.Any(f => f.Kind == CombatChange.Damage || f.Kind == CombatChange.Cost));
            Assert.True(victim.HasEffect<WetEffect>());
            Assert.AreEqual(200, victim.GetStatValue("Hitpoints"));
            Assert.Zero(caster.GetPart<ActivatedAbilitiesPart>().AbilityList.Single().CooldownRemaining);
            Assert.AreEqual(50, RentalSystem.GetInk(caster));
        }

        [Test]
        public void WithoutATargetThePlayerStillGetsTheTargetRefusalFirst()
        {
            var caster = Caster<Rites_ShatteredRime>(out var ink);
            ink.Charges = 0;
            MessageLog.Clear();
            Assert.False(Cast(caster, "CommandShatteredRime"));
            StringAssert.Contains("no target", Log());
            StringAssert.DoesNotContain("Re-ink", Log());
            Assert.Zero(CombatHistory.Count);
        }

        [Test]
        public void ARiteNamesTheConditionsItSpent()
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            var victim = Body("ghoul", 6, 5);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            victim.ApplyEffect(new FrozenEffect(0.6f), caster, zone);
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandShatteredRime"));

            Assert.False(victim.HasEffect<WetEffect>());
            Assert.That(Log(), Does.Contain("Spent: wet, frozen."));
        }

        [Test]
        public void ASpentConditionIsNotReportedAsRecovery()
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            var victim = Body("ghoul", 6, 5);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            victim.ApplyEffect(new FrozenEffect(0.6f), caster, zone);
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandShatteredRime"));

            Assert.That(Log(), Does.Not.Contain("dried off").And.Not.Contain("thaws"),
                "the rite took these. Nobody dried off in the middle of a cast.");
        }

        [Test]
        public void DryingOffWithoutARiteIsStillReported()
        {
            var victim = Body("ghoul", 6, 5);
            victim.ApplyEffect(new WetEffect(0.8f), null, zone);
            MessageLog.Clear();
            victim.GetPart<StatusEffectsPart>().RemoveEffect<WetEffect>();
            Assert.That(Log(), Does.Contain("dried off"));
        }

        [Test]
        public void ACreaturesRiteStillShowsYouYourConditionsLeaving()
        {
            // The "Spent" line belongs to the caster's own reading. Without it,
            // a victim keeps the ordinary exit text.
            var caster = Caster<Rites_ShatteredRime>(out _, player: false);
            var you = Body("you", 6, 5);
            you.Tags["Player"] = "";
            you.ApplyEffect(new WetEffect(0.8f), caster, zone);
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandShatteredRime"));

            Assert.That(Log(), Does.Contain("dried off").And.Not.Contain("Spent:"));
            Assert.AreEqual("Caster -> you", CombatLogView.Heading(CombatHistory.At(0)));
        }

        [Test]
        public void AColdCastNamesNothing()
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            Body("ghoul", 6, 5);
            Assert.True(Cast(caster, "CommandShatteredRime"));
            Assert.That(Log(), Does.Not.Contain("Spent:"));
        }

        [Test]
        public void AnUnseenTargetsConditionsStayPrivate()
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            var hidden = Body("ghoul", 6, 5);
            hidden.ApplyEffect(new WetEffect(0.8f), caster, zone);
            zone.GetCell(6, 5).IsVisible = false;
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandShatteredRime"));

            Assert.False(hidden.HasEffect<WetEffect>());
            Assert.That(Log(), Does.Not.Contain("Spent:"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MixedConeNamesOnlyTheBodyThatActuallyPaidEachMark(bool bothWet)
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            var one = Body("near", 6, 5, 3);
            var two = Body("far", 7, 5);
            one.GetPart<RenderPart>().DisplayName = two.GetPart<RenderPart>().DisplayName = "snake";
            one.ApplyEffect(new WetEffect(0.8f), caster, zone);
            if (bothWet) two.ApplyEffect(new WetEffect(0.8f), caster, zone);
            var hidden = Body("hidden serpent", 8, 5);
            hidden.ApplyEffect(new WetEffect(0.8f), caster, zone);
            zone.GetCell(8, 5).IsVisible = false;
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandShatteredRime"));
            int loss = 200 - two.GetStatValue("Hitpoints");
            Assert.AreEqual(bothWet ? 12 : 6, loss);
            StringAssert.Contains("Total " + (3 + loss) + " damage.", Log());
            StringAssert.Contains("snake (6,5) -3 HP, Wet spent.", Log());
            StringAssert.Contains("snake (7,5) -" + loss + " HP" + (bothWet ? ", Wet spent." : "."), Log());
            StringAssert.DoesNotContain("hidden serpent", Log());
            StringAssert.DoesNotContain("(8,5)", Log());
            StringAssert.DoesNotContain("Spent:", Log());
            var entry = CombatHistory.At(0);
            var summary = CombatLogView.Summary(entry, 6, 26);
            Assert.True(summary.Any(line => line.Text.Contains("(6,5)") && line.Text.Contains("Wet spent")));
            Assert.AreEqual(bothWet, summary.Any(line => line.Text.Contains("(7,5)") && line.Text.Contains("Wet spent")));
            Assert.True(summary.All(line => line.Text.Length <= 26 && !line.Text.Contains("(8,5)")));
            var compact = CombatLogView.Summary(entry, 3, 26);
            Assert.True(compact.Any(line => line.Text.Contains("(6,5)") && line.Text.Contains("-3 HP, died")));
            Assert.True(compact.Any(line => line.Text.Contains("(7,5)") && line.Text.Contains("-" + loss + " HP")));
            var taller = CombatLogView.Summary(entry, 4, 26);
            Assert.True(taller.Any(line => line.Text.Contains("(6,5)") && line.Text.Contains("Wet spent")));
            Assert.True(taller.Any(line => line.Text.Contains("(7,5)") && line.Text.Contains("-" + loss + " HP")));
        }

        [TestCase(3)]
        [TestCase(4)]
        public void AVisibleCrowdHasABoundedReportAndKeepsIndividualHistory(int count)
        {
            var caster = Caster<Rites_SunderingWord>(out _);
            for (int i = 0; i < count; i++)
                Body("target" + i, i < 2 ? 4 : 6, i % 2 == 0 ? 4 : 6).ApplyEffect(new WetEffect(0.8f), caster, zone);
            MessageLog.Clear();
            Assert.True(Cast(caster, "CommandSunderingWord"));
            StringAssert.Contains("Total ", Log());
            Assert.AreEqual(count == 3 ? 3 : 0, MessageLog.GetMessages().Count(m => m.Contains(", Wet spent.")));
            Assert.AreEqual(count == 4, Log().Contains("Spent: wet."));
            var facts = CombatHistory.At(0).Facts;
            Assert.AreEqual(count, facts.Where(f => f.Kind == CombatChange.Spent).Select(f => f.Subject).Distinct().Count());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SteamReportsOnlyPairsSeenInThisCast(bool seen)
        {
            var caster = Caster<Rites_RenderedSteam>(out _);
            Body("near", 6, 5);
            var far = Body("serpent", 7, 5);
            far.ApplyEffect(new WetEffect(1f), caster, zone);
            far.ApplyEffect(new BurningEffect(1f, null, new System.Random(0)), caster, zone);
            zone.GetCell(7, 5).IsVisible = seen;
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandRenderedSteam"));
            Assert.True(far.HasEffect<ConfusedEffect>(), "The effect itself is unchanged.");
            Assert.AreEqual(seen, Log().Contains("to scalding steam"));
            if (!seen) StringAssert.DoesNotContain("serpent", Log());
        }

        [Test]
        public void SunderingWordCountsMarksSeparatelyFromBodies()
        {
            var caster = Caster<Rites_SunderingWord>(out _);
            var target = Body("near", 6, 5);
            target.ApplyEffect(new WetEffect(0.8f), caster, zone);
            target.ApplyEffect(new FrozenEffect(0.6f), caster, zone);
            MessageLog.Clear();
            Assert.True(Cast(caster, "CommandSunderingWord"));
            StringAssert.Contains("1 target", Log());
            StringAssert.Contains("2 marks", Log());
        }

        [Test]
        public void MixedConeCannotExposeAnUnseenVictimOrItsAmplification()
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            var visible = Body("ghoul", 6, 5);
            var secret = Body("hidden serpent", 7, 5);
            secret.ApplyEffect(new WetEffect(0.8f), caster, zone);
            zone.GetCell(7, 5).IsVisible = false;
            MessageLog.Clear();
            Assert.True(Cast(caster, "CommandShatteredRime"));
            Assert.False(secret.HasEffect<WetEffect>(), "the hidden target is still resolved");
            Assert.AreEqual(194, visible.GetStatValue("Hitpoints"));
            Assert.That(Log(), Does.Contain("1 target").And.Contain("6 damage").And.Not.Contain("hidden serpent").And.Not.Contain("Spent:"));
            var entry = CombatHistory.At(0);
            Assert.AreEqual("You -> ghoul", CombatLogView.Heading(entry));
            Assert.AreEqual("Shattered Rime", CombatLogView.SpellName(entry, true));
            Assert.AreEqual(1, entry.Facts.Count(f => f.Kind == CombatChange.Damage));
            Assert.False(entry.Facts.Any(f => f.Kind == CombatChange.Spent || f.Subject.Contains("serpent")));
        }

        [Test]
        public void StormAnvilReportsRemovalThenANewApplicationOfTheSameMark()
        {
            var caster = Caster<Rites_StormAnvil>(out _);
            var target = Body("ghoul", 6, 5);
            target.ApplyEffect(new WetEffect(0.8f), caster, zone);
            target.ApplyEffect(new ElectrifiedEffect(1), caster, zone);
            Assert.True(Cast(caster, "CommandStormAnvil"));
            var facts = CombatHistory.At(CombatHistory.Count - 1).Facts.ToList();
            int spent = facts.FindIndex(f => f.Kind == CombatChange.Spent && f.Text == "Electrified");
            Assert.GreaterOrEqual(spent, 0);
            Assert.Greater(facts.FindIndex(f => f.Kind == CombatChange.Applied && f.Text.StartsWith("Electrified")), spent);
            foreach (var mark in new[] { "Wet", "Electrified" })
            {
                int number = facts.Single(f => f.Subject == mark && f.Origin > 0).Origin;
                Assert.True(CombatHistory.At(number - 1).Facts.Any(f => f.Kind == CombatChange.Applied && f.Text.StartsWith(mark)));
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ShortSidebarKeepsTheDecidingHitAndOnlyReportsAnObservedDeath(bool confirmed)
        {
            using (var cast = CombatHistory.Begin("Your Arc Bolt"))
            {
                cast.Power = nameof(Galvanism_ArcBolt);
                CombatHistory.Add(CombatChange.Contact, CombatHistory.CastPrefix + "You -> scrabbler", "Arc Bolt");
                CombatHistory.Add(CombatChange.Damage, "", "scrabbler", 7, 1);
                CombatHistory.Add(CombatChange.Ground, "Water + charge", "(19, 2)");
                CombatHistory.Add(CombatChange.Damage, "Water + charge", "scrabbler", 1, 0);
                if (confirmed) CombatHistory.Add(CombatChange.Death, "You", "scrabbler");
            }
            var lines = CombatLogView.Summary(CombatHistory.At(0), 3, 26);
            Assert.AreEqual("Arc Bolt", lines[0].Text);
            StringAssert.Contains("7->1", lines[1].Text);
            StringAssert.Contains("Water + charge", lines[2].Text);
            StringAssert.Contains("-1 HP", lines[2].Text);
            Assert.AreEqual(confirmed, lines[2].Text.Contains("died"));
        }

        [Test]
        public void OlderSpellRecordsNeedExplicitContactForAnArrow()
        {
            using (var cast = CombatHistory.Begin("Your Ice Lance"))
            {
                cast.Power = nameof(Cryomancy_IceLance);
                CombatHistory.Add(CombatChange.Contact, "Hit", "ghoul");
                CombatHistory.Add(CombatChange.Damage, "", "ghoul", 10, 8);
            }
            Assert.AreEqual("You -> ghoul", CombatLogView.Heading(CombatHistory.At(0)));
            Assert.AreEqual("Ice Lance", CombatLogView.SpellName(CombatHistory.At(0)));

            using (var cast = CombatHistory.Begin("Your Undertow"))
            {
                cast.Power = nameof(Hydromancy_Undertow);
                CombatHistory.Add(CombatChange.Damage, "", "ghoul", 10, 8);
            }
            Assert.AreEqual("Your Undertow", CombatLogView.Heading(CombatHistory.At(1)));
        }

        [TestCase("sky-sari", false)]
        [TestCase("sari-snake", true)]
        [TestCase("Sari-Snake", true)]
        public void CompactRimePreservesAFullNameOrTheLocationThatDistinguishesIt(string other, bool alike)
        {
            var caster = Caster<Rites_ShatteredRime>(out _);
            var first = Body("sari-snake", 6, 5, 3);
            Body("second", 7, 5).GetPart<RenderPart>().DisplayName = other;
            first.ApplyEffect(new WetEffect(0.8f), caster, zone);
            MessageLog.Clear();
            Assert.True(Cast(caster, "CommandShatteredRime"));
            var cast = CombatHistory.At(0);
            var shortLines = CombatLogView.Summary(cast, 3, 26).Select(l => l.Text).ToArray();
            Assert.AreEqual(3, shortLines.Length);
            Assert.True(shortLines.All(l => l.Length <= 26));
            var loss = shortLines.Single(l => l.Contains("-3 HP, died"));
            StringAssert.Contains(alike ? "(6,5)" : "sari-snake", loss);
            Assert.True(shortLines.Any(l => l.Contains(alike ? "(7,5)" : "sky-sari") && l.Contains("-6 HP")));
            Assert.True(cast.Facts.Any(f => f.Kind == CombatChange.Damage && f.Subject == "sari-snake (6,5)"));
            Assert.True(CombatLogView.Summary(cast, 3, 38).Any(l => l.Text.Contains("sari-snake (6,5)")));
        }

        [TestCase("snake")]
        [TestCase("marlback scrabbler")]
        public void ASpellKeepsIdenticalTargetsSeparateAtTheirImpactTiles(string name)
        {
            var caster = Caster<Rites_HangingBolt>(out _);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(new Galvanism_GroundSurge()));
            Body("near", 6, 5).GetPart<RenderPart>().DisplayName = name;
            Body("far", 7, 5).GetPart<RenderPart>().DisplayName = name;
            MessageLog.Clear();

            Assert.True(Cast(caster, "CommandGroundSurge"));
            var entry = CombatHistory.At(0);
            Assert.AreEqual("You -> multiple targets", CombatLogView.Heading(entry));
            var lines = CombatLogView.Summary(entry, 4, 26);
            Assert.AreEqual("Ground Surge", lines[0].Text);
            Assert.AreEqual(CombatLogView.SpellInk, lines[0].Ink);
            Assert.True(lines.Any(l => l.Text.Contains("(6,5)") && l.Text.Contains("-6 HP")));
            Assert.True(lines.Any(l => l.Text.Contains("(7,5)") && l.Text.Contains("-6 HP")));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ProjectileDistinguishesHiddenContactFromAnObstacleAndKeepsCooldown(bool hidden)
        {
            var caster = Caster<Rites_HangingBolt>(out _);
            Assert.True(caster.GetPart<SkillsPart>().AddSkill(new Cryomancy_IceLance()));
            if (hidden)
            {
                Body("secret adder", 7, 5);
                zone.GetCell(7, 5).IsVisible = false;
            }
            else
            {
                var wall = new Entity { ID = "wall" };
                wall.SetTag("Solid");
                zone.AddEntity(wall, 7, 5);
            }
            Assert.True(Cast(caster, "CommandIceLance"));
            var entry = CombatHistory.At(0);
            Assert.That(CombatLogView.Heading(entry), Does.Not.Contain("->"));
            Assert.AreEqual("Ice Lance", CombatLogView.SpellName(entry));
            string text = Log() + entry.Title + string.Join(" ", entry.Facts.Select(f => f.Subject + f.Text));
            Assert.That(text, Does.Not.Contain("secret adder"));
            Assert.True(entry.Facts.Any(f => f.Text.Contains(hidden ? "Lost sight" : "obstacle")));
            var ability = caster.GetPart<ActivatedAbilitiesPart>().AbilityList.Single(a => a.Command == "CommandIceLance");
            int committed = ability.CooldownRemaining;
            Assert.Greater(committed, 0);
            ability.CooldownRemaining = 0;
            Assert.That(entry.Facts.Single(f => f.Kind == CombatChange.Cost).Text, Does.Contain(committed + " turns"));
        }

        // ── Hanging Bolt ─────────────────────────────────────────

        [Test]
        public void AnUnmarkedHangingBoltAdmitsThatItHit()
        {
            var caster = Caster<Rites_HangingBolt>(out _);
            var victim = Body("ghoul", 7, 5);
            Assert.True(Cast(caster, "CommandHangingBolt"));
            Assert.Less(victim.GetStatValue("Hitpoints"), 200);
            Assert.That(Log(), Does.Not.Contain("fizzles").And.Contain("nothing to hold"));
        }

        [Test]
        public void ADeadTargetIsNotSaidToBePinned()
        {
            var caster = Caster<Rites_HangingBolt>(out _);
            var victim = Body("ghoul", 7, 5, hp: 1);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            Assert.True(Cast(caster, "CommandHangingBolt"));
            Assert.LessOrEqual(victim.GetStatValue("Hitpoints"), 0);
            Assert.That(Log(), Does.Not.Contain("pins"));
        }

        [Test]
        public void ALivingMarkedTargetIsStillPinnedForTheStatedTurns()
        {
            var caster = Caster<Rites_HangingBolt>(out _);
            var victim = Body("ghoul", 7, 5);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            Assert.True(Cast(caster, "CommandHangingBolt"));
            Assert.True(victim.HasEffect<ParalyzedEffect>());
            Assert.That(Log(), Does.Contain("pins").And.Contain("2 turns"));
            Assert.False(CombatHistory.At(CombatHistory.Count - 1).Facts.Any(f => f.Text.Contains("Resonance  x")));
        }

        [Test]
        public void YourOwnRiteReadsAsYou()
        {
            var caster = Caster<Rites_HangingBolt>(out _);
            caster.GetPart<RenderPart>().DisplayName = "you";
            Body("ghoul", 7, 5).ApplyEffect(new WetEffect(0.8f), caster, zone);
            Assert.True(Cast(caster, "CommandHangingBolt"));
            Assert.That(Log(), Does.Contain("You pin ghoul").And.Not.Contain("ou pins"));
        }

        // ── Bloodletter ──────────────────────────────────────────

        [TestCase(1, 1)]
        [TestCase(50, 4)]
        public void TheLedgerReportsTheHitPointsActuallyRecovered(int missing, int recovered)
        {
            var caster = Caster<Rites_BloodletterLedger>(out _);
            caster.GetStat("Hitpoints").BaseValue -= missing;
            var victim = Body("ghoul", 7, 5);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            Assert.True(Cast(caster, "CommandBloodletterLedger"));
            Assert.AreEqual(200 - missing + recovered, caster.GetStatValue("Hitpoints"));
            Assert.That(Log(), Does.Contain("recover").And.Contain(" " + recovered + " HP"));
            var entry = CombatHistory.At(CombatHistory.Count - 1);
            Assert.AreEqual("You -> ghoul", CombatLogView.Heading(entry));
            var heal = entry.Facts.Single(f => f.Kind == CombatChange.Healing);
            Assert.AreEqual(recovered, heal.After - heal.Before);
        }

        [Test]
        public void AHealthyCasterIsNotToldTheyHealed()
        {
            var caster = Caster<Rites_BloodletterLedger>(out _);
            var victim = Body("ghoul", 7, 5);
            victim.ApplyEffect(new WetEffect(0.8f), caster, zone);
            Assert.True(Cast(caster, "CommandBloodletterLedger"));
            Assert.That(Log(), Does.Contain("no wounds").And.Not.Contain("recover"));
        }

        // ── Scalding Veil ────────────────────────────────────────

        [Test]
        public void AnotherConditionOnYouDoesNotMakeYouDry()
        {
            var caster = Caster<Rites_ScaldingVeil>(out var ink);
            caster.ApplyEffect(new BurningEffect(1f), caster, zone);
            var effects = caster.GetPart<StatusEffectsPart>();
            effects.RestoreEffectsForLoad(effects.GetAllEffects()
                .Append(new WetEffect(0.8f) { Owner = caster }).ToList());
            Assert.True(caster.HasEffect<BurningEffect>() && caster.HasEffect<WetEffect>(), "fixture");

            Assert.True(Cast(caster, "CommandScaldingVeil"));

            var entry = CombatHistory.At(CombatHistory.Count - 1);
            Assert.That(CombatLogView.Heading(entry), Does.Not.Contain("->"));
            Assert.That(CombatLogView.SpellName(entry), Does.Contain("Scalding Veil"));
            Assert.True(caster.HasEffect<ScaldingVeilEffect>());
            Assert.False(caster.HasEffect<WetEffect>(), "the veil boils off the water");
            Assert.True(caster.HasEffect<BurningEffect>(), "one slot, and the water takes it");
            Assert.AreEqual(4, ink.Charges);
        }

        [Test]
        public void ADryCasterIsStillRefusedForFree()
        {
            var caster = Caster<Rites_ScaldingVeil>(out var ink);
            caster.ApplyEffect(new BurningEffect(1f), caster, zone);
            int before = CombatHistory.Count;
            Assert.False(Cast(caster, "CommandScaldingVeil"));
            Assert.AreEqual(before, CombatHistory.Count);
            Assert.AreEqual(5, ink.Charges);
            Assert.That(Log(), Does.Contain("nothing to boil"));
        }

        [Test]
        public void SlotOrderIsUnchangedWhenARiteNamesNoNeed()
        {
            var victim = Body("ghoul", 7, 5);
            victim.ApplyEffect(new FrozenEffect(0.6f), null, zone);
            victim.ApplyEffect(new WetEffect(0.8f), null, zone);
            Assert.AreEqual("Frozen", ResonanceSystem.Preview(victim, "Cold", 1).Consumed.Single());
            Assert.AreEqual("Wet", ResonanceSystem.Preview(victim, "Cold", 1, "Wet").Consumed.Single());
            Assert.AreEqual("Frozen", ResonanceSystem.Preview(victim, "Cold", 1, "Burning").Consumed.Single(),
                "a need the target does not carry changes nothing");
            Assert.AreEqual(2, ResonanceSystem.Preview(victim, "Cold", 2, "Wet").Consumed.Count, "a need is not counted twice");
        }
    }
}
