using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class FieldSiteCoverageTests : FiftyWorldFixture
    {
        const int BoxX = 11, BoxY = 10;
        const int DefenseX = 13, DefenseY = 10;
        Entity box, defense;
        FieldSitePart site;
        FieldSiteDefensePart response;

        [SetUp]
        public void InstallSiteOnVisibleGround()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.2.5.0");
            var manager = OverworldZoneManager.CreateDetached(Factory, 65, true);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            for (int x = BoxX - 3; x <= BoxX + 3; x++)
                for (int y = BoxY - 3; y <= BoxY + 3; y++)
                {
                    Place("TepuiStone", x, y);
                    var cell = Zone.GetCell(x, y);
                    cell.IsVisible = cell.Explored = true;
                }

            Assert.True(Zone.AddEntity(Actor, DefenseX - 1, DefenseY));
            defense = SetDownEast("CampBench");
            Assert.True(Zone.MoveEntity(Actor, BoxX - 1, BoxY));
            box = SetDownEast("CampBox");
            Assert.True(InventorySystem.PutInContainer(Actor, box, Carry("LakePerch")));
            site = new FieldSitePart
            {
                SiteOwner = Actor,
                GroundAnchor = Zone.GetCell(BoxX, BoxY).Objects.Single(owner => owner.HasTag("Terrain")),
                InstallationID = box.GetPart<InstallationMarkerPart>().InstallationId,
                SetTick = box.GetPart<PackableFixturePart>().SetTick,
                Defense = defense
            };
            box.AddPart(site);
            response = new FieldSiteDefensePart { Site = box, Strength = 6 };
            defense.AddPart(response);
        }

        [Test]
        public void SurveyRatesOnlyLanesInRangeOfTheExactReadyDefense()
        {
            int tick = Clock.TickCount;
            int health = box.GetPart<DestructiblePart>().HP;
            var open = ReadSurvey();
            Assert.That(open.Incomplete, Is.False);
            Assert.That(open.Contacts, Has.Length.EqualTo(8));
            Assert.That(open.Contacts.Where(lane => lane.Strength == 6).Select(lane => (lane.X, lane.Y)),
                Is.EquivalentTo(new[] { (12, 9), (12, 10), (12, 11) }));
            Assert.That(open.Weakest, Is.Zero);

            response.Strength = 5;
            Assert.That(ReadSurvey().Contacts.Single(lane => lane.X == 12 && lane.Y == 10).Strength, Is.EqualTo(5));
            response.Site = null;
            Assert.That(ReadSurvey().Contacts.All(lane => lane.Strength == 0), Is.True);
            response.Site = box;
            response.Strength = 6;
            Assert.True(defense.ForceApplyEffect(new BrokenEffect()));
            Assert.That(ReadSurvey().Contacts.All(lane => lane.Strength == 0), Is.True);
            Assert.True(defense.RemoveEffect<BrokenEffect>());
            Zone.TileState.AddCold(DefenseX, DefenseY, 1);
            Assert.That(ReadSurvey().Contacts.All(lane => lane.Strength == 0), Is.True);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
            Assert.That(box.GetPart<DestructiblePart>().HP, Is.EqualTo(health));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single().BlueprintName, Is.EqualTo("LakePerch"));
            Assert.That(site.Attempted, Is.False);
        }

        [Test]
        public void CurrentOccupantsWaterBreakableWallAndClosedDoorLeavePotentialLanes()
        {
            Place("SariSnake", 10, 9);
            Pool(4, "water", 10, 10);
            AddWall(10, 11).AddPart(new DestructiblePart { HP = 10 });
            var door = AddWall(11, 11);
            door.AddPart(new DoorPart { IsOpen = false });
            Assert.That(door.GetPart<DoorPart>().IsClosed, Is.True);

            Assert.That(ReadSurvey().Contacts, Has.Length.EqualTo(8));
        }

        [Test]
        public void OwnersMenuAndFullReaderReportTheSameWeaknessWithoutAdvancingTime()
        {
            var cell = Zone.GetEntityCell(box);
            var lines = new System.Collections.Generic.List<string>();
            int before = Clock.TickCount;

            StateReader.CollectMenuStatus(box, Zone, cell, Actor, lines);
            string summary = lines.Single(line => line.StartsWith("Frame can stop"));
            Assert.That(summary, Does.Contain("3 of 8 squares").And.Contain("Can reach NE, E, SE").And.Not.Contain("Exposed"));
            Assert.That(summary, Does.Not.Contain("/6"));
            lines.Clear();
            StateReader.Collect(box, true, Zone, cell, Actor, lines);
            string full = lines.Single(line => line.StartsWith("Frame can stop"));
            Assert.That(full, Does.StartWith(summary));
            Assert.That(full, Does.Contain("east 6/6"));
            Assert.That(full, Does.Not.Contain("Secure"));
            lines.Clear();
            StateReader.CollectMenuStatus(box, Zone, cell, defense, lines);
            StateReader.Collect(box, true, Zone, cell, defense, lines);
            Assert.That(lines, Has.None.StartsWith("Frame can stop"));
            Assert.That(Clock.TickCount, Is.EqualTo(before));
            Assert.That(site.Attempted, Is.False);
        }

        [Test]
        public void StableTerrainPinchesAnApproachButTheDiagonalCanStillTouchTheBoxWhenReached()
        {
            var north = EncloseNorthwestLane();
            Assert.That(ReadSurvey().Contacts.Any(lane => lane.X == 10 && lane.Y == 9), Is.False);

            Assert.True(Zone.RemoveEntity(north));
            Assert.That(ReadSurvey().Contacts.Any(lane => lane.X == 10 && lane.Y == 9), Is.True);
        }

        [Test]
        public void PhysicsOnlyTerrainStopsEntryButDoesNotPinchTheSameDiagonal()
        {
            EncloseNorthwestLane(solidCorner: false);
            foreach (var (x, y) in new[] { (9, 9), (10, 8) })
            {
                var cell = Zone.GetCell(x, y);
                Assert.That(cell.BlocksMovement(), Is.True);
                Assert.That(cell.IsSolid(), Is.False);
            }

            var report = ReadSurvey();
            Assert.That(report.Contacts.Any(lane => lane.X == 10 && lane.Y == 9), Is.True);
            Assert.That(report.Contacts.Any(lane => lane.X == 11 && lane.Y == 9), Is.False);
        }

        [Test]
        public void UnseenWallsCannotTellTheSurveyWhetherAVisibleLaneIsClosed()
        {
            var hiddenWall = EncloseNorthwestLane();
            Hide(10, 8);
            Hide(12, 9);
            var unseenWall = ReadSurvey();
            Assert.That(unseenWall.Incomplete, Is.True);
            Assert.That(unseenWall.Contacts.Any(lane => lane.X == 10 && lane.Y == 9), Is.True);
            Assert.That(unseenWall.Contacts.Any(lane => lane.X == 12 && lane.Y == 9), Is.False);

            Assert.True(Zone.RemoveEntity(hiddenWall));
            var unseenGap = ReadSurvey();
            Assert.That(unseenGap.Contacts, Is.EquivalentTo(unseenWall.Contacts));
            Assert.That(unseenGap.Weakest, Is.EqualTo(unseenWall.Weakest));
            Assert.That(unseenGap.Incomplete, Is.True);
        }

        [Test]
        public void ASealedSurveyHasNoObservedApproachAndNoPassingScore()
        {
            Assert.True(Zone.MoveEntity(Actor, 9, 10));
            for (int x = BoxX - 1; x <= BoxX + 1; x++)
                for (int y = BoxY - 1; y <= BoxY + 1; y++)
                    if (x != BoxX || y != BoxY) AddWall(x, y);

            var sealedSite = ReadSurvey();
            Assert.That(sealedSite.Contacts, Is.Empty);
            Assert.That(sealedSite.Weakest, Is.Null);
            Assert.That(sealedSite.Incomplete, Is.False);
        }

        Entity SetDownEast(string blueprint)
        {
            var item = Carry(blueprint);
            Assert.True(Act(item, Choice(item, "SetDown|", row => row.Display.StartsWith("set down east", System.StringComparison.Ordinal))));
            Assert.True(HeldFixtureActions.IsPlayerHeld(item));
            return item;
        }

        Entity AddWall(int x, int y, bool solidCorner = true)
        {
            var wall = new Entity { ID = $"survey-wall-{x}-{y}" };
            wall.SetTag("Terrain");
            if (solidCorner) wall.SetTag("Solid");
            wall.AddPart(new PhysicsPart { Solid = true, Takeable = false });
            wall.AddPart(new RenderPart { Visible = true });
            Assert.True(Zone.AddEntity(wall, x, y));
            return wall;
        }

        Entity EncloseNorthwestLane(bool solidCorner = true)
        {
            Assert.True(Zone.MoveEntity(Actor, 8, 10));
            AddWall(9, 9, solidCorner);
            AddWall(9, 10);
            AddWall(10, 10);
            AddWall(11, 9, solidCorner: false);
            AddWall(11, 8);
            var north = AddWall(10, 8, solidCorner);
            north.AddPart(new DestructiblePart { Indestructible = true });
            return north;
        }

        void Hide(int x, int y) => Zone.GetCell(x, y).IsVisible = Zone.GetCell(x, y).Explored = false;

        ((int X, int Y, int Strength)[] Contacts, int? Weakest, bool Incomplete) ReadSurvey()
        {
            // Let the isolated RED compile against the preceding contact-only runtime.
            var coverage = typeof(FieldSitePart).Assembly.GetType("CavesOfOoo.Core.FieldSiteCoverage");
            Assert.That(coverage, Is.Not.Null, "The field site must support a read-only coverage survey.");
            var survey = coverage.GetMethod("Survey", new[] { typeof(FieldSitePart), typeof(Zone) });
            Assert.That(survey, Is.Not.Null);
            var report = survey.Invoke(null, new object[] { site, Zone });
            Assert.That(report, Is.Not.Null, "The installed box and original ground are valid.");
            var lanes = Read<IEnumerable>(report, "Contacts").Cast<object>()
                .Select(lane => (Read<int>(lane, "X"), Read<int>(lane, "Y"), Read<int>(lane, "Strength"))).ToArray();
            return (lanes, Read<int?>(report, "WeakestStrength"), Read<bool>(report, "Incomplete"));
        }

        static T Read<T>(object value, string property)
        {
            var member = value.GetType().GetProperty(property);
            Assert.That(member, Is.Not.Null, "Missing coverage report property " + property);
            return (T)member.GetValue(value);
        }
    }
}
