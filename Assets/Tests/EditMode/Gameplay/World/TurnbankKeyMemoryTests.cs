using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class TurnbankKeyMemoryTests
    {
        private DensityLootTestScope scope;
        private OverworldZoneManager manager;
        private Zone zone;
        private Entity player, key, sack, previousPlayer;
        private static readonly MethodInfo Recall = typeof(SpreadWayhousePlan).Assembly
            .GetType("CavesOfOoo.Core.TurnbankKeyMemory").GetMethod("LastLeftInSack", BindingFlags.NonPublic | BindingFlags.Static);

        [SetUp]
        public void SetUp()
        {
            previousPlayer = StoryletPart.LocalPlayer;
            scope = new DensityLootTestScope();
            manager = OverworldZoneManager.CreateDetached(scope.Factory, 1, true);
            manager.SetActiveZone(manager.Wayhouse.ZoneID);
            zone = manager.ActiveZone;
            sack = zone.GetReadOnlyEntities().Single(e => e.GetProperty(SpreadWayhouseBuilder.RoleKey) == "key-sack");
            key = sack.GetPart<ContainerPart>().Contents.Single();
            var cell = zone.GetEntityCell(sack);
            player = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player, cell.X + 1, cell.Y));
            StoryletPart.LocalPlayer = player;
        }

        [TearDown]
        public void TearDown()
        {
            scope?.Dispose();
            StoryletPart.LocalPlayer = previousPlayer;
        }

        private bool LastLeft(Entity who = null, string worldKey = null, string zoneID = null)
            => (bool)Recall.Invoke(null, new object[] { who ?? player, worldKey ?? manager.Exploration.WorldKey, zoneID ?? zone.ZoneID });

        [Test]
        public void ReturningTheKeyIsRememberedAcrossSaveUntilThePlayerTakesItBack()
        {
            Assert.False(LastLeft(), "A key already in its sack says nothing about who placed it.");
            Assert.True(InventorySystem.TakeFromContainer(player, sack, key));
            Assert.False(LastLeft());
            Assert.True(InventorySystem.PutInContainer(player, sack, key));
            Assert.True(LastLeft());

            using var bytes = new MemoryStream();
            SaveGraphSerializer.SaveEntityBody(player, new SaveWriter(bytes));
            bytes.Position = 0;
            var loaded = new Entity();
            SaveGraphSerializer.LoadEntityBody(loaded, new SaveReader(bytes, scope.Factory));
            Assert.True(LastLeft(loaded));
            Assert.False(LastLeft(loaded, Guid.NewGuid().ToString("N")));
            Assert.False(LastLeft(loaded, zoneID: WorldMap.StartingZoneID));

            var other = scope.Factory.CreateEntity("Player");
            var cell = zone.GetEntityCell(sack);
            Assert.True(zone.AddEntity(other, cell.X - 1, cell.Y));
            Assert.True(InventorySystem.TakeFromContainer(other, sack, key));
            Assert.True(LastLeft(), "Another traveler's visit cannot change the player's firsthand history.");
            Assert.True(InventorySystem.PutInContainer(other, sack, key));
            Assert.False(LastLeft(other));
            Assert.True(InventorySystem.TakeFromContainer(player, sack, key));
            Assert.False(LastLeft());
        }

        [Test]
        public void NeitherFailedNorRolledBackTransfersPublishOrRetractTheObservation()
        {
            Assert.True(InventorySystem.TakeFromContainer(player, sack, key));
            var contents = sack.GetPart<ContainerPart>();
            contents.MaxItems = 0;
            Assert.False(InventorySystem.PutInContainer(player, sack, key));
            Assert.False(LastLeft());
            contents.MaxItems = -1;
            var context = new InventoryContext(player, zone);
            var deposit = new InventoryTransaction();
            Assert.True(new PutInContainerCommand(sack, key).Execute(context, deposit).Success);
            Assert.False(LastLeft());
            deposit.Rollback();
            Assert.True(player.GetPart<InventoryPart>().Objects.Contains(key));
            Assert.False(LastLeft());

            Assert.True(InventorySystem.PutInContainer(player, sack, key));
            var withdrawal = new InventoryTransaction();
            Assert.True(new TakeFromContainerCommand(sack, key).Execute(context, withdrawal).Success);
            Assert.True(LastLeft());
            withdrawal.Rollback();
            Assert.True(contents.Contents.Contains(key));
            Assert.True(LastLeft());
        }

        [TestCase("ordinary-key")]
        [TestCase("changed-lock")]
        [TestCase("wrong-physical-owner")]
        [TestCase("copied-sack")]
        [TestCase("ambiguous-door")]
        [TestCase("remote-player")]
        [TestCase("other-zone-argument")]
        [TestCase("uninstalled")]
        public void UnsupportedTransfersRemainOrdinaryAndCannotGrantAClaim(string kind)
        {
            Assert.True(InventorySystem.TakeFromContainer(player, sack, key));
            var cell = zone.GetEntityCell(sack);
            Zone suppliedZone = zone;
            switch (kind)
            {
                case "ordinary-key":
                    key = scope.Factory.CreateEntity("IronKey");
                    key.GetPart<RenderPart>().DisplayName = "Turnbank wayhouse key";
                    key.Properties[SpreadWayhouseBuilder.RoleKey] = "key";
                    Assert.True(player.GetPart<InventoryPart>().AddObject(key));
                    break;
                case "changed-lock":
                    var door = zone.GetReadOnlyEntities().Single(e => e.GetProperty(SpreadWayhouseBuilder.RoleKey) == "door");
                    door.GetPart<LockPart>().KeyId = "another cut";
                    break;
                case "wrong-physical-owner":
                    key.GetPart<PhysicsPart>().InInventory = sack;
                    break;
                case "copied-sack":
                    sack = scope.Factory.CreateEntity("Sack");
                    sack.Properties[SpreadWayhouseBuilder.RoleKey] = "key-sack";
                    Assert.True(zone.AddEntity(sack, cell.X + 1, cell.Y));
                    break;
                case "ambiguous-door":
                    Assert.True(zone.AddEntity(scope.Factory.CreateEntity("VillageDoor"), cell.X + 3, cell.Y + 2));
                    break;
                case "remote-player":
                    Assert.True(zone.RemoveEntity(player));
                    Assert.True(zone.AddEntity(player, cell.X + 4, cell.Y));
                    break;
                case "other-zone-argument":
                    suppliedZone = new Zone(zone.ZoneID);
                    break;
                case "uninstalled":
                    var plan = SpreadWayhousePlan.Restore(SpreadWayhousePlan.BindForSave(manager, null));
                    typeof(OverworldZoneManager).GetProperty("Wayhouse").SetValue(manager, plan);
                    break;
            }
            Assert.True(InventorySystem.ExecuteCommand(new PutInContainerCommand(sack, key), player, suppliedZone).Success);
            Assert.False(LastLeft());
        }

        [Test]
        public void LeavingTheSiteBeforeCommitCannotAssertANewObservation()
        {
            Assert.True(InventorySystem.TakeFromContainer(player, sack, key));
            var transaction = new InventoryTransaction();
            Assert.True(new PutInContainerCommand(sack, key).Execute(new InventoryContext(player, zone), transaction).Success);
            manager.SetActiveZone(new Zone(WorldMap.StartingZoneID));
            transaction.Commit();
            Assert.True(sack.GetPart<ContainerPart>().Contents.Contains(key));
            Assert.False(LastLeft());
        }
    }
}
