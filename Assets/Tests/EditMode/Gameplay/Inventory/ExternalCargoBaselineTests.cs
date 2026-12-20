using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ExternalCargoBaselineTests
    {
        [Test]
        public void BlockedSpillRetainsOneWreckUntilLastRecoveryAndEvictsWithoutRegeneratingCargo()
        {
            using var scope = new HaulingContentScope();
            scope.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            const string away = "Overworld.0.0.0";
            manager.SetActiveZone(new Zone(away));
            manager.UnloadZone(away);
            Assert.False(manager.CachedZones.ContainsKey(away), "The control zone must be evictable without cargo.");
            var zone = new Zone(away);
            manager.SetActiveZone(zone);
            var player = scope.Factory.CreateEntity("Player");
            var box = scope.Factory.CreateEntity("Crate");
            var stock = scope.Factory.CreateEntity("SalvagedTimber");
            var loose = scope.Factory.CreateEntity("KnotflaxCord");
            stock.GetPart<StackerPart>().StackCount = 3;
            var container = box.GetPart<ContainerPart>();
            Assert.True(container.AddItem(stock));
            Assert.True(container.AddItem(loose));
            box.AddPart(new HandlingPart { Weight = 72, Carryable = false, Throwable = false });
            box.AddPart(new ContainerLoadPart());
            box.AddPart(new PublicCargoStoragePart());
            box.AddPart(new CargoFittingsPart { Frame = 1, Revision = 1 });
            Assert.True(zone.AddEntity(player, 10, 10));
            Assert.True(zone.AddEntity(box, 11, 10));
            // Exercise an actual placement refusal without a fake zone implementation.
            stock.SetTag("Vegetation");
            var barren = scope.Factory.CreateEntity("FireClay");
            barren.SetTag("Barren");
            Assert.True(zone.AddEntity(barren, 11, 10));
            Assert.AreEqual(DestroyVerdict.Destroyed, DestructionSystem.Destroy(box, player, zone, "impact"));
            Assert.True(box.HasPart<CargoWreckPart>());
            Assert.AreSame(stock, container.Contents.Single());
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(loose));
            Assert.False(zone.RemoveEntity(box));
            manager.UnloadZone(away);
            Assert.AreSame(zone, manager.CachedZones[away]);
            using var bytes = new MemoryStream();
            GameSessionState.Capture("cargo-wreck", "retained", manager, null, player).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(bytes, scope.Factory));
            var loaded = resumed.ZoneManager;
            var saved = loaded.CachedZones[away];
            var worker = resumed.Player;
            var wreck = saved.GetReadOnlyEntities().Single(e => e.HasPart<CargoWreckPart>());
            var blocked = wreck.GetPart<ContainerPart>().Contents.Single();
            var ground = saved.GetReadOnlyEntities().Single(e => e.HasPart<CargoGroundLotPart>());
            Assert.AreEqual(stock.ID, blocked.ID);
            Assert.AreEqual(loose.ID, ground.ID);
            Assert.AreSame(wreck, blocked.GetPart<PhysicsPart>().InInventory);
            foreach (var c in saved.Cells) c.IsVisible = c.Explored = true;
            Assert.True(InventorySystem.TakeFromContainer(worker, wreck, blocked));
            Assert.IsNull(saved.GetEntityCell(wreck));
            Assert.False(InventorySystem.TakeFromContainer(worker, wreck, blocked));
            Assert.True(ZoneRetention.Retains(saved), "The other ground lot remains.");
            Assert.True(saved.MoveEntity(worker, 11, 10));
            Assert.True(InventorySystem.Pickup(worker, ground, saved));
            Assert.False(ZoneRetention.Retains(saved));
            var pack = worker.GetPart<InventoryPart>();
            Assert.AreEqual(3, pack.Objects.Single(e => e.ID == stock.ID).GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, pack.Objects.Count(e => e.ID == loose.ID));
            var home = new Zone("Overworld.2.8.2");
            loaded.SetActiveZone(home);
            Assert.True(saved.TryTransferEntityTo(worker, home, 10, 10));
            loaded.UnloadZone(away);
            Assert.False(loaded.CachedZones.ContainsKey(away));
            var regenerated = loaded.GetZone(away);
            Assert.NotNull(regenerated);
            Assert.AreNotSame(saved, regenerated);
            Assert.False(regenerated.GetReadOnlyEntities().Any(e => e.ID == stock.ID || e.ID == loose.ID || e.ID == box.ID));
        }

        [Test]
        public void SumpholdPublicCrateKeepsActualStockGripAndSledAfterContinue()
        {
            using var scope = new HaulingContentScope();
            scope.Seed(64);
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 64, true);
            var zone = manager.GetZone("Overworld.15.6.0");
            var crate = zone.GetReadOnlyEntities().Single(e => e.HasPart<PublicCargoStoragePart>());
            var player = scope.Factory.CreateEntity("Player");
            player.GetStat("Strength").BaseValue = 16;
            player.GetStat("Speed").BaseValue = 100;
            Assert.True(zone.AddEntity(player, 21, 19));
            manager.SetActiveZone(zone);
            var cell = zone.GetEntityCell(crate);
            cell.Explored = cell.IsVisible = true;
            var container = crate.GetPart<ContainerPart>();
            var original = container.Contents.Single();
            Assert.AreEqual(72, crate.GetPart<HandlingPart>().Weight);
            Assert.AreEqual(24, PublicCargoStoragePart.CargoLimit);
            Assert.False(container.IsLocked);
            Assert.AreEqual(74, DragRules.WeightOf(crate));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(player, crate, zone));
            Assert.AreEqual(71, player.GetStatValue("Speed"));
            DragSystem.Release(player);
            var sled = scope.Factory.CreateEntity("CargoSled");
            Assert.AreEqual(6, HandlingService.GetWeight(sled));
            Assert.True(player.GetPart<InventoryPart>().AddObject(sled));
            string command = InventorySystem.GetActions(player, sled).Single(a => a.Command.StartsWith("FitCargoSled|" + crate.ID + "|")).Command;
            Assert.True(InventorySystem.PerformAction(player, sled, command, zone));
            Assert.AreEqual(80, DragRules.WeightOf(crate));
            Assert.AreEqual(DragVerdict.Ok, DragSystem.TryGrab(player, crate, zone));
            Assert.AreEqual(84, player.GetStatValue("Speed"));

            using var bytes = new MemoryStream();
            GameSessionState.Capture("cargo-check", "in-hand", manager, null, player).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var resumed = GameSessionState.Load(new SaveReader(bytes, scope.Factory));
            var hauler = resumed.Player;
            var box = DragSystem.GetDragged(hauler);
            Assert.AreEqual(crate.ID, box?.ID);
            Assert.AreEqual(original.ID, box.GetPart<ContainerPart>().Contents.Single().ID);
            var support = box.GetPart<SledLoadPart>().Sled;
            Assert.AreEqual(sled.ID, support.ID);
            Assert.AreSame(box, support.GetPart<CargoSledPart>().Load);
            Assert.AreEqual(80, DragRules.WeightOf(box));
            Assert.AreEqual(84, hauler.GetStatValue("Speed"));
            DragSystem.Release(hauler);
            Assert.AreEqual(100, hauler.GetStatValue("Speed"));
        }
    }
}
