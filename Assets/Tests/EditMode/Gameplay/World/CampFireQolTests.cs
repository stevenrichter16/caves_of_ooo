using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Quality-of-life verbs and labels for the campfire family (Docs/MACHINE-INVENTED-USES.md section 3e): feed to full and stoke in one press, hotkeys, the time of day a rest runs to,
    /// what a rest heals, strikes shown wherever the striker is, a hint when the flint is worn, and a warning before lighting a slick beside your camp.
    /// </summary>
    public sealed class CampFireQolTests : FiftyWorldFixture
    {
        const string Oil = "oil";

        [SetUp] public void SetupQol()
        {
            Diag.ResetAll(); MessageLog.Clear(); TileReactionSystem.ResetForTests();
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
        }
        [TearDown] public void TearDownQol() { TileReactionSystem.ResetForTests(); }

        Entity Hearth(float fuel = 5f, float temperature = 25f) { var h = Place("CampHearth", 11, 10); h.GetPart<PhysicsPart>().Takeable = false; h.GetPart<FuelPart>().FuelMass = fuel; h.GetPart<ThermalPart>().Temperature = temperature; return h; }
        Entity Striker(int strikes = 20) { var s = Carry("FlintStriker"); s.GetPart<FlintStrikerPart>().Strikes = strikes; return s; }
        void Timber(int n) { for (int i = 0; i < n; i++) Carry("SalvagedTimber"); }
        float Fuel(Entity h) => h.GetPart<FuelPart>().FuelMass;
        InventoryAction Row(Entity h, string name) => Actions(h).SingleOrDefault(a => a.Name == name);
        Cell VisibleOilCell()
        {
            Zone.TileState.WriteCoating(11, 10, Oil, 5);
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            return cell;
        }

        // ── hotkeys ──

        [Test] public void TheHearthRowsCarryHotkeys()
        {
            var h = Hearth(5); Timber(3); Striker();
            Assert.AreEqual('f', Row(h, "FeedCookingFire").Key); Assert.AreEqual('l', Row(h, "RelightCookingFire").Key); Assert.AreEqual('u', Row(h, "FeedCookingFireFull").Key); Assert.AreEqual('t', Row(h, "StokeCookingFire").Key);
        }

        // A dropped camp kit has no fire clock until installed.
        static void InstallForForecast(Entity h)
        {
            var install = h.GetPart<InstallablePart>();
            if (install == null) h.AddPart(install = new InstallablePart());
            install.State = InstallablePart.Installed;
        }

        [TestCase("FieldCampfire", 0.5f)]
        [TestCase("CampHearth", 0.25f)]
        [TestCase("SpreadCookingCoals", 1f)]
        public void TimberQuoteShowsActualRoomAndDoesNotAskToRelightABurningFire(string blueprint, float room)
        {
            var h = Place(blueprint);
            if (blueprint == "CampHearth") InstallForForecast(h);
            h.GetPart<PhysicsPart>().Takeable = false;
            var fuel = h.GetPart<FuelPart>();
            fuel.FuelMass = fuel.MaxFuel - room;
            h.GetPart<ThermalPart>().Temperature = 450f;
            Timber(2);
            var row = Row(h, "FeedCookingFire");
            string units = room.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string lost = (10 - room).ToString(System.Globalization.CultureInfo.InvariantCulture);
            StringAssert.Contains("+" + units + " fuel", row.Display);
            StringAssert.Contains(lost + " lost", row.Hint);
            StringAssert.Contains("already lit", row.Hint);
            Assert.IsNull(Row(h, "FeedCookingFireFull"));
            Assert.True(Act(h, row.Command));
            Assert.AreEqual(fuel.MaxFuel, Fuel(h));
            Assert.AreEqual(1, Count("SalvagedTimber"));
            var log = string.Join(" ", MessageLog.GetRecent(2));
            StringAssert.Contains("+" + units + " fuel", log);
            StringAssert.DoesNotContain("needs flame", log);
        }

        [TestCase(25, "FeedCookingFireFull")]
        [TestCase(450, "FeedCookingFireFull")]
        [TestCase(25, "StokeCookingFire")]
        public void TimberQuoteGivesFractionalGainForTheSelectedLoad(int temperature, string command)
        {
            var h = Hearth(14.75f, temperature);
            Timber(4);
            var s = Striker();
            var single = Row(h, "FeedCookingFire");
            StringAssert.Contains("+10 fuel", single.Display);
            StringAssert.DoesNotContain("lost", single.Hint);
            var row = Row(h, command);
            StringAssert.Contains("+15.25 fuel", row.Hint);
            StringAssert.Contains("4.75 lost", row.Hint);
            bool light = command == "StokeCookingFire";
            Assert.True(Act(h, row.Command));
            Assert.AreEqual(30f, Fuel(h));
            Assert.AreEqual(2, Count("SalvagedTimber"));
            Assert.AreEqual(light ? 19 : 20, s.GetPart<FlintStrikerPart>().Strikes);
            var log = string.Join(" ", MessageLog.GetRecent(2));
            StringAssert.Contains("+15.25 fuel", log);
            Assert.That(log.Contains("needs flame"), Is.EqualTo(temperature == 25 && !light));
        }

        [Test] public void TimberQuoteDoesNotChargeForResidualHeatOrOfferPermanentFireFuel()
        {
            var h = Hearth(0, 450);
            Timber(2);
            var s = Striker(3);
            var row = Row(h, "StokeCookingFire");
            StringAssert.DoesNotContain("1 strike", row.Display + row.Hint);
            StringAssert.Contains("hot", row.Hint);
            Assert.True(Act(h, row.Command));
            Assert.AreEqual(3, s.GetPart<FlintStrikerPart>().Strikes);
            StringAssert.DoesNotContain("needs flame", string.Join(" ", MessageLog.GetRecent(2)));
            var other = Place("Campfire", 9, 10);
            other.GetPart<FuelPart>().FuelMass = 100;
            Timber(1);
            Assert.IsNull(Row(other, "FeedCookingFire"));
        }

        [TestCase(450, 1, 0.25f, "about 40 extra turns")]
        [TestCase(151, 20, 0.25f, "No extra flame time")]
        [TestCase(308.73346f, 20, 0.5f, "No extra flame time")]
        public void FireTimePreviewSeparatesAddedFuelFromThisFlame(float heat, float before, float burn, string expected)
        {
            var h = Hearth(before, heat);
            InstallForForecast(h);
            h.GetPart<FuelPart>().BurnRate = burn;
            Timber(3);
            StringAssert.Contains(expected, Row(h, "FeedCookingFire").Hint);
            Assert.AreEqual(before, Fuel(h));
            Assert.AreEqual(heat, h.GetPart<ThermalPart>().Temperature);
            Assert.AreEqual(3, Count("SalvagedTimber"));
            Assert.AreEqual(0, Clock.TickCount);
        }

        [TestCase("cold")] [TestCase("invalid")] [TestCase("capped")] [TestCase("indefinite")]
        public void FireTimePreviewDoesNotGuessAnUnknownOrUnlitHorizon(string state)
        {
            var h = Hearth(5, state == "cold" ? 25 : 450);
            InstallForForecast(h);
            Timber(1);
            if (state == "invalid") h.GetPart<FuelPart>().BurnRate = 0;
            if (state == "capped")
            {
                h.GetPart<FuelPart>().BurnRate = .00001f;
                h.GetPart<ThermalPart>().AmbientDecayRate = .00001f;
            }
            if (state == "indefinite")
            {
                Zone.RemoveEntity(h);
                h = Place("SpreadCookingCoals");
                h.GetPart<FuelPart>().FuelMass = 5;
                h.GetPart<ThermalPart>().AmbientDecayRate = 0;
            }
            var hint = Row(h, "FeedCookingFire").Hint;
            StringAssert.DoesNotContain("extra turn", hint);
            StringAssert.DoesNotContain("No extra flame time", hint);
        }

        // ── feed to full ──

        [Test] public void FeedToFullFeedsAsManyTimberAsFitInOneAction_AndTheRowSaysHowMany()
        {
            var h = Hearth(5); Timber(6); var row = Row(h, "FeedCookingFireFull"); StringAssert.Contains("3 timber", row.Display); StringAssert.Contains("+25", row.Display);
            Assert.True(Act(h, "FeedCookingFireFull"), string.Join("|", MessageLog.GetRecent(2))); Assert.AreEqual(30f, Fuel(h), 0.001f); Assert.AreEqual(3, Count("SalvagedTimber"));
        }

        [Test] public void FeedToFullTakesExactlyWhatFitsWhenItFitsWhole()
        {
            var h = Hearth(10); Timber(6); StringAssert.Contains("2 timber", Row(h, "FeedCookingFireFull").Display); Assert.True(Act(h, "FeedCookingFireFull")); Assert.AreEqual(30f, Fuel(h), 0.001f); Assert.AreEqual(4, Count("SalvagedTimber"));
        }

        [Test] public void FeedToFullIsNotOfferedForASingleTimberOrAFullFire_Counters()
        {
            var h = Hearth(25); Timber(6); Assert.IsNull(Row(h, "FeedCookingFireFull"), "room for one timber: the ordinary feed row is enough"); Assert.NotNull(Row(h, "FeedCookingFire"));
            h.GetPart<FuelPart>().FuelMass = 30; Assert.IsNull(Row(h, "FeedCookingFireFull")); Assert.IsNull(Row(h, "FeedCookingFire"));
            var low = Hearth(5); Zone.RemoveEntity(h); Zone.RemoveEntity(low); var again = Hearth(5); while (Count("SalvagedTimber") > 0) Pack.RemoveObject(Pack.Objects.First(o => o.BlueprintName == "SalvagedTimber")); Timber(1); Assert.IsNull(Row(again, "FeedCookingFireFull"), "one timber carried");
        }

        [Test] public void FeedToFullGivesTheTimberBackWhenAnOuterStepFails()
        {
            var h = Hearth(5); Timber(6); FailAfter(); Assert.False(Act(h, "FeedCookingFireFull")); Assert.AreEqual(5f, Fuel(h), 0.001f); Assert.AreEqual(6, Count("SalvagedTimber"));
        }

        [Test] public void FeedToFullWithoutTimberOrWithAFullFireIsRefused_Forged()
        {
            var h = Hearth(5); Assert.False(Act(h, "FeedCookingFireFull")); Assert.AreEqual(5f, Fuel(h), 0.001f); Timber(3); h.GetPart<FuelPart>().FuelMass = 30; Assert.False(Act(h, "FeedCookingFireFull")); Assert.AreEqual(3, Count("SalvagedTimber"));
        }

        // ── stoke: feed and light in one ──

        [Test] public void StokeFeedsAndLightsAColdEmptyHearthInOneActionAndLightsItAtOnce()
        {
            var h = Hearth(0); Timber(2); var s = Striker(); var row = Row(h, "StokeCookingFire"); StringAssert.Contains("2 timber", row.Display); StringAssert.Contains("1 strike", row.Display);
            Assert.True(Act(h, "StokeCookingFire"), string.Join("|", MessageLog.GetRecent(3))); Assert.AreEqual(20f, Fuel(h), 0.001f); Assert.AreEqual(450f, h.GetPart<ThermalPart>().Temperature, 0.001f);
            Assert.AreEqual(19, s.GetPart<FlintStrikerPart>().Strikes); Assert.AreEqual(0, Count("SalvagedTimber")); Assert.True(h.GetPart<LightSourcePart>().Enabled);
        }

        [Test] public void StokeIsOnlyOfferedWhenThereIsBothTimberToFeedAndAFlameToLightWith_Counters()
        {
            var h = Hearth(0); Striker(); Assert.IsNull(Row(h, "StokeCookingFire"), "no timber"); Timber(2); Assert.NotNull(Row(h, "StokeCookingFire"));
            var noFlame = Hearth(0); Zone.RemoveEntity(h); Zone.RemoveEntity(noFlame); var cold = Hearth(0); Pack.RemoveObject(Pack.Objects.First(o => o.BlueprintName == "FlintStriker")); Assert.IsNull(Row(cold, "StokeCookingFire"), "no flame");
        }

        [Test] public void StokeGivesEverythingBackWhenAnOuterStepFails()
        {
            var h = Hearth(0); Timber(2); var s = Striker(); FailAfter(); Assert.False(Act(h, "StokeCookingFire"));
            Assert.AreEqual(0f, Fuel(h), 0.001f); Assert.AreEqual(25f, h.GetPart<ThermalPart>().Temperature, 0.001f); Assert.AreEqual(20, s.GetPart<FlintStrikerPart>().Strikes); Assert.AreEqual(2, Count("SalvagedTimber"));
        }

        // ── name the time, preview the rest ──

        const int Band = WorldClock.BandLengthTicks;
        [TestCase(0, "Height", "6 hours")]
        [TestCase(Band * 5 / 6, "Height", "1 hour")]
        [TestCase(Band - 1, "Height", "less than an hour")]
        [TestCase(Band, "Dusk", "6 hours")]
        [TestCase(Band * 2 + Band * 8 / 15, "Dark", "about 3 hours")]
        [TestCase(WorldClock.DayLengthTicks - 1, "Dawn", "less than an hour")]
        public void SleepingAndWaitingShowTheirActualIntervals(int tick, string wake, string duration)
        {
            Clock.AdvanceClock(tick);
            var fire = Place("Campfire");
            var bed = Place("Bedroll", 10, 10);
            Assert.AreEqual("rest (less than an hour)", Row(fire, "Rest").Display);
            Assert.AreEqual($"rest until {wake} ({duration})", Row(fire, "RestNextBand").Display);
            Assert.That(Row(bed, "Sleep").Display, Does.Contain("less than an hour"));
            Assert.AreEqual($"sleep until {wake} ({duration})", Row(bed, "SleepNextBand").Display);
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.True(Act(fire, "RestUntilNextBand"));
            Assert.AreEqual((tick / Band + 1) * Band, Clock.TickCount);
        }

        [TestCase("guest-bed-west")] [TestCase("guest-bed-east")]
        public void AFreeBedStillCostsTime(string id)
        {
            var guest = Place("Grass");
            guest.AddPart(new MorrowfastQuestPropPart { ComponentId = id });
            Clock.AdvanceClock(Band * 2 - Band / 30);
            Assert.That(Row(guest, "RestGuest").Display, Does.Contain("free").And.Contain("less than an hour"));
            Assert.That(Row(guest, "RestGuestNextBand").Display, Does.Contain("until Dusk").And.Contain("free").And.Contain("less than an hour"));
            Assert.AreEqual(Band * 2 - Band / 30, Clock.TickCount);
        }

        [Test]
        public void UseLocalTimeAndDoNotPromiseAWakePeriodAfterTheClockLimit()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.2.3.1");
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            var fire = Place("Campfire");
            var bed = Place("Bedroll", 11, 11);
            Assert.That(Row(fire, "RestNextBand").Display, Does.Contain("Half-Bright"));
            var adjacent = Row(bed, "SleepNextBand");
            Assert.True(adjacent.IsDisabled);
            Assert.That(adjacent.DisabledReason, Does.Contain("Step onto"));
            Assert.That(adjacent.Display, Does.Contain("Half-Bright"));
            Clock.AdvanceClock(int.MaxValue - 1);
            Assert.That(Row(fire, "RestNextBand").Display, Does.Not.Contain("Bright").And.Not.Contain("hours"));
            Assert.That(Row(bed, "SleepNextBand").Display, Does.Not.Contain("Bright").And.Not.Contain("hours"));
        }

        [Test]
        public void FiniteFireRetainsFuelAndHealthAlongsideTheInterval()
        {
            Clock.AdvanceClock(Band - Band / 15);
            var hearth = Hearth(30, 450);
            Actor.GetStat("Hitpoints").BaseValue = 3;
            var rest = Row(hearth, "HearthRest");
            var wait = Row(hearth, "HearthRestBand");
            Assert.That(rest.Display, Does.Contain("heals").And.Contain("fuel"));
            Assert.That(rest.Hint, Does.Contain("less than an hour").And.Not.Contain("night"));
            Assert.That(wait.Display, Does.Contain("until Height").And.Contain("fuel"));
            Assert.That(wait.Hint, Does.Contain("less than an hour"));
            Assert.AreEqual(30f, Fuel(hearth));
            Assert.AreEqual(Band - Band / 15, Clock.TickCount);
        }

        [Test] public void RestRowsNameTheTimeOfDayYouWakeIn()
        {
            var h = Hearth(30, 450); Assert.AreEqual(0, Clock.TickCount); StringAssert.Contains("until Height", Row(h, "HearthRestBand").Display);
            Clock.AdvanceClock(2 * Band); h.GetPart<FuelPart>().FuelMass = 30; h.GetPart<ThermalPart>().Temperature = 450; StringAssert.Contains("until Dark", Row(h, "HearthRestBand").Display, "Dusk ends at Dark");
            Clock.AdvanceClock(Band); h.GetPart<ThermalPart>().Temperature = 450; StringAssert.Contains("until Dawn", Row(h, "HearthRestBand").Display);
        }

        [Test] public void RestRowsSayWhatTheRestWillHeal_AndSayNothingAtFullHealth()
        {
            var h = Hearth(30, 450); Actor.GetStat("Hitpoints").BaseValue = 3; int max = Actor.GetStat("Hitpoints").Max; StringAssert.Contains("heals " + (max - 3), Row(h, "HearthRest").Display);
            StringAssert.Contains("heals " + (max - 3), Row(h, "HearthRestBand").Display); Actor.GetStat("Hitpoints").BaseValue = max; StringAssert.DoesNotContain("heals", Row(h, "HearthRest").Display);
        }

        // ── strikes wherever the striker shows ──

        [Test] public void TheStrikerNameShowsItsStrikesAndNothingElseGainsASuffix()
        {
            var s = Striker(17); Assert.AreEqual("flint striker [17]", s.GetDisplayName()); s.GetPart<FlintStrikerPart>().Strikes = 0; Assert.AreEqual("flint striker [0]", s.GetDisplayName());
            Assert.AreEqual("torch", Factory.CreateEntity("Torch").GetDisplayName()); Assert.AreEqual("camp hearth", Factory.CreateEntity("CampHearth").GetDisplayName());
        }

        [Test] public void TheRelightAndCellRowsSayHowManyStrikesAreLeft()
        {
            var h = Hearth(10); Striker(17); StringAssert.Contains("1 strike, 17 left", Row(h, "RelightCookingFire").Display);
            Zone.RemoveEntity(h); var coals = Place("SpreadCookingCoals", 9, 10); coals.GetPart<FuelPart>().FuelMass = 10; coals.GetPart<ThermalPart>().Temperature = 500;
            Place("Grass", 11, 10); var rows = new System.Collections.Generic.List<InventoryAction>(); WorldInteractionSystem.AppendIgnitionActions(rows, VisibleOilCell(), Actor);
            StringAssert.Contains("1 strike, 17 left", rows.Single().Display);
        }

        [Test] public void TheLiveCMenuCompositionStillCarriesTheLightItRow()
        {
            Striker(17); var grass = Place("Grass", 11, 10);
            var rows = WorldInteractionSystem.GatherCellActions(grass, VisibleOilCell(), Actor); StringAssert.Contains("1 strike, 17 left", rows.Single(a => a.Name == "LightCell").Display, "the input handler builds the menu only through this composition, so the ignition row must come through it");
        }

        [Test] public void TheFiresOwnMenuOffersToLightTheTorchInHandAtIt_RunByTheTorch_AndNoOtherCellDoes()
        {
            var torch = Carry("Torch"); Assert.True(InventorySystem.Equip(Actor, torch), "fixture: a torch in hand"); Assert.True(Act(torch, "ExtinguishTorch")); Place("Grass", 10, 11);
            var coals = Place("SpreadCookingCoals", 11, 10); coals.GetPart<FuelPart>().FuelMass = 0; coals.GetPart<ThermalPart>().Temperature = 25; Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Name == "Light"), "cold coals are not a flame to light it at");
            coals.GetPart<FuelPart>().FuelMass = 10; coals.GetPart<ThermalPart>().Temperature = 500;
            Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Name == "Light"), "unseen coals offer no advice about their flame");
            var cell = Zone.GetCell(11, 10); cell.IsVisible = cell.Explored = true;
            var rows = CellMenu(11, 10).Where(a => a.Name == "Light").ToArray(); Assert.AreEqual(1, rows.Length, string.Join(" / ", CellMenu(11, 10).Select(a => a.Display))); Assert.AreSame(torch, rows[0].Via); Assert.That(rows[0].Command, Does.StartWith("LightTorch|").And.Contain(coals.ID));
            Assert.IsEmpty(CellMenu(10, 11).Where(a => a.Name == "Light"), "a cell with no fire"); Assert.True(ChooseRow(rows[0], 11, 10), string.Join("|", MessageLog.GetRecent(3))); Assert.True(torch.GetPart<ThermalPart>().IsAflame);
            Assert.IsEmpty(CellMenu(11, 10).Where(a => a.Via == torch), "a torch already lit offers nothing at all at the fire (not even to put it out: that is about the torch, not the fire)");
        }

        [Test] public void EveryBurningFireBesideYouOffersToLightTheTorch_NotJustTheFirstTheCommandWouldUse()
        {
            var torch = Carry("Torch"); Assert.True(InventorySystem.Equip(Actor, torch)); Assert.True(Act(torch, "ExtinguishTorch"));
            foreach (var x in new[] { 11, 9 })
            {
                var c = Place("SpreadCookingCoals", x, 10);
                c.GetPart<FuelPart>().FuelMass = 10; c.GetPart<ThermalPart>().Temperature = 500;
                var cell = Zone.GetCell(x, 10); cell.IsVisible = cell.Explored = true;
            }
            Assert.AreEqual(1, CellMenu(11, 10).Count(a => a.Name == "Light")); Assert.AreEqual(1, CellMenu(9, 10).Count(a => a.Name == "Light"), "the second fire offers it too");
            var far = Place("SpreadCookingCoals", 13, 10); far.GetPart<FuelPart>().FuelMass = 10; far.GetPart<ThermalPart>().Temperature = 500;
            var farCell = Zone.GetCell(13, 10); farCell.IsVisible = farCell.Explored = true;
            Assert.IsEmpty(CellMenu(13, 10).Where(a => a.Name == "Light"), "a distant fire is not beside you");
        }

        [Test] public void AWornFlintSaysToKnapItWhereAFlameWasWanted()
        {
            var h = Hearth(10); Striker(0); Carry("IronSpikeComponent"); StringAssert.Contains("knap", Row(h, "RelightCookingFire").DisabledReason.ToLowerInvariant());
            var torch = Place("Torch", 11, 11); Assert.True(Act(torch, "ExtinguishTorch")); Assert.False(Act(torch, "LightTorch")); StringAssert.Contains("knap", string.Join("|", MessageLog.GetRecent(4)).ToLowerInvariant());
        }

        [Test] public void NoKnapHintWithoutAWornStriker_Counter()
        {
            var h = Hearth(10); Striker(5); var row = Row(h, "RelightCookingFire"); Assert.False(row.IsDisabled, "a usable striker relights"); var plain = Hearth(10); Zone.RemoveEntity(plain);
            Pack.RemoveObject(Pack.Objects.First(o => o.BlueprintName == "FlintStriker")); StringAssert.DoesNotContain("knap", Row(h, "RelightCookingFire").DisabledReason.ToLowerInvariant());
        }

        // ── small text saying what the highlighted row does ──

        [Test] public void TheStokeRowSaysWhatItDoes_AndTheStrikeItCosts()
        {
            var h = Hearth(0); Timber(2); var s = Striker(); var stoke = Row(h, "StokeCookingFire");
            StringAssert.Contains("adds all the timber", stoke.Hint.ToLowerInvariant()); StringAssert.Contains("lights it", stoke.Hint); StringAssert.Contains("1 strike", stoke.Hint);
            Pack.RemoveObject(s); Zone.RemoveEntity(h); var torchHearth = Hearth(0); var torch = Carry("Torch"); Assert.True(InventorySystem.Equip(Actor, torch));
            StringAssert.DoesNotContain("strike", Row(torchHearth, "StokeCookingFire").Hint, "a torch costs no strike, so the hint does not mention one");
        }

        [Test] public void TheOtherFireRowsAndTheRestRowsDescribeThemselvesToo()
        {
            var h = Hearth(5); Timber(3); Striker(); foreach (var name in new[] { "FeedCookingFire", "FeedCookingFireFull", "RelightCookingFire" }) Assert.IsNotEmpty(Row(h, name).Hint, name);
            var lit = Hearth(30, 450); Zone.RemoveEntity(h); foreach (var name in new[] { "HearthRest", "HearthRestBand" }) Assert.IsNotEmpty(Row(lit, name).Hint, name);
            StringAssert.Contains("next time of day", Row(lit, "HearthRestBand").Hint);
        }

        [TestCase(75, 50)]
        [TestCase(50, 25)]
        [TestCase(10, 0)]
        public void DryGearQuotesItsMoistureChangeWithoutAnExtraHint(int before, int after)
        {
            var gear = Carry("Dagger");
            Assert.True(gear.ApplyEffect(new WetEffect(before / 100f)));
            var lit = Hearth(10, 450);
            var dry = Row(lit, "DryGear");
            Assert.NotNull(dry);
            Assert.AreEqual($"dry {gear.GetDisplayName()} ({before}% to {after}%)", dry.Display);
            Assert.IsEmpty(dry.Hint, "a row the label already explains stays bare");
            Assert.AreEqual("DryGear|" + System.Uri.EscapeDataString(gear.ID), dry.Command);
            Assert.AreEqual(ActionTime.OneAction, dry.Time);

            Assert.True(Act(lit, dry.Command));
            Assert.AreEqual(after / 100f, gear.GetEffect<WetEffect>()?.Moisture ?? 0f, 0.0001f);
        }

        [Test] public void HintsWrapAtWordBoundariesWithinTheWidthAndEndWithATildeWhenCut()
        {
            var lines = WorldActionMenuUI.WrapHint("Adds all the timber the fire will take, then lights it from a flame you carry, in one action.", 30, 3);
            CollectionAssert.AreEqual(new[] { "Adds all the timber the fire", "will take, then lights it from", "a flame you carry, in one~" }, lines); Assert.True(lines.All(l => l.Length <= 30), string.Join(" / ", lines));
            var fits = WorldActionMenuUI.WrapHint("Adds one timber.", 30, 3); Assert.AreEqual(1, fits.Count); Assert.AreEqual("Adds one timber.", fits[0], "short text is not cut or marked");
        }

        [Test] public void WrappingToleratesEmptyBlankAndLongUnbrokenText_Adversarial()
        {
            Assert.IsEmpty(WorldActionMenuUI.WrapHint(null, 30, 3)); Assert.IsEmpty(WorldActionMenuUI.WrapHint("   ", 30, 3)); Assert.IsEmpty(WorldActionMenuUI.WrapHint("text", 2, 3)); Assert.IsEmpty(WorldActionMenuUI.WrapHint("text", 30, 0));
            var longWord = WorldActionMenuUI.WrapHint(new string('x', 200), 20, 3); Assert.AreEqual(3, longWord.Count); Assert.True(longWord.All(l => l.Length <= 20)); Assert.True(longWord[2].EndsWith("~"));
            var exact = WorldActionMenuUI.WrapHint("aaaa bbbb", 9, 1); Assert.AreEqual("aaaa bbbb", exact.Single());
        }

        [Test] public void TheMenuReservesHintRowsOnlyWhenARowHasAHint_AndShowsTheHighlightedRowsHint()
        {
            var bare = new System.Collections.Generic.List<InventoryAction> { new InventoryAction("A", "alpha", "A"), new InventoryAction("B", "beta", "B") };
            Assert.AreEqual(0, WorldActionMenuUI.HintRowsFor(bare, 48), "no hints: the menu keeps its old shape");
            var h = Hearth(0); Timber(2); Striker(); var rows = Actions(h); var stoke = rows.Single(a => a.Name == "StokeCookingFire");
            int needed = WorldActionMenuUI.HintRowsFor(rows, 48); Assert.True(needed >= 2 && needed <= WorldActionMenuUI.MaxHintRows, "the longest hint on this menu wraps to 2-3 lines at the narrowest width, not " + needed);
            var go = new GameObject("menu"); try
            {
                var menu = go.AddComponent<WorldActionMenuUI>(); menu.Open(Actor, h, Zone.GetEntityCell(h), rows.ToList(), Zone);
                Assert.True(menu.HintRows >= 1 && menu.HintRows <= needed, "a menu widened by a long label needs no more lines than the narrowest one: " + menu.HintRows); menu.RestoreHighlight(stoke); Assert.AreEqual(stoke.Command, menu.HighlightedAction.Command); StringAssert.Contains("lights it", menu.HighlightedHint);
                var bareRow = rows.First(a => string.IsNullOrEmpty(a.Hint)); menu.RestoreHighlight(bareRow); Assert.AreEqual("", menu.HighlightedHint);
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ── a fire that is already burning is not offered a light ──

        [Test] public void ABurningFireIsNeverOfferedARelightOrAStoke_EvenJustAfterItWasLit()
        {
            var h = Hearth(10, 441); Timber(2); Striker();   // 441 is one turn after a lighting at 450
            Assert.IsNull(Row(h, "RelightCookingFire"), "burning: no relight row, not even a disabled one"); Assert.IsNull(Row(h, "StokeCookingFire")); Assert.NotNull(Row(h, "FeedCookingFire"), "feeding a burning fire is still fine");
            h.GetPart<ThermalPart>().Temperature = 300; Assert.IsNull(Row(h, "RelightCookingFire")); h.GetPart<ThermalPart>().Temperature = 150; Assert.IsNull(Row(h, "RelightCookingFire"), "cooking heat counts as burning");
        }

        [Test] public void AFireThatIsOutIsOfferedBothAgain_Counter()
        {
            var h = Hearth(10, 149); Timber(2); Striker(); Assert.NotNull(Row(h, "RelightCookingFire")); Assert.False(Row(h, "RelightCookingFire").IsDisabled); Assert.NotNull(Row(h, "StokeCookingFire"));
            h.GetPart<ThermalPart>().Temperature = 25; Assert.NotNull(Row(h, "RelightCookingFire"));
        }

        [Test] public void ForgedRelightCommandsAreRefusedOnABurningFire_AndSpendNoStrike()
        {
            var h = Hearth(10, 300); var s = Striker(5); Timber(2); Assert.False(Act(h, "RelightCookingFire")); Assert.False(Act(h, "StokeCookingFire") && s.GetPart<FlintStrikerPart>().Strikes < 5, "stoke may feed but never strikes a lit fire");
            Assert.AreEqual(5, s.GetPart<FlintStrikerPart>().Strikes); Assert.AreEqual(300f, h.GetPart<ThermalPart>().Temperature, 0.001f, "the heat is left alone");
        }

        [Test] public void AHearthThatBurnedOutOfFuelButIsStillHotCanBeFedWithoutSpendingAStrike()
        {
            var h = Hearth(0, 450); Timber(2); var s = Striker(5); var stoke = Row(h, "StokeCookingFire"); Assert.NotNull(stoke, "out of fuel, so not burning: stoke is offered");
            Assert.True(Act(h, "StokeCookingFire")); Assert.AreEqual(20f, Fuel(h), 0.001f); Assert.AreEqual(5, s.GetPart<FlintStrikerPart>().Strikes, "still hot, so nothing to light");
        }

        [Test] public void TheFireSaysItCanBeLitOnlyWhenItIsOut()
        {
            var h = Hearth(10, 300); Striker(); Assert.False(Lines(h).Any(l => l.StartsWith("Here you can") && l.Contains("light it")), "a lit fire is not offered a light");
            h.GetPart<ThermalPart>().Temperature = 25; Assert.True(Lines(h).Any(l => l.StartsWith("Here you can") && l.Contains("light it")));
        }

        System.Collections.Generic.List<string> Lines(Entity e) { var l = new System.Collections.Generic.List<string>(); StateReader.Collect(e, false, Zone, Zone.GetEntityCell(e), Actor, l); return l; }

        // ── warn before lighting a slick beside your camp ──

        [TestCase(false)] [TestCase(true)]
        public void TheLightRowWarnsOnlyAboutVisibleCampKitsBesideTheSlick(bool visible)
        {
            Striker(); Place("Grass", 11, 10); var rows = new System.Collections.Generic.List<InventoryAction>();
            WorldInteractionSystem.AppendIgnitionActions(rows, VisibleOilCell(), Actor); StringAssert.DoesNotContain("next to", rows.Single().Display);
            Place("CampBox", 12, 10);
            var kitCell = Zone.GetCell(12, 10);
            kitCell.Explored = true;
            kitCell.IsVisible = visible;
            rows.Clear();
            WorldInteractionSystem.AppendIgnitionActions(rows, Zone.GetCell(11, 10), Actor);
            Assert.AreEqual(visible, rows.Single().Display.Contains("next to the camp box"));
        }
    }
}
