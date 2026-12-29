using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class HollowLogArchiveScoutTests
    {
        [Test]
        public void CompareOrdinaryChopArchives()
        {
            using (var scope = new HaulingContentScope())
            {
                var root = Environment.GetEnvironmentVariable("COO_HOLLOW_ARCHIVES");
                GameSessionState Load(string name) => SaveGameService.LoadState(
                    Directory.GetFiles(Path.Combine(root, name), "Quick.sav.gz", SearchOption.AllDirectories).Single(), scope.Factory);
                var before = Load("BeforeChop");
                var beforeZone = before.ZoneManager.ActiveZone;
                var origin = beforeZone.GetCell(48, 4);
                var log = origin.Occupants.Single(entity => entity.BlueprintName == "HollowLog");
                var contents = log.GetPart<ContainerPart>().Contents.ToArray();
                var beforePack = before.Player.GetPart<InventoryPart>();
                var hadHatchet = beforePack.Objects.Single(entity => entity.BlueprintName == "Hatchet");
                Assert.That(contents.Select(entity => entity.BlueprintName), Is.EquivalentTo(new[] { "DuelistsKnotTrinket", "FireMoss" }));
                Assert.IsFalse(beforePack.Objects.Any(entity => entity.BlueprintName == "SalvagedTimber"));
                Assert.IsFalse(beforePack.EquippedItems.Values.Contains(hadHatchet));

                var spilled = Load("Spilled");
                var spilledZone = spilled.ZoneManager.ActiveZone;
                var onGround = spilledZone.GetCell(48, 4).Occupants;
                Assert.IsFalse(spilledZone.GetReadOnlyEntities().Any(entity => entity.ID == log.ID));
                foreach (var item in contents)
                {
                    var dropped = onGround.Single(entity => entity.ID == item.ID);
                    Assert.AreEqual(item.BlueprintName, dropped.BlueprintName);
                    Assert.AreEqual(item.GetPart<StackerPart>()?.StackCount, dropped.GetPart<StackerPart>()?.StackCount);
                }
                var spilledPack = spilled.Player.GetPart<InventoryPart>();
                Assert.AreEqual(hadHatchet.ID, spilledPack.Objects.Single(entity => entity.BlueprintName == "Hatchet").ID);
                var timber = spilledPack.Objects.Single(entity => entity.BlueprintName == "SalvagedTimber");
                Assert.AreEqual(1, timber.GetPart<StackerPart>()?.StackCount ?? 1);
                Assert.AreEqual(10, spilled.TurnManager.TickCount - before.TurnManager.TickCount);

                var recovered = Load("Recovered");
                var recoveredPack = recovered.Player.GetPart<InventoryPart>();
                var recoveredItems = recoveredPack.Objects.Concat(recoveredPack.EquippedItems.Values).ToArray();
                foreach (var item in contents) Assert.That(recoveredItems.Select(entity => entity.ID), Does.Contain(item.ID));
                Assert.IsFalse(recovered.ZoneManager.ActiveZone.GetCell(48, 4).Occupants.Any(entity => contents.Any(item => item.ID == entity.ID)));
                Assert.AreEqual(timber.ID, recoveredPack.Objects.Single(entity => entity.BlueprintName == "SalvagedTimber").ID);
                Console.WriteLine($"CHOP-AUDIT log={log.ID} hatchet={hadHatchet.ID} timber={timber.ID} payload={string.Join(",", contents.Select(e => e.BlueprintName + ":" + e.ID + ":" + (e.GetPart<StackerPart>()?.StackCount ?? 1)))} before={before.TurnManager.TickCount} spilled={spilled.TurnManager.TickCount} recovered={recovered.TurnManager.TickCount}");
            }
        }

        [Test]
        public void CompareOrdinaryDeadTreeArchives()
        {
            using (var scope = new HaulingContentScope())
            {
                var root = Environment.GetEnvironmentVariable("COO_HOLLOW_ARCHIVES");
                GameSessionState Load(string name) => SaveGameService.LoadState(
                    Directory.GetFiles(Path.Combine(root, name), "Quick.sav.gz", SearchOption.AllDirectories).Single(), scope.Factory);
                Entity PackItem(GameSessionState state, string blueprint) => state.Player.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == blueprint);
                var before = Load("BeforeTree");
                var beforeZone = before.ZoneManager.ActiveZone;
                var beforeCell = beforeZone.GetCell(42, 12);
                var tree = beforeCell.Occupants.Single(entity => entity.BlueprintName == "DeadTree");
                Assert.True(tree.GetPart<PhysicsPart>().Solid);
                int waterBefore = beforeZone.TileState.CoatingTurns(42, 12, "water");
                Assert.Greater(waterBefore, 0);
                Assert.That(beforeZone.GetEntityPosition(before.Player), Is.EqualTo((41, 12)));
                Assert.AreEqual(1, PackItem(before, "SalvagedTimber").GetPart<StackerPart>().StackCount);

                var after = Load("AfterTree");
                var afterZone = after.ZoneManager.ActiveZone;
                var afterCell = afterZone.GetCell(42, 12);
                Assert.AreEqual(beforeZone.ZoneID, afterZone.ZoneID);
                Assert.That(afterZone.GetEntityPosition(after.Player), Is.EqualTo((42, 12)));
                Assert.IsFalse(afterZone.GetReadOnlyEntities().Any(entity => entity.ID == tree.ID));
                Assert.AreEqual(waterBefore, afterZone.TileState.CoatingTurns(42, 12, "water"));
                var timber = PackItem(after, "SalvagedTimber");
                Assert.AreEqual(3, timber.GetPart<StackerPart>().StackCount);
                var hatchet = PackItem(after, "Hatchet");
                Assert.AreEqual(PackItem(before, "Hatchet").ID, hatchet.ID);
                Assert.AreEqual(20, after.TurnManager.TickCount - before.TurnManager.TickCount);
                Console.WriteLine($"TREE-AUDIT tree={tree.ID} hatchet={hatchet.ID} timber={timber.ID} water={waterBefore} before={before.TurnManager.TickCount} after={after.TurnManager.TickCount}");
            }
        }
    }
}
