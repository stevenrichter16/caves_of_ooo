using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;

namespace CavesOfOoo.Tests
{
    // End-to-end: an ordinary player step off the edge of a village zone adds the
    // departure cue to the world log, through the real InputHandler + transition.
    public sealed class ZoneDepartureIntegrationTests : FiftyWorldFixture
    {
        static void Step(InputHandler input, int dx, int dy)
            => typeof(InputHandler).GetMethod("ExecuteMovementStep", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(input, new object[] { dx, dy });

        // Build a village zone at an overworld cell, place the player on its north
        // edge with walkable ground across the boundary, and return the pieces the
        // InputHandler needs. poiName null means the source cell has no POI (wild).
        (Zone village, Zone destination, ZoneManager manager, WorldMap map) EdgeScene(int wx, int wy, string poiName, bool spreadNoSite = false)
        {
            Zone.RemoveEntity(Actor);
            var village = new Zone(WorldMap.ToZoneID(wx, wy, 0));
            var map = new WorldMap(144);
            if (poiName != null)
                map.SetPOI(wx, wy, new PointOfInterest(POIType.Village, poiName));
            if (spreadNoSite) { map.Tiles[wx, wy] = BiomeType.Spread; map.SetPOI(wx, wy, null); }
            var destination = new Zone(WorldMap.GetAdjacentZoneID(village.ZoneID, 0, -1));
            const int ax = 40, ay = 0;
            Assert.True(village.AddEntity(Actor, ax, ay));
            Assert.True(village.AddEntity(Factory.CreateEntity("Grass"), ax, ay));
            var arrival = ZoneTransitionSystem.GetArrivalPosition(TransitionDirection.North, ax, ay);
            Assert.True(destination.AddEntity(Factory.CreateEntity("Grass"), arrival.x, arrival.y));
            var manager = new ZoneManager(Factory, 144);
            manager.CachedZones[village.ZoneID] = village;
            manager.CachedZones[destination.ZoneID] = destination;
            manager.SetActiveZone(village);
            SettlementRuntime.ActiveZone = village;
            return (village, destination, manager, map);
        }

        void Cross(string poiName, System.Action<string[], string> check, int wx = 3, int wy = 6, bool spreadNoSite = false)
        {
            var (village, destination, manager, map) = EdgeScene(wx, wy, poiName, spreadNoSite);
            using (new NewGameSaveFixture())
            {
                Clock.AddEntity(Actor);
                Clock.ProcessUntilPlayerTurn();
                var go = new GameObject("zone departure integration");
                go.SetActive(false);
                try
                {
                    var input = go.AddComponent<InputHandler>();
                    input.PlayerEntity = Actor; input.CurrentZone = village; input.ZoneManager = manager;
                    input.WorldMap = map; input.TurnManager = Clock;
                    MessageLog.Clear();
                    Step(input, 0, -1); // one step north, off the edge
                    Assert.AreEqual(destination.ZoneID, input.CurrentZone.ZoneID, "the step should transition zones");
                    var log = MessageLog.GetAllEntries().Select(e => e.Text).ToArray();
                    check(log, string.Join(" | ", log));
                }
                finally
                {
                    Object.DestroyImmediate(go);
                    SaveGameService.FlushStableRequests();
                    SaveGameService.FlushPendingSaves();
                }
            }
        }

        [Test]
        public void SteppingOffAVillageEdgeLogsTheDeparture()
        {
            Cross("Morrowfast", (log, joined) =>
                Assert.Contains("You leave Morrowfast.", log, "expected the departure cue; log: " + joined));
        }

        // The starting glade has no map site; it still names itself on the way out.
        [Test]
        public void SteppingOffTheStartingGladeLogsTheDeparture()
        {
            Cross(null, (log, joined) =>
                Assert.Contains("You leave Gleaners' Well.", log, "expected the glade's departure cue; log: " + joined),
                11, 10, spreadNoSite: true);
        }

        // Counter-check: the same step out of open country (no POI) stays silent.
        [Test]
        public void SteppingOffWildGroundIsSilent()
        {
            Cross(null, (log, joined) =>
                Assert.IsFalse(log.Any(t => t != null && t.StartsWith("You leave")),
                    "open-country departure should be silent; log: " + joined));
        }
    }
}
