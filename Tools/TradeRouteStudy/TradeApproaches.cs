using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        // A counter can also spend an uncommitted retail unit. Check the
        // first appointment before the oil porter even has a window.
        [Test]
        public void BenchmarkLocalFuel()
        {
            using var log = new StreamWriter("local-fuel.csv");
            log.WriteLine("seed,tick,opening,retained,remaining,dispatch,refills,earned,change");
            foreach (int seed in new[] { 64, 704860946, 12, 19 })
            {
                Open(seed, true, 50, true, renewable: true);
                long money = Money();
                var fuel = world.Parts.OfType<TradeServicePart>().Single(l => l.ServiceID == TradeFounding.OilRoad);
                var job = fuel.Away.Parts.OfType<PaidCounterWorkPart>().Single(j => j.Use == fuel.Use);
                var opening = CommercialStock.Read(fuel.Away, "LampOil");
                var lot = opening.FindLot(1);
                clock.AdvanceClock(RenewalDay - 1);
                int remaining = CommercialStock.Read(fuel.Away, "LampOil").Ordinary;
                log.WriteLine($"{seed},{clock.TickCount},{opening.Ordinary},{opening.Retained},{remaining},"
                    + $"{fuel.Departures},{job.Completed},{job.Earned},{Money() - money}");
                Assert.AreEqual(0, fuel.Departures);
                Assert.AreEqual(seed == 64 ? 0 : 1, job.Completed);
                Assert.AreEqual(job.Completed, opening.Ordinary - remaining);
                if (job.Completed > 0) Assert.AreEqual(lot.ID, job.LastLotID);
                Assert.AreEqual(job.Completed * job.Fee, job.Earned);
                Assert.AreEqual(money, Money());
            }
        }

        // Both treatments warm the same endpoint before enrollment. Only the
        // position of one living hostile changes. No active world is edited.
        [TestCase(6), TestCase(16), TestCase(20), TestCase(1729), TestCase(11)]
        public void BenchmarkApproaches(int seed)
        {
            bool incoming = seed == 11;
            string endpoint = incoming ? TradeFounding.Wellmeet : TradeFounding.Sill;
            using var log = new StreamWriter($"approaches-{seed}.csv") { AutoFlush = true };
            log.WriteLine("seed,moved,site,hostile,x,y,role,exposed,clear,oil,spikes,fuel,rations,barter,salt,reclaimed,roasts,heldRations,drams,change");
            foreach (bool move in new[] { false, true })
            {
                Entity enemy = null;
                void Prepare()
                {
                    var zone = map.GetZone(endpoint);
                    enemy = zone.GetEntitiesWithTag("Creature").Single(e => incoming
                        ? e.BlueprintName == "DirtGnome" && zone.GetEntityCell(e).X == 27
                        : e.BlueprintName == "SootGremlin");
                    if (!move) return;
                    var safe = (from x in Enumerable.Range(0, 5)
                                from y in Enumerable.Range(0, 5)
                                where LocalPorterPart.ClearStep(enemy, zone, zone.GetCell(x, y))
                                select zone.GetCell(x, y)).First();
                    Assert.True(zone.MoveEntity(enemy, safe.X, safe.Y));
                }
                Open(seed, false, 50, true, Prepare, renewable: true);
                var site = map.CachedZones[endpoint];
                var position = site.GetEntityCell(enemy);
                var lines = world.Parts.OfType<TradeServicePart>().ToArray();
                var ration = lines.Single(l => l.ServiceID == TradeFounding.RationRoad);
                var porter = ration.Worker;
                Assert.True(FactionManager.IsHostile(enemy, porter));
                var rules = new WalkRules { ExtraWeight = incoming ? 2 : 1 };
                var ground = new TravelGround(map, endpoint, porter, rules);
                bool Clear(TravelPoint at) => ground.Read(at, false).Risk == WalkRisk.Clear;
                // Allow every crossing on every edge, even those outside the
                // authored corridor. A safe trip still has to cross this zone.
                var border = (from x in Enumerable.Range(0, Zone.Width)
                              from y in Enumerable.Range(0, Zone.Height)
                              where x == 0 || y == 0 || x == Zone.Width - 1 || y == Zone.Height - 1
                              let p = new TravelPoint(endpoint, x, y)
                              where ground.Read(p, false).AllowsCrossing
                              select p).ToArray();
                string[] roles = incoming ? new[] { "Quartermaster", "Merchant", "Farmer", "WellKeeper" } : new[] { "Provisioner" };
                var results = roles.Select(role =>
                {
                    var desk = site.GetEntitiesWithTag("Creature").Where(e => e.BlueprintName == role)
                        .OrderBy(e => site.GetEntityCell(e).Y).ThenBy(e => site.GetEntityCell(e).X)
                        .First(MerchantStockService.CounterAvailable);
                    var stances = TradePosts.Stances(desk).ToArray();
                    WalkPlan Walk(bool clearOnly) => TravelPlanner.Plan(map, porter, new[] { endpoint },
                        incoming ? border : stances, incoming ? stances : border, new WalkRules
                        {
                            ExtraWeight = rules.ExtraWeight,
                            MayTraverse = (a, b) => !clearOnly || Clear(b)
                        });
                    var preferred = Walk(false);
                    return (role, exposed: preferred.Success ? preferred.ExposedVisits : -1, clear: Walk(true).Success);
                }).ToArray();

                long money = Money();
                clock.AdvanceClock(2 * RenewalDay - 1);
                var stage = ration.Away.GetPart<ForwardStockPart>();
                var held = stage.Waiting;
                clock.AdvanceClock(160 * RenewalDay - 1 - clock.TickCount);
                int Uses(string id)
                {
                    var line = lines.SingleOrDefault(l => l.ServiceID == id);
                    if (line == null) return 0;
                    return CommercialHistoryPart.Ledger(line.Away, id, false).Count
                        + line.Away.Parts.OfType<CommercialOrderPart>().Count(o => o.Purpose == line.Use
                            && o.Phase == CommercialPhase.Accepted && o.UsedAt >= 0);
                }
                var kitchen = world.GetPart<FieldKitchenPart>();
                var work = new[] { Uses(TradeFounding.FirstRoad), Uses(TradeFounding.SpikeRoad), Uses(TradeFounding.OilRoad),
                    Uses(TradeFounding.RationRoad), world.GetPart<BarterCircuitPart>()?.Away.GetPart<BarterDemandPart>().Consumed ?? 0,
                    Uses(TradeFounding.IntakeRoad) };
                foreach (var result in results)
                    log.WriteLine($"{seed},{move},{endpoint},{enemy.BlueprintName},{position.X},{position.Y},{result.role},{result.exposed},{result.clear},"
                        + $"{string.Join(",", work)},{kitchen.Reclaimed},{kitchen.Roasts},{(stage.Waiting == null ? 0 : 1)},{money},{Money()-money}");
                Assert.AreEqual(money, Money());
                Assert.AreEqual(move, results.Any(r => r.clear));
                if (!move && incoming)
                {
                    Assert.NotNull(held);
                    Assert.AreSame(held, stage.Waiting);
                    Assert.AreEqual(held.LotID, held.Cargo.ID);
                    Assert.AreSame(ration.Away, held.Cargo.GetPart<PhysicsPart>().InInventory);
                    Assert.AreEqual(1, BarterDeal.Units(held.Cargo));
                }
                int[] expected = move ? Enumerable.Repeat(80, 6).ToArray()
                    : incoming ? new[] { 80, 80, 80, 0, 0, 0 } : new[] { 0, 50, 0, 80, 80, 80 };
                CollectionAssert.AreEqual(expected, work);
            }
        }
    }
}
