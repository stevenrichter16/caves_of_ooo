using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Docs/SYSTEMIC-DEPTH.md §S53. The skills screen sold two attributes that nothing read. A steady mind (Willpower) has its abilities back sooner and throws off sooner what clouds it, whoever's
    /// mind it is. A quick one (Intelligence) gets more skill points out of its levels and more out of whatever it works out. Ten is ordinary, and at ten nothing is different.
    /// </summary>
    public sealed class MindStatTests : BeastFixture
    {
        /// <summary>A technique that always works, so only the wait after it is on trial.</summary>
        public sealed class SteadyProbeSkill : BaseSkillPart
        {
            public int Wait = 30;
            public override string Name => nameof(SteadyProbeSkill);
            public override ActivatedAbilitySpec DeclareActivatedAbility(Entity owner) => new ActivatedAbilitySpec
            { DisplayName = "Probe", Command = "CommandSteadyProbe", Class = "Skills", TargetingMode = AbilityTargetingMode.SelfCentered, Range = 0, Cooldown = Wait };
            public override bool OnCommand(SkillEventContext ctx) => true;
        }
        /// <summary>Something in the mind that nobody would want rid of.</summary>
        sealed class GladEffect : Effect { public override string DisplayName => "glad"; public override int GetEffectType() => TYPE_MENTAL; }

        [TearDown] public void Forget() { TileReactionSystem.ResetForTests(); BrewRuleRegistry.ResetForTests(); while (MessageLog.HasPendingAnnouncement) MessageLog.ConsumeAnnouncement(); }

        void Will(int score) => Actor.GetStat("Willpower").BaseValue = score;
        void Wit(int score) => Actor.GetStat("Intelligence").BaseValue = score;
        int Points => Actor.GetStatValue("SP");
        int XP => Actor.GetStat("Experience").BaseValue;
        SkillsPart Skills => Actor.GetPart<SkillsPart>();
        ActivatedAbility Learn(BaseSkillPart skill) { Assert.True(Skills.AddSkill(skill)); return Actor.GetPart<ActivatedAbilitiesPart>().GetAbility(skill.ActivatedAbilityID); }
        int Use(ActivatedAbility ability, int dx = 0)
        { ability.CooldownRemaining = 0; Assert.True(Skills.TryRouteSkillCommand(ability.Command, Zone, new System.Random(5), dx, 0)); return ability.CooldownRemaining; }
        static void EndTurns(Entity who, int turns) { for (int i = 0; i < turns; i++) who.FireEventAndRelease(GameEvent.New("EndTurn")); }
        void LevelTo(int level)
        {
            Actor.GetStat("Experience").BaseValue += ProgressionCurve.CumulativeXPToReach(level) - ProgressionCurve.CumulativeXPToReach(Actor.GetStatValue("Level"));
            LevelingSystem.CheckLevelUp(Actor, Zone); Assert.AreEqual(level, Actor.GetStatValue("Level"));
        }
        static List<Diag.Entry> Records(string category, string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = category, Kind = kind, Limit = 20 }).Records.ToList();

        // ── Willpower: abilities ─────────────────────────────────────────

        [TestCase(10, 30)] [TestCase(14, 24)] [TestCase(16, 21)] [TestCase(20, 15)]
        public void ASteadyMindHasItsAbilitiesBackSooner(int will, int wait)
        { Will(will); var probe = Learn(new SteadyProbeSkill()); Assert.AreEqual(wait, Use(probe)); Assert.AreEqual(30, probe.MaxCooldown); Assert.AreEqual(will > 10 ? 1 : 0, Records("skill", "RecoveryShortened").Count); }

        [Test] public void EveryPointCountsBecauseFractionsCarryOver()
        {
            Will(11); var probe = Learn(new SteadyProbeSkill { Wait = 10 }); CollectionAssert.AreEqual(new[] { 10, 9, 10, 9 }, new[] { Use(probe), Use(probe), Use(probe), Use(probe) });
            Will(10); CollectionAssert.AreEqual(new[] { 10, 10, 10 }, new[] { Use(probe), Use(probe), Use(probe) });
        }

        [Test] public void NoMindIsSoSteadyThatThereIsNoWait()
        {
            Will(50); Assert.AreEqual(75, Willpower.Percent(Actor)); Assert.AreEqual(25, Willpower.Shorten(Actor, 100));
            for (int i = 0; i < 40; i++) { Assert.AreEqual(1, Willpower.Shorten(Actor, 1)); Assert.GreaterOrEqual(Willpower.Shorten(Actor, 2), 1); }
            Assert.AreEqual(0, Willpower.Shorten(Actor, 0)); Assert.AreEqual(Effect.DURATION_INDEFINITE, Willpower.Shorten(Actor, Effect.DURATION_INDEFINITE));
            Will(3); Assert.AreEqual(0, Willpower.Percent(Actor)); Assert.AreEqual(100, Willpower.Shorten(Actor, 100)); Assert.AreEqual(100, Willpower.Shorten(null, 100)); Assert.AreEqual(100, Willpower.Shorten(new Entity(), 100));
        }

        [TestCase(10, 27)] [TestCase(20, 14)] public void PracticeAndASteadyMindBothCount(int will, int wait)
        { Will(will); for (int i = 0; i < 20; i++) CombatMomentum.Cast(Actor, "Pyromancy_Kindle", 0); Assert.AreEqual(wait, Use(Learn(new Galvanism_GroundSurge()), 1)); }

        [TestCase(10, 6)] [TestCase(20, 3)] public void ThrowingSkillsAreNoException(int will, int wait)
        {
            Will(will); var target = Beast("CaveBear", 14); Assert.True(Skills.AddSkill("Throwing_MeasuredThrow"));
            Assert.True(ThrowingRules.Prepare(Actor, Carry("Dagger"), Zone, target, Zone.GetEntityCell(target), out string reason), reason); Assert.AreEqual(wait, ThrowingRules.CooldownRemaining(Actor, "Throwing_MeasuredThrow"));
        }

        // ── Willpower: what clouds a mind ────────────────────────────────

        [TestCase("AncientGuardian", 6, 12)] [TestCase("CaveBear", 10, 20)]
        public void WhatCloudsAMindLastsAsLongAsTheMindLetsIt(string blueprint, int dazed, int long20)
        {
            var who = Beast(blueprint, 14); who.ApplyEffect(new ConfusedEffect(10), Actor, Zone); Assert.AreEqual(dazed, who.GetEffect<ConfusedEffect>().Duration);
            who.ApplyEffect(new AsleepByGasEffect(20), Actor, Zone); Assert.AreEqual(long20, who.GetEffect<AsleepByGasEffect>().Duration);
            who.ApplyEffect(new WitnessedEffect(20), Actor, Zone); Assert.AreEqual(long20, who.GetEffect<WitnessedEffect>().Duration);
            Assert.AreEqual(dazed == 6 ? 3 : 0, Records("effect", "WillShortened").Count);
        }

        [Test] public void WillIsNoHelpToABody_AndTakesNothingGoodAway()
        {
            Will(20); Actor.ApplyEffect(new StunnedEffect(10), null, Zone); Actor.ApplyEffect(new GladEffect { Duration = 10 }, null, Zone);
            Assert.AreEqual(10, Actor.GetEffect<StunnedEffect>().Duration); Assert.AreEqual(10, Actor.GetEffect<GladEffect>().Duration);
            Actor.GetPart<StatusEffectsPart>().ForceApplyEffect(new ConfusedEffect(10), null, Zone); Assert.AreEqual(10, Actor.GetEffect<ConfusedEffect>().Duration, "What cannot be resisted is not resisted.");
        }

        [Test] public void AnotherBreathIsResistedLikeTheFirst()
        {
            var guard = Beast("AncientGuardian", 14); guard.ApplyEffect(ConfusedEffect.FromVapor(10), null, Zone); EndTurns(guard, 2); Assert.AreEqual(4, guard.GetEffect<ConfusedEffect>().Duration);
            guard.ApplyEffect(ConfusedEffect.FromVapor(10), null, Zone); Assert.AreEqual(6, guard.GetEffect<ConfusedEffect>().Duration);
        }

        // ── Willpower: seeing it ─────────────────────────────────────────

        [TestCase(10, "You are no longer confused.", "You wake up.")] [TestCase(20, "You shake off the confusion.", "You shake off the sleep and wake up.")]
        public void ItSaysWhetherItPassedOrWasShakenOff(int will, string clear, string awake)
        {
            Will(will); Actor.ApplyEffect(new ConfusedEffect(2), null, Zone); Actor.ApplyEffect(new AsleepByGasEffect(2), null, Zone); MessageLog.Clear(); EndTurns(Actor, 2);
            CollectionAssert.IsSubsetOf(new[] { clear, awake }, Log); Assert.IsEmpty(Notes, "Nobody takes notes on themselves.");
        }

        [Test] public void OnlyWhatRanOutWasShakenOff()
        {
            Will(20); Actor.ApplyEffect(new ConfusedEffect(8), null, Zone); Actor.GetPart<StatusEffectsPart>().RemoveEffect<ConfusedEffect>(); CollectionAssert.Contains(Log, "You are no longer confused.");
            var guard = Beast("AncientGuardian", 14); Hale(guard); guard.ApplyEffect(new AsleepByGasEffect(20), Actor, Zone); CombatSystem.ApplyDamage(guard, new Damage(5), Actor, Zone);
            CollectionAssert.Contains(Log, "ancient guardian wakes up."); Assert.IsEmpty(Notes, Said);
        }

        [Test] public void SeeingItShakenOffIsRememberedOfThatKind()
        {
            const string note = "You notice: the ancient guardian soon shakes off whatever clouds its mind.";
            var guard = Beast("AncientGuardian", 14); guard.ApplyEffect(new ConfusedEffect(5), Actor, Zone); Assert.IsEmpty(Notes, "Not before it happens."); EndTurns(guard, 3);
            CollectionAssert.AreEqual(new[] { "ancient guardian shakes off the confusion.", note }, Log.Where(m => m.Contains("shakes off") || m.StartsWith("You notice")).ToArray());
            guard.ApplyEffect(new AsleepByGasEffect(5), Actor, Zone); EndTurns(guard, 3); CollectionAssert.AreEqual(new[] { note }, Notes); CollectionAssert.Contains(Log, "ancient guardian shakes off the sleep and wakes up.");
            StringAssert.Contains("Seen so far: soon shakes off whatever clouds its mind.", Look(Beast("AncientGuardian", 16)));
        }

        [TestCase("CaveBear", true)] [TestCase("AncientGuardian", false)] public void NothingIsLearnedFromAnOrdinaryMindOrOutOfSight(string blueprint, bool visible)
        { var who = Beast(blueprint, 14); who.GetPart<RenderPart>().Visible = visible; who.ApplyEffect(new ConfusedEffect(5), Actor, Zone); EndTurns(who, 5); Assert.False(who.HasEffect<ConfusedEffect>()); Assert.IsEmpty(Notes); Assert.False(Log.Any(m => m.Contains("shakes off"))); }

        // ── Willpower: calm ──────────────────────────────────────────────

        [TestCase("CaveBear", 50, "cave bear's calm wears off.", 0)] [TestCase("AncientGuardian", 30, "ancient guardian shakes off the calm.", 1)]
        public void CalmLastsAsLongAsTheMindLetsIt_AndItsEndIsSeen(string blueprint, int turns, string end, int notes)
        {
            var who = Beast(blueprint, 14); Hale(who); Use(Learn(new Spellcraft_Calm()), 1); var calm = who.GetPart<BrainPart>().FindGoal<NoFightGoal>(); Assert.AreEqual(turns, calm.Duration);
            for (int i = 0; i < turns; i++) Act(who); Assert.True(who.GetPart<BrainPart>().HasGoal<NoFightGoal>()); Assert.False(Log.Contains(end), "Still calm."); Assert.False(Struck);
            Act(who); Assert.False(who.GetPart<BrainPart>().HasGoal<NoFightGoal>()); Assert.AreEqual(1, Log.Count(m => m == end), Said); Assert.AreEqual(notes, Notes.Length);
        }

        [Test] public void ACalmBrokenByPainSaysOnlyThat()
        {
            var who = Beast("AncientGuardian", 14); Hale(who); Use(Learn(new Spellcraft_Calm()), 1); who.GetPart<BrainPart>().FindGoal<NoFightGoal>().Age = 40; CombatSystem.ApplyDamage(who, new Damage(5), Actor, Zone);
            Assert.AreEqual(1, Log.Count(m => m.Contains("calm breaks")), Said); Assert.False(Log.Any(m => m.Contains("wears off") || m.Contains("shakes off")), Said); Assert.IsEmpty(Notes);
        }

        [Test] public void ATruceThatWasAgreedToIsNobodysSpell()
        {
            var who = Beast("AncientGuardian", 14); Hale(who); who.GetPart<BrainPart>().PushGoal(new NoFightGoal(3)); for (int i = 0; i < 5; i++) Act(who);
            Assert.False(who.GetPart<BrainPart>().HasGoal<NoFightGoal>()); Assert.False(Log.Any(m => m.Contains("calm")), Said); Assert.IsEmpty(Notes);
        }

        // ── who has a will of their own ──────────────────────────────────

        [TestCase("AncientGuardian", 18)] [TestCase("ObsidianBrute", 16)] [TestCase("OldRiverwarden", 16)] [TestCase("Riverwarden", 14)] [TestCase("SkeletalSentry", 14)] [TestCase("CaveBear", 10)] [TestCase("StoneGolem", 10)]
        public void ThoseToldToStandHaveAWill(string blueprint, int will) => Assert.AreEqual(will, Factory.CreateEntity(blueprint).GetStatValue("Willpower"));

        [Test] public void NoEnemyWithSpellsWasMadeQuicker()
            => CollectionAssert.AreEqual(new[] { "PalimpsestEcho" }, Factory.Blueprints.Keys.Where(n => !string.IsNullOrEmpty(n) && Factory.Blueprints[n].Parts.ContainsKey("CombatTactics"))
                .Where(n => { var who = Factory.CreateEntity(n); return who.GetStatValue("Willpower", 10) > 10 && who.GetPart<CombatTacticsPart>().SkillClasses.Length > 0; }).ToArray());

        // ── Intelligence: skill points ───────────────────────────────────

        [TestCase(10, 20, 0)] [TestCase(8, 20, 0)] [TestCase(16, 1, 0)] [TestCase(11, 10, 0)] [TestCase(11, 11, 1)] [TestCase(12, 6, 1)] [TestCase(16, 11, 6)] [TestCase(16, 18, 10)]
        public void APointAboveTenIsWorthASkillPointInTenLevels(int wit, int level, int due) => Assert.AreEqual(due, Learning.SkillPointsDue(wit, level));

        [TestCase(10, 4)] [TestCase(16, 6)] public void AQuickMindLearnsMoreOnTheWay(int wit, int points)
        { Wit(wit); LevelTo(5); Assert.AreEqual(points, Points); Assert.AreEqual(points - 4, Records("progression", "SkillPointsLearned").Sum(r => int.Parse(System.Text.RegularExpressions.Regex.Match(r.PayloadJson, "\"points\":(\\d+)").Groups[1].Value))); }

        [Test] public void RaisingItLatePaysForTheLevelsAlreadyTaken()
        {
            LevelTo(11); Assert.AreEqual(11, Actor.GetStat("Intelligence").BaseValue, "the bonus at six"); Assert.AreEqual(11, Points); Actor.GetStat("AP").BaseValue = 1;
            Assert.True(AttributeAdvancement.TrySpend(Actor, "Intelligence", out _)); Assert.AreEqual(12, Points); Actor.GetStat("AP").BaseValue = 1;
            Assert.True(AttributeAdvancement.TrySpend(Actor, "Willpower", out _)); Assert.AreEqual(12, Points, "Only a quicker mind learns more.");
        }

        [Test] public void EarlyOrLateItComesToTheSame()
        {
            LevelTo(3); AttributeAdvancement.Raise(Actor, "Intelligence", 2); LevelTo(15); int early = Points; var other = Factory.CreateEntity("Player"); Actor = other;
            LevelTo(15); AttributeAdvancement.Raise(Actor, "Intelligence", 2); Assert.AreEqual(early, Points); Assert.AreEqual(14 + Learning.SkillPointsDue(14, 15), Points);
        }

        [Test] public void NothingIsPaidTwice()
        {
            Wit(16); LevelTo(11); int points = Points; LevelingSystem.CheckLevelUp(Actor, Zone); Assert.AreEqual(0, Learning.PayPoints(Actor)); Assert.AreEqual(points, Points);
            var loaded = Reload(Actor); Assert.AreEqual(points, loaded.GetStatValue("SP")); Assert.AreEqual(0, Learning.PayPoints(loaded)); Assert.AreEqual(points, loaded.GetStatValue("SP"));
        }

        [Test] public void SomebodyWithNoSkillsToLearnIsOwedNothing()
        { var elder = Factory.CreateEntity("Elder"); Assert.AreEqual(0, Learning.PayPoints(elder)); Assert.AreEqual(0, Learning.PayPoints(null)); Assert.False(elder.Statistics.ContainsKey("SP")); }

        [TestCase(10, "+1; now 4")] [TestCase(16, "+2 (1 from Intelligence); now 6")] public void TheLevelSaysWhereThePointsCameFrom(int wit, string told)
        {
            Wit(wit); LevelTo(4); while (MessageLog.HasPendingAnnouncement) MessageLog.ConsumeAnnouncement(); LevelTo(5); Assert.True(MessageLog.HasPendingAnnouncement); MessageLog.ConsumeAnnouncementWithPresentation(out _, out var page);
            Assert.AreEqual(told, page.Facts.Single(f => f.Label == "SP gained").Value);
        }

        // ── working something out ────────────────────────────────────────

        static List<string> Tail(string first) { var log = Log; int at = log.FindIndex(m => m.StartsWith(first)); return at < 0 ? log : log.Skip(at).Take(2).ToList(); }
        /// <summary>An ape beats the ground, the player backs off from it, and that is how it is found out.</summary>
        void Boast(int side = 1) { var ape = Beast("JungleApe", 10 + 4 * side); Hale(ape); Act(ape); Go(10 - side); Act(ape); Zone.RemoveEntity(ape); Go(10); }
        void Go(int x) { Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, x, 10)); }

        [TestCase(10, 5)] [TestCase(16, 8)] public void WorkingSomethingOutPaysOnceLikeAFairFight(int wit, int xp)
        {
            Wit(wit); Boast(); CollectionAssert.AreEqual(new[] { "You notice: the jungle ape beats the ground first, and lets anyone go who backs away.", "You gain " + xp + " XP." }, Tail("You notice")); Assert.AreEqual(xp, XP);
            Boast(-1); Assert.AreEqual(xp, XP, "Seen before."); StringAssert.Contains("\"via\":\"lesson\"", Records("progression", "XPAwarded").Single().PayloadJson);
        }

        [TestCase("CaveBat", 1, 5)] [TestCase("CaveBat", 9, 5)] [TestCase("IceWight", 1, 5)] [TestCase("IceWight", 9, 134)] [TestCase("IceWight", 5, 79)]
        public void ALessonIsWorthTheLesserOfTheTwo(string blueprint, int level, int xp)
        {
            Actor.GetStat("Level").BaseValue = level; CreatureLessons.LearnHabit(Beast(blueprint, 14), Zone, "flits").Tell();
            Assert.AreEqual(1, Notes.Length, Said); Assert.AreEqual(xp, XP);
        }

        [Test] public void ABurnTeachesAfterItsOwnLine_AndTheNextOneIsWorthNothing()
        {
            var wight = Beast("IceWight", 14); Hale(wight); void Burn() { var heat = new Damage(10); heat.AddAttribute("Heat"); CombatSystem.ApplyDamage(wight, heat, Actor, Zone); }
            Burn(); CollectionAssert.AreEqual(new[] { "You notice: heat bites deep into the ice wight.", "You gain 5 XP." }, Tail("You notice")); Burn(); Assert.AreEqual(5, XP);
        }

        [Test] public void GroundAndBrewingTeachToo()
        {
            TileReactionSystem.ResetForTests(); TileReactionSystem.Initialize(Data("TileReactions/Reactions.json")); BrewRuleRegistry.ResetForTests(); BrewRuleRegistry.InitializeFromJson(Data("Alchemy/BrewRules.json"));
            void Spark() { Zone.TileState.WriteCoating(12, 10, "water", 20); ZoneTileStateSystem.AddCharge(Zone, 12, 10, 1, Actor); ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor); }
            Spark(); Assert.AreEqual(1, Notes.Length, Said); Assert.AreEqual("You gain 5 XP.", Tail("You notice").Last()); Spark(); Assert.AreEqual(5, XP);
            void Brew() { Carry("ClayFlask"); Assert.True(BrewingService.TryBrew(Actor, Factory, new[] { Carry("FireMoss"), Carry("LampOil") }, out _, out _, out string why), why); }
            Brew(); int found = Log.Count(m => m.StartsWith("Discovery: ")); Assert.Greater(found, 0); Assert.AreEqual(5 + 5 * found, XP); Assert.AreEqual(1, Log.Count(m => m == "You gain " + 5 * found + " XP.") - (found == 1 ? 1 : 0), Said);
            Brew(); Assert.AreEqual(5 + 5 * found, XP);
        }
        static string Data(string file) => File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/" + file));

        [Test] public void ALessonCanBeTheOneThatRaisesALevel()
        { Actor.GetStat("Experience").BaseValue = 114; Boast(); Assert.AreEqual(2, Actor.GetStatValue("Level")); Assert.AreEqual(4, XP); Assert.Less(Log.IndexOf("You gain 5 XP."), Log.FindIndex(m => m.Contains("You advance to level 2"))); }

        [Test] public void SomebodyWhoCannotGainFromItStillNotices()
        { Actor.Statistics.Remove("Experience"); Assert.DoesNotThrow(() => Boast()); Assert.AreEqual(1, Notes.Length); Assert.False(Log.Any(m => m.StartsWith("You gain"))); }

        // ── what the screens say ─────────────────────────────────────────

        [Test] public void TheSheetClaimsNoPenaltyThatIsNotThere()
        {
            Wit(12); var sheet = InventoryScreenData.Build(Actor).PlayerStats.ToDictionary(s => s.Name, s => s.Value); Assert.AreEqual("12", sheet["Intelligence"]); Assert.AreEqual("10", sheet["Willpower"]);
            StringAssert.Contains("(+1)", sheet["Strength"]); StringAssert.Contains("(", sheet["Ego"]);
        }

        [Test] public void TheSkillsScreenSaysWhatEachIsWorthNow()
        {
            Assert.AreEqual("ordinary", AttributeAdvancement.Now(Actor, "Willpower")); Assert.AreEqual("ordinary", AttributeAdvancement.Now(Actor, "Intelligence")); Assert.AreEqual("modifier +1", AttributeAdvancement.Now(Actor, "Strength"));
            Will(13); Assert.AreEqual("15% sooner", AttributeAdvancement.Now(Actor, "Willpower"));
            Wit(12); Assert.AreEqual("20% more from what you work out, no extra skill point yet", AttributeAdvancement.Now(Actor, "Intelligence"));
            Actor.GetStat("Level").BaseValue = 6; Assert.AreEqual("20% more from what you work out, 1 extra skill point so far", AttributeAdvancement.Now(Actor, "Intelligence"));
            Actor.GetStat("Level").BaseValue = 11; Assert.AreEqual("20% more from what you work out, 2 extra skill points so far", AttributeAdvancement.Now(Actor, "Intelligence"));
        }
    }
}
