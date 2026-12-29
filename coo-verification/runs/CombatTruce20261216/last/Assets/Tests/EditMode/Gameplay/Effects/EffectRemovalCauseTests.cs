using System;
using NUnit.Framework;
using CavesOfOoo.Core;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Pins the contract of <see cref="Effect.LastRemovalCause"/> across the
    /// three known cause paths:
    ///
    ///   1. CAUSE_DURATION_EXPIRED (default) — a non-save effect ticks down
    ///      to Duration=0 via the standard <see cref="Effect.OnTurnEnd"/>.
    ///   2. CAUSE_SAVE_SUCCEEDED — a save-based effect rolls a successful
    ///      save in its OnTurnEnd and sets the cause before Duration=0.
    ///   3. CAUSE_EXTERNAL — a public <see cref="StatusEffectsPart.RemoveEffect"/>
    ///      overload is invoked, tagging the effect with the external cause.
    ///
    /// And pins that the cause flows through to the <c>EffectRemoved</c>
    /// event's <c>Cause</c> parameter so listeners (probes, UI, achievements)
    /// can read it without per-type heuristics.
    /// </summary>
    public class EffectRemovalCauseTests
    {
        [SetUp]
        public void Setup() => MessageLog.Clear();

        // ====================================================================
        // 1. Default: duration-tick removal carries CAUSE_DURATION_EXPIRED
        // ====================================================================

        [Test]
        public void StunnedEffect_OnDurationExpire_CauseIsDurationExpired()
        {
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);

            sep.ApplyEffect(new StunnedEffect(duration: 1));
            Assert.IsTrue(sep.HasEffect<StunnedEffect>());
            Assert.AreEqual(Effect.CAUSE_DURATION_EXPIRED, sep.GetEffect<StunnedEffect>().LastRemovalCause,
                "Default cause should be CAUSE_DURATION_EXPIRED on a fresh effect.");

            FireTurnEnd(entity);

            Assert.IsFalse(sep.HasEffect<StunnedEffect>(),
                "After turn-end with Duration=1, Stunned should be cleaned up.");
            Assert.AreEqual(Effect.CAUSE_DURATION_EXPIRED, probe.LastCapturedCause,
                "EffectRemoved event should carry CAUSE_DURATION_EXPIRED for normal duration ticks.");
        }

        // ====================================================================
        // 2. Save-based removal: BleedingEffect carries CAUSE_SAVE_SUCCEEDED
        // ====================================================================

        [Test]
        public void BleedingEffect_OnSaveSuccess_CauseIsSaveSucceeded()
        {
            // Force a save success by making the target's Toughness so high
            // it always saves, and using a deterministic RNG.
            var entity = MakeEntity(toughness: 50);  // +20 mod
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);

            // SaveTarget=15 vs d20+20 = 21..40 — always >= 15. Save always succeeds.
            sep.ApplyEffect(new BleedingEffect(saveTarget: 15, damageDice: "1d2", rng: new Random(0)));
            Assert.IsTrue(sep.HasEffect<BleedingEffect>());

            FireTurnEnd(entity);

            Assert.IsFalse(sep.HasEffect<BleedingEffect>(),
                "Bleeding should save out on turn-end given Toughness 50 vs DC 15.");
            Assert.AreEqual(Effect.CAUSE_SAVE_SUCCEEDED, probe.LastCapturedCause,
                "EffectRemoved event should carry CAUSE_SAVE_SUCCEEDED when bleeding is saved out.");
        }

        // ====================================================================
        // 3. Counter-check: failing the save → effect persists, no event
        // ====================================================================

        [Test]
        public void BleedingEffect_OnSaveFail_StillBleedingNoRemovalEvent()
        {
            // Make the save impossible: Toughness so low it always fails.
            var entity = MakeEntity(toughness: 1);  // -5 mod
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);

            // SaveTarget=20 vs d20-5 = -4..15 — never >= 20. Save always fails.
            sep.ApplyEffect(new BleedingEffect(saveTarget: 20, damageDice: "1d2", rng: new Random(0)));

            FireTurnEnd(entity);

            Assert.IsTrue(sep.HasEffect<BleedingEffect>(),
                "Bleeding should persist on failed save.");
            Assert.IsNull(probe.LastCapturedCause,
                "EffectRemoved should not fire for a failed save.");
        }

        // ====================================================================
        // 4. External removal: any RemoveEffect overload tags CAUSE_EXTERNAL
        // ====================================================================

        [Test]
        public void RemoveEffectByType_TagsCauseExternal()
        {
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);
            sep.ApplyEffect(new StunnedEffect(duration: 5));

            bool removed = sep.RemoveEffect<StunnedEffect>();

            Assert.IsTrue(removed);
            Assert.AreEqual(Effect.CAUSE_EXTERNAL, probe.LastCapturedCause,
                "Public RemoveEffect<T> should tag the cause as CAUSE_EXTERNAL.");
        }

        [Test]
        public void RemoveEffectByPredicate_TagsCauseExternal()
        {
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);
            sep.ApplyEffect(new StunnedEffect(duration: 5));

            bool removed = sep.RemoveEffect(ef => ef is StunnedEffect);
            Assert.IsTrue(removed);
            Assert.AreEqual(Effect.CAUSE_EXTERNAL, probe.LastCapturedCause);
        }

        [Test]
        public void RemoveEffectByInstance_TagsCauseExternal()
        {
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);
            var stun = new StunnedEffect(duration: 5);
            sep.ApplyEffect(stun);

            bool removed = sep.RemoveEffect(stun);
            Assert.IsTrue(removed);
            Assert.AreEqual(Effect.CAUSE_EXTERNAL, probe.LastCapturedCause);
        }

        // ====================================================================
        // 5. Adversarial: stacking re-application doesn't fire spurious removals
        // ====================================================================

        [Test]
        public void StackingStunned_DoesNotFireRemovalEvent()
        {
            // Stunned.OnStack returns true and extends duration in-place;
            // no removal event should fire because the existing effect
            // wasn't actually removed.
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);

            sep.ApplyEffect(new StunnedEffect(duration: 2));
            sep.ApplyEffect(new StunnedEffect(duration: 3));  // stacks

            Assert.IsTrue(sep.HasEffect<StunnedEffect>());
            Assert.AreEqual(0, probe.RemovalEventCount,
                "Stacking should not fire a spurious EffectRemoved event.");
        }

        // ====================================================================
        // Helpers
        // ====================================================================

        private static Zone PlaceWitnessed(Entity actor, bool visible = true)
        {
            var zone = new Zone("Sill");
            Assert.True(zone.AddEntity(actor, 10, 8));
            var cell = zone.GetCell(10, 8);
            cell.Explored = true;
            cell.IsVisible = visible;
            return zone;
        }

        private static Effect TurnLock(string kind)
        {
            switch (kind)
            {
                case "ice": return new FrozenEffect(.08f);
                case "stun": return new StunnedEffect(1);
                case "paralysis": return new ParalyzedEffect(1);
                case "hibernation": return new HibernatingEffect(1);
                case "sleep": return new AsleepByGasEffect(1);
                case "coat": return new LiquidCoveredEffect("held-breath-lacquer", 2);
                default: throw new ArgumentException(kind);
            }
        }

        [TestCase("ice", "You are frozen!", "You thaw.")]
        [TestCase("stun", "You are stunned!", "You are no longer stunned.")]
        [TestCase("paralysis", "You are paralyzed!", "You are no longer paralyzed.")]
        [TestCase("hibernation", "You enter hibernation.", "You stir from hibernation.")]
        [TestCase("sleep", "You fall asleep.", "You wake up.")]
        [TestCase("coat", "You are coated in held-breath lacquer.", "You are no longer coated in held-breath lacquer.")]
        public void ThawNotice_TurnLocksFollowTheSubjectAtEachEvent(string kind, string start, string end)
        {
            try
            {
                if (kind == "coat")
                    LiquidRegistry.Initialize(System.IO.File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                        "Resources/Content/Data/LiquidDefinitions/held-breath-lacquer.json")));
                foreach (string view in new[] { "player", "seen", "hidden", "invisible", "revealed", "left", "edge" })
                {
                    var actor = MakeEntity();
                    if (view == "player") { actor.SetTag("Player"); actor.GetPart<RenderPart>().DisplayName = "you"; }
                    if (view == "edge") actor.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
                    if (view == "invisible") actor.GetPart<RenderPart>().Visible = false;
                    var zone = PlaceWitnessed(actor, view != "hidden" && view != "revealed" && view != "edge");
                    if (view == "edge") zone.GetCell(11, 8).IsVisible = zone.GetCell(11, 8).Explored = true;
                    var effects = actor.GetPart<StatusEffectsPart>();
                    var effect = TurnLock(kind);
                    int prior = actor.GetStat("DV").Penalty;
                    MessageLog.Clear();
                    Assert.True(effects.ApplyEffect(effect), view);
                    Assert.True(effects.IsActionBlocked(), view);
                    Assert.AreEqual(view == "hidden" || view == "invisible" || view == "revealed" ? 0 : 1, MessageLog.Count, view);
                    if (view == "player") Assert.AreEqual(start, MessageLog.GetLast());
                    if (view == "left" || view == "revealed") zone.GetCell(10, 8).IsVisible = view == "revealed";
                    MessageLog.Clear();
                    Assert.True(effects.RemoveEffect(effect), view);
                    Assert.False(effects.IsActionBlocked(), view);
                    Assert.AreEqual(prior, actor.GetStat("DV").Penalty, view);
                    Assert.AreEqual(view == "hidden" || view == "invisible" || view == "left" ? 0 : 1, MessageLog.Count, view);
                    if (view == "player") Assert.AreEqual(end, MessageLog.GetLast());
                    if (kind == "ice" && view == "seen") Assert.AreEqual("fighter thaws.", MessageLog.GetLast());
                }
            }
            finally { if (kind == "coat") LiquidRegistry.ResetForTests(); }
        }

        [TestCase(true)] [TestCase(false)]
        public void ThawNotice_NaturalAndActiveThawDoNotReleaseASecondLock(bool byHeat)
        {
            var actor = MakeEntity();
            actor.SetTag("Player");
            actor.GetPart<RenderPart>().DisplayName = "you";
            var effects = actor.GetPart<StatusEffectsPart>();
            var ice = new FrozenEffect(.05f);
            Assert.True(effects.ApplyEffect(new ParalyzedEffect(3)));
            Assert.True(effects.ApplyEffect(ice));
            MessageLog.Clear();
            if (byHeat) ice.Thaw(.2f, "heat"); else FireTurnEnd(actor);
            Assert.False(effects.HasEffect<FrozenEffect>());
            Assert.True(effects.IsActionBlocked());
            CollectionAssert.AreEqual(new[] { "You thaw." }, MessageLog.GetMessages());
        }

        [TestCase(true, true)] [TestCase(true, false)] [TestCase(false, true)] [TestCase(false, false)]
        public void ThawNotice_OnlyYourOwnCarriedOrWornObjectsReport(bool player, bool worn)
        {
            var actor = MakeEntity();
            if (player) actor.SetTag("Player");
            PlaceWitnessed(actor);
            var inv = new InventoryPart();
            actor.AddPart(inv);
            var item = new Entity { ID = "pack-flask" };
            item.AddPart(new RenderPart { DisplayName = "flask" });
            var physics = new PhysicsPart();
            item.AddPart(physics);
            if (worn) { inv.EquippedItems["Back"] = item; physics.Equipped = actor; }
            else { inv.Objects.Add(item); physics.InInventory = actor; }
            MessageLog.Clear();
            var ice = new FrozenEffect();
            ice.OnApply(item);
            ice.OnRemove(item);
            Assert.AreEqual(player ? 2 : 0, MessageLog.Count);
            inv.EquippedItems.Clear();
            inv.Objects.Clear();
            MessageLog.Clear();
            ice.OnRemove(item);
            Assert.Zero(MessageLog.Count, "Stale custody must not expose an item.");
        }

        [TestCase(false, false)] [TestCase(false, true)]
        [TestCase(true, false)] [TestCase(true, true)]
        public void RecoveryMessageNamesTheActorAndDistinguishesARecoveryRoll(bool player, bool stunned)
        {
            var actor = MakeEntity(toughness: 50);
            if (player) { actor.SetTag("Player"); actor.GetPart<RenderPart>().DisplayName = "You"; }
            else PlaceWitnessed(actor);
            var statuses = actor.GetPart<StatusEffectsPart>();
            int dodge = actor.GetStat("DV").Value;
            Effect effect = stunned ? (Effect)new StunnedEffect(duration: 4, saveTarget: 1)
                : new BleedingEffect(saveTarget: 1);
            Assert.True(statuses.ApplyEffect(effect));
            FireTurnEnd(actor);
            Assert.AreEqual(Effect.CAUSE_SAVE_SUCCEEDED, effect.LastRemovalCause);
            Assert.AreEqual(dodge, actor.GetStat("DV").Value);
            string expected = stunned ? (player ? "You shake off the stun." : "fighter shakes off the stun.")
                : (player ? "You stop bleeding naturally." : "fighter stops bleeding naturally.");
            Assert.AreEqual(expected, MessageLog.GetLast());
        }

        [TestCase(false)] [TestCase(true)]
        public void ExplicitCureAndNaturalDurationKeepOrdinaryRemovalText(bool stunned)
        {
            var actor = MakeEntity();
            PlaceWitnessed(actor);
            var statuses = actor.GetPart<StatusEffectsPart>();
            Effect effect = stunned ? (Effect)new StunnedEffect(duration: 2, saveTarget: 1)
                : new BleedingEffect(saveTarget: 1);
            Assert.True(statuses.ApplyEffect(effect));
            Assert.True(statuses.RemoveEffect(effect));
            Assert.AreEqual(Effect.CAUSE_EXTERNAL, effect.LastRemovalCause);
            Assert.AreEqual(stunned ? "fighter is no longer stunned." : "fighter stops bleeding.", MessageLog.GetLast());
            Assert.True(statuses.ApplyEffect(new StunnedEffect(duration: 1)));
            FireTurnEnd(actor);
            Assert.AreEqual("fighter is no longer stunned.", MessageLog.GetLast());
        }

        private static System.Collections.Generic.IEnumerable<TestCaseData> OnsetMessages()
        {
            // Include the observed-only and indirect reports as well as the
            // ordinary status lines. A quiet survivor fails the positive control.
            foreach (var factory in new Func<Effect>[]
            {
                () => new AcidicEffect(), () => new AsleepByGasEffect(),
                () => new BerserkEffect(), () => new BleedingEffect(),
                () => new BloomedEffect(), () => new BrokenEffect(),
                () => new BurningEffect(), () => new CharredEffect(),
                () => new CoatedInPlasmaEffect(), () => new ConfusedEffect(),
                () => new ElectrifiedEffect(), () => new FrozenEffect(),
                () => new FungalInfectionEffect(), () => new GrappledEffect(),
                () => new HearthAuraEffect(), () => new HibernatingEffect(),
                () => new HobbledEffect(), () => new HookedEffect(),
                () => new LiquidCoveredEffect("oil", 10), () => new PaperSkinEffect(),
                () => new ParalyzedEffect(), () => new ParchedEffect(),
                () => new PoisonedByGasEffect(), () => new PoisonedEffect(),
                () => new RecruitedEffect(MakeEntity()), () => new RootedEffect(),
                () => new ScaldingVeilEffect(), () => new ShatterArmorEffect(),
                () => new SmolderingEffect(), () => new SteamEffect(),
                () => new StoneskinEffect(), () => new StunnedEffect(),
                () => new TonicStatSurgeEffect("Strength", 1), () => new UnderTheClothEffect(),
                () => new WeakenedEffect(), () => new WellRestedEffect(),
                () => new WetEffect(), () => new WitnessedEffect(),
            })
                yield return new TestCaseData(factory).SetName("AfterDeathOnset_" + factory().ClassName);
        }

        [TestCaseSource(nameof(OnsetMessages))]
        public void AFinalHitDoesNotAnnounceANewConditionOnItsDeadOwner(Func<Effect> factory)
        {
            foreach (bool dead in new[] { false, true })
            {
                var target = MakeEntity();
                target.SetTag("Player");
                target.Statistics["Strength"] = new Stat { Name = "Strength", Owner = target, BaseValue = 14 };
                target.AddPart(new BrainPart());
                if (dead)
                {
                    CombatSystem.HandleDeath(target, null, null);
                    Assert.True(CombatSystem.IsDeathHandled(target));
                    // A modifier or late callback is not a resurrection.
                    target.GetStat("Hitpoints").Bonus = 4;
                }
                var effect = factory();
                effect.Owner = target;
                MessageLog.Clear();
                effect.OnApply(target);
                int liveReports = effect is ElectrifiedEffect ? 2 : 1; // Contact also stuns this creature.
                Assert.AreEqual(dead ? 0 : liveReports, MessageLog.Count,
                    (dead ? "defeated" : "living") + " subject: " + MessageLog.GetLast());
            }
        }

        [Test]
        public void ALastHitDoesNotSilenceWitnessesOrGroundItemsOrSkipEffectWork()
        {
            var zone = new Zone("Gleaners");
            var fallen = MakeEntity();
            var witness = MakeEntity();
            witness.ID = "dog";
            witness.GetPart<RenderPart>().DisplayName = "dog";
            witness.AddPart(new BrainPart { CurrentZone = zone });
            var item = new Entity { ID = "crate" };
            item.AddPart(new RenderPart { DisplayName = "crate" });
            item.AddPart(new PhysicsPart());
            Assert.True(zone.AddEntity(fallen, 8, 8));
            Assert.True(zone.AddEntity(witness, 7, 8));
            Assert.True(zone.AddEntity(item, 8, 8));
            zone.GetCell(8, 8).IsVisible = zone.GetCell(7, 8).IsVisible = true;
            CombatSystem.HandleDeath(fallen, null, zone);
            MessageLog.Clear();
            int prior = fallen.GetStat("DV").Penalty;
            new HobbledEffect().OnApply(fallen);
            Assert.AreNotEqual(prior, fallen.GetStat("DV").Penalty);
            new RootedEffect().OnApply(fallen);
            new WitnessedEffect().OnApply(witness);
            new BrokenEffect().OnApply(item);
            new BurningEffect().OnApply(item);
            CollectionAssert.AreEqual(new[] { "dog looks shaken.", "crate is broken!", "crate catches fire!" },
                MessageLog.GetMessages());
        }

        [Test]
        public void ObservedOnsetsStayQuietWhenHiddenOrReportedAfterDeath()
        {
            var zone = new Zone("Bank");
            var target = MakeEntity();
            Assert.True(zone.AddEntity(target, 5, 5));
            var cell = zone.GetCell(5, 5);
            var coat = new LiquidCoveredEffect("oil", 2);
            MessageLog.Clear();
            cell.IsVisible = false;
            coat.OnApply(target);
            new WetEffect().OnApply(target);
            new AsleepByGasEffect().OnApply(target);
            new BurningEffect().OnApply(target);
            Assert.Zero(MessageLog.Count);
            cell.IsVisible = true;
            coat.OnApply(target);
            Assert.AreEqual(1, MessageLog.Count);
            target.SetTag("Player");
            CombatSystem.HandleDeath(target, null, zone);
            MessageLog.Clear();
            coat.OnApply(target);
            Assert.Zero(MessageLog.Count);
        }

        [TestCase(true)] [TestCase(false)]
        public void RepeatedOnsetsStillStackAndOnlyReportOnLiveOwners(bool parched)
        {
            foreach (bool dead in new[] { false, true })
            {
                var actor = MakeEntity();
                var zone = new Zone();
                Assert.True(zone.AddEntity(actor, 4, 5));
                zone.GetCell(4, 5).IsVisible = true;
                if (dead) CombatSystem.HandleDeath(actor, null, zone);
                Effect NewEffect() => parched ? (Effect)new ParchedEffect() : new ShatterArmorEffect();
                var current = NewEffect();
                current.Owner = actor;
                MessageLog.Clear();
                Assert.True(current.OnStack(NewEffect()));
                Assert.AreEqual(dead ? 0 : 1, MessageLog.Count);
                if (parched) Assert.AreEqual(2, ((ParchedEffect)current).Stacks);
                else Assert.AreEqual(2, ((ShatterArmorEffect)current).StackCount);
            }
        }

        [Test]
        public void HiddenThirstStillDeepensWithoutAnnouncingTheActor()
        {
            var actor = MakeEntity();
            var zone = new Zone();
            Assert.True(zone.AddEntity(actor, 4, 5));
            zone.GetCell(4, 5).IsVisible = false;
            MessageLog.Clear();
            Assert.True(actor.ApplyEffect(new ParchedEffect(), null, zone));
            Assert.True(actor.ApplyEffect(new ParchedEffect(), null, zone));
            Assert.AreEqual(2, actor.GetEffect<ParchedEffect>().Stacks);
            Assert.Zero(MessageLog.Count);
        }

        private static System.Collections.Generic.IEnumerable<TestCaseData> ExitMessages()
        {
            // Both branches call the same removal hook, including its stat and item cleanup.
            foreach (var factory in new Func<Effect>[]
            {
                () => new AcidicEffect(),
                () => new AsleepByGasEffect(),
                () => new BerserkEffect(),
                () => new BleedingEffect(),
                () => new BrokenEffect(),
                () => new BurningEffect(),
                () => new CoatedInPlasmaEffect(),
                () => new ConfusedEffect(),
                () => new ElectrifiedEffect(),
                () => new FrozenEffect(),
                () => new FungalInfectionEffect() { PriorToughness = 14 },
                () => new GrappledEffect(),
                () => new HibernatingEffect(),
                () => new HobbledEffect(),
                () => new PaperSkinEffect(),
                () => new ParalyzedEffect(),
                () => new ParchedEffect(),
                () => new PoisonedByGasEffect(),
                () => new PoisonedEffect(),
                () => new RootedEffect(),
                () => new ScaldingVeilEffect(),
                () => new ShatterArmorEffect(),
                () => new SmolderingEffect(),
                () => new StoneskinEffect(),
                () => new StunnedEffect(),
                () => new UnderTheClothEffect(),
                () => new WeakenedEffect(),
                () => new WellRestedEffect(),
                () => new WetEffect(),
                () => new LiquidCoveredEffect("water", 10),
            })
                yield return new TestCaseData(factory).SetName("DeathCleanup_" + factory().GetType().Name);
        }

        [TestCaseSource(nameof(ExitMessages))]
        public void OwnerDeath_IsNotRecovery(Func<Effect> factory)
        {
            foreach (var cause in new[] { Effect.CAUSE_EXTERNAL, Effect.CAUSE_OWNER_DIED })
            {
                var target = MakeEntity();
                target.Tags["Player"] = "";
                target.Statistics["Strength"] = new Stat { Name = "Strength", Owner = target, BaseValue = 14 };
                Effect status = factory();
                status.Owner = target;
                status.LastRemovalCause = cause;
                MessageLog.Clear();
                status.Remove(target);
                Assert.AreEqual(cause == Effect.CAUSE_OWNER_DIED ? 0 : 1, MessageLog.GetMessages().Count, cause);
            }
        }

        [Test]
        public void DeathCleanup_ReversesStatsAndStillDispatchesEveryRemoval()
        {
            var victim = MakeEntity();
            victim.Tags["Player"] = "";
            var probe = new RemovalCauseProbe();
            victim.AddPart(probe);
            var dv = victim.GetStat("DV");
            int before = dv.Penalty;
            Assert.True(victim.ApplyEffect(new HobbledEffect()));
            Assert.True(victim.ApplyEffect(new RootedEffect()));
            Assert.AreNotEqual(before, dv.Penalty);
            MessageLog.Clear();
            CombatSystem.HandleDeath(victim, null, null);
            Assert.AreEqual(before, dv.Penalty);
            Assert.AreEqual(2, probe.RemovalEventCount);
            Assert.AreEqual(Effect.CAUSE_OWNER_DIED, probe.LastCapturedCause);
            Assert.False(MessageLog.GetMessages().Exists(m => m.Contains("can move again") || m.Contains("recovers")));
        }

        private static Entity MakeEntity(int toughness = 14)
        {
            var e = new Entity { ID = "fighter" };
            e.Tags["Creature"] = "";
            e.Statistics["Hitpoints"] = new Stat
                { Owner = e, Name = "Hitpoints", BaseValue = 100, Min = 0, Max = 100 };
            e.Statistics["Toughness"] = new Stat
                { Owner = e, Name = "Toughness", BaseValue = toughness, Min = 1, Max = 50 };
            e.Statistics["Agility"] = new Stat
                { Owner = e, Name = "Agility", BaseValue = 10, Min = 0, Max = 50 };
            e.Statistics["DV"] = new Stat
                { Owner = e, Name = "DV", BaseValue = 0, Min = -50, Max = 50 };
            e.AddPart(new RenderPart { DisplayName = "fighter" });
            e.AddPart(new StatusEffectsPart());
            return e;
        }

        private static void FireTurnEnd(Entity entity)
        {
            // Event ID is "EndTurn", not "TurnEnd" (per StatusEffectsPart.cs:281).
            var ev = GameEvent.New("EndTurn");
            ev.SetParameter("Target", (object)entity);
            entity.FireEvent(ev);
        }

        /// <summary>
        /// Test-only Part: captures EffectRemoved events and exposes the
        /// last received Cause string for assertion.
        /// </summary>
        private class RemovalCauseProbe : Part
        {
            public override string Name => "RemovalCauseProbe";
            public string LastCapturedCause { get; private set; }
            public int RemovalEventCount { get; private set; }

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EffectRemoved")
                {
                    // GetStringParameter reads from the StringParameters dict
                    // (where SetParameter(name, string) writes); the typed
                    // GetParameter<string> only reads Parameters and would
                    // return null even when the Cause is set.
                    LastCapturedCause = e.GetStringParameter("Cause", null);
                    RemovalEventCount++;
                }
                return true;
            }
        }

        // ====================================================================
        // Death / cure-all cleanup must NOT masquerade as natural expiry
        // (live diag-forensics finding, 2026-07-19: a bandit died mid-hit
        // and its stripped effects logged cause=duration_expired with
        // durations still un-ticked, muddying a stun investigation).
        // ====================================================================

        [Test]
        public void DiedEvent_StripsEffects_WithOwnerDiedCause()
        {
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);

            sep.ApplyEffect(new StunnedEffect(duration: 2));
            Assert.IsTrue(sep.HasEffect<StunnedEffect>());

            entity.FireEvent(GameEvent.New("Died"));

            Assert.IsFalse(sep.HasEffect<StunnedEffect>(), "death strips effects");
            Assert.AreEqual(Effect.CAUSE_OWNER_DIED, probe.LastCapturedCause,
                "death cleanup must be labeled owner_died, not duration_expired");
        }

        [Test]
        public void RemoveAllEffects_Direct_DefaultsToExternalCause()
        {
            // The cure-all tonic path: a full strip by an outside agent.
            var entity = MakeEntity();
            var sep = entity.GetPart<StatusEffectsPart>();
            var probe = new RemovalCauseProbe();
            entity.AddPart(probe);

            sep.ApplyEffect(new StunnedEffect(duration: 2));
            sep.RemoveAllEffects();

            Assert.IsFalse(sep.HasEffect<StunnedEffect>());
            Assert.AreEqual(Effect.CAUSE_EXTERNAL, probe.LastCapturedCause,
                "a direct full strip is external, not natural expiry");
        }

    }
}
