using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using Application = UnityEngine.Application;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Day to day D.5 (Docs/DAY-TO-DAY.md): the Beating's rule is told before it bites, and
    /// rest can wait it out. The first turn the Height glare finds the player bare-headed
    /// outdoors in the Beating, the log says so, once for that Height; the parch cadence is
    /// unchanged. At a fire the player can rest until the next band of the day begins,
    /// under the same hostile gate and with the same heal as an ordinary rest.
    /// Fixtures mirror ParchedGlareTests and BiomeRestTests.
    /// </summary>
    [TestFixture]
    public sealed class RestAndGlareTests
    {
        private const string BeatingZoneId = "Overworld.16.16.0";
        private static EntityFactory _factory;
        private TurnManager _tm;

        [OneTimeSetUp]
        public void LoadBlueprintsOnce()
        {
            _factory = new EntityFactory();
            _factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }

        [SetUp]
        public void SetUp()
        {
            MessageLog.Clear(); Diag.ResetAll(); BeatingGlareSystem.ResetForTests();
            FactionManager.Initialize(); _tm = new TurnManager();
        }

        [TearDown]
        public void TearDown() { FactionManager.Reset(); BeatingGlareSystem.ResetForTests(); SettlementRuntime.ActiveZone = null; }

        private static Entity MakePlayer(Zone zone, int x = 10, int y = 10, int hp = 10, int maxHp = 40)
        {
            var p = new Entity { ID = "p", BlueprintName = "Player" };
            p.AddPart(new RenderPart { DisplayName = "you" });
            p.AddPart(new InventoryPart { MaxWeight = 500 });
            p.AddPart(new StatusEffectsPart());
            p.SetTag("Player"); p.Tags["Creature"] = "";
            p.Statistics["Hitpoints"] = new Stat { Owner = p, Name = "Hitpoints", BaseValue = hp, Min = 0, Max = maxHp };
            p.Statistics["Speed"] = new Stat { Owner = p, Name = "Speed", BaseValue = 100, Min = 0, Max = 200 };
            p.Statistics["Strength"] = new Stat { Owner = p, Name = "Strength", BaseValue = 16 };
            p.Statistics["Agility"] = new Stat { Owner = p, Name = "Agility", BaseValue = 16 };
            zone.AddEntity(p, x, y);
            return p;
        }

        private static int Warnings() => MessageLog.GetAllEntries().Count(e => e.Text == BeatingGlareSystem.Warning);

        private static Diag.Entry? LastRecord(string category, string kind)
        {
            var recs = DiagQuery.Apply(new DiagQuery.Filter { Category = category, Kind = kind, Limit = 50 }).Records;
            return recs.Count > 0 ? recs[recs.Count - 1] : (Diag.Entry?)null;
        }

        // ════════════════ the glare is told ════════════════

        [Test]
        public void TheFirstBareHeadedHeightTurnInTheBeating_WarnsOnce_AndAgainTheNextDay()
        {
            var zone = new Zone(BeatingZoneId); var p = MakePlayer(zone);
            Assert.AreEqual(BiomeType.Beating, WorldMapAuthoring.BiomeAt(16, 16), "precondition: the fixture zone is in the Beating");
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 350);
            Assert.AreEqual(BeatingGlareSystem.Warning, MessageLog.GetLast());
            Assert.IsNotNull(LastRecord("effect", "GlareWarned"), "the warning is observable");
            for (int t = 351; t < 360; t++) BeatingGlareSystem.OnPlayerTurnEnd(p, zone, t);
            Assert.AreEqual(1, Warnings(), "once per Height");
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 599);
            Assert.AreEqual(1, Warnings(), "not again at the band's last tick");
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 1200 + 350);
            Assert.AreEqual(2, Warnings(), "the next day's Height warns again");
        }

        [Test]
        public void ShadeBetweenTurns_DoesNotRepeatTheWarningWithinTheSameHeight()
        {
            var zone = new Zone(BeatingZoneId); var p = MakePlayer(zone);
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 350);
            var farm = new Zone("Overworld.10.10.0");
            BeatingGlareSystem.OnPlayerTurnEnd(p, farm, 351); // stepped out of the Beating: the streak resets
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 352);
            Assert.AreEqual(1, Warnings(), "leaving and returning in one Height is not a new warning");
        }

        [Test]
        public void TheWarning_DoesNotChangeWhenTheParchComes()
        {
            var zone = new Zone(BeatingZoneId); var p = MakePlayer(zone);
            for (int i = 0; i < BeatingGlareSystem.ExposureTurnsPerStack - 1; i++) BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 350 + i);
            Assert.IsFalse(p.HasEffect<ParchedEffect>(), "nine turns do not parch");
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 350 + BeatingGlareSystem.ExposureTurnsPerStack);
            Assert.IsTrue(p.HasEffect<ParchedEffect>(), "the tenth exposed turn parches, as before");
        }

        [Test]
        public void NoWarning_AtDawn()
        {
            var zone = new Zone(BeatingZoneId); var p = MakePlayer(zone);
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 100);
            Assert.AreEqual(0, Warnings());
        }

        [Test]
        public void NoWarning_OutsideTheBeating()
        {
            var farm = new Zone("Overworld.10.10.0"); var p = MakePlayer(farm);
            BeatingGlareSystem.OnPlayerTurnEnd(p, farm, 350);
            Assert.AreEqual(0, Warnings());
        }

        [Test]
        public void NoWarning_WithACoveredHead()
        {
            var zone = new Zone(BeatingZoneId); var p = MakePlayer(zone);
            var body = new Body(); p.AddPart(body); body.SetBody(AnatomyFactory.CreateHumanoid());
            body.GetPartByType("Head").SetEquipped(_factory.CreateEntity("LeatherCap"));
            Assert.IsTrue(BeatingGlareSystem.HasHeadCover(p));
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 350);
            Assert.AreEqual(0, Warnings(), "a covered head needs no warning");
        }

        [Test]
        public void Reset_ForgetsTheWarning()
        {
            var zone = new Zone(BeatingZoneId); var p = MakePlayer(zone);
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 350);
            BeatingGlareSystem.Reset();
            BeatingGlareSystem.OnPlayerTurnEnd(p, zone, 351);
            Assert.AreEqual(2, Warnings(), "a loaded game is told again");
        }

        // ════════════════ rest until the next band ════════════════

        [TestCase(350, 600, "Dusk")]
        [TestCase(300, 600, "Dusk")]
        [TestCase(0, 300, "Height")]
        [TestCase(1150, 1200, "Dawn")]
        public void RestingUntilTheNextBand_AdvancesExactlyToIt_AndHeals(int start, int end, string band)
        {
            var zone = new Zone("T"); var p = MakePlayer(zone, hp: 1, maxHp: 40);
            _tm.AdvanceClock(start);
            Assert.AreEqual(band, RestSystem.NextBandName(zone));
            Assert.IsTrue(RestSystem.TryRestUntilNextBand(p, zone, "campfire", out _));
            Assert.AreEqual(end, _tm.TickCount);
            Assert.AreEqual(40, p.GetStat("Hitpoints").Value);
            StringAssert.Contains("until " + band, MessageLog.GetLast());
            var rec = LastRecord("furniture", "RestedUntil");
            Assert.IsNotNull(rec, "RestedUntil fires");
            StringAssert.Contains("\"clockAdvanced\":" + (end - start), rec.Value.PayloadJson.Replace(" ", ""));
            Assert.IsNull(LastRecord("furniture", "Rested"), "counter-check: not recorded as an ordinary rest");
        }

        [Test]
        public void BelowGround_TheNextBandHasItsCatacombName()
        {
            Assert.AreEqual("Half-Bright", RestSystem.NextBandName(new Zone("Overworld.2.4.2")));
            Assert.AreEqual("Height", RestSystem.NextBandName(new Zone("Overworld.2.4.0")), "counter-check: the surface says Height");
        }

        [Test]
        public void AHostileNearby_BlocksRestingUntil_AndTheClockDoesNotMove()
        {
            var zone = new Zone("T"); var p = MakePlayer(zone, hp: 5);
            _tm.AdvanceClock(350);
            Assert.IsTrue(zone.AddEntity(_factory.CreateEntity("Snapjaw"), 13, 10));
            Assert.IsFalse(RestSystem.TryRestUntilNextBand(p, zone, "campfire", out string why));
            StringAssert.Contains("too close", why);
            Assert.AreEqual(350, _tm.TickCount);
            Assert.AreEqual(5, p.GetStat("Hitpoints").Value);
        }

        [Test]
        public void AnOrdinaryRest_IsUnchanged()
        {
            var zone = new Zone("T"); var p = MakePlayer(zone);
            _tm.AdvanceClock(350);
            Assert.IsTrue(RestSystem.TryRest(p, zone, "campfire", out _));
            Assert.AreEqual(350 + RestSystem.RestClockTurns, _tm.TickCount);
            StringAssert.Contains("time passes", MessageLog.GetLast());
            Assert.IsNotNull(LastRecord("furniture", "Rested"));
            Assert.IsNull(LastRecord("furniture", "RestedUntil"));
        }

        [Test]
        public void ACampfire_OffersBothRests_TheSecondNamingTheNextBand()
        {
            var zone = new Zone("Overworld.3.6.0"); SettlementRuntime.ActiveZone = zone;
            _tm.AdvanceClock(350);
            var fire = _factory.CreateEntity("Campfire");
            var list = new InventoryActionList();
            var ev = GameEvent.New("GetInventoryActions"); ev.SetParameter("Actions", (object)list);
            fire.FireEvent(ev); ev.Release();
            Assert.IsTrue(list.Actions.Any(a => a.Command == "RestAtCampfire"), "the ordinary rest stays");
            var until = list.Actions.SingleOrDefault(a => a.Command == "RestUntilAtCampfire");
            Assert.IsNotNull(until); Assert.AreEqual("rest until Dusk", until.Display);
        }

        [Test]
        public void TheCampfireCommand_RestsUntilTheNextBand()
        {
            var zone = new Zone("T"); SettlementRuntime.ActiveZone = zone; var p = MakePlayer(zone, hp: 3);
            _tm.AdvanceClock(350);
            var fire = _factory.CreateEntity("Campfire"); Assert.IsTrue(zone.AddEntity(fire, 11, 10));
            var ev = GameEvent.New("InventoryAction"); ev.SetParameter("Command", "RestUntilAtCampfire");
            ev.SetParameter("Actor", (object)p); ev.SetParameter("Zone", (object)zone);
            fire.FireEvent(ev); ev.Release();
            Assert.AreEqual(600, _tm.TickCount);
            Assert.AreEqual(40, p.GetStat("Hitpoints").Value);
        }
    }
}
