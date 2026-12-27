using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;
using CavesOfOoo.Tests.TestSupport;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Docs/SYSTEMIC-DEPTH.md §S51. Animals keep clear of an open flame until they are hurt or have nowhere to go. In the dark, the same flame shows whoever stands beside it to people
    /// a good deal farther off.
    /// </summary>
    public sealed class FireAndLightTests : BeastFixture
    {
        Entity Torch(bool lit = true)
        { var torch = Carry("Torch"); Assert.True(InventorySystem.Equip(Actor, torch)); torch.GetPart<LightSourcePart>().Enabled = lit; return torch; }
        void Night() { Clock.AdvanceClock(WorldClock.BandLengthTicks * (int)DayBand.Dark); Assert.AreEqual(DayBand.Dark, WorldClock.GetBand(WorldClock.CurrentTick)); }

        // ── fire holds animals off ───────────────────────────────────────

        [TestCase("CaveBear")] [TestCase("Scorpion")] [TestCase("BrittleHound")] [TestCase("CaveBat")]
        public void AnAnimalKeepsTwoCellsClearOfALitTorch(string blueprint)
        {
            var beast = Beast(blueprint, 16); Hale(beast); Torch();
            Assert.AreEqual(3, Nearest(beast, 12)); Assert.False(Struck, string.Join("|", Log));
        }

        [TestCase("BrittleHound")] [TestCase("CaveBear")]
        public void AnUnlitTorchHoldsNothingOff(string blueprint)
        { var beast = Beast(blueprint, 16); Hale(beast); Torch(lit: false); Assert.AreEqual(1, Nearest(beast, 12)); Assert.True(Struck); Assert.IsEmpty(Notes); }

        [TestCase("Campfire")] [TestCase("UntendedFire")] [TestCase("SpreadCookingCoals")]
        public void BesideAFireYouAreLeftAlone(string fire)
        { Place(fire, 9, 10); var beast = Beast("BrittleHound", 16); Hale(beast); Assert.Greater(Nearest(beast, 12), 1); Assert.False(Struck); }

        [Test] public void ADeadHearthHoldsNothingOff()
        { Place("CampHearth", 9, 10); var beast = Beast("BrittleHound", 16); Hale(beast); Assert.AreEqual(1, Nearest(beast, 12)); }

        [Test] public void AnythingBurningWillDo()
        {
            var grass = Place("Grass", 9, 10); var heat = grass.GetPart<ThermalPart>() ?? new ThermalPart(); if (heat.ParentEntity == null) grass.AddPart(heat);
            var beast = Beast("BrittleHound", 16); Hale(beast); Assert.AreEqual(1, Nearest(beast, 12)); MessageLog.Clear();
            Zone.RemoveEntity(beast); heat.Temperature = heat.FlameTemperature + 50; if (grass.GetPart<FuelPart>() is FuelPart fuel) { fuel.FuelMass = 500; fuel.BurnRate = 1; }
            var other = Beast("BrittleHound", 16); Hale(other); Assert.Greater(Nearest(other, 12), 1);
        }

        [Test] public void ItBacksAwayWhenTheFlameComesCloser()
        {
            var beast = Beast("BrittleHound", 11); Hale(beast); Act(beast); Assert.AreEqual(1, Gap(beast, Actor)); MessageLog.Clear();
            Torch(); Act(beast); Assert.AreEqual(2, Gap(beast, Actor)); Act(beast); Assert.AreEqual(3, Gap(beast, Actor)); Assert.False(Struck);
        }

        [Test] public void ItSlipsAlongAWallRatherThanFight()
        {
            for (int y = 5; y <= 15; y++) Place("StoneWall", 12, y);
            var beast = Beast("BrittleHound", 11); Hale(beast); Torch();
            for (int i = 0; i < 4; i++) Act(beast);
            Assert.AreEqual(3, Gap(beast, Actor)); Assert.False(Struck); Assert.AreEqual(0, Told("FlameDefied"));
        }

        // ── hurt or cornered ─────────────────────────────────────────────

        [Test] public void OnceHurtItNoLongerMinds()
        {
            var beast = Beast("BrittleHound", 14); Wound(beast); Torch(); Assert.AreEqual(1, Nearest(beast, 8)); Assert.True(Struck);
            Assert.AreEqual(1, Log.Count(m => m.Contains("no longer minds the flame")), string.Join("|", Log)); Assert.IsEmpty(Notes);
        }

        [Test] public void AHurtAnimalWithNoFlameAboutSaysNothingOfIt()
        { var beast = Beast("BrittleHound", 14); Wound(beast); Assert.AreEqual(1, Nearest(beast, 8)); Assert.False(Log.Any(m => m.Contains("flame"))); }

        [Test] public void WithNowhereToGoItFights()
        {
            for (int y = 9; y <= 11; y++) Place("StoneWall", 12, y); Place("StoneWall", 11, 9); Place("StoneWall", 11, 11);
            var beast = Beast("BrittleHound", 11); Hale(beast); Torch(); Act(beast);
            Assert.AreEqual(1, Gap(beast, Actor)); Assert.True(Struck); Assert.AreEqual(1, Log.Count(m => m.Contains("nowhere left to go")), string.Join("|", Log));
        }

        // ── who it does not work on ──────────────────────────────────────

        [TestCase("DesertBandit")] [TestCase("RuinScavenger")] [TestCase("SkeletalSentry")] [TestCase("StoneGolem")] [TestCase("Rotling")] [TestCase("SandWurm")] [TestCase("OldRiverwarden")]
        public void SomeThingsDoNotMindAFlame(string blueprint)
        {
            var who = Beast(blueprint, 14); Hale(who); who.GetPart<BrainPart>().ClearGoals(); Torch(); int near = int.MaxValue;
            for (int i = 0; i < 14; i++) { Noise.Mark(Actor); near = Math.Min(near, Nearest(who, 1)); } Assert.Less(near, 3);
            Assert.False(Log.Any(m => m.Contains("flame")), string.Join("|", Log)); Assert.AreEqual(0, Told("FlameKeptOff"));
        }

        [Test] public void AnAnimalOfYoursIsUsedToYourFire()
        {
            var hound = Beast("BrittleHound", 11); Hale(hound); hound.GetPart<BrainPart>().PartyLeader = Actor; var foe = Beast("DesertBandit", 12); Hale(foe); foe.GetPart<BrainPart>().PartyLeader = null;
            hound.GetPart<BrainPart>().SetPersonallyHostile(foe); hound.GetPart<BrainPart>().PushGoal(new KillGoal(foe)); Torch(); Act(hound);
            Assert.AreEqual(1, Gap(hound, foe)); Assert.AreEqual(1, Gap(hound, Actor)); Assert.AreEqual(0, Told("FlameKeptOff"));
        }

        [Test] public void OneThatGuardsItsGroundIsHeldOffWithoutRepeatingItself()
        {
            var post = Place("CampHearth", 14, 12); var beast = Beast("ReedbackGrazer", 13); Hale(beast); var duty = new SpreadTerritoryPart(); beast.AddPart(duty);
            Assert.True(duty.Configure(Zone, post, 8, 6, 18, 14, 1)); Actor.GetStat("Hitpoints"); Torch(); MessageLog.Clear();
            Assert.AreEqual(3, Nearest(beast, 12)); Assert.False(Struck); Assert.AreEqual(1, Notes.Length, string.Join("|", Log));
            Wound(beast); Assert.AreEqual(1, Nearest(beast, 6)); Assert.True(Struck); Assert.False(Log.Any(m => m.Contains("no longer minds")), string.Join("|", Log));
        }

        // ── what it does instead ─────────────────────────────────────────

        [Test] public void AFireInTheOpenCanBeWalkedAround()
        { Place("Campfire", 14, 10); var beast = Beast("BrittleHound", 18); Hale(beast); Assert.AreEqual(1, Nearest(beast, 24)); Assert.True(Struck); }

        [Test] public void AFireAcrossTheOnlyWayThroughKeepsItOut()
        {
            for (int x = 8; x <= 20; x++) { Place("StoneWall", x, 9); Place("StoneWall", x, 11); } Place("StoneWall", 8, 10);
            Place("Campfire", 13, 10); var beast = Beast("BrittleHound", 18); Hale(beast); Assert.AreEqual(6, Nearest(beast, 12)); Assert.False(Struck);
        }

        [Test] public void AfterAWhileItGivesUpAndYouCanRest()
        {
            Place("Campfire", 9, 10); var beast = Beast("BrittleHound", 15); Hale(beast);
            for (int i = 0; i < 8; i++) Act(beast); Assert.AreSame(beast, RestSystem.HostileNear(Actor, Zone));
            for (int i = 0; i < 22; i++) Act(beast); Assert.IsNull(RestSystem.HostileNear(Actor, Zone), "It is " + Gap(beast, Actor) + " away.");
            Assert.AreEqual(1, Log.Count(m => m.Contains("slinks away")), string.Join("|", Log)); Assert.False(Struck); Assert.AreEqual(1, Told("FlameGaveUp"));
        }

        [Test] public void HurtingItAsItGoesBringsItBack()
        {
            Torch(); var beast = Beast("BrittleHound", 13); Hale(beast); for (int i = 0; i < 16; i++) Act(beast); Assert.True(beast.GetPart<BrainPart>().HasGoal<SlinkOffGoal>());
            beast.GetStat("Hitpoints").BaseValue--; Assert.AreEqual(1, Nearest(beast, 20)); Assert.True(Struck);
        }

        [Test] public void AStandOffSurvivesASave()
        {
            Torch(); var beast = Beast("BrittleHound", 13); Hale(beast); for (int i = 0; i < 5; i++) Act(beast);
            int held = beast.GetPart<BrainPart>().FindGoal<KillGoal>().HeldByFire; Assert.Greater(held, 2);
            var back = Reload(beast); Assert.AreEqual(held, back.GetPart<BrainPart>().FindGoal<KillGoal>().HeldByFire);
            for (int i = 0; i < 11; i++) Act(beast); var leaving = beast.GetPart<BrainPart>().FindGoal<SlinkOffGoal>(); Assert.NotNull(leaving);
            back = Reload(beast); Assert.AreEqual(leaving.FromX, back.GetPart<BrainPart>().FindGoal<SlinkOffGoal>().FromX);
        }

        [Test] public void IdleAnimalsKeepClearTooAndLeaveIfAFireIsLitBesideThem()
        {
            Actor.SetTag("Faction", "Beasts"); Zone.RemoveEntity(Actor); Place("Campfire", 20, 10);
            var frog = Beast("Reedfrog", 23); frog.GetPart<BrainPart>().Wanders = frog.GetPart<BrainPart>().WandersRandomly = true; var fire = Zone.GetEntityCell(Zone.GetAllEntities().First(e => e.BlueprintName == "Campfire"));
            for (int i = 0; i < 300; i++) { Act(frog); var at = Zone.GetEntityCell(frog); Assert.Greater(AIHelpers.ChebyshevDistance(at.X, at.Y, fire.X, fire.Y), 2, "turn " + i); }
            Zone.RemoveEntity(frog); var other = Beast("Reedfrog", 21); other.GetPart<BrainPart>().Wanders = other.GetPart<BrainPart>().WandersRandomly = true;
            int left = -1; for (int i = 0; i < 40 && left < 0; i++) { Act(other); var at = Zone.GetEntityCell(other); if (AIHelpers.ChebyshevDistance(at.X, at.Y, fire.X, fire.Y) > 2) left = i; }
            Assert.GreaterOrEqual(left, 0, "It stayed beside the fire.");
        }

        // ── noticing it ──────────────────────────────────────────────────

        // Give the ordinary wander shuffle west first, then north-east. No forced movement.
        sealed class WestFirst : Random
        {
            public override int Next(int maxValue) => maxValue == 7 ? 0 : Math.Max(0, maxValue - 1);
        }

        static string[] Cues(Entity animal)
        {
            var requests = AsciiFxBus.Drain();
            try
            {
                return requests.Where(r => r.Type == AsciiFxRequestType.EventText && r.Anchor == animal && !r.BlocksTurnAdvance)
                    .Select(r => r.Text).ToArray();
            }
            finally { foreach (var request in requests) AsciiFxBus.Release(request); }
        }

        [TestCase("Campfire", true)]
        [TestCase("CampHearth", false)]
        public void APassingReedfrogOnlyTeachesWhenTheFireChangesItsCourse(string hearth, bool burning)
        {
            Place(hearth, 12, 10);
            var frog = Beast("Reedfrog", 16); var brain = frog.GetPart<BrainPart>(); brain.Rng = new WestFirst();
            Act(frog);
            Assert.AreSame(Zone.GetCell(15, 10), Zone.GetEntityCell(frog));
            Assert.IsEmpty(Cues(frog)); Assert.IsEmpty(Notes);
            // A read-only direction query cannot itself give the lesson.
            AIHelpers.RandomPassableDirection(frog, Zone, new WestFirst());
            Assert.IsEmpty(Cues(frog)); Assert.IsEmpty(Notes);
            Act(frog);
            Assert.AreSame(burning ? Zone.GetCell(16, 9) : Zone.GetCell(14, 10), Zone.GetEntityCell(frog));
            Assert.IsNull(brain.Target); Assert.False(Struck);
            if (!burning) { Assert.IsEmpty(Notes); Assert.IsEmpty(Cues(frog)); return; }
            CollectionAssert.AreEqual(new[] { "Veers off" }, Cues(frog));
            CollectionAssert.AreEqual(new[] { "You notice: the reedfrog keeps clear of an open flame." }, Notes);
            StringAssert.Contains("keeps clear of an open flame", Look(frog));
            Act(frog); Act(frog);
            Assert.IsEmpty(Cues(frog)); Assert.AreEqual(1, Notes.Length);
        }

        [TestCase("fire")] [TestCase("from")] [TestCase("to")] [TestCase("wall")] [TestCase("trapped")]
        public void AnUnwitnessedOrImpossibleDetourDoesNotTeach(string why)
        {
            Place("Campfire", 12, 10);
            var frog = Beast("Reedfrog", 15); frog.GetPart<BrainPart>().Rng = new WestFirst();
            if (why == "fire") Zone.GetCell(12, 10).IsVisible = false;
            if (why == "from") Zone.GetCell(15, 10).IsVisible = false;
            if (why == "to") Zone.GetCell(16, 9).IsVisible = false;
            if (why == "wall") Place("StoneWall", 13, 10);
            if (why == "trapped")
                for (int x = 15; x <= 16; x++) for (int y = 9; y <= 11; y++)
                    if (x != 15 || y != 10) Place("StoneWall", x, y);
            Act(frog);
            Assert.IsEmpty(Cues(frog)); Assert.IsEmpty(Notes);
            if (why == "trapped") Assert.AreSame(Zone.GetCell(15, 10), Zone.GetEntityCell(frog));
        }

        [Test] public void AHiddenFlameCanProtectButOnlyAVisibleStandOffTeaches()
        {
            var fire = Place("Campfire", 9, 10); var beast = Beast("BrittleHound", 15); Hale(beast);
            Zone.GetEntityCell(fire).IsVisible = false;
            Assert.AreEqual(2, Nearest(beast, 5)); Assert.False(Struck);
            Assert.IsEmpty(Cues(beast)); Assert.IsEmpty(Notes); StringAssert.DoesNotContain("flame", Look(beast));
            Zone.GetEntityCell(fire).IsVisible = true;
            Act(beast); CollectionAssert.AreEqual(new[] { "Hangs back" }, Cues(beast)); Assert.AreEqual(1, Notes.Length);
            Act(beast); Assert.IsEmpty(Cues(beast)); Assert.AreEqual(1, Notes.Length);
        }

        [Test] public void ARealRetreatGetsOneCueAtTheCreature()
        {
            var beast = Beast("BrittleHound", 11); Hale(beast); Torch();
            Act(beast); Assert.AreEqual(2, Gap(beast, Actor));
            CollectionAssert.AreEqual(new[] { "Backs off" }, Cues(beast));
            Act(beast); Assert.AreEqual(3, Gap(beast, Actor)); Assert.IsEmpty(Cues(beast)); Assert.AreEqual(1, Notes.Length);
        }

        [Test] public void SeeingItOnceIsRemembered()
        {
            Torch(); var beast = Beast("BrittleHound", 15); Hale(beast); StringAssert.DoesNotContain("flame", Look(beast)); Nearest(beast, 6);
            CollectionAssert.AreEqual(new[] { "You notice: the brittle hound keeps clear of an open flame." }, Notes); Assert.AreEqual(1, Told("FlameKeptOff"));
            StringAssert.Contains("Seen so far: keeps clear of an open flame.", Look(beast)); StringAssert.Contains("Keeping clear of the flame.", Look(beast));
            Assert.Contains("Brittle hound: keeps clear of an open flame.", WorldLessons.Read(Actor).ToList());
            var second = Beast("BrittleHound", 5); Hale(second); Nearest(second, 6); Assert.AreEqual(1, Notes.Length); StringAssert.Contains("Seen so far", Look(second));
        }

        [Test] public void WhatHurtsItAndWhatItMindsAreKeptTogether()
        {
            Torch(); var beast = Beast("BrittleHound", 15); Hale(beast); Nearest(beast, 6);
            var cold = new Damage(3); cold.AddAttribute("Cold"); CombatSystem.ApplyDamage(beast, cold, Actor, Zone);
            Assert.Contains("Brittle hound: cold bites deep; keeps clear of an open flame.", WorldLessons.Read(Actor).ToList());
            Actor.Properties.Clear(); MessageLog.Clear(); CombatSystem.ApplyDamage(beast, new Damage(1), Actor, Zone);
            var other = Beast("BrittleHound", 5); Hale(other); var chill = new Damage(3); chill.AddAttribute("Cold"); CombatSystem.ApplyDamage(other, chill, Actor, Zone); Hale(other); Nearest(other, 6);
            Assert.Contains("Brittle hound: cold bites deep; keeps clear of an open flame.", WorldLessons.Read(Actor).ToList());
        }

        [Test] public void NothingIsNoticedOfAnAnimalYouCannotSee()
        {
            Torch(); MessageLog.Clear(); var beast = Beast("BrittleHound", 15); Hale(beast); beast.GetPart<RenderPart>().Visible = false; Assert.AreEqual(3, Nearest(beast, 6));
            Assert.IsEmpty(Log); Assert.IsEmpty(WorldLessons.Read(Actor));
        }

        [Test] public void LookSaysNothingOfAFlameThatIsNotHoldingItOff()
        { var beast = Beast("BrittleHound", 13); Hale(beast); Act(beast); StringAssert.DoesNotContain("flame", Look(beast)); }

        // ── light gives you away ─────────────────────────────────────────

        bool Hunted(Entity by) { Act(by); return by.GetPart<BrainPart>().Target == Actor; }

        [TestCase("DesertBandit")] [TestCase("MarlbackScrabbler")] [TestCase("RuinScavenger")]
        public void InTheDarkALightIsSeenFromFartherOff(string blueprint)
        {
            Night(); var torch = Torch(lit: false); var who = Beast(blueprint, 25); Assert.False(Hunted(who));
            torch.GetPart<LightSourcePart>().Enabled = true; Assert.True(Hunted(who));
            Assert.AreEqual(1, Log.Count(m => m.EndsWith("has seen your light.")), string.Join("|", Log)); Assert.AreEqual(1, Told("LightSpotted"));
            int before = Gap(who, Actor); Act(who); Assert.Less(Gap(who, Actor), before, "It comes for you.");
        }

        [Test] public void ByDayATorchShowsNothingNew()
        { Torch(); var who = Beast("DesertBandit", 25); Assert.False(Hunted(who)); Night(); Assert.True(Hunted(who)); }

        [Test] public void UndergroundIsDarkAtAnyHour()
        { Zone.AmbientLevel = OverworldZoneManager.GetDepthAmbient(2); Torch(); Assert.True(Hunted(Beast("DesertBandit", 25))); }

        [Test] public void ASmallLightGivesLessAway()
        {
            Night(); var cup = Carry("PeatlanternCup"); Assert.True(InventorySystem.Equip(Actor, cup)); int reach = cup.GetPart<LightSourcePart>().Radius; Assert.Less(reach, 6);
            Assert.False(Hunted(Beast("DesertBandit", 10 + 10 + reach + 1))); Assert.True(Hunted(Beast("DesertBandit", 10 + 10 + reach, 11)));
        }

        [Test] public void AStowedLightGivesNothingAway()
        { Night(); Carry("PeatlanternCup"); Carry("Torch"); Assert.False(Hunted(Beast("DesertBandit", 22))); }

        [Test] public void AFireBehindAWallDoesNotGiveAwayThePlayer()
        {
            Night();
            var bandit = Beast("DesertBandit", 25);
            Place("Campfire", 10, 8);
            var wall = Place("StoneWall", 10, 9);
            Assert.False(Hunted(bandit), "The wall hides the fire behind the player.");
            Zone.RemoveEntity(wall);
            Assert.True(Hunted(bandit), "Light reaches the player through the opening.");
        }

        [Test] public void AHiddenFireDoesNotDeterAHound()
        {
            Place("Campfire", 11, 8);
            for (int x = 8; x <= 14; ++x) Place("StoneWall", x, 9);
            var beast = Beast("BrittleHound", 11); Hale(beast);
            for (int i = 0; i < 4; ++i) Act(beast);
            Assert.True(Struck, string.Join("|", Log));
            Assert.IsEmpty(Notes);
        }

        [Test] public void AFireYouSitBesideShowsYouAsWell()
        { Night(); var who = Beast("DesertBandit", 25); Assert.False(Hunted(who)); Place("Campfire", 9, 10); Assert.True(Hunted(who)); }

        [Test] public void NoLightReachesBeyondSixCells()
        { Night(); Torch(); Assert.False(Hunted(Beast("DesertBandit", 27))); Assert.True(Hunted(Beast("DesertBandit", 26, 11))); }

        [Test] public void AWallStillHidesALight()
        { Night(); Torch(); for (int y = 0; y < Zone.Height; y++) Place("StoneWall", 18, y); Assert.False(Hunted(Beast("DesertBandit", 25))); }

        [Test] public void PuttingItOutThrowsThemOff()
        {
            Night(); var torch = Torch(); var who = Beast("DesertBandit", 26); Assert.True(Hunted(who)); MessageLog.Clear();
            torch.GetPart<LightSourcePart>().Enabled = false; Act(who); Assert.True(Log.Any(m => m.Contains("loses sight of you")), string.Join("|", Log));
        }

        [Test] public void SomeoneRestingLooksUpAtALightToo()
        {
            Night(); Torch(); MessageLog.Clear(); var who = Beast("DesertBandit", 25); who.ApplyEffect(new SittingEffect()); Assert.True(who.HasEffect<SittingEffect>());
            Act(who); Assert.False(who.HasEffect<SittingEffect>()); Assert.AreEqual(1, Log.Count(m => m.EndsWith("has seen your light.")), string.Join("|", Log));
        }

        [Test] public void AnUnseenWatcherIsOnlySomething()
        {
            Night(); Torch(); var who = Beast("DesertBandit", 25); who.GetPart<RenderPart>().Visible = false; Assert.True(Hunted(who));
            Assert.Contains("Something in the dark has seen your light.", Log); Assert.False(Log.Any(m => m.Contains("bandit")));
        }

        [Test] public void CloseByTheLightMakesNoDifferenceToWhoSeesYou()
        { Night(); Torch(); Assert.True(Hunted(Beast("DesertBandit", 18))); Assert.False(Log.Any(m => m.Contains("your light"))); }

        [TestCase("Viper")] [TestCase("PaleStalker")]
        public void ItBringsNoAnimalsAndNothingEyeless(string blueprint) { Night(); Torch(); Assert.False(Hunted(Beast(blueprint, 24))); }

        [Test] public void AnAmbushKeepsItsOwnTime()
        {
            Night(); Torch(); var who = Beast("AmbushBandit", 25); who.FireEventAndRelease(GameEvent.New("ObjectCreated"));
            if (!who.GetPart<BrainPart>().HasGoal<DormantGoal>()) who.GetPart<BrainPart>().PushGoal(new DormantGoal(true, true, 0)); Assert.False(Hunted(who));
        }

        [Test] public void AutoWalkStopsForWhoeverTheLightHasShownYouTo()
        {
            Night(); var torch = Torch(lit: false); Beast("DesertBandit", 25); Assert.False(StairTravel.ShouldInterrupt(Zone, Actor));
            torch.GetPart<LightSourcePart>().Enabled = true; Assert.True(StairTravel.ShouldInterrupt(Zone, Actor));
        }

        // ── every beast has been thought about ───────────────────────────

        [Test] public void EveryBeastEitherMindsAFlameOrHasAReasonNotTo()
        {
            var reasons = new Dictionary<string, string>
            {
                ["PaleStalker"] = "eyeless", ["PaleMatriarch"] = "eyeless", ["SandWurm"] = "eyeless",
                ["Riverwarden"] = "in the water", ["OldRiverwarden"] = "in the water", ["SkySari"] = "above it", ["OldSkySari"] = "above it", ["SimaSteward"] = "above it",
                ["CaveSlime"] = "no fear in it", ["Rotling"] = "no fear in it", ["Shambler"] = "no fear in it", ["Mosshulk"] = "no fear in it", ["BloomedWarden"] = "no fear in it",
                ["BloomedHound"] = "no fear in it", ["CurationHalfSet"] = "no fear in it", ["SkeletalSentry"] = "dead", ["IceWight"] = "dead", ["CharredHusk"] = "dead",
                ["StoneGolem"] = "stone", ["ObsidianBrute"] = "stone", ["AncientGuardian"] = "stone", ["VaultSentinel"] = "stone",
                ["RuinScavenger"] = "a person", ["Glowmaw"] = "carries its own light", ["GroveLanternMoth"] = "drawn to light", ["GinFrog"] = "nobody knows",
            };
            var problems = new List<string>(); int shy = 0;
            foreach (var pair in Factory.Blueprints)
            {
                string faction = pair.Value.Tags.TryGetValue("Faction", out var f) ? f : null; bool minds = pair.Value.Tags.ContainsKey("ShunsFire");
                if (minds && FireShy.Hurt(Factory.CreateEntity(pair.Key))) problems.Add(pair.Key + " starts out hurt");
                if (minds) { shy++; if (reasons.ContainsKey(pair.Key)) problems.Add(pair.Key + " has a reason and minds it anyway"); if (faction != "Beasts" && faction != "Wildlife") problems.Add(pair.Key + " is no wild animal"); }
                else if ((faction == "Beasts" || faction == "Wildlife") && pair.Value.Tags.ContainsKey("Creature") && !reasons.ContainsKey(pair.Key)) problems.Add(pair.Key + " was never decided");
            }
            Assert.IsEmpty(problems, string.Join(", ", problems)); Assert.Greater(shy, 20);
        }
    }
}
