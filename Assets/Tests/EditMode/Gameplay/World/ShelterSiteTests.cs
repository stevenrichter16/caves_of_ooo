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

        [Test] public void NonDrawingItemsKeepOrdinaryActions() => Assert.AreEqual(-1, ShowRows(Carry("SalvagedTimber")));
    }
}
