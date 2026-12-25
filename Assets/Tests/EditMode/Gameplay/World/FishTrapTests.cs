using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The camp fish trap (Docs/MACHINE-INVENTED-USES.md 3n): a kit set down on the shore of a fishable pond (a connected stretch of cascade-basin water), which catches a fish every half day up to four,
    /// drawing from a place-bound supply the pond's own anchor holds and every trap on that water shares. Time is reconciled on use, never by a timer; reading it changes nothing.
    /// </summary>
    public sealed class FishTrapTests : FiftyWorldFixture
    {
        OverworldZoneManager manager; string wildId; Zone wild; const int AX = 22, AY = 11;
        const int PondX0 = 24, PondY0 = 9, PondX1 = 29, PondY1 = 14;   // 6 x 6 = 36 cells of water

        [SetUp] public void SetupTrap()
        {
            PackableFixtureRegistry.ResetForTests(); Diag.ResetAll(); MessageLog.Clear(); Clock = new TurnManager();
            manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            wildId = Enumerable.Range(0, WorldMap.Width * WorldMap.Height).Select(i => WorldMap.ToZoneID(i % WorldMap.Width, i / WorldMap.Width, 0))
                .First(id => HeldPlaceZones.Classify(manager, id) == HeldPlaceZoneClass.WildSurface);
            wild = new Zone(wildId);
            for (int x = 0; x < Zone.Width; x++) for (int y = 0; y < Zone.Height; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("Grass"), x, y));
            Zone.RemoveEntity(Actor); Zone = wild; Assert.True(Zone.AddEntity(Actor, AX, AY));
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { wildId, wild } }, wildId, new Dictionary<string, List<ZoneConnection>>());
            SettlementRuntime.ActiveZone = wild; Pack.MaxWeight = 400;
            for (int x = PondX0; x <= PondX1; x++) for (int y = PondY0; y <= PondY1; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
        }
        [TearDown] public void TearDownTrap() { PackableFixtureRegistry.ResetForTests(); FiftyWorldCreationProbe.Created = null; }

        // ── helpers ──

        PlacementSpec Shore => new PlacementSpec { Solid = false, GroundClass = PlacementCheck.ShoreGround };
        PlacementResult At(int x, int y, PlacementSpec spec) => PlacementCheck.Evaluate(manager, wild, x, y, spec);
        InventoryAction[] SetDownRows(Entity kit) => Actions(kit).Where(a => a.Name == "SetDownFixture" && !a.IsDisabled).ToArray();
        static string Dir(InventoryAction a) => a.Display.StartsWith("set down ", StringComparison.Ordinal) ? a.Display.Substring(9).Split(' ')[0] : "";
        /// <summary>Walk the actor to (x, y), carry a trap, and set it down in the named direction through the real verb.</summary>
        Entity SetTrap(int ax, int ay, string direction)
        {
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, ax, ay));
            var kit = Carry("CampFishTrap"); var row = SetDownRows(kit).FirstOrDefault(r => Dir(r) == direction);
            Assert.NotNull(row, "a set-down row " + direction + " at (" + ax + "," + ay + "): " + string.Join(" / ", Actions(kit).Select(a => a.Display + (a.IsDisabled ? " [" + a.DisabledCode + "]" : ""))));
            Assert.True(Act(kit, row.Command), string.Join("|", MessageLog.GetRecent(3))); return kit;
        }
        FishTrapPart Part(Entity trap) => trap.GetPart<FishTrapPart>();
        void Days(double d) => Clock.AdvanceClock((int)(d * WorldClock.DayLengthTicks));
        /// <summary>Stand beside the trap (the row only exists within one cell) and return its take row.</summary>
        InventoryAction TakeRow(Entity trap)
        {
            var c = wild.GetEntityCell(trap); var me = wild.GetEntityCell(Actor);
            if (Math.Max(Math.Abs(c.X - me.X), Math.Abs(c.Y - me.Y)) > 1) { wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, c.X - 1, c.Y)); }
            return World(trap).Single(a => a.Name == "TakeTrapFish");
        }
        List<InventoryAction> World(Entity fixture) => WorldInteractionSystem.GatherActions(fixture, Actor);
        int Perch() => Pack.Objects.Where(o => o.BlueprintName == "LakePerch").Sum(o => o.GetPart<StackerPart>()?.StackCount ?? 1);
        string Read(Entity e) { var l = new List<string>(); StateReader.Collect(e, true, wild, wild.GetEntityCell(e), Actor, l); return string.Join(" ", l); }
        FishStockPart Stock() { FishPond.TryFind(wild, PondX0 - 1, PondY0 + 1, out var anchor); return anchor.GetPart<FishStockPart>(); }

        [TestCase("braid_binding,bandage", true, true)]
        [TestCase("weave_cast_net", true, false)]
        [TestCase("weave_fish_trap", false, true)]
        [TestCase("bandage", false, false)]
        public void CordReaderShowsOnlyFishingChoicesThisStackSupports(string recipes, bool net, bool trap)
        {
            var cord = Carry("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 2;
            cord.GetPart<PreparationRecipePart>().RecipeIds = recipes;
            var summary = ExamineDocumentBuilder.BuildInventory(cord, Actor).Sections.Single(s => s.Heading == "Field uses").Text;
            Assert.True(MaterialUseDescription.TryDescribe(Actor, cord, null, out var details));
            foreach (var page in new[] { summary, details })
            {
                Assert.That(page, Does.Contain("well line").And.Contain("draw water"));
                Assert.AreEqual(net, page.Contains("cast net"), page);
                Assert.AreEqual(trap, page.Contains("fish trap"), page);
                if (net) Assert.That(page, Does.Contain("2 coils").And.Contain("fish rings"));
                if (trap) Assert.That(page, Does.Contain("3 coils").And.Contain("return"));
            }
            Assert.AreEqual(2, cord.GetPart<StackerPart>().StackCount);
            Assert.Contains(cord, Pack.Objects);
        }

        // Two separate 12-cell basins. Each offers three visible contacts.
        // Pick a pair with the desired species from the normal site assignments.
        (Entity north, Entity south, Cell bank) BetweenShoals(string above, string below)
        {
            var north = Place("SprayPool", 33, 1);
            var south = Place("SprayPool", 33, 6);
            for (int y = 1; y + 8 < Zone.Height; y++)
            for (int x = 34; x + 2 < Zone.Width; x++)
            {
                Assert.True(wild.MoveEntity(north, x, y));
                Assert.True(wild.MoveEntity(south, x, y + 5));
                if (FishSpecies.ForPond(wild, north) != above || FishSpecies.ForPond(wild, south) != below) continue;
                foreach (int top in new[] { y, y + 5 })
                    for (int i = 1; i < 12; i++) Place("SprayPool", x + i % 3, top + i / 3);
                Assert.True(wild.MoveEntity(Actor, x + 1, y + 4));
                foreach (int edge in new[] { y + 3, y + 5 })
                    for (int dx = 0; dx < 3; dx++)
                    {
                        var cell = wild.GetCell(x + dx, edge);
                        cell.IsVisible = cell.Explored = true;
                    }
                return (north, south, wild.GetEntityCell(Actor));
            }
            throw new AssertionException("No matching pair of fishing sites");
        }

        private Entity PlaceMarkedTrap(string blueprint, bool color = false)
        {
            var trap = Carry(blueprint);
            var labelType = typeof(StorageLabelPart).Assembly.GetType("CavesOfOoo.Core.StorageLabels");
            var draft = labelType.GetMethod("Begin", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, new object[] { Actor, trap });
            Assert.NotNull(draft);
            Assert.True((bool)draft.GetType().GetMethod("Commit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(draft, new object[] { color ? StorageLabelMode.ColorMark : StorageLabelMode.Text, 4, 0, color ? "" : "Take a fish for free" }));
            var bank = wild.GetCell(AX + 1, AY);
            bank.Explored = bank.IsVisible = true;
            Assert.True(Act(trap, SetDownRows(trap).Single(r => Dir(r) == "east").Command));
            Assert.AreSame(bank, wild.GetEntityCell(trap));
            Assert.True(HeldFixtureActions.IsPlayerHeld(trap));
            Assert.False(trap.GetPart<PhysicsPart>().Takeable);
            return trap;
        }

        [Test]
        public void TrapMarkIsOnTheSameItemAfterAVisitToTheBankAndASave()
        {
            var trap = PlaceMarkedTrap("CampFishTrap");
            var bank = wild.GetEntityCell(trap);
            var label = trap.GetPart<StorageLabelPart>();
            Assert.AreEqual("Take a fish for free", label.Text);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(trap);
            Assert.AreEqual(label.Text, restored.GetPart<StorageLabelPart>().Text);
            Assert.AreEqual(trap.ID, restored.ID);
            Assert.True(HeldFixtureActions.IsPlayerHeld(restored));
            Assert.True(Act(trap, World(trap).Single(row => row.Name == "TakeUpFixture").Command));
            Assert.AreSame(label, trap.GetPart<StorageLabelPart>());
            Assert.True(Pack.Objects.Contains(trap));
            Assert.True(Act(trap, SetDownRows(trap).Single(r => Dir(r) == "east").Command));
            Assert.AreSame(bank, wild.GetEntityCell(trap));
            Assert.AreSame(label, trap.GetPart<StorageLabelPart>());
            Assert.False(trap.GetDisplayName().Contains(label.Text));
        }

        [TestCase("menu", false)] [TestCase("document", false)] [TestCase("line", false)]
        [TestCase("menu", true)] [TestCase("document", true)] [TestCase("line", true)]
        public void TrapMarkAppearsWhileThePlayerHoldsTheTrapWithoutEmptyingThePond(string reader, bool color)
        {
            var trap = PlaceMarkedTrap(color ? "WovenFishTrap" : "CampFishTrap", color);
            var bank = wild.GetEntityCell(trap);
            var part = Part(trap);
            var then = (part.Held, part.LastTick, part.Progress);
            Days(.5);
            string title = reader == "menu" ? CavesOfOoo.Rendering.WorldActionMenuUI.BuildTitleFor(bank, trap)
                : reader == "document" ? ExamineDocumentBuilder.BuildWorld(trap, wild, bank, Actor).Title
                : trap.GetPart<ExaminablePart>().BuildWorldExamineLine(wild, bank, Actor);
            StringAssert.Contains(color ? "[Cyan mark]" : "[Take a fish for free]", title);
            Assert.AreEqual(then, (part.Held, part.LastTick, part.Progress));
            Assert.True(Act(trap, TakeRow(trap).Command));
            Assert.False(Act(trap, FishTrapPart.Command));
        }

        [TestCase("hidden")] [TestCase("unexplored")] [TestCase("wrong bank")]
        [TestCase("hand over")] [TestCase("duplicate label")] [TestCase("foreign")]
        public void TrapMarkStaysOffAnUnverifiedFixture(string change)
        {
            var trap = PlaceMarkedTrap("CampFishTrap");
            var bank = wild.GetEntityCell(trap);
            if (change == "hidden") trap.GetPart<RenderPart>().Visible = false;
            if (change == "unexplored") bank.Explored = false;
            if (change == "wrong bank") { bank = wild.GetCell(AX, AY); bank.IsVisible = bank.Explored = true; }
            if (change == "foreign") trap.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (change == "hand over") Assert.True(Act(trap, World(trap).Single(r => r.Name == "HandOverFixture").Command));
            if (change == "duplicate label") trap.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Other" });
            var title = CavesOfOoo.Rendering.WorldActionMenuUI.BuildTitleFor(bank, trap);
            var doc = ExamineDocumentBuilder.BuildWorld(trap, wild, bank, Actor);
            var line = trap.GetPart<ExaminablePart>().BuildWorldExamineLine(wild, bank, Actor);
            foreach (string text in new[] { title, doc?.Title, line })
            {
                StringAssert.DoesNotContain("[Take a fish", text ?? "");
                StringAssert.DoesNotContain("[Other]", text ?? "");
            }
        }

        [TestCase("CampFishTrap")]
        [TestCase("WovenFishTrap")]
        public void OnlyCommittedTrapWorkAnimatesTheSelectedBank(string blueprint)
        {
            var kit = Carry(blueprint);
            var bank = wild.GetCell(AX + 1, AY);
            var observed = new List<(Entity,Zone,Cell,ToolGesture,string)>();
            void Observe(Entity actor,Zone zone,Cell cell,ToolGesture gesture,string material)
                => observed.Add((actor,zone,cell,gesture,material));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                var row = SetDownRows(kit).Single(r => Dir(r) == "east");
                Assert.IsEmpty(observed);
                Assert.True(Act(kit,row.Command));
                Assert.AreSame(bank,wild.GetEntityCell(kit));
                Assert.False(Act(kit,FishTrapPart.Command));
                Days(.5);
                Assert.AreEqual(1,observed.Count);
                Assert.True(Act(kit,TakeRow(kit).Command));
                Assert.False(Act(kit,FishTrapPart.Command));
                CollectionAssert.AreEqual(new[] {
                    (Actor,wild,bank,ToolGesture.SetFishTrap,blueprint),
                    (Actor,wild,bank,ToolGesture.TakeTrapFish,blueprint)
                },observed);
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnlyASuccessfulCastAnimatesTheSelectedOrNearestBank(bool aim)
        {
            var (north,_,bank) = BetweenShoals(FishSpecies.Ordinary,FishSpecies.Ordinary);
            var net = Carry("KnotflaxCastNet");
            var edge = Zone.GetCell(bank.X + (aim ? 1 : 0),bank.Y - 1);
            var observed = new List<(Entity,Zone,Cell,ToolGesture)>();
            void Observe(Entity actor,Zone zone,Cell cell,ToolGesture gesture,string material)
                => observed.Add((actor,zone,cell,gesture));
            EntityVisualHooks.ToolCallback += Observe;
            try
            {
                var row = CellMenu(edge.X,edge.Y).Single(r => r.Name == "CastNet");
                Assert.IsEmpty(observed);
                bool Cast() => InventorySystem.ExecuteCommand(
                    new Core.Inventory.Commands.PerformInventoryActionCommand(net,row.Command,aim ? edge : null),Actor,Zone).Success;
                Assert.True(Cast());
                Assert.False(Cast(), "Recovering shoal must reject a second cast.");
                Assert.AreNotSame(Zone.GetEntityCell(north),edge);
                CollectionAssert.AreEqual(new[] { (Actor,Zone,edge,ToolGesture.CastNet) },observed);
                Assert.AreEqual(1,Pack.Objects.Count(o => o.BlueprintName == FishSpecies.Ordinary));
            }
            finally { EntityVisualHooks.ToolCallback -= Observe; }
        }

        [TestCase(FishSpecies.Ordinary, FishSpecies.Ordinary)]
        [TestCase(FishSpecies.Cutlass, FishSpecies.Cutlass)]
        [TestCase(FishSpecies.Ordinary, FishSpecies.Cutlass)]
        public void NetNamesBothBanksButPointingAtTheWaterKeepsOneLocalCast(string above, string below)
        {
            var (north, south, bank) = BetweenShoals(above, below);
            var net = Carry("KnotflaxCastNet");
            var rows = Actions(net).Where(a => a.Name == "CastNet").ToArray();
            Assert.AreEqual(2, rows.Length);
            foreach (var (dy, direction, species) in new[] { (-1, "north", above), (1, "south", below) })
            {
                var shown = $"cast net {direction} for {FishSpecies.NameOf(species)}";
                CollectionAssert.Contains(rows.Select(r => r.Display), shown);
                var specific = rows.Single(r => r.Display == shown);
                for (int dx = -1; dx <= 1; dx++)
                {
                    var direct = CellMenu(bank.X + dx, bank.Y + dy).Single(a => a.Name == "CastNet");
                    StringAssert.StartsWith("cast net for " + FishSpecies.NameOf(species), direct.Display);
                    Assert.AreEqual(specific.Command, direct.Command);
                }
            }
            Assert.IsNull(north.GetPart<FishStockPart>());
            Assert.IsNull(south.GetPart<FishStockPart>());
            Assert.True(Act(net, rows.Single(a => a.Display.Contains("south")).Command));
            Assert.IsNull(north.GetPart<FishStockPart>());
            var stock = south.GetPart<FishStockPart>();
            Assert.AreEqual(stock.Capacity - 1, stock.Available);
            Assert.AreEqual(1, Pack.Objects.Count(o => o.BlueprintName == below));
            var after = Actions(net).Where(a => a.Name == "CastNet").ToArray();
            Assert.False(after.Single(a => a.Display.Contains("north")).IsDisabled);
            StringAssert.Contains("deep", after.Single(a => a.Display.Contains("south")).DisabledReason);
        }

        [TestCase("unseen")] [TestCase("hidden")] [TestCase("ice")] [TestCase("dry")]
        public void TheNetUsesOnlyRevealedFishableEdgesAndSkipsDirectionsForOnePond(string reason)
        {
            var (north, south, bank) = BetweenShoals(FishSpecies.Ordinary, FishSpecies.Ordinary);
            var net = Carry("KnotflaxCastNet");
            void Exclude(int dx)
            {
                var cell = wild.GetCell(bank.X + dx, bank.Y + 1);
                var pool = FishPond.PoolAt(wild, cell.X, cell.Y);
                if (reason == "unseen") cell.IsVisible = false;
                if (reason == "hidden") pool.GetPart<RenderPart>().Visible = false;
                if (reason == "ice") wild.TileState.WriteCoating(cell.X, cell.Y, "ice", 100);
                if (reason == "dry") pool.GetPart<LiquidPoolPart>().Volume = 0;
            }
            Exclude(0);
            Exclude(-1);
            var diagonal = CellMenu(bank.X + 1, bank.Y + 1).Single(a => a.Name == "CastNet");
            var offered = Actions(net).Single(a => a.Command == diagonal.Command);
            StringAssert.Contains("southeast", offered.Display);
            Exclude(1);
            Assert.AreEqual("cast net for lake perch", Actions(net).Single(a => a.Name == "CastNet").Display);
            Assert.False(Act(net, offered.Command));
            Assert.IsNull(south.GetPart<FishStockPart>());
            Assert.IsNull(north.GetPart<FishStockPart>());
        }

        [Test]
        public void AQuietPondKeepsItsOwnDirectionBesideARisingShoal()
        {
            var (north, south, _) = BetweenShoals(FishSpecies.Ordinary, FishSpecies.Ordinary);
            var net = Carry("KnotflaxCastNet");
            var stock = FishStockPart.For(wild, north, WorldClock.CurrentTick);
            stock.Available = 0;
            var rows = Actions(net).Where(a => a.Name == "CastNet").ToArray();
            StringAssert.Contains("north", rows.Single(r => r.IsDisabled).Display);
            StringAssert.Contains("quiet", rows.Single(r => r.IsDisabled).DisabledReason);
            StringAssert.Contains("south", rows.Single(r => !r.IsDisabled).Display);
            Assert.Zero(stock.Available);
            Assert.IsNull(south.GetPart<FishStockPart>());
        }

        [TestCase(FishSpecies.Ordinary)] [TestCase(FishSpecies.Cutlass)]
        public void ShoalReturnUsesTheOriginalNetCastOnBothMenusAndIgnoresLaterStockDraws(string species)
        {
            // Find an ordinary generated species assignment, then lay one independent basin there.
            int x = 34;
            var anchor = Place("SprayPool", x, 10);
            while (FishSpecies.ForPond(wild, anchor) != species && x < Zone.Width - 5)
                Assert.True(wild.MoveEntity(anchor, ++x, 10));
            Assert.AreEqual(species, FishSpecies.ForPond(wild, anchor));
            for (int i = 1; i < 12; i++) Place("SprayPool", x + i % 4, 10 + i / 4);
            var net = Carry("KnotflaxCastNet");
            Assert.True(wild.MoveEntity(Actor, x - 1, 10));
            var edge = wild.GetCell(x, 10);
            edge.IsVisible = edge.Explored = true;
            InventoryAction InPack() => Actions(net).Single(a => a.Name == "CastNet");
            InventoryAction AtBank() => CellMenu(x, 10).Single(a => a.Name == "CastNet" && a.Via == net);
            Assert.True(Act(net, InPack().Command));
            var stock = anchor.GetPart<FishStockPart>();
            Assert.NotNull(stock);
            int cast = stock.LastNetCast;
            void Check(string phrase)
            {
                var before = (stock.Available, stock.LastTick, stock.LastNetCast, WorldClock.CurrentTick);
                var pack = InPack();
                var water = AtBank();
                Assert.True(pack.IsDisabled && water.IsDisabled);
                Assert.AreEqual(pack.DisabledReason, water.DisabledReason);
                StringAssert.Contains(phrase, pack.DisabledReason);
                StringAssert.Contains("trap", pack.DisabledReason);
                Assert.AreEqual(before, (stock.Available, stock.LastTick, stock.LastNetCast, WorldClock.CurrentTick));
            }
            Clock.AdvanceClock(cast + FishStockPart.RegenTicks / 2 - WorldClock.CurrentTick);
            stock.LastTick = WorldClock.CurrentTick;
            Check("half a day");
            Clock.AdvanceClock(FishStockPart.RegenTicks / 2 - 20);
            Check("less than an hour");
            Clock.AdvanceClock(10);
            Check("very soon");
            edge.IsVisible = false;
            Assert.False(Actions(net).Any(a => a.Name == "CastNet"));
            edge.IsVisible = true;
            Clock.AdvanceClock(10);
            Assert.False(InPack().IsDisabled || AtBank().IsDisabled);
            Assert.True(ChooseRow(AtBank(), x, 10));
            Assert.AreEqual(cast + FishStockPart.RegenTicks, stock.LastNetCast);
        }

        [Test] public void ShoalReturnNeverPromisesACatchFromAnEmptyOrThinPond()
        {
            var net = Carry("KnotflaxCastNet");
            Assert.True(wild.MoveEntity(Actor, PondX0 - 1, PondY0 + 1));
            var edge = wild.GetCell(PondX0, PondY0 + 1);
            edge.Explored = edge.IsVisible = true;
            Assert.True(FishPond.TryFind(wild, edge.X, edge.Y, out var anchor));
            var stock = FishStockPart.For(wild, anchor, WorldClock.CurrentTick);
            stock.LastNetCast = WorldClock.CurrentTick;
            stock.Available = 0;
            string Reason() => Actions(net).Single(a => a.Name == "CastNet").DisabledReason;
            StringAssert.Contains("quiet", Reason());
            StringAssert.Contains("one fish a day", Reason());
            StringAssert.Contains("strong rings", Reason());
            StringAssert.DoesNotContain("trap", Reason());
            Clock.AdvanceClock(FishStockPart.RegenTicks - 1);
            stock.LastTick = WorldClock.CurrentTick;
            stock.Available = 1;
            StringAssert.Contains("very soon", Reason());
            Clock.AdvanceClock(1);
            StringAssert.Contains("few fish", Reason());
            Assert.AreEqual(1, stock.Available);
        }

        [Test]
        public void ATravelingFisherCanWeaveACastNetAndTakeOneFishFromTheSharedPond()
        {
            Entity cord = Carry("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 2;
            // A stack saved before cast nets existed retains its ordinary crafting permissions.
            cord.GetPart<PreparationRecipePart>().RecipeIds = "braid_binding,bandage,weave_fish_trap";
            var weave = Actions(cord).SingleOrDefault(row => row.Name == "weave_cast_net" && !row.IsDisabled);
            Assert.NotNull(weave, "Two cords can be worked by hand.");
            Assert.True(Act(cord, weave.Command));
            var net = Pack.Objects.Single(item => item.BlueprintName == "KnotflaxCastNet");
            Assert.False(Pack.Objects.Contains(cord));
            Assert.True(Zone.MoveEntity(Actor, PondX0 - 1, PondY0 + 1));
            var shore = Zone.GetCell(PondX0, PondY0 + 1);
            shore.IsVisible = shore.Explored = true;
            Assert.True(FishPond.TryFind(Zone, shore.X, shore.Y, out var anchor));
            var row = CellMenu(shore.X, shore.Y).SingleOrDefault(a => a.Name == "CastNet" && a.Via == net);
            Assert.NotNull(row);
            Assert.IsNull(anchor.GetPart<FishStockPart>(), "Looking at the water must leave its stock untouched.");
            Assert.True(Act(net, row.Command));
            Assert.That(Pack.Objects.Count(i => i.BlueprintName == FishSpecies.ForPond(Zone, anchor)), Is.EqualTo(1));
            Assert.AreEqual(Stock().Capacity - 1, Stock().Available);
            Assert.False(Act(net, row.Command), "The same school has gone deep.");
            Assert.True(Pack.RemoveObject(net));
            var second = Carry("KnotflaxCastNet");
            Assert.That(Actions(second).Any(a => a.Name == "CastNet" && !a.IsDisabled), Is.False);
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            int untilRising = Stock().LastNetCast + WorldClock.DayLengthTicks - WorldClock.CurrentTick;
            Clock.AdvanceClock(untilRising - 1);
            Assert.True(Act(trap, TakeRow(trap).Command), "A set trap can still reach this shoal below the surface.");
            Assert.AreEqual(2, Perch());
            Assert.True(Zone.MoveEntity(Actor, PondX0 - 1, PondY0 + 1));
            Assert.That(Actions(second).Any(a => a.Name == "CastNet" && !a.IsDisabled), Is.False);
            Clock.AdvanceClock(1);
            Assert.That(Actions(second).Any(a => a.Name == "CastNet" && !a.IsDisabled), Is.True);
        }

        [Test]
        public void AFullPackAndUnseenWaterCannotSpendThePondsSurfaceCatch()
        {
            var net = Carry("KnotflaxCastNet");
            Assert.True(Zone.MoveEntity(Actor, PondX0 - 1, PondY0 + 1));
            var cell = wild.GetCell(PondX0, PondY0 + 1);
            cell.Explored = cell.IsVisible = true;
            var quoted = Actions(net).First(a => a.Name == "CastNet" && !a.IsDisabled);
            cell.IsVisible = false;
            Assert.False(Act(net, quoted.Command));
            cell.IsVisible = true;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.False(Act(net, quoted.Command));
            Assert.IsNull(Stock());
        }

        // ── placement ──

        [Test] public void ShoreGroundNeedsAFishablePondBeside_AndOtherKitsStillRefuseTheWaterEdge_Counter()
        {
            Assert.True(At(PondX0 - 1, PondY0 + 2, Shore).Ok, string.Join(",", At(PondX0 - 1, PondY0 + 2, Shore).Reasons));
            StringAssert.Contains("class-specific", string.Join(",", At(35, 11, Shore).Reasons), "open ground far from the water is not shore");
            var ordinary = At(PondX0 - 1, PondY0 + 2, new PlacementSpec { Solid = false, GroundClass = PlacementCheck.OpenGround });
            Assert.False(ordinary.Ok, "counter: an ordinary kit is still refused beside the water (the hazard rule is unchanged)");
        }

        [Test] public void APuddleOrABogOrFrozenWaterIsNotAPond_Counter()
        {
            for (int x = 40; x <= 45; x++) for (int y = 9; y <= 14; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("WaterPuddle"), x, y));
            Assert.False(At(39, 11, Shore).Ok, "a 36-cell puddle is not fishable: its blueprint does not opt in");
            for (int x = 50; x <= 55; x++) for (int y = 9; y <= 14; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("PeatBog"), x, y));
            Assert.False(At(49, 11, Shore).Ok, "a bog is not a pond");
            for (int x = 60; x <= 62; x++) for (int y = 9; y <= 11; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
            Assert.False(At(59, 10, Shore).Ok, "nine cells of cascade water is a pool, not a pond (twelve are needed)");
            Assert.True(At(PondX0 - 1, PondY0 + 2, Shore).Ok, "counter: the real pond still counts");
        }

        [Test] public void TheSetDownVerbOffersOnlyShoreCellsAndTheTrapStandsThere()
        {
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, PondX0 - 2, PondY0 + 2)); var kit = Carry("CampFishTrap");
            var dirs = SetDownRows(kit).Select(Dir).ToList(); CollectionAssert.Contains(dirs, "east", "one step east is the shore"); CollectionAssert.DoesNotContain(dirs, "west", "one step west is open ground with no water beside it");
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); var cell = wild.GetEntityCell(trap); Assert.AreEqual(PondX0 - 1, cell.X);
            Assert.True(HeldFixtureActions.IsPlayerHeld(trap));
        }

        [Test] public void TheKitIsRegisteredStockedAndAShippedBlueprint()
        {
            var def = PackableFixtureRegistry.Get("camp-fishtrap"); Assert.NotNull(def); Assert.AreEqual(PlacementCheck.ShoreGround, def.GroundClass); Assert.False(def.Solid);
            var made = Factory.CreateEntity("CampFishTrap"); Assert.NotNull(made.GetPart<FishTrapPart>()); Assert.True(made.GetPart<PhysicsPart>().Takeable); Assert.AreEqual("camp-fishtrap", made.GetPart<PackableFixturePart>().Kind);
            StringAssert.Contains("TinkerStock", File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")));
            Assert.True(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")).Contains("\"CampFishTrap\""), "the Tinker stocks it");
            Assert.NotNull(Factory.CreateEntity(FishTrapPart.FishBlueprint), "the fish is a real blueprint"); Assert.True(Factory.CreateEntity("SprayPool").HasTag(FishPond.FishTag), "the cascade basins opt in");
            Assert.False(Factory.CreateEntity("WaterPuddle").HasTag(FishPond.FishTag), "counter: puddles do not");
        }

        // ── catching, reading and taking ──

        [Test]
        public void StoresARealCatchInTheExactAdjacentBoxWithoutUsingPackCapacity()
        {
            var trap = SetTrap(AX, AY, "east");
            var box = PlaceCatchBox();
            Days(1);
            var before = Read(trap);
            var store = StoreRow(trap);
            Assert.NotNull(store, "A stocked trap next to an empty owned box offers storage.");
            Assert.That(store.Display, Does.Contain("2 fish"));
            Assert.That(store.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.IsNull(Stock(), "Reading a transfer must not commit the pond draw.");
            Assert.AreEqual(before, Read(trap));
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.True(Act(trap, store.Command));
            var payload = box.GetPart<ContainerPart>().Contents.Single();
            Assert.That(payload.BlueprintName, Is.EqualTo(FishTrapPart.FishBlueprint));
            Assert.That(payload.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(payload.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(Stock().Available, Is.EqualTo(Stock().Capacity - 2));
            Assert.Zero(Perch());
            Assert.Zero(Part(trap).Held);
            Assert.False(Act(trap, store.Command));
        }

        [Test]
        public void AFullOrReservedBoxAndAnInterruptedTransferLeaveTheCatchAvailableByHand()
        {
            var trap = SetTrap(AX, AY, "east");
            var box = PlaceCatchBox();
            Days(0.5);
            var store = StoreRow(trap);
            Assert.NotNull(store);
            var container = box.GetPart<ContainerPart>();
            int capacity = container.MaxItems;
            container.MaxItems = 0;
            Assert.False(Act(trap, store.Command));
            Assert.IsNull(Stock());
            Assert.AreEqual(1, Part(trap).HeldNow(wild, WorldClock.CurrentTick));
            container.MaxItems = capacity;

            var reservation = new LocalPorterReservationPart { Ledger = box, OrderID = "reserved" };
            box.AddPart(reservation);
            Assert.IsNull(StoreRow(trap));
            Assert.False(Act(trap, store.Command));
            Assert.True(box.RemovePart(reservation));

            FailAfter();
            Assert.False(Act(trap, store.Command));
            Assert.IsEmpty(container.Contents);
            Assert.IsNull(Stock());
            Assert.AreEqual(1, Part(trap).HeldNow(wild, WorldClock.CurrentTick));
            Assert.True(Actor.RemovePart(Actor.GetPart<FiftyWorldThrowAfterPart>()));
            Assert.True(Act(trap, TakeRow(trap).Command));
            Assert.AreEqual(1, Perch());
        }

        private Entity PlaceCatchBox()
        {
            var box = Carry("CampBox");
            Assert.True(Act(box, SetDownRows(box).Single(action => Dir(action) == "south").Command));
            var at = wild.GetEntityCell(box);
            at.IsVisible = at.Explored = true;
            var trap = wild.GetCell(AX + 1, AY);
            trap.IsVisible = trap.Explored = true;
            return box;
        }

        private InventoryAction StoreRow(Entity trap)
            => World(trap).SingleOrDefault(action => action.Name == "StoreTrapFish" && !action.IsDisabled);

        [Test] public void FishActivityShowsAnUntouchedBasinWithoutCreatingStock()
        {
            var water = wild.GetCell(PondX0, PondY0 + 2);
            water.IsVisible = water.Explored = true;
            Assert.True(FishPond.TryFind(wild, water.X, water.Y, out var anchor));
            Assert.IsNull(anchor.GetPart<FishStockPart>());
            int tick = WorldClock.CurrentTick;

            string line = CellStatusReadout.GroundLine(wild, water);

            Assert.IsNull(anchor.GetPart<FishStockPart>());
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            StringAssert.Contains("fish rings", line);
            StringAssert.Contains(FishSpecies.NameOf(FishSpecies.ForPond(wild, anchor)), line);
            StringAssert.DoesNotContain("faint fish rings", line);
        }

        [Test] public void FishActivityOnlyAppearsOnVisibleDrawableWaterOfABigEnoughBasin()
        {
            void NoFishActivity(Cell cell)
            {
                string line = CellStatusReadout.GroundLine(wild, cell) ?? "";
                StringAssert.DoesNotContain("fish rings", line);
                StringAssert.DoesNotContain("water quiet", line);
                StringAssert.DoesNotContain("perch", line);
            }

            var bank = wild.GetCell(PondX0 - 1, PondY0 + 2);
            bank.IsVisible = bank.Explored = true;
            NoFishActivity(bank);

            var dry = wild.GetCell(PondX0, PondY0 + 2);
            dry.IsVisible = dry.Explored = true;
            FishPond.StructuralAt(wild, dry.X, dry.Y).GetPart<LiquidPoolPart>().Volume = 0;
            NoFishActivity(dry);

            var frozen = wild.GetCell(PondX0, PondY0 + 3);
            frozen.IsVisible = frozen.Explored = true;
            wild.TileState.WriteCoating(frozen.X, frozen.Y, "ice", 100);
            NoFishActivity(frozen);

            var filmCell = wild.GetCell(PondX0, PondY0 + 4);
            filmCell.IsVisible = filmCell.Explored = true;
            FishPond.StructuralAt(wild, filmCell.X, filmCell.Y).AddPart(new FiniteLiquidFilmPart());
            NoFishActivity(filmCell);

            for (int x = 40; x <= 42; x++)
                for (int y = 9; y <= 11; y++)
                    Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
            var small = wild.GetCell(40, 10);
            small.IsVisible = small.Explored = true;
            NoFishActivity(small);

            var water = wild.GetCell(PondX0, PondY0 + 5);
            water.Explored = true;
            water.IsVisible = false;
            NoFishActivity(water);
            water.IsVisible = true;
            StringAssert.Contains("fish rings", CellStatusReadout.GroundLine(wild, water));
        }

        [Test] public void FishActivityUsesSavedStockAndGameTimeWithoutForecastingTrapDebits()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            var water = wild.GetCell(PondX0, PondY0 + 2);
            water.IsVisible = water.Explored = true;
            var savedHolder = FishPond.StructuralAt(wild, PondX1, PondY1);
            Assert.False(wild.GetEntityCell(savedHolder).IsVisible, "the old stock holder is outside sight");
            int stockTick = WorldClock.CurrentTick;
            var stock = new FishStockPart { Available = 0, Capacity = 6, LastTick = stockTick };
            savedHolder.AddPart(stock);
            StringAssert.Contains("water quiet", CellStatusReadout.GroundLine(wild, water));
            StringAssert.DoesNotContain("perch", CellStatusReadout.GroundLine(wild, water));

            Days(1);
            Assert.AreEqual(1, Part(trap).HeldNow(wild, WorldClock.CurrentTick), "an installed trap also forecasts this catch");
            StringAssert.Contains("faint fish rings", CellStatusReadout.GroundLine(wild, water));
            StringAssert.Contains(FishSpecies.NameOf(FishSpecies.ForPond(wild, savedHolder)), CellStatusReadout.GroundLine(wild, water));
            Assert.AreEqual(0, Part(trap).Held);
            Assert.AreEqual(0, stock.Available);
            Assert.AreEqual(stockTick, stock.LastTick);
            Assert.AreSame(stock, Stock());
        }

        [Test] public void FishActivityMarksOneVisibleShoreAndUpdatesFromTheOtherBank()
        {
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic;
            var activityType = typeof(FishPond).GetNestedType("Activity", hidden);
            var fill = typeof(FishPond).GetMethod("FillShoreMarks", hidden | System.Reflection.BindingFlags.Static);
            Assert.NotNull(activityType);
            Assert.NotNull(fill);
            var marks = (System.Collections.IDictionary)Activator.CreateInstance(
                typeof(Dictionary<,>).MakeGenericType(typeof(Cell), activityType));

            var west = wild.GetCell(PondX0, PondY0 + 2);
            var east = wild.GetCell(PondX1, PondY0 + 2);
            var interior = wild.GetCell(PondX0 + 2, PondY0 + 2);
            foreach (var cell in new[] { west, east, interior })
                cell.IsVisible = cell.Explored = true;

            void Fill(Cell observer) => fill.Invoke(null, new object[] { wild, observer, WorldClock.CurrentTick, marks });
            void OnlyMark(Cell expected, string activity)
            {
                Assert.AreEqual(1, marks.Count);
                Assert.AreEqual(activity, marks[expected]?.ToString());
            }

            Fill(wild.GetCell(PondX0 - 1, west.Y));
            OnlyMark(west, "Active");
            Assert.IsNull(Stock(), "the paint projection leaves an untouched pond untouched");

            var eastBank = wild.GetCell(PondX1 + 1, east.Y);
            Fill(eastBank);
            OnlyMark(east, "Active");
            east.IsVisible = false;
            Fill(eastBank);
            OnlyMark(west, "Active");
            Assert.False(marks.Contains(east), "a remembered shore must not keep an activity mark");

            Assert.True(FishPond.TryFind(wild, west.X, west.Y, out var holder));
            int stockTick = WorldClock.CurrentTick;
            var stock = new FishStockPart { Available = 0, Capacity = 6, LastTick = stockTick };
            holder.AddPart(stock);
            Fill(eastBank);
            Assert.AreEqual(0, marks.Count, "a spent basin has no map ring");
            Days(1);
            Fill(eastBank);
            OnlyMark(west, "Thin");
            Assert.AreEqual(0, stock.Available);
            Assert.AreEqual(stockTick, stock.LastTick);
            stock.LastNetCast = WorldClock.CurrentTick;
            Fill(eastBank);
            Assert.AreEqual(0, marks.Count, "Deep fish do not leave a misleading surface ring.");
            Days(1);
            Fill(eastBank);
            OnlyMark(west, "Thin");

            west.IsVisible = false;
            Fill(eastBank);
            Assert.AreEqual(0, marks.Count, "an isolated view of the interior must not expose either hidden shore");
        }

        [Test] public void SharedPondReview_CreationCallbackCannotTakeTheSameFishTwice()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            Part(trap).Held = 1;
            bool nested = false;
            Factory.RegisterPartType<FiftyWorldCreationProbe>();
            Factory.Blueprints["LakePerch"].Parts["FiftyWorldCreationProbe"] = new Dictionary<string, string>();
            FiftyWorldCreationProbe.Created = _ =>
            {
                FiftyWorldCreationProbe.Created = null;
                var e = GameEvent.New("InventoryAction");
                e.SetParameter("Actor", Actor); e.SetParameter("Zone", wild);
                e.SetParameter("Command", FishTrapPart.Command);
                nested = !trap.FireEventAndRelease(e);
            };
            Assert.True(Act(trap, FishTrapPart.Command));
            Assert.AreEqual(1, Perch(), "One held fish cannot become two through creation reentry.");
            Assert.False(nested, "The trap must be claimed before creating its output.");
            Assert.AreEqual(0, Part(trap).Held);
        }

        [Test] public void SharedPondReview_OppositeShoresOfALargePondKeepOneAnchor()
        {
            LargePond();
            Assert.True(FishPond.TryFind(wild, 3, 11, out var west));
            Assert.True(FishPond.TryFind(wild, 74, 11, out var east));
            Assert.AreSame(west, east, "All 1260 connected cells share one pond, not one budget per traversal origin.");
            var stock = FishStockPart.For(wild, west, WorldClock.CurrentTick); stock.Available = 1;
            Assert.AreSame(stock, FishStockPart.For(wild, east, WorldClock.CurrentTick));
            Assert.AreEqual(1, east.GetPart<FishStockPart>().Available);
        }

        void LargePond()
        {
            foreach (var water in wild.GetReadOnlyEntities().Where(e => e.HasPart<LiquidPoolPart>()).ToArray())
                Assert.True(wild.RemoveEntity(water));
            for (int x = 4; x <= 73; x++) for (int y = 3; y <= 20; y++)
                Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
        }

        [Test] public void SharedPondLegacy_ExhaustedFarAnchorSurvivesSavedGraph()
        {
            LargePond();
            var far = FishPond.StructuralAt(wild, 73, 3);
            far.AddPart(new FishStockPart { Capacity = 6, Available = 0, LastTick = WorldClock.CurrentTick });
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(far);
            Assert.True(wild.RemoveEntity(far)); Assert.True(wild.AddEntity(restored, 73, 3));
            Assert.True(FishPond.TryFind(wild, 3, 11, out var west));
            Assert.True(FishPond.TryFind(wild, 74, 11, out var east));
            Assert.AreSame(restored, west, "Expanding a saved search must not abandon its exhausted stock.");
            Assert.AreSame(restored, east);
            Assert.AreEqual(0, FishStockPart.For(wild, west, WorldClock.CurrentTick).Available);
        }

        [Test] public void SharedPondLegacy_MultipleSavedBudgetsSelectOneWithoutSumming()
        {
            LargePond();
            var first = FishPond.StructuralAt(wild, 20, 4);
            var other = FishPond.StructuralAt(wild, 70, 8);
            first.AddPart(new FishStockPart { Capacity = 4, Available = 1, LastTick = WorldClock.CurrentTick });
            other.AddPart(new FishStockPart { Capacity = 8, Available = 8, LastTick = WorldClock.CurrentTick });
            Assert.True(FishPond.TryFind(wild, 3, 11, out var west));
            Assert.True(FishPond.TryFind(wild, 74, 11, out var east));
            Assert.AreSame(first, west); Assert.AreSame(first, east);
            Assert.AreEqual(1, FishStockPart.For(wild, west, WorldClock.CurrentTick).Available);
            Assert.AreEqual(8, other.GetPart<FishStockPart>().Available, "Do not merge, top up or rewrite another saved budget.");
        }

        InventoryAction PackedFish(Entity kit) => Actions(kit).SingleOrDefault(a => a.Name == "UnpackTrapFish");

        [TestCase("CampFishTrap")] [TestCase("WovenFishTrap")]
        public void CarriedCatchComesOutInlandWithoutSpendingThePondAgain(string blueprint)
        {
            var kit = Carry(blueprint);
            Assert.IsNull(PackedFish(kit));
            Assert.True(Act(kit, SetDownRows(kit).First(r => Dir(r) == "east").Command));
            Days(.75);
            Assert.True(Act(kit, World(kit).Single(a => a.Name == "TakeUpFixture").Command));
            var net = Part(kit);
            var species = net.CaughtSpecies.Single();
            Assert.True(FishPond.TryFind(wild, AX + 1, AY, out var anchor));
            var stock = anchor.GetPart<FishStockPart>();
            var paid = (stock.Available, stock.LastTick, net.LastTick, net.Progress);
            Assert.True(wild.MoveEntity(Actor, 10, 8));
            Days(3);
            Assert.False(SetDownRows(kit).Any());
            var row = PackedFish(kit);
            Assert.NotNull(row);
            Assert.That(row.Display, Does.Contain(FishSpecies.NameOf(species)));
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.That(Read(kit), Does.Not.Contain("Set the trap down to collect"));
            Assert.True(Act(kit, row.Command));
            Assert.AreEqual(1, Pack.Objects.Count(i => i.BlueprintName == species));
            Assert.AreEqual(0, net.Held);
            Assert.IsEmpty(net.CaughtSpecies);
            Assert.AreEqual(paid, (stock.Available, stock.LastTick, net.LastTick, net.Progress));
            Assert.Contains(kit, Pack.Objects);
            Assert.IsNull(PackedFish(kit));
            Assert.False(Act(kit, row.Command));
        }

        [TestCase("CampFishTrap", "LakePerch", "CutlassPerch")]
        [TestCase("WovenFishTrap", "CutlassPerch", "LakePerch")]
        public void PackedCatchFitsOneAtATimeAndKeepsTheOtherSpecies(string blueprint, string first, string last)
        {
            var kit = Carry(blueprint);
            var net = Part(kit);
            net.Held = 2;
            net.CaughtSpecies.AddRange(new[] { first, last });
            int weight = Pack.GetCarriedWeight();
            var full = PackedFish(kit);
            Assert.NotNull(full);
            Pack.MaxWeight = weight;
            Assert.False(Act(kit, full.Command));
            Assert.True(PackedFish(kit).IsDisabled);
            Assert.That(PackedFish(kit).DisabledReason, Does.Contain("room"));
            Pack.MaxWeight++;
            Assert.False(Act(kit, full.Command), "Do not silently change a quoted two-fish take to one.");
            var partial = PackedFish(kit);
            Assert.That(partial.Display, Does.Contain(FishSpecies.NameOf(first)));
            Assert.True(Act(kit, partial.Command));
            Assert.AreEqual(1, net.Held);
            CollectionAssert.AreEqual(new[] { last }, net.CaughtSpecies);
            Assert.True(Pack.Objects.Any(i => i.BlueprintName == first));
            Assert.False(Pack.Objects.Any(i => i.BlueprintName == last));
            Pack.MaxWeight++;
            Assert.True(Act(kit, PackedFish(kit).Command));
            Assert.True(Pack.Objects.Any(i => i.BlueprintName == last));
            Assert.Zero(net.Held);
        }

        [TestCase("drop")] [TestCase("species")] [TestCase("duplicate")]
        [TestCase("installed")] [TestCase("capacity")] [TestCase("replacement")]
        public void PackedCatchRejectsAChangedOrImpossibleSource(string change)
        {
            var kit = Carry("WovenFishTrap");
            var net = Part(kit);
            net.Held = 1;
            net.CaughtSpecies.Add(FishSpecies.Ordinary);
            var row = PackedFish(kit);
            Assert.NotNull(row);
            switch (change)
            {
                case "drop": Assert.True(Pack.RemoveObject(kit)); Assert.True(wild.AddEntity(kit, AX, AY)); break;
                case "species": net.CaughtSpecies[0] = "KnotflaxCord"; break;
                case "duplicate": kit.AddPart(new FishTrapPart()); break;
                case "installed": kit.AddPart(new InstallationMarkerPart()); break;
                case "capacity": net.Held = 3; net.CaughtSpecies.AddRange(new[] { FishSpecies.Ordinary, FishSpecies.Ordinary }); break;
                case "replacement": net.CaughtSpecies[0] = FishSpecies.Cutlass; break;
            }
            if (change != "replacement") Assert.IsNull(PackedFish(kit));
            Assert.False(Act(kit, row.Command));
            Assert.Zero(Perch());
            Assert.False(Pack.Objects.Any(i => i.BlueprintName == FishSpecies.Cutlass));
            Assert.Positive(net.Held);
        }

        [TestCase("append")] [TestCase("placement")] [TestCase("progress")]
        public void IndependentChangesCancelUnpackingWithoutBeingRewound(string change)
        {
            var kit = Carry("CampFishTrap");
            var net = Part(kit);
            net.Held = 1;
            net.CaughtSpecies.Add(FishSpecies.Ordinary);
            var fixture = kit.GetPart<PackableFixturePart>();
            int placement = fixture.PlacementSerial;
            string command = PackedFish(kit).Command;
            bool ran = false;
            Actor.AddPart(new LateFixturePickupProbe { Fixture = kit, Allow = true, Observe = () =>
            {
                ran = true;
                if (change == "append") { net.CaughtSpecies.Add(FishSpecies.Cutlass); net.Held++; }
                if (change == "placement") fixture.PlacementSerial++;
                if (change == "progress") net.Progress++;
            }});
            Assert.False(Act(kit, command));
            Assert.True(ran);
            Assert.Zero(Perch());
            Assert.AreEqual(placement + (change == "placement" ? 1 : 0), fixture.PlacementSerial);
            Assert.AreEqual(change == "progress" ? 1 : 0, net.Progress);
            Assert.AreEqual(change == "append" ? 2 : 1, net.Held);
            CollectionAssert.AreEqual(change == "append" ? new[] { FishSpecies.Ordinary, FishSpecies.Cutlass }
                : new[] { FishSpecies.Ordinary }, net.CaughtSpecies);
        }

        [Test] public void LateInterruptionReturnsThePackedFishAndLeavesTheTravelerInjured()
        {
            var kit = Carry("WovenFishTrap");
            var net = Part(kit);
            net.Held = 1;
            net.CaughtSpecies.Add(FishSpecies.Ordinary);
            string command = PackedFish(kit)?.Command;
            Assert.NotNull(command);
            bool staged = false;
            int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new LateFixturePickupProbe { Fixture = kit, Observe = () =>
            {
                staged = net.Held == 1 && Perch() == 1; // Original debit waits for commitment.
                Actor.GetStat("Hitpoints").Penalty++;
            }});
            Assert.False(Act(kit, command));
            Assert.True(staged);
            Assert.AreEqual(hp - 1, Actor.GetStatValue("Hitpoints"));
            Assert.Zero(Perch());
            Assert.AreEqual(1, net.Held);
            Assert.AreEqual(FishSpecies.Ordinary, net.CaughtSpecies.Single());
        }

        [Test] public void ACarriedTrapIsAKitThatOffersNothingAndSaysWhatItIs_Counter()
        {
            var kit = Carry("CampFishTrap"); Assert.IsEmpty(Actions(kit).Where(a => a.Name == "TakeTrapFish")); StringAssert.Contains("set down", Guide(kit));
        }

        string Guide(Entity e, Entity who = null) { var g = new System.Collections.Generic.List<string>(); UseGuides.Collect(e, null, null, who ?? Actor, g); return string.Join(" ", g); }


        [Test] public void ItCatchesOneFishEveryHalfDayUpToFourAndReadingChangesNothing()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); var part = Part(trap);
            Assert.True(TakeRow(trap).IsDisabled); Assert.AreEqual("empty", TakeRow(trap).DisabledCode); StringAssert.Contains("half day", TakeRow(trap).DisabledReason);
            Days(0.5); Assert.AreEqual(1, part.HeldNow(wild, WorldClock.CurrentTick)); Assert.AreEqual(0, part.Held, "reading never changes the trap"); StringAssert.Contains("take the fish (1)", TakeRow(trap).Display);
            Days(1.5); Assert.AreEqual(4, part.HeldNow(wild, WorldClock.CurrentTick)); Days(10); Assert.AreEqual(4, part.HeldNow(wild, WorldClock.CurrentTick), "four at most");
            Assert.AreEqual(0, part.Held); Assert.True(FishPond.TryFind(wild, PondX0 - 1, PondY0 + 2, out var anchor)); Assert.IsNull(anchor.GetPart<FishStockPart>(), "reading did not even make the pond's stock");
        }

        [Test] public void TakingTheFishGivesRealPerchEmptiesTheTrapAndTheTimeKeepsRunning()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); var part = Part(trap); Days(2.1);
            Assert.True(Act(trap, TakeRow(trap).Command), string.Join("|", MessageLog.GetRecent(3)));
            Assert.AreEqual(4, Perch()); Assert.AreEqual(0, part.Held); StringAssert.Contains("take 4 lake perch", string.Join(" ", MessageLog.GetRecent(3)).Replace("took", "take"));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "furniture", Kind = "FishTaken", Limit = 5 }).Records.Count);
            Days(0.5); Assert.AreEqual(1, part.HeldNow(wild, WorldClock.CurrentTick), "it fishes again");
        }

        [Test] public void TwoTrapsShareOnePondSupplyAndItRefillsOneFishADay()
        {
            var a = SetTrap(PondX0 - 2, PondY0 + 2, "east"); var b = SetTrap(PondX0 - 2, PondY0 + 4, "east");
            Days(3); Assert.True(Act(a, TakeRow(a).Command)); var stock = Stock(); Assert.NotNull(stock, "the pond's stock exists once someone fishes it");
            Assert.That(stock.Capacity, Is.InRange(FishStockPart.MinCapacity, FishStockPart.MaxCapacity)); Assert.AreEqual(stock.Capacity - 4, stock.Available);
            stock.Available = 1;   // the pond is nearly spent
            Assert.True(Act(b, TakeRow(b).Command)); Assert.AreEqual(0, Stock().Available, "the second trap took what was left"); Assert.AreEqual(5, Perch(), "four from the first, one from the second, and none made from nothing");
            Days(0.6); Assert.AreEqual(0, Part(a).HeldNow(wild, WorldClock.CurrentTick), "a fished-out pond gives a trap nothing yet");
            Days(1.0); Assert.AreEqual(1, Stock().AvailableAt(WorldClock.CurrentTick), "one fish has come back a day later");
            Part(a).Reconcile(wild, WorldClock.CurrentTick); Part(b).Reconcile(wild, WorldClock.CurrentTick);
            Assert.AreEqual(1, Part(a).Held + Part(b).Held, "two traps, one fish: they share it"); Assert.AreEqual(0, Stock().Available);
        }

        [Test] public void APondNeverGivesMoreThanItsCapacityPlusWhatItRefills()
        {
            var traps = new[] { SetTrap(PondX0 - 2, PondY0 + 1, "east"), SetTrap(PondX0 - 2, PondY0 + 3, "east"), SetTrap(PondX0 - 2, PondY0 + 5, "east") };
            Days(5); foreach (var t in traps) { var row = TakeRow(t); if (!row.IsDisabled) Assert.True(Act(t, row.Command)); } var stock = Stock(); Assert.NotNull(stock);
            Assert.LessOrEqual(Perch(), stock.Capacity, "three traps and five days still cannot beat the supply"); Assert.AreEqual(stock.Capacity - Perch(), stock.Available);
        }

        [Test] public void StockCapacityIsStableForAPondAndDifferentPondsAreIndependent()
        {
            var a = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(1); Act(a, TakeRow(a).Command); int cap = Stock().Capacity;
            Assert.AreEqual(cap, FishStockPart.For(wild, Stock().ParentEntity, WorldClock.CurrentTick).Capacity, "asking again gives the same stock"); Assert.That(cap, Is.InRange(4, 8));
            for (int x = 40; x <= 45; x++) for (int y = 9; y <= 14; y++) wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y);
            FishPond.TryFind(wild, 39, 11, out var other); Assert.AreNotSame(Stock().ParentEntity, other, "a second pond has its own anchor"); Assert.IsNull(other.GetPart<FishStockPart>(), "and its own, untouched stock");
        }

        [Test] public void AnInterruptedTakeLeavesTheTrapAndThePondAsTheyWereAndYouCarryNoFish()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(2.1); string command = TakeRow(trap).Command; int last = Part(trap).LastTick, progress = Part(trap).Progress; FailAfter();
            Assert.False(Act(trap, command)); Assert.AreEqual(0, Perch()); Assert.AreEqual(0, Part(trap).Held, "nothing was committed to the trap"); Assert.AreEqual(last, Part(trap).LastTick); Assert.AreEqual(progress, Part(trap).Progress);
            var stock = Stock(); if (stock != null) Assert.AreEqual(stock.Capacity, stock.Available, "and the pond was not drawn on");
        }

        [Test] public void AFullPackTakesAsManyAsFitAndTheRestStayInTheTrap()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(2.1); var perch = Factory.CreateEntity("LakePerch"); int unit = HandlingService.GetWeight(perch);
            Pack.MaxWeight = Pack.GetCarriedWeight() + unit * 2;
            Assert.True(Act(trap, TakeRow(trap).Command)); Assert.AreEqual(2, Perch()); Assert.AreEqual(2, Part(trap).Held, "two stay in the trap"); StringAssert.Contains("pack is full", string.Join(" ", MessageLog.GetRecent(3)));
            Pack.MaxWeight = Pack.GetCarriedWeight(); Assert.False(Act(trap, TakeRow(trap).Command)); Assert.AreEqual(2, Part(trap).Held, "a full pack takes nothing and changes nothing");
        }

        [Test] public void IfTheWaterGoesTheTrapSaysSoAndCatchesNothing()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(2.1);
            foreach (var e in wild.GetReadOnlyEntities().Where(e => e.BlueprintName == "SprayPool").ToList()) wild.RemoveEntity(e);
            var row = TakeRow(trap); Assert.True(row.IsDisabled); Assert.AreEqual("no-pond", row.DisabledCode); StringAssert.Contains("not beside a pond", row.DisabledReason);
            Assert.AreEqual(0, Part(trap).HeldNow(wild, WorldClock.CurrentTick));
        }

        [Test] public void TheReaderKeepsTheExistingCatchVisibleWhenTheWaterGoes()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            Days(0.5);
            Assert.AreEqual(1, Part(trap).Reconcile(wild, WorldClock.CurrentTick));
            foreach (var water in wild.GetReadOnlyEntities().Where(e => e.BlueprintName == "SprayPool").ToList())
                wild.RemoveEntity(water);

            string line = trap.GetPart<ExaminablePart>().BuildWorldExamineLine(wild, wild.GetEntityCell(trap), Actor);
            Assert.That(line, Does.Contain("Holds 1 fish").And.Contain("No new fish can be caught here").And.Not.Contain("next fish is due"));
            Assert.That(line, Does.Not.Contain("one fish per day"), "quick read keeps optional replenishment in Details");
            var row = TakeRow(trap);
            Assert.That(row.IsDisabled, Is.False);
            Assert.True(Act(trap, row.Command));
            Assert.AreEqual(1, Perch());
            Assert.AreEqual(0, Part(trap).Held);
            Assert.AreEqual("no-pond", TakeRow(trap).DisabledCode);
        }

        [Test] public void TakingTheTrapUpBringsItUpToDateFirst_ItKeepsItsFishAndFishesNoMoreUntilSetDownAgain()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(1.1); Assert.AreEqual(0, Part(trap).Held, "fixture: nothing has reconciled the trap yet");
            var take = World(trap).Single(a => a.Name == "TakeUpFixture"); Assert.True(Act(trap, take.Command)); Assert.True(Pack.Objects.Contains(trap));
            Assert.AreEqual(2, Part(trap).Held, "the two it caught while it stood were counted before the clock stopped"); Assert.True(FishPond.TryFind(wild, PondX0 - 1, PondY0 + 2, out var anchor)); Assert.AreEqual(FishStockPart.MaxCapacity >= 2 ? anchor.GetPart<FishStockPart>().Capacity - 2 : 0, anchor.GetPart<FishStockPart>().Available, "and drawn from the pond");
            Days(5); Assert.AreEqual(2, Part(trap).HeldNow(wild, WorldClock.CurrentTick), "carried, it catches nothing"); Assert.IsEmpty(Actions(trap).Where(a => a.Name == "TakeTrapFish")); StringAssert.Contains("holds 2 fish", Read(trap));
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, PondX0 - 2, PondY0 + 2)); var row = SetDownRows(trap).First(r => Dir(r) == "east"); Assert.True(Act(trap, row.Command));
            Days(0.5); Assert.AreEqual(3, Part(trap).HeldNow(wild, WorldClock.CurrentTick), "set down again it fishes again, from where it left off");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FailedFullPackTakeUpPreservesTheTrapAndSharedStockUntilAValidRetry(bool existingStock)
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            var part = Part(trap);
            var fixture = trap.GetPart<PackableFixturePart>();
            var cell = wild.GetEntityCell(trap);
            Assert.True(FishPond.TryFind(wild, cell.X, cell.Y, out var anchor));
            var stock = existingStock ? FishStockPart.For(wild, anchor, WorldClock.CurrentTick) : null;
            if (stock != null) stock.Available = 1;
            var stockBefore = stock == null ? default : (stock.Available, stock.LastTick, stock.Capacity);

            Days(0.2);
            Assert.AreEqual(0, part.Reconcile(wild, WorldClock.CurrentTick));
            Days(0.9);
            int tick = WorldClock.CurrentTick;
            int projected = part.HeldNow(wild, tick);
            int available = stock?.AvailableAt(tick) ?? 0;
            Assert.AreEqual(2, projected);
            var before = (part.Held, part.Progress, part.LastTick, fixture.SetTick);
            string command = World(trap).Single(row => row.Name == "TakeUpFixture").Command;
            int limit = Pack.MaxWeight;
            Pack.MaxWeight = Pack.GetCarriedWeight();

            Assert.False(Act(trap, command));
            Assert.AreSame(cell, wild.GetEntityCell(trap));
            Assert.True(HeldFixtureActions.IsPlayerHeld(trap));
            Assert.False(Pack.Objects.Contains(trap));
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.AreEqual(before, (part.Held, part.Progress, part.LastTick, fixture.SetTick));
            Assert.AreSame(stock, anchor.GetPart<FishStockPart>());
            if (stock != null) Assert.AreEqual(stockBefore, (stock.Available, stock.LastTick, stock.Capacity));

            Pack.MaxWeight = limit;
            Assert.True(Act(trap, command));
            Assert.True(Pack.Objects.Contains(trap));
            Assert.AreEqual(projected, part.Held);
            Assert.AreEqual(tick, part.LastTick);
            var settled = anchor.GetPart<FishStockPart>();
            Assert.NotNull(settled);
            if (stock != null) Assert.AreSame(stock, settled);
            int left = (stock == null ? settled.Capacity : available) - projected;
            Assert.AreEqual(left, settled.Available);
            Assert.False(Act(trap, command), "a completed pickup cannot be paid twice");
            Assert.AreEqual(left, settled.Available);
            Assert.AreEqual(projected, part.Held);
        }

        [Test] public void AnInterruptedPickupRestoresBothTheLoadedTrapAndItsPondWhileBlockingACompetingCatch()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            var other = SetTrap(PondX0 - 2, PondY0 + 3, "east");
            var cell = wild.GetEntityCell(trap);
            var part = Part(trap);
            Assert.True(FishPond.TryFind(wild, cell.X, cell.Y, out var anchor));
            var stock = FishStockPart.For(wild, anchor, WorldClock.CurrentTick);
            stock.Capacity = 6;
            stock.Available = 4;
            Days(0.6);
            Assert.AreEqual(1, part.Reconcile(wild, WorldClock.CurrentTick));
            Days(0.9);
            int tick = WorldClock.CurrentTick;
            int expected = part.HeldNow(wild, tick);
            int expectedRemaining = stock.AvailableAt(tick) - (expected - part.Held);
            Assert.AreEqual(3, expected);
            Assert.Greater(expectedRemaining, 0, "the competing trap could still draw after the pickup debit");
            var stockBefore = (stock.Available, stock.LastTick, stock.Capacity);
            var fixture = trap.GetPart<PackableFixturePart>();
            var before = (part.Held, part.Progress, part.LastTick, fixture.SetTick);
            var otherBefore = (Part(other).Held, Part(other).Progress, Part(other).LastTick);
            var rival = Factory.CreateEntity("Player");
            Assert.True(wild.AddEntity(rival, PondX0 - 1, PondY0 + 4));
            var rivalPack = rival.GetPart<InventoryPart>();
            rivalPack.MaxWeight = 400;
            var competing = WorldInteractionSystem.GatherActions(other, rival).Single(row => row.Name == "TakeTrapFish");
            Assert.False(competing.IsDisabled);

            bool staged = false, supplierHadFish = false, rivalSucceeded = false;
            var interrupt = new LateFixturePickupProbe
            {
                Fixture = trap,
                Observe = () =>
                {
                    staged = wild.GetEntityCell(trap) == null && Pack.Objects.Contains(trap);
                    supplierHadFish = Part(other).HeldNow(wild, tick) > 0;
                    rivalSucceeded = InventorySystem.PerformAction(rival, other, competing.Command, wild);
                }
            };
            Actor.AddPart(interrupt);
            string command = World(trap).Single(row => row.Name == "TakeUpFixture").Command;

            Assert.False(Act(trap, command));
            Assert.True(staged && supplierHadFish, "the callback ran after provisional custody changed and a genuine alternative catch still existed");
            Assert.False(rivalSucceeded);
            Assert.IsFalse(rivalPack.Objects.Any(item => item.BlueprintName == "LakePerch"));
            Assert.AreSame(cell, wild.GetEntityCell(trap));
            Assert.True(HeldFixtureActions.IsPlayerHeld(trap));
            Assert.False(Pack.Objects.Contains(trap));
            Assert.AreEqual(before, (part.Held, part.Progress, part.LastTick, fixture.SetTick));
            Assert.AreEqual(otherBefore, (Part(other).Held, Part(other).Progress, Part(other).LastTick));
            Assert.AreSame(stock, anchor.GetPart<FishStockPart>());
            Assert.AreEqual(stockBefore, (stock.Available, stock.LastTick, stock.Capacity));

            Assert.True(Actor.RemovePart(interrupt));
            Assert.True(Act(trap, command));
            Assert.True(Pack.Objects.Contains(trap));
            Assert.AreEqual(expected, part.Held);
            Assert.AreEqual(expectedRemaining, stock.Available);
        }

        [Test] public void APartiallyAffordablePackUpPreservesBothTrapsAndTheirSharedPond()
        {
            var first = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            var second = SetTrap(PondX0 - 2, PondY0 + 3, "east");
            var firstCell = wild.GetEntityCell(first);
            var secondCell = wild.GetEntityCell(second);
            Assert.True(FishPond.TryFind(wild, firstCell.X, firstCell.Y, out var anchor));
            Days(0.6);
            int now = WorldClock.CurrentTick;
            Assert.AreEqual(1, Part(first).HeldNow(wild, now));
            Assert.AreEqual(1, Part(second).HeldNow(wild, now));
            var firstBefore = (Part(first).Held, Part(first).Progress, Part(first).LastTick);
            var secondBefore = (Part(second).Held, Part(second).Progress, Part(second).LastTick);
            string command = World(second).Single(row => row.Name == "PackUpCamp").Command;
            int limit = Pack.MaxWeight;
            Pack.MaxWeight = Pack.GetCarriedWeight() + InventoryPart.GetItemWeight(first);
            var blocked = World(second).Single(row => row.Name == "PackUpCamp");
            Assert.True(blocked.IsDisabled);
            Assert.That(blocked.DisabledCode, Is.EqualTo("overweight-load"));

            Assert.False(Act(second, command));
            Assert.AreSame(firstCell, wild.GetEntityCell(first));
            Assert.AreSame(secondCell, wild.GetEntityCell(second));
            Assert.True(HeldFixtureActions.IsPlayerHeld(first));
            Assert.True(HeldFixtureActions.IsPlayerHeld(second));
            Assert.False(Pack.Objects.Contains(first) || Pack.Objects.Contains(second));
            Assert.AreEqual(firstBefore, (Part(first).Held, Part(first).Progress, Part(first).LastTick));
            Assert.AreEqual(secondBefore, (Part(second).Held, Part(second).Progress, Part(second).LastTick));
            Assert.IsNull(anchor.GetPart<FishStockPart>());

            Pack.MaxWeight = limit;
            Assert.False(World(second).Single(row => row.Name == "PackUpCamp").IsDisabled);
            Assert.True(Act(second, command));
            Assert.True(Pack.Objects.Contains(first) && Pack.Objects.Contains(second));
            Assert.AreEqual(1, Part(first).Held);
            Assert.AreEqual(1, Part(second).Held);
            var stock = anchor.GetPart<FishStockPart>();
            Assert.NotNull(stock);
            Assert.AreEqual(stock.Capacity - 2, stock.Available);
        }

        [Test] public void TheTrapAndItsPondRideTheSave()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(2.1); Act(trap, TakeRow(trap).Command); Days(1); Part(trap).Reconcile(wild, WorldClock.CurrentTick); var stock = Stock();
            var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(trap).GetPart<FishTrapPart>(); Assert.AreEqual(Part(trap).Held, copy.Held); Assert.AreEqual(Part(trap).LastTick, copy.LastTick); Assert.AreEqual(Part(trap).Progress, copy.Progress);
            var s2 = PartRoundTripHelper.RoundTripEntityViaTokenGraph(stock.ParentEntity).GetPart<FishStockPart>(); Assert.AreEqual(stock.Capacity, s2.Capacity); Assert.AreEqual(stock.Available, s2.Available); Assert.AreEqual(stock.LastTick, s2.LastTick);
        }

        [Test] public void TheCampNoteProjectsWhatTheTrapWouldHoldByNowWithoutChangingIt()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Assert.AreEqual("", HeldFixtureReader.Status(new[] { trap }), "an empty trap says nothing");
            Days(1.1); StringAssert.Contains("fish trap holds 2 by now", HeldFixtureReader.Status(new[] { trap })); Assert.AreEqual(0, Part(trap).Held, "reading the note changes nothing");
        }

        // ── the pond is the same pond (review fixes) ──

        [Test] public void DrawingWaterOrFreezingTheAnchorNeverMovesOrResetsThePondsStock()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(3); Assert.True(Act(trap, TakeRow(trap).Command)); var stock = Stock(); var anchor = stock.ParentEntity; int left = stock.Available;
            anchor.GetPart<LiquidPoolPart>().Volume = 0;   // flasks drew the anchor cell dry
            Assert.True(FishPond.TryFind(wild, PondX0 - 1, PondY0 + 2, out var again)); Assert.AreSame(anchor, again, "a dry anchor is still the anchor"); Assert.AreSame(stock, again.GetPart<FishStockPart>()); Assert.AreEqual(left, again.GetPart<FishStockPart>().Available);
            wild.TileState.WriteCoating(PondX0, PondY0, "ice", 100);   // and frost holds it
            Assert.True(FishPond.TryFind(wild, PondX0 - 1, PondY0 + 2, out var frozen)); Assert.AreSame(anchor, frozen, "a frozen anchor is still the anchor");
        }

        [Test] public void DryingABridgingCellDoesNotSplitOnePondIntoTwoStocks()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(3); Assert.True(Act(trap, TakeRow(trap).Command)); var anchor = Stock().ParentEntity;
            for (int y = PondY0; y <= PondY1; y++) wild.GetCell(PondX0 + 2, y).Objects.Where(o => o.HasPart<LiquidPoolPart>()).ToList().ForEach(o => o.GetPart<LiquidPoolPart>().Volume = 0);   // a dry column through the middle
            Assert.True(FishPond.TryFind(wild, PondX0 - 1, PondY0 + 2, out var a)); Assert.AreSame(anchor, a, "still one pond with one anchor and one stock");
            Assert.True(FishPond.TryFind(wild, PondX1 + 1, PondY0 + 2, out var b)); Assert.AreSame(anchor, b, "seen from the far shore too");
        }

        [Test] public void CascadeBasinsGeneratedBeforeTheTagExistedAreStillFishable_Counter()
        {
            foreach (var e in wild.GetReadOnlyEntities().Where(e => e.BlueprintName == "SprayPool")) e.Tags.Remove(FishPond.FishTag);
            Assert.True(At(PondX0 - 1, PondY0 + 2, Shore).Ok, "an older save's pool has no tag but is recognised by name");
            for (int x = 40; x <= 45; x++) for (int y = 9; y <= 14; y++) { var puddle = Factory.CreateEntity("WaterPuddle"); wild.AddEntity(puddle, x, y); }
            Assert.False(At(39, 11, Shore).Ok, "counter: untagged puddles are still not ponds");
        }

        [Test] public void IceAcrossThePondMakesItUnfishable_Counter()
        {
            for (int x = PondX0; x <= PondX1; x++) for (int y = PondY0; y <= PondY1; y++) wild.TileState.WriteCoating(x, y, "ice", 100);
            Assert.False(At(PondX0 - 1, PondY0 + 2, Shore).Ok, "frozen water cannot be fished through");
        }

        [Test] public void ATrapSeesTheBiggerOfTwoPondsAndNeverMergesThem()
        {
            // a 30-cell pond to the west and an 18-cell pond to the east, with the trap's own column (54) between them: two ponds, not one
            for (int x = 49; x <= 53; x++) for (int y = 9; y <= 14; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
            for (int x = 55; x <= 57; x++) for (int y = 9; y <= 14; y++) Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
            Assert.True(FishPond.TryFind(wild, 54, 11, out var anchor)); var at = wild.GetEntityCell(anchor);
            Assert.AreEqual(49, at.X, "the larger, western pond is the one fished"); Assert.AreEqual(9, at.Y);
            Assert.AreEqual(30, FishPond.Component(wild, 54, 11).Count, "the east pond's cells are not added to it");
            Assert.True(FishPond.TryFind(wild, 58, 11, out var east)); Assert.AreNotSame(anchor, east, "from the east shore it is a different pond with its own stock"); Assert.AreEqual(18, FishPond.Component(wild, 58, 11).Count);
        }

        [Test] public void TheMovePickerCannotPutTheTrapInWaterOrOffTheShore_Counter()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            var move = World(trap).Single(a => a.Name == "MoveFixture");
            Assert.That(move.Hint, Does.Contain("keeps its catch").And.Not.Contain("fuel"));
            Assert.False(PlacementCheck.Evaluate(manager, wild, PondX0, PondY0 + 2, Shore, trap).Ok, "not into the water");
            Assert.False(PlacementCheck.Evaluate(manager, wild, PondX0 - 3, PondY0 + 2, Shore, trap).Ok, "not onto ground with no pond beside it");
            Assert.True(PlacementCheck.Evaluate(manager, wild, PondX0 - 1, PondY0 + 3, Shore, trap).Ok, "along the shore is fine");
        }

        [Test] public void TheReaderNamesTheCatchAndHowTheWaterLooksNeverACount()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(1.1); string line = Read(trap);
            StringAssert.Contains("Holds 2 fish", line); StringAssert.Contains("full of fish", line);
            Days(2); Act(trap, TakeRow(trap).Command); Stock().Available = 0; line = Read(trap);
            StringAssert.Contains("fished out for now", line); Assert.False(System.Text.RegularExpressions.Regex.IsMatch(line, @"\b\d+ of \d+\b"), "no pond arithmetic is shown");
        }

        // ── when to come back (quality of life) ──

        [Test] public void TheReaderSaysWhenTheNextFishIsDue_InTheNameOfTheTimeOfDayNeverATickCount()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); int t0 = WorldClock.CurrentTick;
            // The line now names the fish as well as the hour, because the water decides the
            // species and a reader is how a fisher finds the deep basins (FishSpecies).
            string line = Read(trap); StringAssert.Contains("The next fish is a ", line);
            StringAssert.Contains("due around " + BandAt(t0 + FishTrapPart.CatchTicks), line);
            FishPond.TryFind(wild, PondX0 - 1, PondY0 + 1, out var pond);
            StringAssert.Contains(FishSpecies.NameOf(FishSpecies.ForPond(wild, pond)), line);
            Assert.False(System.Text.RegularExpressions.Regex.IsMatch(line, @"\b\d{3,}\b"), "no tick counts: " + line);
            Days(0.5); line = Read(trap);   // one is in; the clock for the next starts from the catch, a half day on
            StringAssert.Contains("Holds 1 fish", line); StringAssert.Contains("due around " + BandAt(WorldClock.CurrentTick + FishTrapPart.CatchTicks), line);
            Assert.AreEqual(0, Part(trap).Held, "reading changes nothing");
        }

        // ── which fish (the water decides, not the trap) ──

        [Test] public void WhatTheTrapBringsUpIsWhatItsWaterHolds()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(1.1);
            FishPond.TryFind(wild, PondX0 - 1, PondY0 + 1, out var pond);
            string expected = FishSpecies.ForPond(wild, pond);
            Assert.That(expected, Is.EqualTo(FishSpecies.Cutlass).Or.EqualTo(FishSpecies.Ordinary));
            Assert.True(Act(trap, TakeRow(trap).Command), string.Join("|", MessageLog.GetRecent(3)));
            var caught = Pack.Objects.Where(o => o.GetPart<FoodPart>() != null).ToArray();
            Assert.AreEqual(1, caught.Length, "one take, one kind of fish");
            Assert.AreEqual(expected, caught[0].BlueprintName);
        }

        [Test] public void ADeeperBasinHoldsTheOtherFishAndTheTrapBringsThatUpInstead()
        {
            // Extending the water northward moves the pond's anchor, which is a different
            // basin as far as the water is concerned. Both fish must stay reachable: the
            // weir at Tine wants lake perch by name, and the cutlass perch only freezes.
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east");
            FishPond.TryFind(wild, PondX0 - 1, PondY0 + 1, out var pond);
            string first = FishSpecies.ForPond(wild, pond);
            string other = null;
            for (int y = PondY0 - 1; y > 1 && other == null; y--)
            {
                for (int x = PondX0; x <= PondX1; x++) Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x, y));
                Assert.True(FishPond.TryFind(wild, PondX0 - 1, PondY0 + 1, out pond));
                if (FishSpecies.ForPond(wild, pond) != first) other = FishSpecies.ForPond(wild, pond);
            }
            Assert.NotNull(other, "no extension of the water ever held the other fish");
            Days(1.1);
            Assert.True(Act(trap, TakeRow(trap).Command), string.Join("|", MessageLog.GetRecent(3)));
            var caught = Pack.Objects.Where(o => o.GetPart<FoodPart>() != null).ToArray();
            Assert.AreEqual(1, caught.Length);
            Assert.AreEqual(other, caught[0].BlueprintName, "the trap brought up the old basin's fish");
            Assert.AreNotEqual(first, other);
        }

        [TestCase("pack")]
        [TestCase("box")]
        [TestCase("partial pack")]
        public void MovedTrapKeepsBothBasinsCatch(string destination)
        {
            var trap = SetTrap(AX, AY, "east");
            Assert.True(FishPond.TryFind(wild, AX + 1, AY, out var firstPond));
            string firstFish = FishSpecies.ForPond(wild, firstPond);
            Days(1);
            Assert.True(Act(trap, World(trap).Single(row => row.Name == "TakeUpFixture").Command));
            Assert.AreEqual(2, Part(trap).Held);

            // Give the same kit another fishable shore with a different species.
            int x = 40;
            for (; x < Zone.Width - 4; x++)
            {
                var pool = Factory.CreateEntity("SprayPool");
                Assert.True(wild.AddEntity(pool, x, PondY0));
                bool other = FishSpecies.ForPond(wild, pool) != firstFish;
                wild.RemoveEntity(pool);
                if (other) break;
            }
            Assert.Less(x, Zone.Width - 4);
            for (int dx = 0; dx < 4; dx++)
                for (int dy = 0; dy < 3; dy++)
                    Assert.True(wild.AddEntity(Factory.CreateEntity("SprayPool"), x + dx, PondY0 + dy));
            wild.RemoveEntity(Actor);
            Assert.True(wild.AddEntity(Actor, x - 2, PondY0 + 1));
            Assert.True(Act(trap, SetDownRows(trap).Single(row => Dir(row) == "east").Command));
            Assert.True(FishPond.TryFind(wild, x - 1, PondY0 + 1, out var secondPond));
            string secondFish = FishSpecies.ForPond(wild, secondPond);
            Assert.AreNotEqual(firstFish, secondFish);
            Days(0.5);

            string firstName = FishSpecies.NameOf(firstFish);
            string secondName = FishSpecies.NameOf(secondFish);
            Assert.That(Read(trap), Does.Contain("2 " + firstName).And.Contain("1 " + secondName));
            Assert.AreEqual(2, Part(trap).Held, "Looking leaves the newly due catch in the pond.");
            Part(trap).Reconcile(wild, WorldClock.CurrentTick);
            var savedTrap = PartRoundTripHelper.RoundTripEntityViaTokenGraph(trap);
            string savedCatch = savedTrap.GetPart<FishTrapPart>().DescribeState(new DescribeContext());
            Assert.That(savedCatch, Does.Contain("2 " + firstName).And.Contain("1 " + secondName));

            var collection = Pack.Objects;
            if (destination == "box")
            {
                var box = Carry("CampBox");
                Assert.True(Act(box, SetDownRows(box).Single(row => Dir(row) == "south").Command));
                foreach (var fixture in new[] { box, trap })
                    wild.GetEntityCell(fixture).IsVisible = wild.GetEntityCell(fixture).Explored = true;
                var contents = box.GetPart<ContainerPart>();
                collection = contents.Contents;
                contents.MaxItems = 1;
                var store = StoreRow(trap).Command;
                Assert.False(Act(trap, store), "A box with one empty slot cannot take two kinds of fish.");
                Assert.IsEmpty(collection);
                Assert.AreEqual(3, Part(trap).HeldNow(wild, WorldClock.CurrentTick));
                contents.MaxItems = 2;
                Assert.True(Act(trap, StoreRow(trap).Command));
            }
            else
            {
                if (destination == "partial pack")
                {
                    Pack.MaxWeight = Pack.GetCarriedWeight() + HandlingService.GetWeight(Factory.CreateEntity(firstFish));
                    Assert.True(Act(trap, TakeRow(trap).Command));
                    Assert.AreEqual(1, collection.Where(e => e.BlueprintName == firstFish).Sum(BarterDeal.Units));
                    Assert.AreEqual(2, Part(trap).Held);
                    Assert.That(MessageLog.GetRecent(1).Single(), Does.Contain("1 " + FishSpecies.NameOf(firstFish)));
                    Pack.MaxWeight = 400;
                }
                Assert.True(Act(trap, TakeRow(trap).Command));
            }
            string received = MessageLog.GetRecent(1).Single();
            int lastFirstCount = destination == "partial pack" ? 1 : 2;
            Assert.That(received, Does.Contain(lastFirstCount + " " + FishSpecies.NameOf(firstFish)));
            Assert.That(received, Does.Contain("1 " + FishSpecies.NameOf(secondFish)));
            Assert.AreEqual(2, collection.Where(e => e.BlueprintName == firstFish).Sum(BarterDeal.Units));
            Assert.AreEqual(1, collection.Where(e => e.BlueprintName == secondFish).Sum(BarterDeal.Units));
            Assert.Zero(Part(trap).Held);
        }

        [Test] public void WhenTheNextFishIsAboutToComeTheReaderSaysSoInsteadOfNamingTheBand()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Clock.AdvanceClock(FishTrapPart.CatchTicks - 60);
            string line = Read(trap); StringAssert.Contains("due soon", line); StringAssert.DoesNotContain("due around", line);
        }

        [Test] public void AFullTrapSaysItIsFullAndPromisesNoFurtherFish_Counter()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(2.5); string line = Read(trap);
            StringAssert.Contains("Holds 4 fish", line); StringAssert.Contains("It is full: it catches no more until you empty it", line); StringAssert.DoesNotContain("due", line);
        }

        [Test] public void AFishedOutPondPromisesNoNextFish_Counter()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); Days(1.1); Act(trap, TakeRow(trap).Command); Stock().Available = 0; string line = Read(trap);
            StringAssert.Contains("fished out for now", line); StringAssert.DoesNotContain("due", line);
        }

        [Test] public void TheDisabledTakeRowOfAnEmptyTrapSaysWhenToComeBack()
        {
            var trap = SetTrap(PondX0 - 2, PondY0 + 2, "east"); var row = TakeRow(trap);
            Assert.AreEqual("empty", row.DisabledCode); StringAssert.Contains("half day", row.DisabledReason); StringAssert.Contains("due around " + BandAt(WorldClock.CurrentTick + FishTrapPart.CatchTicks), row.DisabledReason);
        }

        [Test] public void TheMachinesScenariosPondTakesTheTrapTwoCellsWestOfTheStartThroughTheRealVerb()
        {
            foreach (var cell in wild.GetReadOnlyEntities().Where(e => e.BlueprintName == "SprayPool").ToList()) wild.RemoveEntity(cell);   // the fixture's own pond: use only the scenario's
            Assert.False(FishPond.TryFind(wild, AX - 3, AY, out _), "counter: with no pond the shore is not a shore");
            new CavesOfOoo.Scenarios.Custom.CampMachinesShowcase().Apply(new CavesOfOoo.Scenarios.ScenarioContext(wild, Factory, Actor, Clock));
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, AX - 2, AY));
            var kit = Pack.Objects.First(o => o.BlueprintName == "CampFishTrap");
            Assert.True(SetDownRows(kit).Any(r => Dir(r) == "west"), string.Join(" / ", Actions(kit).Select(a => a.Display + (a.IsDisabled ? " [" + a.DisabledCode + "]" : ""))));
            Assert.True(Act(kit, SetDownRows(kit).First(r => Dir(r) == "west").Command), string.Join("|", MessageLog.GetRecent(3)));
            var at = wild.GetEntityPosition(kit); Assert.AreEqual(AX - 3, at.x, "it lands on the shore cell, one short of the water"); Assert.AreEqual(AY, at.y);
            Assert.False(PackableFixturePart.IsInertKit(kit), "and it stands, fishing");
        }

        Entity AtSprayfallBank(int x)
        {
            using (var scope = new DensityLootTestScope())
            {
                manager = OverworldZoneManager.CreateDetached(scope.Factory, 196660964, true);
                manager.SetActiveZone("Overworld.2.5.0");
            }
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = wild = SettlementRuntime.ActiveZone = manager.ActiveZone;
            Assert.True(wild.HasSprayfall);
            Assert.True(wild.AddEntity(Actor, x, 12));
            for (int i = x - 1; i <= x + 1; i++)
                for (int j = 11; j <= 13; j++)
                    wild.GetCell(i, j).IsVisible = wild.GetCell(i, j).Explored = true;
            return Carry("CampFishTrap");
        }

        [TestCase(40)]
        [TestCase(38)]
        public void SprayfallSupportExplainsTheBlockedBankInTheCellMenu(int x)
        {
            var kit = AtSprayfallBank(x);
            Assert.True(wild.GetCell(x, 11).IsFoundation);
            var row = CellMenu(x, 11).Single(a => a.Name == "SetDownFixture" && a.Via == kit);
            Assert.True(row.IsDisabled, row.Display);
            Assert.That(row.DisabledReason, Does.Contain("support").And.Contain("bank"));
            Assert.False(SetDownRows(kit).Any(r => Dir(r) == "north"));
            Assert.Contains(kit, Pack.Objects);
        }

        [Test] public void SprayfallSupportRejectsAnOldSetDownCommandWithTheSameAdvice()
        {
            var kit = AtSprayfallBank(40);
            int tick = Clock.TickCount;
            Assert.False(Act(kit, $"SetDown|{wild.ZoneID}|40|12|40|11|{kit.ID}"));
            Assert.That(string.Join(" ", MessageLog.GetRecent(2)), Does.Contain("support").And.Contain("bank"));
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.Contains(kit, Pack.Objects);
            Assert.IsNull(wild.GetEntityCell(kit));
        }

        [Test] public void SprayfallFirstOpenBankTakesTheTrapButMoveCannotUseTheSupport()
        {
            var kit = AtSprayfallBank(37);
            var row = CellMenu(37, 11).Single(a => a.Name == "SetDownFixture" && a.Via == kit);
            Assert.False(row.IsDisabled);
            Assert.True(ChooseRow(row, 37, 11), string.Join(" ", MessageLog.GetRecent(3)));
            Assert.AreSame(wild.GetCell(37, 11), wild.GetEntityCell(kit));
            Assert.False(HeldFixtureActions.CanMoveTo(Actor, kit, wild, 38, 11, out var code));
            StringAssert.Contains("support", HeldFixtureActions.Reason(code));
        }

        [Test] public void AwayFromFishableWaterTheSetDownRowSaysWhatTheTrapNeeds_NotJustThatTheGroundIsWrong()
        {
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, 5, 5)); var kit = Carry("CampFishTrap");
            var row = Actions(kit).Single(a => a.Name == "SetDownFixture"); Assert.True(row.IsDisabled); Assert.AreEqual(PlacementCheck.ClassSpecific, row.DisabledCode);
            StringAssert.Contains("beside water", row.DisabledReason); StringAssert.Contains("cascade basin", row.DisabledReason);
        }

        [Test] public void OtherKitsKeepTheGenericRefusalWording_Counter()
        {
            Assert.AreEqual("That cannot be set on this kind of ground.", HeldFixtureActions.Reason(PlacementCheck.ClassSpecific), "the code-only wording is unchanged for everything that has no better thing to say");
            var awning = PackableFixtureRegistry.Get("camp-awning"); var trap = PackableFixtureRegistry.Get("camp-fishtrap");
            Assert.AreEqual(HeldFixtureActions.Reason(PlacementCheck.ClassSpecific), HeldFixtureActions.Reason(PlacementCheck.ClassSpecific, awning));
            Assert.AreNotEqual(HeldFixtureActions.Reason(PlacementCheck.ClassSpecific), HeldFixtureActions.Reason(PlacementCheck.ClassSpecific, trap));
            Assert.AreEqual(HeldFixtureActions.Reason(PlacementCheck.Ground), HeldFixtureActions.Reason(PlacementCheck.Ground, trap), "only the ground-class refusal is specialised");
        }

        static string BandAt(int tick) => WorldClock.BandName(WorldClock.GetBand(tick), 0);
        // ── the woven trap: a trap you can make instead of buy (§7, affordable entry) ──

        /// <summary>
        /// Three coils of gathered knotflax cord weave a trap. No station, no tool, no
        /// merchant: the gatherer's first livelihood pays for the fisher's. The product is
        /// a real kit of its own kind, not a second-hand wicker weir.
        /// </summary>
        [Test] public void ThreeCoilsOfCordWeaveAFishTrap()
        {
            var cord = Carry("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 3;
            var row = Actions(cord).SingleOrDefault(a => a.Command == "PrepareRecipe|weave_fish_trap");
            Assert.NotNull(row, "a weave row on the cord: "
                + string.Join(" / ", Actions(cord).Select(a => a.Display + (a.IsDisabled ? " [" + a.DisabledCode + "]" : ""))));
            Assert.IsFalse(row.IsDisabled, "three coils is enough: " + row.DisabledCode);
            Assert.True(Act(cord, row.Command), string.Join("|", MessageLog.GetRecent(3)));

            Assert.AreEqual(0, Count("KnotflaxCord"), "all three coils are spent");
            var woven = Pack.Objects.Single(item => item.BlueprintName == "WovenFishTrap");
            Assert.AreEqual(2, woven.GetPart<FishTrapPart>()?.Capacity, "a cord trap holds two fish");
            Assert.AreEqual(CampKinds.WovenFishTrap, woven.GetPart<PackableFixturePart>()?.Kind);
            Assert.IsNull(woven.GetPart<StackerPart>(), "a kit is one object, never a stack");
            Assert.AreEqual(-1, woven.GetPart<PackableFixturePart>()?.SetTick, "it has not been set down yet");
        }

        [Test] public void TwoCoilsIsNotEnoughForATrap_Counter()
        {
            var cord = Carry("KnotflaxCord");
            cord.GetPart<StackerPart>().StackCount = 2;
            var row = Actions(cord).SingleOrDefault(a => a.Command == "PrepareRecipe|weave_fish_trap");
            Assert.IsTrue(row == null || row.IsDisabled, "two coils must not weave a trap");
            Assert.AreEqual(2, Count("KnotflaxCord"), "and nothing is spent");
        }

        /// <summary>
        /// The woven trap sets down on the same shore and draws on the same pond: two
        /// trap types, one ecology. It holds two instead of four, which is the whole
        /// difference between the cheap trap and the bought one.
        /// </summary>
        [Test] public void TheWovenTrapFishesTheSameWaterAndFillsAtTwo()
        {
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, PondX0 - 2, PondY0 + 2));
            var kit = Carry("WovenFishTrap");
            var row = SetDownRows(kit).FirstOrDefault(r => Dir(r) == "east");
            Assert.NotNull(row, "the shore takes a woven trap too: "
                + string.Join(" / ", Actions(kit).Select(a => a.Display + (a.IsDisabled ? " [" + a.DisabledCode + "]" : ""))));
            Assert.True(Act(kit, row.Command), string.Join("|", MessageLog.GetRecent(3)));

            Days(3);
            var part = Part(kit);
            Assert.AreEqual(2, part.HeldNow(wild, Clock.TickCount), "three days of catching stops at two fish");
            StringAssert.Contains("full", Read(kit), "and says so");
            Assert.AreEqual(2, part.Reconcile(wild, Clock.TickCount), "two fish are committed");
            Assert.AreEqual(Stock().Capacity - 2, Stock().AvailableAt(Clock.TickCount),
                "and they came out of the pond's own supply");
        }

        /// <summary>
        /// Both trap types on one pond share its supply — more traps do not make more
        /// fish. The ecological constraint is the pond, not the gear.
        /// </summary>
        [Test] public void AWovenTrapAndAWickerTrapShareTheOnePond()
        {
            var wicker = SetTrap(PondX0 - 2, PondY0 + 1, "east");
            wild.RemoveEntity(Actor); Assert.True(wild.AddEntity(Actor, PondX0 - 2, PondY0 + 3));
            var woven = Carry("WovenFishTrap");
            var row = SetDownRows(woven).First(r => Dir(r) == "east");
            Assert.True(Act(woven, row.Command));

            Days(10);
            int took = Part(wicker).Reconcile(wild, Clock.TickCount) + Part(woven).Reconcile(wild, Clock.TickCount);
            int capacity = Stock().Capacity, left = Stock().AvailableAt(Clock.TickCount);
            TestContext.WriteLine($"pond of {capacity}: wicker {Part(wicker).Held}, woven {Part(woven).Held},"
                + $" {left} left after ten days, {took} taken");
            Assert.AreEqual(Part(wicker).Held + Part(woven).Held, took, "both traps drew from the one reconciliation");
            Assert.LessOrEqual(Part(wicker).Held, FishTrapPart.MaxHeld);
            Assert.LessOrEqual(Part(woven).Held, 2);
            Assert.GreaterOrEqual(Stock().AvailableAt(Clock.TickCount), 0, "a pond is never overdrawn");
        }
    }

    internal sealed class LateFixturePickupProbe : Part
    {
        internal Entity Fixture;
        internal Action Observe;
        internal bool Allow;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID != "AfterInventoryAction" || e.GetParameter<Entity>("Item") != Fixture) return true;
            Observe();
            if (Allow) return true;
            throw new InvalidOperationException("Interrupt the provisional fixture pickup.");
        }

    }
}
