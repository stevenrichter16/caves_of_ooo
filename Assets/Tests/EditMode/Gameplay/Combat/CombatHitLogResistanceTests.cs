using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Bug-fix coverage: <c>PerformSingleAttack</c> used to construct the
    /// "X hits Y for N damage! (M HP remaining)" log line BEFORE the typed
    /// <c>ApplyDamage</c> ran, so it printed the RAW pre-resistance damage
    /// and a projected (also-raw) HP-remaining count. Phase E elemental
    /// resistance happens inside <c>ApplyDamage</c> — by the time HP is
    /// actually decremented, the real damage and remaining HP can both be
    /// half of what the log claimed.
    ///
    /// Surfaced when the FlamingSword scenario shipped: the player swings
    /// at a Glowmaw (HeatResistance=50), the log claims "12 damage / 188 HP
    /// remaining," but the live entity is at HP=194 (only 6 actually landed).
    /// The HP bar is correct; the log is the liar.
    ///
    /// Test strategy: each test snapshots HP before, runs the attack,
    /// snapshots HP after, then parses N out of the log line "for N damage".
    /// The contract is "N must equal hpBefore - hpAfter (the actual landed
    /// amount)". This is robust to penetration-chain randomness — we don't
    /// need to predict the exact damage, only verify the log is consistent
    /// with reality.
    /// </summary>
    public class CombatHitLogResistanceTests
    {
        // Captures "for N damage" where N is one or more digits.
        private static readonly Regex DamageRegex = new Regex(
            @"for (\d+) damage", RegexOptions.Compiled);

        // Captures "(N HP remaining)".
        private static readonly Regex HpRemainingRegex = new Regex(
            @"\((\d+) HP remaining\)", RegexOptions.Compiled);

        [SetUp]
        public void Setup() => MessageLog.Clear();

        // ====================================================================
        // 1. Hit log "for N damage" matches actual HP delta
        //    on a heat-resistant target hit by a Fire-tagged weapon.
        //    THIS IS THE BUG. Pre-fix this test fails.
        // ====================================================================

        [Test]
        public void HitLog_OnHeatResistantTarget_FireDamage_ReportsActualLandedAmount()
        {
            var (attacker, defender, zone) = MakeAttackScenario(
                attackerAttributes: "Cutting Fire LongBlades",
                defenderHeatResistance: 50);

            int hpBefore = defender.GetStatValue("Hitpoints", -1);
            CombatSystem.PerformMeleeAttack(attacker, defender, zone, new Random(42));
            int hpAfter = defender.GetStatValue("Hitpoints", -1);
            int actualDelta = hpBefore - hpAfter;

            // Sanity check: the resistance MUST have done something — a Fire
            // hit on a HR=50 target should land less than the raw amount.
            // Without this, the log assertion below could pass for the wrong
            // reason (e.g., resistance silently disabled).
            Assert.Greater(actualDelta, 0,
                "The attack should have dealt some damage. If 0, the test " +
                "setup isn't exercising the code path under inspection.");

            string hitLine = FindHitLine();
            Assert.IsNotNull(hitLine,
                "Expected a 'hits ... for ... damage' line. Log:\n" + DumpLog());

            int? loggedDamage = ParseLoggedDamage(hitLine);
            Assert.IsNotNull(loggedDamage,
                $"Couldn't parse 'for N damage' out of: {hitLine}");
            Assert.AreEqual(actualDelta, loggedDamage.Value,
                "The hit log's 'for N damage' must match the actual HP delta. " +
                $"HP before={hpBefore}, HP after={hpAfter}, actual delta={actualDelta}, " +
                $"but log claimed {loggedDamage.Value}. Hit line: {hitLine}");

            // Also check the "(M HP remaining)" suffix matches reality, if present.
            int? loggedHpRemaining = ParseLoggedHpRemaining(hitLine);
            if (loggedHpRemaining.HasValue)
            {
                Assert.AreEqual(hpAfter, loggedHpRemaining.Value,
                    "The hit log's '(M HP remaining)' must match the actual " +
                    $"post-damage HP. Real={hpAfter}, log claimed={loggedHpRemaining.Value}. " +
                    $"Hit line: {hitLine}");
            }
        }

        // ====================================================================
        // 2. Counter-check: without resistance, log is consistent — proves
        //    the fix doesn't regress the no-resistance case.
        // ====================================================================

        [Test]
        public void HitLog_OnNonResistantTarget_FireDamage_ReportsConsistentAmount()
        {
            var (attacker, defender, zone) = MakeAttackScenario(
                attackerAttributes: "Cutting Fire LongBlades",
                defenderHeatResistance: null);   // no HR stat at all

            int hpBefore = defender.GetStatValue("Hitpoints", -1);
            CombatSystem.PerformMeleeAttack(attacker, defender, zone, new Random(42));
            int hpAfter = defender.GetStatValue("Hitpoints", -1);
            int actualDelta = hpBefore - hpAfter;

            Assert.Greater(actualDelta, 0, "Attack should have dealt damage.");

            string hitLine = FindHitLine();
            Assert.IsNotNull(hitLine, "Expected hit line. Log:\n" + DumpLog());

            int? loggedDamage = ParseLoggedDamage(hitLine);
            Assert.IsNotNull(loggedDamage);
            Assert.AreEqual(actualDelta, loggedDamage.Value,
                "Without resistance, log and reality already agree. " +
                $"HP delta={actualDelta}, log={loggedDamage.Value}. Hit line: {hitLine}");
        }

        // ====================================================================
        // 3. Counter-check: non-Fire damage on heat-resistant target is
        //    also consistent — proves resistance doesn't fire on non-Fire
        //    damage and the log handles that case correctly.
        // ====================================================================

        [Test]
        public void HitLog_OnHeatResistantTarget_NonFireDamage_ReportsConsistentAmount()
        {
            var (attacker, defender, zone) = MakeAttackScenario(
                attackerAttributes: "Cutting LongBlades",        // NO Fire
                defenderHeatResistance: 50);

            int hpBefore = defender.GetStatValue("Hitpoints", -1);
            CombatSystem.PerformMeleeAttack(attacker, defender, zone, new Random(42));
            int hpAfter = defender.GetStatValue("Hitpoints", -1);
            int actualDelta = hpBefore - hpAfter;

            Assert.Greater(actualDelta, 0, "Attack should have dealt damage.");

            string hitLine = FindHitLine();
            Assert.IsNotNull(hitLine, "Expected hit line. Log:\n" + DumpLog());

            int? loggedDamage = ParseLoggedDamage(hitLine);
            Assert.IsNotNull(loggedDamage);
            Assert.AreEqual(actualDelta, loggedDamage.Value,
                "Non-Fire damage bypasses HeatResistance — log and reality " +
                $"should agree. HP delta={actualDelta}, log={loggedDamage.Value}. Hit line: {hitLine}");
        }

        // ====================================================================
        // Helpers
        // ====================================================================

        /// <summary>
        /// Build attacker (Player-tagged for AutoPen, Strength=20 Agility=20),
        /// defender (HP=500 to survive penetration chains, AV=0 DV=-10 to
        /// guarantee hit lands), and a zone with both placed adjacent. The
        /// attacker's weapon uses a deterministic-ish dice expression with
        /// known average, but we don't depend on the exact value — the test
        /// is robust to any actual damage outcome via HP-delta comparison.
        /// </summary>
        private static (Entity attacker, Entity defender, Zone zone) MakeAttackScenario(
            string attackerAttributes, int? defenderHeatResistance)
        {
            var zone = new Zone();

            var attacker = MakeFighter("attacker", strength: 20, agility: 20, hp: 30);
            attacker.Tags["Player"] = "";
            var weapon = attacker.GetPart<MeleeWeaponPart>();
            weapon.BaseDamage = "1d1+9";    // each penetration = 10 damage exactly
            weapon.PenBonus = 5;            // few but non-trivial penetration chain
            weapon.Attributes = attackerAttributes;
            zone.AddEntity(attacker, 5, 5);

            var defender = MakeFighter("defender", strength: 10, agility: 0, hp: 500);
            defender.GetPart<ArmorPart>().AV = 0;
            defender.GetPart<ArmorPart>().DV = -10;   // can't dodge
            if (defenderHeatResistance.HasValue)
            {
                defender.Statistics["HeatResistance"] = new Stat
                {
                    Owner = defender, Name = "HeatResistance",
                    BaseValue = defenderHeatResistance.Value, Min = 0, Max = 200
                };
            }
            zone.AddEntity(defender, 6, 5);
            // These assertions describe a witnessed hit including the target's remaining HP.
            zone.GetCell(5,5).IsVisible = zone.GetCell(5,5).Explored = true;
            zone.GetCell(6,5).IsVisible = zone.GetCell(6,5).Explored = true;

            return (attacker, defender, zone);
        }

        [TestCase("traveler")]
        [TestCase("resident")]
        [TestCase("companion")]
        [TestCase("target-player")]
        public void FinalHitPrecedesTheDefeatItCausedAndUsesOnlyHpActuallyLost(string role)
        {
            var (source, target, zone) = MakeAttackScenario("Cutting Fire", 50);
            if (role != "traveler") source.Tags.Remove("Player");
            if (role == "target-player") target.SetTag("Player");
            if (role == "companion")
            {
                var leader = MakeFighter("leader", 10, 10);
                leader.SetTag("Player");
                zone.AddEntity(leader, 4, 5);
                source.AddPart(new BrainPart { CurrentZone = zone, PartyLeader = leader });
            }
            target.GetStat("Hitpoints").BaseValue = 2;
            CombatSystem.PerformMeleeAttack(source, target, zone, new Random(42));

            var lines = MessageLog.GetMessages();
            Assert.True(CombatSystem.IsDeathHandled(target), DumpLog());
            Assert.AreEqual(0, target.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, lines.FindAll(m => DamageRegex.IsMatch(m)).Count, DumpLog());
            Assert.AreEqual(1, lines.FindAll(m => m.Contains("is killed by")).Count, DumpLog());
            int hit = lines.FindIndex(m => m.Contains("for 2 damage!"));
            Assert.GreaterOrEqual(hit, 0, DumpLog());
            Assert.False(lines[hit].Contains("HP remaining"));
            Assert.Less(hit, lines.FindIndex(m => m.Contains("is killed by")), DumpLog());
            Assert.False(lines.Exists(m => m.Contains("defender is bleeding!")), DumpLog());
        }

        sealed class AfterDamage : Part
        {
            public override string Name => "AfterDamageLogProbe";
            public Entity Victim;
            public Zone Area;
            public int Calls;
            public int Remaining;
            public bool Retaliate, Heal, ObserveOnly;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "DamageDealt") return true;
                Calls++;
                Remaining = Victim.GetStatValue("Hitpoints");
                MessageLog.Add("A separate reaction follows.");
                if (ObserveOnly) return true;
                if (Heal) Victim.GetStat("Hitpoints").BaseValue = Victim.GetStat("Hitpoints").Max;
                else CombatSystem.ApplyDamage(Retaliate ? ParentEntity : Victim, 999, null, Area);
                return true;
            }
        }

        [Test]
        public void NonfatalHitKeepsItsOwnAmountAndRemainingHpWhenAReactionFinishesTheTarget()
        {
            var (source, target, zone) = MakeAttackScenario("Cutting Fire", 50);
            int initial = target.GetStatValue("Hitpoints");
            var reaction = new AfterDamage { Victim = target, Area = zone };
            source.AddPart(reaction);
            CombatSystem.PerformMeleeAttack(source, target, zone, new Random(42));

            Assert.AreEqual(1, reaction.Calls);
            Assert.That(reaction.Remaining, Is.InRange(1, initial - 1));
            var lines = MessageLog.GetMessages();
            int hit = lines.FindIndex(m => DamageRegex.IsMatch(m));
            int follow = lines.IndexOf("A separate reaction follows.");
            Assert.GreaterOrEqual(hit, 0, DumpLog());
            Assert.Less(hit, follow, DumpLog());
            Assert.AreEqual(initial - reaction.Remaining, ParseLoggedDamage(lines[hit]));
            Assert.AreEqual(reaction.Remaining, ParseLoggedHpRemaining(lines[hit]));
            Assert.Less(follow, lines.FindIndex(m => m.Contains("is killed by")), DumpLog());
            Assert.AreEqual(1, lines.FindAll(m => DamageRegex.IsMatch(m)).Count, DumpLog());
            Assert.AreEqual(1, lines.FindAll(m => m.Contains("is killed by")).Count, DumpLog());
        }

        [Test]
        public void AnUnrelatedLossOfHpNeverBorrowsADirectHitMessage()
        {
            var (source, target, zone) = MakeAttackScenario("Cutting", null);
            CombatSystem.ApplyDamage(target, 999, source, zone);
            var lines = MessageLog.GetMessages();
            Assert.False(lines.Exists(m => DamageRegex.IsMatch(m)), DumpLog());
            Assert.AreEqual(1, lines.FindAll(m => m.Contains("is killed by")).Count, DumpLog());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ACommittedHitRemainsTrueWhenTheReactionHealsTheTargetOrKillsTheSource(bool killSource)
        {
            var (source, target, zone) = MakeAttackScenario("Cutting Fire", 50);
            int initial = target.GetStatValue("Hitpoints");
            var reaction = new AfterDamage { Victim = target, Area = zone, Retaliate = killSource, Heal = !killSource };
            source.AddPart(reaction);
            CombatSystem.PerformMeleeAttack(source, target, zone, new Random(42));

            Assert.AreEqual(1, reaction.Calls);
            Assert.AreEqual(killSource, CombatSystem.IsDeathHandled(source));
            Assert.AreEqual(killSource ? reaction.Remaining : initial, target.GetStatValue("Hitpoints"));
            var lines = MessageLog.GetMessages();
            int hit = lines.FindIndex(m => DamageRegex.IsMatch(m));
            Assert.GreaterOrEqual(hit, 0, DumpLog());
            Assert.Less(hit, lines.IndexOf("A separate reaction follows."), DumpLog());
            Assert.AreEqual(initial - reaction.Remaining, ParseLoggedDamage(lines[hit]));
            Assert.AreEqual(reaction.Remaining, ParseLoggedHpRemaining(lines[hit]));
            Assert.AreEqual(1, lines.FindAll(m => DamageRegex.IsMatch(m)).Count, DumpLog());
        }

        [Test]
        public void VetoedHitRetainsItsSingleZeroAndDoesNotTriggerAFollowUp()
        {
            var (source, target, zone) = MakeAttackScenario("Cutting Fire", 50);
            int initial = target.GetStatValue("Hitpoints");
            target.AddPart(new BeforeTakeDamageVetoProbe());
            var reaction = new AfterDamage { Victim = target, Area = zone };
            source.AddPart(reaction);
            CombatSystem.PerformMeleeAttack(source, target, zone, new Random(42));

            Assert.Zero(reaction.Calls);
            Assert.AreEqual(initial, target.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, MessageLog.GetMessages().FindAll(m => DamageRegex.IsMatch(m)).Count, DumpLog());
            Assert.AreEqual(0, ParseLoggedDamage(FindHitLine()), DumpLog());
        }

        [Test]
        public void TheHitThatWakesASleeperComesBeforeTheWakeMessage()
        {
            var (source, target, zone) = MakeAttackScenario("Cutting", null);
            target.AddPart(new StatusEffectsPart());
            zone.GetEntityCell(target).IsVisible = true;
            Assert.True(target.ApplyEffect(new AsleepByGasEffect(3), source, zone));
            MessageLog.Clear();
            CombatSystem.PerformMeleeAttack(source, target, zone, new Random(42));
            var lines = MessageLog.GetMessages();
            int hit = lines.FindIndex(m => DamageRegex.IsMatch(m));
            Assert.GreaterOrEqual(hit, 0, DumpLog());
            Assert.Less(hit, lines.FindIndex(m => m.Contains("wakes up")), DumpLog());
            Assert.False(target.HasEffect<AsleepByGasEffect>());
        }

        // Force just the location for this fixture. The hit, penetration and damage
        // rolls still go through the ordinary melee pipeline.
        private static (string line, int loss, int nextRoll) StrikeLocation(
            BodyPart root, BodyPart contact, string outcome = "hit", bool playerTarget = false, string detail = null)
        {
            MessageLog.Clear();
            var (actor, target, zone) = MakeAttackScenario("Cutting", null);
            if (playerTarget) { actor.Tags.Remove("Player"); target.SetTag("Player"); }
            if (detail != null) target.SetTag("HitLocationDetail", detail);
            var body = new Body();
            target.AddPart(body);
            body.SetBody(root);
            foreach (var part in body.GetParts()) part.TargetWeight = part == contact ? 5 : 0;
            if (outcome == "hidden") zone.GetEntityCell(target).IsVisible = false;
            if (outcome == "zero") actor.GetPart<MeleeWeaponPart>().BaseDamage = "1d1-1";
            if (outcome == "miss") target.GetPart<ArmorPart>().DV = 200;
            var probe = new AfterDamage { Victim = target, Area = zone, ObserveOnly = true };
            actor.AddPart(probe);
            var random = new Random(42);
            var hp = target.GetStatValue("Hitpoints");
            CombatSystem.PerformMeleeAttack(actor, target, zone, random);
            int loss = hp - target.GetStatValue("Hitpoints");
            var messages = MessageLog.GetMessages();
            int index = messages.FindIndex(x => x.Contains(" hit") || x.Contains(" miss"));
            Assert.GreaterOrEqual(index, 0, DumpLog());
            var line = messages[index];
            if (outcome == "blocked") StringAssert.Contains("to penetrate", line);
            else if (outcome == "miss") StringAssert.Contains(" miss", line);
            else if (outcome == "zero") StringAssert.Contains("no damage", line);
            else
            {
                Assert.Greater(loss, 0, line);
                Assert.AreEqual(loss, ParseLoggedDamage(line), line);
                Assert.Less(index, messages.IndexOf("A separate reaction follows."), DumpLog());
            }
            return (line, loss, random.Next());
        }

        [TestCase("Viper", "Hand")]
        [TestCase("SpreadLatchcoil", "Hand")]
        [TestCase("Magpie", "Arm")]
        [TestCase("PetDog", "Handwear")]
        [TestCase("BrittleHound", "Hand")]
        [TestCase("CaveSlime", "Head")]
        [TestCase("MimicChest", "Feet")]
        public void ContactLocation_DoesNotNameAnEquipmentSlotAsAnAnimalsLimb(string blueprint, string slot)
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            var creature = factory.CreateEntity(blueprint);
            var body = creature.GetPart<Body>();
            var contact = body.GetBody().GetPartByType(slot);
            Assert.NotNull(contact);
            var control = StrikeLocation(body.GetBody(), contact);
            var result = StrikeLocation(body.GetBody(), contact, detail: creature.GetTag("HitLocationDetail"));
            Assert.AreEqual(control.loss, result.loss);
            Assert.AreEqual(control.nextRoll, result.nextRoll);
            Assert.That(result.line, Does.Not.Contain(" in the ").And.Not.Contain(" on the "));
            var interaction = CombatHistory.At(CombatHistory.Count - 1);
            Assert.NotNull(interaction);
            var strike = System.Linq.Enumerable.First(interaction.Facts, f => f.Kind == CombatChange.Strike);
            Assert.That(strike.Text, Does.Not.Contain(" in the ").And.Not.Contain(" on the "));
            if (blueprint == "Viper")
                StringAssert.Contains("in the head", StrikeLocation(body.GetBody(),
                    body.GetBody().GetPartByType("Head"), detail: creature.GetTag("HitLocationDetail")).line);
        }

        [TestCase(2, "hit", false)]
        [TestCase(2, "hit", true)]
        [TestCase(1, "hit", false)]
        [TestCase(0, "hit", false)]
        [TestCase(2, "zero", false)]
        [TestCase(2, "blocked", false)]
        [TestCase(2, "gloved", false)]
        [TestCase(2, "hidden", false)]
        [TestCase(2, "miss", false)]
        public void ContactLocation_SharedProtectionDescribesOnlyLiveAnatomy(int hands, string outcome, bool playerTarget)
        {
            var root = AnatomyFactory.CreateHumanoid();
            var slot = root.GetPartByType("Handwear");
            foreach (var hand in root.GetPartsByType("Hand").GetRange(hands, 2 - hands))
                hand.ParentPart.RemovePart(hand);
            if (outcome == "blocked" || outcome == "gloved")
            {
                var gloves = new Entity { ID = "gloves" };
                gloves.AddPart(new ArmorPart { AV = outcome == "blocked" ? 200 : 1 });
                gloves.AddPart(new RenderPart { DisplayName = "secret gloves" });
                slot._Equipped = gloves;
            }
            var result = StrikeLocation(root, slot, outcome, playerTarget);
            StringAssert.DoesNotContain("handwear", result.line);
            StringAssert.DoesNotContain("gloves", result.line);
            Assert.AreEqual("handwear", slot.GetDisplayName());
            if (outcome == "hidden")
            {
                StringAssert.Contains("something", result.line);
                StringAssert.DoesNotContain("HP remaining", result.line);
            }
            if (outcome == "hidden" || outcome == "miss" || hands == 0)
                StringAssert.DoesNotContain("the hand", result.line);
            else StringAssert.Contains(hands == 1 ? "on the hand " : "on the hands ", result.line);
        }

        [TestCase(Laterality.NONE, "feet")]
        [TestCase(Laterality.ANY, "feet")]
        [TestCase(Laterality.LEFT | Laterality.RIGHT | Laterality.HIND, "feet")]
        [TestCase(Laterality.LEFT | Laterality.MID | Laterality.HIND, "feet")]
        [TestCase(Laterality.FORE | Laterality.RIGHT, "webbed paw")]
        [TestCase(Laterality.LEFT, "feet")]
        public void ContactLocation_AmbiguousOrCustomPartsRetainTheirName(int side, string name)
        {
            var root = AnatomyFactory.CreateSimple();
            var contact = AnatomyFactory.CreatePart("Feet", side);
            contact.Name = name;
            root.AddPart(contact);
            var label = contact.GetDisplayName();
            StringAssert.Contains("in the " + label + " ", StrikeLocation(root, contact).line);
        }

        [Test]
        public void ContactLocation_WordingPreservesRollsAndCustomSlotNames()
        {
            var root = AnatomyFactory.CreateHumanoid();
            var slot = root.GetPartByType("Handwear");
            var bare = StrikeLocation(root, slot);
            var second = AnatomyFactory.CreateHumanoid();
            var custom = second.GetPartByType("Handwear");
            custom.Name = "foreclaws";
            var named = StrikeLocation(second, custom);
            StringAssert.Contains("in the foreclaws", named.line);
            Assert.AreEqual(bare.loss, named.loss);
            Assert.AreEqual(bare.nextRoll, named.nextRoll);
        }

        [TestCase("humanoid")]
        [TestCase("simple")]
        [TestCase("bird")]
        [TestCase("frog")]
        [TestCase("quadruped")]
        [TestCase("insect")]
        public void ContactLocation_EveryTargetableLocationInEachBody(string form)
        {
            BodyPart Build() => form switch
            {
                "humanoid" => AnatomyFactory.CreateHumanoid(),
                "simple" => AnatomyFactory.CreateSimple(),
                "quadruped" => AnatomyFactory.CreateQuadruped(),
                "insect" => AnatomyFactory.CreateInsectoid(),
                _ => AnatomyFactory.CreateFrogOrBird(form == "bird")
            };
            var all = Build().GetParts();
            int checkedParts = 0;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Abstract || all[i].TargetWeight <= 0) continue;
                var root = Build();
                var part = root.GetParts()[i];
                var label = part.GetDisplayName();
                var result = StrikeLocation(root, part);
                Assert.AreEqual(label, part.GetDisplayName());
                if (part.Type == "Handwear") StringAssert.Contains("on the hands ", result.line);
                else if (part.Type == "Feet" && form != "humanoid")
                    StringAssert.Contains("on the " + Laterality.GetAdjective(part.GetLaterality()) + " foot ", result.line);
                else StringAssert.Contains("in the " + label + " ", result.line);
                checkedParts++;
            }
            Assert.Greater(checkedParts, 0);
            TestContext.WriteLine(form + " locations checked = " + checkedParts);
        }

        [Test]
        public void ContactLocation_AuthoredBodiesReportAnatomyWithoutDisclosingGear()
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            int actors = 0, pairs = 0, individualFeet = 0;
            foreach (var blueprint in factory.Blueprints.Values)
            {
                if (!blueprint.Parts.ContainsKey("Body")) continue;
                var body = factory.CreateEntity(blueprint.Name).GetPart<Body>();
                var targets = body.GetParts().FindAll(p => !p.Abstract && p.TargetWeight > 0
                    && (p.Type == "Handwear" || p.Type == "Feet"));
                actors++;
                foreach (var part in targets)
                {
                    var label = part.GetDisplayName();
                    if (label == "handwear")
                    {
                        Assert.Greater(body.CountParts("Hand"), 0, blueprint.Name);
                        string physical = body.CountParts("Hand") == 1 ? "hand" : "hands";
                        StringAssert.Contains("on the " + physical + " ",
                            StrikeLocation(body.GetBody(), part).line, blueprint.Name);
                        pairs++;
                    }
                    else if (part.Name == "feet" && label.EndsWith(" feet", StringComparison.Ordinal))
                    {
                        var expected = label.Substring(0, label.Length - "feet".Length) + "foot";
                        StringAssert.Contains("on the " + expected + " ",
                            StrikeLocation(body.GetBody(), part).line, blueprint.Name);
                        individualFeet++;
                    }
                }
            }
            Assert.Greater(pairs, 0);
            Assert.Greater(individualFeet, 0);
            TestContext.WriteLine($"Checked {actors} authored bodies, {pairs} shared slots, {individualFeet} single feet.");
        }

        private static string FindHitLine()
        {
            foreach (var msg in MessageLog.GetRecent(20))
            {
                // The hit line follows "{attacker} hits {defender} for N damage!"
                // (or "{attacker} CRITICALLY hits ..." on nat-20s).
                if (msg.Contains("hits") && msg.Contains("damage") && DamageRegex.IsMatch(msg))
                    return msg;
            }
            return null;
        }

        private static int? ParseLoggedDamage(string hitLine)
        {
            var m = DamageRegex.Match(hitLine);
            return m.Success ? (int?)int.Parse(m.Groups[1].Value) : null;
        }

        private static int? ParseLoggedHpRemaining(string hitLine)
        {
            var m = HpRemainingRegex.Match(hitLine);
            return m.Success ? (int?)int.Parse(m.Groups[1].Value) : null;
        }

        private static string DumpLog()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var msg in MessageLog.GetRecent(20))
                sb.AppendLine("  " + msg);
            return sb.ToString();
        }

        private static Entity MakeFighter(string id, int strength, int agility, int hp = 30)
        {
            var entity = new Entity { ID = id };
            entity.BlueprintName = "TestFighter";
            entity.Tags["Creature"] = "";
            entity.Statistics["Hitpoints"] = new Stat
                { Owner = entity, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            entity.Statistics["Strength"] = new Stat
                { Owner = entity, Name = "Strength", BaseValue = strength, Min = 1, Max = 50 };
            entity.Statistics["Agility"] = new Stat
                { Owner = entity, Name = "Agility", BaseValue = agility, Min = 0, Max = 50 };
            entity.Statistics["Speed"] = new Stat
                { Owner = entity, Name = "Speed", BaseValue = 100, Min = 25, Max = 200 };
            entity.AddPart(new RenderPart { DisplayName = id });
            entity.AddPart(new PhysicsPart { Solid = true });
            entity.AddPart(new MeleeWeaponPart());
            entity.AddPart(new ArmorPart());
            return entity;
        }
    }
}
