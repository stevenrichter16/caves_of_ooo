using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The owner (2026-11-21): the description of a machine or tool must say exactly how to use it, what materials or surroundings it needs, and whether it can be used right now, instead of a long flavor text. Every
    /// shipped machine and tool answers through <see cref="IDescribeUse"/>: the static facts come from the live constants of the rule that enforces them, and the "right now" line comes from the thing's own menu rows.
    /// These tests read the block the way the Examine readers show it, for each machine, in the states a player meets it in.
    /// </summary>
    public sealed class MachineUseGuideTests : FiftyWorldFixture
    {
        [SetUp] public void SetupGuides() { ProofingRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear(); Pack.MaxWeight = 1000; Actor.IntProperties.Remove(Noise.Property); }
        [TearDown] public void TearGuides() { ProofingRegistry.ResetForTests(); }

        List<string> Guide(Entity e, bool carried = false)
        {
            var lines = new List<string>(); UseGuides.Collect(e, carried ? null : Zone, carried ? null : Zone.GetEntityCell(e), Actor, lines); return lines;
        }
        static string Line(List<string> lines, string label) => lines.FirstOrDefault(l => l.StartsWith(label)) ?? "";
        static string All(List<string> lines) => string.Join("\n", lines);
        static AnnouncementSection Section(AnnouncementDocument document, string heading)
        {
            Assert.That(document, Is.Not.Null);
            var section = document.Sections.SingleOrDefault(candidate => candidate.Heading == heading);
            Assert.That(section, Is.Not.Null, heading);
            return section;
        }

        AnnouncementDocument StandingExamine(Entity item)
        {
            var cell = Zone.GetEntityCell(item);
            cell.IsVisible = cell.Explored = true;
            var document = ExamineDocumentBuilder.BuildWorld(item, Zone, cell, Actor);
            Assert.That(ExamineDocumentBuilder.IsCurrentSubject(document), Is.True);
            return document;
        }

        /// <summary>A kit standing in the world as set down leaves it: installed, and marked as the player's.</summary>
        Entity Standing(string blueprint, int x = 11, int y = 10)
        {
            var kit = Place(blueprint, x, y);
            var installable = kit.GetPart<InstallablePart>();
            if (installable == null)
            {
                installable = new InstallablePart();
                kit.AddPart(installable);
            }
            installable.Mode = InstallablePart.Portable;
            installable.State = InstallablePart.Installed;
            kit.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin, InstallationId = "player:" + kit.ID, RetainZone = true }); return kit;
        }

        // ── tools you carry ──

        [Test] public void TheScraperSaysHowToUseItWhatItNeedsAndWhatItCostsFromTheLiveNumbers()
        {
            var lines = Guide(Carry("Scraper"), true);
            StringAssert.Contains("C menu", Line(lines, "How to use"));
            StringAssert.Contains("steam vent, ash bed", Line(lines, "Needs")); StringAssert.Contains("within one step", Line(lines, "Needs"));
            string limits = Line(lines, "Cost and limits");
            StringAssert.Contains("one grain", limits); StringAssert.Contains("eyeless hunters", limits);
            string notes = Line(lines, UseGuides.NotesHeading);
            StringAssert.Contains(SourceStockPart.MinCapacity + " to " + SourceStockPart.MaxCapacity + " grains", notes); StringAssert.Contains("cannot be sold", notes);
            StringAssert.Contains("within " + ProofingSources.Reach + " cells", notes, "the pack row's reach is the rule's own number");
        }

        [Test] public void TheScrapersRightNowFollowsTheSourcesAroundIt()
        {
            var scraper = Carry("Scraper");
            StringAssert.Contains("no steam vent, ash bed, frost vent, ice sheet or pool of brine, acid or mire", Line(Guide(scraper, true), "Right now"), "nothing near: it says what is missing");
            Place("SteamVent", 12, 10);
            Zone.GetCell(12, 10).IsVisible = Zone.GetCell(12, 10).Explored = true;
            StringAssert.StartsWith("Right now you can: scrape vent scale from the steam vent", Line(Guide(scraper, true), "Right now"));
            var capacity = SourceStockPart.CapacityFor(Zone, Zone.GetCell(12, 10).Objects.First(o => o.BlueprintName == "SteamVent"));
            for (int i = 0; i < capacity; i++) Assert.True(Act(scraper, Actions(scraper).First(a => a.Name == "ScrapeSource").Command));
            StringAssert.StartsWith("Right now you cannot: scrape vent scale from the steam vent (", Line(Guide(scraper, true), "Right now"));
            StringAssert.Contains("spent for now", Line(Guide(scraper, true), "Right now"));
        }

        [Test] public void ScraperExamineShowsSourcesYieldAndNoiseWithSharedStockInUseNotes()
        {
            var document = ExamineDocumentBuilder.BuildInventory(Carry("Scraper"), Actor);
            string overview = Section(document, "How to use").OverviewText;
            foreach (string source in new[] { "steam vent", "ash bed", "frost vent", "ice sheet", "brine", "acid", "mire" })
                Assert.That(overview, Does.Contain(source).IgnoreCase);
            Assert.That(overview, Does.Contain("one grain").IgnoreCase);
            Assert.That(overview, Does.Match("(?i)noise|loud|rings through the stone"));
            Assert.That(overview, Does.Not.Contain("settling tray").IgnoreCase);

            var notes = Section(document, "Use notes");
            Assert.That(document.HasDetails, Is.True);
            Assert.That(notes.DetailsOnly, Is.True);
            Assert.That(notes.OverviewText, Is.Empty);
            Assert.That(notes.Text, Does.Contain("settling tray").IgnoreCase);
            Assert.That(notes.Text, Does.Match($@"{SourceStockPart.MinCapacity}\s*(?:to|[-–])\s*{SourceStockPart.MaxCapacity}\s+grains"));
        }

        [Test] public void AToolLyingOnTheGroundSaysToPickItUpNotThatNothingIsNear()
        {
            Place("SteamVent", 12, 10);
            foreach (var name in new[] { "Scraper", "FlintStriker", "SoundingRod", "HushStrip", "SpringTrap", "Waterskin", "LiquidFlask" })
            {
                var lying = Place(name, 11, 11);   // beside you: out of reach it would only say you are not beside it
                StringAssert.Contains(UseGuides.PickUpFirst, Line(Guide(lying), "Right now"), name); Zone.RemoveEntity(lying);
            }
            var carried = Carry("Scraper"); Assert.That(Line(Guide(carried, true), "Right now"), Does.Not.Contain(UseGuides.PickUpFirst), "counter: carried, the line is about the place");
        }

        [Test] public void AStunnedActorIsToldItCannotActNotThatNothingIsNear()
        {
            var scraper = Carry("Scraper"); Place("SteamVent", 12, 10);
            Assert.True(Actor.ApplyEffect(new StunnedEffect(duration: 5)), "fixture: the stun lands");
            StringAssert.Contains("you cannot act just now", Line(Guide(scraper, true), "Right now"));
        }

        [Test] public void TheFlintStrikerCountsItsStrikesAndSaysWhatItLights()
        {
            var striker = Carry("FlintStriker"); var part = striker.GetPart<FlintStrikerPart>();
            var lines = Guide(striker, true);
            StringAssert.Contains("a strike left (" + part.Strikes + " of " + part.MaxStrikes + ")", Line(lines, "Needs")); StringAssert.Contains("strike a spark", Line(lines, "How to use"));
            StringAssert.Contains("brings back " + FlintStrikerPart.KnapStrikes, Line(lines, "Cost and limits"));
            StringAssert.Contains("no cell beside you is coated with oil", Line(lines, "Right now"), "full edge and nothing to light: the reason");
            part.Strikes = 7; StringAssert.Contains("(7 of " + part.MaxStrikes + ")", Line(Guide(striker, true), "Needs"));
            part.Strikes = 0; Carry("IronSpikeComponent");
            StringAssert.Contains("knap an edge", Line(Guide(striker, true), "Right now you can"), "a worn flint with a spike carried: the way out is a row");
        }

        [Test] public void AWornStrikerWithNoSpikeSaysItNeedsOne()
        {
            var striker = Carry("FlintStriker"); striker.GetPart<FlintStrikerPart>().Strikes = 0;
            StringAssert.Contains("Knapping a new edge needs an iron spike", Line(Guide(striker, true), "Right now you cannot"));
        }

        [Test] public void TheSoundingRodSaysWhereItWorksAndWhyItCannotHere()
        {
            var rod = Carry("SoundingRod"); var lines = Guide(rod, true);
            StringAssert.Contains("sound the ground", Line(lines, "How to use")); StringAssert.Contains("survey log", Line(lines, "How to use"));
            StringAssert.Contains("ordinary cave floor below the surface", Line(lines, "Needs")); StringAssert.Contains("rings through the stone", Line(lines, "Cost and limits"));
            StringAssert.Contains("can draw nearby creatures that hunt by sound", Line(lines, "Cost and limits"));
            StringAssert.Contains("Survey reach depends on the stone", Line(lines, "Cost and limits"));
            StringAssert.Contains("nothing nearer than " + SoundingRodPart.MinPaces + " paces", Line(lines, "Cost and limits"));
            string now = Line(lines, "Right now"); StringAssert.StartsWith("Right now you cannot", now); StringAssert.Contains("sound the ground (The ground up here is too loose to carry a sounding)", now, "the surface is refused, and the row says so");
        }

        [Test] public void HushStripsSayHowToLayThemAndWhatALaneDoes()
        {
            var strips = Carry("HushStrip"); var lines = Guide(strips, true);
            StringAssert.Contains("lay hush strip", Line(lines, "How to use")); StringAssert.Contains("take up", Line(lines, "How to use")); StringAssert.Contains("empty, passable cell beside you", Line(lines, "Needs"));
            string limits = Line(lines, "Cost and limits"); StringAssert.Contains("One hush strip to a cell", limits); StringAssert.Contains("Footfalls on a laid strip are not heard", limits);
            StringAssert.StartsWith("Right now you can: lay a device here (", Line(lines, "Right now"), "eight open cells are the interact menu's one grouped row");
            var laid = Place("HushStripLaid", 11, 10); var laidLines = Guide(laid);
            StringAssert.Contains("take up the hush strip", Line(laidLines, "How to use")); StringAssert.Contains("you beside it", Line(laidLines, "Needs"));
            StringAssert.Contains("take up the hush strip", Line(laidLines, "Right now you can"), "beside it: the row is there");
        }

        [Test] public void TheSpringTrapSaysWhatItTakesToLoadAndLay_AndLoadingChangesIt()
        {
            var trap = Carry("SpringTrap"); var lines = Guide(trap, true);
            StringAssert.Contains("load the spring trap", Line(lines, "How to use")); StringAssert.Contains("Oil under fire moss burns", Line(lines, "How to use"));
            StringAssert.Contains("On water, a frost lichen trap makes ice and can freeze whoever springs it", Line(lines, "How to use"));
            StringAssert.Contains("fire moss, frost lichen or spark root", Line(lines, "Needs")); StringAssert.Contains("you spring it too", Line(lines, "Cost and limits"));
            StringAssert.Contains("You carry none", Line(lines, "Right now you cannot"));
            Carry("FireMoss"); StringAssert.Contains("load the spring trap with fire moss", Line(Guide(trap, true), "Right now you can"));
            Assert.True(Act(trap, Actions(trap).First(a => a.Name == "LoadSpringTrap").Command), string.Join("|", MessageLog.GetRecent(3)));
            var loaded = Guide(trap, true); StringAssert.Contains("it is loaded with fire moss", Line(loaded, "Needs")); StringAssert.Contains("lay a device here (", Line(loaded, "Right now you can"));
            var state = new List<string>(); StateReader.Collect(trap, false, null, null, Actor, state); Assert.AreEqual("Loaded with fire moss.", state.Last(), "the state line is state only");
        }

        [Test] public void TheWaterskinAndTheFlaskSayHowToFillAndPour()
        {
            var skin = Skin(2, 3); var lines = Guide(skin, true);
            StringAssert.Contains("fill the waterskin", Line(lines, "How to use"));
            StringAssert.Contains("2/3 drinks", Line(lines, "Cost and limits"));
            StringAssert.Contains("fresh water", Line(lines, "How to use"));
            var flask = Flask(5, "oil", 12); var f = Guide(flask, true);
            StringAssert.Contains("Choose Pour, then aim", Line(f, "How to use"));
            StringAssert.Contains("5/12", Line(f, "Cost and limits"));
        }

        [TestCase("", 0, "Empty", false, false)]
        [TestCase("oil", 5, "5/12", true, false)]
        [TestCase("water", 2, "2/12", false, true)]
        public void FlaskOverviewShowsContentsAndUsesThatMatchTheLiquid(string liquid, int amount, string contents, bool fuels, bool rinses)
        {
            var document = ExamineDocumentBuilder.BuildInventory(Flask(amount, liquid, 12), Actor);
            string overview = Section(document, UseGuides.Heading).OverviewText;
            StringAssert.Contains(contents, overview);
            StringAssert.Contains("Fill", overview);
            StringAssert.Contains("Draw water into flask", overview);
            StringAssert.Contains("Choose Pour, then aim", overview);
            Assert.That(overview.Contains("unlit torch"), Is.EqualTo(fuels));
            Assert.That(overview.Contains("Feed coals"), Is.EqualTo(fuels));
            Assert.That(overview.Contains("Rinse acid"), Is.EqualTo(rinses));
            StringAssert.DoesNotContain("conducts electricity", overview);
            var notes = Section(document, UseGuides.NotesHeading);
            Assert.That(notes.DetailsOnly, Is.True);
            StringAssert.Contains("conducts electricity", notes.Text);
            Assert.That(Section(document, "Description").DetailsOnly, Is.True);
        }

        [Test] public void WaterskinOverviewKeepsWaterLevelAndImmediateUsesTogether()
        {
            var document = ExamineDocumentBuilder.BuildInventory(Skin(2, 3), Actor);
            string overview = Section(document, UseGuides.Heading).OverviewText;
            foreach (string fact in new[] { "2/3 drinks", "Drink water", "fresh water", "Douse", "Put out", "Cool", "Rinse acid" })
                StringAssert.Contains(fact, overview);
            StringAssert.DoesNotContain("conducts electricity", overview);
            Assert.That(Section(document, UseGuides.NotesHeading).DetailsOnly, Is.True);
        }

        // ── kits ──

        [Test] public void ACarriedKitSaysHowToSetItDownAndWhatGroundItWantsAndAStandingOneHowToMoveIt()
        {
            var box = Carry("CampBox"); var carried = Guide(box, true);
            StringAssert.Contains("set down", Line(carried, "How to use")); StringAssert.Contains("make camp here", Line(carried, UseGuides.NotesHeading));
            string needs = Line(carried, UseGuides.NotesHeading); StringAssert.Contains("open ground", needs); StringAssert.Contains(PlacementCheck.DoorStairReach + " cells from doors, stairs and wells", needs); StringAssert.Contains(PlacementCheck.EdgeCells + " cells from the area edge", needs);
            StringAssert.Contains("in the Spread, the Sodden, the Beating or the Stump", needs, "the country the placement rule admits, from its own list");
            StringAssert.Contains("all eight surrounding cells", needs, "solid storage checks all eight neighbors");
            string benchNeeds = Line(Guide(Carry("CampBench"), true), UseGuides.NotesHeading);
            StringAssert.Contains("the four cells beside it", benchNeeds);
            foreach (string guide in new[] { needs, benchNeeds })
            {
                StringAssert.Contains("three visible stone walls in a row", guide);
                StringAssert.Contains("working side open", guide);
            }
            StringAssert.Contains(PlacementCheck.ZoneCap + " standing in one area", needs); StringAssert.Contains(PlacementCheck.WorldCap + " in the world", needs);
            Assert.That(Line(carried, "Right now"), Does.StartWith("Right now you cannot: set down ("), "this world has no ground a kit can stand on, and the line says so with the placement rule's own reason");

            var standing = Guide(Standing("CampBox"));
            StringAssert.Contains("take it up", Line(standing, UseGuides.NotesHeading)); StringAssert.Contains("takes up to 12 separate things", Line(standing, "How to use")); Assert.AreEqual("", Line(standing, "Needs"), "a standing kit needs nothing more");
        }

        [Test] public void ACarriedHearthExplainsPlacementAndAStandingHearthExplainsFuel()
        {
            var carried = Line(Guide(Carry("CampHearth"), true), "How to use");
            Assert.That(carried, Does.StartWith("How to use: Press C toward open ground beside you and choose set down"), "the kit sentence is first while it is carried: " + carried);
            StringAssert.Contains("Once it is set down", carried); Assert.That(carried, Does.Not.Contain("Feed coals"), "a carried hearth cannot be fed: its how-to is how to set it down");
            var standing = Guide(Standing("CampHearth"));
            StringAssert.Contains("Fuel fire", Line(standing, "How to use"));
            StringAssert.DoesNotContain("take it up", Line(standing, "How to use"));
            StringAssert.Contains("take it up", Line(standing, UseGuides.NotesHeading));
        }

        [Test] public void ACarriedStillExplainsPlacementAndNamesItsFourUses()
        {
            var item = Carry("CampStill");
            var carried = Section(ExamineDocumentBuilder.BuildInventory(item, Actor), UseGuides.Heading).OverviewText;
            StringAssert.Contains("choose set down", carried);
            StringAssert.Contains("Brew reagents", carried);
            StringAssert.Contains("settle mire into water or oil", carried);
            StringAssert.Contains("bake fire clay", carried);
            StringAssert.Contains("distil brine", carried);
            Assert.That(carried, Does.Not.Contain("brew the mix").And.Not.Contain("separate empty flask"));
        }

        [Test] public void AHandedOverOrWorldFixtureDoesNotSayItCanBeTakenUp()
        {
            var kit = Standing("CampBox"); StringAssert.Contains("take it up", Line(Guide(kit), UseGuides.NotesHeading));
            kit.RemovePart(kit.GetPart<InstallationMarkerPart>());   // handed over: it stands, and is no longer yours to lift
            Assert.IsEmpty(Guide(kit), "a fixture that is not yours to take up has no kit guide, and a box has no verbs of its own to describe");
        }

        [Test] public void ADroppedKitBesideYouSaysToPickItUpWhateverMachineItIs()
        {
            foreach (var name in new[] { "CampSettlingTray", "CampFishTrap", "CampHearth", "CampAwning", "CampBox" })
            {
                var lying = Place(name, 11, 10);   // never set down: a loose kit on the ground
                StringAssert.Contains("it lies on the ground: pick it up first", Line(Guide(lying), "Right now"), name + ": its machine's narrower reason must not overrule the kit's"); Zone.RemoveEntity(lying);
            }
        }

        [Test] public void AStandingKitFarFromYouSaysYouAreNotBesideIt()
        {
            var kit = Standing("CampBench", 17, 10); var lines = Guide(kit);
            Assert.That(lines.Single(l => l.StartsWith("Right now")), Is.EqualTo("Right now: you are not beside it."), "from further off its menu cannot be opened: nothing else is said");
            var near = Standing("CampBench", 11, 9); Assert.That(Guide(near).Single(l => l.StartsWith("Right now")), Does.StartWith("Right now you can"));
        }

        [Test] public void TheWaterskinSaysWhetherDrinkingAndFillingWouldWork()
        {
            var skin = Skin(0, 3);
            string now = Line(Guide(skin, true), "Right now");
            StringAssert.Contains("drink water (0/3) (The waterskin is empty)", now); StringAssert.Contains("fill from nearby fresh water (There is no fresh water beside you)", now);
            Pool(8, "water", 11, 10);
            now = Line(Guide(skin, true), "Right now"); StringAssert.StartsWith("Right now you can:", now); Assert.That(now.IndexOf("fill from nearby fresh water", System.StringComparison.Ordinal), Is.LessThan(now.IndexOf("Not now:", System.StringComparison.Ordinal)), "fill is something you can do now: " + now); StringAssert.Contains("Not now: drink water (0/3) (The waterskin is empty)", now);
            skin.GetPart<WaterskinPart>().Charges = 3; now = Line(Guide(skin, true), "Right now"); StringAssert.Contains("drink water (3/3)", now); StringAssert.Contains("(The waterskin is full)", now);
        }

        [Test] public void TheForgeSaysWhatThePickedPartsWouldMake()
        {
            var forge = Place("TinkersForge", 11, 10);
            StringAssert.Contains("Craft (Pick a complete set of supplies first", Line(Guide(forge), "Right now you cannot"), "nothing picked: Craft is listed but does nothing");
            foreach (var name in new[] { "SteelBladeComponent", "OakHaftComponent", "LeatherBindingComponent" }) { var part = Carry(name); Assert.True(CraftingMarkPart.Toggle(part), name); }
            Assert.That(Line(Guide(forge), "Right now"), Is.EqualTo("Right now you can: Craft: forge a weapon."));
        }

        [Test] public void TheStillSaysWhetherAMixIsPicked()
        {
            var still = Standing("CampStill"); StringAssert.Contains("brew the mix (Pick the reagents to brew", Line(Guide(still), "Right now"));
            var moss = Carry("FireMoss"); Assert.True(CraftingMarkPart.Toggle(moss)); StringAssert.Contains("brew the mix, brew a full batch", Line(Guide(still), "Right now you can"));
        }

        [Test] public void TheShoreKitNamesTheShoreItNeeds()
        {
            StringAssert.Contains("right beside water it can fish", Line(Guide(Carry("CampFishTrap"), true), UseGuides.NotesHeading));
        }

        [Test] public void TheBracedPumpIntakeExplainsTheStrokeAndReportsItsAvailableOutlets()
        {
            var carried = Line(Guide(Carry("CampPumpIntake"), true), "How to use");
            StringAssert.Contains("clear, dry bank", carried);
            StringAssert.Contains("Choose Set down from your pack", carried);
            StringAssert.Contains("working hand pump in your pack", carried);
            StringAssert.Contains($"up to {DirectLiquidPumpPart.StrokeVolume} units", carried);
            StringAssert.Contains("choose fill at the outlet", carried.ToLowerInvariant());

            var intake = Standing("CampPumpIntake");
            intake.GetPart<PhysicsPart>().Takeable = false;
            var standing = Guide(intake);
            StringAssert.DoesNotContain("set down", Line(standing, "How to use"));
            StringAssert.Contains("Press C, then choose the intake's direction.", Line(standing, "How to use"));
            StringAssert.Contains("Choose Fill", Line(standing, "How to use"));
            StringAssert.Contains("pumping needs a working hand pump", Line(standing, "Right now"));

            Carry("HandPump");
            foreach (var (x, y) in new[] { (11, 10), (11, 9), (12, 10), (11, 11) })
            {
                Place("Grass", x, y);
                Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
            }
            var mire = Place("MirePool", 11, 9);
            Zone.TileState.WriteCoating(11, 9, "bog-mire", ZoneTileState.Permanent);

            string east = $"pump {DirectLiquidPumpPart.StrokeVolume} units of mire to the east";
            string south = $"pump {DirectLiquidPumpPart.StrokeVolume} units of mire to the south";
            string now = Line(Guide(intake), "Right now");
            StringAssert.Contains(east, now);
            StringAssert.Contains(south, now);
            StringAssert.DoesNotContain("take up", now);
            var rows = CellMenu(11, 10);
            Assert.That(rows.Single(row => row.Display == east).Command, Does.StartWith($"PumpLiquid|{mire.ID}|12|10|"));
            Assert.That(rows.Single(row => row.Display == south).Command, Does.StartWith($"PumpLiquid|{mire.ID}|11|11|"));
            Assert.True(rows.Any(row => row.Name == "TakeUpFixture"));
        }

        [Test] public void CarriedIntakeExamineShowsTheOperatingStepsAndKeepsPlacementLimitsInUseNotes()
        {
            var document = ExamineDocumentBuilder.BuildInventory(Carry("CampPumpIntake"), Actor);
            string overview = Section(document, "How to use").OverviewText;
            foreach (string step in new[] { "set down", "dry bank", "clear", "working hand pump", "outlet", "fill" })
                Assert.That(overview, Does.Contain(step).IgnoreCase);
            StringAssert.Contains("Choose where to pump", overview);

            var notes = Section(document, "Use notes");
            Assert.That(document.HasDetails, Is.True);
            Assert.That(notes.DetailsOnly, Is.True);
            Assert.That(notes.OverviewText, Is.Empty);
            foreach (string placementRule in new[]
            {
                $"{PlacementCheck.EdgeCells} cells from the area edge",
                $"{PlacementCheck.DoorStairReach} cells from doors, stairs and wells",
                $"{PlacementCheck.ZoneCap} standing in one area",
                $"{PlacementCheck.WorldCap} in the world"
            })
            {
                Assert.That(overview, Does.Not.Contain(placementRule));
                Assert.That(notes.Text, Does.Contain(placementRule));
            }
        }

        [Test] public void StandingIntakeExamineShowsPumpingFillingAndTheMireHazard()
        {
            var intake = Standing("CampPumpIntake");
            intake.GetPart<PhysicsPart>().Takeable = false;
            var document = StandingExamine(intake);
            string overview = Section(document, "How to use").OverviewText;
            Assert.That(overview, Does.Match("(?i)choose[^.]*pump"));
            foreach (string instruction in new[] { "working hand pump", "outlet", "fill", "hazardous" })
                Assert.That(overview, Does.Contain(instruction).IgnoreCase);
            foreach (string unrelated in new[] { "set down", "hand it over", "handing it over", "pack up camp", "from your pack" })
                Assert.That(overview, Does.Not.Contain(unrelated).IgnoreCase);
            Assert.That(document.Sections.Where(section => !section.DetailsOnly).Select(section => section.Text),
                Has.None.Contains("hand it over"));
            Assert.That(Section(document, UseGuides.NotesHeading).Text, Does.Contain("hand it over"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GuardFrameExamineExplainsAssignmentForEitherState(bool installed)
        {
            var guard = installed ? Standing("CampGuard") : Carry("CampGuard");
            var document = installed ? StandingExamine(guard) : ExamineDocumentBuilder.BuildInventory(guard, Actor);
            string overview = Section(document, "How to use").OverviewText;
            foreach (string instruction in new[] { "2 cells", "camp box", "braced pump intake", "Assign camp guard frame" })
                Assert.That(overview, Does.Contain(instruction).IgnoreCase);

            var rows = installed ? CellMenu(11, 10) : Actions(guard).ToList();
            Assert.That(rows.Any(row => row.Name == "AssignFieldGuard"), Is.False, "assignment is offered by the site, not the frame");
        }

        [Test] public void EveryShippedKitExplainsItselfCarriedAndStanding()
        {
            int seen = 0;
            foreach (var def in PackableFixtureRegistry.All.Where(d => d.Class == PackableFixtureDefinition.Carried))
            {
                seen++; var carried = Guide(Carry(def.Blueprint), true);
                Assert.That(Line(carried, "How to use"), Does.Match("(?i)set (it )?down"), def.Kind + ": carried");
                Assert.That(Line(carried, UseGuides.NotesHeading), Does.Contain("Placement needs"), def.Kind + ": placement");
                var standing = Guide(Standing(def.Blueprint, 11, 9 + seen));
                if (def.Kind == CampKinds.PumpIntake)
                    StringAssert.Contains("Choose where to pump", Line(standing, "How to use"), def.Kind);
                else
                    StringAssert.Contains("take it up", Line(standing, UseGuides.NotesHeading), def.Kind);
            }
            Assert.That(seen, Is.GreaterThanOrEqualTo(8), "the eight camp kits");
        }

        [Test] public void TheHearthExplainsFeedingLightingAndCooking_AndOnlyTheCampHearthDoes()
        {
            var hearth = Standing("CampHearth"); var lines = Guide(hearth);
            StringAssert.Contains("Fuel fire", Line(lines, "How to use")); StringAssert.Contains("cook food", Line(lines, "How to use"));
            StringAssert.Contains("to feed it: salvaged timber", Line(lines, "Needs")); StringAssert.Contains("to light it: a nearby burning fire", Line(lines, "Needs")); StringAssert.Contains("to rest by it: no hostile creature within " + RestSystem.HostileScanRadius + " cells", Line(lines, "Needs")); StringAssert.Contains("goes out when the fuel does", Line(lines, "Cost and limits"));
            StringAssert.Contains("rest, or rest until a time of day", Line(lines, "How to use"), "resting beside it is explained too");
            var village = Place("Campfire", 11, 11); Assert.False(UseGuides.Collect(village, Zone, Zone.GetEntityCell(village), Actor, new List<string>()), "an ordinary campfire has no guide");
        }

        [Test] public void APlacedStillShowsExactInputsAndKeepsBatchRulesInDetails()
        {
            var still = Standing("CampStill");
            var document = StandingExamine(still);
            var overview = Section(document, UseGuides.Heading).OverviewText;

            Assert.That(overview.Split('\n'), Does.Contain("Pick reagents from your pack and choose brew the mix.")
                .And.Contain($"Settle at least {LiquidSettlingPart.Ratio} mire in one flask into water or oil.")
                .And.Contain($"Bake {LiquidSettlingPart.ClayRatio} mire from one flask into 1 measure of fire clay.")
                .And.Contain("Distil 4 brine from one flask into a separate empty flask."));
            StringAssert.Contains($"fire within {LiquidSettlingPart.FireReach} cells of the still", overview);
            StringAssert.Contains("steam vent or ash bed within the same reach also works for settling", overview);
            StringAssert.Contains("Settling uses all the mire in the flask. Baking leaves any extra mire.", overview);
            Assert.That(overview, Does.Not.Contain("full batch").And.Not.Contain("crust").And.Not.Contain("spends"));

            var notes = Section(document, UseGuides.NotesHeading);
            Assert.That(notes.DetailsOnly, Is.True);
            StringAssert.Contains($"{LiquidSettlingPart.FuelPerBatch} fuel per flask", notes.Text);
            StringAssert.Contains($"Baking fire clay spends {LiquidSettlingPart.ClayFuel} fuel", notes.Text);
            StringAssert.Contains("Distilling spends 5 fuel", notes.Text);
            StringAssert.Contains("clear, dry ground", notes.Text);
            StringAssert.Contains("brew a full batch", notes.Text);
            Assert.That(Section(document, "Description").DetailsOnly, Is.True);
            StringAssert.Contains("separate empty flask", All(Guide(still)));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AStillWithOnlyTheBrewingPartDescribesOnlyBrewing(bool carried)
        {
            var still = carried ? Carry("CampStill") : Standing("CampStill");
            still.RemovePart(still.GetPart<LiquidSettlingPart>());
            var document = carried ? ExamineDocumentBuilder.BuildInventory(still, Actor) : StandingExamine(still);
            var overview = Section(document, UseGuides.Heading).OverviewText;

            Assert.That(overview.ToLowerInvariant(), Does.Contain("brew").And.Not.Contain("settle")
                .And.Not.Contain("bake").And.Not.Contain("distil").And.Not.Contain("fire within"));
        }

        [Test] public void TheBenchAndTheForgeExplainCrafting_AndACarriedBenchLeavesItToTheKit()
        {
            foreach (var station in new[] { Place("TinkersForge", 11, 10), Standing("CampBench", 11, 9) })
            {
                var document = StandingExamine(station);
                var guide = Section(document, UseGuides.Heading);
                Assert.That(guide.OverviewText.Split('\n'), Does.Contain("Forge a weapon with a blade, a haft and a binding.")
                    .And.Contain("Re-forge a weapon made from parts with one replacement part.")
                    .And.Contain("Temper a melee weapon with one quench brew that has an effect."));
                Assert.That(guide.OverviewText, Does.Contain("choose Craft").And.Contain("returns the old part and removes any temper")
                    .And.Contain("uses up the brew").And.Not.Contain("Pick a quench brew with the parts"));
                Assert.That(guide.Text, Does.Contain("Craft (Pick a complete set of supplies first)").And.Not.Contain("==").And.Not.Contain("none carried"));
                var notes = Section(document, UseGuides.NotesHeading);
                Assert.That(notes.DetailsOnly, Is.True);
                StringAssert.Contains("Pick a quench brew with the parts", notes.Text);
                Assert.That(Section(document, "Description").DetailsOnly, Is.True);
            }
            var carried = ExamineDocumentBuilder.BuildInventory(Carry("CampBench"), Actor);
            Assert.That(Section(carried, UseGuides.Heading).Text, Does.Contain("Set the bench down").And.Not.Contain("choose Craft"));
            var carriedNotes = carried.Sections.SingleOrDefault(section => section.Heading == UseGuides.NotesHeading);
            Assert.That(carriedNotes?.Text ?? "", Does.Not.Contain("temper the new weapon").And.Not.Contain("recovered iron blank"));
        }

        [Test] public void TheTroughTraySaysTheNumbersItsRulesUse()
        {
            var trough = Standing("CampTrough");
            var document = StandingExamine(trough);
            var guide = Section(document, UseGuides.Heading);
            Assert.That(guide.OverviewText, Does.Contain("Choose a garment and an element")
                .And.Contain(ProofingRules.PermanentUnits + " units of one kind")
                .And.Contain(ProofingRules.PermanentClay + " fire clay")
                .And.Contain("+" + ProofingRules.PermanentAmount + " resistance while worn")
                .And.Contain("free treatment slot").And.Not.Contain("temporary coat"));
            Assert.That(guide.Text, Does.Contain("Bring or wear a piece of armor or clothing").And.Not.Contain("take up"));
            Assert.That(Section(document, UseGuides.NotesHeading).DetailsOnly, Is.True);
            Assert.That(Section(document, UseGuides.NotesHeading).Text,
                Does.Contain("temporary coat").And.Contain("choose Press into a flask").And.Not.Contain("contents and fuel"));
            var carried = ExamineDocumentBuilder.BuildInventory(Carry("CampTrough"), Actor);
            Assert.That(Section(carried, UseGuides.Heading).OverviewText, Does.Contain("Choose Set down from your pack")
                .And.Contain(ProofingRules.PermanentClay + " fire clay").And.Not.Contain("Press C toward open ground"));

            var tray = Standing("CampSettlingTray", 11, 9); var g = Guide(tray);
            StringAssert.Contains("choose Gather", Line(g, "How to use"));
            StringAssert.DoesNotContain("Set it down", Line(g, "How to use"), "standing, it is already set down");
            StringAssert.Contains("Set it down within " + ProofingSources.Reach + " cells of a source", Line(Guide(Carry("CampSettlingTray"), true), "How to use"));
            StringAssert.Contains("up to " + SettlingTrayPart.MaxHeld, Line(g, "Cost and limits"));
            StringAssert.Contains(SourceStockPart.MinCapacity + " to " + SourceStockPart.MaxCapacity + " grains", Line(g, UseGuides.NotesHeading));
            StringAssert.Contains("nothing near enough to settle from", Line(g, "Right now"));
        }

        [Test] public void InstalledTrayShowsGatherAndCapacityWithSourceTableInDetails()
        {
            var document = StandingExamine(Standing("CampSettlingTray"));
            string overview = Section(document, UseGuides.Heading).OverviewText;
            StringAssert.Contains("choose Gather", overview);
            StringAssert.Contains("up to " + SettlingTrayPart.MaxHeld, overview);
            StringAssert.DoesNotContain("rime flakes", overview);
            var notes = Section(document, UseGuides.NotesHeading);
            Assert.That(notes.DetailsOnly, Is.True);
            foreach (string reagent in new[] { "vent scale", "rime flakes", "brine crust", "acid crust" })
                StringAssert.Contains(reagent, notes.Text);
        }

        [Test] public void TheFishTrapAndTheAwningSayWhatTheyNeedAndWhatTheyGive()
        {
            var trap = Standing("CampFishTrap");
            var installed = StandingExamine(trap);
            var how = Section(installed, UseGuides.Heading);
            Assert.That(how.OverviewText, Does.Contain("choose its direction").And.Contain("Take the fish")
                .And.Contain("one fish every half day").And.Contain($"Holds up to {FishTrapPart.MaxHeld} fish")
                .And.Not.Contain("one fish per day").And.Not.Contain("Set down from your pack"));
            Assert.That(how.Text, Does.Contain("take the fish (It is not beside a pond").And.Not.Contain("hand over"));
            var notes = Section(installed, UseGuides.NotesHeading);
            Assert.That(notes.DetailsOnly, Is.True);
            Assert.That(notes.Text, Does.Contain("same stock").And.Contain("one fish per day").And.Contain("keeps the catch")
                .And.Contain("Handing it over leaves it standing").And.Not.Contain("contents and fuel"));
            Assert.That(Section(installed, "Description").DetailsOnly, Is.True);
            var carried = ExamineDocumentBuilder.BuildInventory(Carry("CampFishTrap"), Actor);
            Assert.That(Section(carried, UseGuides.Heading).OverviewText, Does.Contain("Choose Set down from your pack")
                .And.Contain("cascade basin").And.Contain("Take the fish").And.Not.Contain("Press C toward open ground"));
            Assert.That(Section(carried, UseGuides.Heading).OverviewText, Does.Contain("northwest of Morrowfast")
                .And.Contain("shadow").And.Contain("outer").And.Contain("Sill"));
            var awning = Standing("CampAwning"); var a = Guide(awning); int reach = System.Math.Min(awning.GetPart<ShadePart>().Radius, ShadePart.MaxRadius);
            StringAssert.Contains("within " + reach + " of it", Line(a, "How to use")); StringAssert.Contains("every " + BeatingGlareSystem.ExposureTurnsPerStack + " turns", Line(a, "Cost and limits"));
        }

        // ── machines in the world ──

        [Test] public void TheSortersFrameAndTheSettersBenchSayWhatTheyWantAndGive()
        {
            var frame = Place("SortingFrame", 11, 10); var f = Guide(frame);
            StringAssert.Contains("set in", Line(f, "How to use")); StringAssert.Contains("worth at most " + SortingFramePart.CheapLimit + " drams", Line(f, "Needs")); StringAssert.Contains("stays in the frame for good", Line(f, "Cost and limits"));
            StringAssert.Contains("nothing with a colour", Line(f, "Right now you cannot"));

            var bench = Place("SettingBench", 11, 9); var b = Guide(bench);
            StringAssert.Contains("lacquer", Line(b, "How to use")); StringAssert.Contains("regard of " + SettingBenchPart.MinRegard + " or more", Line(b, "Needs")); StringAssert.Contains("up to " + SettingBenchPart.MaxTier, Line(b, "Needs"));
        }

        [Test] public void TheProvingPostListsWhatItCanCall()
        {
            var post = Place("ElementalProvingPost", 11, 10); var lines = Guide(post);
            StringAssert.Contains("call a foe", Line(lines, "How to use")); StringAssert.Contains("Up to ", Line(lines, "Cost and limits")); StringAssert.Contains("call a", Line(lines, "Right now you can"));
        }

        [Test] public void AFarawayMachineSaysYouAreNotBesideIt()
        {
            var frame = Place("SortingFrame", 20, 10);
            StringAssert.Contains("you are not beside it", Line(Guide(frame), "Right now"));
        }

        // ── the owner's voice review: every block, as a player reads it ──

        /// <summary>Not a check: it writes the whole wording of every guide, in the states a player meets each machine in, so the owner can read it in one place (Docs/MACHINE-USE-TEXTS.md). Run it by name in a clone and copy the file back.</summary>
        [Test, Explicit("writes Docs/MACHINE-USE-TEXTS.md for the owner's voice review")]
        public void ExportUseTextsForTheVoicePass()
        {
            var md = new System.Text.StringBuilder();
            md.AppendLine("# How every machine and tool explains itself").AppendLine();
            md.AppendLine("Generated by `MachineUseGuideTests.ExportUseTextsForTheVoicePass` from the live rules (every number below is read from the constant that enforces it), so it never drifts. Each entry is the text a player sees when examining the thing in the named state: the blueprint's short description, then the block (**How to use**, **Needs**, **Cost and limits**, and the live **Right now** line built from the thing's own menu rows). The wording is placeholder pending the owner's voice review: please mark lines that are unclear, wrong or too long.").AppendLine();
            string Flavor(string name) { var parts = Factory.Blueprints[name].Parts["Examinable"]; return parts.TryGetValue("Description", out var d) ? d : parts["Text"]; }
            void Show(string heading, string blueprint, List<string> lines, bool flavor = true)
            {
                md.AppendLine("### " + heading).AppendLine();
                foreach (var line in lines) md.AppendLine("- " + line.Replace("\n", " "));
                if (flavor) md.AppendLine("- *" + Flavor(blueprint) + "*");
                md.AppendLine();
            }
            void Head(string title) { md.AppendLine("## " + title).AppendLine(); }

            Head("Scraper"); var scraper = Carry("Scraper");
            Show("In your pack, no source near", "Scraper", Guide(scraper, true));
            var vent = Place("SteamVent", 11, 10);
            Zone.GetCell(11, 10).IsVisible = Zone.GetCell(11, 10).Explored = true;
            Show("In your pack, beside a steam vent", "Scraper", Guide(scraper, true), false);
            int cap = SourceStockPart.CapacityFor(Zone, vent); for (int i = 0; i < cap; i++) Act(scraper, Actions(scraper).First(a => a.Name == "ScrapeSource").Command);
            Show("The vent is spent", "Scraper", Guide(scraper, true), false);
            Head("Flint striker"); var striker = Carry("FlintStriker");
            Show("Full edge, nothing to light", "FlintStriker", Guide(striker, true)); striker.GetPart<FlintStrikerPart>().Strikes = 0;
            Show("Worn smooth, no spike", "FlintStriker", Guide(striker, true), false);
            Head("Sounding rod"); Show("On the surface", "SoundingRod", Guide(Carry("SoundingRod"), true));
            Head("Hush strips"); Show("In your pack", "HushStrip", Guide(Carry("HushStrip"), true)); Show("A laid strip, beside it", "HushStripLaid", Guide(Place("HushStripLaid", 10, 11)));
            Head("Spring trap"); var trap = Carry("SpringTrap"); Show("Unloaded, nothing to load it with", "SpringTrap", Guide(trap, true)); Carry("FireMoss");
            Show("Unloaded, with fire moss in the pack", "SpringTrap", Guide(trap, true), false); Act(trap, Actions(trap).First(a => a.Name == "LoadSpringTrap").Command); Show("Loaded with fire moss", "SpringTrap", Guide(trap, true), false);
            Head("Waterskin and flask"); Show("Waterskin, two of three", "Waterskin", Guide(Skin(2, 3), true)); Show("Flask of oil", "LiquidFlask", Guide(Flask(5, "oil", 12), true), false);

            foreach (var def in PackableFixtureRegistry.All.Where(d => d.Class == PackableFixtureDefinition.Carried))
            {
                Head("Camp kit: " + def.Kind);
                Show("In your pack", def.Blueprint, Guide(Carry(def.Blueprint), true));
                var kit = Standing(def.Blueprint, 11, 10); Show("Set down beside you", def.Blueprint, Guide(kit), false); Zone.RemoveEntity(kit);
            }
            Head("Machines in the world");
            foreach (var (blueprint, heading) in new[] { ("TinkersForge", "Forge beside you"), ("SortingFrame", "Sorters' frame beside you, nothing coloured carried"), ("SettingBench", "Setters' bench beside you, a stranger to the Bower-Folk"), ("ElementalProvingPost", "Proving post beside you") })
            { var machine = Place(blueprint, 11, 10); Show(heading, blueprint, Guide(machine)); Zone.RemoveEntity(machine); }
            System.IO.File.WriteAllText(System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath, "../Docs/MACHINE-USE-TEXTS.md")), md.ToString());
        }

        // ── the descriptions themselves stay short ──

        static readonly string[] FlavorOnly =
        {
            "CampBox", "CampHearth", "CampBench", "CampStill", "CampTrough", "CampFishTrap", "CampSettlingTray", "CampAwning", "FlintStriker", "Scraper", "SoundingRod",
            "HushStrip", "HushStripLaid", "SpringTrap", "SortingFrame", "SettingBench", "Waterskin", "ElementalProvingPost", "CampPumpIntake", "CampGuard",
        };

        [Test] public void AMachinesStaticDescriptionIsWhatItIsAndNeverHowToUseIt()
        {
            foreach (var name in FlavorOnly)
            {
                Assert.True(Factory.Blueprints.TryGetValue(name, out var blueprint), name); Assert.True(blueprint.Parts.TryGetValue("Examinable", out var examinable), name);
                string text = examinable.TryGetValue("Description", out var d) ? d : examinable["Text"];
                Assert.That(text.Length, Is.LessThanOrEqualTo(130), name + " is flavor, not a manual: " + text);
                foreach (var forbidden in new[] { "Press ", "choose ", "C menu", "menu", "Set it down", "set it down" }) Assert.That(text, Does.Not.Contain(forbidden), name + ": " + text);
                Assert.That(text.Any(char.IsDigit), Is.False, name + ": a number belongs in the guide, where it comes from the rule: " + text);
            }
        }
    }
}
