using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class NaturalCropRainTests : FiftyWorldFixture
    {
        const int RainMoisture = 10;
        OverworldZoneManager manager;

        [SetUp]
        public void PrepareRegionalCropBoundary()
        {
            Zone.ZoneID = "Overworld.2.6.0";
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { [Zone.ZoneID] = Zone }, Zone.ZoneID,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
            Zone.ForEachCell((cell, _, _) => { cell.IsVisible = true; cell.Explored = true; });
            var world = new Entity { ID = "natural-rain-test-world", BlueprintName = "World" };
            world.AddPart(new CropSystemPart());
            TurnManager.World = world;
            Clock.AddEntity(Actor);
        }

        int Window(bool raining, int first = 0) => Enumerable.Range(first, RegionalWeather.CycleWindows)
            .First(window =>
            {
                var reading = RegionalWeather.Current(Zone, window * RegionalWeather.WindowTicks, RegionalWeather.PolicyVersion);
                return reading.Valid && reading.Raining == raining;
            });

        void GoToWindow(int window)
            => Clock.AdvanceClock(window * RegionalWeather.WindowTicks + 5 - Clock.TickCount);

        void EndPlayerTurn() => Clock.EndTurn(Actor, Zone);

        static CropPart CropState(Entity owner) => owner.GetPart<CropPart>();

        [TestCase("hidden ground")]
        [TestCase("flooded")]
        [TestCase("dry grass")]
        [TestCase("moist grass")]
        [TestCase("covered")]
        [TestCase("fair")]
        [TestCase("prepared")]
        public void AnOrdinaryShowerExplainsOnlyTheExposedUnpreparedPlot(string situation)
        {
            GoToWindow(Window(situation != "fair"));
            var owner = Crop(moisture: situation == "moist grass" ? 3 : 0, prepared: situation == "prepared");
            if (situation == "covered") Zone.GetEntityCell(owner).IsInterior = true;
            if (situation == "hidden ground")
                Zone.GetEntityCell(owner).Objects.Single(e => e.BlueprintName == "Grass").GetPart<RenderPart>().Visible = false;
            if (situation == "flooded") Place("BrinePool");

            EndPlayerTurn();
            var crop = CropState(owner);
            int before = crop.MoistureTicks;
            string text = ReadBed(owner);
            Assert.AreEqual(text, ReadBed(owner));
            Assert.AreEqual(before, crop.MoistureTicks);
            Assert.AreEqual(situation == "dry grass" || situation == "moist grass",
                text.Contains("Ordinary rain runs off this untilled ground."), text);
            if (situation == "prepared")
            {
                StringAssert.Contains("Rain reached this crop.", text);
                Assert.AreEqual(RainMoisture, before);
            }
            if (situation == "dry grass")
            {
                StringAssert.Contains("dry; growth is paused", text);
                Assert.AreEqual(0, before);
            }
        }

        [Test]
        public void RainConjuredDuringAShowerIsDistinguishableFromRunoff()
        {
            GoToWindow(Window(true));
            var near = Crop(x: 11, y: 10, prepared: false);
            var far = Crop(x: 14, y: 10, prepared: false);
            EndPlayerTurn();
            Assert.Zero(CropState(near).MoistureTicks);
            var rain = new CavesOfOoo.Skills.Hydromancy_ConjureRain();
            Assert.True(rain.OnCommand(new CavesOfOoo.Skills.SkillEventContext
                { Attacker = Actor, Zone = Zone, SourceCell = Zone.GetEntityCell(Actor) }));
            Assert.AreEqual(CavesOfOoo.Skills.Hydromancy_ConjureRain.MOISTURE_TICKS, CropState(near).MoistureTicks);
            Assert.Zero(CropState(far).MoistureTicks);
            StringAssert.Contains("Conjured rain", MessageLog.GetLast());
            StringAssert.Contains("Ordinary rain runs off", ReadBed(near));
            StringAssert.Contains("Ordinary rain runs off", ReadBed(far));
        }

        [Test]
        public void AShowerWetsOnlyEligibleOutdoorYoungBedsWithoutOverwritingMoreWater()
        {
            GoToWindow(Window(true));
            var exposed = Crop(x: 11, y: 10);
            var indoors = Crop(x: 12, y: 10);
            Zone.GetCell(12, 10).IsInterior = true;
            var untended = Crop(x: 13, y: 10, prepared: false);
            var ripe = Crop(stage: 2, x: 14, y: 10);
            var wetter = Crop(moisture: 20, x: 15, y: 10);

            EndPlayerTurn();

            Assert.AreEqual(RainMoisture, CropState(exposed).MoistureTicks);
            Assert.AreEqual(CropPart.WET_SOIL_BG, exposed.GetPart<RenderPart>().BackgroundColor);
            Assert.AreEqual(0, CropState(exposed).TicksInStage, "New rain cannot backdate growth.");
            Assert.AreEqual(0, CropState(indoors).MoistureTicks);
            Assert.AreEqual(0, CropState(untended).MoistureTicks);
            Assert.AreEqual(0, CropState(ripe).MoistureTicks);
            Assert.AreEqual(20, CropState(wetter).MoistureTicks);
        }

        [TestCase(1, false)] [TestCase(2, true)]
        public void AStandingAwningKeepsRainOffOnlyWhatItCovers(int distance, bool watered)
        {
            GoToWindow(Window(true));
            var crop = Crop(x: 14, y: 10);
            var awning = Factory.CreateEntity("CampAwning");
            awning.AddPart(new InstallationMarkerPart { InstallationId = "player:" + awning.ID,
                Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
            var fixture = awning.GetPart<InstallablePart>();
            if (fixture == null) awning.AddPart(fixture = new InstallablePart());
            fixture.Mode = InstallablePart.Portable;
            fixture.State = InstallablePart.Installed;
            Assert.True(Zone.AddEntity(awning, 14 + distance, 10));
            Assert.AreEqual(!watered, ShadePart.CanopyFromAbove(Zone, Zone.GetCell(14, 10)), "Fixture: the awning must be standing.");
            EndPlayerTurn();
            Assert.AreEqual(watered ? RainMoisture : 0, CropState(crop).MoistureTicks);
            StringAssert.Contains(watered ? "Rain reached this crop." : "Cover overhead keeps rain off this bed.",
                CropState(crop).DescribeGrowth(Zone, Zone.GetCell(14, 10)));
        }

        [Test]
        public void AutoDropEmberwheatReceivesRainWhenAFreezeMakesThePlayerSkipATurn()
        {
            GoToWindow(Window(true));
            Bed();
            var seed = Carry("EmberwheatSeed");
            Assert.True(Act(seed, Choice(seed, "PlantSeedAt|", row => row.Command.EndsWith("|11|10"))));
            var crop = CropState(Zone.GetCell(11, 10).Objects.Single(owner => owner.BlueprintName == "EmberwheatCrop"));
            Assert.False(crop.HarvestAtMaturity, "The planted stock uses ordinary auto-drop maturity.");
            Assert.AreEqual(0, crop.MoistureTicks);

            if (!Actor.HasPart<StatusEffectsPart>()) Actor.AddPart(new StatusEffectsPart());
            var frozen = new FrozenEffect(1f);
            Assert.True(Actor.GetPart<StatusEffectsPart>().ForceApplyEffect(frozen));
            int tick = Clock.TickCount;
            Assert.That(Clock.ProcessUntilPlayerTurn(), Is.SameAs(Actor));

            Assert.Greater(Clock.TickCount, tick);
            Assert.That(frozen.Cold, Is.GreaterThan(0f).And.LessThan(1f), "The scheduler spent a blocked turn while the actor stayed frozen.");
            Assert.AreEqual(RainMoisture, crop.MoistureTicks);
            Assert.AreEqual(0, crop.TicksInStage);
            Assert.False(crop.HarvestAtMaturity);
        }

        [Test]
        public void GrowthStartsAfterTheShowerAndTheSameWindowCannotRefillTheBed()
        {
            var crop = CropState(Crop());
            // Keep this test on a young growth stage while its first moisture runs out.
            crop.TicksPerStage = 30;
            int first = Window(true);
            GoToWindow(first);
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.MoistureTicks);
            Assert.AreEqual(0, crop.TicksInStage);

            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.MoistureTicks);
            Assert.AreEqual(0, crop.TicksInStage);
            Clock.AdvanceClock(CropTime.WorldTicksPerUnit);
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture - 1, crop.MoistureTicks);
            Assert.AreEqual(1, crop.TicksInStage);

            Clock.AdvanceClock((RainMoisture - 1) * CropTime.WorldTicksPerUnit);
            EndPlayerTurn();
            Assert.AreEqual(0, crop.MoistureTicks);
            Assert.AreEqual(RainMoisture, crop.TicksInStage);
            GoToWindow(Window(true, first + 1));
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.MoistureTicks);
            Assert.AreEqual(RainMoisture, crop.TicksInStage);
        }

        [Test]
        public void OnlyTheLocalPlayerTurnCanClaimRain()
        {
            GoToWindow(Window(true));
            var crop = CropState(Crop());
            var npc = Place("Creature", 9, 10);
            Clock.AddEntity(npc);
            Clock.EndTurn(npc, Zone);
            Assert.AreEqual(0, crop.MoistureTicks);

            var otherZone = new Zone("Overworld.2.7.0");
            manager.SetActiveZone(otherZone);
            // The legacy hook still points at the stale zone until the transition completes.
            Assert.That(SettlementRuntime.ActiveZone, Is.SameAs(Zone));
            EndPlayerTurn();
            Assert.AreEqual(0, crop.MoistureTicks);
            manager.SetActiveZone(Zone);
            Assert.AreEqual(0, crop.MoistureTicks);
            Clock.AdvanceClock(1);
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.MoistureTicks);
        }

        [Test]
        public void ReadsAndDryReturnDoNotClaimPastRainAndOrdinaryWaterStillWorks()
        {
            var owner = Crop();
            var crop = CropState(owner);
            int rainy = Window(true);
            GoToWindow(rainy);

            Assert.That(manager.GetZone(Zone.ZoneID), Is.SameAs(Zone));
            CropTime.ReconcileZone(Zone, Clock.TickCount);
            var at = Zone.GetEntityCell(owner);
            CellMenu(at.X, at.Y);
            ExamineDocumentBuilder.BuildWorld(owner, Zone, at);
            Assert.AreEqual(0, crop.MoistureTicks);
            Assert.AreEqual(0, crop.TicksInStage);

            GoToWindow(Window(false, rainy + 1));
            EndPlayerTurn();
            Assert.AreEqual(0, crop.MoistureTicks);
            Assert.AreEqual(0, crop.TicksInStage);
            var water = Flask(2);
            Assert.True(Act(water, Pour(water, true)));
            Assert.AreEqual(1, Units(water));
            Assert.AreEqual(40, crop.MoistureTicks);
        }

        string ReadBed(Entity crop) => crop.GetPart<ExaminablePart>()
            .BuildWorldExamineLine(Zone, Zone.GetEntityCell(crop));

        [Test] public void ShowerPreviewConsecutiveRainCanReachTheSameBedAgain()
        {
            // Sodden can stay visibly rainy across two separate collection windows.
            int slot = Enumerable.Range(0, WorldMap.Width * WorldMap.Height).First(n =>
                manager.WorldMap.GetBiome(n % WorldMap.Width, n / WorldMap.Width) == BiomeType.Sodden);
            Zone.ZoneID = WorldMap.ToZoneID(slot % WorldMap.Width, slot / WorldMap.Width, 0);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { [Zone.ZoneID] = Zone }, Zone.ZoneID,
                new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = Zone;
            int wet = Enumerable.Range(0, RegionalWeather.CycleWindows - 1).First(n =>
                RegionalWeather.IsRainWindow(manager.WorldSeed, BiomeType.Sodden, n)
                && RegionalWeather.IsRainWindow(manager.WorldSeed, BiomeType.Sodden, n + 1));
            GoToWindow(wet);
            var owner = Crop();
            var cell = Zone.GetEntityCell(owner);
            cell.Objects.Single(o => o.HasPart<CultivatedSoilPart>()).GetPart<CultivatedSoilPart>().LastNaturalRainWindow = wet;
            Assert.That(ReadBed(owner), Does.Contain("all the rain it can for now"));
            GoToWindow(wet + 1);
            Assert.That(ReadBed(owner), Does.Contain("open to the shower"));
            Assert.AreEqual(0, CropState(owner).MoistureTicks);
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, CropState(owner).MoistureTicks);
        }

        [Test] public void ShowerPreviewEveryReplantedCropShowsTheSpentBedWithoutWateringIt()
        {
            int window = Window(true);
            GoToWindow(window);
            var soil = Bed().GetPart<CultivatedSoilPart>();
            soil.LastNaturalRainWindow = window;
            var crops = Factory.Blueprints.Values.Where(bp => bp.Parts.ContainsKey("Seed"))
                .Select(bp => Factory.CreateEntity(bp.Name).GetPart<SeedPart>().CropBlueprint).Distinct().ToArray();
            Assert.AreEqual(40, crops.Length);
            foreach (var name in crops)
            {
                var seedling = Place(name);
                var crop = CropState(seedling);
                Assert.True(CropTime.Reconcile(crop, Zone, Clock.TickCount));
                string text = ReadBed(seedling);
                Assert.That(text, Does.Contain("dry; growth is paused").And.Contain("all the rain it can for now"), name);
                Assert.That(text.IndexOf("all the rain"), Is.LessThan(text.IndexOf("Conjure Rain")), name);
                Assert.AreEqual(text, ReadBed(seedling));
                Assert.AreEqual(0, crop.MoistureTicks);
                Assert.AreEqual(window, soil.LastNaturalRainWindow);
                Zone.RemoveEntity(seedling);
            }
        }

        [TestCase("covered")] [TestCase("fair")] [TestCase("later shower")] [TestCase("wet")]
        public void ShowerPreviewUsesThisWeatherInsteadOfAnOldRainReceipt(string situation)
        {
            int first = Window(true);
            GoToWindow(first);
            var owner = Crop();
            var crop = CropState(owner);
            EndPlayerTurn();
            int stamp = crop.LastNaturalRainWorldTick;
            Assert.GreaterOrEqual(stamp, 0);
            if (situation == "covered") Zone.GetEntityCell(owner).IsInterior = true;
            if (situation == "fair" || situation == "later shower")
                GoToWindow(Window(situation == "later shower", first + 1));
            string text = ReadBed(owner);
            if (situation == "wet") Assert.That(text, Does.Contain("Rain reached this crop.").And.Contain("moist; growth continues"));
            else Assert.That(text, Does.Not.Contain("Rain reached this crop."));
            if (situation == "covered") Assert.That(text, Does.Contain("roof keeps rain off"));
            if (situation == "later shower") Assert.That(text, Does.Contain("open to the shower"));
            if (situation == "fair") Assert.That(text, Does.Not.Contain("shower"));
            Assert.AreEqual(stamp, crop.LastNaturalRainWorldTick);
        }

        [Test]
        public void ReplantingAndReloadingTheExactSpentBedCannotClaimTheSameShower()
        {
            GoToWindow(Window(true));
            var original = Crop();
            var bed = Zone.GetCell(11, 10).Objects.Single(owner => owner.HasPart<CultivatedSoilPart>());
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, CropState(original).MoistureTicks);
            Assert.True(Act(original, Choice(original, "ClearCrop")));
            var seed = Seed();
            Assert.True(Act(seed, Choice(seed, "PlantSeedAt|", row => row.Command.EndsWith("|11|10"))));
            var replant = Zone.GetCell(11, 10).Objects.Single(owner => owner.HasPart<CropPart>());
            Assert.That(replant, Is.Not.SameAs(original));
            EndPlayerTurn();
            Assert.AreEqual(0, CropState(replant).MoistureTicks);

            using var stream = new MemoryStream();
            GameSessionState.Capture("natural-crop-rain", "one shower", manager, Clock, Actor, world: TurnManager.World)
                .Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, Factory));
            manager = loaded.ZoneManager;
            Zone = manager.ActiveZone;
            Actor = loaded.Player;
            Clock = loaded.TurnManager;
            TurnManager.World = loaded.World;
            SettlementRuntime.ActiveZone = Zone;

            var cell = Zone.GetCell(11, 10);
            Assert.AreEqual(bed.ID, cell.Objects.Single(owner => owner.HasPart<CultivatedSoilPart>()).ID);
            var restored = cell.Objects.Single(owner => owner.HasPart<CropPart>());
            Assert.AreEqual(replant.ID, restored.ID);
            Clock.AdvanceClock(CropTime.WorldTicksPerUnit);
            EndPlayerTurn();
            Assert.AreEqual(0, CropState(restored).MoistureTicks);
            Assert.AreEqual(0, CropState(restored).TicksInStage);
        }

        [Test]
        public void LeavingAndUnloadingKeepsTheRainMarkedBedWithoutASecondRefill()
        {
            GoToWindow(Window(true));
            var home = Zone;
            var owner = Crop();
            var crop = CropState(owner);
            crop.TicksPerStage = 30;
            var bed = home.GetCell(11, 10).Objects.Single(entry => entry.HasPart<CultivatedSoilPart>());
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.MoistureTicks);

            var away = new Zone("Overworld.2.7.0");
            Assert.True(home.TryTransferEntityTo(Actor, away, 10, 10));
            manager.SetActiveZone(away);
            Zone = away;
            SettlementRuntime.ActiveZone = away;
            manager.UnloadZone(home.ZoneID);
            Assert.That(manager.ActiveZone, Is.SameAs(away));
            Assert.True(manager.CachedZones.TryGetValue(home.ZoneID, out var held));
            Assert.That(held, Is.SameAs(home));
            Clock.AdvanceClock(RainMoisture * CropTime.WorldTicksPerUnit);
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.MoistureTicks, "The away turn does not reconcile or wet the inactive bed.");

            Zone = manager.GetZone(home.ZoneID);
            Assert.That(Zone, Is.SameAs(home));
            Assert.True(away.TryTransferEntityTo(Actor, Zone, 10, 10));
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            var restoredBed = Zone.GetCell(11, 10).Objects.Single(entry => entry.HasPart<CultivatedSoilPart>());
            Assert.That(restoredBed, Is.SameAs(bed));
            Assert.That(crop.ParentEntity, Is.SameAs(owner));
            EndPlayerTurn();
            Assert.AreEqual(RainMoisture, crop.TicksInStage);
            Assert.AreEqual(0, crop.MoistureTicks, "Returning before this shower ends does not refill the same soil.");
        }
    }
}
