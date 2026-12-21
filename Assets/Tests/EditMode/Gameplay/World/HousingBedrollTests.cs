using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class CampKitVerbsTests
    {
        [TestCase(false)] [TestCase(true)]
        public void WovenBedExamineExplainsPlacementBeforeUseAndPersonalControlsAfter(bool installed)
        {
            RevealPanelSite();
            var roll = installed ? Standing("CampBedroll", "south") : Carry("CampBedroll");
            var document = installed
                ? ExamineDocumentBuilder.BuildWorld(roll, Zone, Zone.GetEntityCell(roll), Actor)
                : ExamineDocumentBuilder.BuildInventory(roll, Actor);
            var overview = document.Sections.Single(s => s.Heading == UseGuides.Heading).OverviewText;
            var notes = document.Sections.SingleOrDefault(s => s.Heading == UseGuides.NotesHeading);
            Assert.That(notes, Is.Not.Null);
            Assert.True(notes.DetailsOnly);
            StringAssert.DoesNotContain("hand it over", notes.Text);
            if (installed)
            {
                StringAssert.Contains("sleep", overview);
                StringAssert.Contains(WorldMenuLayout.ManageFitting, notes.Text.ToLowerInvariant());
                StringAssert.Contains("move", notes.Text);
                StringAssert.DoesNotContain("Placement needs", notes.Text);
            }
            else
            {
                StringAssert.Contains("Dropping", overview);
                StringAssert.Contains($"{PlacementCheck.EdgeCells} cells from the area edge", notes.Text);
                StringAssert.Contains($"{PlacementCheck.DoorStairReach} cells from doors, stairs and wells", notes.Text);
                StringAssert.Contains($"{PlacementCheck.ZoneCap} standing in one area", notes.Text);
            }
        }

        [Test] public void WovenBedHintsDistinguishADropAndNeverPromiseHandover()
        {
            RevealPanelSite();
            var loose = Place("CampBedroll", AX - 2, AY);
            var guide = new UseGuide();
            loose.GetPart<PackableFixturePart>().DescribeUse(null, guide);
            StringAssert.Contains("Pick it up", guide.How.Single());
            var roll = Standing("CampBedroll", "east");
            var hint = WorldMenuLayout.Target(roll, Zone.GetEntityCell(roll), Actor)
                .Single(row => WorldInteractionSystem.ToolGroupHeading(row.Command) == WorldMenuLayout.ManageFitting).Hint;
            StringAssert.DoesNotContain("hand it over", hint);
            StringAssert.Contains("name", hint);
        }

        [TestCase(2)] [TestCase(3)] [TestCase(4)]
        public void WovenBedCostsThreeCoilsEvenFromAnOlderPack(int count)
        {
            var cord = Carry("KnotflaxCord");
            cord.GetPart<PreparationRecipePart>().RecipeIds = "braid_binding,bandage";
            cord.GetPart<StackerPart>().StackCount = count;
            var row = Actions(cord).Single(a => a.Name == "weave_bedroll");
            Assert.AreEqual(count < 3, row.IsDisabled);
            Assert.AreEqual(count >= 3, Act(cord, "PrepareRecipe|weave_bedroll"));
            Assert.AreEqual(count < 3 ? count : count - 3, Count("KnotflaxCord"));
            Assert.AreEqual(count < 3 ? 0 : 1, Count("CampBedroll"));
        }

        [Test] public void WovenBedMoveReturnsTheSamePersonalRollOrRollsBack()
        {
            RevealPanelSite();
            var roll = Standing("CampBedroll", "south");
            var oldBed = roll.GetPart<BedPart>();
            var veto = new Veto { Event = "BeforeInstall" };
            roll.AddPart(veto);
            Assert.False(Act(roll, MoveTo(roll, 1, 0)));
            Assert.AreSame(oldBed, roll.GetPart<BedPart>());
            Assert.AreSame(Zone.GetCell(AX, AY + 1), Zone.GetEntityCell(roll));
            roll.RemovePart(veto);
            Assert.True(Act(roll, MoveTo(roll, 1, 0)));
            Assert.AreEqual(Actor.ID, roll.GetPart<BedPart>().Owner);
            Assert.AreSame(Zone.GetCell(AX + 1, AY + 1), Zone.GetEntityCell(roll));
            Assert.False(Pack.Objects.Contains(roll));
        }

        [Test] public void WovenBedChecksOccupancyAgainWhenAPackupStarts()
        {
            RevealPanelSite();
            var roll = Standing("CampBedroll", "south");
            var bed = roll.GetPart<BedPart>();
            string take = World(roll).Single(a => a.Name == "TakeUpFixture").Command;
            roll.AddPart(new BlockPlacement { EventName = "BeforeUninstall", Change = () => bed.Occupied = true });
            Assert.False(Act(roll, take));
            Assert.True(bed.Occupied);
            Assert.AreSame(bed, roll.GetPart<BedPart>());
            Assert.True(HeldFixtureActions.IsPlayerHeld(roll));
        }

        [Test] public void WovenBedLateArrivalCancelsPlacementWithoutLeavingABedInThePack()
        {
            RevealPanelSite();
            var roll = Carry("CampBedroll");
            var visitor = Place("Player", AX + 3, AY);
            Actor.AddPart(new BlockPlacement { EventName = "AfterInventoryAction", Change = () =>
                Assert.True(Zone.MoveEntity(visitor, AX, AY + 1)) });
            Assert.False(Act(roll, SetDownRow(roll, "south")));
            Assert.AreSame(Zone.GetCell(AX, AY + 1), Zone.GetEntityCell(visitor));
            Assert.Null(Zone.GetEntityCell(roll));
            Assert.False(roll.HasPart<BedPart>());
            Assert.True(Pack.Objects.Contains(roll));
        }

        [Test] public void WovenBedIsPersonalOnlyWhileUnfolded()
        {
            RevealPanelSite();
            var roll = Carry("CampBedroll");
            Assert.False(roll.HasPart<BedPart>());
            Assert.True(Act(roll, SetDownRow(roll, "south")));
            Assert.AreEqual(Actor.ID, roll.GetPart<BedPart>().Owner);
            Assert.False(roll.GetPart<PhysicsPart>().Takeable);
            Assert.False(roll.GetPart<PhysicsPart>().Solid);
            Assert.True(World(roll).Single(a => a.Name == "Sleep").IsDisabled);
            Assert.False(World(roll).Any(a => a.Name == "HandOverFixture"));
            Assert.False(Act(roll, "HandOver|" + wildId + "|" + roll.ID));
            Assert.True(Zone.MoveEntity(Actor, AX, AY + 1));
            Assert.False(World(roll).Single(a => a.Name == "Sleep").IsDisabled);
            Clock.AdvanceClock(5730);
            Assert.True(PlayerBedService.TryAct(Actor, roll, Zone, PlayerBedService.NextBandCommand));
            Assert.AreEqual(6000, Clock.TickCount);
            Assert.False(roll.GetPart<BedPart>().Occupied);
            Assert.True(Act(roll, World(roll).Single(a => a.Name == "TakeUpFixture").Command));
            Assert.False(roll.HasPart<BedPart>());
            Assert.AreEqual(1, Pack.Objects.Count(o => o == roll));
            Assert.True(Act(roll, SetDownRow(roll, "north")));
            Assert.AreEqual(Actor.ID, roll.GetPart<BedPart>().Owner);
        }

        [TestCase("reserved")] [TestCase("visitor")] [TestCase("owner")]
        public void WovenBedNeverPacksOutFromUnderSomeone(string state)
        {
            RevealPanelSite();
            var roll = Standing("CampBedroll", "south");
            var box = Standing("CampBox", "north");
            var pack = World(box).Single(a => a.Name == "PackUpCamp").Command;
            var take = World(roll).Single(a => a.Name == "TakeUpFixture").Command;
            if (state == "reserved") roll.GetPart<BedPart>().Occupied = true;
            if (state == "owner") roll.GetPart<BedPart>().Owner = "other";
            if (state == "visitor") Place("Player", AX, AY + 1);
            Assert.False(Act(roll, take));
            Assert.False(Act(box, pack));
            Assert.False(World(roll).Any(a => !a.IsDisabled && (a.Name == "MoveFixture" || a.Name == "TakeUpFixture")));
            Assert.True(Held().Contains(roll) && Held().Contains(box));
        }

        [Test] public void WovenBedIsNeverAnIdleDestinationUnlikeAWaysiteMat()
        {
            RevealPanelSite();
            var loose = Place("CampBedroll", AX + 3, AY);
            var personal = Standing("CampBedroll", "south");
            var mat = Place("Bedroll", AX + 2, AY);
            var resident = new Entity { ID = "visitor" };
            resident.SetTag("Creature");
            resident.SetTag("AllowIdleBehavior");
            resident.AddPart(new BrainPart { CurrentZone = Zone, Rng = new System.Random(8) });
            Assert.True(Zone.AddEntity(resident, AX + 1, AY));
            Assert.Null(IdleQueryEvent.QueryOffer(loose, resident));
            Assert.Null(IdleQueryEvent.QueryOffer(personal, resident));
            Assert.NotNull(IdleQueryEvent.QueryOffer(mat, resident));
            Assert.False(World(mat).Any(a => a.Name == "TakeUpFixture"));
        }
    }
}
