using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadOpeningTests
    {
        sealed class ZeroRoll : Random { public override int Next(int maxValue) => 0; }
        HaulingContentScope scope;
        [SetUp] public void Setup() { scope = new HaulingContentScope(); scope.Seed(64); }
        [TearDown] public void Cleanup() { scope.Dispose(); }
        static Entity Role(Zone zone, string key, string role) => zone.GetReadOnlyEntities().Single(e => e.GetProperty(key) == role);
        [Test] public void LowCrossingCostsLessWorkThanFullMasonryButKeepsStoneHardness()
        {
            var manager = OverworldZoneManager.CreateDetached(scope.Factory,64,true);
            var zone = manager.GetZone(GleanersDistrict.SurfaceID);
            var barrier = Role(zone,GleanersDistrict.RoleKey,"crossing");
            var worn = barrier.GetPart<DestructiblePart>();
            var full = scope.Factory.CreateEntity("Wall").GetPart<DestructiblePart>();
            Assert.AreEqual(40,full.MaxHP);
            Assert.AreEqual(full.Hardness,worn.Hardness);
            Assert.AreEqual(12,worn.MaxHP);
            Assert.AreEqual(worn.MaxHP,worn.HP);
            Assert.True(zone.GetEntityCell(barrier).BlocksMovement());
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(barrier);
            Assert.AreEqual(worn.HP,saved.GetPart<DestructiblePart>().HP);
            Assert.False(saved.HasTag("Wall"));
        }

        [Test] public void AnIneligibleKitchenLeavesAnIndependentWellLead()
        {
            var manager = OverworldZoneManager.CreateDetached(scope.Factory,64,true);
            var at = WorldMap.FromZoneID(KitchenBatchPart.KitchenZoneID);
            manager.WorldMap.Tiles[at.x,at.y] = BiomeType.Beating;
            var zone = manager.GetZone(GleanersDistrict.SurfaceID);
            var sign = Role(zone,GleanersDistrict.RoleKey,"notice");
            var text = ReadSign(zone,sign).ToPlainText();
            Assert.That(text,Does.Contain("well").And.Contain("service passage").And.Contain("prepared lining clay")
                .And.Not.Contain("Orven").And.Not.Contain("batch pan"));
            Assert.False(manager.CachedZones.ContainsKey(KitchenBatchPart.KitchenZoneID));
        }

        static AnnouncementDocument ReadSign(Zone zone, Entity sign)
        {
            var cell = zone.GetEntityCell(sign);
            cell.Explored = true;
            cell.IsVisible = false;
            Assert.IsNull(ExamineDocumentBuilder.BuildWorld(sign, zone, cell));
            cell.IsVisible = true;
            var doc = ExamineDocumentBuilder.BuildWorld(sign, zone, cell);
            Assert.NotNull(doc);
            return doc;
        }

        static string Front(AnnouncementDocument doc) =>
            string.Join("\n", doc.Sections.Where(s => !s.DetailsOnly).Select(s => s.Text));

        [Test] public void OpeningSignPutsTheWarningAndTheSecondHandBeforeTheDirections()
        {
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            var zone = manager.GetZone(GleanersDistrict.SurfaceID);
            var sign = Role(zone, GleanersDistrict.RoleKey, "notice");
            Assert.True(sign.GetPart<PhysicsPart>().Solid);
            StringAssert.Contains("notice board", sign.GetDisplayName());
            int tick = WorldClock.CurrentTick;
            var doc = ReadSign(zone, sign);
            var first = Front(doc);
            Assert.That(first.Length, Is.LessThan(240));
            Assert.That(first, Does.Contain("well").And.Contain("west").And.Contain("clay")
                .And.Contain("broad passage").And.Contain("Orven").And.Contain("pan"));
            Assert.That(first, Does.Not.Contain("Marrowstye").And.Not.Contain("service passage"));
            Assert.True(doc.HasDetails);
            Assert.That(doc.ToPlainText(), Does.Contain("service passage").And.Contain("Footwork")
                .And.Contain("prepared lining clay").And.Contain("oven").And.Contain("Sill")
                .And.Contain("alembic").And.Contain("forge").And.Not.Contain("Eaten separately")
                .And.Contain("two emberwheat").And.Contain("claspbean pulp").And.Contain("two drams"));
            Assert.That(sign.GetPart<ExaminablePart>().BuildWorldExamineLine(zone,zone.GetEntityCell(sign)),
                Does.Contain(first).And.Contain("prepared lining clay"));
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            Assert.False(manager.CachedZones.ContainsKey(KitchenBatchPart.KitchenZoneID));
            Assert.False(manager.CachedZones.ContainsKey(GleanersCellarBuilder.ZoneID));

            var plain = zone.GetCell(43,11).Objects.Single(e => e.BlueprintName == "Signpost");
            Assert.That(Front(ReadSign(zone, plain)), Does.Contain("drawgourd bed grows north"));
            var saved = PartRoundTripHelper.RoundTripEntityViaTokenGraph(sign);
            Assert.AreEqual(sign.GetPart<ExaminablePart>().Text, saved.GetPart<ExaminablePart>().Text);
            Assert.True(zone.RemoveEntity(sign));
            Assert.True(zone.AddEntity(saved,41,10));
            Assert.AreEqual(first, Front(ReadSign(zone, saved)));
        }

        [TestCase(64,"north")] [TestCase(1729,"south")]
        public void CellarTallyLeadsWithTheActualTurnAndKeepsOldStockInDetails(int seed,string turn)
        {
            var manager = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var zone = manager.GetZone(GleanersDistrict.SurfaceID);
            var post = Role(zone,GleanersDistrict.RoleKey,"cellar-lead");
            Assert.True(post.GetPart<PhysicsPart>().Solid);
            StringAssert.Contains("signpost", post.GetDisplayName());
            var lead = ReadSign(zone,post);
            Assert.That(Front(lead), Does.Contain("scratching").IgnoreCase.And.Not.Contain("world-map"));
            Assert.That(lead.ToPlainText(), Does.Contain("one stretch south").And.Contain("lichen")
                .And.Contain("teeth").And.Contain("hatchet"));
            Assert.That(lead.ToPlainText(), Does.Contain("smith").And.Contain("north of Sill"));
            Assert.False(manager.CachedZones.ContainsKey(WorldMap.StartingZoneID));
            Assert.False(manager.CachedZones.ContainsKey("Overworld.11.11.0"));
            var cellar = manager.GetZone(GleanersCellarBuilder.ZoneID);
            var doc = ReadSign(cellar, Role(cellar,GleanersCellarBuilder.RoleKey,"notice"));
            Assert.That(Front(doc), Does.Contain(turn).And.Contain("beam").And.Contain("broad")
                .And.Not.Contain("sootroot").And.Not.Contain("pallet"));
            Assert.That(doc.ToPlainText(), Does.Contain("sootroot").And.Contain("pallet").And.Not.Contain("beds survive"));
            Assert.True(doc.HasDetails);
        }


        [TestCase(1)] [TestCase(64)] [TestCase(1729)]
        public void FreshWorldGuaranteesManualAndKeepsOriginalSecondary(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            manager.GetZone(GleanersDistrict.SurfaceID);
            var cellar = manager.GetZone(GleanersCellarBuilder.ZoneID);
            var goods = Role(cellar, GleanersCellarBuilder.RoleKey, "supplies").GetPart<ContainerPart>().Contents;
            Assert.AreEqual(1, goods.Count(e => e.BlueprintName == "DitchkeepersFootwork"));
            Assert.AreEqual(2, goods.Where(e => e.BlueprintName == "FireClay").Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1));
            Assert.AreEqual(1, goods.Count(e => e.BlueprintName == (seed % 2 == 0 ? "ShatteredRimeGrimoire" : "Buckler")));
            Assert.NotNull(Role(cellar, GleanersCellarBuilder.RoleKey, "guard").Parts.SingleOrDefault(p => p.Name == "MeleeTraumaProfile"));
        }
        [TestCase(1)] [TestCase(64)] [TestCase(1729)]
        public void FreshGladeCrossingHasClearLandingAndWalkAround(int seed)
        {
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            var z = manager.GetZone(GleanersDistrict.SurfaceID);
            var barrier = Role(z, GleanersDistrict.RoleKey, "crossing");
            var at = z.GetEntityPosition(barrier);
            Assert.True(barrier.GetPart<PhysicsPart>().Solid);
            FieldOfView.Compute(z, at.x - 1, at.y, 8);
            Assert.True(z.GetCell(at.x + 1, at.y).IsVisible, "Low crossing must expose the cursor landing.");
            barrier.SetTag("Wall");
            FieldOfView.Compute(z, at.x - 1, at.y, 8);
            Assert.False(z.GetCell(at.x + 1, at.y).IsVisible, "Counter: a full-height wall conceals the landing.");
            barrier.Tags.Remove("Wall");
            Assert.False(z.GetCell(at.x - 1, at.y).BlocksMovement());
            Assert.False(z.GetCell(at.x + 1, at.y).BlocksMovement());
            var reach = ConnectivityBuilder.FloodFill(z, 40, 12);
            Assert.True(reach[at.x - 1, at.y]); Assert.True(reach[at.x + 1, at.y]);
            Assert.True(reach[GleanersDistrict.EntranceX, GleanersDistrict.EntranceY]);
        }
        [TestCase(false, false)] [TestCase(true, false)] [TestCase(false, true)]
        public void IncidentalTraumaCapabilityBelongsToAttacker(bool allowed, bool onDefender)
        {
            var type = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.MeleeTraumaProfilePart");
            Assert.NotNull(type, "An explicit saved attacker capability is required.");
            var attacker = scope.Factory.CreateEntity("MarlbackScrabbler");
            var defender = scope.Factory.CreateEntity("Player");
            var part = (Part)Activator.CreateInstance(type);
            type.GetField("AllowIncidentalDismemberment").SetValue(part, allowed);
            (onDefender ? defender : attacker).AddPart(part);
            var body = defender.GetPart<Body>();
            var hand = body.GetParts().First(p => p.Type == "Hand");
            int before = body.CountParts("Hand");
            CombatSystem.CheckCombatDismemberment(defender, body, hand, 1000, null, new ZeroRoll(), attacker);
            Assert.AreEqual(before - (allowed || onDefender ? 1 : 0), body.CountParts("Hand"));
        }
        [Test]
        public void LegacyDirectBuilderDoesNotUpgradeRewards()
        {
            var z = new Zone(GleanersCellarBuilder.ZoneID);
            Assert.True(new GleanersCellarBuilder(64).BuildZone(z, scope.Factory, new Random(1)));
            Assert.False(Role(z, GleanersCellarBuilder.RoleKey, "supplies").GetPart<ContainerPart>().Contents.Any(e => e.BlueprintName == "DitchkeepersFootwork"));
            Assert.False(Role(z, GleanersCellarBuilder.RoleKey, "guard").Parts.Any(p => p.Name == "MeleeTraumaProfile"));
        }
    }
}
