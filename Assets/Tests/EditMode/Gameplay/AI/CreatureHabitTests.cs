using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Docs/SYSTEMIC-DEPTH.md §S52. Each of the plainest enemies has one habit that can be seen and then used. Most hold only until the creature is hurt.
    /// </summary>
    public sealed class CreatureHabitTests : BeastFixture
    {
        void Go(int x, int y = 10) => Assert.True(Zone.MoveEntity(Actor, x, y));
        void Turns(Entity who, int turns) { for (int i = 0; i < turns; i++) Act(who); }
        bool Leaving(Entity who) => who.GetPart<BrainPart>().HasGoal<SlinkOffGoal>();
        bool Here(Entity item) => Zone.GetEntityCell(item) != null;
        (int, int) At(Entity who) { var c = Zone.GetEntityCell(who); return (c.X, c.Y); }
        void Walls(params (int x, int y)[] at) { foreach (var (x, y) in at) Place("StoneWall", x, y); }
        void Box(int x, int y) { for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) Place("StoneWall", x + dx, y + dy); }

        // ── meat ─────────────────────────────────────────────────────────

        [TestCase("RawMeat")] [TestCase("DriedMeat")] [TestCase("CookedMeat")] [TestCase("LakePerch")] [TestCase("RoastedLakePerch")] [TestCase("SaltCuredPerch")] [TestCase("CreatureCorpse")]
        public void ABearTurnsAsideForMeatEatsItAndGoes(string food)
        {
            var bear = Beast("CaveBear", 18); Hale(bear); var bait = Place(food, 14, 13); Turns(bear, 5); Assert.True(Here(bait), "It takes a while to eat.");
            Turns(bear, 5); Assert.False(Here(bait), Said); Assert.True(Leaving(bear), Said); Assert.False(Struck, Said);
            CollectionAssert.AreEqual(new[] { "You notice: the cave bear turns aside for meat." }, Notes); Assert.AreEqual(1, Told("TurnedAside")); Assert.AreEqual(1, Told("AteBait"));
        }

        [TestCase("BrittleHound")] [TestCase("DesertProwler")] [TestCase("JungleStalker")]
        public void SoDoTheOtherBigHunters(string blueprint)
        { var beast = Beast(blueprint, 18); Hale(beast); var bait = Place("RawMeat", 14, 13); Turns(beast, 10); Assert.False(Here(bait), Said); Assert.False(Struck); }

        [TestCase("Dagger")] [TestCase("Emberwheat")] [TestCase("Bone")]
        public void ABearWantsNothingElse(string other)
        { var bear = Beast("CaveBear", 18); Hale(bear); var thing = Place(other, 14, 13); Assert.AreEqual(1, Nearest(bear, 12)); Assert.True(Struck); Assert.True(Here(thing)); Assert.IsEmpty(Notes); }

        [TestCase("Scorpion")] [TestCase("StoneGolem")] [TestCase("DesertBandit")]
        public void NotEverythingWantsMeat(string blueprint)
        { var who = Beast(blueprint, 16); Hale(who); var bait = Place("RawMeat", 14, 13); Turns(who, 14); Assert.True(Struck, Said); Assert.True(Here(bait)); }

        [Test] public void ItWillNotTakeMeatFromAtYourFeet()
        { var bear = Beast("CaveBear", 16); Hale(bear); var bait = Place("RawMeat", 11, 11); Assert.AreEqual(1, Nearest(bear, 8)); Assert.True(Struck); Assert.True(Here(bait)); Assert.IsEmpty(Notes); }

        [Test] public void OnceHurtItHasNoThoughtForMeat()
        {
            var bear = Beast("CaveBear", 18); Wound(bear); var bait = Place("RawMeat", 14, 13); Assert.AreEqual(1, Nearest(bear, 12)); Assert.True(Struck); Assert.True(Here(bait));
            Assert.AreEqual(1, Log.Count(m => m.Contains("no thought for the raw meat")), Said); Assert.IsEmpty(Notes);
        }

        [Test] public void HurtingItAtItsMealBringsItBackToYou()
        {
            var bear = Beast("CaveBear", 18); Hale(bear); var bait = Place("RawMeat", 14, 13); Turns(bear, 5); StringAssert.Contains("Eating.", Look(bear)); Assert.False(Struck);
            bear.GetStat("Hitpoints").BaseValue--; StringAssert.DoesNotContain("Eating.", Look(bear)); Assert.AreEqual(1, Nearest(bear, 8)); Assert.True(Struck); Assert.True(Here(bait));
        }

        [Test] public void WalkingUpToItAtItsMealIsAskingForIt()
        { var bear = Beast("CaveBear", 18); Hale(bear); Place("RawMeat", 14, 13); Turns(bear, 5); Assert.False(Struck); var at = At(bear); Go(at.Item1 - 1, at.Item2); Act(bear); Assert.True(Struck, Said); }

        [Test] public void ItEatsOneOfAPile()
        { var bear = Beast("CaveBear", 18); Hale(bear); var pile = Place("RawMeat", 14, 13); pile.GetPart<StackerPart>().StackCount = 3; Turns(bear, 10); Assert.AreEqual(2, pile.GetPart<StackerPart>().StackCount); Assert.True(Leaving(bear)); }

        [Test] public void OneHoundsMealDoesNotFeedThePack()
        {
            var first = Beast("BrittleHound", 17); var second = Beast("BrittleHound", 18, 14); Hale(first); Hale(second); Place("RawMeat", 15, 12);
            for (int i = 0; i < 14 && !Struck; i++) { Act(first); Act(second); } Assert.True(Struck, Said); Assert.AreEqual(1, Told("AteBait"));
        }

        [Test] public void APileFeedsThePack()
        {
            var first = Beast("BrittleHound", 17); var second = Beast("BrittleHound", 18, 14); Hale(first); Hale(second); var pile = Place("RawMeat", 15, 12); pile.GetPart<StackerPart>().StackCount = 2;
            for (int i = 0; i < 12; i++) { Act(first); Act(second); } Assert.False(Struck, Said); Assert.AreEqual(2, Told("AteBait"));
        }

        [Test] public void MeatItCannotGetToMeansNothingToIt()
        { var bear = Beast("CaveBear", 18); Hale(bear); Box(14, 14); var bait = Place("RawMeat", 14, 14); Turns(bear, 12); Assert.True(Struck); Assert.True(Here(bait)); }

        [Test] public void MeatBesideAFireStaysThere()
        { var bear = Beast("CaveBear", 18); Hale(bear); Place("Campfire", 14, 15); var bait = Place("RawMeat", 14, 14); Turns(bear, 14); Assert.True(Struck, Said); Assert.True(Here(bait)); }

        [TestCase("Owned")] [TestCase("QuestItem")] [TestCase("NoTake")]
        public void WhatIsSpokenForIsLeftAlone(string tag)
        { var bear = Beast("CaveBear", 18); Hale(bear); var bait = Place("RawMeat", 14, 13); bait.SetTag(tag); Turns(bear, 12); Assert.True(Here(bait)); Assert.True(Struck); }

        [Test] public void ItCanBeLedOntoWhateverLiesUnderTheMeat()
        { var bear = Beast("CaveBear", 18); Hale(bear); Place("RawMeat", 14, 13); Turns(bear, 5); Assert.AreEqual((14, 13), At(bear)); }

        [Test] public void AnAnimalWithNobodyAboutEatsWhatItFinds()
        {
            Go(70, 20); var bear = Beast("CaveBear", 18); Hale(bear); var bait = Place("RawMeat", 22, 12); Turns(bear, 9); Assert.False(Here(bait), Said);
            CollectionAssert.AreEqual(new[] { "You notice: the cave bear turns aside for meat." }, Notes); Assert.False(Leaving(bear), "Nobody to leave alone.");
        }

        [Test] public void AMealSurvivesASave()
        { var bear = Beast("CaveBear", 18); Hale(bear); Place("RawMeat", 14, 13); Turns(bear, 5); int bites = bear.GetPart<DrawnToPart>().Bites; Assert.Greater(bites, 0); Assert.AreEqual(bites, Reload(bear).GetPart<DrawnToPart>().Bites); }

        [Test] public void ARotlingTurnsAsideForTheDeadAndNotForMeat()
        {
            var rotling = Beast("Rotling", 18); Hale(rotling); var meat = Place("RawMeat", 14, 8); var dead = Place("CreatureCorpse", 14, 13); Turns(rotling, 10); Assert.False(Here(dead), Said); Assert.True(Here(meat));
            CollectionAssert.AreEqual(new[] { "You notice: the rotling turns aside for the dead." }, Notes); Assert.False(Struck);
        }

        // ── anything you might drop ──────────────────────────────────────

        [Test] public void AScavengerTakesWhatYouDropAndGoes()
        {
            var thief = Beast("RuinScavenger", 18); Hale(thief); var knife = Place("LongSword", 14, 13); Turns(thief, 6); Assert.False(Here(knife), Said); Assert.False(Struck, Said); Assert.True(Leaving(thief));
            CollectionAssert.AreEqual(new[] { "You notice: the ruin scavenger stops for anything worth picking up." }, Notes); Assert.AreEqual(1, Log.Count(m => m.Contains("makes off with it")), Said);
            var pack = thief.GetPart<InventoryPart>(); Assert.True(pack.Objects.Contains(knife) || pack.EquippedItems.ContainsValue(knife));
            CombatSystem.ApplyDamage(thief, new Damage(9999), Actor, Zone); Assert.True(Here(knife), "It drops what it took.");
        }

        [TestCase("RuinScavenger", "Dagger", true)] [TestCase("RuinScavenger", "Bone", false)] [TestCase("RuinScavenger", "IronKey", false)] [TestCase("SootGremlin", "Dagger", true)] [TestCase("SootGremlin", "Bone", false)]
        [TestCase("MarlbackScrabbler", "Dagger", false)] [TestCase("MarlbackScrabbler", "IronHelmet", true)] [TestCase("MarlbackScrabbler", "RawMeat", false)]
        [TestCase("DirtGnome", "Emberwheat", true)] [TestCase("DirtGnome", "Dagger", false)] [TestCase("DesertBandit", "IronHelmet", false)]
        public void EachHasItsOwnIdeaOfWhatIsWorthTheTrouble(string thief, string item, bool wanted)
        { var who = Beast(thief, 18); Hale(who); var thing = Place(item, 14, 13); Turns(who, 12); Assert.AreEqual(!wanted, Here(thing), Said); Assert.AreEqual(!wanted, Struck, Said); }

        [Test] public void AThiefYouHaveHurtIsNotBoughtOff()
        { var thief = Beast("RuinScavenger", 18); Wound(thief); var knife = Place("LongSword", 14, 13); Turns(thief, 10); Assert.True(Here(knife)); Assert.True(Struck); Assert.AreEqual(1, Log.Count(m => m.Contains("no thought for the ")), Said); }

        [Test] public void WhatItCannotLiftItForgets()
        { var thief = Beast("RuinScavenger", 18); Hale(thief); thief.GetStat("Strength").BaseValue = 1; var thing = Place("LongSword", 14, 13); Turns(thief, 12); Assert.True(Here(thing)); Assert.True(Struck, Said); }

        [Test] public void WhatYouHaveSetUpIsNotLyingAbout()
        {
            var thief = Beast("RuinScavenger", 18); Hale(thief); var hearth = Place("CampHearth", 14, 13); hearth.GetPart<PhysicsPart>().Takeable = false; hearth.SetTag("Owned", "true"); Turns(thief, 12); Assert.True(Here(hearth)); Assert.True(Struck);
        }

        [Test] public void AThiefWithNobodyToRobLeavesThingsLying()
        { Go(70, 20); var thief = Beast("RuinScavenger", 18); Hale(thief); var knife = Place("LongSword", 20, 11); thief.GetPart<BrainPart>().Wanders = false; Turns(thief, 12); Assert.True(Here(knife)); }

        [Test] public void AThiefYouCannotSeeIsNotAnnounced()
        { var thief = Beast("RuinScavenger", 18); Hale(thief); thief.GetPart<RenderPart>().Visible = false; var knife = Place("LongSword", 14, 13); Turns(thief, 6); Assert.False(Here(knife)); Assert.IsEmpty(Log, Said); }

        // ── waiting for you ──────────────────────────────────────────────

        [TestCase("Viper", 2)] [TestCase("GiantSpider", 3)] [TestCase("SariSnake", 1)] [TestCase("MawToad", 1)]
        public void ItLiesStillUntilYouComeClose(string blueprint, int reach)
        {
            var beast = Beast(blueprint, 16); Hale(beast); Assert.AreEqual(6, Nearest(beast, 8)); Assert.False(Struck); Assert.AreEqual(1, Notes.Length, Said); Assert.AreEqual(1, Told("Waits"));
            Go(16 - reach - 1); Assert.AreEqual(reach + 1, Nearest(beast, 4)); Assert.False(Struck);
            Go(16 - reach); Assert.AreEqual(1, Nearest(beast, 4)); Assert.True(Struck, Said);
        }

        [Test] public void AndLetsYouWalkAwayAgain()
        { var viper = Beast("Viper", 12); Hale(viper); Turns(viper, 3); Assert.True(Struck); var at = At(viper); Go(5); MessageLog.Clear(); Turns(viper, 6); Assert.AreEqual(at, At(viper)); Assert.False(Struck); }

        [TestCase("Viper")] [TestCase("GiantSpider")] [TestCase("SariSnake")]
        public void HurtingItFromAfarBringsItToYou(string blueprint)
        {
            var beast = Beast(blueprint, 16); Hale(beast); Turns(beast, 4); Assert.AreEqual(6, Gap(beast, Actor)); beast.GetStat("Hitpoints").BaseValue--; Assert.AreEqual(1, Nearest(beast, 8)); Assert.True(Struck);
            Assert.AreEqual(1, Log.Count(m => m.Contains("done waiting")), Said);
        }

        [Test] public void AMawToadNeverComesAfterAnyone()
        {
            var toad = Beast("MawToad", 16); Hale(toad); Turns(toad, 4); CollectionAssert.AreEqual(new[] { "You notice: the maw-toad waits for prey to come within reach." }, Notes);
            Wound(toad); Assert.Greater(Nearest(toad, 3), 6, "Hurt from out of its reach, it makes itself scarce."); Assert.False(Struck);
        }

        [Test] public void ASariSnakeDoesNotFlee()
        { var snake = Beast("SariSnake", 11); snake.GetStat("Hitpoints").BaseValue = 1; Turns(snake, 6); Assert.AreEqual(1, Gap(snake, Actor)); Assert.True(Struck); var viper = Beast("Viper", 9); viper.GetStat("Hitpoints").BaseValue = 1; Turns(viper, 6); Assert.Greater(Gap(viper, Actor), 1); }

        [Test] public void OneYouCannotSeeWaitsWithoutAWord()
        { var viper = Beast("Viper", 16); Hale(viper); viper.GetPart<RenderPart>().Visible = false; Turns(viper, 8); Assert.AreEqual(6, Gap(viper, Actor)); Assert.IsEmpty(Log, Said); }

        [Test] public void OneOfYourOwnDoesNotWait()
        {
            Go(40, 20); var viper = Beast("Viper", 16); Hale(viper); var foe = Beast("DesertBandit", 20); Hale(foe); viper.GetPart<BrainPart>().PartyLeader = Actor; viper.GetPart<BrainPart>().SetPersonallyHostile(foe);
            viper.GetPart<BrainPart>().PushGoal(new KillGoal(foe)); Turns(viper, 3); Assert.AreEqual(1, Gap(viper, foe));
        }

        // ── a hunter that hangs back ─────────────────────────────────────

        [Test] public void AProwlerKeepsItsDistanceWhileYouAreWell()
        {
            var prowler = Beast("DesertProwler", 20); Hale(prowler); Assert.AreEqual(5, Nearest(prowler, 14)); Assert.False(Struck); CollectionAssert.AreEqual(new[] { "You notice: the desert prowler follows at a distance." }, Notes);
            StringAssert.Contains("Keeping its distance.", Look(prowler)); Go(5); Assert.AreEqual(5, Nearest(prowler, 10), "It follows.");
        }

        [Test] public void AndComesInWhenYouAreNot()
        { var prowler = Beast("DesertProwler", 20); Hale(prowler); Turns(prowler, 8); Assert.False(Struck); Actor.GetStat("Hitpoints").BaseValue = 2900; Assert.AreEqual(1, Nearest(prowler, 6)); Assert.True(Struck); }

        [Test] public void OrWhenYouGoToMeetIt()
        { var prowler = Beast("DesertProwler", 16); Hale(prowler); Turns(prowler, 4); Assert.False(Struck); var at = At(prowler); Go(at.Item1 - 3); Assert.AreEqual(1, Nearest(prowler, 4)); Assert.True(Struck); }

        [Test] public void AProwlerThatGetsNoChanceLosesInterest()
        { var prowler = Beast("DesertProwler", 16); Hale(prowler); Turns(prowler, 36); Assert.True(Leaving(prowler), Said); Assert.False(Struck); Assert.AreEqual(1, Log.Count(m => m.Contains("lets you be")), Said); }

        [Test] public void AStalkerStopsWheneverYouStop()
        {
            var stalker = Beast("JungleStalker", 18); Hale(stalker); Act(stalker); int gap = Gap(stalker, Actor); Assert.AreEqual(gap, Nearest(stalker, 10)); Assert.False(Struck); StringAssert.Contains("Standing still, as you are.", Look(stalker));
            CollectionAssert.AreEqual(new[] { "You notice: the jungle stalker pauses when its prey stops." }, Notes);
            Go(9); Act(stalker); Assert.AreEqual(gap, Gap(stalker, Actor), "One step each."); Go(10); Act(stalker); Assert.Less(Gap(stalker, Actor), gap);
        }

        [Test] public void UnlessItIsAlreadyBesideYou()
        { var stalker = Beast("JungleStalker", 11); Hale(stalker); Turns(stalker, 3); Assert.True(Struck); }

        // ── its own ground ───────────────────────────────────────────────

        [TestCase("SkeletalSentry", 6)] [TestCase("SunStriker", 3)]
        public void ItWillNotFollowYouFarFromItsGround(string blueprint, int beat)
        {
            var guard = Beast(blueprint, 10 + beat); Hale(guard); var post = At(guard); Assert.AreEqual(1, Nearest(guard, 8)); Assert.True(Struck);
            Go(10 - 2); MessageLog.Clear(); Turns(guard, beat + 1); Assert.AreEqual(post, At(guard), "It goes back."); Assert.False(Struck); Assert.AreEqual(1, Notes.Length, Said);
            StringAssert.Contains("Keeping to its own ground.", Look(guard)); Go(11); Assert.AreEqual(1, Nearest(guard, 8)); Assert.True(Struck, "Come back and so does it.");
        }

        [Test] public void AGuardHurtFromBeyondItsGroundLeavesIt()
        { var guard = Beast("SkeletalSentry", 18); Hale(guard); Turns(guard, 5); Assert.AreEqual(8, Gap(guard, Actor)); guard.GetStat("Hitpoints").BaseValue--; Assert.AreEqual(1, Nearest(guard, 9)); Assert.True(Struck); Assert.AreEqual(1, Log.Count(m => m.Contains("leaves its ground")), Said); }

        [Test] public void AGuardWithNobodyAboutStandsWhereItWasPut()
        { Go(70, 20); var guard = Beast("SkeletalSentry", 18); for (int i = 0; i < 40; i++) { Act(guard); Assert.AreEqual((18, 10), At(guard)); } }

        // ── the rest ─────────────────────────────────────────────────────

        [Test] public void ABatBitesAndIsGone()
        {
            var bat = Beast("CaveBat", 11); Hale(bat); int bites = 0; bool last = false;
            for (int i = 0; i < 12; i++) { MessageLog.Clear(); Act(bat); if (Struck) { Assert.False(last, "Two bites running."); bites++; } last = Struck; Assert.AreEqual(i % 2 == 1 ? 2 : 1, Gap(bat, Actor)); }
            Assert.AreEqual(6, bites); Assert.AreEqual(1, Actor.Properties.Values.Count(v => v.Contains("flits")));
        }

        [Test] public void ItComesBackOnlyToWhereYouStillAre()
        { var bat = Beast("CaveBat", 11); Hale(bat); Turns(bat, 2); Assert.AreEqual(2, Gap(bat, Actor)); Go(6); MessageLog.Clear(); Act(bat); Assert.False(Struck); Assert.AreEqual(5, Gap(bat, Actor)); }

        [Test] public void ACorneredBatJustBites()
        { var bat = Beast("CaveBat", 12); Hale(bat); Go(11); Box(12, 10 + 0); int bites = 0; for (int i = 0; i < 4; i++) { MessageLog.Clear(); Act(bat); if (Struck) bites++; } Assert.AreEqual(4, bites); }

        [Test] public void AnApeBeatsTheGroundBeforeItDecides()
        {
            var ape = Beast("JungleApe", 16); Hale(ape); Turns(ape, 3); Assert.AreEqual(4, Gap(ape, Actor)); Assert.AreEqual(1, Log.Count(m => m.Contains("beats the ground")), Said); StringAssert.Contains("Beating the ground.", Look(ape));
            Act(ape); Act(ape); Assert.AreEqual(4, Gap(ape, Actor)); Assert.False(Struck); Assert.AreEqual(1, Nearest(ape, 5)); Assert.True(Struck, Said); Assert.AreEqual(1, Log.Count(m => m.Contains("charges")), Said);
        }

        [Test] public void AnApeLetsGoWhoeverBacksAway()
        {
            var ape = Beast("JungleApe", 14); Hale(ape); Act(ape); Go(9); Act(ape); Assert.True(Leaving(ape), Said); Turns(ape, 10); Assert.False(Struck);
            CollectionAssert.AreEqual(new[] { "You notice: the jungle ape beats the ground first, and lets anyone go who backs away." }, Notes);
        }

        [Test] public void WhatItDoesToSomebodyElseIsNotSaidOfYou()
        {
            Go(40, 20); var ape = Beast("JungleApe", 14); Hale(ape); var foe = Beast("DesertBandit", 11); Hale(foe); ape.GetPart<BrainPart>().SetPersonallyHostile(foe); ape.GetPart<BrainPart>().PushGoal(new KillGoal(foe));
            Act(ape); Assert.True(Zone.MoveEntity(foe, 9, 10)); Act(ape); Assert.True(Log.Any(m => m.Contains("looks desert bandit in the eye")), Said); Assert.True(Log.Any(m => m.Contains("lets desert bandit go")), Said); Assert.False(Log.Any(m => m.Contains("you ")), Said);
        }

        [Test] public void AnApeTakesAStepCloserForAnAnswer()
        { var ape = Beast("JungleApe", 14); Hale(ape); Act(ape); Go(11); Act(ape); Assert.AreEqual(2, Gap(ape, Actor)); Assert.AreEqual(1, Log.Count(m => m.Contains("charges")), Said); }

        [Test] public void AHurtApeDoesNotWarnAnybody()
        { var ape = Beast("JungleApe", 14); Wound(ape); Act(ape); Assert.AreEqual(3, Gap(ape, Actor)); Assert.False(Log.Any(m => m.Contains("beats the ground"))); }

        [Test] public void AnApeWarnsYouAgainTheNextTime()
        {
            var ape = Beast("JungleApe", 14); Hale(ape); Turns(ape, 8); Assert.True(Struck); Zone.RemoveEntity(Actor); Turns(ape, 2); Assert.False(ape.GetPart<BrainPart>().HasGoal<KillGoal>()); var at = At(ape);
            MessageLog.Clear(); Assert.True(Zone.AddEntity(Actor, at.Item1 - 3, at.Item2)); Act(ape); Assert.AreEqual(1, Log.Count(m => m.Contains("beats the ground")), Said);
        }

        [Test] public void AWarningSurvivesASave()
        { var ape = Beast("JungleApe", 14); Hale(ape); Turns(ape, 2); var was = ape.GetPart<BluffsPart>(); Assert.AreEqual(2, was.Beats); var now = Reload(ape).GetPart<BluffsPart>(); Assert.AreEqual(2, now.Beats); Assert.AreEqual(was.FromGap, now.FromGap); }

        [TestCase("BloomedWarden")] [TestCase("BloomedHound")]
        public void TheBloomedStrikeWhateverIsBesideThem(string blueprint)
        {
            var bloomed = Beast(blueprint, 15); Hale(bloomed); var bear = Beast("CaveBear", 16); Hale(bear); Act(bloomed); Assert.AreEqual(5, Gap(bloomed, Actor));
            Assert.AreEqual(1, Notes.Length, Said); StringAssert.EndsWith("strikes whatever is beside it, friend or not.", Notes[0]);
        }

        [Test] public void AndCanBeDriven()
        { var bloomed = Beast("BloomedHound", 13); Hale(bloomed); Act(bloomed); Assert.AreEqual(4, Gap(bloomed, Actor)); CollectionAssert.AreEqual(new[] { "You notice: the bloomed hound moves off from whoever comes near." }, Notes); }

        [Test] public void SomebodyWhoCaughtTheBloomSaysNothingOfTheirKind()
        { var bear = Beast("CaveBear", 13); Hale(bear); bear.ApplyEffect(new BloomedEffect()); MessageLog.Clear(); Act(bear); Assert.AreEqual(4, Gap(bear, Actor)); Assert.IsEmpty(Notes); }

        [Test] public void AWurmComesToSoundAndToNothingElse()
        {
            var wurm = Beast("SandWurm", 16); Hale(wurm); wurm.GetPart<BrainPart>().Wanders = false; Assert.AreEqual(6, Nearest(wurm, 6), "Nobody has moved."); Noise.Mark(Actor); Act(wurm); Assert.AreEqual(5, Gap(wurm, Actor));
            Clock.AdvanceClock(60); Act(wurm); Assert.True(Log.Any(m => m.Contains("can no longer hear you")), Said); CollectionAssert.AreEqual(new[] { "You notice: the sand wurm hunts by sound." }, Notes);
        }

        [TestCase("Scorpion")] [TestCase("GlassScorpion")]
        public void AStingIsSeenComing(string blueprint)
        {
            var sting = Beast(blueprint, 11); Hale(sting); sting.GetPart<BrainPart>().SetPersonallyHostile(Actor); Act(sting); Assert.False(Struck, Said); Assert.True(Log.Any(m => m.Contains("draws back for")), Said); Assert.AreEqual(1, Notes.Length, Said); StringAssert.EndsWith("draws back before it strikes.", Notes[0]);
            Go(10, 11); Act(sting); Assert.False(Struck, "You stepped aside."); sting.FireEventAndRelease(GameEvent.New("EndTurn")); Act(sting); sting.FireEventAndRelease(GameEvent.New("EndTurn")); Act(sting); Act(sting); Assert.True(Struck, Said);
        }

        [Test] public void AWarningNamesTheBlowPlainly()
        { var golem = Beast("StoneGolem", 11); Hale(golem); Act(golem); StringAssert.Contains("In the path of stone golem's stone fist.", CombatIntentReadout.ThreatLine(Zone, Zone.GetCell(10, 10))); }

        // ── every plain enemy has been thought about ─────────────────────

        [Test] public void EveryPlainEnemyHasAHabitOrAReasonNotTo()
        {
            var reasons = new Dictionary<string, string> { ["Reedfrog"] = "minds its own business", ["HelmwoodFrog"] = "minds its own business", ["Bandfrog"] = "its skin is the lesson" };
            var problems = new List<string>(); int plain = 0;
            foreach (var pair in Factory.Blueprints)
            {
                if (!pair.Value.Tags.TryGetValue("Faction", out var faction) || faction != "Beasts" && faction != "OutlandRaiders" || !pair.Value.Tags.ContainsKey("Creature")) continue;
                var who = Factory.CreateEntity(pair.Key); bool own = who.Parts.Any(p => p is ICombatBehavior || p is IPerceptionBehavior || p is IPendingBehavior || p is CommittedMeleePart || p is CombatTacticsPart || p is AIAmbushPart || p is ColonyPart || p is BloomOnCreatePart || p is SpreadGrazerPart || p is SpreadPredatorPart);
                if (who.Parts.Any(p => p is HabitPart)) plain++;
                if (own == reasons.ContainsKey(pair.Key)) problems.Add(pair.Key + (own ? " has a reason and a habit" : " has neither"));
                foreach (var habit in who.Parts.OfType<HabitPart>()) if (CreatureLessons.HabitWords(habit.Habit) == null) problems.Add(pair.Key + " has a habit nobody can put into words");
            }
            Assert.IsEmpty(problems, string.Join(", ", problems)); Assert.Greater(plain, 18);
        }

        [Test] public void LyingInWaitForAnotherCreatureDoesNotSingleOutThePlayer()
        {
            var snake = Beast("Viper", 16); Hale(snake);
            var quarry = Beast("BrittleHound", 16, 15);
            var brain = snake.GetPart<BrainPart>();
            brain.PushGoal(new KillGoal(quarry));
            var habit = snake.GetPart<BidesPart>();
            for (int i = 0; i < 2; i++) Assert.True(habit.TryAct(quarry, Zone, new System.Random(2), true));
            Assert.AreSame(quarry, brain.FindGoal<KillGoal>().Target);
            StringAssert.Contains("Lying still, waiting.", Look(snake));
            StringAssert.DoesNotContain("waiting for you", Look(snake));
            Assert.Contains("Viper: lies in wait for prey.", WorldLessons.Read(Actor).ToList());
        }

        [Test] public void AHabitIsKeptWithTheRestOfWhatYouKnow()
        {
            var viper = Beast("Viper", 16); Hale(viper); StringAssert.DoesNotContain("Seen so far", Look(viper)); Turns(viper, 5); StringAssert.Contains("Seen so far: lies in wait for prey.", Look(viper)); StringAssert.Contains("Lying still, waiting for you to come closer.", Look(viper));
            Assert.Contains("Viper: lies in wait for prey.", WorldLessons.Read(Actor).ToList()); var second = Beast("Viper", 4); Hale(second); Turns(second, 5); Assert.AreEqual(1, Notes.Length);
        }

        [Test] public void NothingIsSaidOfAHabitThatIsNotShowing()
        { var viper = Beast("Viper", 12); Hale(viper); Turns(viper, 4); Assert.True(Struck); Assert.IsEmpty(Notes); StringAssert.DoesNotContain("Lying still", Look(viper)); }
    }
}
