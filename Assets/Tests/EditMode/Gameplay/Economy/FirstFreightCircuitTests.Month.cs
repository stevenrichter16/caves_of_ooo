using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FirstFreightCircuitTests
    {
        void Workshop(Entity shop, string product, string use, int fee, int lots)
        {
            var job = ShopSupplyPart.Find(shop, use);
            job.LandedLimit = 20; job.ContractPrice = 18;
            int target = CommercialStock.Read(shop, product).Ordinary;
            Assert.True(BusinessAction.Try(t => LocalSupplyPart.TrySetUp(scope.Factory, shop, product,
                target, lots, t, outward.Concat(back).ToArray())), $"workshop for {product} target {target}");
            var producer = shop.GetPart<LocalSupplyPart>();
            shop.AddPart(new PaidCounterWorkPart { Use = use, Fee = fee, Customer = producer.Worker });
            TurnManager.World.AddPart(new CounterSchedulePart { Merchant = shop, CounterID = use,
                Client = producer.Worker, Use = use, NextTick = Day - 1 });
        }

        int Drams() => new[] { home, away, worker, home.GetPart<LocalSupplyPart>().Worker,
            away.GetPart<LocalSupplyPart>().Worker }.Sum(WorkEscrowPart.RetailBalance);

        static string Accounts(Entity shop)
        {
            var maker = shop.GetPart<LocalSupplyPart>();
            var work = shop.GetPart<PaidCounterWorkPart>();
            return $"{shop.BlueprintName} made {maker.BatchesMade} used {work.Completed} fees {work.Earned}" +
                $" purse {TradeSystem.GetDrams(shop)} worker {TradeSystem.GetDrams(maker.Worker)}" +
                $" shelf {CommercialStock.Read(shop, maker.Goods).Ordinary}/{maker.Target} " +
                $"input {CommercialStock.Read(shop, shop.GetPart<ShopSupplyPart>().Goods).Available}";
        }

        [Test]
        public void BothBusinessesWorkThroughTheLastWeekOfAnUnvisitedMonth()
        {
            Workshop(home, "LampOil", Records, 17, 15);
            Workshop(away, "InkVial", Lighting, 11, 15);
            var service = OpenService();
            int money = Drams();
            for (int i = 0; i < 15; i++)
            {
                clock.AdvanceClock(2 * Day);
                string state = $"window {i+1} {service.Hold} {State()} {Accounts(home)} {Accounts(away)}";
                TestContext.WriteLine(state);
                Assert.AreEqual(money, Drams(), state);
                Assert.AreEqual(i+1, service.Departures, state);
                Assert.IsEmpty(schedule.Workers, state);
                foreach (var shop in new[] { home, away })
                {
                    var sale = FreightStopsPart.Order(shop, service.LastOrderID + (shop == home ? ".home" : ""));
                    Assert.NotNull(sale, state);
                    Assert.AreEqual(CommercialPhase.Accepted, sale.Phase, state);
                    Assert.GreaterOrEqual(sale.UsedAt, sale.ReceivedAt, state);
                    Assert.AreEqual(i + 1, shop.GetPart<PaidCounterWorkPart>().Completed, state);
                    Assert.AreEqual(i + 1, shop.GetPart<LocalSupplyPart>().BatchesMade, state);
                }
                Assert.AreEqual(4 * (i + 1), TradeSystem.GetDrams(worker), state);
            }
            Assert.AreSame(player, clock.CurrentActor);
            Assert.False(map.SettlementManager.HasExistingCondition(away.SpatialZone.ZoneID, "Quillhold.DesksLit"));
        }
    }
}
