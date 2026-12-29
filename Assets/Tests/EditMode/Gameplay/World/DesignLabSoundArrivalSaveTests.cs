using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabSoundArrivalSaveTests : FiftyWorldFixture
    {
        const string RestartPathVariable = "COO_ARRIVAL_RESTART_PATH";
        [TearDown] public void ClearEffects() { AsciiFxBus.Clear(); }

        static void Tick(Entity hunter)
        {
            var turn = GameEvent.New("TakeTurn");
            try { hunter.FireEvent(turn); }
            finally { turn.Release(); }
        }

        GameSessionState Capture()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, false);
            manager.SetActiveZone(Zone);
            return GameSessionState.Capture("design-lab-arrival-save", "core-probe", manager, Clock, Actor);
        }

        static byte[] Encode(GameSessionState state)
        {
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            return stream.ToArray();
        }

        GameSessionState Reload(GameSessionState state)
        {
            using var stream = new MemoryStream(Encode(state));
            return GameSessionState.Load(new SaveReader(stream, Factory));
        }

        GameSessionState Prepare(string body, int soundY, out string hunterId, out string boneId)
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.4.4.12");
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            SettlementRuntime.ActiveZone = Zone;
            Clock.RestoreSavedState(100, true, Actor, new List<TurnManager.SavedTurnEntry>
            { new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 } });
            Actor.IntProperties.Remove(Noise.Property);
            var hunter = Factory.CreateEntity("PaleStalker");
            hunter.AddPart(new SpatialFootprintPart { CellsRaw = body });
            Assert.True(Zone.AddEntity(hunter, 16, 10));
            var brain = hunter.GetPart<BrainPart>();
            brain.CurrentZone = Zone; brain.SightRadius = 4; brain.Rng = new Random(91);
            brain.Wanders = brain.WandersRandomly = false;
            brain.SetPersonallyHostile(Actor, alertAllies: false); brain.Target = null;
            var bone = Carry("Bone");
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(bone, 16, soundY, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.True(result.ActionCommitted);
            Assert.AreEqual((16, soundY), Zone.GetEntityPosition(bone));
            Assert.AreEqual(8, hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Tick(hunter);
            Assert.AreEqual((16, soundY == 10 ? 9 : 11), Zone.GetEntityPosition(hunter));
            Assert.AreEqual(7, hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Clock.AddEntity(hunter);
            hunterId = hunter.ID; boneId = bone.ID;
            return Capture();
        }

        void Adopt(GameSessionState state)
        {
            Zone = state.ZoneManager.ActiveZone;
            Actor = state.Player;
            Clock = state.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
        }

        Entity CheckBody(string hunterId, string body, int anchorY)
        {
            var hunter = Zone.GetReadOnlyEntities().Single(e => e.ID == hunterId);
            Assert.AreEqual((16, anchorY), Zone.GetEntityPosition(hunter));
            Assert.AreEqual(body, hunter.GetPart<SpatialFootprintPart>().CellsRaw);
            var expected = body.Split(';').Select(pair => pair.Split(','))
                .Select(xy => (16 + int.Parse(xy[0]), anchorY + int.Parse(xy[1]))).ToArray();
            CollectionAssert.AreEquivalent(expected, Zone.GetOccupiedCells(hunter).Select(c => (c.X, c.Y)).ToArray());
            foreach (var cell in Zone.GetOccupiedCells(hunter)) Assert.Contains(hunter, cell.Occupants.ToArray());
            Assert.AreSame(Zone, hunter.GetPart<BrainPart>().CurrentZone,
                "The loaded brain must reference the reconstructed zone without a fixture repair.");
            Assert.Null(hunter.GetPart<BrainPart>().Target);
            return hunter;
        }

        void CheckContinuation(GameSessionState state, string body, int soundY, int finalAnchorY,
            int totalSteps, int elapsed, string hunterId, string boneId)
        {
            Adopt(state);
            Assert.AreEqual("Overworld.4.4.12", Zone.ZoneID);
            Assert.AreEqual(100, Clock.TickCount);
            int savedY = soundY == 10 ? 9 : 11;
            var hunter = CheckBody(hunterId, body, savedY);
            var hearing = hunter.GetPart<HuntsBySoundPart>();
            Assert.AreEqual((Zone.ZoneID, 16, soundY, 100, 7),
                (hearing.SoundZoneID, hearing.SoundX, hearing.SoundY, hearing.SoundTick, hearing.InvestigationRemaining));
            Assert.AreEqual((16, soundY), Zone.GetEntityPosition(Zone.GetReadOnlyEntities().Single(e => e.ID == boneId)));
            Clock.AdvanceClock(elapsed);
            if (elapsed >= HuntsBySoundPart.MaximumMemoryTicks)
            {
                Tick(hunter);
                Assert.AreEqual((16, savedY), Zone.GetEntityPosition(hunter));
            }
            else
            {
                for (int i = 1; i < totalSteps; i++)
                {
                    Tick(hunter);
                    Assert.AreEqual(i == totalSteps - 1 ? 0 : 7 - i, hearing.InvestigationRemaining);
                }
                Assert.AreEqual((16, finalAnchorY), Zone.GetEntityPosition(hunter));
                Assert.Zero(SpatialQuery.DistanceToCell(Zone, hunter, 16, soundY));
            }
            Assert.Zero(hearing.InvestigationRemaining);
            Assert.Null(hearing.SoundZoneID);
            Assert.AreEqual(-1, hearing.SoundTick);
            var settled = Zone.GetEntityPosition(hunter);
            Adopt(Reload(Capture()));
            hunter = CheckBody(hunterId, body, settled.y);
            Assert.Zero(hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Tick(hunter);
            Assert.AreEqual(settled, Zone.GetEntityPosition(hunter), "Completed or expired memory must not restart after another load.");
            Assert.AreEqual((16, soundY), Zone.GetEntityPosition(Zone.GetReadOnlyEntities().Single(e => e.ID == boneId)));
        }

        [TestCase("0,0", 14, 14, 4)]
        [TestCase("0,0;0,1;0,2", 14, 12, 2)]
        [TestCase("0,2", 14, 12, 2)]
        [TestCase("0,2", 10, 8, 2)]
        public void SessionLoadResumesUntilActualBodyArrival(string body, int soundY, int finalY, int steps)
        {
            var state = Prepare(body, soundY, out var hunterId, out var boneId);
            CheckContinuation(Reload(state), body, soundY, finalY, steps, 0, hunterId, boneId);
        }

        [TestCase(79)]
        [TestCase(80)]
        public void SessionLoadRetainsTheOriginalExpiryBoundary(int elapsed)
        {
            var state = Prepare("0,2", 14, out var hunterId, out var boneId);
            CheckContinuation(Reload(state), "0,2", 14, 12, 2, elapsed, hunterId, boneId);
        }

        [Test, Explicit("Core process-boundary probe; requires a unique scratch output path.")]
        public void ExportSoundArrivalForFreshProcess()
        {
            var path = Environment.GetEnvironmentVariable(RestartPathVariable);
            Assert.That(path, Is.Not.Null.And.Not.Empty);
            var state = Prepare("0,2", 10, out var hunterId, out var boneId);
            var bytes = Encode(state);
            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            using (var gzip = new GZipStream(file, CompressionMode.Compress)) gzip.Write(bytes, 0, bytes.Length);
            File.WriteAllLines(path + ".receipt", new[] { Process.GetCurrentProcess().Id.ToString(), hunterId, boneId });
            TestContext.Progress.WriteLine("Exported body-contact investigation from process " + Process.GetCurrentProcess().Id);
        }

        [Test, Explicit("Core process-boundary probe; requires the exported scratch save.")]
        public void ImportSoundArrivalInFreshProcess()
        {
            var path = Environment.GetEnvironmentVariable(RestartPathVariable);
            Assert.That(path, Is.Not.Null.And.Not.Empty);
            var receipt = File.ReadAllLines(path + ".receipt");
            Assert.AreNotEqual(int.Parse(receipt[0]), Process.GetCurrentProcess().Id);
            CheckContinuation(SaveGameService.LoadState(path, Factory), "0,2", 10, 8, 2, 0, receipt[1], receipt[2]);
            TestContext.Progress.WriteLine("Imported process " + receipt[0] + " save in fresh process " + Process.GetCurrentProcess().Id);
        }
    }
}
