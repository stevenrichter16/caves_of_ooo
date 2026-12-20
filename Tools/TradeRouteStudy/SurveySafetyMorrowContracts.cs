using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using Newtonsoft.Json;
using NUnit.Framework;

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    // This fixture is deliberately outside Assets. Materializing unowned
    // optional shoulders or assigning a trial client is not a shipping policy.
    [Test]
    public void SurveyMorrowContracts()
    {
        const int seed = 64;
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("commissions.jsonl") { AutoFlush = true };
        var baseline = Run(false);
        var trial = Run(true);
        Check(baseline.SequenceEqual(trial), "candidate displaced an established departure");

        int[] Run(bool addLine)
        {
            const int day = WorldClock.DayLengthTicks;
            scope.Seed(seed); TraderPart.Rng = null;
            var clock = new TurnManager();
            var world = TurnManager.World = new Entity { BlueprintName = "World", ID = "test-morrow" };
            world.SetTag("WorldEntity");
            var map = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            map.SetTurnProvider(() => clock.TickCount);
            var basement = new Zone("Overworld.10.10.1");
            map.SetActiveZone(basement); SettlementRuntime.ActiveZone = basement;
            var player = scope.Factory.CreateEntity("Player");
            Check(basement.AddEntity(player, 2, 2),"player");
            clock.RestoreSavedState(0, true, player, new List<TurnManager.SavedTurnEntry>
                { new TurnManager.SavedTurnEntry { Entity = player, Energy = 1000 } });
            Check(TradeFounding.Enroll(map, clock, world),"six-service founding");
            var network = world.Parts.OfType<TradeServicePart>().OrderBy(s=>s.ServiceID).ToArray();
            var swap = world.GetPart<BarterCircuitPart>();
            Check(network.Length==5 && swap!=null,"control services absent");

            int[] Summary()
            {
                var departures = network.ToDictionary(s=>s.ServiceID,s=>s.Departures);
                departures.Add(swap.RoadID,swap.Departures);
                var deliveries = network.ToDictionary(s=>s.ServiceID, s=>
                    CommercialHistoryPart.Ledger(s.Away,s.ServiceID,false).Count +
                    s.Away.Parts.OfType<CommercialOrderPart>().Count(r=>r.Purpose==s.Use
                        && r.Phase==CommercialPhase.Accepted && r.UsedAt>=r.ReceivedAt));
                deliveries.Add(swap.RoadID,swap.Home.GetPart<ForwardStockPart>().Returns);
                file.WriteLine(JsonConvert.SerializeObject(new { seed, addLine, departures, deliveries }));
                Check(deliveries.Values.All(n=>n==15),"incomplete deliveries");
                return departures.Values.Concat(deliveries.Values).ToArray();
            }
            if (!addLine)
            {
                clock.AdvanceClock(30*day-1);
                return Summary();
            }

            var line = Lines.Single(l=>l.A.Place=="Morrowfast" && l.B.Place=="Cinderhold");
            string Id((int x, int y) p) => WorldMap.ToZoneID(p.x,p.y);
            var origin = map.GetZone(Id(Point(line.A.Place)));
            TraderRestockSystem.RestockZone(origin,0);
            var seller = origin.GetEntitiesWithTag("Creature").Single(e=>e.BlueprintName==line.A.Role);
            var smith = network.Single(s=>s.ServiceID==TradeFounding.SpikeRoad).Home;
            var client = smith.GetPart<LocalSupplyPart>().Worker;
            var carrier = scope.Factory.CreateEntity("GleanersPorter");
            carrier.AddPart(new TravelCarePart());
            carrier.AddPart(new TravelerSafetyPart());
            TradeSystem.SetDrams(carrier,0);
            var corridor = RoadFounding.Corridor(map.WorldMap,SurveySpine(line).Select(Id).ToArray());
            foreach (string id in corridor) map.GetZone(id);
            var search = new RoadFounding(map,carrier,corridor,TradePosts.Stances(seller),TradePosts.Stances(smith),1,0);
            while (search.Advance()==RoadFoundingState.Pending) { }
            const string road = "trial.morrowfast", use = "trial.braid_binding";
            Check(search.TryPublish(world,road),"fully materialized trial failed " + search.Hold);
            var start = search.Outward.Steps[0];
            Check(origin.AddEntity(carrier,start.X,start.Y),"unable to place carrier");
            var brain = carrier.GetPart<BrainPart>();
            brain.ClearGoals(); brain.CurrentZone = origin; brain.Stay(start.X,start.Y);
            smith.AddPart(new ShopSupplyPart { Use=use, Site=smith.SpatialZone.ZoneID, Goods=line.A.Goods,
                Target=1, LandedLimit=5, ContractPrice=3 });
            var work = new PaidCounterWorkPart { Use=use, Customer=client, Fee=5, Tickets=15 };
            smith.AddPart(work);
            var service = new TradeServicePart { ServiceID=road, RoadID=road, Use=use, Worker=carrier,
                Home=seller, Away=smith, Interval=day*2, NextTick=100 };
            world.AddPart(service);
            var recipe = PreparationRecipeService.Recipes.Single(r=>r.Id=="braid_binding");
            Check(recipe.Input==line.A.Goods && recipe.Units==1 && recipe.Partner==null
                && recipe.Output=="PlainCordBindingComponent","binding recipe changed");

            // The diagnostic couples an actual paid job and physical receipt
            // using the existing bill. No player preparation verb is invoked.
            bool Commission() => BusinessAction.Try(tx =>
            {
                var cord = CommercialStock.Read(smith,recipe.Input).FindLot(1);
                if (cord?.GetPart<PreparationRecipePart>()?.Allows(recipe)!=true
                    || !work.TryServe(clock.TickCount,tx)) return false;
                var binding = scope.Factory.CreateEntity(recipe.Output);
                if (!tx.TryClaim(binding,client,use)) return false;
                var pack = client.GetPart<InventoryPart>();
                var credit = InventoryTransferSnapshot.Capture(pack);
                tx.Do(null,credit.Restore);
                if (!credit.Apply(()=>pack.AddRetrievedObject(binding))) return false;
                credit.WatchChangedOwners(tx);
                return true;
            });

            int opening = TradeSystem.GetDrams(seller);
            long Funds() => map.CachedZones.Values.Sum(zone=>zone.GetReadOnlyEntities()
                .Where(e=>e.HasTag("Creature")).Sum(e=>(long)WorkEscrowPart.RetailBalance(e)));
            long initial = Funds();
            int initialCords = CommercialStock.Read(seller,recipe.Input).Available;
            var seam = search.Outward.Steps.First(p=>p.ZoneID!=start.ZoneID);
            var wall = scope.Factory.CreateEntity("Wall");
            var crossing = map.CachedZones[seam.ZoneID];
            Check(crossing.AddEntity(wall,seam.X,seam.Y),"cannot close crossing");
            for (int d=1; d<=30; d++)
            {
                clock.AdvanceClock(d==1 ? day-1 : day);
                if (d==1)
                {
                    Check(service.Hold==ServiceHold.Passage && service.Departures==0,"ignored blocked crossing");
                    crossing.RemoveEntity(wall);
                }
                work.Customer = d is 3 or 4 or 5 ? null : client;
                bool served = Commission();
                int cords = CommercialStock.Read(seller,recipe.Input).Available;
                int arrived = CommercialStock.Read(smith,recipe.Input).Available;
                int bindings = Units(client,recipe.Output);
                int earnings = TradeSystem.GetDrams(seller)-opening;
                int wages = TradeSystem.GetDrams(carrier);
                file.WriteLine(JsonConvert.SerializeObject(new { d, service.Windows, service.Departures,
                    hold=service.Hold.ToString(), selling=cords, arrived, customer=work.Customer!=null, served,
                    work.Completed, work.Earned, bindings, earnings, wages, clientPurse=TradeSystem.GetDrams(client) }));
                if (d==5) Check(service.Hold==ServiceHold.NoDemand && arrived==1 && work.Completed==0,
                    "customer absence did not hold a real lot");
                Check(bindings==work.Completed && cords+arrived+bindings==initialCords,"nonphysical commission");
                Check(Funds()==initial && wages==service.Departures*2 && earnings==service.Departures*3,
                    "unbalanced trial");
                Check(!carrier.HasPart<JourneyPart>() && origin.GetEntityCell(carrier)==origin.GetCell(start.X,start.Y),
                    "worker did not walk home");
            }
            TraderRestockSystem.RestockZone(origin,clock.TickCount);
            file.WriteLine(JsonConvert.SerializeObject(new {
                afterForcedShopCheck=CommercialStock.Read(seller,recipe.Input).Available }));
            Check(work.Completed>=2 && work.Earned==work.Completed*5,"no recurrent paid work");
            return Summary();
        }
    }
}
