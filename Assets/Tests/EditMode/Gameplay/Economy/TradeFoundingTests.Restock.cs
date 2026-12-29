using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        IEnumerable<Entity> WildReedfrogs()
        {
            for (int y = 0; y < 20; y++)
            for (int x = 0; x < 20; x++)
            {
                if (map.WorldMap.GetBiome(x, y) != BiomeType.Sodden) continue;
                var zone = map.GetZone(WorldMap.ToZoneID(x, y));
                foreach (var frog in zone.GetReadOnlyEntitiesWithPart<BrainPart>().ToArray())
                    if (frog.BlueprintName == "Reedfrog" && !frog.HasTag("Stockyard")
                        && TradePosts.Stances(frog).Any(p => LocalPorterPart.ClearStep(player, zone, zone.GetCell(p.X, p.Y))))
                        yield return frog;
            }
        }

        InventoryAction PenAction(Entity target, string name)
        {
            var cell = target.SpatialZone.GetEntityCell(target);
            return WorldInteractionSystem.GatherCellActions(target, cell, player).SingleOrDefault(a => a.Name == name);
        }

        void ApproachPen(Entity gate)
        {
            // An arbitrary empty neighbor may be a vacant stall inside the pen.
            Meet(gate, gate.GetPart<TendedPenPart>().Approach(gate.SpatialZone.GetEntityCell(gate)));
        }

        [TestCase(64)]
        [TestCase(1)]
        public void ReedfrogPenReplacementWorkerUsesOilBoughtDuringVacancyThenReturnsToLiveHarvests(int seed)
        {
            Open(seed, true, 50, true, renewable: true);
            TradeSystem.SetDrams(player, 100);
            clock.AdvanceClock(2 * RenewalDay - 1);
            var job = service.Home.GetPart<LocalSupplyPart>();
            foreach (var frog in OilShift.Source.GetPart<TendedPenPart>().Stock().ToArray())
                CombatSystem.HandleDeath(frog, null, frog.SpatialZone);
            CombatSystem.HandleDeath(job.Worker, null, job.Worker.SpatialZone);
            int batches = job.BatchesMade, picked = OilShift.Crop.Gathered;
            clock.AdvanceClock(4 * RenewalDay);
            var away = player.SpatialZone;
            Meet(service.Home);
            for (int i = 0; i < 2; i++)
            {
                var gourd = scope.Factory.CreateEntity("FrogOil");
                Assert.True(player.GetPart<InventoryPart>().AddObject(gourd));
                Assert.True(TradeSystem.SellToTrader(player, service.Home, gourd));
            }
            clock.AdvanceClock(RenewalDay);
            Assert.AreEqual(batches, job.BatchesMade);
            var at = Meet(job.Station);
            Assert.True(HireFromMenu(job.Station, at, HireRow(job.Station, at).Command));
            clock.LeaveActiveZone(job.Worker);
            void LeaveTown()
            {
                Assert.True(player.SpatialZone.TryTransferEntityTo(player, away, 2, 2));
                map.SetActiveZone(away);
                SettlementRuntime.ActiveZone = away;
            }
            LeaveTown();
            clock.AdvanceClock(4 * RenewalDay);
            Assert.AreEqual(batches + 1, job.BatchesMade, Report());
            Assert.AreEqual(picked, OilShift.Crop.Gathered);
            var gate = OilShift.Source;
            foreach (var frog in WildReedfrogs().Take(2).ToArray())
            {
                Meet(frog);
                Assert.True(InventorySystem.PerformAction(player, frog, PenAction(frog, "CatchAlive").Command, frog.SpatialZone));
                ApproachPen(gate);
                var restock = PenAction(gate, "RestockPen");
                Assert.False(restock.IsDisabled, restock.DisabledReason);
                Assert.True(InventorySystem.PerformAction(player, gate, restock.Command, gate.SpatialZone));
            }
            Assert.AreEqual(2, gate.GetPart<TendedPenPart>().Stock().Count());
            LeaveTown();
            Reload();
            var routes = new[] { service, Line(TradeFounding.OilRoad) };
            int Used(TradeServicePart route) =>
                CommercialHistoryPart.Ledger(route.Away, route.ServiceID, false).Count
                + route.Away.Parts.OfType<CommercialOrderPart>().Count(o => o.Purpose == route.Use
                    && o.Phase == CommercialPhase.Accepted && o.UsedAt >= 0);
            var before = routes.Select(Used).ToArray();
            clock.AdvanceClock(20 * RenewalDay);
            Assert.Greater(OilShift.Crop.Gathered, picked + 10, Report());
            Assert.Greater(service.Home.GetPart<LocalSupplyPart>().BatchesMade, batches + 6, Report());
            for (int i = 0; i < routes.Length; i++)
                Assert.Greater(Used(routes[i]), before[i] + 3, Report());
        }

        sealed class InterruptRestock : Part
        {
            internal System.Action Interrupt;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Interrupt();
                return true;
            }
        }

        [Test]
        public void ReedfrogPenRestockRechecksBothOwnersAfterActionObservers()
        {
            Open(64, true, 50, true, renewable: true);
            var frog = WildReedfrogs().First();
            // An animal saved before the blueprint acquired its opt-in still works.
            frog.Tags.Remove("HandCatchable");
            Meet(frog);
            var pack = player.GetPart<InventoryPart>();
            var command = PenAction(frog, "CatchAlive").Command;
            var interrupt = new InterruptRestock { Interrupt = () => frog.SetTag("Owned") };
            player.AddPart(interrupt);
            Assert.False(InventorySystem.PerformAction(player, frog, command, map.ActiveZone));
            Assert.AreSame(map.ActiveZone, frog.SpatialZone);
            Assert.False(pack.Objects.Any(i => i.HasPart<LiveCatchPart>()));
            Assert.True(frog.HasTag("Owned"));
            frog.Tags.Remove("Owned");
            player.RemovePart(interrupt);
            Assert.True(InventorySystem.PerformAction(player, frog, command, map.ActiveZone));
            var gate = OilShift.Source;
            var pen = gate.GetPart<TendedPenPart>();
            var first = pen.Stock().First();
            var position = first.SpatialZone.GetEntityCell(first);
            gate.SpatialZone.RemoveEntity(first);
            ApproachPen(gate);
            var restock = PenAction(gate, "RestockPen").Command;
            interrupt.Interrupt = () => gate.SpatialZone.AddEntity(first, position.X, position.Y);
            player.AddPart(interrupt);
            Assert.False(InventorySystem.PerformAction(player, gate, restock, map.ActiveZone));
            Assert.AreSame(frog, pack.Objects.Single(i => i.HasPart<LiveCatchPart>()).GetPart<LiveCatchPart>().Animal);
            Assert.IsNull(frog.SpatialZone);
            Assert.False(frog.HasTag("Stockyard"));
            Assert.AreEqual(2, pen.Stock().Count());
        }

        [Test]
        public void ReedfrogPenRestockCarriesRealWildAnimalsThroughSaveAndResumesHarvest()
        {
            Open(64, true, 50, true, renewable: true);
            var pen = OilShift.Source.GetPart<TendedPenPart>();
            foreach (var frog in pen.Stock().ToArray()) CombatSystem.HandleDeath(frog, null, frog.SpatialZone);
            Assert.IsEmpty(pen.Stock());
            ApproachPen(OilShift.Source);
            Assert.True(PenAction(OilShift.Source, "RestockPen").IsDisabled);
            var wild = WildReedfrogs().Take(2).ToArray();
            Assert.AreEqual(2, wild.Length);
            var ids = wild.Select(f => f.ID).ToArray();
            var pack = player.GetPart<InventoryPart>();
            foreach (var frog in wild)
            {
                Meet(frog);
                var zone = frog.SpatialZone;
                var action = PenAction(frog, "CatchAlive");
                Assert.NotNull(action);
                Assert.AreEqual(ActionTime.OneAction, action.Time);
                Assert.True(InventorySystem.PerformAction(player, frog, action.Command, zone));
                Assert.IsNull(frog.SpatialZone);
                Assert.False(clock.IsRegistered(frog));
                Assert.False(InventorySystem.PerformAction(player, frog, action.Command, zone));
                var item = pack.Objects.Single(i => i.GetPart<LiveCatchPart>()?.Animal == frog);
                Assert.False(pack.CanConsumeOne(item));
                Assert.False(TradeSystem.CanBeTraded(item, player, service.Home, "Sell"));
                Assert.False(item.HasPart<StackerPart>());
            }
            Reload();
            var gate = OilShift.Source;
            ApproachPen(gate);
            foreach (var id in ids)
            {
                var action = PenAction(gate, "RestockPen");
                Assert.NotNull(action);
                Assert.False(action.IsDisabled, action.DisabledReason);
                Assert.AreEqual(ActionTime.OneAction, action.Time);
                Assert.True(InventorySystem.PerformAction(player, gate, action.Command, gate.SpatialZone));
                Assert.False(InventorySystem.PerformAction(player, gate, action.Command, gate.SpatialZone));
                var settled = gate.GetPart<TendedPenPart>().Stock().Single(f => f.ID == id);
                Assert.True(clock.IsRegistered(settled));
                Assert.IsNull(PenAction(settled, "CatchAlive"));
            }
            Assert.False(player.GetPart<InventoryPart>().Objects.Any(i => i.HasPart<LiveCatchPart>()));
            Assert.True(player.SpatialZone.TryTransferEntityTo(player, map.CachedZones["Overworld.10.10.1"], 2, 2));
            map.SetActiveZone(player.SpatialZone);
            SettlementRuntime.ActiveZone = player.SpatialZone;
            Reload();
            CollectionAssert.AreEquivalent(ids, OilShift.Source.GetPart<TendedPenPart>().Stock().Select(f => f.ID));
            clock.AdvanceClock(RenewalDay - 1);
            Assert.AreEqual(2, OilShift.Crop.Gathered);
            Assert.AreEqual(1, service.Home.GetPart<LocalSupplyPart>().BatchesMade);
        }

        [Test]
        public void ReedfrogPenRestockRefusesTheftAndOverfillingAndAllowsRelease()
        {
            Open(64, true, 50, true, renewable: true);
            var frog = WildReedfrogs().First();
            Meet(frog);
            var command = PenAction(frog, "CatchAlive").Command;
            var pack = player.GetPart<InventoryPart>();
            int max = pack.MaxWeight;
            pack.MaxWeight = pack.GetCarriedWeight();
            Assert.True(PenAction(frog, "CatchAlive").IsDisabled);
            Assert.False(InventorySystem.PerformAction(player, frog, command, map.ActiveZone));
            pack.MaxWeight = max;
            frog.SetTag("Stockyard", OilShift.Source.ID);
            Assert.IsNull(PenAction(frog, "CatchAlive"));
            Assert.False(InventorySystem.PerformAction(player, frog, command, map.ActiveZone));
            frog.Tags.Remove("Stockyard");
            Assert.True(InventorySystem.PerformAction(player, frog, command, map.ActiveZone));
            var item = pack.Objects.Single(i => i.HasPart<LiveCatchPart>());
            var gate = OilShift.Source;
            ApproachPen(gate);
            Assert.True(PenAction(gate, "RestockPen").IsDisabled);
            foreach (var stance in TradePosts.Stances(player))
            {
                var at = map.ActiveZone.GetCell(stance.X, stance.Y);
                at.IsVisible = at.Explored = true;
            }
            var release = InventorySystem.GetActions(player, item).Single(a => a.Name == "ReleaseAnimal");
            Assert.True(InventorySystem.PerformAction(player, item, release.Command, map.ActiveZone));
            Assert.AreSame(map.ActiveZone, frog.SpatialZone);
            Assert.IsFalse(frog.HasTag("Stockyard"));
            Assert.False(InventorySystem.PerformAction(player, item, release.Command, map.ActiveZone));
            Assert.False(pack.Contains(item));
            Assert.AreEqual(2, gate.GetPart<TendedPenPart>().Stock().Count());
        }
    }
}
