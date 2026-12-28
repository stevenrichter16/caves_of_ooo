using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void RoadTimberDistinguishesTwoCrossingsAtTheSameCornerOfSill()
        {
            // Both walks use the same corner tile. Only the next address
            // distinguishes a northern crossing from an eastern one.
            var corner = new TravelPoint(TradeFounding.Sill, Zone.Width - 1, 0);
            var north = TravelGround.Directions.Single(d => d.exit == GroundExits.North);
            var east = TravelGround.Directions.Single(d => d.exit == GroundExits.East);
            List<TravelPoint> Via(bool northFirst)
            {
                var path = new List<TravelPoint> { corner };
                if (northFirst) path.Add(TravelPlanner.Next(corner, north));
                for (int i = 0; i <= 3 * Zone.Width; i++)
                    path.Add(TravelPlanner.Next(path.Last(), east));
                if (!northFirst) path.Add(TravelPlanner.Next(path.Last(), north));
                return path;
            }

            var back = Via(false);
            back.Reverse();
            var road = new EstablishedRoad(TradeFounding.FirstRoad, 64, WalkPlan.PolicyVersion, Via(true), back);
            Assert.True(road.Valid());
            Assert.That(RoadTimber.Directions(road), Does.Contain("north edge, at its east end")
                .And.Contain("Back by the east edge, at its north end").And.Not.Contain("both ways"));
            var same = new EstablishedRoad(TradeFounding.FirstRoad, 64, WalkPlan.PolicyVersion, Via(false), back);
            Assert.That(RoadTimber.Directions(same), Does.Contain("both ways at the east edge")
                .And.Not.Contain("north edge"));
        }

        [Test]
        public void RoadTimberGivesTheDatedRequestAndTheUsualCrossingThroughShopDialogue()
        {
            Open(64, true, 50, true, renewable: true);
            clock.AdvanceClock(100);
            Meet(service.Home);
            Assert.True(world.GetPart<EstablishedRoadPart>().TryGet(service.RoadID, out var road));
            var outside = WorldMap.FromZoneID(road.Outward.First(p => p.ZoneID != TradeFounding.Sill).ZoneID);
            var sill = WorldMap.FromZoneID(TradeFounding.Sill);
            string edge = outside.y < sill.y ? "north" : outside.y > sill.y ? "south"
                : outside.x < sill.x ? "west" : "east";
            int count = map.CachedZones.Count, cursor = service.Worker.GetPart<JourneyPart>().Cursor;
            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Conversations/Shopkeepers.json")));
            try
            {
                Assert.True(ConversationManager.StartConversation(service.Home, player));
                string Ask(string node)
                {
                    int choice = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == node);
                    Assert.True(ConversationManager.SelectChoice(choice), node);
                    return ConversationManager.CurrentText;
                }
                Ask("Roadside");
                string reply = Ask("TimberRoad");
                Assert.That(reply, Does.Contain("Day 1, Dawn").And.Contain("I asked for two")
                    .And.Contain("Day 3, Dawn").And.Contain(edge + " edge").And.Contain("boot marks")
                    .And.Not.Contain("Overworld."));
                Assert.That(Ask("TimberStand"), Does.Contain("homeward").And.Contain("world map")
                    .And.Contain("camp bench").And.Contain("two drams"));
                Assert.AreEqual(cursor, service.Worker.GetPart<JourneyPart>().Cursor);
                Assert.AreEqual(count, map.CachedZones.Count);
                Assert.AreEqual(100, clock.TickCount);
            }
            finally
            {
                ConversationManager.EndConversation();
                ConversationLoader.Reset();
            }
        }

        [Test]
        public void RoadTimberWithholdsTrafficAdviceAfterAMissedOrSuspendedRun()
        {
            Open(64, true, 50, true, renewable: true);
            string Reply() => RoadTimber.AtCounter(service.Home);
            world.GetPart<RoadWearPart>().Disabled = true;
            Assert.That(Reply(), Does.Contain("edge").And.Not.Contain("boot marks"));
            world.GetPart<JourneySchedulePart>().StopNewDepartures = true;
            Assert.That(Reply(), Does.Contain("on hold").And.Not.Contain("Day 3"));
            world.GetPart<JourneySchedulePart>().StopNewDepartures = false;
            service.Hold = ServiceHold.Passage;
            Assert.That(Reply(), Does.Contain("couldn't find a way through").And.Not.Contain("edge"));
            service.Hold = ServiceHold.Occupied;
            Assert.That(Reply(), Does.Contain("missed").And.Not.Contain("I asked").And.Not.Contain("Day 3"));
            service.Hold = ServiceHold.None;
            world.RemovePart(world.GetPart<EstablishedRoadPart>());
            Assert.That(Reply(), Does.Contain("on hold").And.Not.Contain("edge"));
        }

        [Test]
        public void RoadTimberOnlyNamesDangerWhenItPreventedTheRoadOpening()
        {
            TurnManager.World = world = new Entity { BlueprintName = "World" };
            var shop = scope.Factory.CreateEntity("Provisioner");
            Assert.True(new Zone(TradeFounding.Sill).AddEntity(shop, 4, 5));
            string reason = "RoadHold:" + TradeFounding.FirstRoad;
            world.Properties[reason] = nameof(RoadHold.Danger);
            Assert.That(RoadTimber.AtCounter(shop), Does.Contain("safe way").And.Contain("no porter")
                .And.Not.Contain("edge").And.Not.Contain("boot marks"));
            world.Properties[reason] = nameof(RoadHold.NoWalk);
            Assert.That(RoadTimber.AtCounter(shop), Does.Contain("haven't a porter").And.Not.Contain("safe way"));
        }
    }
}
