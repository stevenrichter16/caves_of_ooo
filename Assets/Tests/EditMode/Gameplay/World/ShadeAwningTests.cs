using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The shade awning (Docs/MACHINE-INVENTED-USES.md 3o): shade as a capability. A standing thing that carries ShadePart shades its own cell and the ring around it, and the Beating's glare system
    /// counts that as relief by the same rule as a roof or a hat; carried, dropped or taken up it shades nothing.
    /// </summary>
    public sealed class ShadeAwningTests : FiftyWorldFixture
    {
        const string BeatingZoneId = "Overworld.16.16.0";   // deep Beating on the authored map
        const string Drying = "DryUnderAwning|";
        const int HeightTick = WorldClock.BandLengthTicks + 50;                          // Height band = 3000-5999
        OverworldZoneManager manager; string wildId; Zone wild; const int AX = 30, AY = 12;

        [SetUp] public void SetupShade()
        {
            PackableFixtureRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear(); BeatingGlareSystem.ResetForTests(); Pack.MaxWeight = 400;
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            wildId = Enumerable.Range(0, WorldMap.Width * WorldMap.Height)
                .Where(i => RegionalWeather.Supports(manager.WorldMap.GetBiome(i % WorldMap.Width, i / WorldMap.Width)))
                .Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(id => HeldPlaceZones.Classify(manager, id) == HeldPlaceZoneClass.WildSurface);
            wild = new Zone(wildId);
            for (int x = 0; x < Zone.Width; x++) for (int y = 0; y < Zone.Height; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("Grass"), x, y));
            Zone.RemoveEntity(Actor); Zone = wild; Assert.True(Zone.AddEntity(Actor, AX, AY));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { wildId, wild } }, wildId, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = wild;
        }
        [TearDown] public void TearDownShade() { PackableFixtureRegistry.ResetForTests(); BeatingGlareSystem.ResetForTests(); }

        // ── helpers ──

        /// <summary>An awning that is standing the way a real set-down leaves it: a Player-origin marker and an installed, portable fixture state.</summary>
        Entity Stand(Zone zone, int x, int y, int radius = 1)
        {
            var awning = Factory.CreateEntity("CampAwning"); awning.GetPart<ShadePart>().Radius = radius;
            awning.AddPart(new InstallationMarkerPart { InstallationId = "player:" + awning.ID, Origin = HeldFixtureActions.PlayerOrigin, RetainZone = true });
            var inst = awning.GetPart<InstallablePart>() ?? new InstallablePart(); inst.Mode = InstallablePart.Portable; inst.State = InstallablePart.Installed; if (awning.GetPart<InstallablePart>() == null) awning.AddPart(inst);
            Assert.True(zone.AddEntity(awning, x, y)); return awning;
        }
        static Entity Traveller(Zone zone, int x = 10, int y = 10)
        {
            var e = new Entity { ID = "traveller", BlueprintName = "Player" }; e.Tags["Creature"] = ""; e.AddPart(new RenderPart { DisplayName = "you" }); e.AddPart(new PhysicsPart());
            e.Statistics["Strength"] = new Stat { Owner = e, Name = "Strength", BaseValue = 16 }; e.Statistics["Agility"] = new Stat { Owner = e, Name = "Agility", BaseValue = 16 };
            zone.AddEntity(e, x, y); return e;
        }
        static void Expose(Entity player, Zone zone, int turns) { for (int i = 0; i < turns; i++) BeatingGlareSystem.OnPlayerTurnEnd(player, zone, HeightTick); }
        static int Stacks(Entity e) => e.GetPart<StatusEffectsPart>()?.GetEffect<ParchedEffect>()?.Stacks ?? 0;
        bool Covers(Zone zone, int x, int y) => ShadePart.Covers(zone, zone.GetCell(x, y));
        InventoryAction[] SetDownRows(Entity kit) => Actions(kit).Where(a => a.Name == "SetDownFixture" && !a.IsDisabled).ToArray();

        void WaitForWeather(bool raining)
        {
            int tick = Enumerable.Range(0, RegionalWeather.CycleWindows).Select(n => n * RegionalWeather.WindowTicks)
                .First(t => RegionalWeather.Current(wild, t, RegionalWeather.PolicyVersion).Raining == raining);
            Clock.AdvanceClock(tick);
        }

        Entity InstallAwning()
        {
            var kit = Carry("CampAwning");
            var row = SetDownRows(kit).First(r => r.Display.StartsWith("set down east"));
            Assert.True(Act(kit, row.Command));
            var cell = wild.GetEntityCell(kit);
            cell.IsVisible = cell.Explored = true;
            return kit;
        }

        InventoryAction[] DryingRows(Entity awning) => WorldInteractionSystem.GatherCellActions(awning, wild.GetEntityCell(awning), Actor)
            .Where(row => row.Command.StartsWith(Drying, StringComparison.Ordinal)).ToArray();

        WetEffect WetTorch(out Entity torch)
        {
            torch = Carry("Torch");
            var wet = new WetEffect(.72f);
            Assert.True(torch.ApplyEffect(wet));
            wet.Moisture = .72f;
            return wet;
        }

        [Test]
        public void TornClothStillShadesButCannotDryGearInRain()
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            WetTorch(out _);
            Assert.IsNotEmpty(DryingRows(awning));
            awning.AddPart(new RepairablePart());
            Assert.True(awning.GetPart<ShadePart>().Shading);
            Assert.IsEmpty(DryingRows(awning));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AStandingAwningAirsTheSameTorchInAShower(bool handedOver)
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            if (handedOver)
            {
                var handover = WorldInteractionSystem.GatherActions(awning, Actor).Single(a => a.Name == "HandOverFixture");
                Assert.True(Act(awning, handover.Command));
                Assert.False(HeldFixtureActions.IsPlayerHeld(awning));
            }
            var wet = WetTorch(out var torch);
            float fuel = torch.GetPart<FuelPart>().FuelMass;
            var first = DryingRows(awning).Single();
            Assert.That(first.Display, Does.Contain("72% to 57%"));
            Assert.AreEqual(ActionTime.OneAction, first.Time);
            Assert.True(Act(awning, first.Command));
            Assert.AreEqual(.57f, wet.Moisture, .0001f);
            Assert.False(Act(awning, first.Command));
            foreach (var expected in new[] { .42f, .27f })
            {
                Assert.True(Act(awning, DryingRows(awning).Single().Command));
                Assert.AreEqual(expected, wet.Moisture, .0001f);
            }
            Assert.AreSame(Actor, torch.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(fuel, torch.GetPart<FuelPart>().FuelMass);
        }

        [TestCase("placement")]
        [TestCase("wet footing")]
        public void ChangedDryingConditionsRollBackTheExactMoisture(string change)
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var wet = WetTorch(out _);
            var row = DryingRows(awning).Single();
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    if (change == "placement") awning.GetPart<PackableFixturePart>().PlacementSerial++;
                    else wild.TileState.WriteCoating(AX, AY, "water", ZoneTileState.Permanent);
                }
            });
            Assert.False(Act(awning, row.Command));
            Assert.AreEqual(.72f, wet.Moisture, .0001f);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FairWeatherOrALooseAwningDoesNotOfferShelteredDrying(bool loose)
        {
            WaitForWeather(loose);
            WetTorch(out _);
            var awning = loose ? Place("CampAwning", AX + 1, AY) : InstallAwning();
            var cell = wild.GetEntityCell(awning);
            cell.IsVisible = cell.Explored = true;
            Assert.IsEmpty(DryingRows(awning));
        }

        // ── the capability ──

        [Test] public void AnAwningShadesItsOwnCellAndTheRingAroundItAndNoFurther()
        {
            var zone = new Zone(BeatingZoneId); Stand(zone, 10, 10);
            Assert.True(Covers(zone, 10, 10)); Assert.True(Covers(zone, 11, 11)); Assert.True(Covers(zone, 9, 9)); Assert.False(Covers(zone, 12, 10), "two cells away is out of the shade"); Assert.False(Covers(zone, 10, 13));
        }

        [Test] public void TheRadiusIsTheDataAndIsCappedAtTwo()
        {
            var zone = new Zone(BeatingZoneId); Stand(zone, 10, 10, radius: 2);
            Assert.True(Covers(zone, 12, 12)); Assert.False(Covers(zone, 13, 10)); Stand(new Zone("Overworld.16.17.0"), 20, 12, radius: 9);
            var far = new Zone("Overworld.16.18.0"); Stand(far, 20, 12, radius: 9); Assert.True(Covers(far, 22, 12)); Assert.False(Covers(far, 23, 12), "a radius of nine is still two");
        }

        [Test] public void ACarriedDroppedOrTakenUpAwningShadesNothing_Counter()
        {
            var zone = new Zone(BeatingZoneId);
            var carried = Factory.CreateEntity("CampAwning"); Assert.False(carried.GetPart<ShadePart>().Shading, "in a pack, or anywhere with no zone"); Assert.True(Pack.AddObject(carried)); Assert.False(carried.GetPart<ShadePart>().Shading);
            var dropped = Factory.CreateEntity("CampAwning"); Assert.True(zone.AddEntity(dropped, 10, 10)); Assert.False(Covers(zone, 10, 10), "a kit lying on the ground is inert: it is not set down");
            var loose = Stand(zone, 20, 12); loose.GetPart<InstallablePart>().State = InstallablePart.Loose; Assert.False(Covers(zone, 20, 12), "a taken-up (loose) kit shades nothing");
            Assert.False(Covers(zone, 30, 12), "and a cell with nothing near it is not shaded"); Assert.False(ShadePart.Covers(null, null));
        }

        // ── the glare ──

        [Test] public void StandingInTheShadeOfAnAwningKeepsTheGlareOff_AndStandingInTheSunDoesNot()
        {
            var zone = new Zone(BeatingZoneId); var sun = Traveller(zone, 30, 5); Expose(sun, zone, 30); Assert.AreEqual(3, Stacks(sun), "fixture: thirty bareheaded turns in the open is badly parched");
            BeatingGlareSystem.ResetForTests(); var shaded = Traveller(zone, 10, 10); zone.RemoveEntity(sun); Stand(zone, 11, 10);
            Expose(shaded, zone, 60); Assert.AreEqual(0, Stacks(shaded), "sixty turns of the Height hours in the awning's shade and not a mark");
        }

        [Test] public void LeavingTheShadeStartsTheCountAgainAndShadeBetweenExposureResetsIt()
        {
            var zone = new Zone(BeatingZoneId); var t = Traveller(zone, 10, 10); Stand(zone, 11, 10);
            Expose(t, zone, 20); Assert.AreEqual(0, Stacks(t));
            zone.RemoveEntity(t); zone.AddEntity(t, 30, 5); Expose(t, zone, 9); Assert.AreEqual(0, Stacks(t), "nine exposed turns is not yet a stack");
            zone.RemoveEntity(t); zone.AddEntity(t, 10, 10); Expose(t, zone, 1);   // one turn in the shade resets the streak
            zone.RemoveEntity(t); zone.AddEntity(t, 30, 5); Expose(t, zone, 9); Assert.AreEqual(0, Stacks(t), "shade is relief, not a pause button");
            Expose(t, zone, 1); Assert.AreEqual(1, Stacks(t), "ten in a row out in the sun parches one stack");
        }

        [Test] public void AHatAndARoofStillAnswerTheGlareAndAnAwningTakenUpAnswersNothing_Counters()
        {
            var zone = new Zone(BeatingZoneId); var t = Traveller(zone, 30, 5); var awning = Stand(zone, 31, 5); Expose(t, zone, 40); Assert.AreEqual(0, Stacks(t), "fixture: shaded");
            awning.GetPart<InstallablePart>().State = InstallablePart.Loose; BeatingGlareSystem.ResetForTests(); Expose(t, zone, 40); Assert.AreEqual(3, Stacks(t), "the same awning taken up shades no one");
            var roofed = Traveller(zone, 40, 5); roofed.GetPart<PhysicsPart>(); zone.GetCell(40, 5).IsInterior = true; BeatingGlareSystem.ResetForTests(); Expose(roofed, zone, 40); Assert.AreEqual(0, Stacks(roofed), "a roof is still a roof");
        }

        // ── set down, take up, content ──

        [Test] public void TheSetDownVerbStandsTheAwningAndTakingItUpEndsTheShade()
        {
            var kit = Carry("CampAwning"); var row = SetDownRows(kit).First(r => r.Display.StartsWith("set down east")); Assert.True(Act(kit, row.Command), string.Join("|", MessageLog.GetRecent(3)));
            var cell = wild.GetEntityCell(kit); Assert.True(HeldFixtureActions.IsPlayerHeld(kit)); Assert.True(ShadePart.Covers(wild, wild.GetCell(cell.X + 1, cell.Y)), "the ring around it is shaded once it stands");
            StringAssert.Contains("shades the ground under it", Read(kit));
            var take = WorldInteractionSystem.GatherActions(kit, Actor).Single(a => a.Name == "TakeUpFixture"); Assert.True(Act(kit, take.Command)); Assert.False(ShadePart.Covers(wild, wild.GetCell(cell.X, cell.Y)), "taken up it shades nothing");
            StringAssert.DoesNotContain("shades the ground", Read(kit), "taken up, the state line is gone");
            var g = new List<string>(); UseGuides.Collect(kit, null, null, Actor, g); StringAssert.Contains("Carried or taken up, it shades nothing", string.Join(" ", g));
        }

        string Read(Entity e) { var l = new List<string>(); StateReader.Collect(e, true, wild, wild.GetEntityCell(e), Actor, l); return string.Join(" ", l); }

        [Test] public void TheFullReaderTellsAViewerStandingInItsShadeSoAndOnlyThen_Counter()
        {
            var awning = Stand(wild, AX + 1, AY);                    // the actor stands beside it: inside the ring
            StringAssert.Contains("You are standing in it", Read(awning));
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, AX - 3, AY)); StringAssert.DoesNotContain("You are standing in it", Read(awning), "three cells off is outside the ring");
            var wide = Stand(wild, 10, 5, radius: 2); wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, 12, 7));
            StringAssert.Contains("You are standing in it", Read(wide), "a wider awning reaches two cells");
            wide.GetPart<InstallablePart>().State = InstallablePart.Loose; StringAssert.DoesNotContain("You are standing in it", Read(wide), "taken up it shades no one, so it says nothing of the sort");
        }

        [Test] public void TheKitIsRegisteredStockedAndShadeIsASavedCapability()
        {
            var def = PackableFixtureRegistry.Get("camp-awning"); Assert.NotNull(def); Assert.AreEqual(PlacementCheck.OpenGround, def.GroundClass); Assert.False(def.Solid);
            var made = Factory.CreateEntity("CampAwning"); Assert.NotNull(made.GetPart<ShadePart>()); Assert.True(made.GetPart<PhysicsPart>().Takeable); Assert.AreEqual("camp-awning", made.GetPart<PackableFixturePart>().Kind);
            Assert.True(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")).Contains("\"CampAwning\""), "the Tinker stocks it");
            made.GetPart<ShadePart>().Radius = 2; var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(made).GetPart<ShadePart>(); Assert.AreEqual(2, copy.Radius);
        }

        InventoryAction[] PackAir(Entity item) => Actions(item)
            .Where(row => row.Command.StartsWith("AirOutHere|", StringComparison.Ordinal)).ToArray();

        [TestCase(false)]
        [TestCase(true)]
        public void PackDryHeatAndAwningCanBeComparedAndChosenIndependently(bool byFire)
        {
            WaitForWeather(true);
            InstallAwning();
            var fire = Place("SpreadCookingCoals", AX - 1, AY);
            var cell = wild.GetEntityCell(fire);
            cell.IsVisible = cell.Explored = true;
            var wet = WetTorch(out var torch);
            var choices = PackAir(torch);
            Assert.AreEqual(2, choices.Length);
            var air = choices.Single(a => a.Display.Contains("awning east"));
            var heat = choices.Single(a => a.Display.StartsWith("dry by ") && a.Display.Contains("west"));
            Assert.That(air.Display, Does.Contain("72% to 57%"));
            Assert.That(heat.Display, Does.Contain("72% to 47%"));
            Assert.True(Act(torch, byFire ? heat.Command : air.Command));
            Assert.AreEqual(byFire ? .47f : .57f, wet.Moisture, .0001f);
            Assert.False(Act(torch, byFire ? air.Command : heat.Command), "Refresh the old moisture quote.");
        }

        [Test]
        public void PackAirKeepsBothWetItemsAndTheAwningMenuIndependent()
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var first = WetTorch(out var torch);
            var second = WetTorch(out var other);
            var world = DryingRows(awning);
            Assert.AreEqual(2, world.Length);
            var row = PackAir(torch).Single();
            var sibling = PackAir(other).Single();
            Assert.That(row.Display, Does.Contain("awning east").And.Contain("72% to 57%"));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(2, DryingRows(awning).Length);
            Assert.True(Act(torch, row.Command));
            Assert.AreEqual(.57f, first.Moisture, .0001f);
            Assert.AreEqual(.72f, second.Moisture, .0001f);
            Assert.True(Act(awning, world.Single(a => a.Command.Contains(Uri.EscapeDataString(other.ID))).Command));
            Assert.AreEqual(.57f, second.Moisture, .0001f);
            Assert.False(Act(other, sibling.Command));
            Assert.AreSame(Actor, other.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("moved")]
        [TestCase("hidden")]
        [TestCase("puddle")]
        public void PackAirChecksTheSelectedAwningEvenAfterTheAction(string change)
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var wet = WetTorch(out var torch);
            var row = PackAir(torch).Single();
            Actor.AddPart(new FiftyWorldEventProbe
            {
                Callback = e =>
                {
                    if (e.ID != "AfterInventoryAction") return;
                    if (change == "moved") awning.GetPart<PackableFixturePart>().PlacementSerial++;
                    if (change == "hidden") awning.GetPart<RenderPart>().Visible = false;
                    if (change == "puddle") wild.TileState.WriteCoating(AX, AY, "water", ZoneTileState.Permanent);
                }
            });
            Assert.False(Act(torch, row.Command));
            Assert.AreEqual(.72f, wet.Moisture, .0001f);
        }

        [Test]
        public void PackAirIsAbsentInFairWeatherAtAnAwning()
        {
            WaitForWeather(false);
            InstallAwning();
            WetTorch(out var torch);
            Assert.IsEmpty(PackAir(torch));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PackAirAndTheWetBellowsOwnMoveBothSurviveBrowsing(bool useBellows)
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var bellows = Carry("HandBellows");
            var wet = new WetEffect(.5f);
            Assert.True(bellows.ApplyEffect(wet));
            wet.Moisture = .5f;
            var gas = new Entity { ID = "test-mist" };
            gas.Tags["Gas"] = "";
            gas.AddPart(new RenderPart { Visible = true, DisplayName = "mist" });
            gas.AddPart(new PhysicsPart { Takeable = false, Solid = false });
            gas.AddPart(new GasPoolPart { Density = 30 });
            Assert.True(wild.AddEntity(gas, AX - 1, AY));
            foreach (var cell in new[] { wild.GetCell(AX - 1, AY), wild.GetCell(AX - 2, AY) })
                cell.IsVisible = cell.Explored = true;

            var rows = Actions(bellows);
            var push = rows.Single(a => a.Command.StartsWith("PushGas|", StringComparison.Ordinal));
            var dry = rows.Single(a => a.Command.StartsWith("AirOutHere|", StringComparison.Ordinal));
            Assert.AreEqual(1, DryingRows(awning).Length);
            var cloud = WorldInteractionSystem.GatherCellActions(gas, wild.GetEntityCell(gas), Actor);
            Assert.AreEqual(1, cloud.Count(a => a.Command == push.Command));
            Assert.True(Act(bellows, useBellows ? push.Command : dry.Command));
            Assert.AreEqual(useBellows ? .5f : .35f, wet.Moisture, .0001f);
            Assert.AreEqual(useBellows ? AX - 2 : AX - 1, wild.GetEntityCell(gas).X);
        }

        [Test]
        public void PackAirDoesNotSubstituteAnotherNearbyAwning()
        {
            WaitForWeather(true);
            var east = InstallAwning();
            var west = Carry("CampAwning");
            Assert.True(Act(west, SetDownRows(west).First(r => r.Display.StartsWith("set down west")).Command));
            var cell = wild.GetEntityCell(west);
            cell.IsVisible = cell.Explored = true;
            var wet = WetTorch(out var torch);
            var rows = PackAir(torch);
            Assert.AreEqual(2, rows.Length);
            east.GetPart<PackableFixturePart>().PlacementSerial++;
            Assert.False(Act(torch, rows.Single(r => r.Display.Contains("east")).Command));
            Assert.AreEqual(.72f, wet.Moisture, .0001f);
            Assert.True(Act(torch, rows.Single(r => r.Display.Contains("west")).Command));
            Assert.AreEqual(.57f, wet.Moisture, .0001f);
        }

        [TestCase("dry")]
        [TestCase("stack")]
        [TestCase("frozen")]
        public void PackAirRequiresOneWetUnfrozenItem(string exception)
        {
            WaitForWeather(true);
            var awning = InstallAwning();
            var wet = WetTorch(out var torch);
            if (exception == "dry") wet.Moisture = 0f;
            if (exception == "frozen") Assert.True(torch.ApplyEffect(new FrozenEffect()));
            if (exception == "stack")
            {
                if (!torch.HasPart<StackerPart>()) torch.AddPart(new StackerPart());
                torch.GetPart<StackerPart>().StackCount = 2;
            }
            Assert.IsEmpty(PackAir(torch));
            Assert.IsEmpty(DryingRows(awning));
        }

    }
}
