using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DroversTallyTests
    {
        private const string Camp = "Overworld.6.8.0";
        private const string Blueprint = "WaysiteNoteDrover3";
        private const string Invitation = "DroversTally.Invitation.v3";
        private const string WitnessedInvitation = "DroversTally.Invitation.v5";
        private const string AfterOffering = "I stayed till the river took the token too.";
        private const string OldAccount = "A wet-stained tally, folded small\n\nTwelve head off the Sill commons. Eleven at the hedge. Ten at the ford.\n\n"
            + "The tenth went into the river and the river kept her. I left a carved token on the stone for it, the way my mother did, though I don't believe it and neither did she.";
        private const string Campfire = "\n\nFire's good for one more night. ";
        private const string OriginalHoney = "Whoever finds this: the hives past the stile belong to nobody. Take the honey before the wasps decide it's theirs.";
        private EntityFactory factory;
        [TearDown] public void ResetReading() { ReadableDocumentCatalog.ResetForTests(); MessageLog.Clear(); }
        [OneTimeSetUp] public void Load() => factory = GrovelandsCompositionTests.Factory();

        private static Entity Tally(Zone zone) => zone.GetReadOnlyEntities().Single(e => e.BlueprintName == Blueprint);

        private static string Read(Entity item, Entity reader, Zone zone)
        {
            MessageLog.Clear();
            Assert.True(item.GetPart<ReadableDocumentPart>().TryRead(reader, zone));
            return MessageLog.ConsumeAnnouncement();
        }

        private static GameSessionState Continue(OverworldZoneManager manager, Entity actor)
        {
            using var saved = new MemoryStream();
            GameSessionState.Capture("drover", "test", manager, null, actor).Save(new SaveWriter(saved));
            saved.Position = 0;
            return GameSessionState.Load(new SaveReader(saved, manager.Factory));
        }

        private static void Edition(OverworldZoneManager manager, int edition)
            => typeof(WorldMap).GetMethod("SetSpreadGeographyVersion", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(manager.WorldMap, new object[] { edition });

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void ContinueKeepsTheCarriedCopyAndTheEditionOfUnseenGround(int edition)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var manager = OverworldZoneManager.CreateDetached(factory, 84, true);
            Edition(manager, edition);
            var actor = factory.CreateEntity("Player");
            var savedCopy = factory.CreateEntity(Blueprint);
            Assert.True(actor.GetPart<InventoryPart>().AddObject(savedCopy));
            var earlierInvitation = factory.CreateEntity(Blueprint);
            earlierInvitation.Properties[Invitation] = "east";
            Assert.True(actor.GetPart<InventoryPart>().AddObject(earlierInvitation));
            var origin = new Zone("Tally.Test.Start");
            Assert.True(origin.AddEntity(actor, 1, 1));
            manager.SetActiveZone(origin);
            var loaded = Continue(manager, actor);
            Assert.AreEqual(1, loaded.ZoneManager.CachedZoneCount);
            var pack = loaded.Player.GetPart<InventoryPart>().Objects;
            var carried = pack.Single(e => e.ID == savedCopy.ID);
            Assert.AreEqual(OldAccount + Campfire + OriginalHoney, Read(carried, loaded.Player, loaded.ZoneManager.ActiveZone));
            var earlier = pack.Single(e => e.ID == earlierInvitation.ID);
            Assert.AreEqual(OldAccount + Campfire + "I saw bees working a wild hive east of this camp. Take some honey before the wasps decide it's theirs.",
                Read(earlier, loaded.Player, loaded.ZoneManager.ActiveZone));
            var fresh = loaded.ZoneManager.GetZone(Camp);
            var found = Tally(fresh);
            var at = fresh.GetEntityCell(found);
            var reader = factory.CreateEntity("Player");
            Assert.True(fresh.AddEntity(reader, at.X, at.Y));
            string page = Read(found, reader, fresh);
            if (edition < 3) Assert.AreEqual(OldAccount + Campfire + OriginalHoney, page);
            else
            {
                StringAssert.StartsWith(OldAccount + (edition == 5 ? " " + AfterOffering : "") + Campfire, page);
                StringAssert.DoesNotContain("stile", page);
            }
            Assert.AreEqual(2, loaded.ZoneManager.CachedZoneCount, "Writing the page loaded a neighboring chunk.");
        }

        [TestCase(84, Camp, 2)] [TestCase(137, "Overworld.7.6.0", 2)]
        [TestCase(84, Camp, 3)] [TestCase(137, "Overworld.7.6.0", 3)]
        public void NewEditionKeepsEveryGroundOwnerAndPlacement(int seed, string id, int earlierEdition)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var old = OverworldZoneManager.CreateDetached(factory, seed, true);
            Edition(old, earlierEdition);
            var current = OverworldZoneManager.CreateDetached(factory, seed, true);
            var before = old.GetZone(id);
            var after = current.GetZone(id);
            string[] Contents(Zone zone) => zone.GetReadOnlyEntities().Select(e =>
                zone.GetEntityPosition(e) + " " + e.BlueprintName).OrderBy(label => label, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(Contents(before), Contents(after));
            Assert.AreEqual(before.TileState.ToSaveString(), after.TileState.ToSaveString());
            string invitation = Tally(after).GetProperty(WitnessedInvitation);
            Assert.IsNotNull(invitation);
            Assert.AreEqual(earlierEdition == 3 ? invitation : null, Tally(before).GetProperty(Invitation));
            Assert.IsNull(Tally(before).GetProperty(WitnessedInvitation));
            Assert.IsNull(Tally(after).GetProperty(Invitation));
            Assert.AreEqual(1, current.CachedZoneCount);
        }

        [TestCase("after offering", "")] [TestCase("at camp", "")]
        [TestCase("original ending", "")] [TestCase("hive {bearing} of camp", "Go east")] [TestCase("on the road", "")]
        public void IncompleteEditionsAreRejectedByTheCatalog(string original, string replacement)
        {
            string endings = "{\"AfterOffering\":\"after offering\",\"AtCamp\":\"at camp\",\"Original\":\"original ending\",\"Nearby\":\"hive {bearing} of camp\",\"OnTheRoad\":\"on the road\"}";
            string invalid = endings.Replace(original, replacement);
            string json = "{\"Documents\":[{\"Id\":\"waysite-drover-3\",\"Blueprint\":\"WaysiteNoteDrover3\"," +
                "\"Title\":\"Tally\",\"Text\":\"Fire's good.\",\"Source\":\"test\",\"TallyEndings\":" + invalid + "}]}";
            typeof(ReadableDocumentCatalog).GetMethod("Load", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { json });
            Assert.IsNotEmpty(ReadableDocumentCatalog.Validate());
            Assert.IsNull(ReadableDocumentCatalog.Get("waysite-drover-3"));
        }

        [TestCase("")]
        [TestCase(",\"TallyEndings\":{}")]
        public void OrdinaryPagesKeepTheirExactTextWhenTheOptionalObjectIsEmpty(string optionalField)
        {
            string json = "{\"Documents\":[{\"Id\":\"village-history\",\"Blueprint\":\"VillageHistory\"," +
                "\"Title\":\"History\",\"Text\":\"A remembered village.\",\"Source\":\"test\"" + optionalField + "}]}";
            typeof(ReadableDocumentCatalog).GetMethod("Load", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { json });
            CollectionAssert.IsEmpty(ReadableDocumentCatalog.Validate());
            Assert.AreEqual("A remembered village.", ReadableDocumentCatalog.Get("village-history").Text);
        }

        [Test] public void AShippedHedgeCampPointsTowardAnActualNearbyHarvest()
        {
            using var scope = new HotbarSaveFixture(false, false);
            // Population rolls vary between Unity and the managed runner. Test the rendered
            // words against the physical walk in the same run, including the seed-1 Sill approach.
            var samples = new[] { (1,10,11), (30,9,8), (33,9,11), (42,9,11), (64,6,8), (67,9,11), (59,9,8) };
            foreach (var (seed,x,y) in samples)
            {
                var manager = OverworldZoneManager.CreateDetached(factory, seed, true);
                var zone = manager.GetZone(WorldMap.ToZoneID(x,y));
                var note = zone.GetReadOnlyEntities().SingleOrDefault(e => e.BlueprintName == Blueprint);
                if (note == null) continue;
                var camp = zone.GetEntityCell(note);
                var actor = factory.CreateEntity("Player");
                Assert.True(zone.AddEntity(actor, camp.X, camp.Y));
                var witnesses = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Beehive"
                        && e.GetPart<HarvestablePart>() is { Harvested: false, YieldBlueprint: "Honeycomb" })
                    .Where(e => { var target = zone.GetEntityCell(e);
                        var walk = FindPath.Search(zone, camp.X, camp.Y, target.X, target.Y, ignoreCreatures: true, actor: actor, contactTarget: e);
                        return walk.Usable && walk.Steps.Count <= 24; })
                    .Select(e => zone.GetEntityCell(e)).ToArray();
                string page = Read(note, actor, zone);
                if (witnesses.Length == 0)
                {
                    StringAssert.Contains("If you come across a wild hive", page);
                    continue;
                }
                Assert.True(witnesses.Any(at => page.Contains("wild hive " + SoundingRodPart.Bearing(at.X-camp.X, at.Y-camp.Y) + " of this camp")), page);
                Assert.AreEqual(1, manager.CachedZoneCount);
                TestContext.WriteLine($"Seed {seed}, {zone.ZoneID}, tally at ({camp.X},{camp.Y}). {page}");
                return;
            }
            Assert.Fail("No ordinary camp in the samples pointed to reachable honey.");
        }

        // Seed 84's real camp, real stamp and ordinary population builder. Control just the hive roll
        // and its distance. Late changes take place after population and before generation acceptance.
        private sealed class HiveControl : OverworldZoneManager
        {
            private readonly string condition;
            internal Entity Hive, OtherCopy;
            internal HiveControl(EntityFactory factory, string condition) : base(factory, 84) => this.condition = condition;

            protected override ZoneGenerationPipeline GetPipelineForZone(string id)
            {
                var pipeline = base.GetPipelineForZone(id);
                if (id != Camp) return pipeline;
                var population = pipeline.Builders.OfType<PopulationBuilder>().Single();
                population.Table = new PopulationTable { Name = "SpreadTier1", Entries = {
                    new PopulationEntry { BlueprintName = "Beehive", Weight = 1, MinCount = 1, MaxCount = 1 } } };
                Cell camp = null;
                population.HabitatFilter = (_, cell) =>
                {
                    camp ??= cell.ParentZone.GetEntityCell(Tally(cell.ParentZone));
                    int distance = Math.Max(Math.Abs(cell.X - camp.X), Math.Abs(cell.Y - camp.Y));
                    return !cell.BlocksMovement() && (condition == "far" ? distance > 30 : distance >= 3 && distance <= 4);
                };
                return pipeline;
            }

            protected override void OnZoneGenerated(Zone zone, string id)
            {
                base.OnZoneGenerated(zone, id);
                if (id != Camp) return;
                Hive = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == "Beehive");
                var at = zone.GetEntityCell(Hive);
                if (condition == "spent") Hive.GetPart<HarvestablePart>().Harvested = true;
                if (condition == "wrong-yield") Hive.GetPart<HarvestablePart>().YieldBlueprint = "WildBerries";
                if (condition == "unreachable")
                    for (int y = at.Y - 1; y <= at.Y + 1; y++)
                    for (int x = at.X - 1; x <= at.X + 1; x++)
                        if ((x != at.X || y != at.Y) && zone.InBounds(x,y)) zone.AddEntity(Factory.CreateEntity("Wall"), x, y);
                if (condition == "replacement")
                {
                    zone.RemoveEntity(Hive);
                    Assert.True(zone.AddEntity(Factory.CreateEntity("Beehive"), at.X, at.Y));
                }
                OtherCopy = Factory.CreateEntity(Blueprint);
                Assert.True(zone.AddEntity(OtherCopy, 0, 0));
            }
        }

        [TestCase("spent")] [TestCase("wrong-yield")] [TestCase("unreachable")]
        [TestCase("replacement")] [TestCase("far")]
        public void ARejectedHiveLeavesOnlyTheOfferForTheRoad(string condition)
        {
            using var scope = new HotbarSaveFixture(false, false);
            var manager = new HiveControl(factory, condition);
            var zone = manager.GetZone(Camp);
            var note = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == Blueprint && e != manager.OtherCopy);
            var at = zone.GetEntityCell(note);
            var actor = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, at.X, at.Y));
            string text = Read(note, actor, zone);
            StringAssert.StartsWith(OldAccount + " " + AfterOffering + Campfire, text);
            StringAssert.Contains("If you come across a wild hive farther along your road", text);
            StringAssert.DoesNotContain("stile", text);
            Assert.IsNull(manager.OtherCopy.GetProperty(Invitation));
            Assert.IsNull(manager.OtherCopy.GetProperty(WitnessedInvitation), "An unrelated physical copy was rewritten.");
            Assert.AreEqual(1, manager.CachedZoneCount);
        }

        [Test] public void TheSameWordsFollowARealHivePageThroughPickupTradeDepletionAndContinue()
        {
            using var scope = new HotbarSaveFixture(false, false);
            var manager = new HiveControl(factory, "reachable");
            var zone = manager.GetZone(Camp);
            var note = zone.GetReadOnlyEntities().Single(e => e.BlueprintName == Blueprint && e != manager.OtherCopy);
            var at = zone.GetEntityCell(note);
            var hive = zone.GetEntityCell(manager.Hive);
            var actor = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor, at.X, at.Y));
            manager.SetActiveZone(zone);
            string page = Read(note, actor, zone);
            string bearing = SoundingRodPart.Bearing(hive.X - at.X, hive.Y - at.Y);
            StringAssert.Contains("wild hive " + bearing + " of this camp", page);
            StringAssert.StartsWith(OldAccount + " " + AfterOffering + Campfire, page);
            Assert.True(InventorySystem.ExecuteCommand(new PickupCommand(note), actor, zone).Success);
            var trader = factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(trader, at.X + 1, at.Y));
            zone.RemoveEntity(manager.OtherCopy);
            manager.OtherCopy.Properties[Invitation] = bearing; // Same honey directions, older account.
            var stackSample = note.CloneForStack();
            var oldSample = manager.OtherCopy.CloneForStack();
            stackSample.AddPart(new StackerPart());
            oldSample.AddPart(new StackerPart());
            var stack = stackSample.GetPart<StackerPart>();
            Assert.True(stack.CanStackWith(stackSample.CloneForStack()));
            var otherBearing = stackSample.CloneForStack();
            otherBearing.Properties[WitnessedInvitation] = "on-the-road";
            Assert.False(stack.CanStackWith(otherBearing));
            Assert.AreEqual(0, stack.MergeFrom(otherBearing));
            Assert.False(stack.CanStackWith(oldSample));
            Assert.AreEqual(0, stack.MergeFrom(oldSample));
            Assert.True(trader.GetPart<InventoryPart>().AddObject(manager.OtherCopy));
            TradeSystem.SetDrams(trader, 100);
            TradeSystem.SetDrams(actor, 100);
            Assert.True(TradeSystem.SellToTrader(actor, trader, note, out string sale), sale);
            Assert.AreEqual(2, trader.GetPart<InventoryPart>().Objects.Count(e => e.BlueprintName == Blueprint));
            Assert.AreEqual(page, Read(note, trader, zone));
            Assert.AreEqual(page.Replace(" " + AfterOffering, ""), Read(manager.OtherCopy, trader, zone));
            Assert.True(TradeSystem.BuyFromTrader(actor, trader, note, out string repurchase), repurchase);
            var walk = FindPath.Search(zone, at.X, at.Y, hive.X, hive.Y, actor: actor, contactTarget: manager.Hive);
            Assert.True(walk.Usable);
            foreach (var (dx,dy) in walk.Steps) Assert.True(MovementSystem.TryMove(actor, zone, dx, dy));
            var priorFactory = HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory = factory;
                Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(manager.Hive, "Harvest"), actor, zone).Success);
            }
            finally { HarvestablePart.Factory = priorFactory; }
            Assert.True(actor.GetPart<InventoryPart>().Objects.Any(e => e.BlueprintName == "Honeycomb"));
            Assert.True(zone.MoveEntity(actor, 1, 1));
            Assert.AreEqual(page, Read(note, actor, zone));
            var loaded = Continue(manager, actor);
            var restored = loaded.Player.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == Blueprint);
            Assert.AreEqual(note.ID, restored.ID);
            Assert.AreEqual(page, Read(restored, loaded.Player, loaded.ZoneManager.ActiveZone));
            Assert.False(loaded.ZoneManager.ActiveZone.GetReadOnlyEntities().Any(e => e.BlueprintName == Blueprint));
        }
    }
}
