using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Quality-of-life verbs for the set-down kits (Docs/MACHINE-INVENTED-USES.md section 3e): hints on where a kit is best set down, "make camp" (lay the kits out in one action, in a layout
    /// that already satisfies the rules), "pack up camp" (take up everything of yours within reach in one action) and "move" (relocate one kit a cell). Every composite is one transaction.
    /// </summary>
    public sealed partial class CampKitVerbsTests : FiftyWorldFixture
    {
        OverworldZoneManager manager; string wildId; Zone wild; const int AX = 20, AY = 12;

        [SetUp] public void SetupVerbs()
        {
            PackableFixtureRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear();
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            wildId = Enumerable.Range(0, WorldMap.Width * WorldMap.Height).Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(id => HeldPlaceZones.Classify(manager, id) == HeldPlaceZoneClass.WildSurface);
            wild = new Zone(wildId);
            for (int x = 0; x < Zone.Width; x++) for (int y = 0; y < Zone.Height; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("Grass"), x, y));
            Zone.RemoveEntity(Actor); Zone = wild; Assert.True(Zone.AddEntity(Actor, AX, AY));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { wildId, wild } }, wildId, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = wild; Pack.MaxWeight = 400;
        }
        [TearDown] public void TearDownVerbs() { PackableFixtureRegistry.ResetForTests(); }

        InventoryAction[] SetDownRows(Entity kit) => Actions(kit).Where(a => a.Name == "SetDownFixture" && !a.IsDisabled).ToArray();
        string SetDownRow(Entity kit, string direction) => SetDownRows(kit).Single(a => a.Display == "set down " + direction || a.Display.StartsWith("set down " + direction + " (", StringComparison.Ordinal)).Command;
        Entity Standing(string blueprint, string direction) { var k = Carry(blueprint); Assert.True(Act(k, SetDownRow(k, direction)), string.Join("|", MessageLog.GetRecent(2))); return k; }
        List<InventoryAction> World(Entity fixture) => WorldInteractionSystem.GatherActions(fixture, Actor);
        static int Dist(Zone z, Entity a, Entity b) { var ca = z.GetEntityCell(a); var cb = z.GetEntityCell(b); return Math.Max(Math.Abs(ca.X - cb.X), Math.Abs(ca.Y - cb.Y)); }
        void Light(Entity hearth) { hearth.GetPart<FuelPart>().FuelMass = 10; hearth.GetPart<ThermalPart>().Temperature = 450; }
        List<Entity> Held() => Zone.GetReadOnlyEntities().Where(HeldFixtureActions.IsPlayerHeld).ToList();

        [Test] public void HousingBuildFromThePackShowsAvailableStockAndKeepsSinglePlacement()
        {
            RevealPanelSite();
            var selected = Carry("TimberWallPanel");
            var rows = SetDownRows(selected).Select(a => a.Command).ToArray();
            Assert.AreEqual(8, rows.Length);
            StringAssert.Contains("(1)", Actions(selected).Single(a => a.Name == "BuildPanels").Display);
            var other = Carry("TimberWallPanel");
            StringAssert.Contains("(2)", Actions(selected).Single(a => a.Name == "BuildPanels").Display);
            CollectionAssert.AreEquivalent(rows, SetDownRows(selected).Select(a => a.Command));
            var east = new List<InventoryAction>();
            WorldInteractionSystem.AppendToolActions(east, Zone.GetCell(AX + 1, AY), Actor);
            Assert.False(east.Any(a => a.Name == "BuildPanels"));
            Assert.True(Act(selected, SetDownRow(selected, "north")));
            Assert.False(World(selected).Any(a => a.Name == "BuildPanels"));
            Assert.True(Pack.Objects.Contains(other));
        }

        [TestCase("damage")] [TestCase("mark")] [TestCase("other")] [TestCase("loan")]
        [TestCase("claimed")] [TestCase("effect")] [TestCase("duplicate")]
        public void HousingBuildNeverVolunteersTheWrongPanel(string why)
        {
            RevealPanelSite();
            var selected = Carry("TimberWallPanel");
            var other = Carry(why == "other" ? "HingedTimberDoor" : "TimberWallPanel");
            if (why == "damage") --other.GetPart<DestructiblePart>().HP;
            if (why == "mark") other.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "North" });
            if (why == "claimed") other.SetTag("Owned", "true");
            if (why == "loan") other.Properties["OwnerID"] = "neighbour";
            if (why == "effect") other.ApplyEffect(new BrokenEffect());
            if (why == "duplicate") Pack.Objects.Add(other);
            StringAssert.Contains("(1)", Actions(selected).Single(a => a.Name == "BuildPanels").Display);
            if (why != "mark" && why != "duplicate")
                Assert.False(Actions(other).Any(a => a.Name == "BuildPanels"));
            Assert.IsEmpty(Held());
        }

        [Test] public void HousingBuildRecoveredAndNewWholePanelsCanWorkTogether()
        {
            RevealPanelSite();
            var first = Standing("TimberWallPanel", "northwest");
            Assert.True(Act(first, World(first).Single(a => a.Name == "TakeUpFixture").Command));
            var second = Carry("TimberWallPanel");
            StringAssert.Contains("(2)", Actions(first).Single(a => a.Name == "BuildPanels").Display);
            StringAssert.Contains("(2)", Actions(second).Single(a => a.Name == "BuildPanels").Display);
            Assert.AreEqual(1, first.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.AreEqual(0, second.GetPart<PackableFixturePart>().PlacementSerial);
        }

        [Test] public void HousingBuildSelectedFirstThenPinTheActualNextPiece()
        {
            RevealPanelSite();
            var other = Carry("TimberWallPanel");
            var first = Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            var late = Carry("TimberWallPanel");
            Assert.AreSame(first, run.Piece);
            Assert.AreEqual(2, run.Left);
            var here = Zone.GetEntityCell(Actor);
            Assert.IsNull(run.Quote(here, out string why));
            Assert.IsNotEmpty(why);
            Assert.IsNull(run.Quote(Zone.GetCell(AX + 2, AY), out _));
            var west = Zone.GetCell(AX - 1, AY);
            var corner = Zone.GetCell(AX - 1, AY - 1);
            var quote = run.Quote(corner, out _);
            Assert.AreEqual(SetDownRow(first, "northwest"), quote);
            Assert.False(run.Advance(corner));
            Assert.True(Act(first, quote));
            Assert.True(run.Advance(corner));
            Assert.AreSame(other, run.Piece);
            Assert.AreEqual(1, run.Left);
            Assert.IsNull(run.Quote(corner, out _));
            Assert.AreEqual(SetDownRow(other, "west"), run.Quote(west, out _));
            Assert.True(Act(other, run.Quote(west, out _)));
            Assert.False(run.Advance(west));
            Assert.AreEqual(0, run.Left);
            Assert.True(Pack.Objects.Contains(late));
            CollectionAssert.AreEquivalent(new[] { first, other }, Held());
        }

        [TestCase("dark")] [TestCase("occupied")] [TestCase("loan")] [TestCase("loss")]
        [TestCase("new mark")] [TestCase("injury")] [TestCase("displaced")] [TestCase("damage")]
        public void HousingBuildRechecksThePlayerAndTheSelectedPiece(string change)
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            var spare = Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            var target = Zone.GetCell(AX - 1, AY);
            Assert.IsNotNull(run.Quote(target, out _));
            if (change == "dark") target.IsVisible = false;
            if (change == "occupied") Place("StoneWall", AX - 1, AY);
            if (change == "loan") first.SetTag("Owned", "true");
            if (change == "loss") Pack.Objects.Remove(first);
            if (change == "new mark") first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.ColorMark, ColorIndex = 4 });
            if (change == "injury") Actor.GetStat("Hitpoints").Penalty++;
            if (change == "displaced") Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            if (change == "damage") --first.GetPart<DestructiblePart>().HP;
            Assert.IsNull(run.Quote(target, out _));
            Assert.AreSame(first, run.Piece);
            Assert.True(Pack.Objects.Contains(spare));
            Assert.IsEmpty(Held());
        }

        [Test] public void HousingBuildFurtherStockCannotDisappearBehindTheCount()
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            Carry("TimberWallPanel");
            var last = Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            Assert.AreEqual(3, run.Left);
            Assert.True(Act(first, SetDownRow(first, "northwest")));
            last.SetTag("Owned", "true");
            Assert.False(run.Advance(Zone.GetEntityCell(first)));
            Assert.IsNull(run.Quote(Zone.GetCell(AX, AY - 1), out _));
            Assert.True(Pack.Objects.Contains(last));
        }

        [Test] public void HousingBuildInjuryAfterHealingStillInterrupts()
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            Carry("TimberWallPanel");
            var hp = Actor.GetStat("Hitpoints");
            hp.BaseValue = 12;
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            Assert.True(Act(first, SetDownRow(first, "northwest")));
            hp.BaseValue = 16;
            Assert.True(run.Advance(Zone.GetEntityCell(first)));
            CombatSystem.ApplyDamage(Actor, new Damage(2), null, Zone);
            Assert.AreEqual(14, hp.BaseValue);
            Assert.IsNull(run.Quote(Zone.GetCell(AX, AY - 1), out _));
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingBuildAVisibleThreatCanStopTheNextPlacement(bool seen)
        {
            RevealPanelSite();
            var first = Carry("TimberWallPanel");
            Carry("TimberWallPanel");
            var run = new HeldFixtureActions.PanelRun(Actor, first);
            Assert.True(Act(first, SetDownRow(first, "northwest")));
            var threat = Place("SkySari", AX + 1, AY);
            threat.GetPart<BrainPart>().SetPersonallyHostile(Actor, false);
            Zone.GetEntityCell(threat).IsVisible = seen;
            Assert.AreEqual(!seen, run.Advance(Zone.GetEntityCell(first)));
            Assert.AreEqual(1, Held().Count);
        }

        private InventoryAction PointAtPanelSite(Cell target)
        {
            var rows = CellMenu(target.X, target.Y).ToList();
            if (rows.Any(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.SetDown))
                rows = WorldInteractionSystem.BuildToolGroupActions(target, Actor, ToolGroups.SetDown);
            return rows.SingleOrDefault(row => row.Via?.BlueprintName == "TimberWallPanel" && row.Name == "SetDownFixture");
        }

        [TestCase("north")] [TestCase("west")] [TestCase("full")] [TestCase("dark")]
        [TestCase("both foreign")] [TestCase("occupied")] [TestCase("loose")]
        public void HousingRefitCornerNamesOnlyAPanelYouCanTakeUp(string situation)
        {
            RevealPanelSite();
            var north = Standing("TimberWallPanel", "north");
            var west = situation == "loose" ? Place("TimberWallPanel", AX - 1, AY) : Standing("TimberWallPanel", "west");
            var door = Standing("HingedTimberDoor", "northeast");
            Assert.True(Act(door, DoorPart.CloseCommand));
            var run = new HeldFixtureActions.PanelRun(Actor, Carry("TimberWallPanel"));
            var target = Zone.GetCell(AX - 1, AY - 1);
            // A long wall, with no second gap in the visible detour radius.
            for (int x = -10; x <= 10; x++)
                if (Math.Abs(x) >= 2) Place("StoneWall", AX + x, AY - 1);
            if (situation == "full") Pack.MaxWeight = Pack.GetCarriedWeight();
            if (situation == "dark") Zone.GetEntityCell(west).IsVisible = false;
            if (situation == "occupied") Place("StoneWall", target.X, target.Y);
            if (situation is "west" or "both foreign") north.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (situation == "both foreign") west.GetPart<InstallationMarkerPart>().Origin = "Generated";
            Assert.IsNull(run.Quote(target, out string why));
            if (situation is "north" or "west")
            {
                StringAssert.Contains(situation + " panel", why);
                StringAssert.Contains("corner first", why);
                var pointed = PointAtPanelSite(target);
                Assert.NotNull(pointed, "A missing wall option gave no explanation in the direction menu.");
                Assert.True(pointed.IsDisabled);
                Assert.AreEqual(PlacementCheck.Passage, pointed.DisabledCode);
                Assert.AreEqual(why, pointed.DisabledReason);
                Carry("TimberWallPanel");
                Carry("CampBench");
                Carry("CampBedroll");
                Assert.AreEqual(why, PointAtPanelSite(target).DisabledReason, "Identical panels show only one refusal.");
                target.IsVisible = false;
                Assert.IsNull(PointAtPanelSite(target));
            }
            else
            {
                StringAssert.DoesNotContain("panel", why);
                var pointed = PointAtPanelSite(target);
                if (pointed != null) Assert.AreEqual(why, pointed.DisabledReason);
            }
            StringAssert.DoesNotContain("door", why);
            Assert.True(door.GetPart<DoorPart>().IsClosed);
            Assert.AreEqual(1, run.Left);
        }

        [TestCase("ready")] [TestCase("dark")] [TestCase("unknown")] [TestCase("handed over")]
        [TestCase("spiked")] [TestCase("braced")] [TestCase("locked")] [TestCase("busy")]
        [TestCase("absent")] [TestCase("off axis")] [TestCase("open")]
        [TestCase("hidden cargo")] [TestCase("loose")] [TestCase("other owner")]
        public void HousingRefitOnlyOffersAnAdjacentUsableDoorBesideTheLastPanel(string state)
        {
            RevealPanelSite();
            var door = state == "absent" ? null : Standing("HingedTimberDoor", state == "off axis" ? "east" : "northeast");
            if (door != null && state != "open") Assert.True(Act(door, DoorPart.CloseCommand));
            var left = state == "loose" ? Place("TimberWallPanel", AX - 1, AY - 1) : Standing("TimberWallPanel", "northwest");
            if (state == "loose") Place("StoneWall", AX - 1, AY - 1);
            var target = Zone.GetCell(AX, AY - 1);
            for (int x = -10; x <= 10; x++)
                if (Math.Abs(x) >= 2 || x == 1 && state is "absent" or "off axis")
                    Place("StoneWall", AX + x, AY - 1);
            if (state is "spiked" or "braced")
            {
                var wedge = Carry(state == "spiked" ? "IronSpikeComponent" : "FieldHaftComponent");
                Assert.True(Act(wedge, Choice(wedge, "BraceDoor|")));
            }
            if (state == "locked") door.AddPart(new LockPart());
            if (state == "dark") Zone.GetEntityCell(door).IsVisible = false;
            if (state == "unknown") Zone.GetEntityCell(door).Explored = false;
            if (state == "handed over") door.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (state == "busy") Place("BaseChest", AX + 1, AY - 1);
            if (state == "other owner") door.GetPart<DoorPart>().OwnerId = "elsewhere";
            if (state == "hidden cargo") Place("BaseChest", AX + 1, AY - 1).GetPart<RenderPart>().Visible = false;
            var run = new HeldFixtureActions.PanelRun(Actor, Carry("TimberWallPanel"));
            var quote = run.Quote(target, out string why);
            if (state == "open") { Assert.NotNull(quote); return; }
            Assert.IsNull(quote);
            if (state is "ready" or "hidden cargo")
            {
                StringAssert.Contains("northeast door", why);
                var pointed = PointAtPanelSite(target);
                Assert.NotNull(pointed);
                Assert.True(pointed.IsDisabled);
                Assert.AreEqual(why, pointed.DisabledReason);
                Assert.True(door.GetPart<DoorPart>().IsClosed);
                Assert.True(Act(door, DoorPart.OpenCommand));
                if (state == "ready")
                {
                    Assert.NotNull(run.Quote(target, out _));
                    Assert.False(PointAtPanelSite(target).IsDisabled);
                }
            }
            else StringAssert.DoesNotContain("door", why);
            Assert.AreSame(Zone.GetCell(AX - 1, AY - 1), Zone.GetEntityCell(left));
            Assert.AreEqual(1, run.Left);
        }

        const string Above = "Overhead cover blocks dives where you stand.";
        const string Sky = "Open sky above you.";
        const string Thin = "Shade only. Dives can still reach you.";
        const string CoveredTile = "Cover blocks dives here.";
        const string ThinTile = "This cloth gives shade only.";

        string LookOverhead(int x, int y) =>
            string.Join("\n", LookQueryService.BuildSnapshot(Actor, Zone, AX + x, AY + y).DetailLines);

        [TestCase(true)] [TestCase(false)]
        public void HousingCoverViewerAtTheEdgeCanInspectTheSameBench(bool menu)
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "east");
            StringAssert.DoesNotContain(Sky, HousingLine(bench, menu));
            StringAssert.DoesNotContain(Above, HousingLine(bench, menu));
            var shade = Standing("CampAwning", "south");
            StringAssert.Contains(Above, HousingLine(bench, menu));
            StringAssert.Contains(Above, HousingLine(shade, menu));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            StringAssert.Contains(Sky, HousingLine(bench, menu));
            StringAssert.DoesNotContain(Above, HousingLine(bench, menu));
            StringAssert.Contains(CoveredTile, LookOverhead(1, 0));
            StringAssert.DoesNotContain(CoveredTile, LookOverhead(0, -1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.True(Act(shade, World(shade).Single(a => a.Name == "TakeUpFixture").Command));
            StringAssert.DoesNotContain(Above, HousingLine(bench, menu));
            StringAssert.DoesNotContain(CoveredTile, LookOverhead(0, 0));
            Assert.True(Pack.Contains(shade));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void HousingCoverActualFootprintFollowsShadeRange(int radius)
        {
            RevealPanelSite();
            var shade = Standing("CampAwning", "south");
            shade.GetPart<ShadePart>().Radius = radius;
            for (int dx = -3; dx <= 3; ++dx)
            for (int dy = -3; dy <= 3; ++dy)
            {
                bool expected = Math.Max(Math.Abs(dx), Math.Abs(dy)) <= radius;
                var cell = Zone.GetCell(AX + dx, AY + dy + 1);
                Assert.AreEqual(expected, ShadePart.CoversFromAbove(Zone, cell));
                Assert.AreEqual(expected, LookOverhead(dx, dy + 1).Contains(CoveredTile), $"{dx},{dy}");
                Assert.False(cell.IsInterior);
            }
        }

        [Test] public void HousingCoverBrokenShadeOverlapsIntactShadeAndRealRoofs()
        {
            RevealPanelSite();
            var first = Standing("CampAwning", "south");
            Assert.True(first.ApplyEffect(new BrokenEffect()));
            var here = Zone.GetEntityCell(Actor);
            Assert.True(ShadePart.Covers(Zone, here));
            Assert.False(ShadePart.CoversFromAbove(Zone, here));
            StringAssert.Contains(Thin, HousingLine(first));
            StringAssert.Contains(ThinTile, LookOverhead(0, 0));
            var second = Standing("CampAwning", "north");
            StringAssert.Contains(Above, HousingLine(first, true));
            StringAssert.Contains(CoveredTile, LookOverhead(0, 0));
            StringAssert.DoesNotContain(ThinTile, LookOverhead(0, 0));
            Assert.True(Act(second, World(second).Single(a => a.Name == "TakeUpFixture").Command));
            StringAssert.Contains(Thin, HousingLine(first, true));
            here.IsInterior = true;
            StringAssert.Contains(Above, HousingLine(first));
            StringAssert.DoesNotContain(ThinTile, LookOverhead(0, 0));
        }

        [TestCase("target")] [TestCase("unseen cloth")] [TestCase("undisclosed cloth")] [TestCase("loose")]
        public void HousingCoverLookRespectsTheTargetAndTheSource(string fault)
        {
            RevealPanelSite();
            var cloth = fault == "loose" ? Place("CampAwning", AX, AY + 1) : Standing("CampAwning", "south");
            if (fault == "target") Zone.GetCell(AX + 1, AY + 1).IsVisible = false;
            if (fault == "unseen cloth") Zone.GetEntityCell(cloth).IsVisible = false;
            if (fault == "undisclosed cloth") cloth.GetPart<RenderPart>().Visible = false;
            Assert.AreEqual(fault != "loose", ShadePart.CoversFromAbove(Zone, Zone.GetCell(AX + 1, AY + 1)));
            StringAssert.DoesNotContain(CoveredTile, LookOverhead(1, 1));
            StringAssert.DoesNotContain(ThinTile, LookOverhead(1, 1));
        }

        [Test] public void HousingCoverWallsDoNotSupplyARoof()
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "south");
            for (int x = -2; x <= 2; ++x)
            for (int y = -2; y <= 2; ++y)
                if (Math.Max(Math.Abs(x), Math.Abs(y)) == 2) Place("StoneWall", AX + x, AY + y);
            FieldOfView.Compute(Zone, AX, AY, 8);
            StringAssert.Contains(EnclosedRoom, HousingLine(bench));
            StringAssert.Contains(Sky, HousingLine(bench));
            Assert.False(ShadePart.CoversFromAbove(Zone, Zone.GetEntityCell(Actor)));
            var cloth = Standing("CampAwning", "north");
            StringAssert.Contains(Above, HousingLine(bench, true));
            StringAssert.Contains(EnclosedRoom, HousingLine(bench, true));
            Assert.False(Zone.GetEntityCell(Actor).IsInterior);
            Assert.True(Act(cloth, World(cloth).Single(a => a.Name == "TakeUpFixture").Command));
            StringAssert.Contains(Sky, HousingLine(bench, true));
        }

        [Test] public void HousingCoverHiddenSecondCanopyNeverChangesTheVisibleClothReport()
        {
            RevealPanelSite();
            var torn = Standing("CampAwning", "south");
            Assert.True(torn.ApplyEffect(new BrokenEffect()));
            string before = LookOverhead(1, 0);
            StringAssert.Contains(ThinTile, before);
            var second = Standing("CampAwning", "north");
            Zone.GetEntityCell(second).IsVisible = false;
            Assert.True(ShadePart.CoversFromAbove(Zone, Zone.GetCell(AX + 1, AY)));
            Assert.AreEqual(before, LookOverhead(1, 0));
            // Physical protection at your feet is observable without naming the other object.
            StringAssert.Contains(Above, HousingLine(torn));
        }

        [Test] public void HousingCoverFireAndGasKeepTheirPriority()
        {
            RevealPanelSite();
            Standing("CampAwning", "south");
            var fire = Place("Campfire", AX + 1, AY + 1);
            Light(fire);
            var detail = LookQueryService.BuildSnapshot(Actor, Zone, AX + 1, AY + 1).DetailLines;
            StringAssert.StartsWith("Fuel:", detail[0]);
            StringAssert.StartsWith("Flame remaining:", detail[1]);
            var gas = new Entity { ID = "test-cloud", BlueprintName = "readout-test-cloud" };
            gas.SetTag("Gas");
            gas.AddPart(new RenderPart { DisplayName = "cloud", RenderString = "°", ColorString = "&g" });
            gas.AddPart(new PhysicsPart { Solid = false, Takeable = false });
            gas.AddPart(new GasPoolPart { GasId = "poison", Density = 6 });
            gas.AddPart(new GasPoisonPart());
            Assert.True(Zone.AddEntity(gas, AX - 1, AY + 1));
            var warning = LookQueryService.BuildSnapshot(Actor, Zone, AX - 1, AY + 1).DetailLines;
            Assert.True(warning.Take(2).Any(line => line.Contains("poison gas")));
        }

        [Test] public void HousingCoverReachAcrossAWallIsIndependentOfTheLookReadout()
        {
            RevealPanelSite();
            var shade = Standing("CampAwning", "south");
            shade.GetPart<ShadePart>().Radius = 2;
            Place("StoneWall", AX, AY + 2);
            Assert.True(ShadePart.CoversFromAbove(Zone, Zone.GetCell(AX, AY + 3)));
            Assert.True(ShadePart.Covers(Zone, Zone.GetCell(AX, AY + 3)));
            FieldOfView.Compute(Zone, AX, AY, 8);
            Assert.False(Zone.GetCell(AX, AY + 3).IsVisible);
            StringAssert.DoesNotContain(CoveredTile, LookOverhead(0, 3));
        }

        [TestCase("pitch")] [TestCase("break")] [TestCase("pack")]
        public void HousingCoverACommittedDiveChecksTheSameFootprintAgain(string response)
        {
            RevealPanelSite();
            var bird = Place("SkySari", AX + 5, AY);
            var dive = bird.GetPart<StoopPart>();
            var random = new System.Random(21);
            Assert.True(dive.TryAct(Actor, Zone, random, true));
            int hp = Actor.GetStatValue("Hitpoints");
            var shade = Standing("CampAwning", "south");
            Assert.False(dive.Shadows(Zone, AX, AY));
            if (response == "pack") Assert.True(Act(shade, World(shade).Single(a => a.Name == "TakeUpFixture").Command));
            if (response == "break") Assert.True(shade.ApplyEffect(new BrokenEffect()));
            Assert.AreEqual(response != "pitch", dive.Shadows(Zone, AX, AY));
            for (int turn = 0; turn < 6 && dive.IsAloft; turn++) dive.AdvancePending(Zone, random);
            Assert.False(dive.IsAloft);
            Assert.AreEqual(response == "pitch", Zone.GetEntityCell(bird).X == AX + 5);
            if (response == "pitch") Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
        }

        [Test] public void HousingCoverStepOutOntoAnOpenThreshold()
        {
            RevealPanelSite();
            var door = Standing("HingedTimberDoor", "north");
            var cloth = Standing("CampAwning", "south");
            StringAssert.Contains(Above, HousingLine(door, true));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            NoRoomClaim(HousingLine(door));
            StringAssert.Contains(Sky, HousingLine(door, true));
            StringAssert.Contains(Sky, HousingLine(door));
            Assert.False(ShadePart.CoversFromAbove(Zone, Zone.GetEntityCell(Actor)));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            StringAssert.Contains(Above, HousingLine(door));
            Assert.True(Act(cloth, World(cloth).Single(a => a.Name == "TakeUpFixture").Command));
            StringAssert.DoesNotContain(Above, HousingLine(door));
        }

        [TestCase("CampAwning", "CampBox")] [TestCase("CampAwning", "BaseChest")]
        [TestCase("CampBench", "CampBox")] [TestCase("CampBench", "BaseChest")]
        public void HousingTrailWorkBesideLoadedStorageInEitherOrder(string work, string storage)
        {
            RevealPanelSite();
            var kit = Standing(work, "east");
            var box = Standing(storage, "southeast");
            var goods = box.GetPart<ContainerPart>();
            var food = Factory.CreateEntity("LakePerch");
            Assert.True(goods.AddItem(food));
            goods.MaxItems = 1;
            Assert.True(Act(kit, World(kit).Single(a => a.Name == "TakeUpFixture").Command));
            var command = SetDownRows(kit).FirstOrDefault(a => a.Display == "set down east");
            Assert.NotNull(command, "I should not have to lift a loaded box to put this back.");
            Assert.True(Act(kit, command.Command));
            Assert.False(MovementSystem.TryMove(Actor, Zone, 1, 1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.False(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.True(Act(kit, HeldFixtureActions.MoveCommand(Zone, kit, AX - 1, AY)));
            Assert.True(Act(kit, HeldFixtureActions.MoveCommand(Zone, kit, AX + 1, AY)));
            Assert.AreSame(food, goods.Contents.Single());
        }

        [TestCase("dark")] [TestCase("reserved")] [TestCase("changed hands")]
        [TestCase("locked")] [TestCase("hot")] [TestCase("second obstacle")]
        [TestCase("blind approaches")] [TestCase("occupied")]
        public void HousingTrailWithdrawsAnOldOfferWhenTheWorkAreaChanges(string condition)
        {
            RevealPanelSite();
            var box = Standing("CampBox", "southeast");
            var kit = Carry("CampAwning");
            var row = SetDownRows(kit).FirstOrDefault(a => a.Display == "set down east");
            Assert.NotNull(row);
            switch (condition)
            {
                case "dark": Zone.GetEntityCell(box).IsVisible = false; break;
                case "reserved": box.AddPart(new LocalPorterReservationPart()); break;
                case "changed hands": box.GetPart<InstallationMarkerPart>().Origin = "Generated"; break;
                case "locked": box.GetPart<ContainerPart>().Locked = true; break;
                case "hot": box.GetPart<ThermalPart>().Temperature = 1000; break;
                case "second obstacle": Place("StoneWall", AX + 1, AY + 1); break;
                case "occupied": Place("Dagger", AX + 1, AY); break;
                case "blind approaches":
                    Zone.GetCell(AX, AY).IsVisible = Zone.GetCell(AX + 2, AY).IsVisible
                        = Zone.GetCell(AX + 1, AY - 1).IsVisible = false;
                    break;
            }
            Assert.False(Act(kit, row.Command));
            Assert.True(Pack.Contains(kit));
            Assert.AreSame(Zone.GetCell(AX + 1, AY + 1), Zone.GetEntityCell(box));
        }

        [TestCase("CampBox")] [TestCase("BaseChest")] [TestCase("CampHearth")] [TestCase("CampTrough")]
        public void HousingTrailDoesNotMakeAllKitsFitAroundABox(string other)
        {
            RevealPanelSite();
            Standing("CampBox", "southeast");
            Assert.False(SetDownRows(Carry(other)).Any(a => a.Display == "set down east"));
        }

        [TestCase("reserved")] [TestCase("locked")] [TestCase("handed over")] [TestCase("no approach")]
        [TestCase("new neighbor")]
        public void HousingTrailRecheckAccessAtCommit(string change)
        {
            RevealPanelSite();
            var box = Standing("CampBox", change == "new neighbor" ? "southwest" : "southeast");
            var stock = box.GetPart<ContainerPart>();
            var food = Factory.CreateEntity("LakePerch");
            Assert.True(stock.AddItem(food));
            var kit = Carry("CampAwning");
            var command = SetDownRow(kit, "east");
            int serial = kit.GetPart<PackableFixturePart>().PlacementSerial;
            if (change == "new neighbor")
                kit.AddPart(new BlockPlacement { EventName = InstallEvents.BeforeInstall,
                    Change = () => Assert.True(Zone.MoveEntity(box, AX + 1, AY + 1)) });
            bool observed = false;
            Actor.AddPart(new AfterFieldPlacement { OnPlaced = () =>
            {
                observed = Zone.GetEntityCell(kit) == Zone.GetCell(AX + 1, AY);
                switch (change)
                {
                    case "reserved": box.AddPart(new LocalPorterReservationPart()); break;
                    case "new neighbor":
                    case "locked": stock.Locked = true; break;
                    case "handed over": box.GetPart<InstallationMarkerPart>().Origin = "Generated"; break;
                    case "no approach":
                        Zone.GetCell(AX, AY).IsVisible = Zone.GetCell(AX + 2, AY).IsVisible
                            = Zone.GetCell(AX + 1, AY - 1).IsVisible = false;
                        break;
                }
            } });
            Assert.False(Act(kit, command));
            Assert.True(observed);
            Assert.True(Pack.Contains(kit));
            Assert.IsNull(Zone.GetEntityCell(kit));
            Assert.AreEqual(serial, kit.GetPart<PackableFixturePart>().PlacementSerial);
            Assert.AreSame(Zone.GetCell(AX + 1, AY + 1), Zone.GetEntityCell(box));
            Assert.AreSame(food, stock.Contents.Single());
        }

        const string EnclosedRoom = "Walls enclose this space.";
        const string GapNorthwest = "Gap in the wall to the northwest.";
        const string NorthOpen = "Open doorway to the north.";

        string HousingLine(Entity fitting, bool menu = false)
        {
            var part = fitting.GetPart<PackableFixturePart>();
            var context = new DescribeContext { Viewer = Actor, Owner = fitting, Zone = Zone, Cell = Zone.GetEntityCell(fitting), Full = true };
            if (!menu) return part.DescribeState(context) ?? "";
            var lines = new List<string>();
            part.AppendMenuStatus(context, lines);
            return string.Join("\n", lines);
        }

        static void NoRoomClaim(string line)
        {
            StringAssert.DoesNotContain(EnclosedRoom, line);
            StringAssert.DoesNotContain("Gap in the wall", line);
            StringAssert.DoesNotContain("Open doorway", line);
        }

        [TestCase("complete")] [TestCase("corner")] [TestCase("two")]
        [TestCase("crate")] [TestCase("blind")] [TestCase("unexplored")]
        [TestCase("loose")] [TestCase("second gap")] [TestCase("blind floor")]
        public void HousingBoundaryAtBenchUsesAllEightDirections(string state)
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "south");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            var panel = Standing("TimberWallPanel", "north");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            NoRoomClaim(HousingLine(bench));
            bool gap = state is "corner" or "crate" or "two" or "loose" or "second gap";
            for (int x = -2; x <= 2; x++)
            for (int y = -2; y <= 2; y++)
            {
                if (Math.Max(Math.Abs(x), Math.Abs(y)) != 2 || x == 0 && y == -2) continue;
                if (gap && x == -2 && y == -2 || state == "two" && x == -1 && y == -2
                    || state == "second gap" && x == 2 && y == 2) continue;
                Place("StoneWall", AX + x, AY + y);
            }
            if (state == "crate") Place("BaseChest", AX - 2, AY - 2);
            if (state == "loose") Place("TimberWallPanel", AX - 2, AY - 2);
            if (state == "blind") Zone.GetCell(AX + 2, AY).IsVisible = false;
            if (state == "unexplored") Zone.GetCell(AX + 2, AY).Explored = false;
            if (state == "blind floor") Zone.GetCell(AX + 1, AY).IsVisible = false;
            foreach (bool menu in new[] { false, true })
            {
                string line = HousingLine(bench, menu);
                if (state == "complete") StringAssert.Contains(EnclosedRoom, line);
                else if (state is "corner" or "loose" or "crate") StringAssert.Contains(GapNorthwest, line);
                else NoRoomClaim(line);
            }
            NoRoomClaim(HousingLine(panel)); // The panel is two squares away.
            NoRoomClaim(HousingLine(Carry("CampBench")));
            Assert.False(Zone.GetCell(AX, AY).IsInterior);
        }

        [Test] public void HousingBoundaryFollowsTheDoorAndTheViewer()
        {
            RevealPanelSite();
            var door = Standing("HingedTimberDoor", "north");
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                if (x != 0 || y > 0) Place("SandstoneWall", AX + x, AY + y);
            FieldOfView.Compute(Zone, AX, AY, 8);
            StringAssert.Contains(NorthOpen, HousingLine(door, true));
            Assert.True(Act(door, DoorPart.CloseCommand));
            FieldOfView.Compute(Zone, AX, AY, 8);
            StringAssert.Contains(EnclosedRoom, HousingLine(door));
            Assert.True(Act(door, DoorPart.OpenCommand));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            FieldOfView.Compute(Zone, AX, AY - 2, 8);
            NoRoomClaim(HousingLine(door));
            Assert.True(Act(door, DoorPart.CloseCommand));
            FieldOfView.Compute(Zone, AX, AY - 2, 8);
            NoRoomClaim(HousingLine(door, true));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingBoundaryAvoidsInventingAGapInAPassage(bool withDoor)
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "south");
            if (withDoor) Standing("HingedTimberDoor", "north");
            for (int y = -4; y <= 2; ++y)
            {
                Place("StoneWall", AX - 1, AY + y);
                Place("StoneWall", AX + 1, AY + y);
            }
            Place("StoneWall", AX, AY + 2);
            FieldOfView.Compute(Zone, AX, AY, 8);
            if (withDoor) StringAssert.Contains(NorthOpen, HousingLine(bench, true));
            else NoRoomClaim(HousingLine(bench));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingRoomBuildingFromInsideLeavesTheSameUsefulWorkshop(bool rock)
        {
            void Look()
            {
                var here = Zone.GetEntityCell(Actor);
                FieldOfView.Compute(Zone, here.X, here.Y, 8);
            }
            void Go(int x, int y)
            {
                var here = Zone.GetEntityCell(Actor);
                while (here.X != AX + x || here.Y != AY + y)
                {
                    int dx = Math.Sign(AX + x - here.X), dy = Math.Sign(AY + y - here.Y);
                    Assert.True(MovementSystem.TryMove(Actor, Zone, dx, dy), $"Step to {x},{y}");
                    here = Zone.GetEntityCell(Actor);
                    Look();
                }
            }
            Entity Fit(string blueprint, int x, int y, string dir)
            {
                Go(x, y);
                Look();
                var kit = Carry(blueprint);
                var row = SetDownRows(kit).FirstOrDefault(a => a.Display == "set down " + dir || a.Display.StartsWith("set down " + dir + " (", StringComparison.Ordinal));
                Assert.NotNull(row, $"From {x},{y} fitting {blueprint} {dir}. Standing {Held().Count}");
                Assert.True(Act(kit, row.Command));
                Look();
                return kit;
            }

            if (rock) for (int x = -2; x <= 2; ++x) Place("StoneWall", AX + x, AY + 2);
            else
            {
                Fit("TimberWallPanel", -1, 1, "southwest");
                for (int x = -1; x <= 1; ++x) Fit("TimberWallPanel", x, 1, "south");
                Fit("TimberWallPanel", 1, 1, "southeast");
            }
            foreach (int side in new[] { -1, 1 })
            {
                for (int y = 1; y >= -1; --y) Fit("TimberWallPanel", side, y, side < 0 ? "west" : "east");
                Fit("TimberWallPanel", side, -1, side < 0 ? "northwest" : "northeast");
                Fit("TimberWallPanel", side, -1, "north");
            }
            var door = Fit("HingedTimberDoor", 0, -1, "north");
            Assert.AreEqual(rock ? 11 : 16, Held().Count);
            var bench = Fit("CampBench", 0, 0, "south");
            StringAssert.Contains(NorthOpen, HousingLine(bench));
            Go(0, -1);
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.False(MovementSystem.TryMove(Actor, Zone, 0, -1));
            Go(0, 0);
            StringAssert.Contains(EnclosedRoom, HousingLine(bench, true));
            Go(0, -1);
            Assert.True(Act(door, DoorPart.OpenCommand));
            Go(0, -3);
            Assert.True(Held().Contains(bench));
        }

        [TestCase("CampBench", "SandstoneWall")]
        [TestCase("CampBench", "StoneWall")]
        [TestCase("CampAwning", "StoneWall")]
        [TestCase("BaseChest", "SandstoneWall")]
        [TestCase("CampBox", "StoneWall")]
        public void HousingRoomARealFaceSupportsCompactKitsInAnUnfinishedYard(string blueprint, string rock)
        {
            for (int dx = -1; dx <= 1; ++dx) Place(rock, AX + dx, AY + 2);
            FieldOfView.Compute(Zone, AX, AY, 8);
            var piece = Standing(blueprint, "south");
            Assert.AreSame(piece, Held().Single());
            Assert.False(Zone.GetCell(AX, AY + 1).IsInterior);
            Assert.True(Act(piece, World(piece).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.True(Pack.Contains(piece));
        }

        [TestCase("lone")] [TestCase("gap")] [TestCase("wood")] [TestCase("hidden")]
        [TestCase("owned")] [TestCase("hot")] [TestCase("occupied")] [TestCase("crate")]
        [TestCase("door")] [TestCase("dark")] [TestCase("reserved")] [TestCase("inside")]
        [TestCase("interior floor")] [TestCase("no side")] [TestCase("machine")] [TestCase("road")]
        public void HousingRoomNoStoneShortcutThroughAnObstruction(string fault)
        {
            RevealPanelSite();
            var kit = Carry(fault == "machine" ? "CampStill" : "CampBench");
            Place("StoneWall", AX, AY + 2);
            if (fault != "lone") Place("StoneWall", AX - 1, AY + 2);
            if (fault != "lone" && fault != "gap")
            {
                var side = Place("SandstoneWall", AX + 1, AY + 2);
                var cell = Zone.GetEntityCell(side);
                switch (fault)
                {
                    case "wood": side.GetPart<MaterialPart>().MaterialID = "Wood"; break;
                    case "hidden": side.GetPart<RenderPart>().Visible = false; break;
                    case "owned": side.SetTag("Owned"); break;
                    case "hot": side.GetPart<ThermalPart>().Temperature = 1000; break;
                    case "occupied": Place("SalvagedTimber", AX, AY + 1); break;
                    case "crate": Place("CampBox", AX, AY + 2); break;
                    case "door": Place("VillageDoor", AX, AY + 3); break;
                    case "dark": cell.IsVisible = false; break;
                    case "reserved": side.AddPart(new LocalPorterReservationPart()); break;
                    case "inside": cell.IsInterior = true; break;
                    case "road": Place("RoadStone", AX, AY + 1); break;
                    case "interior floor": Zone.GetCell(AX, AY + 1).IsInterior = true; break;
                    case "no side":
                        for (int dy = 0; dy < 2; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                                if (dy == 0 || dx != 0) Place("StoneWall", AX + dx, AY + dy);
                        break;
                }
            }
            Assert.False(SetDownRows(kit).Any(a => a.Display == "set down south"));
            Assert.True(Pack.Contains(kit));
        }

        [Test] public void HousingRoomAQuotedBenchRechecksSupportBeforePlacement()
        {
            RevealPanelSite();
            var kit = Carry("CampBench");
            Place("StoneWall", AX - 1, AY + 2);
            Place("StoneWall", AX, AY + 2);
            var edge = Place("StoneWall", AX + 1, AY + 2);
            var place = SetDownRow(kit, "south");
            Zone.RemoveEntity(edge);
            Assert.False(Act(kit, place));
            Assert.True(Pack.Contains(kit));
            Assert.IsEmpty(Held());
        }

        [Test] public void HousingRoomMissingCornerCheckWithOrdinaryMovement()
        {
            Place("StoneWall", AX - 1, AY);
            Place("StoneWall", AX, AY - 1);
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, -1));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 1));
            Place("StoneWall", AX - 1, AY - 1);
            Assert.False(MovementSystem.TryMove(Actor, Zone, -1, -1));
        }

        [TestCase("CampBench")] [TestCase("CampAwning")] [TestCase("CampBedroll")] [TestCase("CampBox")] [TestCase("BaseChest")]
        public void HousingRoomLossOfTheBackingAtCommitKeepsTheKit(string kind)
        {
            RevealPanelSite();
            var kit = Carry(kind);
            for (int x = -1; x <= 0; x++) Place("StoneWall", AX + x, AY + 2);
            var edge = Place("StoneWall", AX + 1, AY + 2);
            var place = SetDownRow(kit, "south");
            Actor.AddPart(new AfterFieldPlacement { OnPlaced = () => Zone.RemoveEntity(edge) });
            Assert.False(Act(kit, place));
            Assert.True(Pack.Contains(kit));
            Assert.IsEmpty(Held());
            Assert.IsNull(Zone.GetEntityCell(edge));
        }

        [TestCase(true, false)] [TestCase(false, false)]
        [TestCase(true, true)] [TestCase(false, true)]
        public void HousingRoomWalkableBenchAndDoorWorkInEitherOrder(bool benchFirst, bool narrow)
        {
            RevealPanelSite();
            if (narrow)
            {
                Standing("TimberWallPanel", "southwest");
                Standing("TimberWallPanel", "southeast");
            }
            for (int x = -1; x <= 1; x++) Place("StoneWall", AX + x, AY + 2);
            if (benchFirst) Standing("CampBench", "south");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            var door = Standing("HingedTimberDoor", "south");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            if (!benchFirst) Standing("CampBench", "south");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.True(Act(door, DoorPart.OpenCommand));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingRoomNoWorkThroughAClosedOrCrosswiseDoor(bool closed)
        {
            RevealPanelSite();
            Standing("TimberWallPanel", "southwest");
            Standing("TimberWallPanel", "southeast");
            for (int x = -1; x <= 1; x++) Place("StoneWall", AX + x, AY + 2);
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            var door = Standing("HingedTimberDoor", "south");
            var bench = Carry("CampBench");
            PlacementResult Check() => PlacementCheck.Evaluate(manager, Zone, AX, AY + 1,
                PackableFixtureRegistry.Get(CampKinds.Bench).Spec, bench);
            Assert.True(Check().Ok);
            if (closed) Assert.True(Act(door, DoorPart.CloseCommand));
            else door.GetPart<DoorPart>().QuarterTurns = 1;
            Assert.AreEqual(PlacementCheck.OpenNeighbours, Check().First);
        }

        [TestCase("BaseChest")] [TestCase("CampBox")]
        public void HousingRoomStorageNeverIgnoresAnUnrelatedDiagonalOrLanding(string kind)
        {
            RevealPanelSite();
            for (int x = -1; x <= 1; x++) Place("StoneWall", AX + x, AY + 2);
            var kit = Carry(kind);
            var other = Place("StoneWall", AX + 1, AY);
            Assert.False(SetDownRows(kit).Any(a => a.Display == "set down south"));
            Zone.RemoveEntity(other);
            var command = SetDownRow(kit, "south");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, -1));
            Standing("HingedTimberDoor", "south");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 0, 1));
            Assert.False(Act(kit, command));
            Assert.False(SetDownRows(kit).Any(a => a.Display == "set down south"));
        }

        // Same approach, with and without a walk-through threshold.
        [TestCase(true, "IronSpikeComponent")] [TestCase(true, "FieldHaftComponent")]
        [TestCase(false, "IronSpikeComponent")] [TestCase(false, "FieldHaftComponent")]
        public void HousingBraceFirstMenuRecoversOnlyAVisibleNearbyBrace(bool home, string blueprint)
        {
            RevealPanelSite();
            var door = home ? Standing("HingedTimberDoor", "east") : Place("VillageDoor", AX + 1, AY);
            if (!door.GetPart<DoorPart>().IsClosed) Assert.True(Act(door, DoorPart.CloseCommand));
            var wedge = Carry(blueprint);
            Assert.True(Act(wedge, Choice(wedge, "BraceDoor|")));
            var cell = Zone.GetEntityCell(door);
            InventoryAction[] Offered() => WorldInteractionSystem.BuildPileSummaryActions(cell, Actor)
                .Where(a => a.Command?.StartsWith("RemoveDoorBrace|", StringComparison.Ordinal) == true).ToArray();
            var entry = Offered().SingleOrDefault();
            Assert.NotNull(entry, "Remove the brace directly from the first menu.");
            Assert.AreSame(wedge, entry.Via);
            cell.IsVisible = false;
            Assert.IsEmpty(Offered());
            cell.IsVisible = true;
            wedge.GetPart<RenderPart>().Visible = false;
            Assert.IsEmpty(Offered());
            wedge.GetPart<RenderPart>().Visible = true;
            door.GetPart<RenderPart>().Visible = false;
            Assert.IsEmpty(Offered());
            door.GetPart<RenderPart>().Visible = true;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.IsEmpty(Offered());
            Assert.False(ChooseRow(entry, AX + 1, AY));
            Pack.MaxWeight = 400;
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            Assert.IsEmpty(Offered());
            Assert.False(ChooseRow(entry, AX + 1, AY));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.True(ChooseRow(Offered().Single(), AX + 1, AY));
            Assert.True(Pack.Contains(wedge));
            Assert.True(door.GetPart<DoorPart>().IsClosed);
            Assert.IsEmpty(Offered());
            Assert.True(Act(door, DoorPart.OpenCommand));
        }

        [Test] public void HousingDoorControlAFreeGapIsUsableButNotAPlaceForAWall()
        {
            RevealPanelSite();
            for (int dy = -9; dy <= 9; dy++)
                if (dy != 0) Place("StoneWall", AX + 1, AY + dy);
            var gap = Zone.GetCell(AX + 1, AY);
            Assert.False(gap.BlocksMovement() || gap.IsSolid() || gap.IsWall());
            var panel = Carry("TimberWallPanel");
            Assert.False(SetDownRows(panel).Any(a => a.Display == "set down east"));
            Assert.True(Pack.Contains(panel));
        }

        [Test] public void HousingDoorControlOrdinaryDoorStaysProtected()
        {
            RevealPanelSite();
            var door = Place("VillageDoor", AX + 1, AY);
            var gap = Zone.GetEntityCell(door);
            var part = door.GetPart<DoorPart>();
            Assert.False(gap.BlocksMovement());
            var load = Place("SalvagedTimber", gap.X, gap.Y);
            Assert.False(part.TrySetOpen(Actor, Zone, false));
            Assert.False(gap.BlocksMovement());
            Zone.RemoveEntity(load);
            Assert.True(part.TrySetOpen(Actor, Zone, false));
            Assert.True(gap.BlocksMovement() && gap.IsSolid() && gap.IsWall());
            Assert.True(part.TrySetOpen(Actor, Zone, true));
            Assert.False(SetDownRows(Carry("TimberWallPanel")).Any(a => a.Display == "set down northeast"));
        }

        [Test] public void HousingDoorCanReplaceAGapWithoutClosingTheLastExit()
        {
            RevealPanelSite();
            for (int dy = -9; dy <= 9; dy++)
                if (dy != 0) Place("StoneWall", AX + 1, AY + dy);
            Assert.True(Factory.Blueprints.ContainsKey("HingedTimberDoor"), "Need a real hinged door.");
            var door = Standing("HingedTimberDoor", "east");
            var gap = Zone.GetEntityCell(door);
            Assert.False(gap.BlocksMovement() || gap.IsSolid() || gap.IsWall());
            Assert.False(door.HasTag("Solid") || door.HasTag("Wall") || door.GetPart<PhysicsPart>().Solid);
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.True(gap.BlocksMovement() && gap.IsSolid() && gap.IsWall());
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.True(Act(door, DoorPart.OpenCommand));
            Assert.False(gap.BlocksMovement() || gap.IsSolid() || gap.IsWall());
            var load = Place("SalvagedTimber", gap.X, gap.Y);
            Assert.False(Act(door, DoorPart.CloseCommand));
            Assert.False(gap.BlocksMovement());
            Zone.RemoveEntity(load);
            Assert.True(Zone.MoveEntity(Actor, gap.X, gap.Y));
            Assert.False(Act(door, DoorPart.CloseCommand));
            Assert.True(Zone.MoveEntity(Actor, gap.X + 1, gap.Y));
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.True(Act(door, DoorPart.OpenCommand));
            Pack.MaxWeight = 400;
            Assert.True(Act(door, World(door).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.True(Pack.Contains(door));
            Assert.False(World(door).Any(a => a.Command == DoorPart.OpenCommand || a.Command == DoorPart.CloseCommand));
            Assert.False(gap.BlocksMovement() || gap.IsSolid() || gap.IsWall());
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingDoorAndWallFitInEitherOrder(bool doorFirst)
        {
            RevealPanelSite();
            Assert.True(Factory.Blueprints.ContainsKey("HingedTimberDoor"), "Need a real hinged door.");
            Entity door = doorFirst ? Standing("HingedTimberDoor", "east") : null;
            var wall = Standing("TimberWallPanel", "northeast");
            if (!doorFirst) door = Standing("HingedTimberDoor", "east");
            Assert.True(Zone.GetEntityCell(wall).IsWall());
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.True(Zone.GetEntityCell(door).IsWall());
            Assert.True(Act(door, DoorPart.OpenCommand));
            Assert.True(Zone.GetEntityCell(wall).IsWall());
            Assert.False(Zone.GetEntityCell(door).IsWall());
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingDoorOpenThresholdDoesNotCatchAStraightShot(bool home)
        {
            RevealPanelSite();
            var door = home ? Standing("HingedTimberDoor", "east") : Place("VillageDoor", AX + 1, AY);
            var far = Zone.GetCell(AX + 3, AY);
            LineTraceResult Trace() => LineTargeting.TraceFirstImpact(Zone, Actor, AX, AY, 1, 0, 3);
            Assert.AreSame(far, Trace().ImpactCell);
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.AreSame(Zone.GetEntityCell(door), Trace().ImpactCell);
            Assert.False(AIHelpers.HasLineOfSight(Zone, AX, AY, AX + 3, AY));
            Assert.True(Act(door, DoorPart.OpenCommand));
            Assert.AreSame(far, Trace().ImpactCell);
            Assert.True(AIHelpers.HasLineOfSight(Zone, AX, AY, AX + 3, AY));
        }

        [TestCase("FieldHaftComponent")] [TestCase("IronSpikeComponent")]
        public void HousingDoorCannotBeTakenOrMovedOffABrace(string blueprint)
        {
            RevealPanelSite();
            var door = Standing("HingedTimberDoor", "east");
            var take = World(door).Single(x => x.Name == "TakeUpFixture").Command;
            var move = HeldFixtureActions.MoveCommand(Zone, door, AX, AY - 1);
            var wedge = Carry(blueprint);
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.True(Act(wedge, Choice(wedge, "BraceDoor|")));
            Assert.False(Act(door, DoorPart.OpenCommand));
            Assert.False(Act(door, take));
            Assert.False(Act(door, move));
            Assert.False(HeldFixtureActions.CanMoveTo(Actor, door, Zone, AX, AY - 1, out _));
            Assert.AreSame(Zone.GetEntityCell(door), Zone.GetEntityCell(wedge));
            Assert.True(Act(wedge, Choice(wedge, "RemoveDoorBrace|")));
            Assert.True(Act(door, take));
            Assert.True(Pack.Contains(door) && Pack.Contains(wedge));
            Assert.False(door.HasPart<DoorPart>());
        }

        [Test] public void HousingDoorMovingAClosedDoorKeepsItClosed()
        {
            RevealPanelSite();
            var door = Standing("HingedTimberDoor", "east");
            Assert.True(Act(door, DoorPart.CloseCommand));
            Assert.True(Act(door, HeldFixtureActions.MoveCommand(Zone, door, AX, AY - 1)));
            Assert.True(door.GetPart<DoorPart>().IsClosed);
            Assert.True(Zone.GetCell(AX, AY - 1).BlocksMovement());
            Assert.False(Zone.GetCell(AX + 1, AY).BlocksMovement());
        }

        [Test] public void HousingDoorClosedMoveRollsBackOnLateOccupant()
        {
            RevealPanelSite();
            var door = Standing("HingedTimberDoor", "east");
            Assert.True(Act(door, DoorPart.CloseCommand));
            var old = door.GetPart<DoorPart>();
            Actor.AddPart(new AfterFieldPlacement { OnPlaced = () => Place("SalvagedTimber", AX, AY - 1) });
            Assert.False(Act(door, HeldFixtureActions.MoveCommand(Zone, door, AX, AY - 1)));
            Assert.AreSame(Zone.GetCell(AX + 1, AY), Zone.GetEntityCell(door));
            Assert.AreSame(old, door.GetPart<DoorPart>());
            Assert.True(old.IsClosed);
            Assert.AreEqual("+", door.GetPart<RenderPart>().RenderString);
            Assert.False(Pack.Contains(door));
        }

        [TestCase("TimberWallPanel")] [TestCase("HingedTimberDoor")] [TestCase("CampBox")]
        public void HousingDoorFittingBesideItMustLeaveTheFittedPassage(string blueprint)
        {
            RevealPanelSite();
            var door = Standing("HingedTimberDoor", "east");
            Assert.True(Zone.MoveEntity(Actor, AX + 1, AY + 1));
            var next = Carry(blueprint);
            Assert.False(SetDownRows(next).Any(a => a.Display == "set down northeast"), "Do not block the approach.");
            Assert.False(SetDownRows(next).Any(a => a.Display == "set down northwest"), "Do not block the other approach.");
            Assert.False(door.GetPart<DoorPart>().IsClosed);
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingDoorExactMaterialsAndLateFailure(bool fail)
        {
            RevealPanelSite();
            var wood = Carry("SalvagedTimber");
            wood.GetPart<StackerPart>().StackCount = 2;
            var cord = Carry("KnotflaxCord");
            var row = Actions(wood).Single(a => a.RecipeId == "make_timber_door");
            if (fail) FailAfter();
            Assert.AreEqual(!fail, Act(wood, row.Command));
            Assert.AreEqual(fail, Pack.Contains(wood));
            Assert.AreEqual(fail, Pack.Contains(cord));
            Assert.AreEqual(fail ? 2 : 0, Count("SalvagedTimber"));
            Assert.AreEqual(fail ? 1 : 0, Count("KnotflaxCord"));
            Assert.AreEqual(fail ? 0 : 1, Count("HingedTimberDoor"));
        }

        [Test] public void HousingDoorCraftWithBothIngredientsPaysOnce()
        {
            RevealPanelSite();
            var wood = Carry("SalvagedTimber");
            wood.GetPart<StackerPart>().StackCount = 3;
            wood.GetPart<PreparationRecipePart>().RecipeIds = "shape_haft";
            var cord = Carry("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 2;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic;
            const System.Reflection.BindingFlags typeFlags = hidden | System.Reflection.BindingFlags.Static;
            const System.Reflection.BindingFlags instance = hidden | System.Reflection.BindingFlags.Instance;
            var sheet = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.PackRecipeRequirements", true);
            foreach (var item in new[] { wood, cord })
            {
                var offers = (IEnumerable<InventoryAction>)sheet.GetMethod("ForIngredient", typeFlags)
                    .Invoke(null, new object[] { Factory, Actor, item });
                Assert.True(offers.Any(a => a.RecipeId == "make_timber_door"), item.BlueprintName);
            }
            var row = Actions(wood).Single(a => a.RecipeId == "make_timber_door");
            Assert.AreSame(cord, typeof(InventoryAction).GetProperty("RecipePartner", instance).GetValue(row));
            var cost = sheet.GetMethod("Read", typeFlags).Invoke(null, new object[] { Factory, Actor, row, wood });
            var ingredients = (List<(string Name, int Have, int Need)>)sheet.GetField("Ingredients", instance).GetValue(cost);
            Assert.AreEqual(2, ingredients.Count);
            Assert.AreEqual((3, 2), (ingredients[0].Have, ingredients[0].Need));
            Assert.AreEqual((2, 1), (ingredients[1].Have, ingredients[1].Need));
            Assert.True(Act(wood, row.Command));
            Assert.AreEqual(1, wood.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, cord.GetPart<StackerPart>().StackCount);
            Assert.False(Act(wood, row.Command));
            var door = Pack.Objects.Single(i => i.BlueprintName == "HingedTimberDoor");
            Assert.True(Act(door, SetDownRow(door, "north")));
        }

        [TestCase("missing")] [TestCase("borrowed")] [TestCase("reserved")] [TestCase("burned")]
        public void HousingDoorCannotSubstituteOrSpendProtectedStock(string fault)
        {
            RevealPanelSite();
            var wood = Carry("SalvagedTimber");
            wood.GetPart<StackerPart>().StackCount = 2;
            var cord = Carry("KnotflaxCord");
            var command = Choice(wood, "PrepareRecipe|make_timber_door");
            switch (fault)
            {
                case "missing": Assert.True(Pack.RemoveObject(cord)); Carry("KnotflaxCord"); break;
                case "borrowed": cord.SetTag("Owned"); break;
                case "reserved": wood.AddPart(new LocalPorterReservationPart()); break;
                case "burned":
                    if (!cord.HasPart<ThermalPart>()) cord.AddPart(new ThermalPart());
                    var heat = cord.GetPart<ThermalPart>();
                    heat.Temperature = heat.FlameTemperature;
                    Assert.True(heat.IsAflame);
                    break;
            }
            Assert.False(Act(wood, command));
            Assert.AreEqual(2, wood.GetPart<StackerPart>().StackCount);
            Assert.True(Pack.Objects.Any(i => i.BlueprintName == "KnotflaxCord"));
            Assert.False(Pack.Objects.Any(i => i.BlueprintName == "HingedTimberDoor"));
        }

        // Matched wild surface, same movement and occlusion queries as actual play.
        [Test] public void HousingPanelControlLooseTimberAndExistingSolidFixtureAreDifferent()
        {
            var timber = Place("SalvagedTimber", AX + 1, AY);
            var east = Zone.GetEntityCell(timber);
            Assert.False(east.BlocksMovement());
            Assert.False(east.IsSolid());
            Assert.False(east.IsWall());
            Zone.RemoveEntity(timber);
            var box = Standing("CampBox", "east");
            Assert.True(east.BlocksMovement());
            Assert.False(east.IsWall(), "A storage box is not opaque masonry.");
            Assert.AreEqual(1, PlacementCheck.CountInZone(Zone));
            Assert.True(Act(box, World(box).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.False(east.BlocksMovement());
        }

        [Test] public void HousingPanelControlExistingStoneWallBlocksAllThreeQueries()
        {
            var stone = Place("StoneWall", AX + 1, AY);
            var cell = Zone.GetEntityCell(stone);
            Assert.True(cell.BlocksMovement());
            Assert.True(cell.IsSolid());
            Assert.True(cell.IsWall());
        }

        [Test] public void HousingPanelLooseStandingAndRecoveredAreOneObject()
        {
            Assert.True(Factory.Blueprints.ContainsKey("TimberWallPanel"), "Need a carried, installable wall panel.");
            RevealPanelSite();
            var panel = Carry("TimberWallPanel");
            Assert.False(panel.HasTag("Solid") || panel.HasTag("Wall") || panel.GetPart<PhysicsPart>().Solid);
            var east = Zone.GetCell(AX + 1, AY);
            string command = SetDownRow(panel, "east");
            Assert.True(Act(panel, command));
            Assert.AreSame(east, Zone.GetEntityCell(panel));
            Assert.False(Pack.Contains(panel));
            Assert.True(east.BlocksMovement() && east.IsSolid() && east.IsWall());
            Assert.False(Act(panel, command));
            Assert.True(Act(panel, World(panel).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.True(Pack.Contains(panel));
            Assert.False(east.BlocksMovement() || east.IsSolid() || east.IsWall());
            Assert.False(panel.HasTag("Solid") || panel.HasTag("Wall") || panel.GetPart<PhysicsPart>().Solid);
            Assert.False(Zone.GetReadOnlyEntities().Contains(panel));
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingPanelBesideBenchWorksEitherWayAndStaysUpDuringPackUp(bool benchFirst)
        {
            Assert.True(Factory.Blueprints.ContainsKey("TimberWallPanel"), "Need a carried, installable wall panel.");
            RevealPanelSite();
            var box = Standing("CampBox", "west");
            if (benchFirst) Standing("CampBench", "south");
            var panel = Standing("TimberWallPanel", "southeast");
            if (!benchFirst) Standing("CampBench", "south");
            Assert.AreEqual(2, PlacementCheck.CountInZone(Zone), "Walls must not spend the ordinary fixture allowance.");
            Assert.True(Act(box, World(box).Single(a => a.Name == "PackUpCamp").Command));
            Assert.True(Pack.Contains(box));
            Assert.True(Pack.Objects.Any(e => e.BlueprintName == "CampBench"));
            Assert.True(Zone.GetCell(AX + 1, AY + 1).IsWall());
            Assert.False(Pack.Contains(panel));
        }

        [Test] public void HousingPanelFromOldTimberStopsARealTraceThenMovesIntact()
        {
            RevealPanelSite();
            var wood = Carry("SalvagedTimber");
            wood.GetPart<StackerPart>().StackCount = 3;
            wood.GetPart<PreparationRecipePart>().RecipeIds = "shape_haft";
            var recipe = Actions(wood).Single(a => a.Command == "PrepareRecipe|make_timber_wall");
            int weight = Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.True(Act(wood, recipe.Command));
            Assert.AreEqual(2, wood.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(weight, Pack.GetCarriedWeight());
            var wall = Pack.Objects.Single(e => e.BlueprintName == "TimberWallPanel");
            bool See() => AIHelpers.HasLineOfSight(Zone, AX, AY, AX + 3, AY);
            LineTraceResult Shot() => LineTargeting.TraceFirstImpact(Zone, Actor, AX, AY, 1, 0, 3);
            Assert.True(See());
            Assert.False(Shot().BlockedBySolid);
            Assert.True(Act(wall, SetDownRow(wall, "east")));
            Assert.False(See());
            Assert.True(Shot().BlockedBySolid);
            Assert.AreSame(Zone.GetCell(AX + 1, AY), Shot().ImpactCell);
            Assert.False(World(wall).Any(a => a.Name == "HandOverFixture"));
            var step = HeldFixtureActions.MoveCommand(Zone, wall, AX, AY - 1);
            Assert.True(Act(wall, step));
            Assert.True(See());
            Assert.False(Shot().BlockedBySolid);
            Assert.True(Zone.GetCell(AX, AY - 1).IsWall());
            Assert.True(Act(wall, World(wall).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.AreSame(wall, Pack.Objects.Single(e => e.BlueprintName == "TimberWallPanel"));
        }

        [TestCase("CampBox", false)] [TestCase("CampBox", true)]
        [TestCase("BaseChest", false)] [TestCase("BaseChest", true)]
        public void HousingPanelStorageOnEitherSideOfBuildOrder(string storage, bool wallFirst)
        {
            RevealPanelSite();
            if (wallFirst) Standing("TimberWallPanel", "north");
            Standing(storage, "northeast");
            if (!wallFirst) Standing("TimberWallPanel", "north");
            Assert.True(Zone.GetCell(AX, AY - 1).IsWall());
            Assert.AreEqual(1, PlacementCheck.CountInZone(Zone));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingPanelLastServiceSideStaysOpenAfterHandover(bool handOver)
        {
            RevealPanelSite();
            var box = Standing("CampBox", "east");
            if (handOver) Assert.True(Act(box, World(box).Single(a => a.Name == "HandOverFixture").Command));
            Place("StoneWall", AX + 1, AY - 1);
            Place("StoneWall", AX + 1, AY + 1);
            Place("StoneWall", AX + 2, AY);
            var wall = Carry("TimberWallPanel");
            Assert.True(Zone.MoveEntity(Actor, AX - 1, AY));
            var spec = PackableFixtureRegistry.Get(CampKinds.Wall).Spec;
            var result = PlacementCheck.Evaluate(manager, Zone, AX, AY, spec, wall);
            Assert.That(result.Reasons, Does.Contain(PlacementCheck.Passage));
            Assert.True(Pack.Contains(wall));
        }

        [TestCase("exit")] [TestCase("pickup")] [TestCase("hidden")]
        [TestCase("occupant")] [TestCase("crop")] [TestCase("full")]
        public void HousingPanelRechecksBeforeSpending(string obstruction)
        {
            RevealPanelSite();
            var wall = Carry("TimberWallPanel");
            var east = Zone.GetCell(AX + 1, AY);
            if (obstruction == "pickup") Standing("CampBox", "northeast");
            string command = SetDownRow(wall, "east");
            switch (obstruction)
            {
                case "exit":
                    for (int dy = -9; dy <= 9; dy++) if (dy != 0) Place("StoneWall", AX + 1, AY + dy);
                    break;
                case "pickup":
                    Held().Single().AddPart(new LocalPorterReservationPart());
                    break;
                case "hidden": east.IsVisible = false; break;
                case "occupant": Place("SalvagedTimber", AX + 1, AY); break;
                case "crop": Place("Grass", AX + 1, AY).AddPart(new CropPart()); break;
                case "full":
                    Assert.True(Act(wall, command));
                    Pack.MaxWeight = Pack.GetCarriedWeight();
                    Assert.False(Act(wall, World(wall).Single(a => a.Name == "TakeUpFixture").Command));
                    Assert.True(east.IsWall());
                    Assert.False(Pack.Contains(wall));
                    return;
            }
            Assert.False(Act(wall, command));
            Assert.True(Pack.Contains(wall));
            Assert.False(east.IsWall());
            Assert.False(wall.HasTag("Solid"));
        }

        [TestCase(false)] [TestCase(true)]
        public void HousingPanelCannotScoutTheOnlyDetour(bool beyondSight)
        {
            RevealPanelSite();
            var wall = Carry("TimberWallPanel");
            for (int dy = -9; dy <= 9; dy++)
                if (dy != 0 && dy != 3) Place("StoneWall", AX + 1, AY + dy);
            var gap = Zone.GetCell(AX + 1, AY + 3);
            bool Offered() => SetDownRows(wall).Any(row => row.Display == "set down east");
            Assert.True(Offered());
            gap.IsVisible = !beyondSight;
            bool before = Offered();
            var trap = Place("SpringTrapLaid", gap.X, gap.Y);
            Assert.True(trap.HasPart<TriggerOnStepPart>());
            trap.GetPart<RenderPart>().Visible = false;
            Assert.AreEqual(before, Offered(), "The menu must not reveal a hidden trigger on the detour.");
            Assert.AreEqual(!beyondSight, before, "Do not depend on unseen ground for an exit.");
            gap.IsVisible = true;
            trap.GetPart<RenderPart>().Visible = true;
            Assert.False(Offered(), "Visible danger cannot be the only way around.");
        }

        [Test] public void HousingPanelAllowanceDoesNotSpendOrRaiseTheCampLimit()
        {
            RevealPanelSite();
            for (int i = 0; i < PlacementCheck.ZoneCap; i++)
            {
                var ordinary = Place("CampBox", 1 + i, 3);
                ordinary.AddPart(new InstallationMarkerPart { Origin = "Player", InstallationId = "player:" + ordinary.ID });
            }
            Assert.AreEqual(8, PlacementCheck.CountInZone(Zone));
            var wall = Standing("TimberWallPanel", "north");
            Assert.AreEqual(8, PlacementCheck.CountInZone(Zone));
            Assert.IsEmpty(SetDownRows(Carry("CampBench")));
            for (int i = 1; i < PlacementCheck.PanelZoneCap; i++)
            {
                var other = Place("TimberWallPanel", i, 5);
                other.AddPart(new InstallationMarkerPart { Origin = "Player", InstallationId = "player:" + other.ID });
            }
            Assert.IsEmpty(SetDownRows(Carry("TimberWallPanel")));
            Assert.True(Act(wall, HeldFixtureActions.MoveCommand(Zone, wall, AX + 1, AY)));
            Assert.AreEqual(8, PlacementCheck.CountInZone(Zone));
        }

        [Test] public void HousingPanelManagementOffersOnlyActionsItCanPerform()
        {
            RevealPanelSite();
            var wall = Standing("TimberWallPanel", "north");
            var bench = Standing("CampBench", "south");
            string Hint(Entity item) => WorldMenuLayout.Target(item, Zone.GetEntityCell(item), Actor)
                .Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == WorldMenuLayout.ManageFitting).Hint;
            Assert.AreEqual("Take it up or move it.", Hint(wall));
            StringAssert.Contains("hand it over", Hint(bench));
        }

        [Test] public void HousingPanelDoesNotJoinAutomaticCampSetup()
        {
            RevealPanelSite();
            var panel = Carry("TimberWallPanel");
            var box = Carry("CampBox");
            Assert.False(Actions(box).Any(a => a.Name == "MakeCamp"));
            Carry("CampBench");
            Assert.False(Actions(panel).Any(a => a.Name == "MakeCamp"));
            Assert.True(Act(box, Actions(box).Single(a => a.Name == "MakeCamp").Command));
            Assert.True(Pack.Contains(panel));
            Assert.False(panel.HasTag("Wall"));
        }

        void RevealPanelSite()
        {
            foreach (var c in Zone.Cells) c.IsVisible = c.Explored = true;
        }

        // ── placement hints ──

        [Test] public void AStillSaysWhenACellIsByYourHearthOrYourFire()
        {
            var hearth = Standing("CampHearth", "east"); var still = Carry("CampStill"); var cold = SetDownRows(still); Assert.True(cold.Length > 0);
            Assert.True(cold.All(r => r.Display.Contains("(by your hearth)")), string.Join(" / ", cold.Select(r => r.Display)));
            Light(hearth); var lit = SetDownRows(still); Assert.True(lit.All(r => r.Display.Contains("(by your fire)")), string.Join(" / ", lit.Select(r => r.Display)));
        }

        [Test] public void AHearthSaysWhenACellIsByYourStill_AndNothingElseGainsAHint_Counters()
        {
            Standing("CampStill", "west"); var hearth = Carry("CampHearth"); Assert.True(SetDownRows(hearth).All(r => r.Display.Contains("(by your still)")));
            var box = Carry("CampBox"); Assert.True(SetDownRows(box).All(r => !r.Display.Contains("(by")), "a box has no hint");
        }

        [Test] public void NoHintWhenNothingOfYoursIsNear_Counter()
        {
            var still = Carry("CampStill"); Assert.True(SetDownRows(still).All(r => !r.Display.Contains("(by")));
        }

        // ── make camp ──

        [Test] public void MakeCampSetsDownEveryCarriedKitInOneActionInALayoutThatSatisfiesTheRules()
        {
            var hearth = Carry("CampHearth"); var still = Carry("CampStill"); var bench = Carry("CampBench"); var box = Carry("CampBox");
            var row = Actions(hearth).Single(a => a.Name == "MakeCamp"); StringAssert.Contains("4 kits", row.Display); Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(hearth, row.Command), string.Join("|", MessageLog.GetRecent(6)));
            Assert.AreEqual(4, Held().Count); Assert.False(Pack.Objects.Any(o => o.HasPart<PackableFixturePart>()), "everything is out of the pack");
            Assert.LessOrEqual(Dist(Zone, still, hearth), LiquidSettlingPart.FireReach, "the still is within reach of the hearth's fire");
            Assert.GreaterOrEqual(Dist(Zone, box, hearth), 2, "the wooden box is not beside the fire");
            Assert.True(AlchemyStillPart.IsNearStill(Actor, Zone)); Assert.NotNull(still.GetPart<InstallationMarkerPart>());
        }

        [Test] public void MakeCampIsOfferedOnEveryCarriedKitsMenuOnlyWithTwoOrMoreKits()
        {
            var hearth = Carry("CampHearth"); Assert.False(Actions(hearth).Any(a => a.Name == "MakeCamp"), "one kit: just set it down"); var box = Carry("CampBox");
            Assert.True(Actions(hearth).Any(a => a.Name == "MakeCamp")); Assert.True(Actions(box).Any(a => a.Name == "MakeCamp"));
            var plain = Factory.CreateEntity("Torch"); Assert.True(Pack.AddObject(plain)); Assert.False(Actions(plain).Any(a => a.Name == "MakeCamp"), "only kits offer it");
        }

        [Test] public void MakeCampGivesEverythingBackWhenAnOuterStepFails()
        {
            var hearth = Carry("CampHearth"); Carry("CampStill"); string command = Actions(hearth).Single(a => a.Name == "MakeCamp").Command; FailAfter();
            Assert.False(Act(hearth, command)); Assert.AreEqual(0, Held().Count); Assert.True(Pack.Objects.Count(o => o.HasPart<PackableFixturePart>()) == 2);
        }

        [Test] public void AForgedMakeCampCommandIsRefused_Counter()
        {
            var hearth = Carry("CampHearth"); Carry("CampStill"); string good = Actions(hearth).Single(a => a.Name == "MakeCamp").Command; string[] f = good.Split('|');
            foreach (var bad in new[] { "MakeCamp|", "MakeCamp|x|1|2|" + hearth.ID, string.Join("|", f.Take(4).Concat(new[] { "nope" })), f[0] + "|" + f[1] + "|99|99|" + f[4] }) Assert.False(Act(hearth, bad), bad);
            Assert.AreEqual(0, Held().Count);
        }

        [Test] public void TheKitVerbsSayWhatTheyDoInSmallText()
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north"); var rows = World(box);
            StringAssert.Contains("every kit of yours", rows.Single(a => a.Name == "PackUpCamp").Hint);
            StringAssert.Contains("goes out", World(hearth).Single(a => a.Name == "MoveFixture").Hint);
            var still = Carry("CampStill"); Carry("CampBench"); StringAssert.Contains("stay packed", Actions(still).Single(a => a.Name == "MakeCamp").Hint);
            Assert.IsEmpty(Actions(still).First(a => a.Name == "SetDownFixture").Hint, "a plain set-down needs no explanation");
        }

        // ── pack up camp ──

        [Test] public void PackUpCampTakesUpEverythingOfYoursWithinReachInOneActionAndPutsTheFireOut()
        {
            var hearth = Standing("CampHearth", "east"); var still = Standing("CampStill", "west"); var box = Standing("CampBox", "north"); Light(hearth);
            var row = World(box).Single(a => a.Name == "PackUpCamp"); StringAssert.Contains("3 things", row.Display); Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(box, row.Command), string.Join("|", MessageLog.GetRecent(6))); Assert.AreEqual(0, Held().Count); Assert.True(Pack.Objects.Contains(hearth) && Pack.Objects.Contains(still) && Pack.Objects.Contains(box));
            Assert.AreEqual(hearth.GetPart<ThermalPart>().AmbientTemperature, hearth.GetPart<ThermalPart>().Temperature, 0.001f, "taking a burning hearth up puts it out"); Assert.AreEqual(10f, hearth.GetPart<FuelPart>().FuelMass, 0.001f);
        }

        [Test]
        public void PackUpCampCountsOwnedFittingsAndLeavesAHandedOverKitNearby()
        {
            var bench = Standing("CampBench", "east");
            var box = Standing("CampBox", "north");
            var still = Standing("CampStill", "west");
            var stillCell = Zone.GetEntityCell(still);
            Assert.True(Act(still, Choice(still, "HandOver|")));

            var row = World(box).Single(candidate => candidate.Name == "PackUpCamp");
            Assert.That(row.Display, Is.EqualTo("pack up camp (2 things)"));
            Assert.True(Act(box, row.Command));

            CollectionAssert.Contains(Pack.Objects, bench);
            CollectionAssert.Contains(Pack.Objects, box);
            CollectionAssert.DoesNotContain(Pack.Objects, still);
            Assert.AreSame(stillCell, Zone.GetEntityCell(still));
            Assert.False(HeldFixtureActions.IsPlayerHeld(still));
        }

        [Test] public void PackUpCampLeavesWhatIsOutOfReachAndIsNotOfferedForASingleKit_Counters()
        {
            var box = Standing("CampBox", "north"); Assert.False(World(box).Any(a => a.Name == "PackUpCamp"), "one thing: just take it up");
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX + 14, AY)); var far = Standing("CampBox", "east");
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX, AY)); Standing("CampStill", "west");
            var row = World(box).Single(a => a.Name == "PackUpCamp"); StringAssert.Contains("2 things", row.Display); Assert.True(Act(box, row.Command)); Assert.AreEqual(1, Held().Count); Assert.True(Held().Contains(far));
        }

        [Test] public void PackUpCampRefusesTheWholeThingWhenYouCannotCarryItAll_NothingIsTaken()
        {
            var box = Standing("CampBox", "north"); Standing("CampHearth", "east"); string command = World(box).Single(a => a.Name == "PackUpCamp").Command;
            Pack.MaxWeight = Pack.GetCarriedWeight() + 14; Assert.False(Act(box, command)); Assert.AreEqual(2, Held().Count, "the camp stands as it was"); Assert.True(MessageLog.GetRecent(4).Any(m => m.Contains("carry")));
        }

        [Test] public void PackUpCampGivesEverythingBackWhenAnOuterStepFails()
        {
            var box = Standing("CampBox", "north"); Standing("CampHearth", "east"); string command = World(box).Single(a => a.Name == "PackUpCamp").Command; FailAfter();
            Assert.False(Act(box, command)); Assert.AreEqual(2, Held().Count); Assert.False(Pack.Objects.Any(o => o.HasPart<PackableFixturePart>()));
        }

        // ── move: one row, a cell picker, and a check that the colours tell the truth ──

        string MoveTo(Entity fixture, int dx, int dy) { var at = Zone.GetEntityCell(fixture); return HeldFixtureActions.MoveCommand(wild, fixture, at.X + dx, at.Y + dy); }
        bool Fits(Entity fixture, int x, int y) => HeldFixtureActions.CanMoveTo(Actor, fixture, wild, x, y, out _);
        string Why(Entity fixture, int x, int y) { HeldFixtureActions.CanMoveTo(Actor, fixture, wild, x, y, out string code); return code; }

        private static readonly string[] CampBlueprints =
        {
            "BaseChest", "CampBox", "CampHearth", "CampBench", "CampTrough", "CampFishTrap",
            "WovenFishTrap", "CampSettlingTray", "CampAwning", "CampBedroll", "CampGuard", "CampPumpIntake", "CampStill"
        };

        private static readonly string[] MovableBlueprints =
            CampBlueprints.Concat(new[] { "TimberWallPanel", "HingedTimberDoor" }).ToArray();

        [Test]
        public void EveryCarriedFixtureHasAMoveTest()
        {
            var registered = PackableFixtureRegistry.All.Where(definition => definition.Class == PackableFixtureDefinition.Carried)
                .Select(definition => definition.Blueprint).ToArray();
            CollectionAssert.AreEquivalent(registered, MovableBlueprints);
        }

        void PrepareKitGround(string blueprint)
        {
            if (blueprint is "TimberWallPanel" or "HingedTimberDoor") RevealPanelSite();
            if (blueprint is "CampFishTrap" or "WovenFishTrap")
            {
                for (int x = AX + 2; x <= AX + 4; x++)
                    for (int y = AY - 1; y <= AY + 2; y++)
                        Place("SprayPool", x, y);
            }
            if (blueprint == "CampPumpIntake")
            {
                for (int x = AX; x <= AX + 2; x++)
                    for (int y = AY - 1; y <= AY + 2; y++)
                        Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
                Place("MirePool", AX + 2, AY);
                Place("MirePool", AX + 2, AY + 1);
            }


        }

        void SeeCampGround()
        {
            for (int x = AX - 4; x <= AX + 4; x++)
                for (int y = AY - 4; y <= AY + 4; y++)
                    Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = true;
        }

        [TestCaseSource(nameof(MovableBlueprints))]
        public void EveryKitLeavesAnExistingFireOrDeviceAccessible(string blueprint)
        {
            SeeCampGround();
            PrepareKitGround(blueprint);
            var kit = Carry(blueprint);
            var command = SetDownRow(kit, "east");
            foreach (string name in new[] { "FieldCampfire", "Campfire", "HushStripLaid", "KnotflaxSnare", "SpringTrapLaid" })
            {
                var other = Place(name, AX + 1, AY);
                Assert.False(SetDownRows(kit).Any(r => r.Command == command), name);
                Assert.False(CellMenu(AX + 1, AY).Any(r => r.Command == command && !r.IsDisabled), name);
                Assert.False(Act(kit, command), name);
                Assert.Contains(kit, Pack.Objects);
                Assert.AreSame(Zone.GetCell(AX + 1, AY), Zone.GetEntityCell(other));
                Zone.RemoveEntity(other);
            }
            Assert.True(Act(kit, SetDownRow(kit, "east")));
        }

        [TestCaseSource(nameof(MovableBlueprints))]
        public void ANewFireAfterSetDownLeavesTheOriginalKitPacked(string blueprint)
            => AssertLateOccupantKeepsKitPacked(blueprint, "FieldCampfire");

        [TestCaseSource(nameof(MovableBlueprints))]
        public void ANewCropAfterSetDownLeavesTheOriginalKitPacked(string blueprint)
            => AssertLateOccupantKeepsKitPacked(blueprint, "CandyCarrotCrop");

        void AssertLateOccupantKeepsKitPacked(string blueprint, string occupant)
        {
            SeeCampGround();
            PrepareKitGround(blueprint);
            var kit = Carry(blueprint);
            var command = SetDownRow(kit, "east");
            Entity incoming = null;
            Actor.AddPart(new AfterFieldPlacement { OnPlaced = () => incoming = Place(occupant, AX + 1, AY) });
            Assert.False(Act(kit, command));
            Assert.NotNull(incoming);
            Assert.AreSame(Zone.GetCell(AX + 1, AY), Zone.GetEntityCell(incoming));
            Assert.AreEqual(1, Pack.Objects.Count(e => e == kit));
            Assert.Null(Zone.GetEntityCell(kit));
            Assert.False(InstallationMarkerPart.Retains(kit));
        }

        [Test] public void ATrayWorksBesideTheSourceAndCannotMoveOverAnUnlitFire()
        {
            SeeCampGround();
            var fire = Place("FieldCampfire", AX + 1, AY);
            Place("SteamVent", AX + 2, AY - 1);
            var tray = Standing("CampSettlingTray", "northeast");
            Assert.False(Fits(tray, AX + 1, AY));
            Assert.False(Act(tray, MoveTo(tray, 0, 1)));
            Assert.AreSame(Zone.GetCell(AX + 1, AY - 1), Zone.GetEntityCell(tray));
            Assert.AreSame(Zone.GetCell(AX + 1, AY), Zone.GetEntityCell(fire));
        }

        [TestCaseSource(nameof(CampBlueprints))]
        public void CampPreviewCountsSpotsInsteadOfPromisingEveryKit(string blueprint)
        {
            SeeCampGround();
            PrepareKitGround(blueprint);
            if (blueprint == "CampSettlingTray") Place("AshBed", AX + 3, AY);
            var kit = Carry(blueprint); var other = Carry(blueprint);
            int spots = SetDownRows(kit).Count(a => !a.Display.Contains("no visible source"));
            Assert.Greater(spots, 0, blueprint);
            var row = Actions(kit).Single(a => a.Name == "MakeCamp");
            StringAssert.Contains(spots + " ", row.Hint);
            StringAssert.Contains("spot", row.Hint);
            StringAssert.Contains("stay packed", row.Hint);
            Assert.AreEqual(row.Hint, CellMenu(AX, AY).Single(a => a.Name == "MakeCamp").Hint);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(Act(kit, row.Command), blueprint);
            Assert.AreEqual(2, Held().Count + Pack.Objects.Count(o => o == kit || o == other));
        }

        [Test] public void CampPreviewExplainsWhyTwoTraysNeedASourceButManualPlacementStillWorks()
        {
            SeeCampGround();
            var a = Carry("CampSettlingTray"); var b = Carry("CampSettlingTray");
            var row = CellMenu(AX, AY).Single(x => x.Name == "MakeCamp");
            Assert.True(row.IsDisabled);
            StringAssert.Contains("source", row.DisabledReason);
            StringAssert.Contains("Set down", row.DisabledReason);
            Assert.AreEqual(row.DisabledReason, Actions(b).Single(x => x.Name == "MakeCamp").DisabledReason);
            Assert.False(ChooseRow(row, AX, AY));
            Assert.True(Act(a, SetDownRow(a, "north")));
            Assert.Contains(b, Pack.Objects);
        }

        [Test] public void CampPreviewDoesNotRevealHiddenSourcesOrForceASecondKitOntoBadGround()
        {
            SeeCampGround();
            var a = Carry("CampSettlingTray"); var b = Carry("CampSettlingTray");
            var edge = Zone.GetCell(AX + 3, AY);
            edge.IsVisible = false;
            string Preview() => Actions(a).Single(row => row.Name == "MakeCamp").Hint;
            var before = Preview();
            var manual = SetDownRows(a).Select(r => r.Display).ToArray();
            Place("AcidPool", AX + 3, AY);
            Assert.AreEqual(before, Preview());
            CollectionAssert.AreEqual(manual, SetDownRows(a).Select(r => r.Display).ToArray());
            edge.IsVisible = true;
            // Loose timber occupies each end without heating the middle site like a lit torch.
            Place("SalvagedTimber", AX + 1, AY + 1);
            Place("SalvagedTimber", AX + 1, AY - 1);
            Assert.AreEqual(1, SetDownRows(a).Count(r => r.Display.Contains("(near a source of ")));
            var row = CellMenu(AX, AY).Single(x => x.Name == "MakeCamp");
            StringAssert.Contains("1 spot", row.Hint);
            Assert.True(ChooseRow(row, AX, AY));
            Assert.AreEqual(1, Held().Count);
            Assert.AreEqual(1, new[] {a,b}.Count(Pack.Contains));
            StringAssert.Contains("settling tray", MessageLog.GetRecent(1).Single());
        }

        [TestCase("SteamVent")] [TestCase("AshBed")] [TestCase("FrostVent")] [TestCase("IceSheet")]
        [TestCase("AcidPool")] [TestCase("MirePool")] [TestCase("BrinePool")]
        public void CampPreviewCannotUseAHiddenSourceOnASightedTile(string blueprint)
        {
            SeeCampGround();
            var a = Carry("CampSettlingTray"); var b = Carry("CampSettlingTray");
            var source = Place(blueprint, AX + 3, AY);
            var row = Actions(a).Single(x => x.Name == "MakeCamp");
            Assert.False(row.IsDisabled);
            source.GetPart<RenderPart>().Visible = false;
            Assert.True(Actions(a).Single(x => x.Name == "MakeCamp").IsDisabled);
            Assert.True(CellMenu(AX, AY).Single(x => x.Name == "MakeCamp").IsDisabled);
            Assert.False(SetDownRows(a).Any(r => r.Display.Contains("near a source of ")));
            Assert.False(Act(a, row.Command), "Even a command from before it disappeared must leave both packed");
            Assert.Contains(a, Pack.Objects); Assert.Contains(b, Pack.Objects);
        }

        [Test] public void CampPreviewNamesOnlyTheVisibleSourceWithoutPromisingTheCatch()
        {
            SeeCampGround();
            var a = Carry("CampSettlingTray"); Carry("CampSettlingTray");
            var hidden = Place("AcidPool", AX + 3, AY - 1);
            hidden.GetPart<RenderPart>().Visible = false;
            Place("FrostVent", AX + 3, AY);
            string East() => SetDownRows(a).Single(r => r.Display.StartsWith("set down east ")).Display;
            Assert.AreEqual("set down east (near a source of cold)", East());
            Zone.RemoveEntity(hidden);
            Assert.AreEqual("set down east (near a source of cold)", East());
        }

        [Test] public void CampPreviewKeepsTheTrayPackedWhenTheOnlySourceLeaves()
        {
            SeeCampGround();
            var a = Carry("CampSettlingTray"); var b = Carry("CampSettlingTray");
            var source = Place("AcidPool", AX + 3, AY);
            var row = Actions(a).Single(x => x.Name == "MakeCamp");
            Assert.False(row.IsDisabled);
            Zone.RemoveEntity(source);
            Assert.False(Act(a, row.Command));
            Assert.Contains(a, Pack.Objects); Assert.Contains(b, Pack.Objects);
            StringAssert.Contains("source", MessageLog.GetRecent(1).Single());
        }

        [TestCaseSource(nameof(MovableBlueprints))]
        public void MovingAndPackingKeepTheExactKitAndItsStoredState(string blueprint)
        {
            PrepareKitGround(blueprint);
            var fixture = Standing(blueprint, "east");
            var kit = fixture.GetPart<PackableFixturePart>();
            kit.CampName = "Pond camp";
            var container = fixture.GetPart<ContainerPart>();
            var stock = container == null ? null : Factory.CreateEntity("SalvagedTimber");
            if (stock != null) Assert.True(container.AddItem(stock));
            var fish = fixture.GetPart<FishTrapPart>();
            if (fish != null) fish.Held = 2;
            var id = fixture.ID;

            Assert.True(Fits(fixture, AX + 1, AY + 1), Why(fixture, AX + 1, AY + 1));
            Assert.True(Act(fixture, MoveTo(fixture, 0, 1)), string.Join(" | ", MessageLog.GetRecent(4)));

            Assert.That(Zone.GetEntityPosition(fixture), Is.EqualTo((AX + 1, AY + 1)));
            Assert.AreSame(fixture, Zone.GetReadOnlyEntities().Single(owner => owner.ID == id));
            Assert.True(HeldFixtureActions.IsPlayerHeld(fixture));
            CollectionAssert.DoesNotContain(Pack.Objects, fixture);
            Assert.AreSame(kit, fixture.GetPart<PackableFixturePart>());
            Assert.That(kit.CampName, Is.EqualTo("Pond camp"));
            if (stock != null)
            {
                Assert.AreSame(stock, fixture.GetPart<ContainerPart>().Contents.Single());
                Assert.AreSame(fixture, stock.GetPart<PhysicsPart>().InInventory);
            }
            if (fish != null) Assert.That(fixture.GetPart<FishTrapPart>().Held, Is.EqualTo(2));

            var bench = Standing("CampBench", "west");
            if (blueprint is "TimberWallPanel" or "HingedTimberDoor")
            {
                Assert.False(World(bench).Any(row => row.Name == "PackUpCamp"));
                Assert.True(Act(bench, World(bench).Single(a => a.Name == "TakeUpFixture").Command));
                Assert.False(Pack.Contains(fixture));
                Assert.AreEqual(blueprint == "TimberWallPanel", Zone.GetCell(AX + 1, AY + 1).IsWall());
                Assert.True(Act(fixture, World(fixture).Single(a => a.Name == "TakeUpFixture").Command));
            }
            else
            {
                var packUp = World(bench).Single(row => row.Name == "PackUpCamp");
                Assert.True(Act(bench, packUp.Command), string.Join(" | ", MessageLog.GetRecent(4)));
            }
            CollectionAssert.Contains(Pack.Objects, fixture);
            CollectionAssert.Contains(Pack.Objects, bench);
            Assert.IsNull(Zone.GetEntityCell(fixture));
            Assert.IsNull(Zone.GetEntityCell(bench));
            if (stock != null)
            {
                Assert.AreSame(stock, fixture.GetPart<ContainerPart>().Contents.Single());
                Assert.AreSame(fixture, stock.GetPart<PhysicsPart>().InInventory);
            }
            if (fish != null) Assert.That(fixture.GetPart<FishTrapPart>().Held, Is.EqualTo(2));
        }

        [Test] public void AStandingKitOffersOneMoveRowThatOpensThePicker_NotARowPerDirection()
        {
            var hearth = Standing("CampHearth", "east"); var rows = World(hearth).Where(a => a.Name == "MoveFixture").ToArray();
            Assert.AreEqual(1, rows.Length); Assert.AreEqual("move", rows[0].Display); StringAssert.StartsWith(HeldFixtureActions.PickMovePrefix, rows[0].Command); StringAssert.Contains("Green", rows[0].Hint); StringAssert.Contains("Red", rows[0].Hint);
            Assert.False(HeldFixtureActions.IsCommand(rows[0].Command), "the row is for the picker; only the chosen cell becomes a command the kit runs");
        }

        [Test] public void MovingToAnyCellWithinReachKeepsTheKitsIdAndFuel_DiagonalsAndTwoCellsIncluded()
        {
            var hearth = Standing("CampHearth", "east"); hearth.GetPart<FuelPart>().FuelMass = 12; string id = hearth.ID; var at = Zone.GetEntityCell(hearth);
            int tx = AX + 2, ty = AY - 2; Assert.True(Fits(hearth, tx, ty), "a diagonal two cells from the player");
            Assert.True(Act(hearth, HeldFixtureActions.MoveCommand(wild, hearth, tx, ty)), string.Join("|", MessageLog.GetRecent(4))); var now = Zone.GetEntityCell(hearth);
            Assert.AreEqual(tx, now.X); Assert.AreEqual(ty, now.Y); Assert.AreEqual(id, hearth.ID); Assert.True(HeldFixtureActions.IsPlayerHeld(hearth)); Assert.AreEqual(12f, hearth.GetPart<FuelPart>().FuelMass, 0.001f);
            Assert.False(Pack.Objects.Contains(hearth)); Assert.AreEqual(1, Held().Count);
        }

        [Test] public void TheColoursTellTheTruth_EveryRedCellIsRefusedWithNoChange_AndTheFirstGreenCellEachRoundMoves()
        {
            var hearth = Standing("CampHearth", "east"); Standing("CampStill", "northeast");
            for (int round = 0; round < 4; round++)
            {
                var at = Zone.GetEntityCell(hearth); int greens = 0, reds = 0; (int x, int y)? firstGreen = null;
                for (int x = AX - 4; x <= AX + 4; x++) for (int y = AY - 4; y <= AY + 4; y++)
                {
                    if (Fits(hearth, x, y)) { greens++; if (firstGreen == null && Math.Abs(x - AX) <= 1 && Math.Abs(y - AY) <= 1) firstGreen = (x, y); continue; }   // stay within reach so the next round can lift it again
                    reds++; var before = Zone.GetEntityCell(hearth); Assert.False(Act(hearth, HeldFixtureActions.MoveCommand(wild, hearth, x, y)), "red cell " + x + "," + y + " (" + Why(hearth, x, y) + ") must be refused");
                    Assert.AreSame(before, Zone.GetEntityCell(hearth)); Assert.AreEqual(2, Held().Count, "a refused move changes nothing"); Assert.True(HeldFixtureActions.IsPlayerHeld(hearth));
                }
                Assert.Greater(greens, 0, "round " + round); Assert.Greater(reds, 0, "round " + round);
                Assert.NotNull(firstGreen, "a green cell beside the player"); Assert.True(Act(hearth, HeldFixtureActions.MoveCommand(wild, hearth, firstGreen.Value.x, firstGreen.Value.y)), "green cell " + firstGreen); Assert.AreEqual(2, Held().Count);
            }
        }

        [Test] public void EachRedCellHasTheRightReason()
        {
            var hearth = Standing("CampHearth", "east"); var still = Standing("CampStill", "northeast"); var sc = Zone.GetEntityCell(still);
            Assert.AreEqual("same-cell", Why(hearth, AX + 1, AY)); Assert.AreEqual("out-of-reach", Why(hearth, AX + 3, AY)); Assert.AreEqual("out-of-reach", Why(hearth, AX - 3, AY - 3));
            Assert.False(Fits(hearth, sc.X, sc.Y), "another kit's cell"); Assert.False(Fits(hearth, AX, AY), "your own cell"); Assert.False(Fits(hearth, -1, 5), "off the map"); Assert.AreEqual("out-of-reach", Why(hearth, -1, 5));
            Pack.MaxWeight = Pack.GetCarriedWeight() + InventoryPart.GetItemWeight(hearth) - 1; Assert.AreEqual("overweight-load", Why(hearth, AX + 1, AY + 1), "a kit you could not lift cannot be moved");
            var row = World(hearth).Single(a => a.Name == "MoveFixture"); Assert.True(row.IsDisabled); StringAssert.Contains("cannot carry", row.DisabledReason);
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX + 6, AY + 6)); Assert.AreEqual("stale-selection", Why(hearth, AX + 6, AY + 7), "not beside the kit");
        }

        [Test] public void ASolidKitCanMoveEvenThoughItsOwnOldCellWasBesideTheNewOne()
        {
            var box = Standing("CampBox", "east"); var at = Zone.GetEntityCell(box); Assert.True(Fits(box, at.X, at.Y - 1), "the box's own old cell does not count against it");
            Assert.True(Act(box, MoveTo(box, 0, -1))); Assert.AreEqual(at.Y - 1, Zone.GetEntityCell(box).Y); Assert.True(box.GetPart<PhysicsPart>().Solid);
        }

        [TestCase(InstallEvents.BeforeInstall)]
        [TestCase("AfterInventoryAction")]
        public void ANewDestinationBlockerLeavesTheFilledBoxOnItsOriginalTile(string eventName)
        {
            var box = Standing("CampBox", "east");
            var origin = Zone.GetEntityCell(box);
            var destination = Zone.GetCell(origin.X, origin.Y - 1);
            var contents = box.GetPart<ContainerPart>();
            var timber = Factory.CreateEntity("SalvagedTimber");
            timber.GetPart<StackerPart>().StackCount = 2;
            Assert.True(contents.AddItem(timber));
            Assert.True(Fits(box, destination.X, destination.Y));
            var wall = Factory.CreateEntity("StoneWall");
            var observer = eventName == InstallEvents.BeforeInstall ? box : Actor;
            observer.AddPart(new BlockPlacement { EventName = eventName, Change = () => Assert.True(Zone.AddEntity(wall, destination.X, destination.Y)) });
            int tick = Clock.TickCount;

            bool moved = Act(box, MoveTo(box, 0, -1));

            Assert.AreSame(destination, Zone.GetEntityCell(wall));
            Assert.False(moved);
            Assert.AreSame(origin, Zone.GetEntityCell(box));
            Assert.True(HeldFixtureActions.IsPlayerHeld(box));
            Assert.That(contents.Contents.Single(), Is.SameAs(timber));
            Assert.That(timber.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.AreSame(box, timber.GetPart<PhysicsPart>().InInventory);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
        }

        private sealed class BlockPlacement : Part
        {
            public string EventName;
            public Action Change;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == EventName) Change();
                return true;
            }
        }

        [Test]
        public void AnIndependentActorMoveInterruptsPlacementWithoutRewindingTheActor()
        {
            var box = Standing("CampBox", "east");
            var original = Zone.GetEntityCell(box);
            Actor.AddPart(new BlockPlacement { EventName = "AfterInventoryAction", Change = () =>
                Assert.True(Zone.MoveEntity(Actor, AX - 1, AY)) });

            Assert.False(Act(box, MoveTo(box, 0, 1)));

            Assert.That(Zone.GetEntityPosition(Actor), Is.EqualTo((AX - 1, AY)));
            Assert.AreSame(original, Zone.GetEntityCell(box));
            Assert.True(HeldFixtureActions.IsPlayerHeld(box));
            CollectionAssert.DoesNotContain(Pack.Objects, box);
        }

        [Test]
        public void ARelocatedKitRetainsItsNewCellWithoutAnnouncingTheObsoletePlacement()
        {
            var box = Standing("CampBox", "east");
            var stock = Factory.CreateEntity("SalvagedTimber");
            Assert.True(box.GetPart<ContainerPart>().AddItem(stock));
            Actor.AddPart(new BlockPlacement { EventName = "AfterInventoryAction", Change = () =>
                Assert.True(Zone.MoveEntity(box, AX + 4, AY)) });
            MessageLog.Clear();

            Assert.True(Act(box, MoveTo(box, 0, 1)));

            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((AX + 4, AY)));
            Assert.AreSame(stock, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(box, stock.GetPart<PhysicsPart>().InInventory);
            Assert.That(MessageLog.GetRecent(8), Has.None.Contains("You set"));
        }

        [Test] public void NoMoveToAnOccupiedCellTheActorsCellOrBeyondReach_AndNoRowForAKitYouHaveHandedOver_Counters()
        {
            var hearth = Standing("CampHearth", "east"); var still = Standing("CampStill", "northeast"); var sc = Zone.GetEntityCell(still);
            Assert.False(Fits(hearth, sc.X, sc.Y)); Assert.False(Act(hearth, HeldFixtureActions.MoveCommand(wild, hearth, sc.X, sc.Y)), "the still stands there"); Assert.False(Act(hearth, HeldFixtureActions.MoveCommand(wild, hearth, AX, AY)), "that is you");
            Assert.False(Act(hearth, HeldFixtureActions.MoveCommand(wild, hearth, AX + 3, AY)), "three cells away");
            Assert.True(Act(hearth, "HandOver|" + Uri.EscapeDataString(wildId) + "|" + hearth.ID)); Assert.False(World(hearth).Any(a => a.Name == "MoveFixture"));
        }

        [Test] public void MovingGivesTheKitBackToItsOldCellWhenAnOuterStepFails()
        {
            var hearth = Standing("CampHearth", "east"); string command = MoveTo(hearth, 0, 1); var before = Zone.GetEntityCell(hearth); FailAfter();
            Assert.False(Act(hearth, command)); var after = Zone.GetEntityCell(hearth); Assert.AreEqual(before.X, after.X); Assert.AreEqual(before.Y, after.Y); Assert.True(HeldFixtureActions.IsPlayerHeld(hearth)); Assert.False(Pack.Objects.Contains(hearth));
        }

        [Test] public void AForgedMoveCommandIsRefused_IncludingCoordinatesThatWouldOverflow()
        {
            var hearth = Standing("CampHearth", "east"); string good = MoveTo(hearth, 0, 1); string[] f = good.Split('|');
            var at = Zone.GetEntityCell(hearth);
            foreach (var bad in new[] { "MoveFixture|", "MoveFixture|x|" + hearth.ID + "|1|1", string.Join("|", f.Take(4).Concat(new[] { "zzz" })), string.Join("|", f.Take(3).Concat(new[] { "70", "20" })),
                string.Join("|", f.Take(3).Concat(new[] { (at.X + int.MinValue).ToString(), "12" })), string.Join("|", f.Take(3).Concat(new[] { "12", int.MaxValue.ToString() })), string.Join("|", f.Take(2).Concat(new[] { "nobody", f[3], f[4] })) })
                Assert.False(Act(hearth, bad), bad);
            Assert.True(HeldFixtureActions.IsPlayerHeld(hearth)); Assert.AreEqual(1, Held().Count); Assert.True(Act(hearth, good), "the real one still works");
        }

        [Test] public void AMoveVetoedAtTheSetDownHalfPutsTheKitBackAndKeepsItsName()
        {
            var hearth = Standing("CampHearth", "east"); Assert.True(Act(hearth, World(hearth).Single(a => a.Name == "NameCamp").Command)); var before = Zone.GetEntityCell(hearth);
            hearth.AddPart(new Veto { Event = "BeforeInstall" }); Assert.False(Act(hearth, MoveTo(hearth, 0, 1)));
            Assert.AreSame(before, Zone.GetEntityCell(hearth)); Assert.True(HeldFixtureActions.IsPlayerHeld(hearth)); Assert.AreEqual("Home", hearth.GetPart<PackableFixturePart>().CampName); Assert.False(Pack.Objects.Contains(hearth));
        }

        [Test] public void AMovedKitKeepsItsCampsName_ButATakenUpOneLeavesItBehind()
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north"); Assert.True(Act(hearth, World(hearth).Single(a => a.Name == "NameCamp").Command));
            Assert.True(Act(hearth, MoveTo(hearth, 0, 1))); Assert.AreEqual("Home", hearth.GetPart<PackableFixturePart>().CampName); Assert.AreEqual("Home", box.GetPart<PackableFixturePart>().CampName);
            Assert.True(Act(hearth, "TakeUp|" + Uri.EscapeDataString(wildId) + "|" + hearth.ID)); Assert.AreEqual("", hearth.GetPart<PackableFixturePart>().CampName, "a kit you took away is no longer part of that camp");
            Assert.AreEqual("Home", box.GetPart<PackableFixturePart>().CampName);
        }

        // ── the paths the rules reach: a burning kit moving, the zone cap, a veto partway through ──

        sealed class Veto : Part
        {
            public string Event; public override string Name => "CampKitVeto"; public override bool HandleEvent(GameEvent e) => !(e.ID == Event);
        }

        [Test] public void ALitHearthCanBeMovedAndKeepsItsFuelButItsFlameGoesOut_AsTakingItUpDoes()
        {
            var hearth = Standing("CampHearth", "east"); Light(hearth);
            StringAssert.Contains("goes out", World(hearth).Single(a => a.Name == "MoveFixture").Hint);
            var before = Zone.GetEntityCell(hearth); Assert.True(Act(hearth, MoveTo(hearth, 0, 1)), string.Join("|", MessageLog.GetRecent(4))); Assert.False(Zone.GetEntityCell(hearth) == before);
            Assert.AreEqual(10f, hearth.GetPart<FuelPart>().FuelMass, 0.001f, "it keeps its fuel"); Assert.AreEqual(hearth.GetPart<ThermalPart>().AmbientTemperature, hearth.GetPart<ThermalPart>().Temperature, 0.001f, "the flame goes out, as in taking it up");
        }

        [Test] public void MakeCampStopsAtTheZoneCapAndLeavesTheRestInThePackSayingSo()
        {
            for (int k = 0; k < PlacementCheck.ZoneCap - 2; k++)
            {
                Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX - 16 + 6 * k, AY)); Standing("CampBox", "east");
            }
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX, AY + 6)); Assert.AreEqual(PlacementCheck.ZoneCap - 2, Held().Count);
            var hearth = Carry("CampHearth"); Carry("CampStill"); Carry("CampBench"); string command = Actions(hearth).Single(a => a.Name == "MakeCamp").Command;
            Assert.True(Act(hearth, command), string.Join("|", MessageLog.GetRecent(4))); Assert.AreEqual(PlacementCheck.ZoneCap, Held().Count, "the zone holds eight and no more");
            Assert.AreEqual(1, Pack.Objects.Count(o => o.HasPart<PackableFixturePart>()), "the third kit stays in the pack"); StringAssert.Contains("Still packed", string.Join("|", MessageLog.GetRecent(4)));
            StringAssert.Contains("as many things standing here", MessageLog.GetRecent(1).Single());
        }

        [Test] public void MakeCampGivesBackEveryKitWhenALaterOneIsVetoedAfterEarlierOnesWereSetDown()
        {
            var hearth = Carry("CampHearth"); var still = Carry("CampStill"); still.AddPart(new Veto { Event = "BeforeInstall" }); string command = Actions(hearth).Single(a => a.Name == "MakeCamp").Command;
            Assert.False(Act(hearth, command)); Assert.AreEqual(0, Held().Count, "the hearth that went down first is back in the pack"); Assert.True(Pack.Objects.Contains(hearth) && Pack.Objects.Contains(still));
            Assert.False(hearth.HasPart<InstallationMarkerPart>());
        }

        [TestCase("hearth")] [TestCase("box")]
        public void PackUpCampGivesBackEveryKitWhenEitherOneIsVetoed_SoWhicheverIsTakenFirstGoesBack(string vetoed)
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north"); string command = World(box).Single(a => a.Name == "PackUpCamp").Command;
            (vetoed == "hearth" ? hearth : box).AddPart(new Veto { Event = "BeforeUninstall" });
            Assert.False(Act(box, command)); Assert.AreEqual(2, Held().Count, "the camp stands as it was"); Assert.False(Pack.Objects.Contains(hearth) || Pack.Objects.Contains(box));
        }

        // ── name this camp ──

        InventoryAction NameRow(Entity fixture) => World(fixture).Single(a => a.Name == "NameCamp");
        string CampNameOn(Entity e) => e.GetPart<PackableFixturePart>().CampName;

        [Test] public void NameThisCampCyclesThroughTheNamesForEveryKitOfTheCampThenClears()
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north"); Assert.AreEqual(ActionTime.Free, NameRow(hearth).Time, "naming spends no turn");
            string previous = "";
            foreach (string expected in HeldFixtureReader.CampNames)
            {
                var row = NameRow(hearth);
                Assert.AreEqual((previous == "" ? "name camp " : "rename " + previous + " to ") + expected + " (2 pieces)", row.Display);
                Assert.True(Act(hearth, row.Command), string.Join("|", MessageLog.GetRecent(3)));
                previous = expected;
                Assert.AreEqual(expected, CampNameOn(hearth)); Assert.AreEqual(expected, CampNameOn(box), "the whole camp carries one name"); StringAssert.Contains("You call this camp " + expected, string.Join("|", MessageLog.GetRecent(2)));
            }
            var clear = NameRow(box); Assert.AreEqual("clear camp name Waystop (2 pieces)", clear.Display); Assert.True(Act(box, clear.Command)); Assert.AreEqual("", CampNameOn(hearth)); Assert.AreEqual("", CampNameOn(box));
            Assert.AreEqual("name camp Home (2 pieces)", NameRow(hearth).Display, "and it begins again");
        }

        [Test] public void NamingTheSecondBoxShowsTheFirstCampAndCountBeforeChangingEither()
        {
            var home = Standing("CampBox", "east");
            Assert.AreEqual("name camp Home (1 piece)", NameRow(home).Display);
            Assert.True(Act(home, NameRow(home).Command));
            var bed = Standing("CampBedroll", "north");
            var old = NameRow(home);
            Zone.RemoveEntity(Actor);
            Assert.True(Zone.AddEntity(Actor, AX + 5, AY));
            var box = Standing("CampBox", "east");
            var row = NameRow(box);
            Assert.AreEqual("rename Home to Peat edge (3 pieces)", row.Display);
            StringAssert.Contains("8 tiles", row.Hint);
            StringAssert.Contains("walls", row.Hint);
            Assert.True(Act(box, row.Command));
            StringAssert.Contains("3 pieces", string.Join("|", MessageLog.GetRecent(2)));
            foreach (var piece in new[] { home, bed, box }) Assert.AreEqual("Peat edge", CampNameOn(piece));
            Assert.False(Act(box, row.Command), "The same click must not silently advance to a third name.");
            Zone.RemoveEntity(Actor);
            Assert.True(Zone.AddEntity(Actor, AX, AY));
            Assert.False(Act(home, old.Command));
            Assert.AreEqual("Peat edge", CampNameOn(home));
        }

        [Test] public void AChangedCampSizeNeedsANewNamePreview()
        {
            var home = Standing("CampBox", "east");
            var old = NameRow(home);
            var bed = Standing("CampBedroll", "north");
            Assert.False(Act(home, old.Command));
            Assert.AreEqual("", CampNameOn(bed));
            Assert.True(Act(home, NameRow(home).Command));
            Assert.AreEqual("Home", CampNameOn(bed));
        }

        [TestCase("two names")] [TestCase("same name")] [TestCase("one unnamed")]
        [TestCase("empty")] [TestCase("foreign")] [TestCase("withdraw")] [TestCase("lift")]
        public void HousingVisitsAContinuousWallDoesNotPoolSupplies(string change)
        {
            RevealPanelSite();
            var home = Standing("CampBox", "north");
            Assert.True(Act(home, NameRow(home).Command));
            var food = Factory.CreateEntity("LakePerch");
            food.GetPart<StackerPart>().StackCount = 4;
            Assert.True(home.GetPart<ContainerPart>().AddItem(food));
            // The older box at the east end has the smaller ID, but is listed last.
            for (int i = 1; i < 10; ++i)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
                Standing("TimberWallPanel", "north");
            }
            Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            var workshop = Standing("CampBox", "north");
            if (change != "one unnamed")
                foreach (string name in HeldFixtureReader.CampNames)
                {
                    Assert.True(Act(workshop, NameRow(workshop).Command));
                    if (change == "same name" || name == "Workshop") break;
                }
            var contents = workshop.GetPart<ContainerPart>();
            var first = Factory.CreateEntity("Dagger");
            if (change != "empty")
            {
                Assert.True(contents.AddItem(first));
                Assert.True(contents.AddItem(Factory.CreateEntity("Dagger")));
            }
            if (change == "withdraw")
            {
                Assert.AreEqual(2, first.GetPart<StackerPart>().StackCount);
                var take = new CavesOfOoo.Core.Inventory.Commands.TakeOneCommand(first, workshop);
                Assert.True(InventorySystem.ExecuteCommand(take, Actor, Zone).Success);
                Assert.AreEqual(1, first.GetPart<StackerPart>().StackCount);
            }
            Assert.AreEqual(2, HeldFixtureReader.ClustersIn(wildId, wild).Count);
            if (change == "foreign") workshop.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (change == "lift") Assert.True(Act(workshop, World(workshop).Single(a => a.Name == "TakeUpFixture").Command));
            var (x, y, _) = WorldMap.FromZoneID(wildId);
            var map = HeldFixtureReader.MapNotes(manager, x, y + 1).Single();
            StringAssert.Contains("1 north", map);
            foreach (var note in new[] { map, HeldFixtureReader.ArrivalNote(wild) })
            {
                StringAssert.DoesNotContain("panel", note);
                if (change is "foreign" or "lift")
                {
                    StringAssert.DoesNotContain("Workshop", note);
                    StringAssert.DoesNotContain("holds 2", note);
                    StringAssert.Contains("Home", note);
                    StringAssert.Contains("box holds 4", note);
                    continue;
                }
                string other = change == "same name" ? $"Home ({AX - 10},{AY - 1})"
                    : change == "one unnamed" ? $"Camp ({AX - 10},{AY - 1})" : "Workshop";
                string older = change == "same name" ? $"Home ({AX},{AY - 1})" : "Home";
                StringAssert.Contains(older + " (box holds 4)", note);
                StringAssert.Contains(other + (change == "empty" ? " (empty box)" : change == "withdraw" ? " (box holds 1)" : " (box holds 2)"), note);
            }
            Assert.AreEqual(4, food.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(9, Held().Count(e => e.BlueprintName == "TimberWallPanel"));
        }

        [Test] public void HousingVisitsMarksAndHeatRemainWithTheirOwnSite()
        {
            RevealPanelSite();
            var hearth = Standing("CampHearth", "north");
            Light(hearth);
            Assert.True(Act(hearth, NameRow(hearth).Command));
            for (int i = 0; i < 10; i++) Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            var box = Standing("CampBox", "north");
            box.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "Lunch" });
            Assert.True(box.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("LakePerch")));
            string note = HeldFixtureReader.ArrivalNote(wild);
            StringAssert.Contains("Home (hearth lit, 10 fuel)", note);
            StringAssert.Contains($"Camp ({AX + 10},{AY - 1}) (box holds 1 [Lunch])", note);
            StringAssert.DoesNotContain("perch", note);
        }

        [TestCase(true)] [TestCase(false)]
        public void HousingVisitsTwoMarkedBoxesInOneRoomStayIdentifiable(bool named)
        {
            RevealPanelSite();
            var first = Standing("CampBox", "east");
            var second = Standing("CampBox", "west");
            if (named) Assert.True(Act(second, NameRow(second).Command));
            first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "Tools" });
            second.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "Bait" });
            var stack = Factory.CreateEntity("LakePerch");
            stack.GetPart<StackerPart>().StackCount = 4;
            Assert.True(second.GetPart<ContainerPart>().AddItem(stack));
            var (x, y, _) = WorldMap.FromZoneID(wildId);
            foreach (var note in new[] { HeldFixtureReader.ArrivalNote(wild), HeldFixtureReader.MapNotes(manager, x, y).Single() })
            {
                StringAssert.Contains("empty box [Tools]", note);
                StringAssert.Contains("box holds 4 [Bait]", note);
                StringAssert.DoesNotContain("perch", note);
                Assert.AreEqual(named, note.Contains("Home"));
            }
            Assert.AreEqual(4, stack.GetPart<StackerPart>().StackCount);
        }

        [Test] public void HousingVisitsTheLastNamedFittingLeavesTheLaterBoxAndWallsAlone()
        {
            RevealPanelSite();
            var bench = Standing("CampBench", "west");
            Assert.True(Act(bench, NameRow(bench).Command));
            var box = Standing("CampBox", "east");
            var panel = Standing("TimberWallPanel", "north");
            StringAssert.Contains("Home (camp bench, camp box)", HeldFixtureReader.ArrivalNote(wild));
            Assert.True(Act(bench, World(bench).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.AreEqual("You keep here: camp box.", HeldFixtureReader.ArrivalNote(wild));
            Assert.True(Act(box, World(box).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.IsNull(HeldFixtureReader.ArrivalNote(wild));
            Assert.AreSame(panel, Held().Single());
        }

        [Test] public void AFarCampKeepsItsOwnName_Counter()
        {
            var near = Standing("CampBox", "east"); Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX + 20, AY)); var far = Standing("CampBox", "east");
            Assert.True(Act(far, NameRow(far).Command)); Assert.AreEqual("Home", CampNameOn(far)); Assert.AreEqual("", CampNameOn(near), "more than eight cells away is another camp");
            Assert.AreEqual(2, HeldFixtureReader.ClustersIn(wildId, wild).Count);
        }

        [Test] public void NamingGivesTheNamesBackWhenAnOuterStepFails_AndAForgedCommandIsRefused()
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north"); string command = NameRow(hearth).Command; FailAfter();
            Assert.False(Act(hearth, command)); Assert.AreEqual("", CampNameOn(hearth)); Assert.AreEqual("", CampNameOn(box));
            foreach (var bad in new[] { "NameCamp|", "NameCamp|x|" + hearth.ID, "NameCamp|" + Uri.EscapeDataString(wildId) + "|nobody" }) Assert.False(Act(hearth, bad), bad);
            Assert.AreEqual("", CampNameOn(hearth));
        }

        [Test] public void ACampNameSurvivesASave_AndAFreshKitHasNone()
        {
            var hearth = Standing("CampHearth", "east"); Assert.True(Act(hearth, NameRow(hearth).Command)); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(hearth);
            Assert.AreEqual("Home", copy.GetPart<PackableFixturePart>().CampName); Assert.AreEqual("", Factory.CreateEntity("CampHearth").GetPart<PackableFixturePart>().CampName, "a fresh kit has no name; a public string absent from a saved part loads as this default");
        }

        [Test] public void TheNameAppearsInTheArrivalNoteAndTheMapNote_AndAnUnnamedCampReadsAsBefore()
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north");
            Assert.AreEqual("You keep here: camp box, camp hearth.", HeldFixtureReader.ArrivalNote(wild), "unnamed, with nothing to report: exactly the old wording");
            var (x, y, _) = WorldMap.FromZoneID(wildId); CollectionAssert.AreEqual(new[] { "You keep camp box, camp hearth: this place." }, HeldFixtureReader.MapNotes(manager, x, y));
            Assert.True(Act(hearth, NameRow(hearth).Command));
            Assert.AreEqual("You keep here: Home (camp box, camp hearth).", HeldFixtureReader.ArrivalNote(wild)); CollectionAssert.AreEqual(new[] { "You keep Home (camp box, camp hearth): this place." }, HeldFixtureReader.MapNotes(manager, x, y));
        }

        // ── as you left it ──

        [Test] public void TheNotesSayWhatTheHearthAndTheBoxHoldAsYouLeftThem()
        {
            var hearth = Standing("CampHearth", "east"); var box = Standing("CampBox", "north"); Light(hearth); hearth.GetPart<FuelPart>().FuelMass = 12;
            Assert.True(box.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("Dagger"))); Assert.True(box.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("Dagger")));
            string note = HeldFixtureReader.ArrivalNote(wild); StringAssert.Contains("As you left it:", note); StringAssert.Contains("hearth lit, 12 fuel", note); StringAssert.Contains("box holds", note);
            var (x, y, _) = WorldMap.FromZoneID(wildId); StringAssert.Contains("hearth lit, 12 fuel", HeldFixtureReader.MapNotes(manager, x, y).Single());
            hearth.GetPart<ThermalPart>().Temperature = 25; StringAssert.Contains("hearth cold, 12 fuel", HeldFixtureReader.ArrivalNote(wild));
        }

        [Test] public void ABareHearthAndAnEmptyBoxReportNothing_Counter()
        {
            Standing("CampHearth", "east"); Standing("CampBox", "north"); StringAssert.DoesNotContain("As you left it", HeldFixtureReader.ArrivalNote(wild));
            Assert.AreEqual("", HeldFixtureReader.Status(null)); Assert.AreEqual("", HeldFixtureReader.Status(new List<Entity>()));
        }

        // ── what can I do here? ──

        List<string> Lines(Entity e) { var l = new List<string>(); StateReader.Collect(e, false, Zone, Zone.GetEntityCell(e), Actor, l); return l; }

        [Test] public void AFireSaysWhatYouCouldDoAtItNow_AndNothingWhenThereIsNothing()
        {
            var hearth = Standing("CampHearth", "east"); Assert.False(Lines(hearth).Any(l => l.StartsWith("Here you can")), "an empty-handed visitor to a bare hearth has nothing to do");
            for (int i = 0; i < 3; i++) Carry("SalvagedTimber"); Carry("FlintStriker"); hearth.GetPart<FuelPart>().FuelMass = 5;
            var line = Lines(hearth).Single(l => l.StartsWith("Here you can")); StringAssert.Contains("feed it (3 timber)", line); StringAssert.Contains("light it", line);
            Light(hearth); var wet = Carry("Dagger"); Assert.True(wet.ApplyEffect(new WetEffect(1f))); StringAssert.Contains("dry 1 wet thing", Lines(hearth).Single(l => l.StartsWith("Here you can")));
        }

        [Test] public void AHearthSaysWhatARestWouldCost_OnlyWhenARestCouldBeTaken()
        {
            var hearth = Standing("CampHearth", "east"); Assert.False(Lines(hearth).Any(l => l.StartsWith("You could rest")), "no fire, no rest");
            hearth.GetPart<FuelPart>().FuelMass = 30; hearth.GetPart<ThermalPart>().Temperature = 450; StringAssert.Contains("You could rest here: it burns about", Lines(hearth).Single(l => l.StartsWith("You could rest")));
            Zone.RemoveEntity(Actor); Assert.True(Zone.AddEntity(Actor, AX + 9, AY + 9)); Assert.False(Lines(hearth).Any(l => l.StartsWith("You could rest") || l.StartsWith("Here you can")), "from across the camp you cannot");
        }

        [Test] public void AStillSaysWhatYourMireWouldSettleToOrWhatItIsMissing()
        {
            var still = Standing("CampStill", "west"); Assert.False(Lines(still).Any(l => l.Contains("mire")), "nothing carried, nothing said");
            Flask(12, "bog-mire");
            StringAssert.Contains("Settling needs a lit fire beside the still.", string.Join("\n", Lines(still)));
            var hearth = Carry("CampHearth"); var rows = SetDownRows(hearth); Assert.True(Act(hearth, rows.First(r => r.Display.Contains("(by your still)")).Command)); var fire = Held().Single(e => e.GetPart<PackableFixturePart>().Kind == "camp-hearth"); Light(fire);
            StringAssert.Contains("3 clean water or oil from 1 flask", Lines(still).Single(l => l.Contains("mire")));
        }

        // ── hints fit the menus they are shown in; make camp beside an existing fire; the border colours ──

        [Test] public void EveryShippedHintFitsTheMenuItAppearsIn_WorldMenuWrappedWithoutACut_PackMenuOneLine()
        {
            var hearth = Standing("CampHearth", "east"); var still = Standing("CampStill", "west"); var box = Standing("CampBox", "north");
            for (int i = 0; i < 3; i++) Carry("SalvagedTimber"); var striker = Carry("FlintStriker"); Carry("IronSpikeComponent"); Flask(12, "bog-mire"); Flask(12, "bog-mire"); Carry("MendleafSprig");
            var seen = new List<InventoryAction>();
            foreach (var temp in new[] { 25f, 450f }) { hearth.GetPart<FuelPart>().FuelMass = 12; hearth.GetPart<ThermalPart>().Temperature = temp; seen.AddRange(World(hearth)); seen.AddRange(World(still)); seen.AddRange(World(box)); }
            seen.AddRange(World(Place("AlchemyStill", 15, 10))); striker.GetPart<FlintStrikerPart>().Strikes = 5;
            var pack = new List<InventoryAction>(); pack.AddRange(Actions(striker)); var carriedHearth = Carry("CampHearth"); Carry("CampBox"); pack.AddRange(Actions(carriedHearth));
            var withHints = seen.Where(a => !string.IsNullOrEmpty(a.Hint)).ToList(); Assert.Greater(withHints.Count, 8, "the rows under test: " + string.Join(", ", seen.Select(a => a.Name).Distinct()));
            foreach (var row in withHints) { var lines = WorldActionMenuUI.WrapHint(row.Hint, 44, WorldActionMenuUI.MaxHintRows); Assert.False(lines[lines.Count - 1].EndsWith("~"), row.Name + " is cut at the narrowest world menu: " + row.Hint); }
            var packHints = pack.Where(a => !string.IsNullOrEmpty(a.Hint)).ToList(); Assert.True(packHints.Any(a => a.Name == "KnapStriker") && packHints.Any(a => a.Name == "MakeCamp"), "the pack rows under test: " + string.Join(", ", pack.Select(a => a.Name)));
            foreach (var row in packHints) Assert.LessOrEqual(row.Hint.Length, 78, row.Name + " does not fit the pack menu's detail line: " + row.Hint);
        }

        [Test] public void MakeCampBesideAnExistingHearthKeepsTheStillWithinItsReach()
        {
            var hearth = Standing("CampHearth", "east"); var still = Carry("CampStill"); Carry("CampBench"); var row = Actions(still).Single(a => a.Name == "MakeCamp");
            Assert.True(Act(still, row.Command), string.Join("|", MessageLog.GetRecent(4))); Assert.AreEqual(3, Held().Count); Assert.LessOrEqual(Dist(Zone, still, hearth), LiquidSettlingPart.FireReach, "the new still is placed by the fire that was already standing");
        }

        [Test] public void AMakeCampThatCannotPlaceAnythingSaysWhyInsteadOfAGenericRefusal()
        {
            var hearth = Carry("CampHearth"); Carry("CampStill"); string command = Actions(hearth).Single(a => a.Name == "MakeCamp").Command;
            for (int x = AX - 1; x <= AX + 1; x++) for (int y = AY - 1; y <= AY + 1; y++) if (x != AX || y != AY) Place("StoneWall", x, y);
            Assert.False(Act(hearth, command)); Assert.AreEqual(0, Held().Count); Assert.IsNotEmpty(MessageLog.GetRecent(2));
        }

        [Test] public void ThePlacementBorderIsGreenWhereItFitsAndRedWhereItDoesNot()
        {
            Assert.AreEqual(QudColorParser.BrightGreen, WorldCursorRenderer.PlaceColor(true)); Assert.AreEqual(QudColorParser.BrightRed, WorldCursorRenderer.PlaceColor(false)); Assert.AreNotEqual(WorldCursorRenderer.PlaceColor(true), WorldCursorRenderer.PlaceColor(false));
            var state = new WorldCursorState(); state.Activate(WorldCursorMode.PlaceTarget, Zone, 5, 5, 5, 5, 2, true); Assert.False(state.PlaceValid, "a fresh picker is red until a cell is checked"); state.SetPlaceValid(true); Assert.True(state.PlaceValid);
            state.Activate(WorldCursorMode.PlaceTarget, Zone, 5, 5, 5, 5, 2, true); Assert.False(state.PlaceValid, "activating resets it");
        }

        // ── the garment-side machinery the trough and the bottle share: the coat (once the steeping, 3h, and clay-wash, 3l) ──

        void GiveReagents(int resin = 1, int clay = 1) { for (int i = 0; i < resin; i++) Carry("PitchpodResin"); for (int i = 0; i < clay; i++) Carry("FireClay"); }
        EnhancementSteeped Steeped(Entity garment) => garment.Parts.OfType<EnhancementSteeped>().FirstOrDefault();

        // ── the clay-wash against fire (Docs/MACHINE-INVENTED-USES.md 3l) ──


        [Test] public void WearingAClayWashedGarmentGivesHeatResistanceNotAcidAndFireHurtsLess()
        {
            var washed = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(washed, "EnhancementSteeped")); Steeped(washed).Kind = "fire";
            int heat = Actor.GetStatValue("HeatResistance"), acid = Actor.GetStatValue("AcidResistance"); int before = Actor.GetStatValue("Hitpoints");
            var bare = new Damage(20); bare.AddAttribute("Fire"); CombatSystem.ApplyDamage(Actor, bare, null, null); int bareLoss = before - Actor.GetStatValue("Hitpoints");
            Actor.GetStat("Hitpoints").BaseValue = before;
            Assert.True(InventorySystem.Equip(Actor, washed)); var effect = Actor.GetEffect<SteepedAcidEffect>(); Assert.NotNull(effect); Assert.AreEqual("heat", effect.Kind, "the clay-wash's older \"fire\" kind reads as heat now");
            Assert.AreEqual(heat + 35, Actor.GetStatValue("HeatResistance")); Assert.AreEqual(acid, Actor.GetStatValue("AcidResistance"), "counter: acid is untouched");
            var worn = new Damage(20); worn.AddAttribute("Fire"); CombatSystem.ApplyDamage(Actor, worn, null, null); int wornLoss = before - Actor.GetStatValue("Hitpoints");
            Assert.Less(wornLoss, bareLoss, "fire hurts less in the clay-wash"); Assert.AreEqual(13, wornLoss, "20 * (100 - 35) / 100");
            Actor.GetStat("Hitpoints").BaseValue = before;
            Assert.True(InventorySystem.UnequipItem(Actor, washed)); Assert.AreEqual(heat, Actor.GetStatValue("HeatResistance"), "off, the shift is exactly reverted"); Assert.AreEqual("HeatResistance", effect.AppliedStat);
        }

        /// <summary>Three machines name the same material in three places. If one is renamed the chain mire, still, trough, garment silently breaks, so pin them together against the real content.</summary>
        [Test] public void TheClayTheStillBakesIsTheClayTheTroughTakesAndTheRepairsAskFor()
        {
            Assert.AreEqual(LiquidSettlingPart.ClayBlueprint, SteepTroughPart.Clay, "the still's product is the trough's reagent");
            Assert.NotNull(Factory.CreateEntity(SteepTroughPart.Clay), "and it is a real blueprint"); Assert.NotNull(Factory.CreateEntity("PitchpodResin"), "the old steeping resin is still a real, ordinary heat reagent");
            Assert.AreEqual("bog-mire", LiquidSettlingPart.Feed, "the liquid the still bakes from is the bog-mire the scenario fills flasks with");
            Assert.True(File.ReadAllText(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Repairs/Tier1Repairs.json")).Contains("\"MaterialBlueprint\": \"" + SteepTroughPart.Clay + "\""), "the repair data asks for the same clay");
            Assert.AreEqual(ProofingRules.PermanentClay, 2, "the lasting proofing's clay cost is the one the doc and the readers state");
        }

        // ── review fixes (independent read of the clay-wash) ──

        /// <summary>A save loads a garment that already holds a steeping before anything in the process has applied an enhancement, so the registry's lazy scan must run on a lookup, or Remove silently does nothing.</summary>
        [Test] public void RemovingATreatmentWorksInAProcessWhereNothingHasAppliedOneYet()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped"));
            var type = typeof(EnhancementFactory); const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            try
            {
                type.GetField("_initialized", F).SetValue(null, false);
                ((System.Collections.IDictionary)type.GetField("_byClassName", F).GetValue(null)).Clear(); ((System.Collections.IDictionary)type.GetField("_byDisplayName", F).GetValue(null)).Clear();
                Assert.True(ItemEnhancing.Remove(garment, "EnhancementSteeped"), "a fresh process still finds the treatment type by name"); Assert.Null(Steeped(garment));
            }
            finally { EnhancementFactory.EnsureInitialized(); }
            Assert.False(ItemEnhancing.Remove(garment, "EnhancementSteeped"), "counter: nothing left to remove");
        }

        [Test] public void TheStatusReadoutNamesTheTreatmentAndItsKindNotTheTypeName()
        {
            var acid = new SteepedAcidEffect(35, 70, "g"); var fire = new SteepedAcidEffect(35, 40, "g2", "fire");
            string a = EffectDescriber.Describe(acid), f = EffectDescriber.Describe(fire);
            StringAssert.Contains("Proofed against acid", a); StringAssert.Contains("acid resistance", a); StringAssert.Contains("70", a);
            StringAssert.Contains("Proofed against heat", f); StringAssert.Contains("heat resistance", f); StringAssert.DoesNotContain("SteepedAcid", f);
        }

        [Test] public void ASteepedGarmentStillGivesAcidAndNotHeat_Counter()
        {
            var steeped = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(steeped, "EnhancementSteeped")); Assert.AreEqual("acid", Steeped(steeped).Kind, "the default is the original steeping");
            int heat = Actor.GetStatValue("HeatResistance"), acid = Actor.GetStatValue("AcidResistance");
            Assert.True(InventorySystem.Equip(Actor, steeped)); Assert.AreEqual(acid + 35, Actor.GetStatValue("AcidResistance")); Assert.AreEqual(heat, Actor.GetStatValue("HeatResistance"));
            Assert.AreEqual("acid", Actor.GetEffect<SteepedAcidEffect>().Kind);
        }

        [Test] public void AClayWashSurvivesASaveAndAnOlderSaveWithoutAKindReadsAsAcid()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); Steeped(garment).Kind = "fire"; Steeped(garment).TurnsLeft = 64;
            var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(garment); var loaded = copy.Parts.OfType<EnhancementSteeped>().Single();
            Assert.AreEqual("fire", loaded.Kind); Assert.AreEqual(64, loaded.TurnsLeft);
            Assert.AreEqual("acid", new EnhancementSteeped().Kind, "an old save has no Kind field, so the default stands"); Assert.AreEqual("", new SteepedAcidEffect().AppliedStat); Assert.AreEqual("acid", new SteepedAcidEffect().Kind);
        }

        [Test] public void AClayWashThatRunsOutWhileWornIsGoneFromTheGarmentAndRevertsHeat()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); Steeped(garment).Kind = "fire"; Steeped(garment).TurnsLeft = 2; int heat = Actor.GetStatValue("HeatResistance");
            Assert.True(InventorySystem.Equip(Actor, garment)); var effect = Actor.GetEffect<SteepedAcidEffect>(); effect.JustApplied = false;
            for (int i = 0; i < 3; i++) { var end = GameEvent.New("EndTurn"); Actor.FireEvent(end); }
            Assert.Null(Actor.GetEffect<SteepedAcidEffect>()); Assert.AreEqual(heat, Actor.GetStatValue("HeatResistance")); Assert.Null(Steeped(garment), "plain again");
        }

        // ── wearing it ──

        [Test] public void WearingASteepedGarmentGivesAcidResistanceForItsTurnsAndTakingItOffKeepsWhatIsLeft()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); var steep = Steeped(garment); int baseline = Actor.GetStatValue("AcidResistance");
            Assert.True(InventorySystem.Equip(Actor, garment)); Assert.AreEqual(baseline + 35, Actor.GetStatValue("AcidResistance")); var effect = Actor.GetEffect<SteepedAcidEffect>(); Assert.NotNull(effect); Assert.AreEqual(100, effect.Duration);
            for (int i = 0; i < 30; i++) effect.OnTurnEnd(Actor); effect.JustApplied = false;
            Assert.True(InventorySystem.UnequipItem(Actor, garment)); Assert.AreEqual(baseline, Actor.GetStatValue("AcidResistance"), "off, no protection"); Assert.IsNull(Actor.GetEffect<SteepedAcidEffect>());
            Assert.AreEqual(70, steep.TurnsLeft, "paused at what was left"); StringAssert.Contains("70 more turns", steep.GetEffectDescription());
            Assert.True(InventorySystem.Equip(Actor, garment)); Assert.AreEqual(70, Actor.GetEffect<SteepedAcidEffect>().Duration, "and resumes from it");
        }

        [Test] public void WhenTheTurnsRunOutTheGarmentIsPlainAgainAndTheWearerSaysSo()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); Steeped(garment).TurnsLeft = 2; int baseline = Actor.GetStatValue("AcidResistance");
            Assert.True(InventorySystem.Equip(Actor, garment)); var effect = Actor.GetEffect<SteepedAcidEffect>(); effect.JustApplied = false;
            var status = Actor.GetPart<StatusEffectsPart>(); for (int i = 0; i < 3; i++) { var end = GameEvent.New("EndTurn"); Actor.FireEvent(end); }
            Assert.Null(Actor.GetEffect<SteepedAcidEffect>()); Assert.AreEqual(baseline, Actor.GetStatValue("AcidResistance")); Assert.Null(Steeped(garment), "the treatment is gone from the garment"); Assert.True(MessageLog.GetRecent(6).Any(m => m.Contains("has worn off")));
        }

        [Test] public void TwoSteepedGarmentsWornTogetherEachGiveTheirOwn_AndSteepingNeverStacksPastTheCap()
        {
            var body = Carry("LeatherArmor"); var hood = Carry("FilterHood"); foreach (var g in new[] { body, hood }) Assert.True(ItemEnhancing.Apply(g, "EnhancementSteeped")); int baseline = Actor.GetStatValue("AcidResistance");
            Assert.True(InventorySystem.Equip(Actor, body)); Assert.True(InventorySystem.Equip(Actor, hood)); Assert.AreEqual(2, Actor.GetPart<StatusEffectsPart>().GetAllEffects().Count(e => e is SteepedAcidEffect));
            Assert.AreEqual(baseline + 70, Actor.GetStatValue("AcidResistance"), "each garment lands its own +35");
            Assert.True(InventorySystem.UnequipItem(Actor, body)); Assert.AreEqual(baseline + 35, Actor.GetStatValue("AcidResistance"), "only the hood's now"); Assert.AreEqual(1, Actor.GetPart<StatusEffectsPart>().GetAllEffects().Count(e => e is SteepedAcidEffect)); Assert.True(InventorySystem.UnequipItem(Actor, hood)); Assert.AreEqual(baseline, Actor.GetStatValue("AcidResistance"));
        }

        [Test] public void TheTreatmentTravelsWithTheGarmentAndSavesWithIt()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); Steeped(garment).TurnsLeft = 64; var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(garment);
            Assert.AreEqual(64, copy.Parts.OfType<EnhancementSteeped>().Single().TurnsLeft); Assert.AreEqual(35, copy.Parts.OfType<EnhancementSteeped>().Single().Amount);
        }

        [Test] public void TheGarmentsReaderIsRightWhileItIsWorn_AndAnEffectThatEndsAnotherWayNeverRefillsIt()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); Assert.True(InventorySystem.Equip(Actor, garment)); var effect = Actor.GetEffect<SteepedAcidEffect>(); effect.JustApplied = false;
            for (int i = 0; i < 12; i++) { var end = GameEvent.New("EndTurn"); Actor.FireEvent(end); }
            Assert.AreEqual(88, Steeped(garment).TurnsLeft, "worn: the reader counts down with the wearer"); StringAssert.Contains("88 more turns", Steeped(garment).GetEffectDescription());
            Actor.GetPart<StatusEffectsPart>().RemoveEffect(effect);   // dispelled, not taken off
            Assert.True(InventorySystem.UnequipItem(Actor, garment)); Assert.True(InventorySystem.Equip(Actor, garment)); Assert.AreEqual(88, Actor.GetEffect<SteepedAcidEffect>().Duration, "put back on, it resumes from what was left, not from a full count");
        }

        [Test] public void AGarmentWornAtSaveTimeLoadsWithItsResistanceAndItsTurnsAndNeverGainsOrLosesAny()
        {
            var garment = Carry("LeatherArmor"); Assert.True(ItemEnhancing.Apply(garment, "EnhancementSteeped")); Assert.True(InventorySystem.Equip(Actor, garment)); Actor.GetEffect<SteepedAcidEffect>().JustApplied = false;
            for (int i = 0; i < 5; i++) { var end = GameEvent.New("EndTurn"); Actor.FireEvent(end); }
            int resist = Actor.GetStatValue("AcidResistance"); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Actor); var effect = copy.GetEffect<SteepedAcidEffect>();
            Assert.NotNull(effect, "the effect is saved"); Assert.AreEqual(95, effect.Duration); Assert.AreEqual(35, effect.AppliedBonus); Assert.AreEqual(resist, copy.GetStatValue("AcidResistance"), "the saved boost is not applied twice on load");
        }

        // ── the cell's own interact (C) menu: setting a kit down needs no trip through the pack ──

        [Test] public void TheCellsOwnMenuOffersToSetTheKitDownThere_RunByTheKit_AndOnlyBesideYou()
        {
            Assert.IsEmpty(CellMenu(AX + 1, AY).Where(a => a.Name == "SetDownFixture"), "nothing carried");
            var hearth = Carry("CampHearth"); var rows = CellMenu(AX + 1, AY).Where(a => a.Name == "SetDownFixture").ToArray(); Assert.AreEqual(1, rows.Length, string.Join(" / ", rows.Select(r => r.Display)));
            Assert.AreSame(hearth, rows[0].Via); Assert.AreEqual(SetDownRow(hearth, "east"), rows[0].Command, "the very command the pack row runs"); Assert.AreEqual(ActionTime.OneAction, rows[0].Time);
            StringAssert.Contains("set down east", rows[0].Display); Assert.IsEmpty(CellMenu(AX + 5, AY).Where(a => a.Name == "SetDownFixture"), "a cell out of reach");
            Assert.True(ChooseRow(rows[0], AX + 1, AY), string.Join("|", MessageLog.GetRecent(3))); Assert.NotNull(wild.GetCell(AX + 1, AY).Objects.FirstOrDefault(e => e.ID == hearth.ID)); Assert.False(Pack.Objects.Contains(hearth));
        }

        [Test] public void TwoCarriedKitsShareOnePlacementRowThatKeepsBothExactChoices()
        {
            var hearth = Carry("CampHearth");
            var box = Carry("CampBox");
            var menu = CellMenu(AX + 1, AY);
            var group = menu.Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == ToolGroups.SetDown);
            StringAssert.Contains("(2)", group.Display);
            Assert.IsFalse(menu.Any(row => row.Name == "SetDownFixture"));
            var choices = WorldInteractionSystem.BuildToolGroupActions(Zone.GetCell(AX + 1, AY), Actor, ToolGroups.SetDown)
                .Where(row => row.Name == "SetDownFixture").ToArray();
            CollectionAssert.AreEquivalent(new[] { hearth, box }, choices.Select(row => row.Via));
            Assert.AreEqual(2, choices.Select(row => row.Display).Distinct().Count());
            Assert.True(ChooseRow(choices.Single(row => row.Via == box), AX + 1, AY));
            Assert.AreSame(Zone.GetCell(AX + 1, AY), Zone.GetEntityCell(box));
            Assert.Contains(hearth, Pack.Objects);
        }

        [Test] public void MakeCampIsOfferedOnceByTheCellYouStandIn_NotOncePerKit_AndRunsAsInThePack()
        {
            var hearth = Carry("CampHearth"); Carry("CampStill"); Carry("CampBench"); Carry("CampBox");
            var own = CellMenu(AX, AY).Where(a => a.Name == "MakeCamp").ToArray(); Assert.AreEqual(1, own.Length, string.Join(" / ", own.Select(a => a.Display))); StringAssert.Contains("4 kits", own[0].Display);
            Assert.True(own[0].Shared); StringAssert.DoesNotContain("[", own[0].Display, "it is about the camp, so it names no kit"); Assert.IsNotNull(own[0].Via); Assert.True(own[0].Via.HasPart<PackableFixturePart>(), "run by one of the kits");
            Assert.IsEmpty(CellMenu(AX + 1, AY).Where(a => a.Name == "MakeCamp"), "it is about where you stand");
            Assert.True(ChooseRow(own[0], AX, AY), string.Join("|", MessageLog.GetRecent(6))); Assert.AreEqual(4, Held().Count);
        }

        [Test] public void AFullyLoadedPackOnOpenGroundGivesAShortMenu_TheCrowdsAreGroupedRowsThatOpen()
        {
            foreach (var kit in new[] { "CampHearth", "CampStill", "CampBench", "CampBox", "CampSettlingTray", "CampTrough" }) Carry(kit);
            Flask(3, "oil"); Flask(3, "brine"); Carry("HushStrip"); Carry("KnotflaxCord");
            var grass = WorldInteractionSystem.ResolveTarget(Zone.GetCell(AX + 1, AY), Actor); var own = WorldInteractionSystem.GatherActions(grass, Actor).Count; var menu = CellMenu(AX + 1, AY); var tools = menu.Skip(own).ToList();
            Assert.LessOrEqual(tools.Count, 6, "a camp, two flasks, a strip and a cord on open ground: " + string.Join(" | ", tools.Select(a => a.Display)));
            var kits = tools.Where(a => a.Name == "ToolGroup" && a.Command.EndsWith(ToolGroups.SetDown)).ToArray(); Assert.AreEqual(1, kits.Length, string.Join(" | ", tools.Select(a => a.Display))); Assert.AreEqual(ToolGroups.SetDown + " (6) >>", kits[0].Display);
            Assert.AreEqual(1, tools.Count(a => a.Name == "ToolGroup" && a.Command.EndsWith(ToolGroups.Pour)), "two flasks, each with pour and pour one"); Assert.IsFalse(tools.Any(a => a.Name == "SetDownFixture" || a.Name == "PourLiquid" || a.Name == "PourOneLiquid"), "the crowds are not also inline");
            var list = WorldInteractionSystem.BuildToolGroupActions(Zone.GetCell(AX + 1, AY), Actor, ToolGroups.SetDown); Assert.AreEqual(7, list.Count, "six kits and the way back"); Assert.AreEqual(6, list.Count(a => a.Name == "SetDownFixture"));
            var hearth = list.First(a => a.Name == "SetDownFixture" && a.Via.BlueprintName == "CampHearth"); Assert.True(ChooseRow(hearth, AX + 1, AY), string.Join("|", MessageLog.GetRecent(3))); Assert.NotNull(wild.GetCell(AX + 1, AY).Objects.FirstOrDefault(e => e.BlueprintName == "CampHearth"), "a row in the opened list runs as it always did");
        }
    }
}
