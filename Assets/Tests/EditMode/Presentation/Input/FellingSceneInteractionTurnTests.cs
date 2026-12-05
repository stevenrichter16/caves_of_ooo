using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public sealed class FellingSceneInteractionTurnTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void ClearMenuChargesOneTurnOnlyWhenItActuallyClears(bool adjacent)
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            var zone = new Zone(FellingSiteBuilder.ZoneID);
            Assert.IsTrue(FellingSceneRuntime.Install(zone, factory));
            var prop = FellingSceneDefinition.Load().layers.First(layer => layer.mutable && !layer.blocksMovement);
            Entity target = FellingSceneRuntime.FindOwner(zone, prop.id);
            Assert.IsNotNull(target);
            var player = new Entity { BlueprintName = "Player" };
            player.SetTag("Player");
            player.AddPart(new RenderPart { RenderLayer = 10 });
            player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Min = 0, Max = 20 };
            player.Statistics["Speed"] = new Stat { Name = "Speed", BaseValue = 100, Min = 0, Max = 200 };
            zone.AddEntity(player, adjacent ? prop.anchorX : 0, adjacent ? prop.anchorY : 24);
            var turns = new TurnManager();
            turns.AddEntity(player); turns.ProcessUntilPlayerTurn();
            int before = turns.TickCount;
            var go = new GameObject("Felling turn test");
            try
            {
                var input = go.AddComponent<InputHandler>();
                input.PlayerEntity = player; input.CurrentZone = zone; input.TurnManager = turns;
                var action = WorldInteractionSystem.GatherActions(target, player).Single(a => a.Command == FellingScenePropPart.ClearCommand);
                var execute = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(execute);
                execute.Invoke(input, new object[] { action, target, zone.GetEntityCell(target), false });
                Assert.AreEqual(!adjacent, FellingSceneRuntime.IsPresent(zone, prop.id));
                if (adjacent) Assert.AreEqual(before + TurnManager.ActionThreshold / 100, turns.TickCount, "Successful menu clearing must spend exactly one normal-speed turn.");
                else Assert.AreEqual(before, turns.TickCount, "Rejected remote action must not spend a turn.");
                int after = turns.TickCount;
                execute.Invoke(input, new object[] { action, target, zone.GetCell(prop.anchorX, prop.anchorY), false });
                Assert.AreEqual(after, turns.TickCount, "A stale menu must not clear twice or spend another turn.");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }

    public abstract class EndingChoiceMenuFixture : ShortcutFixture
    {
        private HotbarSaveFixture scope;
        protected InputHandler input;
        protected Entity target;
        protected Cell position;
        protected int initialTick, initialEnergy;

        [SetUp]
        public void SetUpEndingMenu()
        {
            scope = new HotbarSaveFixture(true, false);
            Assert.IsTrue(Zone.RemoveEntity(Player));
            target = CreateSite();
            position = Zone.GetEntityCell(target);
            position.IsVisible = position.Explored = true;
            Assert.IsTrue(Zone.AddEntity(Player, position.X - 1, position.Y));
            StoryletPart.Current = new StoryletPart();
            StoryletPart.LocalPlayer = Player;
            NarrativeStatePart.Current = new NarrativeStatePart();
            SettlementRuntime.ActiveZone = Zone;
            input = scope.Input;
            input.PlayerEntity = Player;
            input.CurrentZone = Zone;
            input.TurnManager = new TurnManager();
            input.TurnManager.AddEntity(Player);
            input.TurnManager.ProcessUntilPlayerTurn();
            input.WorldActionMenuUI = scope.Root.AddComponent<WorldActionMenuUI>();
            input.AnnouncementUI = scope.Root.AddComponent<AnnouncementUI>();
            initialTick = input.TurnManager.TickCount;
            initialEnergy = input.TurnManager.GetEnergy(Player);
        }

        protected abstract Entity CreateSite();

        [TearDown] public void RestoreEndingMenu() => scope?.Dispose();

        protected List<InventoryAction> Rows => (List<InventoryAction>)Get(input.WorldActionMenuUI, "_actions");

        protected string Consider(string command)
        {
            State(input, "_worldActionMenuReturnState", "Normal");
            Call(input, "OpenWorldActionMenu", position.X, position.Y);
            Assert.AreSame(target, input.WorldActionMenuUI.SelectedTarget);
            int row = Rows.FindIndex(action => action.Command == command);
            Assert.That(row, Is.GreaterThanOrEqualTo(0), command);
            Set(input.WorldActionMenuUI, "_cursorIndex", row);
            Press(Key.Enter, () => Call(input, "HandleWorldActionMenuInput"));
            Assert.AreEqual("ControllerMenu", Get(input, "_inputState").ToString());
            Assert.IsTrue(input.WorldActionMenuUI.IsOpen);
            Assert.AreEqual("Leave the choice open", input.WorldActionMenuUI.HighlightedAction.Display);
            string text = string.Join(" ", (List<string>)Get(input.WorldActionMenuUI, "_statusLines"));
            StringAssert.Contains("leave it open and return", text);
            AssertUncommitted();
            return text;
        }

        protected void AssertUncommitted()
        {
            Assert.AreEqual(0, EndingSpine.Enacted(Player));
            Assert.AreEqual(0, NarrativeStatePart.Current.GetFact(EndingSpine.EndingFact));
            Assert.IsFalse(MessageLog.HasPendingAnnouncement);
            Assert.AreEqual(initialTick, input.TurnManager.TickCount);
            Assert.AreEqual(initialEnergy, input.TurnManager.GetEnergy(Player));
        }
    }

    public sealed class EndingSpineMenuTests : EndingChoiceMenuFixture
    {
        protected override Entity CreateSite()
        {
            Zone = new Zone(FellingSiteBuilder.ZoneID);
            Assert.IsTrue(FellingSceneRuntime.Install(Zone, Factory));
            return Zone.GetAllEntities().Single(entity => entity.HasPart<SeventhPositionPart>());
        }

        [TestCase(EndingSpine.StrikeCommand, Key.Enter)]
        [TestCase(EndingSpine.NameCommand, Key.Escape)]
        public void AdjacentTravelerCanReadAndLeaveWithoutSpendingOrEnacting(string command, Key leave)
        {
            string text = Consider(command);
            StringAssert.Contains(command == EndingSpine.StrikeCommand ? "far generation" : "Six begin to age", text);
            Assert.AreEqual(1, Rows.Count, "An adjacent traveler with an empty ledger may only leave.");
            Press(leave, () => Call(input, "HandleControllerMenu"));
            Assert.AreEqual("Normal", Get(input, "_inputState").ToString());
            Assert.AreSame(Zone.GetCell(position.X - 1, position.Y), Zone.GetEntityCell(Player));
            AssertUncommitted();
        }

        [TestCase(EndingSpine.StrikeCommand, EndingSpine.VesselPath)]
        [TestCase(EndingSpine.NameCommand, EndingSpine.PracticePath)]
        public void UnderfootTravelerCanDeclineThenDeliberatelyEnactOnce(string command, int expectedPath)
        {
            Assert.IsTrue(Zone.MoveEntity(Player, position.X, position.Y));
            Consider(command);
            Assert.AreEqual(2, Rows.Count, "A traveler with no open promises can either leave or enact.");
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            AssertUncommitted();

            Consider(command);
            Press(Key.DownArrow, () => Call(input, "HandleControllerMenu"));
            Assert.AreEqual(command == EndingSpine.StrikeCommand ? "Yes, bear the Strike" : "Yes, name the world",
                input.WorldActionMenuUI.HighlightedAction.Display);
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            Assert.AreEqual(expectedPath, EndingSpine.Enacted(Player));
            Assert.AreEqual(expectedPath, NarrativeStatePart.Current.GetFact(EndingSpine.EndingFact));
            Assert.IsTrue(MessageLog.HasPendingAnnouncement);
            Assert.That(input.TurnManager.TickCount, Is.GreaterThan(initialTick));
            Assert.AreEqual(initialEnergy - EndingSpine.EnactCost
                + (input.TurnManager.TickCount - initialTick) * Player.GetStatValue("Speed"),
                input.TurnManager.GetEnergy(Player), "Exactly one action was paid.");
            Call(input, "OpenWorldActionMenu", position.X, position.Y);
            Assert.IsFalse(Rows.Any(action => EndingSpine.IsWorldCommand(action.Command)));
        }

        [Test]
        public void AnOpenPromiseBarsNamingEvenIfItOpenedAfterTheCardWasRead()
        {
            Assert.IsTrue(Zone.MoveEntity(Player, position.X, position.Y));
            Consider(EndingSpine.NameCommand);
            Assert.AreEqual(2, Rows.Count);
            StoryletPart.Current.UndertakeAct("unfinished", "Return the borrowed cord");
            Press(Key.DownArrow, () => Call(input, "HandleControllerMenu"));
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            AssertUncommitted();

            Consider(EndingSpine.NameCommand);
            Assert.AreEqual(2, Rows.Count);
            StringAssert.Contains("open promises", Rows[1].Display.ToLowerInvariant());
            Press(Key.DownArrow, () => Call(input, "HandleControllerMenu"));
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            Assert.IsTrue(input.AnnouncementUI.IsOpen);
            StringAssert.Contains("Return the borrowed cord", (string)Get(input.AnnouncementUI, "_message"));
            Assert.AreEqual(ClosureState.Open, StoryletPart.Current.GetClosure("unfinished").State);
            AssertUncommitted();
        }
    }

    public sealed class RootChoiceMenuTests : EndingChoiceMenuFixture
    {
        protected override Entity CreateSite()
        {
            Zone = new Zone(RootSiteBuilder.ChamberZoneID);
            var face = Item(RootSiteBuilder.FaceBlueprint);
            face.ID = RootSiteBuilder.FaceId;
            Assert.IsTrue(Zone.AddEntity(face, RootSiteBuilder.FaceX, RootSiteBuilder.FaceY));
            return face;
        }

        [TestCase(EndingRoutes.SealCommand, "mute-stone", Key.Enter)]
        [TestCase(EndingRoutes.GatherCommand, "a cutting of the Choir", Key.Escape)]
        public void MissingMaterialsCanBeReadAndLeftQuiet(string command, string missing, Key leave)
        {
            var tepuibone = Give(Player, "Tepuibone");
            var marble = Give(Player, "MemoryMarble");
            var guide = ExamineDocumentBuilder.BuildWorld(target, Zone, position, Player).Sections
                .Single(section => section.Heading == UseGuides.Heading).Text;
            StringAssert.Contains("leave the Root quiet", guide);
            StringAssert.Contains("cutting of the Choir", guide);
            StringAssert.Contains("tepuibone, memory-marble and mute-stone", guide);
            string text = Consider(command);
            StringAssert.Contains("Missing from your pack: " + missing, text);
            StringAssert.Contains(command == EndingRoutes.SealCommand ? "nothing heals" : "separate self", text);
            Assert.AreEqual(1, Rows.Count);
            Press(leave, () => Call(input, "HandleControllerMenu"));
            Assert.AreEqual("Normal", Get(input, "_inputState").ToString());
            Assert.IsTrue(Inventory.Contains(tepuibone));
            Assert.IsTrue(Inventory.Contains(marble));
            AssertUncommitted();
            Assert.IsNull(StoryletPart.Current.GetClosure(EndingRoutes.KeepQuestId));
            Assert.IsNull(StoryletPart.Current.GetClosure(EndingRoutes.GatherQuestId));
        }

        [TestCase(EndingRoutes.SealCommand, EndingSpine.KeptPath, "Yes, seal the Root", "under three stones")]
        [TestCase(EndingRoutes.GatherCommand, EndingSpine.GatheredPath, "Yes, let the Choir in", "veined green")]
        public void CompleteMaterialsPermitLeavingOrConfirmingExactlyOnce(string command, int path, string confirmation, string aftermath)
        {
            string[] materials = command == EndingRoutes.SealCommand ? EndingRoutes.Stones : new[] { EndingRoutes.CuttingBlueprint };
            foreach (string item in materials) Give(Player, item);
            string text = Consider(command);
            StringAssert.Contains("You carry what this choice requires", text);
            Assert.AreEqual(confirmation, Rows[1].Display);
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            AssertUncommitted();
            Assert.AreEqual(materials.Length, Inventory.Objects.Count);

            Consider(command);
            Press(Key.DownArrow, () => Call(input, "HandleControllerMenu"));
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            Assert.AreEqual(path, EndingSpine.Enacted(Player));
            Assert.AreEqual(path, NarrativeStatePart.Current.GetFact(EndingSpine.EndingFact));
            Assert.IsTrue(MessageLog.HasPendingAnnouncement);
            Assert.IsEmpty(Inventory.Objects);
            Assert.AreEqual(initialEnergy - EndingSpine.EnactCost + (input.TurnManager.TickCount - initialTick)
                * Player.GetStatValue("Speed"), input.TurnManager.GetEnergy(Player));
            Assert.IsFalse(WorldInteractionSystem.GatherActions(target, Player).Any(a => EndingRoutes.IsWorldCommand(a.Command)));
            StringAssert.Contains(aftermath, target.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, position, Player));
        }

        [Test]
        public void MaterialRemovedAfterOpeningCannotBeSpentAtConfirmation()
        {
            var cutting = Give(Player, EndingRoutes.CuttingBlueprint);
            Consider(EndingRoutes.GatherCommand);
            Assert.IsTrue(Inventory.RemoveObject(cutting));
            Press(Key.DownArrow, () => Call(input, "HandleControllerMenu"));
            Press(Key.Enter, () => Call(input, "HandleControllerMenu"));
            AssertUncommitted();
        }
    }
}
