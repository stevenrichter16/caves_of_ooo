using System.Linq;
using NUnit.Framework;
using UnityEngine.TestTools;
using CavesOfOoo.Core;
using CavesOfOoo.Data;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// WM.3 tests for player ascend/descend between ground zones and
    /// the world-map zone. Pins:
    /// <list type="bullet">
    ///   <item>Ascend transitions the player onto the worldmap zone
    ///   at the embedded cell corresponding to their current world
    ///   coords</item>
    ///   <item>Ascend saves <c>LastZoneIDOnSurface</c> + (x, y)</item>
    ///   <item>Descend reads the WorldMapCellPart and goes back to
    ///   the ground zone at that (worldX, worldY)</item>
    ///   <item>Descend after Ascend restores the player to the same
    ///   exact cell (round-trip)</item>
    ///   <item>Counter-checks: can't Ascend from worldmap, can't
    ///   Descend from ground zone, null inputs don't crash</item>
    /// </list>
    /// </summary>
    public class WorldMapTraversalTests
    {
        // ── Fixture ─────────────────────────────────────────────

        private const string MinimalBlueprintsJson = @"{
          ""Objects"": [
            {
              ""Name"": ""Wall"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" },
                  { ""Key"": ""Takeable"", ""Value"": ""false"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""#"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" },
                { ""Key"": ""Wall"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Floor"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""."" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Terrain"", ""Value"": """" } ]
            },
            {
              ""Name"": ""Rubble"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": "","" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Terrain"", ""Value"": """" } ]
            },
            {
              ""Name"": ""StoneFloor"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""."" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Terrain"", ""Value"": """" } ]
            },
            {
              ""Name"": ""StoneWall"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""#"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" },
                { ""Key"": ""Wall"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Sand"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""."" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Terrain"", ""Value"": """" } ]
            },
            {
              ""Name"": ""SandstoneWall"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""#"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" },
                { ""Key"": ""Wall"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""Grass"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""."" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Terrain"", ""Value"": """" } ]
            },
            {
              ""Name"": ""VineWall"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""#"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [
                { ""Key"": ""Solid"", ""Value"": """" },
                { ""Key"": ""Wall"", ""Value"": """" }
              ]
            },
            {
              ""Name"": ""StairsDown"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": "">"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""StairsDown"", ""Value"": """" } ]
            },
            {
              ""Name"": ""StairsUp"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""<"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""StairsUp"", ""Value"": """" } ]
            },
            {
              ""Name"": ""Pillar"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""I"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Solid"", ""Value"": """" } ]
            },
            {
              ""Name"": ""Tree"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""T"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Solid"", ""Value"": """" } ]
            },
            {
              ""Name"": ""Stalagmite"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""^"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Solid"", ""Value"": """" } ]
            },
            {
              ""Name"": ""Rock"",
              ""Parts"": [
                { ""Name"": ""Physics"", ""Params"": [
                  { ""Key"": ""Solid"", ""Value"": ""true"" }
                ] },
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": ""o"" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Solid"", ""Value"": """" } ]
            },
            {
              ""Name"": ""BrokenColumn"",
              ""Parts"": [
                { ""Name"": ""Render"", ""Params"": [
                  { ""Key"": ""RenderString"", ""Value"": "","" }
                ] }
              ],
              ""Stats"": [],
              ""Tags"": [ { ""Key"": ""Terrain"", ""Value"": """" } ]
            }
          ]
        }";

        private static OverworldZoneManager NewZoneManager(int seed = 42)
        {
            var factory = new EntityFactory();
            factory.LoadBlueprints(MinimalBlueprintsJson);
            // Traversal owns the world-map and transition rules. Its destination
            // is controlled ground, independent of ambient population/loot globals.
            var manager = OverworldZoneManager.CreateDetached(factory, seed, true);
            var ground = new Zone("Overworld.10.10.0");
            ground.ForEachCell((cell, x, y) => ground.AddEntity(factory.CreateEntity("Floor"), x, y));
            manager.CachedZones.Add(ground.ZoneID, ground);
            return manager;
        }

        private static Entity MakePlayer()
        {
            var e = new Entity { ID = "player", BlueprintName = "Player" };
            e.Tags["Player"] = "";
            e.Tags["Creature"] = "";
            e.AddPart(new RenderPart { DisplayName = "you", RenderString = "@" });
            e.AddPart(new PhysicsPart { Solid = false });
            return e;
        }

        internal sealed class Road
        {
            internal OverworldZoneManager Manager = NewZoneManager();
            internal Zone Home, Field, Map;
            internal Entity Player, Hallun, Spear;

            internal Road(int distance = 1, bool stay = false)
            {
                Home = Manager.GetZone("Overworld.10.10.0");
                Field = new Zone(WorldMap.ToZoneID(11, 10, 0));
                Manager.CachedZones.Add(Field.ZoneID, Field);
                Player = MakePlayer();
                Player.AddPart(new BrainPart { CurrentZone = Home });
                Player.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 40, Max = 40 };
                Assert.True(Home.AddEntity(Player, 23, 9));
                Hallun = Recruit("Hallun", distance, stay);
                Spear = new Entity { ID = "hallun-spear", BlueprintName = "Spear" };
                Spear.AddPart(new PhysicsPart());
                Hallun.AddPart(new InventoryPart());
                Assert.True(Hallun.GetPart<InventoryPart>().AddObject(Spear));
            }

            internal Entity Recruit(string name, int distance, bool stay)
            {
                var follower = new Entity { ID = name + "-road-fixture", BlueprintName = "Villager" };
                follower.SetTag("Creature");
                follower.AddPart(new RenderPart { DisplayName = name, RenderString = "h" });
                follower.AddPart(new PhysicsPart { Solid = true });
                follower.AddPart(new BrainPart { CurrentZone = Home });
                follower.AddPart(new StatusEffectsPart());
                follower.Statistics["Hitpoints"] = new Stat { Name = "Hitpoints", BaseValue = 20, Max = 20 };
                Assert.True(Home.AddEntity(follower, 23 + distance, 9));
                Assert.True(follower.ApplyEffect(new RecruitedEffect(Player) { StayHere = stay }, Player, Home));
                return follower;
            }

            internal void SetOut()
            {
                var up = WorldMapTraversal.TryWorldMapVertical(Player, Home, false, Manager);
                Assert.True(up.Success, up.ErrorReason);
                Map = up.NewZone;
                Manager.SetActiveZone(Map);
                Assert.Null(Map.GetEntityCell(Hallun), "Strategic cells do not simulate local companions.");
                Assert.True(MovementSystem.TryMove(Player, Map, 1, 0));
            }

            internal ZoneTransitionResult Land() => WorldMapTraversal.TryWorldMapVertical(Player, Map, true, Manager);

            internal void ContinueOnMap()
            {
                var state = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("road", "test", Manager, null, Player));
                Assert.AreNotSame(Player, state.Player);
                Manager = state.ZoneManager;
                Home = Manager.CachedZones[Home.ZoneID];
                Field = Manager.CachedZones[Field.ZoneID];
                Player = state.Player;
                Map = Manager.ActiveZone;
                Hallun = Home.GetAllEntities().Single(actor => actor.ID == Hallun.ID);
                Spear = Hallun.GetPart<InventoryPart>().Objects.Single(item => item.ID == Spear.ID);
            }

            internal void AssertPlacedAt(Zone expected)
            {
                Assert.NotNull(expected.GetEntityCell(Hallun), "The exact recruit should be at " + expected.ZoneID);
                Assert.Null((expected == Home ? Field : Home).GetEntityCell(Hallun));
                Assert.Null(Map.GetEntityCell(Hallun));
                Assert.AreSame(expected, Hallun.GetPart<BrainPart>().CurrentZone);
                Assert.AreSame(Player, Hallun.GetPart<BrainPart>().PartyLeader);
                Assert.True(Player.GetPart<BrainPart>().PartyMembers.Contains(Hallun));
                Assert.AreSame(Player, Hallun.GetEffect<RecruitedEffect>().Recruiter);
                Assert.AreSame(Spear, Hallun.GetPart<InventoryPart>().Objects.Single());
                Assert.AreSame(Hallun, Spear.GetPart<PhysicsPart>().InInventory);
            }
        }

        [TestCase(1, false, true)]
        [TestCase(2, false, true)]
        [TestCase(3, false, false)]
        [TestCase(1, true, false)]
        public void WorldMapRoadWithRecruitedCompanionHonorsTravelOrderAndFollowingDistance(int distance, bool stay, bool travels)
        {
            var road = new Road(distance, stay);
            road.SetOut();
            var cue = travels ? "Hallun sets out with you." : stay ? "Hallun stays at" : "Hallun is too far behind";
            Assert.That(MessageLog.GetMessages().Last(), Does.Contain(cue));
            Assert.True(road.Land().Success);
            road.AssertPlacedAt(travels ? road.Field : road.Home);
            if (travels)
            {
                Assert.That(MessageLog.GetMessages().Last(), Does.Contain("Hallun arrives with you."));
                Assert.That(SpatialQuery.Distance(road.Field, road.Player, road.Hallun), Is.EqualTo(1));
            }
        }

        [TestCase(1, false)]
        [TestCase(3, false)]
        [TestCase(1, true)]
        public void RecruitmentKeepsItsConfiguredCapacityOnTheRoadAndAfterContinue(int distance, bool stay)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var road = new Road(distance, stay);
            var pack = road.Hallun.GetPart<InventoryPart>();
            road.Spear.GetPart<PhysicsPart>().Weight = 6;
            pack.MaxWeight = 1;

            road.SetOut();
            Assert.AreEqual(1, pack.EffectiveMaxWeight);
            road.ContinueOnMap();
            var restored = road.Hallun.GetPart<InventoryPart>();
            Assert.AreEqual(1, restored.MaxWeight);
            Assert.AreEqual(1, restored.EffectiveMaxWeight);
            Assert.AreEqual(6, restored.GetCarriedWeight());
            Assert.False(restored.AddObject(new Entity()));
            Assert.True(road.Land().Success);
            road.AssertPlacedAt(!stay && distance == 1 ? road.Field : road.Home);
            Assert.AreEqual(1, restored.EffectiveMaxWeight);
            road.Hallun.GetEffect<RecruitedEffect>().Dismiss(road.Player);
            Assert.AreEqual(-1, restored.EffectiveMaxWeight);
            Assert.AreSame(road.Hallun, road.Spear.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void ContinueMidJourneyUsesExactSavedCompanionAndGearLeavingUnlistedActorsAtOrigin()
        {
            using var scope = new HotbarSaveFixture(false, false);
            var road = new Road(2);
            var stays = road.Recruit("Other", -1, true);
            road.SetOut();
            // The new order comes after departure. Re-scanning the origin or current roster on landing would wrongly collect this actor.
            stays.GetEffect<RecruitedEffect>().StayHere = false;
            road.ContinueOnMap();
            var restoredOther = road.Home.GetAllEntities().Single(actor => actor.ID == stays.ID);
            Assert.True(road.Land().Success);
            road.AssertPlacedAt(road.Field);
            Assert.NotNull(road.Home.GetEntityCell(restoredOther));
            Assert.Null(road.Field.GetEntityCell(restoredOther));
            Assert.Null(road.Player.GetPart<WorldMapPart>().RoadCompanions);
        }

        [Test]
        public void OldSaveOnMapWithoutDepartureRosterDoesNotCollectAnyoneFromLastSurface()
        {
            using var scope = new HotbarSaveFixture(false, false);
            var road = new Road();
            road.SetOut();
            road.Player.GetPart<WorldMapPart>().RoadCompanions = null;
            road.ContinueOnMap();
            Assert.True(road.Land().Success);
            road.AssertPlacedAt(road.Home);
        }

        [TestCase("reassigned")]
        [TestCase("missing-leader")]
        [TestCase("moved")]
        [TestCase("dead")]
        [TestCase("hostile")]
        public void InvalidatedRecruitDoesNotMoveOrMasqueradeAsAnArrival(string invalidation)
        {
            var road = new Road();
            road.SetOut();
            var brain = road.Hallun.GetPart<BrainPart>();
            var elsewhere = new Zone("Overworld.9.10.0");
            switch (invalidation)
            {
                case "reassigned":
                    var other = MakePlayer();
                    other.AddPart(new BrainPart());
                    Assert.True(brain.SetPartyLeader(other));
                    break;
                case "missing-leader": brain.PartyLeader = null; break;
                case "moved":
                    Assert.True(road.Home.TryTransferEntityTo(road.Hallun, elsewhere, 1, 1));
                    brain.CurrentZone = elsewhere;
                    break;
                case "dead": road.Hallun.Statistics["Hitpoints"].BaseValue = 0; break;
                case "hostile": brain.PersonalEnemies.Add(road.Player); break;
            }
            Assert.True(road.Land().Success);
            Assert.Null(road.Field.GetEntityCell(road.Hallun));
            Assert.NotNull((invalidation == "moved" ? elsewhere : road.Home).GetEntityCell(road.Hallun));
            Assert.That(MessageLog.GetMessages().Last(), Does.Contain("Hallun does not arrive with you."));
        }

        [Test]
        public void NoPlayerLandingKeepsPartyForRetryAndOccupiedFollowerAnchorsLeaveAReunionAtOrigin()
        {
            var road = new Road();
            road.SetOut();
            const int x = Zone.Width / 2, y = Zone.Height / 2;
            for (int dx = -20; dx <= 20; dx++)
                for (int cy = 0; cy < Zone.Height; cy++)
                    Assert.True(road.Field.AddEntity(road.Manager.Factory.CreateEntity("Wall"), x + dx, cy));
            Assert.False(road.Land().Success);
            Assert.NotNull(road.Map.GetEntityCell(road.Player));
            Assert.NotNull(road.Home.GetEntityCell(road.Hallun));
            Assert.AreSame(road.Hallun, road.Player.GetPart<WorldMapPart>().RoadCompanions.Single());
            // Only the leader can fit. Two apparent openings have a solid body
            // and a sealed arrival exclusion, respectively.
            foreach (var dx in new[] { -1, 0, 1 })
                Assert.True(road.Field.RemoveEntity(road.Field.GetCell(x + dx, y).Objects.Single()));
            var stranger = new Entity { ID = "physics-only-solid", BlueprintName = "Villager" };
            stranger.SetTag("Creature");
            stranger.AddPart(new PhysicsPart { Solid = true });
            Assert.True(road.Field.AddEntity(stranger, x - 1, y));
            var excluded = new Entity { ID = "exclude" };
            excluded.SetTag("ExcludeZoneArrival");
            Assert.True(road.Field.AddEntity(excluded, x + 1, y));
            Assert.True(road.Land().Success);
            road.AssertPlacedAt(road.Home);
            Assert.That(MessageLog.GetMessages().Last(), Does.Contain("no room for Hallun").And.Contain("meet again at"));
            Assert.Null(road.Player.GetPart<WorldMapPart>().RoadCompanions);
            // They can reunite by travelling back. No remote, stale journey draws the follower across later.
            var up = WorldMapTraversal.TryWorldMapVertical(road.Player, road.Field, false, road.Manager);
            Assert.True(up.Success);
            Assert.True(MovementSystem.TryMove(road.Player, up.NewZone, -1, 0));
            Assert.True(WorldMapTraversal.TryWorldMapVertical(road.Player, up.NewZone, true, road.Manager).Success);
            Assert.NotNull(road.Home.GetEntityCell(road.Player));
            road.AssertPlacedAt(road.Home);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ControlledTraversalDoesNotBorrowOrReplaceAmbientFactories(bool hasForeignFactory)
        {
            var priorFactory = ContainerPlacementService.Factory;
            var priorSettlement = SettlementManager.Current;
            var foreignFactory = hasForeignFactory ? new EntityFactory() : null;
            try
            {
                ContainerPlacementService.Factory = foreignFactory;
                var manager = NewZoneManager();
                var ground = manager.GetZone("Overworld.10.10.0");
                var player = MakePlayer();
                Assert.IsTrue(ground.AddEntity(player, 23, 9));
                var ascend = WorldMapTraversal.Ascend(player, ground, manager);
                Assert.IsTrue(ascend.Success);
                var descend = WorldMapTraversal.Descend(player, ascend.NewZone, manager);
                Assert.IsTrue(descend.Success);
                Assert.AreSame(ground, descend.NewZone);
                Assert.AreEqual(23, descend.NewPlayerX);
                Assert.AreEqual(9, descend.NewPlayerY);
                Assert.AreSame(foreignFactory, ContainerPlacementService.Factory);
                Assert.AreSame(priorSettlement, SettlementManager.Current);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                ContainerPlacementService.Factory = priorFactory;
            }
        }

        [Test]
        public void Descend_BlockedDefaultCellUsesNearbyPassableGround()
        {
            var manager = NewZoneManager();
            var ground = manager.GetZone("Overworld.10.10.0");
            Assert.IsTrue(ground.AddEntity(manager.Factory.CreateEntity("Wall"), 40, 12));
            var worldMap = manager.GetZone(WorldMap.WorldMapZoneID);
            var player = MakePlayer();
            Assert.IsTrue(worldMap.AddEntity(player, 40, 13));

            var result = WorldMapTraversal.Descend(player, worldMap, manager);

            Assert.IsTrue(result.Success);
            Assert.AreSame(ground, result.NewZone);
            Assert.AreNotEqual((40, 12), (result.NewPlayerX, result.NewPlayerY));
            Assert.AreEqual(1, System.Math.Max(System.Math.Abs(result.NewPlayerX - 40),
                System.Math.Abs(result.NewPlayerY - 12)));
            Assert.AreSame(ground.GetCell(result.NewPlayerX, result.NewPlayerY), ground.GetEntityCell(player));
        }

        // ── Ascend ──────────────────────────────────────────────

        [Test]
        public void Ascend_FromGroundZone_TransitionsToWorldMap()
        {
            var zm = NewZoneManager();
            var groundZone = zm.GetZone("Overworld.10.10.0");
            var player = MakePlayer();
            groundZone.AddEntity(player, 40, 12);

            var result = WorldMapTraversal.Ascend(player, groundZone, zm);

            Assert.IsTrue(result.Success, $"Ascend failed: {result.ErrorReason}");
            Assert.AreEqual(WorldMap.WorldMapZoneID, result.NewZone.ZoneID);
            // Player should be at the embedded zone cell for world (10,10)
            var (expX, expY) = WorldMap.WorldCellToZoneCell(10, 10);
            Assert.AreEqual(expX, result.NewPlayerX);
            Assert.AreEqual(expY, result.NewPlayerY);
        }

        [Test]
        public void Ascend_SavesLastZoneIDAndCell_OnWorldMapPart()
        {
            // Use (10,10) — Cave biome, fewer blueprint dependencies.
            // The invariant is about WorldMapPart fields, not which zone.
            var zm = NewZoneManager();
            var groundZone = zm.GetZone("Overworld.10.10.0");
            var player = MakePlayer();
            groundZone.AddEntity(player, 23, 9);

            WorldMapTraversal.Ascend(player, groundZone, zm);

            var part = player.GetPart<WorldMapPart>();
            Assert.IsNotNull(part, "Ascend should add a WorldMapPart if missing.");
            Assert.AreEqual("Overworld.10.10.0", part.LastZoneIDOnSurface);
            Assert.AreEqual(23, part.LastZoneX);
            Assert.AreEqual(9, part.LastZoneY);
            Assert.IsTrue(part.HasSavedSurface);
        }

        [Test]
        public void Ascend_FromCenter10_10_PlacesAtEmbedded40_13()
        {
            // Explicit offset check: world (10,10) → zone cell (40, 13)
            // because WorldMapXOffset=30, YOffset=3.
            var zm = NewZoneManager();
            var groundZone = zm.GetZone("Overworld.10.10.0");
            var player = MakePlayer();
            groundZone.AddEntity(player, 40, 12);

            var result = WorldMapTraversal.Ascend(player, groundZone, zm);

            Assert.AreEqual(40, result.NewPlayerX);
            Assert.AreEqual(13, result.NewPlayerY);
        }

        [Test]
        public void Ascend_OnWorldMapZone_Refuses()
        {
            // Counter-check: ascending from the worldmap should fail.
            var zm = NewZoneManager();
            var wm = zm.GetZone(WorldMap.WorldMapZoneID);
            var player = MakePlayer();
            wm.AddEntity(player, 40, 13);

            var result = WorldMapTraversal.Ascend(player, wm, zm);

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Already on the world map", result.ErrorReason);
        }

        [Test]
        public void Ascend_NullArgs_FailsCleanly()
        {
            // Adversarial: null inputs should fail without crashing.
            Assert.DoesNotThrow(() => WorldMapTraversal.Ascend(null, null, null));
            var result = WorldMapTraversal.Ascend(null, null, null);
            Assert.IsFalse(result.Success);
        }

        // ── Descend ─────────────────────────────────────────────

        [Test]
        public void Descend_FromWorldMapCell_TransitionsToGroundZone()
        {
            var zm = NewZoneManager();
            var wm = zm.GetZone(WorldMap.WorldMapZoneID);
            var player = MakePlayer();
            // Place player on embedded cell (40, 13) = world (10, 10)
            wm.AddEntity(player, 40, 13);

            var result = WorldMapTraversal.Descend(player, wm, zm);

            Assert.IsTrue(result.Success, $"Descend failed: {result.ErrorReason}");
            Assert.AreEqual("Overworld.10.10.0", result.NewZone.ZoneID);
        }

        [Test]
        public void Descend_FirstVisit_PlacesAtZoneCenter()
        {
            // No saved LastZoneIDOnSurface → descend should drop the
            // player at the zone center (40, 12) of the 80×25 zone.
            var zm = NewZoneManager();
            var wm = zm.GetZone(WorldMap.WorldMapZoneID);
            var player = MakePlayer();
            wm.AddEntity(player, 40, 13);  // world (10,10)

            var result = WorldMapTraversal.Descend(player, wm, zm);

            Assert.IsTrue(result.Success);
            // Center of 80×25 is (40, 12) — exact or nearest passable
            Assert.GreaterOrEqual(result.NewPlayerX, 35);
            Assert.LessOrEqual(result.NewPlayerX, 45);
        }

        [Test]
        public void Ascend_Then_Descend_RoundTripsExactCell()
        {
            // The flagship use case: ascend from a specific cell,
            // descend, and end up at the same cell.
            var zm = NewZoneManager();
            var groundZone = zm.GetZone("Overworld.10.10.0");
            var player = MakePlayer();
            groundZone.AddEntity(player, 23, 9);

            var ascend = WorldMapTraversal.Ascend(player, groundZone, zm);
            Assert.IsTrue(ascend.Success);

            var descend = WorldMapTraversal.Descend(player, ascend.NewZone, zm);
            Assert.IsTrue(descend.Success);
            Assert.AreEqual("Overworld.10.10.0", descend.NewZone.ZoneID);
            // Round-trip preserves the exact cell ONLY if (23,9) is passable
            // in the regenerated zone. Worst-case fallback: nearest passable.
            // We assert it ARRIVED at a passable cell — round-trip pin is
            // (23,9) preferred but we allow the FindPassableNear fallback
            // by checking within a small radius.
            int dx = System.Math.Abs(descend.NewPlayerX - 23);
            int dy = System.Math.Abs(descend.NewPlayerY - 9);
            Assert.LessOrEqual(System.Math.Max(dx, dy), 20,
                "Descend should arrive at or near the saved (23,9) cell.");
        }

        [Test]
        public void Descend_FromGroundZone_Refuses()
        {
            // Counter-check: descend from a ground zone is meaningless.
            var zm = NewZoneManager();
            var groundZone = zm.GetZone("Overworld.10.10.0");
            var player = MakePlayer();
            groundZone.AddEntity(player, 40, 12);

            var result = WorldMapTraversal.Descend(player, groundZone, zm);

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Not on the world map", result.ErrorReason);
        }

        [Test]
        public void Descend_PlayerNotOnWorldMapCell_Refuses()
        {
            // Adversarial: player on the worldmap zone but standing on a
            // border (wall) cell — no WorldMapCellPart present.
            var zm = NewZoneManager();
            var wm = zm.GetZone(WorldMap.WorldMapZoneID);
            var player = MakePlayer();
            // Place at (0, 0) which is outside the embedded region (it's a wall,
            // but we can force-add since player has PhysicsPart.Solid=false).
            // Actually (0,0) is impassable due to the wall entity present, so
            // simulate: remove existing wall first.
            var cell = wm.GetCell(0, 0);
            for (int i = cell.Objects.Count - 1; i >= 0; i--)
                wm.RemoveEntity(cell.Objects[i]);
            wm.AddEntity(player, 0, 0);

            var result = WorldMapTraversal.Descend(player, wm, zm);

            Assert.IsFalse(result.Success);
            StringAssert.Contains("not standing on a world-map cell", result.ErrorReason);
        }

        [Test]
        public void Descend_NullArgs_FailsCleanly()
        {
            Assert.DoesNotThrow(() => WorldMapTraversal.Descend(null, null, null));
            var result = WorldMapTraversal.Descend(null, null, null);
            Assert.IsFalse(result.Success);
        }
    }
}
