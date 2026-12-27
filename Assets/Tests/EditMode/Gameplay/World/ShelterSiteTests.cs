using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class ShelterSiteTests : FiftyWorldFixture
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        InventoryUI ui;
        Entity paper;

        [SetUp] public void StartSite()
        {
            PackableFixtureRegistry.ResetForTests();
            for (int y = 4; y <= 16; y++)
            for (int x = 4; x <= 16; x++)
            {
                Place("Grass", x, y);
                Zone.GetCell(x, y).Explored = Zone.GetCell(x, y).IsVisible = true;
            }
            ui = new GameObject("Plan preview").AddComponent<InventoryUI>();
            ui.PlayerEntity = Actor;
            ui.CurrentZone = Zone;
            ui.EntityFactory = Factory;
        }

        [TestCase("TrailHutPlan", "4 by 4")]
        [TestCase("WorkroomPlan", "5 by 5")]
        public void TheNarrowPackSummaryKeepsBothDiagramsInFullDetails(string blueprint, string size)
        {
            var plan = Carry(blueprint);
            var section = ExamineDocumentBuilder.BuildInventory(plan, Actor).Sections.Single(s => s.Heading == UseGuides.Heading);
            Assert.That(section.OverviewText, Does.Contain(size).And.Contain("Try plan here")
                .And.Contain("back row").And.Not.Contain("#").And.Not.Contain("Door east"));
            Assert.That(section.Text, Does.Contain("Door north").And.Contain("Door east").And.Contain("# wall"));
        }

        [TearDown] public void EndSite()
        {
            if (ui != null) { ui.Close(); UnityEngine.Object.DestroyImmediate(ui.gameObject); }
            PackableFixtureRegistry.ResetForTests();
        }

        Entity Installed(string blueprint, int x, int y)
        {
            var item = Place(blueprint, x, y);
            item.AddPart(new InstallationMarkerPart { Origin = "Player" });
            item.AddPart(new InstallablePart());
            var body = item.GetPart<PhysicsPart>();
            body.Takeable = false;
            body.Solid = true;
            if (blueprint == "TimberWallPanel") item.SetTag("Wall");
            if (blueprint == "HingedTimberDoor") item.AddPart(new DoorPart { IsOpen = false });
            return item;
        }

        void Ten()
        {
            for (int x = 8; x <= 12; x++) Installed("TimberWallPanel", x, 12);
            for (int y = 8; y <= 11; y++) Installed("TimberWallPanel", 8, y);
            Installed("TimberWallPanel", 9, 8);
            for (int i = 0; i < 5; i++) Carry("TimberWallPanel");
            Carry("HingedTimberDoor"); Carry("CampBench"); Carry("CampBox");
        }

        object Field(string name) => typeof(InventoryUI).GetField(name, Hidden).GetValue(ui);
        void Run(string name, params object[] args) => typeof(InventoryUI).GetMethod(name, Hidden).Invoke(ui, args);
        string Screen() => string.Join("\n", ui.GetComponentsInChildren<SkillScreenText>(false)
            .Where(label => label.isActiveAndEnabled).Select(label => label.Content));
        int ShowRows(Entity item)
        {
            ui.Open();
            var display = InventoryScreenData.Build(Actor).Categories.SelectMany(c => c.Items).Single(i => i.Item == item);
            Run("OpenItemActionPopup", display);
            var popup = Field("_itemActionPopup");
            var actions = (IList)popup.GetType().GetField("Actions").GetValue(popup);
            return Enumerable.Range(0, actions.Count).Where(i => (string)actions[i].GetType().GetField("Label")
                .GetValue(actions[i]) == "Try plan here").DefaultIfEmpty(-1).Single();
        }

        string Start(string bp = "WorkroomPlan")
        {
            paper = Carry(bp);
            int index = ShowRows(paper);
            Assert.GreaterOrEqual(index, 0, "Try plan here must be available on a carried drawing");
            Run("ExecuteItemAction", index);
            return Screen();
        }

        string Change(int control)
        {
            Run("SiteControl", control);
            return Screen();
        }

        [Test] public void APlanPreviewsPlacementAndSketchesOnlyAnExistingRoom()
        {
            Installed("CampBox", 9, 10);
            Installed("CampBench", 10, 11);
            for (int i = 0; i < 15; ++i) Carry("TimberWallPanel");
            Carry("HingedTimberDoor");
            long before = Clock.TickCount;
            string view = Start();
            StringAssert.Contains("No extra parts needed", view);
            StringAssert.Contains("Preview only", view);
            StringAssert.Contains("Planned", view);
            StringAssert.Contains("place each part", view);
            StringAssert.Contains("built room", view);
            StringAssert.Contains("working bench", view);
            var pack = Pack.Objects.ToArray();
            StringAssert.Contains("existing room", Change(6));
            CollectionAssert.AreEqual(pack, Pack.Objects);
            Assert.IsTrue(string.IsNullOrEmpty(Sketch()));
            Assert.AreEqual(before, Clock.TickCount);
            Assert.False(Zone.GetCell(8,8).Objects.Any(e => e.HasTag("Wall")));
        }

        [Test]
        public void TenInPlacePlusFiveInThePackCompleteTheShoppingEvenWithAnotherHouseNearby()
        {
            Ten();
            Installed("TimberWallPanel", 14, 10);
            long before = Clock.TickCount;
            var view = Start();
            StringAssert.Contains("Door north", view);
            StringAssert.Contains("10 in place", view);
            StringAssert.Contains("No extra parts needed", view);
            StringAssert.Contains("Missing from pack  10 lb", paper.GetPart<ShelterPlanPart>().PackingList(Actor));
            var bag = Pack.Objects.ToArray();
            StringAssert.Contains("10 in place", Change(0));
            StringAssert.Contains("Door east", Screen());
            Change(5);
            Assert.IsNull(Field("_site"));
            Assert.True(ui.IsOpen);
            CollectionAssert.AreEqual(bag, Pack.Objects);
            Assert.AreEqual(before, Clock.TickCount);
        }

        [TestCase("TrailHutPlan", 9, 9)]
        [TestCase("WorkroomPlan", 8, 8)]
        public void RotationKeepsTheCornersAndShiftMovesOnlyThePlan(string bp, int x, int y)
        {
            Installed("TimberWallPanel", x, y);
            string first = Start(bp);
            StringAssert.Contains("1 in place", first);
            foreach (var direction in new[] { "east", "south", "west", "north" })
            {
                var rotated = Change(0);
                StringAssert.Contains("Door " + direction, rotated);
                StringAssert.Contains("1 in place", rotated);
            }
            StringAssert.Contains("0 in place", Change(2));
            StringAssert.Contains("1 in place", Change(4));
            Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(Actor));
        }

        [TestCase("concealed")] [TestCase("unseen")] [TestCase("unexplored")]
        public void NoThroughWallSurveyOrHiddenObstacleOracle(string privacy)
        {
            var cell = Zone.GetCell(9, 8);
            if (privacy == "unseen") cell.IsVisible = false;
            if (privacy == "unexplored") cell.Explored = false;
            var before = Start();
            var piece = Installed("TimberWallPanel", 9, 8);
            if (privacy == "concealed") piece.GetPart<RenderPart>().Visible = false;
            Run("Render");
            Assert.AreEqual(before, Screen());
            if (privacy != "concealed") StringAssert.Contains("Unseen", before);
        }

        [TestCase("rock")] [TestCase("wall")] [TestCase("old-door")] [TestCase("road")]
        public void ObstructionsAreLocalAndDoNotPromiseAccess(string objectKind)
        {
            if (objectKind == "rock") Place("SandstoneWall", 10, 8);
            if (objectKind == "wall") Installed("TimberWallPanel", 10, 8);
            if (objectKind == "old-door") Installed("HingedTimberDoor", 10, 8).GetPart<DoorPart>().QuarterTurns = 1;
            if (objectKind == "road") Place("RoadStone", 10, 8);
            StringAssert.Contains("Blocked", Start());
        }

        [Test]
        public void BushIsWalkableTerrainAndDoesNotForbidAWall()
        {
            Place("Bush", 12, 11);
            var view = Start();
            StringAssert.DoesNotContain("Blocked", view);
            StringAssert.Contains("0 in place", view);
        }

        [TestCase(false)] [TestCase(true)]
        public void OnlyTheOutsideStepForTheChosenDoorMatters(bool hide)
        {
            var obstruction = Installed("TimberWallPanel", 10, 7);
            if (hide) Zone.GetCell(10, 7).IsVisible = false;
            var view = Start();
            StringAssert.Contains(hide ? "Outside step unseen" : "Outside step blocked", view);
            StringAssert.Contains("Outside step open", Change(0));
            Assert.True(obstruction.HasTag("Wall"));
        }

        [Test]
        public void ContinuousVisibleStoneCountsWithoutConsultingConcealedOccupants()
        {
            for (int x = 8; x <= 12; x++) Place("SandstoneWall", x, 12);
            var view = Start();
            StringAssert.Contains("5 stone", view);
            StringAssert.Contains("0 in place", view);
            var hidden = Place("CampBox", 9, 12);
            hidden.GetPart<RenderPart>().Visible = false;
            Run("Render");
            Assert.AreEqual(view, Screen());
            Zone.GetCell(10, 12).IsVisible = false;
            Run("Render");
            StringAssert.DoesNotContain("5 stone", Screen());
            StringAssert.Contains("Unseen", Screen());
        }

        [TestCase("loose")] [TestCase("foreign")] [TestCase("wrong")] [TestCase("incomplete")]
        public void UnusableOrMismatchedPiecesDoNotOffsetThePurchase(string state)
        {
            var piece = Installed("TimberWallPanel", 8, 8);
            if (state == "foreign") piece.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (state == "loose") piece.GetPart<InstallablePart>().State = InstallablePart.Loose;
            if (state == "wrong") piece.Tags.Remove("Wall");
            if (state == "incomplete") piece.GetPart<PhysicsPart>().Solid = false;
            StringAssert.Contains("0 in place", Start());
        }

        [TestCase("moved")] [TestCase("dropped")] [TestCase("changed")] [TestCase("zone")]
        public void SwitchingTheReaderOrLosingThePaperClosesTheSurvey(string change)
        {
            Start();
            if (change == "moved") { Zone.RemoveEntity(Actor); Zone.AddEntity(Actor, 9, 10); }
            if (change == "dropped") Pack.RemoveObject(paper);
            if (change == "changed") { paper.RemovePart(paper.GetPart<ShelterPlanPart>()); paper.AddPart(new ShelterPlanPart()); }
            if (change == "zone") ui.CurrentZone = new Zone("elsewhere");
            Change(0);
            Assert.IsNull(Field("_site"));
            StringAssert.DoesNotContain("Door east", Screen());
        }

        [Test] public void HazardChangesTheWarningButNotThePartsList()
        {
            Ten();
            Zone.TileState.WriteCoating(9, 8, "oil", 4);
            var view = Start();
            StringAssert.Contains("Hazard", view);
            StringAssert.Contains("10 in place", view);
            StringAssert.Contains("No extra parts needed", view);
        }

        [TestCase(true)] [TestCase(false)]
        public void ThinShadeCountsBeforeAndAfterPlacement(bool inPack)
        {
            var awning = inPack ? Carry("CampAwning") : Installed("CampAwning", 11, 10);
            Assert.True(awning.ApplyEffect(new BrokenEffect()));
            var view = Start("TrailHutPlan");
            StringAssert.Contains("shade only", view);
            StringAssert.Contains(inPack ? "0 in place" : "1 in place", view);
        }

        [TestCase("CampAwning", false)] [TestCase("CampAwning", true)]
        [TestCase("CampBox", false)] [TestCase("CampBox", true)]
        public void HousingSketchWarningsUseRemainingPositions(string bp, bool firstAlreadyHere)
        {
            paper = Carry("WorkroomPlan");
            bool shade = bp == "CampAwning";
            paper.GetPart<ShelterPlanPart>().Sketch = shade ? TwoBox.Replace('B', 'A') : TwoBox;
            if (firstAlreadyHere) Installed(bp, 9, 10);
            Carry(bp);
            var spare = Carry(bp);
            if (shade) Assert.True(spare.ApplyEffect(new BrokenEffect()));
            else Assert.True(spare.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("Dagger")));
            int index = ShowRows(paper);
            Run("ExecuteItemAction", index);
            StringAssert.Contains("My sketch", Screen());
            Assert.AreEqual(!firstAlreadyHere, Screen().Contains(shade ? "shade only" : "loaded box"));
        }

        [TestCase(true)] [TestCase(false)]
        public void AnOpenThresholdCannotServeAsALanding(bool outside)
        {
            var other = Installed("HingedTimberDoor", 10, outside ? 7 : 9);
            other.GetPart<DoorPart>().IsOpen = true;
            other.GetPart<PhysicsPart>().Solid = false;
            StringAssert.Contains(outside ? "Outside step blocked" : "Blocked", Start());
            if (outside) StringAssert.Contains("Outside step open", Change(0));
        }

        [Test] public void ANewDoorNeedsBareTerrainEvenWhenAWallDoesNot()
        {
            var ground = Place("Bush", 10, 8);
            ground.SetTag("Furniture");
            StringAssert.Contains("Blocked", Start());
            StringAssert.DoesNotContain("Blocked", Change(0));
        }

        [Test] public void APanelAcrossTheEntranceIsARefitOptionNotAnotherShoppingTrip()
        {
            Ten();
            Start();
            Change(0);
            string view = Change(0);
            StringAssert.Contains("Door south", view);
            StringAssert.Contains("9 in place", view);
            StringAssert.Contains("wall at the doorway", view);
            StringAssert.DoesNotContain("Bring 1", view);
            StringAssert.Contains("Door west", Change(0));
            StringAssert.Contains("10 in place", Change(0));
        }

        const string TwoBox = "1:" + "#####" + "#oWo#" + "#BoB#" + "#ooo#" + "##D##";
        string Sketch()
        {
            var field = typeof(ShelterPlanPart).GetField("Sketch");
            Assert.NotNull(field, "A sketch belongs to the carried drawing");
            return (string)field.GetValue(paper.GetPart<ShelterPlanPart>());
        }

        (Entity bench, Entity box) Workshop()
        {
            for (int y = 8; y <= 12; y++)
            for (int x = 8; x <= 12; x++)
            {
                if (x != 8 && x != 12 && y != 8 && y != 12) continue;
                Installed(x == 10 && y == 12 ? "HingedTimberDoor" : "TimberWallPanel", x, y);
            }
            Installed("CampBox", 11, 10);
            return (Installed("CampBench", 10, 9), Installed("CampBox", 9, 10));
        }

        [TestCase("ready")] [TestCase("lifted")] [TestCase("foreign")] [TestCase("busy tile")]
        public void TheWorkshopSketchDisclosesAndLeavesMyBedrollInPlace(string state)
        {
            Workshop();
            var bed = Installed("CampBedroll", 11, 11);
            bed.GetPart<PhysicsPart>().Solid = false;
            bed.AddPart(new BedPart { Owner = state == "foreign" ? "somebody else" : Actor.ID });
            if (state == "busy tile") Installed("CampBox", 11, 11);
            Start();
            var draft = Change(6);
            if (state is "foreign" or "busy tile")
            {
                StringAssert.DoesNotContain("Save sketch", draft);
                return;
            }
            StringAssert.Contains("Save sketch", draft);
            StringAssert.Contains("Bedrolls stay off the plan", draft);
            if (state == "lifted") Zone.RemoveEntity(bed);
            var saved = Change(0);
            if (state == "lifted")
            {
                Assert.IsTrue(string.IsNullOrEmpty(Sketch()));
                StringAssert.Contains("changed", saved);
                return;
            }
            Assert.AreEqual(TwoBox, Sketch());
            Assert.AreSame(Zone.GetCell(11,11), Zone.GetEntityCell(bed));
            Assert.AreEqual(Actor.ID, bed.GetPart<BedPart>().Owner);
            Assert.False(Pack.Contains(bed));
        }

        [Test] public void HousingSketchTwoBoxesKeepTheOriginalAndTraceOnlyShape()
        {
            var (_, box) = Workshop();
            box.Properties["PersonalNote"] = "private cache";
            var original = Start();
            StringAssert.Contains("Sketch", original);
            var pack = Pack.Objects.ToArray();
            var time = Clock.TickCount;
            var draft = Change(6);
            StringAssert.Contains("Save sketch", draft);
            StringAssert.Contains("19 in place", draft);
            StringAssert.Contains("Door south", draft);
            StringAssert.DoesNotContain("private cache", draft);
            Assert.IsTrue(string.IsNullOrEmpty(Sketch()));
            Change(5);
            Assert.IsTrue(string.IsNullOrEmpty(Sketch()));
            Change(6);
            StringAssert.Contains("My sketch", Change(0));
            Assert.AreEqual(TwoBox, Sketch());
            StringAssert.Contains("Printed", Change(7));
            StringAssert.Contains("18 in place", Screen());
            StringAssert.Contains("19 in place", Change(7));
            StringAssert.Contains("Door west", Change(0));
            CollectionAssert.AreEqual(pack, Pack.Objects);
            Assert.AreEqual(time, Clock.TickCount);
            Assert.AreSame(box, Zone.GetCell(9, 10).Objects.Single(e => e.HasPart<ContainerPart>()));
        }

        [TestCase("dark")] [TestCase("hidden")] [TestCase("handed over")] [TestCase("loose")]
        [TestCase("gone")] [TestCase("broken")] [TestCase("wrong axis")] [TestCase("gap")]
        public void HousingSketchRequiresAnObservablePersonalRoomAndWorkingBench(string problem)
        {
            var (bench, box) = Workshop();
            if (problem == "dark") Zone.GetCell(8, 10).IsVisible = false;
            if (problem == "hidden") bench.GetPart<RenderPart>().Visible = false;
            if (problem == "handed over") box.GetPart<InstallationMarkerPart>().Origin = "Generated";
            if (problem == "loose") bench.GetPart<InstallablePart>().State = InstallablePart.Loose;
            if (problem == "gone") Zone.RemoveEntity(bench);
            if (problem == "broken") Assert.True(bench.ApplyEffect(new BrokenEffect()));
            if (problem == "wrong axis") Zone.GetCell(10, 12).Objects.Single(e => e.HasPart<DoorPart>()).GetPart<DoorPart>().QuarterTurns = 1;
            if (problem == "gap") Zone.RemoveEntity(Zone.GetCell(8, 8).Objects.Single(e => e.HasTag("Wall")));
            Start();
            StringAssert.DoesNotContain("Save sketch", Change(6));
            Assert.IsTrue(string.IsNullOrEmpty(Sketch()));
        }

        [TestCase("changed")] [TestCase("replace")] [TestCase("lost bench")]
        [TestCase("lost paper")] [TestCase("obscured")] [TestCase("newer")]
        public void HousingSketchRechecksTheLiveRoomAtConfirmation(string change)
        {
            var (bench, box) = Workshop();
            Start();
            StringAssert.Contains("Save sketch", Change(6));
            if (change is "changed" or "replace") Zone.RemoveEntity(box);
            if (change == "replace") Installed("CampBox", 9, 10);
            if (change == "lost bench") Zone.RemoveEntity(bench);
            if (change == "lost paper") Pack.RemoveObject(paper);
            if (change == "obscured") Zone.GetCell(8, 9).IsVisible = false;
            if (change == "newer") typeof(ShelterPlanPart).GetField("Sketch").SetValue(paper.GetPart<ShelterPlanPart>(), TwoBox.Replace("#BoB#", "#ooB#"));
            var before = Sketch();
            Change(0);
            Assert.AreEqual(before, Sketch());
        }

        [Test] public void HousingSketchCanReplaceButCancelKeepsTheFirstSide()
        {
            var (_, box) = Workshop();
            Start(); Change(6); Change(0);
            Assert.AreEqual(TwoBox, Sketch());
            Zone.RemoveEntity(box);
            StringAssert.Contains("Replace sketch", Change(6));
            Change(5);
            Assert.AreEqual(TwoBox, Sketch());
            Change(6); Change(0);
            Assert.AreEqual(TwoBox.Replace("#BoB#", "#ooB#"), Sketch());
        }

        [Test] public void NonDrawingItemsKeepOrdinaryActions() => Assert.AreEqual(-1, ShowRows(Carry("SalvagedTimber")));
    }
}
