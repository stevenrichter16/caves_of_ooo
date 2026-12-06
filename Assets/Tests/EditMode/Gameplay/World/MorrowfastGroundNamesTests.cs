using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Breadth pass B.2 (Docs/BREADTH-PASS.md): Morrowfast stands on the Grovelands'
    /// edge, not the Stump, and its ground reads as what it shows — grove turf
    /// outdoors, a flagstone floor indoors, a house wall where a wall stands — while
    /// the blueprint (and so the voxel mapping) stays TepuiStone. Older saves are
    /// renamed when the cached zone is upgraded.
    /// </summary>
    public sealed class MorrowfastGroundNamesTests
    {
        private EntityFactory factory; private OverworldZoneManager manager; private Zone town; private MorrowfastSceneDefinition def;

        [SetUp] public void SetUp()
        {
            factory = GrovelandsCompositionTests.Factory(); manager = OverworldZoneManager.CreateDetached(factory, 64);
            town = manager.GetZone(MorrowfastSceneRuntime.ZoneID); def = MorrowfastSceneDefinition.Load();
            Assert.IsNotNull(def); Assert.IsNotNull(MorrowfastSceneRuntime.GetState(town), "the authored town is installed");
        }

        private Entity LandAt(MorrowfastSceneDefinition.CellSpec c) => town.GetCell(c.x, c.y).Objects.Single(o => o.HasTag(MorrowfastSceneRuntime.TerrainTag) && o.BlueprintName == "TepuiStone");
        private MorrowfastSceneDefinition.CellSpec First(System.Func<MorrowfastSceneDefinition.CellSpec, bool> kind) => def.cells.First(kind);

        [Test]
        public void OutdoorGround_IsGroveTurf_IndoorsFlagstone_WallsHouseWall()
        {
            var outside = LandAt(First(c => !c.water && !c.solid && !c.interior));
            Assert.AreEqual(MorrowfastSceneRuntime.GroundName, outside.GetDisplayName()); StringAssert.Contains("grass", outside.GetPart<ExaminablePart>().Text);
            var inside = LandAt(First(c => !c.water && !c.solid && c.interior));
            Assert.AreEqual(MorrowfastSceneRuntime.FloorName, inside.GetDisplayName());
            var wall = LandAt(First(c => !c.water && c.solid && c.opaque));
            Assert.AreEqual(MorrowfastSceneRuntime.WallName, wall.GetDisplayName());
        }

        [Test]
        public void NoMorrowfastLandCell_StillCallsItselfPinkStone_AndEveryOneIsStillTepuiStone()
        {
            int land = def.cells.Count(c => !c.water);
            var named = def.cells.Where(c => !c.water).Select(LandAt).ToList();
            Assert.AreEqual(land, named.Count);
            Assert.IsFalse(named.Any(e => e.GetDisplayName() == "pink stone"), "Morrowfast is not the Stump");
            Assert.IsTrue(named.All(e => e.BlueprintName == "TepuiStone"), "the voxel mapping keys on the blueprint and is untouched");
            StringAssert.DoesNotContain("stump", string.Join(" ", named.Select(e => e.GetPart<ExaminablePart>().Text)).ToLowerInvariant());
        }

        [Test]
        public void TheFellingSitesStone_IsStillPinkStone()
        {
            // Counter-check: only Morrowfast's authored terrain is renamed.
            var site = manager.GetZone(FellingSiteBuilder.ZoneID);
            Assert.IsTrue(site.GetAllEntities().Any(e => e.BlueprintName == "TepuiStone" && e.GetDisplayName() == "pink stone"));
        }

        [Test]
        public void AnOlderSave_IsRenamedWhenItsCachedTownIsUpgraded()
        {
            var cell = First(c => !c.water && !c.solid && !c.interior); var e = LandAt(cell);
            e.GetPart<RenderPart>().DisplayName = "pink stone"; e.GetPart<ExaminablePart>().Text = "old text";
            Assert.IsTrue(MorrowfastSceneRuntime.UpgradeCachedZone(town, factory));
            Assert.AreEqual(MorrowfastSceneRuntime.GroundName, LandAt(cell).GetDisplayName());
            Assert.AreEqual(MorrowfastSceneRuntime.GroundText, LandAt(cell).GetPart<ExaminablePart>().Text);
        }

        [Test]
        public void TheName_SurvivesAnEntityRoundTrip()
        {
            var e = LandAt(First(c => !c.water && !c.solid && c.interior));
            var loaded = PartRoundTripHelper.RoundTripEntity(e);
            Assert.AreEqual(MorrowfastSceneRuntime.FloorName, loaded.GetDisplayName());
        }

        [Test]
        public void SavedShopFrontsShowThePhysicalBlockerFromAnUnoccupiedPartOfItsFootprint()
        {
            manager.SetActiveZone(town);
            var player = MorrowfastTestWorld.Actor(factory, town, 35, 21);
            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var savedTown = loaded.ZoneManager.ActiveZone;
            foreach (var (id, x, y) in new[] {
                ("southwest-worktable", 34, 21), ("southern-bread-oven", 35, 22),
                ("southwest-handcart", 35, 17), ("southern-food-stall", 46, 20) })
            {
                var cell = savedTown.GetCell(x, y);
                var owner = MorrowfastSceneRuntime.FindOwner(savedTown, id);
                var anchor = savedTown.GetEntityCell(owner);
                cell.IsVisible = cell.Explored = anchor.IsVisible = anchor.Explored = true;
                Assert.AreSame(owner, MorrowfastSceneRuntime.BlockingOwner(cell));
                Assert.AreNotSame(anchor, cell);
                var look = LookQueryService.BuildSnapshot(loaded.Player, savedTown, x, y);
                Assert.AreSame(cell.GetTopVisibleObject(), look.PrimaryEntity);
                CollectionAssert.Contains(look.DetailLines, owner.GetDisplayName() + " blocks this square.");
            }

            var open = savedTown.GetCell(32, 22);
            open.IsVisible = open.Explored = true;
            Assert.IsFalse(open.BlocksMovement(loaded.Player));
            Assert.False(LookQueryService.BuildSnapshot(loaded.Player, savedTown, 32, 22).DetailLines.Any(line => line.EndsWith(" blocks this square.")));
        }

        [TestCase("southwest-worktable", 34, 21)]
        [TestCase("southwest-handcart", 35, 17)]
        public void CustomerDirectionsAreReadableOnTheSavedFixtureAndItsOuterFootprint(string id, int x, int y)
        {
            manager.SetActiveZone(town);
            var player = MorrowfastTestWorld.Actor(factory, town, 35, 21);
            var loaded = MorrowfastTestWorld.RoundTrip(manager, player, factory);
            var zone = loaded.ZoneManager.ActiveZone;
            var owner = MorrowfastSceneRuntime.FindOwner(zone, id);
            var anchor = zone.GetEntityCell(owner);
            var contact = zone.GetCell(x, y);
            anchor.IsVisible = anchor.Explored = contact.IsVisible = contact.Explored = true;

            // C on bare ground occupied by the fixture opens that owner's menu at its anchor.
            Assert.AreSame(owner, MorrowfastSceneRuntime.BlockingOwner(contact));
            var rows = CavesOfOoo.Rendering.WorldActionMenuUI.BuildStatusLinesFor(owner, anchor, zone, loaded.Player);
            string[] expected = { "To Orrit's counter on the river side", "Start on the north side of the rope shop.",
                "Take the lane west to the river.", "Follow this bank south to the paired coils." };
            CollectionAssert.IsSubsetOf(expected, rows);
            var document = ExamineDocumentBuilder.BuildWorld(owner, zone, anchor, loaded.Player);
            string full = string.Join("\n", document.Sections.Select(section => section.Text));
            string quick = owner.GetPart<ExaminablePart>().BuildWorldExamineLine(zone, anchor, loaded.Player);
            foreach (var line in expected)
            {
                StringAssert.Contains(line, full);
                StringAssert.Contains(line, quick);
                Assert.LessOrEqual(line.Length, 44, "The compact interaction menu clips longer status lines.");
            }
            foreach (var cell in new[] { anchor, contact })
                Assert.True(LookQueryService.BuildSnapshot(loaded.Player, zone, cell.X, cell.Y)
                    .DetailLines.Any(line => line.Contains("customer sign")));
        }

        [Test]
        public void CustomerDirectionsBelongOnlyToTheVisibleAuthoredShopFixture()
        {
            manager.SetActiveZone(town);
            var player = MorrowfastTestWorld.Actor(factory, town, 35, 21);
            var table = MorrowfastSceneRuntime.FindOwner(town, "southwest-worktable");
            var oven = MorrowfastSceneRuntime.FindOwner(town, "southern-bread-oven");
            var contact = town.GetCell(34, 21);
            var anchor = town.GetEntityCell(table);
            anchor.Explored = contact.Explored = anchor.IsVisible = contact.IsVisible = true;
            bool HasSign(Cell cell) => LookQueryService.BuildSnapshot(player, town, cell.X, cell.Y)
                .DetailLines.Any(line => line.Contains("customer sign"));
            Assert.True(HasSign(contact));
            var ovenCell = town.GetEntityCell(oven);
            ovenCell.IsVisible = ovenCell.Explored = true;
            Assert.False(HasSign(ovenCell));
            anchor.IsVisible = false;
            Assert.False(HasSign(contact));
            anchor.IsVisible = true;
            contact.IsVisible = false;
            Assert.False(HasSign(contact));
            contact.IsVisible = true;
            table.GetPart<RenderPart>().Visible = false;
            Assert.False(HasSign(contact));
            table.GetPart<RenderPart>().Visible = true;
            Assert.True(table.GetPart<MorrowfastPropPart>().TryRemove(player, town));
            Assert.False(HasSign(contact));
            Assert.False(HasSign(anchor));
        }

        [Test]
        public void BumpingTheDisclosedWorktableNamesItOnceAndKeepsTheMovementFree()
        {
            manager.SetActiveZone(town);
            var player = MorrowfastTestWorld.Actor(factory, town, 35, 21);
            var cell = town.GetCell(34, 21);
            var table = MorrowfastSceneRuntime.FindOwner(town, "southwest-worktable");
            var anchor = town.GetEntityCell(table);
            cell.Explored = cell.IsVisible = anchor.Explored = anchor.IsVisible = true;
            var turns = new TurnManager(); turns.AddEntity(player);
            var go = new UnityEngine.GameObject("Morrowfast blocked movement");
            go.SetActive(false);
            try
            {
                var input = go.AddComponent<CavesOfOoo.Rendering.InputHandler>();
                input.PlayerEntity = player; input.CurrentZone = town; input.TurnManager = turns;
                var step = input.GetType().GetMethod("ExecuteMovementStep", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                int tick = turns.TickCount;
                step.Invoke(input, new object[] { -1, 0 });
                Assert.That(MessageLog.GetLast(), Does.StartWith(table.GetDisplayName() + " blocks this square.")
                    .And.Contain("Orrit's sign").And.Contain("north lane west to the river").And.Contain("bank south"));
                int count = MessageLog.Count;
                step.Invoke(input, new object[] { -1, 0 });
                Assert.AreEqual(count, MessageLog.Count);
                Assert.AreEqual((35, 21), town.GetEntityPosition(player));
                Assert.AreEqual(tick, turns.TickCount);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        [Test]
        public void AnUnseenHiddenOrMovedCartDoesNotGiveAwayItsOldFootprint()
        {
            manager.SetActiveZone(town);
            var player = MorrowfastTestWorld.Actor(factory, town, 35, 16);
            var cart = MorrowfastSceneRuntime.FindOwner(town, "southwest-handcart");
            var contact = town.GetCell(35, 17);
            var anchor = town.GetEntityCell(cart);
            contact.Explored = anchor.Explored = true;
            bool NamesCart() => LookQueryService.BuildSnapshot(player, town, contact.X, contact.Y)
                .DetailLines.Contains(cart.GetDisplayName() + " blocks this square.");
            contact.IsVisible = true;
            anchor.IsVisible = false;
            Assert.False(NamesCart());
            anchor.IsVisible = true;
            contact.IsVisible = false;
            Assert.False(NamesCart());
            contact.IsVisible = true;
            cart.GetPart<RenderPart>().Visible = false;
            Assert.False(NamesCart());
            cart.GetPart<RenderPart>().Visible = true;
            Assert.True(NamesCart());
            Assert.True(town.MoveEntity(cart, 32, 22));
            Assert.IsNull(MorrowfastSceneRuntime.BlockingOwner(contact));
            Assert.False(NamesCart());
        }

        [Test]
        public void StandingOutdoors_TheCellIsDescribedAsGroveTurf()
        {
            var c = First(x => !x.water && !x.solid && !x.interior && town.GetCell(x.x, x.y).Objects.Count == 1);
            var player = factory.CreateEntity("Player"); Assert.IsTrue(town.AddEntity(player, c.x, c.y));
            Assert.AreEqual("You see the grove turf.", WorldInteractionSystem.DescribeCell(town.GetCell(c.x, c.y)));
        }
    }
}
