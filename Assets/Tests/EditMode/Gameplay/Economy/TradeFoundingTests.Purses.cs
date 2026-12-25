using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void ArrivingAtHomeOrOnTheRoadDoesNotFundAnotherPersonsErrand()
        {
            Open(64, true, 50, true, renewable: true, visitors: true);
            Assert.AreEqual(6, Callers().Distinct().Count());
            var away = player.SpatialZone;
            var original = Callers().ToDictionary(e => e.ID, TradeSystem.GetDrams);
            void Enter(Entity resident)
            {
                Meet(resident);
                var pack = resident.GetPart<InventoryPart>();
                var goods = pack.Objects.Select(i => (i, BarterDeal.Units(i))).ToList();
                EconomyUpkeep.OnZoneEntered(player, resident.SpatialZone, clock.TickCount);
                CollectionAssert.AreEquivalent(goods, pack.Objects.Select(i => (i, BarterDeal.Units(i))));
                Assert.AreEqual(original[resident.ID], TradeSystem.GetDrams(resident), resident.GetDisplayName());
                Assert.False(resident.IntProperties.ContainsKey(TraderRestockSystem.LastRestockProp));
            }
            foreach (var resident in Callers().ToList()) Enter(resident);
            LeaveVisitor(away);

            var caller = Caller(TradeFounding.IntakeRoad);
            var traveler = caller.ParentEntity;
            TradeSystem.SetDrams(traveler, 0);
            original[traveler.ID] = 0;
            clock.AdvanceClock(Departure(traveler));
            for (int i = 0; i < 35 && traveler.SpatialZone.ZoneID == caller.Home; i++) clock.AdvanceClock(50);
            Assert.AreNotEqual(caller.Home, traveler.SpatialZone.ZoneID);
            Assert.AreNotEqual(caller.Destination, traveler.SpatialZone.ZoneID);
            Enter(traveler);
            Reload();
            Enter(Caller(TradeFounding.IntakeRoad).ParentEntity);
        }

        [Test]
        public void RoadPursesStayFiniteAcrossPaymentsRestockAndContinue()
        {
            Open(64, networkRounds: 2, watches: true);
            Entity Buyer() => world.GetPart<EquipmentAppointmentPart>().Customer;
            Entity Smith() => Line(TradeFounding.SpikeRoad).Home.GetPart<LocalSupplyPart>().Worker;
            IEnumerable<Entity> Accounts()
            {
                foreach (var line in world.Parts.OfType<TradeServicePart>())
                {
                    yield return line.Worker;
                    foreach (var counter in new[] { line.Home, line.Away })
                    {
                        if (counter.GetPart<LocalSupplyPart>() is { } workshop) yield return workshop.Worker;
                        foreach (var order in counter.Parts.OfType<PaidCounterWorkPart>()) yield return order.Customer;
                    }
                }
                yield return world.GetPart<BarterCircuitPart>().Worker;
                foreach (var market in world.Parts.OfType<MarketSupplyPart>()) yield return market.Seller;
                foreach (var guard in world.GetPart<WatchCommissionPart>().Roster) yield return guard;
            }

            Dictionary<string,int> Visit()
            {
                var actors=Accounts().Distinct().ToArray();
                foreach (var resident in actors.Where(a => a.BlueprintName == "Creature"))
                {
                    var face = resident.GetPart<RenderPart>();
                    Assert.AreEqual("@", face.RenderString, face.DisplayName);
                    Assert.AreEqual(10, face.RenderLayer, face.DisplayName);
                }
                var before=actors.ToDictionary(actor=>actor.ID,TradeSystem.GetDrams);
                int Salt(Entity actor) => actor.GetPart<InventoryPart>().Objects
                    .Where(item=>item.BlueprintName=="PaleSalt").Sum(BarterDeal.Units);
                var salt=actors.ToDictionary(actor=>actor,Salt);
                foreach (var zone in actors.Select(actor=>actor.SpatialZone).Distinct())
                    TraderRestockSystem.RestockZone(zone,clock.TickCount);
                foreach (var actor in actors)
                {
                    Assert.False(actor.HasPart<TraderPart>());
                    Assert.AreEqual(before[actor.ID],TradeSystem.GetDrams(actor),actor.GetDisplayName());
                    Assert.AreEqual(salt[actor],Salt(actor),actor.GetDisplayName());
                    Assert.False(actor.IntProperties.ContainsKey(TraderRestockSystem.LastRestockProp),actor.GetDisplayName());
                }
                return before;
            }

            Assert.AreEqual(64,TradeSystem.GetDrams(Buyer()));
            Assert.AreEqual(0,TradeSystem.GetDrams(Smith()));
            Visit();
            int day=WorldClock.DayLengthTicks;
            clock.AdvanceClock(2*day-1);
            Assert.AreEqual(1,world.GetPart<PreservationPart>().Batches,Report());
            Assert.AreEqual(32,TradeSystem.GetDrams(Buyer()),Report());
            Assert.Greater(TradeSystem.GetDrams(Smith()),0);
            Assert.Greater(TradeSystem.GetDrams(Line(TradeFounding.FirstRoad).Worker),0);
            Assert.Greater(TradeSystem.GetDrams(world.GetPart<WatchCommissionPart>().Roster[0]),0);
            var paid=Visit();
            Reload();
            CollectionAssert.AreEquivalent(paid,Visit());
            clock.AdvanceClock(2*day);
            Assert.AreEqual(2,world.GetPart<PreservationPart>().Batches,Report());
            Assert.AreEqual(0,TradeSystem.GetDrams(Buyer()),Report());
            Visit();
        }

        [Test]
        public void UnpaidGuardAndPorterGetNoRestockButVillageTradeStillDoes()
        {
            var zone = new Zone(TradeFounding.Sill);
            Entity Add(string name,int x,int purse)
            {
                var actor=scope.Factory.CreateEntity(name);
                actor.SetTag("Faction","Villagers");
                TradeSystem.SetDrams(actor,purse);
                Assert.True(zone.AddEntity(actor,x,4));
                return actor;
            }
            var guard=Add("Creature",1,3);
            guard.AddPart(new GuardDutyPart());
            var porter=Add("GleanersPorter",2,0);
            var villager=Add("Creature",3,9);
            var merchant=Add("Merchant",4,TraderRestockSystem.DramsFloor);
            var seller=scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(seller,5,4));
            var item=scope.Factory.CreateEntity("DriedMeat");
            Assert.True(seller.GetPart<InventoryPart>().AddObject(item));
            Assert.True(TradeSystem.SellToTrader(seller,merchant,item,out var failure),failure);
            Assert.Less(TradeSystem.GetDrams(merchant),TraderRestockSystem.DramsFloor);
            TraderRestockSystem.RestockZone(zone,0);
            Assert.AreEqual(TraderRestockSystem.DramsFloor,TradeSystem.GetDrams(merchant));
            Assert.AreEqual(TraderRestockSystem.DramsFloor,TradeSystem.GetDrams(villager));
            Assert.AreEqual(3,TradeSystem.GetDrams(guard));
            Assert.Zero(TradeSystem.GetDrams(porter));
            Assert.False(guard.IntProperties.ContainsKey(TraderRestockSystem.LastRestockProp));
            Assert.False(porter.IntProperties.ContainsKey(TraderRestockSystem.LastRestockProp));
        }
    }
}
