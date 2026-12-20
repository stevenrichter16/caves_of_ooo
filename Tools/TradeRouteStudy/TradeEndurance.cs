using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        [TestCase(true),TestCase(false)]
        public void Endurance(bool compact)
        {
            var output = compact ? "compact.csv" : "full.csv";
            File.WriteAllText(output,"day,ms,bytes,format,zones,workers,drams,liveOrders,reduced,ink,returns,dispatches,uses,bookings,discounts,notes\n");
            var timer = Stopwatch.StartNew();
            Open(64,true,50,true);
            var total = Money();
            var original = map.CachedZones.Count;
            var previous = 0;
            if (!compact)
                foreach (var counter in world.Parts.OfType<TradeServicePart>().SelectMany(s=>new[]{s.Away,s.Home}).Distinct())
                    foreach (var book in counter.Parts.OfType<CommercialHistoryPart>().ToArray())
                        counter.RemovePart(book);

            foreach(int target in new[]{0,6,30,100,365,730,1095})
            {
                if (target>0) clock.AdvanceClock(target * WorldClock.DayLengthTicks-1-clock.TickCount);
                long took = timer.ElapsedMilliseconds;
                var lines = world.Parts.OfType<TradeServicePart>().ToArray();
                var counters = lines.SelectMany(s=>new[]{s.Home,s.Away}).Distinct().ToArray();
                var recent = counters.SelectMany(c=>c.Parts.OfType<CommercialOrderPart>()).ToArray();
                var books = counters.SelectMany(c=>c.Parts.OfType<CommercialHistoryPart>()).ToArray();
                int archived = books.Sum(b=>b.Count);
                int appointments = world.Parts.OfType<IWorldAppointment>().Count();
                var schedule = world.GetPart<JourneySchedulePart>();
                int ink = recent.Count(r=>r.Purpose==TradeFounding.Records && r.UsedAt>=0)
                    + books.Where(b=>b.Back).Sum(b=>b.Count);
                int shipments = lines.Sum(l=>l.Departures);
                int uses = recent.Count(r=>r.UsedAt>=0)+archived;
                var swaps = world.GetPart<BarterCircuitPart>().Home.GetPart<ForwardStockPart>().Returns;
                var discounts = world.GetPart<PreservationPart>().Counter.GetPart<RepeatCustomerPart>().Discounts;
                using var file = new MemoryStream();
                var state = GameSessionState.Capture("soak","trade",map,clock,player,world:world);
                state.Save(new SaveWriter(file));
                File.AppendAllText(output,$"{target},{took},{file.Length},{state.SaveVersion},{map.CachedZones.Count},{schedule.Workers.Count},{Money()},{recent.Length},{archived},{ink},{swaps},{shipments},{uses},{world.GetPart<WatchCommissionPart>().Bookings},{discounts},{appointments}\n");
                Assert.AreEqual(original,map.CachedZones.Count);
                Assert.AreEqual(total,Money());
                Assert.AreEqual(6,world.GetPart<EstablishedRoadPart>().Count);
                if (target>0 && target<=100) Assert.AreEqual(target*3,uses);
                if (target>=365)
                {
                    Assert.AreEqual(0,schedule.Workers.Count,Report());
                    if (previous>=365) Assert.AreEqual(previousCount,shipments);
                    previousCount = shipments;
                    if(compact) Assert.LessOrEqual(recent.Length,6*(CommercialHistoryPart.Recent+1)+6);
                }
                if(target==30 || target==365 || target==730)
                {
                    Reload();
                    Assert.AreEqual(total,Money());
                    if (compact) Assert.True(CommercialHistoryPart.Ledger(Line(TradeFounding.FirstRoad).Away,
                        TradeFounding.FirstRoad,false).Closed(TradeFounding.FirstRoad+".0"));
                }
                previous = target;
                timer.Restart();
            }
        }
        int previousCount;
    }
}
