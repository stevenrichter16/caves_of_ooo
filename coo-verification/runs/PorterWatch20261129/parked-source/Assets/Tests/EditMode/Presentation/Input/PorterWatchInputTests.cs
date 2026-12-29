using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Tests
{
    public sealed class PorterWatchInputTests : LookKeyFixture
    {
        private const string WatchCommand = "WatchPorter";
        private bool previousDevMode;

        [SetUp]
        public void EnableDevMode()
        {
            previousDevMode = DevMode.Enabled;
            DevMode.Enabled = true;
        }

        [TearDown]
        public void RestoreDevMode() => DevMode.Enabled = previousDevMode;

        private (InputHandler input, LocalPorterLedgerPart ledger) LoadedFreight()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            var marker = Item("GleanersLoadingMarker");
            var box = Item("LiningClayParcel");
            var shelf = Item("LiningClayReceivingShelf");
            var worker = Item("GleanersPorter");
            Assert.IsTrue(Zone.AddEntity(marker, 10, 11));
            Assert.IsTrue(Zone.AddEntity(box, 10, 11));
            Assert.IsTrue(Zone.AddEntity(shelf, 20, 10));
            Assert.IsTrue(Zone.AddEntity(worker, 11, 10));
            for (int x = 10; x <= 21; x++)
            {
                var cell = Zone.GetCell(x, 10);
                cell.IsVisible = cell.Explored = true;
            }
            var post = Zone.GetEntityCell(marker);
            post.IsVisible = post.Explored = true;

            var ledger = marker.GetPart<LocalPorterLedgerPart>();
            ledger.Worker = worker;
            ledger.Box = box;
            ledger.Shelf = shelf;
            worker.GetPart<LocalPorterPart>().Ledger = marker;
            worker.GetPart<BrainPart>().CurrentZone = Zone;
            TradeSystem.SetDrams(Player, 50);
            TradeSystem.SetDrams(worker, 7);
            var clay = Give(Player, "PreparedLiningClay");
            clay.GetPart<StackerPart>().StackCount = 2;
            var deposit = InventorySystem.ExecuteCommand(new PutInContainerCommand(box, clay), Player, Zone);
            Assert.IsTrue(deposit.Success, deposit.ErrorMessage);
            var actions = InventorySystem.GetActions(Player, marker);
            var hire = actions.SingleOrDefault(row => row.Command.StartsWith(LocalPorterLedgerPart.HirePrefix));
            Assert.That(hire, Is.Not.Null, actions.FirstOrDefault(row => row.IsDisabled)?.DisabledReason);
            var booking = InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(marker, hire.Command), Player, Zone);
            Assert.IsTrue(booking.Success, booking.ErrorMessage);
            Assert.IsTrue(ledger.TryAct(Zone));
            Assert.That(ledger.Phase, Is.EqualTo(LocalPorterPhase.Carrying));

            var input = Input();
            input.ZoneManager = manager;
            input.TurnManager.RestoreSavedState(100, true, Player, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Player, Energy = TurnManager.ActionThreshold },
                new TurnManager.SavedTurnEntry { Entity = worker, Energy = TurnManager.ActionThreshold },
            });
            var camera = Component<Camera>();
            camera.orthographic = true;
            input.CameraFollow = camera.gameObject.AddComponent<CameraFollow>();
            input.CameraFollow.Player = Player;
            input.CameraFollow.CurrentZone = Zone;
            input.CameraFollow.SnapToPlayer();
            input.WorldActionMenuUI = Component<WorldActionMenuUI>();
            input.WorldActionMenuUI.Tilemap = Tiles();
            input.WorldActionMenuUI.PopupCamera = OutsideCamera();
            return (input, ledger);
        }

        private static Entity Watched(InputHandler input) => (Entity)Get(input, "_watchedPorter");

        private static void WatchFrame(InputHandler input, float now) => Call(input, "HandlePorterWatchInput", now);

        private void OpenWorkerMenu(InputHandler input, Entity worker, Cell cell)
            => Call(input, "OpenWorldActionMenuFor", worker, cell, false);

        private void SelectWatch(InputHandler input, Entity worker)
        {
            OpenWorkerMenu(input, worker, Zone.GetEntityCell(worker));
            var rows = (List<InventoryAction>)Get(input.WorldActionMenuUI, "_actions");
            var index = rows.FindIndex(row => row.Command == WatchCommand && !row.IsDisabled);
            Assert.That(index, Is.GreaterThanOrEqualTo(0), "The real worker menu must offer Watch.");
            Assert.That(rows[index].Time, Is.EqualTo(ActionTime.Free));
            Set(input.WorldActionMenuUI, "_cursorIndex", index);
            Press(Key.Enter, () => Call(input, "HandleWorldActionMenuInput"));
            Release();
            Assert.That(Watched(input), Is.SameAs(worker));
        }

        [TestCase("retail")]
        [TestCase("hidden")]
        [TestCase("dead")]
        [TestCase("finished")]
        [TestCase("wrong worker")]
        public void WatchGateRejectsUnavailableWorkersWithoutTimeOrCameraChanges(string reason)
        {
            var (input, ledger) = LoadedFreight();
            var worker = ledger.Worker;
            var cell = Zone.GetEntityCell(worker);
            int before = input.TurnManager.TickCount;
            Assert.IsTrue((bool)Call(input, "CanWatchPorter", worker, cell), "The starting worker must qualify.");
            if (reason == "retail") DevMode.Enabled = false;
            if (reason == "hidden") cell.IsVisible = false;
            if (reason == "dead") worker.GetStat("Hitpoints").BaseValue = 0;
            if (reason == "finished") ledger.Phase = LocalPorterPhase.Delivered;
            if (reason == "wrong worker") ledger.Worker = Player;

            Assert.IsFalse((bool)Call(input, "CanWatchPorter", worker, cell));
            Assert.IsFalse((bool)Call(input, "TryStartPorterWatch", worker, cell));
            if (reason == "retail")
            {
                OpenWorkerMenu(input, worker, cell);
                var rows = (List<InventoryAction>)Get(input.WorldActionMenuUI, "_actions");
                Assert.That(rows.Any(row => row.Command == WatchCommand), Is.False);
            }
            Assert.That(Watched(input), Is.Null);
            Assert.IsFalse(input.CameraFollow.HasOverrideTarget);
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(before));
        }

        [Test]
        public void NativeWatchSelectionStartsPausedAndManualStepMatchesOrdinaryWait()
        {
            var (input, ledger) = LoadedFreight();
            var worker = ledger.Worker;
            int before = input.TurnManager.TickCount;
            var position = Zone.GetEntityPosition(worker);
            float now = Time.unscaledTime;
            SelectWatch(input, worker);
            Assert.IsTrue(input.CameraFollow.HasOverrideTarget);
            Assert.That(input.CameraFollow.OverrideZoneCell, Is.EqualTo(new Vector2Int(position.x, position.y)));
            WatchFrame(input, now + 5f);
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(before));
            Assert.That(Zone.GetEntityPosition(worker), Is.EqualTo(position));

            Press(Key.Period, () => WatchFrame(input, now + 6f));
            int afterStep = input.TurnManager.TickCount;
            Assert.That(afterStep, Is.GreaterThan(before));
            Assert.That(Zone.GetEntityPosition(worker), Is.EqualTo((12, 10)));
            Assert.That(input.CameraFollow.OverrideZoneCell, Is.EqualTo(new Vector2Int(12, 10)));
            Assert.That(Zone.GetEntityPosition(Player), Is.EqualTo((10, 10)));

            Press(Key.Escape, () => WatchFrame(input, now + 7f));
            Assert.That(Watched(input), Is.Null);
            Assert.IsFalse(input.CameraFollow.HasOverrideTarget);
            Assert.That(Mode(input), Is.EqualTo("Normal"));
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(afterStep));

            Set(input, "_lastWaitTime", -999f);
            Press(Key.Period, () => Tick(input));
            Assert.That(input.TurnManager.TickCount - afterStep, Is.EqualTo(afterStep - before));
            Assert.That(Zone.GetEntityPosition(worker), Is.EqualTo((13, 10)));
            Assert.That(ledger.Box.GetPart<PhysicsPart>().InInventory, Is.SameAs(worker));
        }

        [Test]
        public void WatchingAutoplayPacesOrdinaryRoundsAndStopsOnWorkerLoss()
        {
            var (input, ledger) = LoadedFreight();
            var worker = ledger.Worker;
            float now = Time.unscaledTime;
            SelectWatch(input, worker);
            int start = input.TurnManager.TickCount;

            Press(Key.Space, () => WatchFrame(input, now + 1f));
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(start));
            Release();
            WatchFrame(input, now + 1.1f);
            int afterFirstRound = input.TurnManager.TickCount;
            Assert.That(afterFirstRound, Is.EqualTo(start + 10));
            Assert.That(Zone.GetEntityPosition(worker), Is.EqualTo((12, 10)));
            WatchFrame(input, now + 2.9f);
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(afterFirstRound));
            WatchFrame(input, now + 3.2f);
            int afterSecondRound = input.TurnManager.TickCount;
            Assert.That(afterSecondRound, Is.EqualTo(afterFirstRound + 10));
            Assert.That(Zone.GetEntityPosition(worker), Is.EqualTo((13, 10)));

            Press(Key.Space, () => WatchFrame(input, now + 3.3f));
            Release();
            WatchFrame(input, now + 9f);
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(afterSecondRound));
            Assert.That(Watched(input), Is.SameAs(worker));

            Assert.IsTrue(Zone.RemoveEntity(worker));
            WatchFrame(input, now + 12f);
            Assert.That(Watched(input), Is.Null);
            Assert.IsFalse(input.CameraFollow.HasOverrideTarget);
            Assert.That(Mode(input), Is.EqualTo("Normal"));
            Assert.That(input.TurnManager.TickCount, Is.EqualTo(afterSecondRound));
            typeof(InputHandler).GetMethod("StopPorterWatch").Invoke(input, null);
            Assert.IsFalse(input.CameraFollow.HasOverrideTarget);
        }
    }
}
