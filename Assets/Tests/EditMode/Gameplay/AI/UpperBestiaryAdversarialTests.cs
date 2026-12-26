using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// P5 adversarial sweep (ADVERSARIAL_TESTING.md): null boundaries, mid-execution death,
    /// self-reference, probability boundaries, save reach, two actors on one quarry, the
    /// heavy-swing clamp, cured hosts staying cured, and diag for every behaviour.
    /// </summary>
    public sealed class UpperBestiaryAdversarialTests
    {
        DensityCombatFixture f;
        [SetUp] public void Setup() { f = new DensityCombatFixture(); Diag.ResetAll(); Diag.SetChannel("ai", true); }
        [TearDown] public void TearDown() { Diag.SetChannel("ai", false); f.Dispose(); }

        sealed class Rolls : System.Random
        {
            public override int Next(int maxValue) => maxValue - 1;
            public override int Next(int minValue, int maxValue) => maxValue == 11 ? 9 : maxValue - 1;
        }

        Entity Beast(string blueprint, int x, int y)
        {
            var e = f.Factory.CreateEntity(blueprint); e.ID = blueprint + "-" + System.Guid.NewGuid().ToString("N");
            f.Zone.AddEntity(e, x, y);
            var brain = e.GetPart<BrainPart>(); brain.CurrentZone = f.Zone; brain.Rng = new Rolls(); brain.FleeThreshold = 0;
            return e;
        }
        // The player's turn opens at 497 in the yard. Offset 0 gives the
        // listener a turn nine ticks after a step, offset 900 just one.
        sealed class ListenClock : System.IDisposable
        {
            readonly TurnManager prior = TurnManager.Active;
            public readonly TurnManager Turns = new TurnManager();

            public ListenClock(Entity actor, params Entity[] others)
            {
                Set(actor, 1000, others);
            }

            public void Set(Entity actor, int otherEnergy, params Entity[] others)
            {
                var entries = new System.Collections.Generic.List<TurnManager.SavedTurnEntry>
                {
                    new TurnManager.SavedTurnEntry { Entity = actor, Energy = 1000 }
                };
                foreach (var other in others)
                    entries.Add(new TurnManager.SavedTurnEntry { Entity = other, Energy = otherEnergy });
                Turns.RestoreSavedState(497, actor.HasTag("Player"), actor, entries);
            }

            public void Dispose() => typeof(TurnManager).GetProperty("Active").SetValue(null, prior);
        }

        static bool Heard(Entity listener, Entity source, Zone zone)
        {
            Assert.True(listener.GetPart<HuntsBySoundPart>().TryPerceive(source, zone, out bool heard));
            return heard;
        }

        Entity Listener(string name, int x, int y, Entity quarry)
        {
            var listener = Beast(name, x, y);
            var brain = listener.GetPart<BrainPart>();
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(quarry, alertAllies: false);
            brain.Target = null;
            return listener;
        }

        Entity Toss(Entity traveler, string name, int x = 10, int y = 15)
        {
            var item = f.Factory.CreateEntity(name);
            Assert.True(traveler.GetPart<InventoryPart>().AddObject(item));
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(item, x, y, new System.Random(72)), traveler, f.Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.AreEqual((x,y), f.Zone.GetEntityPosition(item));
            return item;
        }

        void Round(ListenClock clock, Entity traveler)
        {
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
        }

        [TestCase("PaleStalker", "TonicFlask")]
        [TestCase("PaleMatriarch", "SlingBall")]
        [TestCase("SandWurm", "Dagger")]
        public void AHardLandingCanDrawAnIdleListenerButNeverRevealsTheThrower(string name, string item)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener(name, 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            clock.Set(traveler, 500, listener);
            Toss(traveler, item);
            Assert.False(Heard(listener, traveler, f.Zone));
            Round(clock, traveler);
            Assert.Null(listener.GetPart<BrainPart>().Target);
            Assert.AreEqual((10, 11), f.Zone.GetEntityPosition(listener));
        }

        [TestCase("DriedMeat", false)]
        [TestCase("TonicFlask", true)]
        [TestCase("MuteStone", false)]
        public void AQuietLandingDoesNotLeadTheListener(string item, bool padded)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            if (padded) Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 10, 15));
            Toss(traveler, item);
            Round(clock, traveler);
            Assert.Null(listener.GetPart<BrainPart>().Target);
            Assert.AreEqual((10,10), f.Zone.GetEntityPosition(listener));
        }

        [Test] public void SearchFollowsAClatterOnlyUntilTheQuarryMovesAgain()
        {
            var traveler = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, traveler);
            var brain = listener.GetPart<BrainPart>();
            using var clock = new ListenClock(traveler, listener);
            clock.Set(traveler, 0, listener);
            Noise.Mark(traveler);
            Round(clock, traveler);
            var hunt = brain.FindGoal<KillGoal>();
            Assert.NotNull(hunt);
            var before = f.Zone.GetEntityPosition(listener);
            Toss(traveler, "TonicFlask", before.x, 15);
            Round(clock, traveler);
            Assert.True(hunt.Searching);
            Assert.AreEqual((before.x, before.y + 1), f.Zone.GetEntityPosition(listener));
            Assert.AreEqual((14, 10), (hunt.LastSeenX, hunt.LastSeenY));
            Assert.Less(hunt.SearchRemaining, KillGoal.MaximumSearchActions);
            Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            Round(clock, traveler);
            Assert.False(hunt.Searching);
            Assert.AreEqual(15, hunt.LastSeenX);
            Assert.Zero(listener.GetPart<HuntsBySoundPart>().ClatterSteps);
        }

        [Test] public void ANoiseIsFiniteAndStaysAtTheLandingEvenWhenTheItemMoves()
        {
            var traveler = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, traveler);
            var far = Listener("PaleStalker", 10, 1, traveler);
            var ears = listener.GetPart<HuntsBySoundPart>();
            using var clock = new ListenClock(traveler, listener, far);
            var flask = Toss(traveler, "TonicFlask");
            Assert.Zero(far.GetPart<HuntsBySoundPart>().ClatterSteps);
            var saved = PartRoundTripHelper.RoundTripEntity(listener).GetPart<HuntsBySoundPart>();
            Assert.AreEqual((10, 15, 3), (saved.ClatterX, saved.ClatterY, saved.ClatterSteps));
            Assert.AreEqual(ears.ClatterTick, saved.ClatterTick);
            Assert.True(f.Zone.MoveEntity(flask, 16, 10));
            for (int i = 0; i < 5; i++) Round(clock, traveler);
            Assert.AreEqual((10,13), f.Zone.GetEntityPosition(listener));
            Assert.AreEqual((10,1), f.Zone.GetEntityPosition(far));
            Assert.Zero(ears.ClatterSteps);
            Assert.Null(listener.GetPart<BrainPart>().Target);
        }

        [TestCase("late")]
        [TestCase("left")]
        [TestCase("stay")]
        [TestCase("calm")]
        public void IneligibleListenersDoNotInvestigateLater(string reason)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, traveler);
            var brain = listener.GetPart<BrainPart>();
            using var clock = new ListenClock(traveler, listener);
            if (reason == "stay") brain.Staying = true;
            if (reason == "calm") brain.PushGoal(new NoFightGoal(5));
            Toss(traveler, "TonicFlask");
            if (reason == "late") clock.Turns.AdvanceClock(90);
            if (reason == "left")
            {
                f.Zone.RemoveEntity(listener);
                Assert.True(f.Zone.AddEntity(listener, 10, 10));
                brain.CurrentZone = f.Zone;
            }
            Round(clock, traveler);
            Assert.AreEqual((10, 10), f.Zone.GetEntityPosition(listener));
            Assert.Zero(listener.GetPart<HuntsBySoundPart>().ClatterSteps);
        }

        [Test, Combinatorial]
        public void HeardStep_BareFeltAndWaitingAtBothTurnOffsets(
            [Values("PaleStalker", "PaleMatriarch")] string name, [Values(0, 900)] int energy,
            [Values("step", "felt", "wait")] string action)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener(name, 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            clock.Set(traveler, energy, listener);
            if (action == "felt") Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 15, 10));
            if (action != "wait") Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            Assert.AreEqual(action == "step", Noise.Recent(traveler, 1));
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
            Assert.AreEqual(507, clock.Turns.TickCount);
            var brain = listener.GetPart<BrainPart>();
            if (action == "step")
            {
                Assert.AreSame(traveler, brain.Target);
                Assert.AreEqual(15, brain.FindGoal<KillGoal>().LastSeenX);
            }
            else
            {
                Assert.IsNull(brain.Target);
                Assert.AreEqual((10, 10), f.Zone.GetEntityPosition(listener));
            }
            Assert.False(Heard(listener, traveler, f.Zone), "The action has finished.");
        }

        [TestCase("PaleStalker")]
        [TestCase("PaleMatriarch")]
        public void HeardStep_SteppingOffFeltReopensAnIdleSearch(string name)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener(name, 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            clock.Set(traveler, 0, listener);
            var brain = listener.GetPart<BrainPart>();
            Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 15, 10));
            Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
            Assert.IsNull(brain.Target);
            Assert.AreEqual(AIState.Idle, brain.CurrentState);
            Assert.True(MovementSystem.TryMove(traveler, f.Zone, 1, 0));
            clock.Turns.EndTurn(traveler, f.Zone);
            Assert.AreSame(traveler, clock.Turns.ProcessUntilPlayerTurn());
            Assert.AreSame(traveler, brain.Target, "Stepping off the strip is audible.");
            Assert.AreEqual(16, brain.FindGoal<KillGoal>().LastSeenX);
            Assert.AreEqual(517, clock.Turns.TickCount);
        }

        [TestCase(1, false)]
        [TestCase(1, true)]
        [TestCase(3, true)]
        public void HeardStep_DoesNotCancelAnOrderedWait(int duration, bool child)
        {
            var traveler = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, traveler);
            using var clock = new ListenClock(traveler, listener);
            var brain = listener.GetPart<BrainPart>();
            var wait = new WaitGoal(duration);
            if (child)
            {
                var parent = new BoredGoal();
                brain.PushGoal(parent);
                parent.PushChildGoal(wait);
            }
            else brain.PushGoal(wait);
            Noise.Mark(traveler);
            Assert.False(wait.Finished());
        }

        [TestCase("bare")]
        [TestCase("swap")]
        [TestCase("transfer")]
        [TestCase("felt")]
        [TestCase("remove")]
        public void HeardStep_NoTrackingAQuietRelocationOrReturn(string via)
        {
            var walker = f.Target(14, 10);
            var listener = Listener("PaleStalker", 10, 10, walker);
            using var clock = new ListenClock(walker, listener);
            Noise.Mark(walker);
            Assert.True(Heard(listener, walker, f.Zone));
            if (via == "swap")
            {
                var second = f.Actor(15, 10);
                Assert.True(f.Zone.TrySwapEntities(walker, second));
            }
            else if (via == "transfer")
            {
                var other = new Zone("elsewhere");
                Assert.True(f.Zone.TryTransferEntityTo(walker, other, 14, 10));
                Assert.True(other.TryTransferEntityTo(walker, f.Zone, 14, 10));
            }
            else if (via == "remove")
            {
                Assert.True(f.Zone.RemoveEntity(walker));
                Assert.True(f.Zone.AddEntity(walker, 14, 10));
            }
            else if (via == "felt")
            {
                Assert.True(f.Zone.AddEntity(f.Factory.CreateEntity("HushStripLaid"), 15, 10));
                Assert.True(MovementSystem.TryMove(walker, f.Zone, 1, 0));
            }
            else Assert.True(f.Zone.MoveEntity(walker, 15, 10));
            Assert.False(Heard(listener, walker, f.Zone));
            Assert.True(f.Zone.MoveEntity(walker, 14, 10));
            Assert.False(Heard(listener, walker, f.Zone));
            Noise.Mark(walker);
            Assert.True(Heard(listener, walker, f.Zone), "A fresh noise still counts, including on felt.");
        }

        [Test] public void HeardStep_HearersHaveIndependentTurnsAndReadsDoNotSpendANoise()
        {
            var walker = f.Target(14, 10);
            var near = Listener("PaleStalker", 10, 10, walker);
            var far = Listener("PaleMatriarch", 27, 10, walker);
            var late = Listener("PaleStalker", 25, 10, walker);
            using var clock = new ListenClock(walker, near, far, late);
            Noise.Mark(walker);
            Noise.Mark(walker);
            Assert.True(f.Zone.MoveEntity(late, 15, 11));
            Assert.False(Heard(late, walker, f.Zone), "Arriving within range after the sound is too late.");
            clock.Set(near, 0, walker, far, late);
            for (int i = 0; i < 3; i++) Assert.True(Heard(near, walker, f.Zone));
            clock.Turns.EndTurn(near, f.Zone);
            Assert.False(Heard(near, walker, f.Zone));
            clock.Turns.AdvanceClock(8);
            Assert.True(Heard(far, walker, f.Zone));
            clock.Turns.AdvanceClock(1200);
            Assert.False(Heard(far, walker, f.Zone), "No old signal after a day away.");
        }

        sealed class SkipListening : Part
        {
            public override string Name => "SkipListening";
            public Entity NewNoise;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "BeginTakeAction") return true;
                if (NewNoise != null) Noise.Mark(NewNoise);
                return false;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HeardStep_AStoppedTurnSpendsOldNoiseButKeepsNewNoise(bool newNoise)
        {
            var source = f.Target(14, 10);
            var hunter = Listener("PaleStalker", 10, 10, source);
            hunter.AddPart(new SkipListening { NewNoise = newNoise ? source : null });
            using var clock = new ListenClock(source, hunter);
            clock.Set(source, 0, hunter);
            Noise.Mark(source);
            clock.Turns.EndTurn(source, f.Zone);
            Assert.AreSame(source, clock.Turns.ProcessUntilPlayerTurn());
            Assert.IsNull(hunter.GetPart<BrainPart>().Target);
            Assert.AreEqual(newNoise, Heard(hunter, source, f.Zone));
        }

        [Test] public void HeardStep_PendingSoundSurvivesTheSaveGraphAndKeepsExactIdentity()
        {
            var quarry = f.Target(14, 10);
            var hunter = Listener("PaleStalker", 10, 10, quarry);
            using var clock = new ListenClock(quarry, hunter);
            Noise.Mark(quarry);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(hunter);
            var source = restored.GetPart<BrainPart>().PersonalEnemies.Single();
            var zone = new Zone(f.Zone.ZoneID);
            Assert.True(zone.AddEntity(restored, 10, 10));
            Assert.True(zone.AddEntity(source, 14, 10));
            clock.Set(restored, 0, source);
            clock.Turns.AdvanceClock(8);
            Assert.True(Heard(restored, source, zone));
            Assert.False(Heard(restored, quarry, zone));
            clock.Turns.EndTurn(restored, zone);
            Assert.False(Heard(restored, source, zone));
        }

        [Test] public void HeardStep_ASecondInaudibleSoundDoesNotRefreshTheOriginal()
        {
            var source = f.Target(14, 10);
            var hunter = Listener("PaleStalker", 10, 10, source);
            using var clock = new ListenClock(source, hunter);
            Noise.Mark(source);
            clock.Turns.AdvanceClock(40);
            Assert.False(Heard(hunter, source, f.Zone));
            Assert.True(f.Zone.MoveEntity(hunter, 30, 10));
            Noise.Mark(source);
            Assert.True(f.Zone.MoveEntity(hunter, 10, 10));
            Assert.False(Heard(hunter, source, f.Zone), "Another listener's sound cannot renew the first.");
        }

        [Test] public void HeardStep_AuthoredHuntersAndAnOrdinaryObserverAtTheSameWall()
        {
            var all = f.Factory.Blueprints.Values.Where(b => b.Parts.ContainsKey("HuntsBySound")).Select(b => b.Name);
            CollectionAssert.AreEquivalent(new[] { "PaleStalker", "PaleMatriarch", "SandWurm" }, all);
            var quarry = f.Actor(14, 10, skills: "");
            var hunter = Listener("PaleStalker", 10, 10, quarry);
            var hound = Listener("BrittleHound", 10, 11, quarry);
            for (int y = 8; y <= 12; y++) f.Wall(12, y);
            using var clock = new ListenClock(quarry, hunter, hound);
            Assert.True(MovementSystem.ForceMoveTo(quarry, f.Zone, 15, 10));
            clock.Turns.AdvanceClock(9);
            Assert.True(AIHelpers.TryGetVisibleTargetCell(hunter, quarry, f.Zone, 10, out var at));
            Assert.AreEqual(15, at.X);
            Assert.False(AIHelpers.TryGetVisibleTargetCell(hound, quarry, f.Zone, 10, out _));
            Assert.True(f.Zone.RemoveEntity(hunter));
            Assert.True(f.Zone.AddEntity(hunter, 10, 10));
            Assert.False(Heard(hunter, quarry, f.Zone));
        }

        [Test] public void HeardStep_OneVisibleContactOfALargeSourceInRangeAndAQuietNeighbor()
        {
            var quarry = f.Target(22, 10);
            f.Zone.RemoveEntity(quarry);
            quarry.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-2,0" });
            Assert.True(f.Zone.AddEntity(quarry, 22, 10));
            var neighbor = f.Actor(14, 10, skills: "");
            var hunter = Listener("PaleStalker", 10, 10, quarry);
            using var clock = new ListenClock(quarry, hunter);
            Noise.Mark(quarry);
            clock.Turns.AdvanceClock(9);
            Assert.True(AIHelpers.TryGetVisibleTargetCell(hunter, quarry, f.Zone, 10, out var contact));
            Assert.AreEqual(20, contact.X);
            Assert.False(Heard(hunter, neighbor, f.Zone));
        }

        static bool Recorded(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "ai", Kind = kind, Limit = 5 }).Records.Any();

        // ════════════════ nulls ════════════════

        [Test] public void Adversarial_NullsAreHarmlessAtEverySeam()
        {
            var bird = Beast("SkySari", 10, 10);
            var stoop = bird.GetPart<StoopPart>();
            Assert.False(stoop.TryAct(null, f.Zone, null, true));
            Assert.False(stoop.TryAct(f.Target(14, 10), null, null, true));
            Assert.False(stoop.AdvancePending(null, null));
            Assert.False(new GrapplePart().TryAct(null, f.Zone, null, true));
            Assert.AreEqual(0, PackHunterPart.FlankHitBonus(null, null, null));
            Assert.AreEqual(0, new ColonyPart().Alarm(null));
            Assert.DoesNotThrow(() => Noise.Mark(null));
            Assert.False(Noise.Recent(null, 1));
            Assert.False(CreatureBehaviors.TryAct(null, null, null, null, true));
            Assert.False(CreatureBehaviors.AdvancePending(null, null, null));
            Assert.IsNull(CreatureBehaviors.Perceives(null, null, null));
            Assert.DoesNotThrow(() => UrquPressure.OnDeath(null, f.Zone));
            Assert.AreEqual(0, UrquPressure.OnZoneEntered(null, f.Zone));
            Assert.DoesNotThrow(() => UrquPressure.Manifest(-5, 999, "test"));
        }

        // ════════════════ mid-execution death ════════════════

        [Test] public void Adversarial_AQuarryThatDiesUnderTheShadowIsNotStruckAgain()
        {
            var bird = Beast("SkySari", 10, 10); var you = f.Target(14, 10); var stoop = bird.GetPart<StoopPart>();
            stoop.TryAct(you, f.Zone, new Rolls(), true);
            you.GetStat("Hitpoints").BaseValue = 0;
            stoop.AdvancePending(f.Zone, new Rolls());
            Assert.DoesNotThrow(() => stoop.AdvancePending(f.Zone, new Rolls()));
            Assert.True(Recorded("StoopMissed"), "a dead quarry is not a hit");
            Assert.False(stoop.IsAloft);
        }

        [Test] public void Adversarial_AGrapplerThatDiesLetsGo()
        {
            var warden = Beast("Riverwarden", 12, 10); var you = f.Target(13, 10);
            var grip = warden.GetPart<GrapplePart>(); grip.Chance = 100;
            grip.TryAct(you, f.Zone, new Rolls(), true);
            var held = you.GetEffect<GrappledEffect>(); Assume.That(held, Is.Not.Null);
            warden.GetStat("Hitpoints").BaseValue = 0;
            held.OnTurnStart(you);
            Assert.True(held.Broken);
            Assert.True(held.AllowMovement(you), "the dead hold nothing");
        }

        [Test] public void Adversarial_TheDeadDoNotAnswerTheColony()
        {
            var you = f.Target(20, 10);
            var a = Beast("PrickleBrowGecko", 21, 10); var dead = Beast("PrickleBrowGecko", 22, 10);
            dead.GetStat("Hitpoints").BaseValue = 0;
            Assert.AreEqual(1, a.GetPart<ColonyPart>().Alarm(you), "only the living rise");
        }

        // ════════════════ self-reference ════════════════

        [Test] public void Adversarial_NothingStoopsGrapplesOrRaisesAColonyAgainstItself()
        {
            var bird = Beast("SkySari", 10, 10);
            Assert.False(bird.GetPart<StoopPart>().TryAct(bird, f.Zone, new Rolls(), true));
            var warden = Beast("Riverwarden", 20, 10);
            Assert.False(warden.GetPart<GrapplePart>().TryAct(warden, f.Zone, new Rolls(), true));
            var gecko = Beast("PrickleBrowGecko", 30, 10);
            Assert.AreEqual(0, gecko.GetPart<ColonyPart>().Alarm(gecko));
        }

        // ════════════════ probability boundaries ════════════════

        [Test] public void Adversarial_ZeroPercentNeverGrabsAHundredAlwaysDoesWithBlood()
        {
            var warden = Beast("Riverwarden", 12, 10); var grip = warden.GetPart<GrapplePart>();
            var you = f.Target(13, 10);
            grip.Chance = 0;
            for (int i = 0; i < 5; i++) Assert.False(grip.TryAct(you, f.Zone, new Rolls(), true));
            Assert.False(you.HasEffect<GrappledEffect>());
            grip.Chance = 100;
            Assert.True(grip.TryAct(you, f.Zone, new Rolls(), true));
            Assert.True(you.HasEffect<GrappledEffect>());
        }

        [Test] public void Adversarial_ASecondGrapplerCannotTakeAQuarryAlreadyHeld()
        {
            var a = Beast("Riverwarden", 12, 10); var b = Beast("Riverwarden", 14, 10); var you = f.Target(13, 10);
            a.GetPart<GrapplePart>().Chance = 100; b.GetPart<GrapplePart>().Chance = 100;
            a.GetPart<GrapplePart>().TryAct(you, f.Zone, new Rolls(), true);
            b.GetPart<GrapplePart>().TryAct(you, f.Zone, new Rolls(), true);
            Assert.AreEqual(a.ID, you.GetEffect<GrappledEffect>().GrapplerId, "the first grip holds");
            Assert.AreEqual(1, you.GetPart<StatusEffectsPart>().GetAllEffects().Count(e => e is GrappledEffect));
        }

        // ════════════════ the heavy swing's clamp ════════════════

        [Test] public void Adversarial_AZeroOrNegativePercentNeverHeals()
        {
            var attacker = f.Actor(10, 10, skills: ""); var target = f.Target(11, 10);
            int hp = target.GetStatValue("Hitpoints");
            CombatSystem.PerformCommittedMeleeAttack(attacker, target, f.Zone, new Rolls(), -300);
            Assert.LessOrEqual(target.GetStatValue("Hitpoints"), hp);
        }

        // ════════════════ two birds, one quarry ════════════════

        [Test] public void Adversarial_TwoShadowsOnOneQuarryAreTwoDives()
        {
            var a = Beast("SkySari", 10, 10); var b = Beast("SkySari", 18, 10); var you = f.Target(14, 10);
            Assert.True(a.GetPart<StoopPart>().TryAct(you, f.Zone, new Rolls(), true));
            Assert.True(b.GetPart<StoopPart>().TryAct(you, f.Zone, new Rolls(), true));
            int hp = you.GetStatValue("Hitpoints");
            for (int i = 0; i < 2; i++) { a.GetPart<StoopPart>().AdvancePending(f.Zone, new Rolls()); b.GetPart<StoopPart>().AdvancePending(f.Zone, new Rolls()); }
            Assert.Less(you.GetStatValue("Hitpoints"), hp);
            Assert.AreEqual(2, DiagQuery.Apply(new DiagQuery.Filter { Category = "ai", Kind = "StoopHit", Limit = 5 }).Records.Count);
        }

        // ════════════════ save reach ════════════════

        [Test] public void Adversarial_EveryBehaviourStateSurvivesASave()
        {
            var warden = Beast("Riverwarden", 12, 10);
            var g = PartRoundTripHelper.RoundTripEntity(warden).GetPart<GrapplePart>();
            Assert.True(g.Drag); Assert.AreEqual(warden.GetPart<GrapplePart>().DrownDamage, g.DrownDamage);
            var gecko = Beast("PrickleBrowGecko", 20, 10); gecko.GetPart<ColonyPart>().LastAlarmTick = 77;
            Assert.AreEqual(77, PartRoundTripHelper.RoundTripEntity(gecko).GetPart<ColonyPart>().LastAlarmTick);
            var stalker = Beast("PaleStalker", 30, 10);
            Assert.NotNull(PartRoundTripHelper.RoundTripEntity(stalker).GetPart<HuntsBySoundPart>());
            var you = f.Target(31, 15); Noise.Mark(you);
            Assert.AreEqual(you.GetIntProperty(Noise.Property), PartRoundTripHelper.RoundTripEntity(you).GetIntProperty(Noise.Property));
        }

        [Test] public void Adversarial_ACuredHostStaysCured()
        {
            var host = Beast("BloomedWarden", 12, 10);
            Assume.That(host.HasEffect<BloomedEffect>());
            host.RemoveEffect(typeof(BloomedEffect));
            host.FireEventAndRelease(GameEvent.New("BeginTakeAction"));
            Assert.False(host.HasEffect<BloomedEffect>(), "the Choir's cure is not undone by the next turn");
            var loaded = PartRoundTripHelper.RoundTripEntity(host);
            loaded.FireEventAndRelease(GameEvent.New("BeginTakeAction"));
            Assert.False(loaded.HasEffect<BloomedEffect>(), "nor by a save");
        }

        // ════════════════ diag ════════════════

        [Test] public void Adversarial_EveryBehaviourIsRecorded()
        {
            var bird = Beast("SkySari", 10, 10); var you = f.Target(14, 10);
            bird.GetPart<StoopPart>().TryAct(you, f.Zone, new Rolls(), true);
            Assert.True(Recorded("StoopMarked"));
            var warden = Beast("Riverwarden", 30, 10); var other = f.Target(31, 10);
            warden.GetPart<GrapplePart>().Chance = 100; warden.GetPart<GrapplePart>().TryAct(other, f.Zone, new Rolls(), true);
            Assert.True(Recorded("Grappled"));
            var gecko = Beast("PrickleBrowGecko", 40, 10); Beast("PrickleBrowGecko", 41, 10);
            gecko.GetPart<ColonyPart>().Alarm(f.Target(42, 12));
            Assert.True(Recorded("ColonyAlarm"));
            var h1 = Beast("BrittleHound", 51, 10); var h2 = Beast("BrittleHound", 49, 10); var quarry = f.Target(50, 10);
            PackHunterPart.FlankHitBonus(h2, quarry, f.Zone);
            Assert.True(Recorded("Flanked"));
        }
    }
}
