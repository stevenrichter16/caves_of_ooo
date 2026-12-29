using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class StumpTrapBoxReplayAudit
    {
        [Test]
        public void TheLedgeCacheKeepsTheOnlyMaterializedCatch()
        {
            using (var scope = new HaulingContentScope())
            {
                var archive = Environment.GetEnvironmentVariable("COO_STUMP_ARCHIVE");
                var staged = Environment.GetEnvironmentVariable("COO_STUMP_RESULT");
                var before = SaveGameService.LoadState(archive, scope.Factory);
                var after = SaveGameService.LoadState(staged, scope.Factory);
                var a = before.ZoneManager.ActiveZone;
                var b = after.ZoneManager.ActiveZone;
                Assert.AreEqual("Overworld.2.5.0", a.ZoneID);
                Assert.AreEqual(a.ZoneID, b.ZoneID);
                Assert.AreEqual((44,12), a.GetEntityPosition(before.Player));
                Assert.AreEqual((44,12), b.GetEntityPosition(after.Player));
                var trap = a.GetCell(45,12).Occupants.Single(entity => entity.HasPart<FishTrapPart>());
                var box = a.GetCell(45,13).Occupants.Single(entity => entity.BlueprintName == "CampBox");
                var storedTrap = b.GetCell(45,12).Occupants.Single(entity => entity.ID == trap.ID);
                var storedBox = b.GetCell(45,13).Occupants.Single(entity => entity.ID == box.ID);
                Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
                Assert.AreEqual(0, storedTrap.GetPart<FishTrapPart>().Held);
                Assert.AreEqual(1, trap.GetPart<FishTrapPart>().HeldNow(a, before.TurnManager.TickCount));
                Assert.AreEqual(10, after.TurnManager.TickCount - before.TurnManager.TickCount);
                Assert.True(FishPond.TryFind(a, 45, 12, out var olderAnchor));
                Assert.True(FishPond.TryFind(b, 45, 12, out var newerAnchor));
                Assert.AreEqual(olderAnchor.ID, newerAnchor.ID);
                var stock = newerAnchor.GetPart<FishStockPart>();
                var priorStock = olderAnchor.GetPart<FishStockPart>();
                Assert.AreEqual((priorStock?.AvailableAt(before.TurnManager.TickCount) ?? stock.Capacity) - 1, stock.Available);
                var fish = storedBox.GetPart<ContainerPart>().Contents.Single();
                Assert.AreEqual("LakePerch", fish.BlueprintName);
                Assert.AreEqual(1, fish.GetPart<StackerPart>().StackCount);
                Assert.AreSame(storedBox, fish.GetPart<PhysicsPart>().InInventory);
                Assert.False(after.Player.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == "LakePerch"));
                Assert.AreEqual(box.GetPart<DestructiblePart>().HP, storedBox.GetPart<DestructiblePart>().HP);
                Console.WriteLine($"CACHE-AUDIT trap={trap.ID} box={box.ID} fish={fish.ID} source={newerAnchor.ID} stock={stock.Available}/{stock.Capacity} before={before.TurnManager.TickCount} after={after.TurnManager.TickCount}");
            }
        }
    }
}
