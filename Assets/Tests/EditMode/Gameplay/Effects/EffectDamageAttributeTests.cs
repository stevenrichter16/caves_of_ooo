using System;
using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// BurningEffect / AcidicEffect damage routing tests.
    ///
    /// Before the fix that ships with these tests, both effect classes
    /// used <c>CombatSystem.ApplyDamage(target, int amount, ...)</c>
    /// — the int overload that wraps amount in a <c>Damage</c> with NO
    /// attributes. <c>ApplyResistances</c> checks attributes via
    /// <c>IsHeatDamage</c> / <c>IsAcidDamage</c>, so a fire-immune or
    /// acid-immune creature still took full DoT damage. Asymmetric with
    /// the weapon-swing path which already routes correctly.
    ///
    /// User-visible invariant: HeatResistance / AcidResistance reduce
    /// (or amplify, with negative values) ALL damage of the matching
    /// type, regardless of whether it came from a weapon swing or a
    /// status-effect tick.
    /// </summary>
    public class EffectDamageAttributeTests
    {
        [SetUp]
        public void Setup() => MessageLog.Clear();

        // ====================================================================
        // BurningEffect: HeatResistance must reduce per-turn fire damage
        // ====================================================================

        [Test]
        public void BurningEffect_HeatResistance100_NullifiesDamage()
        {
            var fireImmune = MakeCreature(hp: 100, heatResistance: 100);
            var burn = new BurningEffect(intensity: 5.0f, rng: new Random(42));
            fireImmune.ApplyEffect(burn);

            int hpBefore = fireImmune.GetStatValue("Hitpoints");
            burn.OnTurnStart(fireImmune, MakeTickContext());
            int hpAfter = fireImmune.GetStatValue("Hitpoints");

            Assert.AreEqual(hpBefore, hpAfter,
                "HeatResistance=100 must nullify BurningEffect damage; pre-fix the int " +
                "overload of ApplyDamage stripped the Fire attribute and bypassed resistance.");
        }

        [Test]
        public void BurningEffect_HeatResistance50_HalvesDamage_Approx()
        {
            // Compare resisted vs unresisted. Resisted should take strictly less.
            var resistant = MakeCreature(hp: 100, heatResistance: 50);
            var unresisted = MakeCreature(hp: 100);
            var ctx = MakeTickContext();

            // Same RNG seed to control DamageTier roll variance.
            var burnR = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            resistant.ApplyEffect(burnR);
            burnR.OnTurnStart(resistant, ctx);

            var burnU = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            unresisted.ApplyEffect(burnU);
            burnU.OnTurnStart(unresisted, ctx);

            int resistantDmg = 100 - resistant.GetStatValue("Hitpoints");
            int unresistedDmg = 100 - unresisted.GetStatValue("Hitpoints");

            Assert.Greater(unresistedDmg, 0,
                "Sanity: unresisted must take damage from BurningEffect at intensity 5.");
            Assert.Less(resistantDmg, unresistedDmg,
                "HeatResistance=50 must reduce BurningEffect damage relative to unresisted.");
        }

        [Test]
        public void BurningEffect_HeatResistanceNegative50_AmplifiesDamage()
        {
            // Vulnerability case: HR = -50 should amplify damage.
            // Damage = base * (100 - (-50)) / 100 = base * 1.5.
            var vulnerable = MakeCreature(hp: 100, heatResistance: -50);
            var unresisted = MakeCreature(hp: 100);
            var ctx = MakeTickContext();

            var burnV = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            vulnerable.ApplyEffect(burnV);
            burnV.OnTurnStart(vulnerable, ctx);

            var burnU = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            unresisted.ApplyEffect(burnU);
            burnU.OnTurnStart(unresisted, ctx);

            int vulnerableDmg = 100 - vulnerable.GetStatValue("Hitpoints");
            int unresistedDmg = 100 - unresisted.GetStatValue("Hitpoints");

            Assert.Greater(vulnerableDmg, unresistedDmg,
                "HeatResistance=-50 (vulnerability) must amplify BurningEffect damage.");
        }

        // ====================================================================
        // BurningEffect counter-check: wrong-attribute resistance must NOT block
        // ====================================================================

        [Test]
        public void BurningEffect_ColdResistance_DoesNotReduceFireDamage()
        {
            // A creature with ColdResistance=100 (intended to nullify Cold,
            // not Fire) must still take full fire damage. Catches a bug where
            // the typed Damage routes through the wrong attribute.
            var coldImmune = MakeCreature(hp: 100, coldResistance: 100);
            var unresisted = MakeCreature(hp: 100);
            var ctx = MakeTickContext();

            var burnC = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            coldImmune.ApplyEffect(burnC);
            burnC.OnTurnStart(coldImmune, ctx);

            var burnU = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            unresisted.ApplyEffect(burnU);
            burnU.OnTurnStart(unresisted, ctx);

            int coldImmuneDmg = 100 - coldImmune.GetStatValue("Hitpoints");
            int unresistedDmg = 100 - unresisted.GetStatValue("Hitpoints");

            Assert.AreEqual(unresistedDmg, coldImmuneDmg,
                "ColdResistance must NOT block BurningEffect damage (different attribute).");
        }

        // ====================================================================
        // AcidicEffect: AcidResistance must reduce per-turn acid damage
        // ====================================================================

        [Test]
        public void AcidicEffect_AcidResistance100_NullifiesDamage()
        {
            var acidImmune = MakeCreature(hp: 100, acidResistance: 100);
            // AcidicEffect requires Organic material to deal damage.
            acidImmune.AddPart(new MaterialPart { MaterialID = "Flesh", MaterialTagsRaw = "Organic" });

            var acid = new AcidicEffect(corrosion: 1.0f);
            acidImmune.ApplyEffect(acid);

            int hpBefore = acidImmune.GetStatValue("Hitpoints");
            acid.OnTurnStart(acidImmune, MakeTickContext());
            int hpAfter = acidImmune.GetStatValue("Hitpoints");

            Assert.AreEqual(hpBefore, hpAfter,
                "AcidResistance=100 must nullify AcidicEffect damage.");
        }

        [Test]
        public void AcidicEffect_AcidResistanceNegative50_AmplifiesDamage()
        {
            // Scorpion-like vulnerability: chitin dissolves faster.
            var vulnerable = MakeOrganicCreature(hp: 100, acidResistance: -50);
            var unresisted = MakeOrganicCreature(hp: 100);
            var ctx = MakeTickContext();

            var acidV = new AcidicEffect(corrosion: 1.0f);
            vulnerable.ApplyEffect(acidV);
            acidV.OnTurnStart(vulnerable, ctx);

            var acidU = new AcidicEffect(corrosion: 1.0f);
            unresisted.ApplyEffect(acidU);
            acidU.OnTurnStart(unresisted, ctx);

            int vulnerableDmg = 100 - vulnerable.GetStatValue("Hitpoints");
            int unresistedDmg = 100 - unresisted.GetStatValue("Hitpoints");

            Assert.Greater(vulnerableDmg, unresistedDmg,
                "AcidResistance=-50 (vulnerability) must amplify AcidicEffect damage.");
        }

        [Test]
        public void AcidicEffect_NoResistance_DealsFullDamage()
        {
            // Counter-check: an organic creature with no AcidResistance
            // takes the un-resisted damage. Pin the formula:
            // 1 + floor(corrosion * 4) at corrosion=1.0 → 5 damage.
            var unresisted = MakeOrganicCreature(hp: 100);
            var acid = new AcidicEffect(corrosion: 1.0f);
            unresisted.ApplyEffect(acid);

            int hpBefore = unresisted.GetStatValue("Hitpoints");
            acid.OnTurnStart(unresisted, MakeTickContext());
            int hpAfter = unresisted.GetStatValue("Hitpoints");

            int dmg = hpBefore - hpAfter;
            Assert.AreEqual(5, dmg,
                "Unresisted AcidicEffect at corrosion 1.0 should deal 5 damage (1 + floor(1.0 * 4)).");
        }

        // ====================================================================
        // Log-message-reflects-post-resistance damage
        //
        // Reported during EmberSpear playtest: log line said "glowmaw takes 2
        // fire damage" but glowmaw has HR=50, so the actual HP delta was 1.
        // The DOT effects (Burning, Acidic) were logging the PRE-resistance
        // roll, misleading players into thinking resistance wasn't firing.
        //
        // The fix reads Damage.Amount AFTER ApplyDamage returns —
        // ApplyResistances mutates it in place (CombatSystem.cs:701).
        // ====================================================================

        [Test]
        public void BurningEffect_OnTurnStartLog_ShowsPostResistanceDamage()
        {
            // Apply Burning to a HR=50 target. Pre-fix, the log would say
            // "takes N fire damage" where N is the pre-resistance roll —
            // misleading the player into thinking the resistance didn't
            // fire. Post-fix, N is the actually-applied (halved) damage.
            //
            // We pin the relationship "log-displayed N == actual HP delta"
            // rather than testing the exact number, since RollDamage is
            // RNG-dependent.
            MessageLog.Clear();
            var resistant = MakeCreature(hp: 100, heatResistance: 50);
            var burn = new BurningEffect(intensity: 5.0f, rng: new Random(7));
            resistant.Tags["Player"] = "";
            resistant.ApplyEffect(burn);

            int hpBefore = resistant.GetStatValue("Hitpoints");
            burn.OnTurnStart(resistant, MakeTickContext());
            int hpAfter = resistant.GetStatValue("Hitpoints");
            int actualDelta = hpBefore - hpAfter;

            // Find the "takes X fire damage" message.
            string fireMsg = null;
            foreach (string m in MessageLog.GetMessages())
            {
                if (m.Contains("fire damage."))
                {
                    fireMsg = m;
                    break;
                }
            }
            Assert.IsNotNull(fireMsg,
                "BurningEffect.OnTurnStart must log a 'takes X fire damage.' message.");

            // Parse out the number. Format: "X takes N fire damage."
            int loggedDamage = ExtractNumberBefore(fireMsg, "fire damage.");
            Assert.AreEqual(actualDelta, loggedDamage,
                "BurningEffect's log message must show the POST-resistance " +
                "damage (matching the actual HP delta). Pre-fix: log showed " +
                "the pre-resistance roll, misleading the player. " +
                $"Got log='{fireMsg}', actualDelta={actualDelta}.");
        }

        [Test]
        public void AcidicEffect_OnTurnStartLog_ShowsPostResistanceDamage()
        {
            // Mirror test for AcidicEffect on an AR=50 target.
            MessageLog.Clear();
            var resistant = MakeOrganicCreature(hp: 100, acidResistance: 50);
            var acid = new AcidicEffect(corrosion: 1.0f);
            resistant.Tags["Player"] = "";
            resistant.ApplyEffect(acid);

            int hpBefore = resistant.GetStatValue("Hitpoints");
            acid.OnTurnStart(resistant, MakeTickContext());
            int hpAfter = resistant.GetStatValue("Hitpoints");
            int actualDelta = hpBefore - hpAfter;

            string acidMsg = null;
            foreach (string m in MessageLog.GetMessages())
            {
                if (m.Contains("acid damage."))
                {
                    acidMsg = m;
                    break;
                }
            }
            Assert.IsNotNull(acidMsg,
                "AcidicEffect.OnTurnStart must log a 'takes X acid damage.' message.");

            int loggedDamage = ExtractNumberBefore(acidMsg, "acid damage.");
            Assert.AreEqual(actualDelta, loggedDamage,
                "AcidicEffect's log message must show the POST-resistance " +
                "damage (matching the actual HP delta). " +
                $"Got log='{acidMsg}', actualDelta={actualDelta}.");
        }

        // ====================================================================
        // Helpers
        // ====================================================================

        /// <summary>
        /// Parse "... takes N suffix" → return N. Returns -1 if not parseable.
        /// </summary>
        private static int ExtractNumberBefore(string message, string suffix)
        {
            int idx = message.IndexOf(suffix);
            if (idx <= 0) return -1;
            // Walk backwards from suffix to collect digits.
            int end = idx - 1;
            while (end >= 0 && message[end] == ' ') end--;
            int start = end;
            while (start >= 0 && char.IsDigit(message[start])) start--;
            start++;
            if (start > end) return -1;
            return int.Parse(message.Substring(start, end - start + 1));
        }


        [TestCase(0.05f, 1)]
        [TestCase(0.24f, 1)]
        [TestCase(0.25f, 2)]
        [TestCase(0.5f, 3)]
        [TestCase(0.75f, 4)]
        [TestCase(0.95f, 4)]
        [TestCase(1.5f, 5)]
        public void AcidPreview_LabelsStartingDamageAndMatchesUnprotectedFirstTick(float strength, int damage)
        {
            var acid = new AcidicEffect(strength);
            string line = EffectDescriber.Describe(acid);
            StringAssert.Contains("starts at " + damage + " base damage", line);
            StringAssert.Contains("organic", line);
            StringAssert.Contains("weakens", line);
            StringAssert.DoesNotContain("damage a turn", line);
            var target = MakeOrganicCreature();
            target.ApplyEffect(acid);
            acid.OnTurnStart(target, MakeTickContext());
            Assert.AreEqual(100 - damage, target.GetStatValue("Hitpoints"));
        }

        [TestCase(0, false, 4)]
        [TestCase(50, false, 2)]
        [TestCase(100, false, 0)]
        [TestCase(-50, false, 6)]
        [TestCase(0, true, 5)]
        public void LiveAcid_ShowsRinseCostWithoutPromisingHpLoss(int resistance, bool fresh, int loss)
        {
            var target = MakeOrganicCreature();
            target.Tags["Player"] = "";
            var acid = new AcidicEffect();
            Assert.True(target.ApplyEffect(acid));
            // Here protection changes after exposure. Initial resistance also
            // affects whether a coating takes hold, tested separately below.
            SetAcidResistance(target, resistance);
            acid.JustApplied = fresh;
            string line = EffectDescriber.Describe(acid);
            StringAssert.Contains("weakens", line);
            StringAssert.Contains("Rinse with " + AcidRinseActions.WaterCost + " clean water", line);
            StringAssert.DoesNotContain("5 damage", line);
            StringAssert.DoesNotContain("starts at", line);
            Assert.AreEqual(fresh, acid.JustApplied);
            Assert.AreEqual(1f, acid.Corrosion);
            Assert.AreEqual(100, target.GetStatValue("Hitpoints"));
            target.FireEvent(GameEvent.New("EndTurn"));
            acid.OnTurnStart(target, MakeTickContext());
            Assert.AreEqual(100 - loss, target.GetStatValue("Hitpoints"));
        }

        [Test]
        public void AcidReader_DoesNotIdentifyOrganicTargetsOrDiscloseHiddenProtection()
        {
            var plain = MakeOrganicCreature();
            var immune = MakeOrganicCreature();
            var stone = MakeCreature();
            stone.AddPart(new MaterialPart { MaterialID = "Stone" });
            foreach (var target in new[] { plain, immune, stone })
                Assert.True(target.ApplyEffect(new AcidicEffect()));
            SetAcidResistance(immune, 100);
            string text = EffectDescriber.Describe(plain.GetEffect<AcidicEffect>());
            StringAssert.Contains("organic", text);
            StringAssert.DoesNotContain("Rinse", text);
            Assert.AreEqual(text, EffectDescriber.Describe(immune.GetEffect<AcidicEffect>()));
            Assert.AreEqual(text, EffectDescriber.Describe(stone.GetEffect<AcidicEffect>()));
            stone.GetEffect<AcidicEffect>().OnTurnStart(stone, MakeTickContext());
            Assert.AreEqual(100, stone.GetStatValue("Hitpoints"));
        }

        [Test]
        public void AcidReader_ExistingResistanceCanWeakenOrPreventTheCoating()
        {
            var resistant = MakeOrganicCreature(acidResistance: 50);
            resistant.Tags["Player"] = "";
            Assert.True(resistant.ApplyEffect(new AcidicEffect()));
            var live = resistant.GetEffect<AcidicEffect>();
            Assert.AreEqual(0.5f, live.Corrosion);
            StringAssert.Contains("Rinse with 2 clean water", EffectDescriber.Describe(live));
            Assert.AreEqual(0.5f, live.Corrosion);
            var immune = MakeOrganicCreature(acidResistance: 100);
            Assert.False(immune.ApplyEffect(new AcidicEffect()));
            Assert.IsNull(immune.GetEffect<AcidicEffect>());
        }

        private static void SetAcidResistance(Entity target, int amount)
        {
            target.Statistics["AcidResistance"] = new Stat
                { Owner = target, Name = "AcidResistance", BaseValue = amount, Min = -100, Max = 200 };
        }

        private sealed class TickProbe : Part
        {
            public override string Name => "PeriodicHitProbe";
            public bool Block, Heal, ExtraDamage;
            public int Before, Taken, Dealt;
            public Entity Source;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "BeforeTakeDamage")
                {
                    Before++;
                    Source = e.GetParameter<Entity>("Source");
                    return !Block;
                }
                if (e.ID == "TakeDamage") Taken++;
                if (e.ID == "DamageDealt")
                {
                    Dealt++;
                    var patient = e.GetParameter<Entity>("Defender");
                    if (Heal) patient.GetStat("Hitpoints").BaseValue += 2;
                    if (ExtraDamage) CombatSystem.ApplyDamage(patient, 2, null, null);
                }
                return true;
            }
        }

        private static Effect Tick(string kind, Entity source)
        {
            switch (kind)
            {
                case "poison": return new PoisonedEffect(damageDice: "1d1+4") { DamageSource = source };
                case "bleed": return new BleedingEffect(damageDice: "1d1+4") { DamageSource = source };
                case "fire": return new BurningEffect(5f, source, new Random(17));
                case "acid": return new AcidicEffect();
                case "electric shock": return new ElectrifiedEffect();
                case "poison gas": return new PoisonedByGasEffect { DamagePerTurn = 5, Duration = 5, DamageSource = source };
                case "fungal infection": return new FungalInfectionEffect { TurnsInfected = 30 };
                default: throw new ArgumentException(kind);
            }
        }

        private static void RunTick(Effect effect, Entity target, Zone zone)
        {
            var context = GameEvent.New("BeginTakeAction");
            context.SetParameter("Zone", (object)zone);
            MessageLog.Clear();
            try { effect.OnTurnStart(target, context); }
            finally { context.Release(); }
        }

        private static void ExpectTick(string kind, int? lost)
        {
            int lines = 0;
            foreach (string line in MessageLog.GetMessages())
            {
                if (!line.EndsWith(" " + kind + " damage.", StringComparison.Ordinal)) continue;
                lines++;
                Assert.IsTrue(lost.HasValue, "Hidden or inactive target was named: " + line);
                StringAssert.EndsWith(" " + lost + " " + kind + " damage.", line);
            }
            Assert.AreEqual(lost.HasValue ? 1 : 0, lines);
        }

        [Test, Combinatorial]
        public void PeriodicDamage_ReportsOneObservedDebit(
            [Values("bleed", "poison", "acid", "fire", "electric shock", "poison gas", "fungal infection")] string kind,
            [Values("normal", "last hp", "protected", "blocked", "absorbed", "hidden", "invisible", "player")] string scenario)
        {
            var zone = new Zone("VisibleMarsh");
            var patient = MakeOrganicCreature(hp: scenario == "last hp" ? 1 : 100);
            patient.ID = "patient";
            patient.AddPart(new PhysicsPart());
            patient.GetPart<RenderPart>().Visible = scenario != "invisible";
            if (scenario == "player") patient.Tags["Player"] = "";
            zone.AddEntity(patient, 12, 9);
            zone.GetCell(12, 9).IsVisible = scenario != "hidden" && scenario != "player";
            var source = MakeCreature();
            source.ID = "source";
            var taken = new TickProbe { Block = scenario == "blocked" };
            var dealt = new TickProbe();
            patient.AddPart(taken);
            source.AddPart(dealt);
            if (scenario == "protected" || scenario == "absorbed")
                Assert.True(patient.ApplyEffect(new StoneskinEffect(scenario == "protected" ? 2 : 50)));
            Effect effect = Tick(kind, source);
            Assert.True(patient.ApplyEffect(effect, source, zone));
            var hp = patient.GetStat("Hitpoints");
            int before = hp.BaseValue;
            RunTick(effect, patient, zone);
            int roll = kind == "fire" ? new Random(17).Next(5, 13)
                : kind == "electric shock" ? 2 : kind == "fungal infection" ? 3 : 5;
            int expected = scenario == "last hp" ? 1 : scenario == "blocked" || scenario == "absorbed"
                ? 0 : scenario == "protected" ? roll - 2 : roll;
            Assert.AreEqual(expected, before - hp.BaseValue);
            Assert.AreEqual(1, taken.Before);
            Assert.AreEqual(expected > 0 ? 1 : 0, taken.Taken);
            bool credited = kind != "fungal infection";
            Assert.AreSame(credited ? source : null, taken.Source);
            Assert.AreEqual(expected > 0 && credited ? 1 : 0, dealt.Dealt);
            bool quiet = expected == 0 && (kind == "electric shock" || kind == "poison gas" || kind == "fungal infection");
            ExpectTick(kind, scenario == "hidden" || scenario == "invisible" || quiet ? (int?)null : expected);
        }

        [Test, Combinatorial]
        public void PeriodicDamage_KeepsTheOriginalDebitAcrossSourceReactions(
            [Values("bleed", "poison", "fire", "poison gas", "acid")] string kind, [Values(false, true)] bool heal)
        {
            var target = MakeOrganicCreature();
            target.Tags["Player"] = "";
            var source = MakeCreature();
            var probe = new TickProbe { Heal = heal, ExtraDamage = !heal };
            source.AddPart(probe);
            Effect effect = Tick(kind, source);
            Assert.True(target.ApplyEffect(effect, source));
            int roll = kind == "fire" ? new Random(17).Next(5, 13) : 5;
            RunTick(effect, target, null);
            Assert.AreEqual(1, probe.Dealt);
            Assert.AreEqual(100 - roll + (heal ? 2 : -2), target.GetStatValue("Hitpoints"));
            ExpectTick(kind, roll);
        }

        [TestCase("Poison", 0)] [TestCase("Steam", 5)]
        public void PeriodicDamage_OnlyLingeringPoisonHasItsOwnReportOutsideTheMatchingCloud(string gas, int expected)
        {
            var zone = new Zone("gas-report"); var patient = MakeOrganicCreature();
            patient.SetTag("Player"); patient.AddPart(new PhysicsPart()); zone.AddEntity(patient, 4, 5);
            var cloud = new Entity { ID = "cloud" }; cloud.AddPart(new GasPoolPart { GasType = gas });
            Assert.True(zone.AddEntity(cloud, 4, 5));
            var wound = Tick("poison gas", null);
            RunTick(wound, patient, zone);
            Assert.AreEqual(100 - expected, patient.GetStatValue("Hitpoints"));
            ExpectTick("poison gas", expected > 0 ? (int?)expected : null);
        }

        [TestCase(0, 0)] [TestCase(9, 1)] [TestCase(19, 2)] [TestCase(29, 3)] [TestCase(39, 0)]
        public void PeriodicDamage_ReportsOnlyTheActiveFungalStage(int elapsed, int expected)
        {
            var patient = MakeOrganicCreature(); patient.SetTag("Player");
            var infection = new FungalInfectionEffect { TurnsInfected = elapsed };
            RunTick(infection, patient, null);
            Assert.AreEqual(100 - expected, patient.GetStatValue("Hitpoints"));
            ExpectTick("fungal infection", expected > 0 ? (int?)expected : null);
        }

        [TestCase(0f, 0)] [TestCase(0.5f, 1)] [TestCase(1f, 2)] [TestCase(2f, 4)]
        public void PeriodicDamage_ShockTracksChargeWithoutPromisingStunDamage(float charge, int expected)
        {
            var patient = MakeOrganicCreature(); patient.SetTag("Player");
            RunTick(new ElectrifiedEffect(charge), patient, null);
            Assert.AreEqual(100 - expected, patient.GetStatValue("Hitpoints"));
            ExpectTick("electric shock", expected > 0 ? (int?)expected : null);
        }

        [TestCase(1, 0, true)]
        [TestCase(30, 2, true)]
        [TestCase(30, 2, false)]
        public void PeriodicFire_RespectsStructuralHealthAndHardness(int hp, int hardness, bool visible)
        {
            var zone = new Zone("Hedge");
            var hedge = new Entity { ID = "hedge", BlueprintName = "Hedge" };
            var part = new DestructiblePart { HP = hp, MaxHP = hp, Hardness = hardness };
            hedge.AddPart(part);
            hedge.AddPart(new PhysicsPart());
            hedge.AddPart(new RenderPart { DisplayName = "hedge", Visible = true });
            zone.AddEntity(hedge, 13, 9);
            zone.GetCell(13, 9).IsVisible = visible;
            RunTick(Tick("fire", null), hedge, zone);
            int lost = Math.Min(hp, new Random(17).Next(5, 13) - hardness);
            Assert.AreEqual(hp - lost, Math.Max(0, part.HP));
            ExpectTick("fire", visible ? lost : (int?)null);
        }

        [TestCase("acid", "AcidResistance")]
        [TestCase("fire", "HeatResistance")]
        public void PeriodicDamage_ProtectionGainedAfterApplication(string kind, string stat)
        {
            var target = MakeOrganicCreature();
            target.Tags["Player"] = "";
            var effect = Tick(kind, null);
            Assert.True(target.ApplyEffect(effect));
            target.Statistics[stat] = new Stat { Owner = target, Name = stat, BaseValue = 100, Max = 200 };
            RunTick(effect, target, null);
            Assert.AreEqual(100, target.GetStatValue("Hitpoints"));
            ExpectTick(kind, 0);
        }

        [TestCase("acid")]
        [TestCase("poison")]
        [TestCase("bleed")]
        [TestCase("fire")]
        [TestCase("electric shock")] [TestCase("fungal infection")] [TestCase("poison gas")]
        public void PeriodicDamage_StaleTickCannotAnnounceAnInjury(string kind)
        {
            var target = MakeOrganicCreature();
            target.Tags["Player"] = "";
            target.GetStat("Hitpoints").BaseValue = 0;
            RunTick(Tick(kind, null), target, null);
            Assert.AreEqual(0, target.GetStatValue("Hitpoints"));
            ExpectTick(kind, null);
        }

        [TestCase("electric shock")] [TestCase("fungal infection")] [TestCase("poison gas")]
        public void PeriodicDamage_UnseenOnsetChangeAndRecoveryDoNotIdentifyThePatient(string kind)
        {
            var zone = new Zone("hidden");
            var patient = MakeOrganicCreature();
            patient.GetPart<RenderPart>().DisplayName = "unseen patient";
            zone.AddEntity(patient, 5, 5);
            zone.GetCell(5, 5).IsVisible = false;
            var effect = Tick(kind, null);
            if (effect is FungalInfectionEffect fungus) fungus.TurnsInfected = 9;
            MessageLog.Clear();
            Assert.True(patient.ApplyEffect(effect, null, zone));
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("unseen patient")));
            RunTick(effect, patient, zone);
            Assert.Less(patient.GetStatValue("Hitpoints"), 100);
            effect.OnRemove(patient);
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("unseen patient")));
        }

        private sealed class DeathWitness : Part
        {
            public override string Name => "CauseWitness";
            public int Deaths;
            public Entity Killer;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Died")
                {
                    Deaths++;
                    Killer = e.GetParameter<Entity>("Killer");
                }
                return true;
            }
        }

        [TestCase("bleed", "blood loss")]
        [TestCase("acid", "acid corrosion")]
        [TestCase("poison", "poison")]
        [TestCase("fire", "fire")]
        [TestCase("gas", "poison gas")]
        [TestCase("shock", "electric shock")]
        [TestCase("fungus", "fungal infection")]
        public void FatalAilment_NamesTheActualHitAmidOtherEffects(string kind, string cause)
        {
            var zone = new Zone("MarshDefeat");
            var actor = MakeOrganicCreature(hp: 1);
            actor.ID = "traveler";
            actor.Tags["Player"] = "";
            actor.GetPart<RenderPart>().DisplayName = "you";
            zone.AddEntity(actor, 2, 2);
            var witness = new DeathWitness();
            actor.AddPart(witness);
            Assert.True(actor.ApplyEffect(new RootedEffect(3)));
            Assert.True(actor.ApplyEffect(kind == "acid" ? (Effect)new BleedingEffect() : new AcidicEffect()));
            Effect fatal;
            switch (kind)
            {
                case "gas": fatal = new PoisonedByGasEffect(); break;
                case "shock": fatal = new ElectrifiedEffect(); break;
                case "fungus": fatal = new FungalInfectionEffect { TurnsInfected = 31 }; break;
                default: fatal = Tick(kind, null); break;
            }
            Assert.True(actor.ApplyEffect(fatal));
            RunTick(fatal, actor, zone);
            Assert.AreEqual(1, witness.Deaths);
            Assert.IsNull(witness.Killer);
            Assert.AreEqual(1, MessageLog.GetMessages().FindAll(m => m.Contains("killed by " + cause + "!")).Count);
            string label = kind == "gas" || kind == "shock" || kind == "fungus" ? cause : kind;
            ExpectTick(label, 1);
            var lines = MessageLog.GetMessages();
            int hit = lines.FindIndex(m => m.EndsWith(" 1 " + label + " damage.", StringComparison.Ordinal));
            Assert.GreaterOrEqual(hit, 0);
            Assert.Less(hit, lines.FindIndex(m => m.Contains("killed by ")), string.Join("\n", lines));
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("can move again") || m.Contains("killed by something")));
        }

        [TestCase("near", "observer", "acid")]
        [TestCase("hidden", "acid corrosion", "acid")]
        [TestCase("elsewhere", "acid corrosion", "acid")]
        [TestCase("unseen victim", null, "acid")]
        [TestCase("hidden", "electric shock", "electric shock")]
        [TestCase("near", "observer")]
        [TestCase("hidden", "poison")]
        [TestCase("invisible", "poison")]
        [TestCase("elsewhere", "poison")]
        [TestCase("unseen victim", null)]
        public void FatalAilment_KeepsCreditWithoutGivingAwayTheSource(string placement, string expected, string kind = "poison")
        {
            var zone = new Zone("Death");
            var other = placement == "elsewhere" ? new Zone("Elsewhere") : zone;
            var victim = MakeOrganicCreature(hp: 1);
            var author = MakeCreature();
            victim.ID = "victim";
            author.ID = "author";
            author.GetPart<RenderPart>().DisplayName = "observer";
            author.GetPart<RenderPart>().Visible = placement != "invisible";
            zone.AddEntity(victim, 2, 2);
            other.AddEntity(author, 2, 3);
            zone.GetCell(2, 2).IsVisible = placement != "unseen victim";
            other.GetCell(2, 3).IsVisible = placement != "hidden";
            var witness = new DeathWitness();
            victim.AddPart(witness);
            var fatal = Tick(kind, author);
            Assert.True(victim.ApplyEffect(fatal, author, zone));
            RunTick(fatal, victim, zone);
            Assert.AreSame(author, witness.Killer);
            Assert.AreEqual(1, witness.Deaths);
            var deaths = MessageLog.GetMessages().FindAll(m => m.Contains("killed by "));
            Assert.AreEqual(expected == null ? 0 : 1, deaths.Count);
            if (expected != null) StringAssert.EndsWith("by " + expected + "!", deaths[0]);
            if (placement != "near") Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("observer")));
        }

        [Test]
        public void UnrelatedFatalDamage_NeverGuessesFromActiveConditions()
        {
            var victim = MakeOrganicCreature(hp: 1);
            victim.Tags["Player"] = "";
            Assert.True(victim.ApplyEffect(new AcidicEffect()));
            Assert.True(victim.ApplyEffect(new BleedingEffect()));
            CombatSystem.ApplyDamage(victim, 1, null, null);
            Assert.True(MessageLog.GetMessages().Exists(m => m.Contains("killed by something!")));
        }

        [Test]
        public void NestedLethalReaction_DoesNotInheritTheOuterPoison()
        {
            var victim = MakeOrganicCreature(hp: 6);
            victim.Tags["Player"] = "";
            var source = MakeCreature();
            source.AddPart(new TickProbe { ExtraDamage = true });
            var witness = new DeathWitness();
            victim.AddPart(witness);
            var poison = Tick("poison", source);
            Assert.True(victim.ApplyEffect(poison, source));
            RunTick(poison, victim, null);
            Assert.AreEqual(1, witness.Deaths);
            Assert.IsNull(witness.Killer);
            var lines = MessageLog.GetMessages().FindAll(m => m.Contains("killed by "));
            Assert.AreEqual(1, lines.Count);
            StringAssert.EndsWith("by something!", lines[0]);
        }

        private static Entity MakeCreature(
            int hp = 100,
            int heatResistance = 0,
            int acidResistance = 0,
            int coldResistance = 0,
            int electricResistance = 0)
        {
            var e = new Entity { BlueprintName = "TestCreature" };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat
                { Owner = e, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = hp };
            e.Statistics["Toughness"] = new Stat
                { Owner = e, Name = "Toughness", BaseValue = 10 };
            if (heatResistance != 0)
                e.Statistics["HeatResistance"] = new Stat
                    { Owner = e, Name = "HeatResistance", BaseValue = heatResistance, Min = -100, Max = 200 };
            if (acidResistance != 0)
                SetAcidResistance(e, acidResistance);
            if (coldResistance != 0)
                e.Statistics["ColdResistance"] = new Stat
                    { Owner = e, Name = "ColdResistance", BaseValue = coldResistance, Min = -100, Max = 200 };
            if (electricResistance != 0)
                e.Statistics["ElectricResistance"] = new Stat
                    { Owner = e, Name = "ElectricResistance", BaseValue = electricResistance, Min = -100, Max = 200 };
            e.AddPart(new RenderPart { DisplayName = "test" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static Entity MakeOrganicCreature(int hp = 100, int acidResistance = 0)
        {
            var e = MakeCreature(hp: hp, acidResistance: acidResistance);
            // AcidicEffect.OnTurnStart only damages organic targets.
            e.AddPart(new MaterialPart { MaterialID = "Flesh", MaterialTagsRaw = "Organic" });
            return e;
        }

        private static GameEvent MakeTickContext()
        {
            var ev = GameEvent.New("BeginTakeAction");
            ev.SetParameter("Zone", (object)null);
            return ev;
        }
    }
}
