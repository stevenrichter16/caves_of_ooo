using System.IO;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using Application = UnityEngine.Application;
using Random = System.Random;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// BIOME-OVERHAUL Phase A4 — rest &amp; reprieve
    /// (Docs/BIOME-OVERHAUL.md §2 A4, log in Docs/BIOME-OVERHAUL-LOG.md).
    /// Before this the game had NO recovery loop: no natural regen, no
    /// rest, beds were NPC-only ambience, the Innkeeper was mute
    /// (Innkeeper_1 was never authored), and the shrine explicitly
    /// didn't heal. Rest = full heal + the world clock advancing 60
    /// turns (relapse timers, trader restocks, and crop checks all key
    /// off TickCount — resting has a COST in world-time). User-approved
    /// model: instant, blocked when hostiles are near.
    /// </summary>
    [TestFixture]
    public class BiomeRestTests
    {
        private static EntityFactory _factory;
        private EntityFactory _savedHarvestFactory;
        private TurnManager _tm, _oldClock;
        private Zone _oldZone;

        [OneTimeSetUp]
        public void LoadBlueprintsOnce()
        {
            _factory = new EntityFactory();
            _factory.LoadBlueprints(File.ReadAllText(Path.Combine(
                Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }

        [SetUp]
        public void Setup()
        {
            _oldClock = TurnManager.Active; _oldZone = SettlementRuntime.ActiveZone;
            MessageLog.Clear();
            FactionManager.Initialize();
            _tm = new TurnManager(); // sets TurnManager.Active
        }

        [TearDown]
        public void TearDown()
        {
            FactionManager.Reset();
            SettlementRuntime.ActiveZone = _oldZone;
            typeof(TurnManager).GetProperty("Active").SetValue(null, _oldClock);
        }

        private Entity MakePlayer(Zone zone, int x, int y, int hp = 10, int maxHp = 40)
        {
            var player = new Entity { ID = "p", BlueprintName = "Player" };
            player.AddPart(new RenderPart { DisplayName = "you" });
            player.AddPart(new PhysicsPart());
            player.AddPart(new InventoryPart { MaxWeight = 500 });
            player.AddPart(new StatusEffectsPart());
            player.SetTag("Player");
            var stat = new Stat { Owner = player, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = maxHp };
            player.Statistics["Hitpoints"] = stat;
            var speed = new Stat { Owner = player, Name = "Speed", BaseValue = 100, Min = 0, Max = 200 };
            player.Statistics["Speed"] = speed;
            zone.AddEntity(player, x, y);
            return player;
        }

        private Entity AddHostile(Zone zone, int x, int y)
        {
            var marlback = _factory.CreateEntity("MarlbackScrabbler");
            zone.AddEntity(marlback, x, y);
            return marlback;
        }

        // ── 1. RestSystem core ───────────────────────────────────

        [Test]
        public void Rest_HealsToFull_AdvancesClock_EmitsDiag()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10, hp: 10, maxHp: 40);
            int clockBefore = _tm.TickCount;

            Diag.ResetAll();
            bool ok = RestSystem.TryRest(player, zone, "campfire", out string reason);

            Assert.IsTrue(ok, reason);
            Assert.AreEqual(40, player.GetStat("Hitpoints").Value, "healed to full");
            Assert.AreEqual(clockBefore + RestSystem.RestClockTurns, _tm.TickCount,
                "the world moves while you sleep");

            var records = DiagQuery.Apply(new DiagQuery.Filter
            { Category = "furniture", Kind = "Rested", Limit = 5 }).Records;
            Assert.AreEqual(1, records.Count);
            StringAssert.Contains("campfire", records[0].PayloadJson);
        }

        [TestCase(100, 0f, .85f)]
        [TestCase(150, .5f, .8425f)]
        public void Rest_OnDryGroundMatchesOrdinaryPassiveTurns(int speed, float porosity, float expected)
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            var standing = MakePlayer(new Zone("control"), 10, 10);
            foreach (var actor in new[] { player, standing })
            {
                actor.GetStat("Speed").BaseValue = speed;
                actor.AddPart(new MaterialPart { Porosity = porosity });
                var effect = new WetEffect();
                Assert.True(actor.ApplyEffect(effect));
                effect.Moisture = .91f;
            }
            int turns = RestSystem.RestClockTurns * speed / TurnManager.ActionThreshold;
            for (int i = 0; i < turns; i++) standing.FireEvent("EndTurn");
            Assert.True(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.AreEqual(expected, player.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(standing.GetEffect<WetEffect>().Moisture, player.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(60, _tm.TickCount);
            Assert.That(MessageLog.GetRecent(1).Single(), Does.Contain("You dry from 91%"));
        }

        [TestCase(0, .61f)]
        [TestCase(287, .897f)]
        [TestCase(299, .909f)]
        public void RestToBand_DriesOnlyForTheRemainingTicks(int startingTick, float expected)
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            player.ApplyEffect(new WetEffect(.91f));
            _tm.AdvanceClock(startingTick);
            Assert.True(RestSystem.TryRestUntilNextBand(player, zone, "campfire", out _));
            Assert.AreEqual(expected, player.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(300, _tm.TickCount);
        }

        [Test]
        public void Rest_ReportsRemainingTraceUntilTheFollowingRestFinishesDrying()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            var wet = new WetEffect(.061f);
            Assert.True(player.ApplyEffect(wet));
            MessageLog.Clear();
            Assert.True(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.AreSame(wet, player.GetEffect<WetEffect>());
            Assert.AreEqual(.001f, wet.Moisture, .00001f);
            StringAssert.Contains("You dry from 6% to <1% drenched.", MessageLog.GetRecent(1).Single());
            Assert.AreEqual("Soaked - <1% drenched. Heavier soaking can prevent ignition and amplify shock.", EffectDescriber.Describe(wet));
            Assert.False(MessageLog.GetRecent(10).Any(line => line.Contains("dried off")));

            Assert.True(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.IsNull(player.GetEffect<WetEffect>());
            Assert.AreEqual(1, MessageLog.GetRecent(10).Count(line => line.Contains("dried off")));
        }

        [Test]
        public void Rest_FullDryingExpiresJustTheActorWetnessAndReportsOnce()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            var wet = new WetEffect(.025f);
            var unrelated = new WellRestedEffect { Duration = 17 };
            player.ApplyEffect(unrelated);
            player.ApplyEffect(wet);
            var gear = _factory.CreateEntity("Waterskin");
            gear.ApplyEffect(new WetEffect(.8f));
            Assert.True(player.GetPart<InventoryPart>().AddObject(gear));
            MessageLog.Clear();
            Assert.True(RestSystem.TryRest(player, zone, "inn", out _));
            Assert.IsNull(player.GetEffect<WetEffect>());
            Assert.AreEqual(Effect.CAUSE_DURATION_EXPIRED, wet.LastRemovalCause);
            Assert.AreEqual(17, unrelated.Duration);
            Assert.AreEqual(.8f, gear.GetEffect<WetEffect>().Moisture, .00001f);
            var messages = MessageLog.GetRecent(10);
            Assert.AreEqual(1, messages.Count(line => line.Contains("dried off")));
            Assert.False(messages.Any(line => line.Contains("You dry ")));
        }

        [TestCase("immersed")]
        [TestCase("steam")]
        public void Rest_DoesNotProjectDryingThroughExposure(string exposure)
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            if (exposure == "immersed")
                zone.AddEntity(_factory.CreateEntity("WaterPuddle"), 10, 10);
            else
            {
                var source = new Entity { ID = "steam-source" };
                zone.AddEntity(source, 11, 10);
                source.ApplyEffect(new SteamEffect(.5f));
            }
            player.ApplyEffect(new WetEffect(.91f));
            Assert.True(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.AreEqual(.91f, player.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(60, _tm.TickCount);
        }

        [TestCase(1, "clear", .91f)]
        [TestCase(0, "clear", .85f)]
        [TestCase(-1, "clear", .85f)]
        [TestCase(0, "coating", .91f)]
        [TestCase(0, "gas", .91f)]
        public void Rest_UsesRemainingPoolVolumeAndChecksOtherExposure(int volume, string otherExposure, float expected)
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            var puddle = _factory.CreateEntity("WaterPuddle");
            Assert.True(zone.AddEntity(puddle, 10, 10));
            puddle.GetPart<LiquidPoolPart>().Volume = volume; // contact rejects all nonpositive amounts
            // Placing a pool stamps a separate coating. Start with the tile wicked
            // clear so the control measures the reservoir's own exposure.
            Assert.True(zone.TileState.RemoveCoating(10, 10, "water"));
            if (otherExposure == "coating") zone.TileState.WriteCoating(10, 10, "water", ZoneTileState.Permanent);
            if (otherExposure == "gas")
            {
                var gas = new Entity { ID = "gas" };
                gas.AddPart(new GasPoolPart());
                zone.AddEntity(gas, 10, 10);
            }
            Assert.True(player.ApplyEffect(new WetEffect(.91f)));
            Assert.True(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.AreEqual(expected, player.GetEffect<WetEffect>().Moisture, .00001f);
        }

        [Test]
        public void Rest_TransientHeatDoesNotSupplyAnEntireNightsHeat()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            player.AddPart(new ThermalPart { Temperature = 180f });
            player.ApplyEffect(new WetEffect(.91f));
            Assert.True(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.AreEqual(.85f, player.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(180f, player.GetPart<ThermalPart>().Temperature);
        }

        [TestCase("commit")]
        [TestCase("rollback")]
        [TestCase("relocated")]
        [TestCase("rewet")]
        [TestCase("frozen")]
        public void RestAtCampfire_DryingBelongsToTheCommittedUndisturbedStay(string outcome)
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            var campfire = _factory.CreateEntity("Campfire");
            zone.AddEntity(campfire, 11, 10);
            var wet = new WetEffect(.91f);
            player.ApplyEffect(wet);
            var tx = new InventoryTransaction();
            var action = GameEvent.New("InventoryAction");
            try
            {
                action.SetParameter("Command", "RestAtCampfire");
                action.SetParameter("Actor", (object)player);
                action.SetParameter("Zone", (object)zone);
                action.SetParameter("InventoryTransaction", (object)tx);
                campfire.FireEvent(action);
                Assert.True(action.Handled);
                Assert.AreEqual(.91f, wet.Moisture, .00001f);
                Assert.Zero(_tm.TickCount);
                if (outcome == "rollback") tx.Rollback();
                else
                {
                    if (outcome == "relocated") Assert.True(zone.MoveEntity(player, 12, 10));
                    if (outcome == "rewet") player.ApplyEffect(new WetEffect(.05f));
                    if (outcome == "frozen") Assert.True(player.GetPart<StatusEffectsPart>().ForceApplyEffect(new FrozenEffect(.5f)));
                    tx.Commit();
                }
                Assert.AreEqual(outcome == "rollback" ? 0 : 60, _tm.TickCount);
                float expected = outcome == "commit" ? .85f : outcome == "rewet" ? .96f : .91f;
                Assert.AreEqual(expected, wet.Moisture, .00001f);
            }
            finally { action.Release(); tx.Rollback(); }
        }

        [Test]
        public void Rest_CuresBleeding()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            player.GetPart<StatusEffectsPart>().ForceApplyEffect(new BleedingEffect());
            Assert.IsNotNull(player.GetPart<StatusEffectsPart>().GetEffect<BleedingEffect>(),
                "precondition: bleeding");

            Assert.IsTrue(RestSystem.TryRest(player, zone, "campfire", out _));
            Assert.IsNull(player.GetPart<StatusEffectsPart>().GetEffect<BleedingEffect>(),
                "bandaged up during the rest");
        }

        [Test]
        public void Rest_BlockedByNearbyHostile_NoHealNoClock_CounterCheck()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10, hp: 10, maxHp: 40);
            player.ApplyEffect(new WetEffect(.91f));
            AddHostile(zone, 12, 10); // within HostileScanRadius
            int clockBefore = _tm.TickCount;

            Diag.ResetAll();
            bool ok = RestSystem.TryRest(player, zone, "campfire", out string reason);

            Assert.IsFalse(ok);
            Assert.AreEqual(.91f, player.GetEffect<WetEffect>().Moisture, .00001f);
            Assert.AreEqual(10, player.GetStat("Hitpoints").Value, "no heal while in danger");
            Assert.AreEqual(clockBefore, _tm.TickCount, "no time passes");

            var blocked = DiagQuery.Apply(new DiagQuery.Filter
            { Category = "furniture", Kind = "RestBlocked", Limit = 5 }).Records;
            Assert.AreEqual(1, blocked.Count, "the reject path has its own diag record");
        }

        [Test]
        public void Rest_DistantHostile_DoesNotBlock()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 5, 10, hp: 10);
            AddHostile(zone, 70, 10); // far outside scan radius
            Assert.IsTrue(RestSystem.TryRest(player, zone, "campfire", out _),
                "a monster on the far side of the zone is not 'nearby'");
        }

        // ── 2. Campfire world action ─────────────────────────────

        [Test]
        public void Campfire_ExposesRestAction_AndRestWorks()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10, hp: 10, maxHp: 40);
            var campfire = _factory.CreateEntity("Campfire");
            Assert.IsNotNull(campfire);
            zone.AddEntity(campfire, 11, 10);

            var e = GameEvent.New("InventoryAction");
            e.SetParameter("Command", "RestAtCampfire");
            e.SetParameter("Actor", (object)player);
            e.SetParameter("Zone", (object)zone);
            campfire.FireEvent(e);
            e.Release();

            Assert.AreEqual(40, player.GetStat("Hitpoints").Value,
                "resting at the fire heals to full");
        }

        // ── 3. Inn (RestAtInn conversation action) ───────────────

        [Test]
        public void RestAtInn_ChargesDrams_HealsAndBuffs()
        {
            var zone = new Zone("T");
            SettlementRuntime.ActiveZone = zone;
            try
            {
                var player = MakePlayer(zone, 10, 10, hp: 10, maxHp: 40);
                player.ApplyEffect(new WetEffect(.91f));
                player.SetIntProperty(TradeSystem.CURRENCY_PROP, 50);

                ConversationActions.Execute("RestAtInn", null, player, "10");

                Assert.AreEqual(40, player.GetStat("Hitpoints").Value, "slept well");
                Assert.AreEqual(.85f, player.GetEffect<WetEffect>().Moisture, .00001f, "the paid room also gives six ordinary turns of drying");
                Assert.AreEqual(40, player.GetIntProperty(TradeSystem.CURRENCY_PROP, -1),
                    "10 drams for the room — the game's first real dram sink");
                Assert.IsNotNull(player.GetPart<StatusEffectsPart>().GetEffect<WellRestedEffect>(),
                    "a night in a real bed leaves you quick on your feet");
            }
            finally
            {
                SettlementRuntime.ActiveZone = null;
            }
        }

        [Test]
        public void RestAtInn_InsufficientDrams_RefusedWithoutCharge_CounterCheck()
        {
            var zone = new Zone("T");
            SettlementRuntime.ActiveZone = zone;
            try
            {
                var player = MakePlayer(zone, 10, 10, hp: 10, maxHp: 40);
                player.ApplyEffect(new WetEffect(.91f));
                player.SetIntProperty(TradeSystem.CURRENCY_PROP, 3);

                ConversationActions.Execute("RestAtInn", null, player, "10");

                Assert.AreEqual(10, player.GetStat("Hitpoints").Value, "no heal");
                Assert.AreEqual(.91f, player.GetEffect<WetEffect>().Moisture, .00001f, "a refused room never dries the traveler");
                Assert.AreEqual(3, player.GetIntProperty(TradeSystem.CURRENCY_PROP, -1),
                    "no charge on refusal");
            }
            finally
            {
                SettlementRuntime.ActiveZone = null;
            }
        }

        [Test]
        public void WellRested_BoostsSpeed_AndReverts()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            var effects = player.GetPart<StatusEffectsPart>();

            effects.ForceApplyEffect(new WellRestedEffect());
            Assert.AreEqual(110, player.GetStat("Speed").Value, "+10 while it lasts");

            effects.RemoveEffect<WellRestedEffect>();
            Assert.AreEqual(100, player.GetStat("Speed").Value, "clean revert");
        }

        [Test]
        public void Innkeeper_Conversation_IsAuthoredWithRoomOption()
        {
            // Closes the dangling reference: the Innkeeper blueprint has
            // pointed at "Innkeeper_1" since it shipped, but no such
            // conversation existed — a mute NPC in every village.
            ConversationLoader.Reset();
            try
            {
                var json = File.ReadAllText(Path.Combine(
                    Application.dataPath, "Resources/Content/Conversations/Innkeeper.json"));
                StringAssert.Contains("\"Innkeeper_1\"", json);
                StringAssert.Contains("RestAtInn", json,
                    "the room-for-drams option is the point of the inn");
            }
            finally
            {
                ConversationLoader.Reset();
            }
        }

        // ── 4. Shrine donation ───────────────────────────────────

        [Test]
        public void Shrine_Donate_GrantsBlessingForDrams()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            player.SetIntProperty(TradeSystem.CURRENCY_PROP, 20);
            var shrine = _factory.CreateEntity("Shrine");
            Assert.IsNotNull(shrine);
            zone.AddEntity(shrine, 11, 10);

            var e = GameEvent.New("InventoryAction");
            e.SetParameter("Command", "DonateAtShrine");
            e.SetParameter("Actor", (object)player);
            e.SetParameter("Zone", (object)zone);
            shrine.FireEvent(e);
            e.Release();

            Assert.AreEqual(15, player.GetIntProperty(TradeSystem.CURRENCY_PROP, -1),
                "5 drams in the bowl");
            Assert.IsNotNull(player.GetPart<StatusEffectsPart>().GetEffect<StoneskinEffect>(),
                "the shrine's blessing hardens the skin");
        }

        [Test]
        public void Shrine_Donate_NoDrams_Refused_CounterCheck()
        {
            var zone = new Zone("T");
            var player = MakePlayer(zone, 10, 10);
            player.SetIntProperty(TradeSystem.CURRENCY_PROP, 2);
            var shrine = _factory.CreateEntity("Shrine");
            zone.AddEntity(shrine, 11, 10);

            var e = GameEvent.New("InventoryAction");
            e.SetParameter("Command", "DonateAtShrine");
            e.SetParameter("Actor", (object)player);
            e.SetParameter("Zone", (object)zone);
            shrine.FireEvent(e);
            e.Release();

            Assert.AreEqual(2, player.GetIntProperty(TradeSystem.CURRENCY_PROP, -1));
            Assert.IsNull(player.GetPart<StatusEffectsPart>().GetEffect<StoneskinEffect>());
        }
    }
}
