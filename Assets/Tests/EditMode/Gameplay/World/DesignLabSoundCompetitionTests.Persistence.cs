using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabSoundCompetitionTests
    {
        const string RestartPathVariable = "COO_SOUND_RESTART_PATH";

        GameSessionState MakeSavedCompetition()
        {
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = new Zone("Overworld.4.4.12");
            Assert.True(Zone.AddEntity(Actor, 10, 10));
            SettlementRuntime.ActiveZone = Zone;
            for (int y = 0; y < Zone.Height; y++)
            for (int x = 0; x < Zone.Width; x++)
            {
                Zone.GetCell(x, y).IsVisible = true;
                Zone.GetCell(x, y).Explored = true;
            }
            Clock.RestoreSavedState(100, true, Actor, new List<TurnManager.SavedTurnEntry>
            {
                new TurnManager.SavedTurnEntry { Entity = Actor, Energy = 1000 }
            });

            // Real finite withdrawal, followed by a paid quiet step. The saved
            // noise origin must not migrate to the player's new position.
            var source = Place("IceSheet", 10, 12);
            var scraper = Carry("Scraper");
            Assert.True(Act(scraper, "ScrapeSource"), string.Join(" | ", MessageLog.GetRecent(5)));
            Assert.AreEqual(1, Count("RimeFlake"));
            Assert.AreEqual(source.GetPart<SourceStockPart>().Capacity - 1, source.GetPart<SourceStockPart>().Available);
            Clock.EndTurn(Actor, Zone);
            Clock.ProcessUntilPlayerTurn();
            Place("HushStripLaid", 11, 10);
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Clock.EndTurn(Actor, Zone);
            Clock.ProcessUntilPlayerTurn();
            Assert.False(Clock.HasUnsettledWalkingCost);

            var first = Hunter(15, 13);
            var second = Hunter(18, 8);
            first.Properties["SoundProbeRole"] = "first";
            second.Properties["SoundProbeRole"] = "second";
            Throw();
            Tick(first);
            Assert.AreEqual(7, first.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Assert.AreEqual(8, second.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Clock.AddEntity(first);
            Clock.AddEntity(second);
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, false);
            manager.SetActiveZone(Zone);
            return GameSessionState.Capture("design-lab-sound-restart", "core-probe", manager, Clock, Actor);
        }

        static byte[] Encode(GameSessionState state)
        {
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            return stream.ToArray();
        }

        void CheckRestoredCompetition(GameSessionState state, int elapsed)
        {
            Zone = state.ZoneManager.ActiveZone;
            Actor = state.Player;
            Clock = state.TurnManager;
            SettlementRuntime.ActiveZone = Zone;
            Assert.AreEqual("Overworld.4.4.12", Zone.ZoneID);
            Assert.AreSame(Actor, Zone.GetCell(11, 10).Objects.Single(e => e.HasTag("Player")));
            var first = Zone.GetReadOnlyEntities().Single(e => e.Properties.TryGetValue("SoundProbeRole", out var role) && role == "first");
            var second = Zone.GetReadOnlyEntities().Single(e => e.Properties.TryGetValue("SoundProbeRole", out var role) && role == "second");
            var a = first.GetPart<HuntsBySoundPart>();
            var b = second.GetPart<HuntsBySoundPart>();
            Assert.AreEqual((7, 8), (a.InvestigationRemaining, b.InvestigationRemaining));
            Assert.AreEqual((14, 10, Zone.ZoneID), (a.SoundX, a.SoundY, a.SoundZoneID));
            Assert.AreEqual((a.SoundX, a.SoundY, a.SoundZoneID, a.SoundTick), (b.SoundX, b.SoundY, b.SoundZoneID, b.SoundTick));
            Assert.AreEqual(Clock.TickCount, a.SoundTick);
            Assert.AreEqual((14, 12), Zone.GetEntityPosition(first));
            Assert.AreEqual((18, 8), Zone.GetEntityPosition(second));
            Assert.AreEqual(10, Actor.IntProperties[Noise.SourceXProperty]);
            Assert.AreEqual(10, Actor.IntProperties[Noise.SourceYProperty]);
            Assert.AreEqual(Zone.ZoneID, Actor.Properties[Noise.SourceZoneProperty]);
            Assert.False(Noise.RecentAtCurrentCell(Actor, Zone, int.MaxValue));
            Assert.AreEqual(1, Count("Bone"));
            Assert.AreEqual((14, 10), Zone.GetEntityPosition(Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Bone")));
            Assert.AreEqual(1, Count("RimeFlake"));
            Assert.AreEqual(1, Count("Scraper"));
            var stock = Zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "IceSheet").GetPart<SourceStockPart>();
            Assert.AreEqual(stock.Capacity - 1, stock.Available, "Loading must not refill the harvested source.");

            // As in native activation, bind the loaded brain to its actual zone.
            // No memory fields, targets, positions or RNG state are supplied.
            first.GetPart<BrainPart>().CurrentZone = Zone;
            second.GetPart<BrainPart>().CurrentZone = Zone;
            Clock.AdvanceClock(elapsed);
            var before = Zone.GetEntityPosition(first);
            Tick(first);
            if (elapsed < HuntsBySoundPart.MaximumMemoryTicks)
            {
                Assert.AreNotEqual(before, Zone.GetEntityPosition(first));
                Assert.AreEqual(6, a.InvestigationRemaining);
                Assert.AreEqual(8, b.InvestigationRemaining);
            }
            else
            {
                Assert.AreEqual(before, Zone.GetEntityPosition(first));
                Assert.Zero(a.InvestigationRemaining);
                Tick(second);
                Assert.AreEqual((18, 8), Zone.GetEntityPosition(second));
                Assert.Zero(b.InvestigationRemaining);
            }
        }

        [TestCase(0)]
        [TestCase(79)]
        [TestCase(80)]
        public void WholeSessionLoadPreservesIndependentMemoryExpiryAndSpentStock(int elapsed)
        {
            var bytes = Encode(MakeSavedCompetition());
            using var stream = new MemoryStream(bytes);
            var restored = GameSessionState.Load(new SaveReader(stream, Factory));
            CheckRestoredCompetition(restored, elapsed);
        }

        [Test, Explicit("Core process-boundary probe; requires a new scratch output path.")]
        public void ExportSoundCompetitionForFreshProcess()
        {
            var path = Environment.GetEnvironmentVariable(RestartPathVariable);
            Assert.That(path, Is.Not.Null.And.Not.Empty);
            var bytes = Encode(MakeSavedCompetition());
            using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            using (var gzip = new GZipStream(file, CompressionMode.Compress))
                gzip.Write(bytes, 0, bytes.Length);
            File.WriteAllText(path + ".writer-pid", Process.GetCurrentProcess().Id.ToString());
            TestContext.Progress.WriteLine("Exported actual session graph in process " + Process.GetCurrentProcess().Id);
        }

        [Test, Explicit("Core process-boundary probe; requires the exported scratch save.")]
        public void ImportSoundCompetitionInFreshProcess()
        {
            var path = Environment.GetEnvironmentVariable(RestartPathVariable);
            Assert.That(path, Is.Not.Null.And.Not.Empty);
            int writerPid = int.Parse(File.ReadAllText(path + ".writer-pid"));
            Assert.AreNotEqual(writerPid, Process.GetCurrentProcess().Id, "Must run after the exporting process has exited.");
            CheckRestoredCompetition(SaveGameService.LoadState(path, Factory), 0);
            TestContext.Progress.WriteLine("Imported process " + writerPid + " save in fresh process " + Process.GetCurrentProcess().Id);
        }
    }
}
