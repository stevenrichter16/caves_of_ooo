using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CinderholdPumpGalleryTests : FiftyWorldFixture
    {
        private OverworldZoneManager SetUpPump(int seed, out Entity pump)
        {
            var world = OverworldZoneManager.CreateDetached(Factory, seed, true);
            Zone.ZoneID = CinderholdCompositionPlan.ZoneID;
            world.SetActiveZone(Zone);
            world.SettlementManager.GetOrCreateSettlement(Zone.ZoneID, world.WorldMap.GetPOI(6, 6)).GetSite("Pump");
            pump = Place("MinePump");
            var marker = pump.GetPart<PlaceSiteObjectPart>();
            marker.Place = "Cinderhold";
            marker.SiteId = "Pump";
            return world;
        }

        private static void WalkTo(Entity actor, Zone gallery, int targetX, int targetY)
        {
            var (x, y) = gallery.GetEntityPosition(actor);
            Assert.True(x == targetX || y == targetY, "Follow one gallery passage at a time.");
            while (x != targetX || y != targetY)
            {
                int dx = System.Math.Sign(targetX - x), dy = System.Math.Sign(targetY - y);
                Assert.True(MovementSystem.TryMove(actor, gallery, dx, dy), $"Blocked at {x},{y}");
                Assert.AreEqual((x + dx, y + dy), gallery.GetEntityPosition(actor));
                x += dx;
                y += dy;
            }
        }

        [TestCase(84, false)]
        [TestCase(419, true)]
        public void RepairedOrSealedGalleryHasFiniteToolsAndAnExitAfterRelapse(int seed, bool shortcut)
        {
            var world = SetUpPump(seed, out var pump);
            var settlement = world.SettlementManager.GetOrCreateSettlement(Zone.ZoneID, world.WorldMap.GetPOI(6, 6));
            var site = settlement.GetSite("Pump");
            Assert.True(CinderholdPumpGallery.TryUse(Actor, Zone, true, world, out var blocked));
            Assert.False(blocked.Success);
            Assert.False(world.CachedZones.ContainsKey(CinderholdPumpGallery.Gallery));
            if (shortcut) settlement.SetCondition("Cinderhold.Sealed", true);
            else site.Stage = RepairStage.TemporarilyPurified;
            StringAssert.Contains("Press >", CinderholdPumpGallery.LadderHint(pump));

            Assert.True(CinderholdPumpGallery.TryUse(Actor, Zone, true, world, out var descent));
            Assert.True(descent.Success, descent.ErrorReason);
            var gallery = descent.NewZone;
            world.SetActiveZone(gallery);
            var ladder = gallery.GetReadOnlyEntitiesWithPart<StairsUpPart>().Single();
            var trap = gallery.GetReadOnlyEntitiesWithPart<SpikeTrapTriggerPart>().Single();
            var crib = gallery.GetReadOnlyEntitiesWithPart<ContainerPart>().Single();
            var (lx, ly) = gallery.GetEntityPosition(ladder);
            var (cx, cy) = gallery.GetEntityPosition(crib);
            Assert.True(gallery.Cells.Cast<Cell>().All(c => c.IsInterior));
            string arrival = CinderholdPumpGallery.ArrivalHint(gallery);
            foreach (string clue in new[] { "timber hatchet", "east tool crib", "north", "spike plate" })
                StringAssert.Contains(clue, arrival);
            StringAssert.Contains("pressure plate", trap.GetPart<ExaminablePart>().Text);
            StringAssert.Contains("Press <", ladder.GetPart<ExaminablePart>().Text);

            int startingHP = Actor.GetStatValue("Hitpoints");
            if (!shortcut)
            {
                WalkTo(Actor, gallery, lx, ly - 6);
                WalkTo(Actor, gallery, cx, ly - 6);
                WalkTo(Actor, gallery, cx, cy - 1);
            }
            else WalkTo(Actor, gallery, cx - 1, cy);
            Assert.AreEqual(shortcut ? startingHP - 12 : startingHP, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(!shortcut, gallery.GetEntityCell(trap) != null);
            var bin = crib.GetPart<ContainerPart>();
            var axe = bin.Contents.Single();
            Assert.AreEqual("Hatchet", axe.BlueprintName);
            Assert.True(InventorySystem.ExecuteCommand(new TakeFromContainerCommand(crib, axe), Actor, gallery).Success);

            // Take the safe passage back while an unused trap is still armed.
            if (!shortcut)
            {
                WalkTo(Actor, gallery, cx, ly - 6);
                WalkTo(Actor, gallery, lx, ly - 6);
            }
            WalkTo(Actor, gallery, lx, ly);
            Assert.AreEqual(shortcut ? startingHP - 12 : startingHP, Actor.GetStatValue("Hitpoints"));
            site.Stage = RepairStage.Fouled;
            settlement.SetCondition("Cinderhold.Sealed", false);
            var saved = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("pump-gallery-test", "fixture", world, null, Actor));
            var loadedWorld = saved.ZoneManager;
            var loadedGallery = loadedWorld.ActiveZone;
            var loadedActor = saved.Player;
            Assert.AreNotSame(gallery, loadedGallery);
            Assert.AreEqual(gallery.ZoneID, loadedGallery.ZoneID);
            Assert.True(loadedGallery.GetCell(lx, ly).IsInterior);
            Assert.AreEqual(shortcut ? 0 : 1, loadedGallery.GetReadOnlyEntitiesWithPart<SpikeTrapTriggerPart>().Count);
            var loadedTool = loadedActor.GetPart<InventoryPart>().Objects.Single(i => i.ID == axe.ID);
            Assert.AreSame(loadedActor, loadedTool.GetPart<PhysicsPart>().InInventory);
            Assert.True(CinderholdPumpGallery.TryUse(loadedActor, loadedGallery, false, loadedWorld, out var ascent));
            Assert.True(ascent.Success, ascent.ErrorReason);
            var town = ascent.NewZone;
            Assert.AreEqual(CinderholdCompositionPlan.ZoneID, town.ZoneID);
            loadedWorld.SetActiveZone(town);
            loadedWorld.UnloadZone(loadedGallery.ZoneID);
            Assert.AreSame(loadedGallery, loadedWorld.GetZone(loadedGallery.ZoneID));
            Assert.True(CinderholdPumpGallery.TryUse(loadedActor, town, true, loadedWorld, out blocked));
            Assert.False(blocked.Success);

            loadedWorld.SettlementManager.GetOrCreateSettlement(town.ZoneID, loadedWorld.WorldMap.GetPOI(6, 6)).GetSite("Pump").Stage = RepairStage.StableRepair;
            Assert.True(CinderholdPumpGallery.TryUse(loadedActor, town, true, loadedWorld, out var revisit));
            Assert.True(revisit.Success, revisit.ErrorReason);
            Assert.AreSame(loadedGallery, revisit.NewZone);
            Assert.IsEmpty(loadedGallery.GetReadOnlyEntitiesWithPart<ContainerPart>().Single().GetPart<ContainerPart>().Contents);
            string returnHint = CinderholdPumpGallery.ArrivalHint(loadedGallery);
            StringAssert.DoesNotContain("hatchet", returnHint);
            StringAssert.Contains("east passage", returnHint);
            Assert.AreEqual(1, loadedActor.GetPart<InventoryPart>().Objects.Count(i => i.BlueprintName == "Hatchet"));
            Assert.AreEqual(1, loadedWorld.GetConnections(loadedGallery.ZoneID).Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OccupiedLadderAllowsAdjacentArrivalAndReturn(bool furniture)
        {
            var world = SetUpPump(84, out var pump);
            world.SettlementManager.GetOrCreateSettlement(Zone.ZoneID, world.WorldMap.GetPOI(6, 6)).GetSite("Pump").Stage = RepairStage.StableRepair;
            var gallery = world.GetZone(CinderholdPumpGallery.Gallery);
            var ladder = gallery.GetReadOnlyEntitiesWithPart<StairsUpPart>().Single();
            var (x, y) = gallery.GetEntityPosition(ladder);
            var blocker = furniture ? Factory.CreateEntity("Crate") : new Entity { BlueprintName = "Waiting companion" };
            if (!furniture) blocker.SetTag("Creature");
            Assert.True(gallery.AddEntity(blocker, x, y));
            Assert.True(CinderholdPumpGallery.TryUse(Actor, Zone, true, world, out var descent));
            Assert.True(descent.Success, descent.ErrorReason);
            Assert.AreEqual(1, SpatialQuery.Distance(gallery, Actor, ladder));
            Assert.AreEqual((x, y), gallery.GetEntityPosition(blocker));
            world.SetActiveZone(gallery);
            var (px, py) = Zone.GetEntityPosition(pump);
            Place("Crate", px, py - 1);
            Assert.True(CinderholdPumpGallery.TryUse(Actor, gallery, false, world, out var ascent));
            Assert.True(ascent.Success, ascent.ErrorReason);
            Assert.AreEqual(1, SpatialQuery.Distance(Zone, Actor, pump));
            Assert.AreNotEqual((px, py - 1), Zone.GetEntityPosition(Actor));
        }
    }
}
