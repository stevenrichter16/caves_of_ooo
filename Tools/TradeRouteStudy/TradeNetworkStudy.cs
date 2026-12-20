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
        [Test, Timeout(1800000)]
        public void NetworkCensus()
        {
            string output = Environment.GetEnvironmentVariable("STUDY_NETWORK") ?? "network.csv";
            File.WriteAllText(output, "seed,service,from,to,departures,delivered,homes,used,ink,wait,hold,generated,openingMS,weekMS,balance,watchBookings,localHold\n");
            foreach (int seed in Environment.GetEnvironmentVariable("STUDY_SEEDS").Split(',').Select(int.Parse))
            {
                var timer = Stopwatch.StartNew();
                Open(seed, false, int.Parse(Environment.GetEnvironmentVariable("STUDY_ROUNDS") ?? "50"),
                    Environment.GetEnvironmentVariable("STUDY_WATCHES") == "1",
                    renewable: Environment.GetEnvironmentVariable("STUDY_RENEWAL") == "1");
                long ms = timer.ElapsedMilliseconds;
                long purse = Money();
                timer.Restart();
                clock.AdvanceClock(7 * WorldClock.DayLengthTicks);
                long week = timer.ElapsedMilliseconds;
                var swing = Money() - purse;
                foreach (var l in TradeFounding.Lines)
                {
                    int trips = 0, receipts = 0, homes = 0, uses = 0, ink = 0, wait = -1;
                    string hold = world.GetProperty("RoadHold:" + l.Name, "not-enrolled");
                    var line = world.Parts.OfType<TradeServicePart>().FirstOrDefault(t => t.RoadID == l.Name);
                    if (line != null)
                    {
                        var accepted = line.Away.Parts.OfType<CommercialOrderPart>().Where(o=>o.Purpose==line.Use && o.Phase==CommercialPhase.Accepted).ToArray();
                        trips = line.Departures; receipts = accepted.Length;
                        uses = accepted.Count(o=>o.UsedAt>=0);
                        ink = line.ReturnUse != TradeFounding.Records ? 0 : line.Home.Parts.OfType<CommercialOrderPart>().Count(o=>o.Purpose==line.ReturnUse && o.Phase==CommercialPhase.Accepted);
                        homes = receipts - (accepted.Any(o=>o.OrderID == line.LastOrderID) && line.Worker.GetPart<JourneyPart>() is { } j && j.WorkID == line.LastOrderID ? 1 : 0);
                        hold = line.Hold.ToString(); wait = line.WaitingSince;
                    }
                    else if (l.Name==TradeFounding.SaltRoad && world.GetPart<BarterCircuitPart>() is { } swap)
                    {
                        trips=swap.Departures; receipts=homes=swap.Home.GetPart<ForwardStockPart>().Returns;
                        uses=swap.Away.GetPart<BarterDemandPart>().Consumed;
                        hold=swap.Hold.ToString(); wait=swap.WaitingSince;
                    }
                    if (wait >= 0) wait = clock.TickCount - wait;
                    var hire = world.GetPart<WatchCommissionPart>()?.Bookings ?? -1;
                    string local = world.GetProperty("LocalHold:" + l.Name, "");
                    File.AppendAllText(output, $"{seed},{l.Name},{l.From},{l.To},{trips},{receipts},{homes},{uses},{ink},{wait},{hold},{map.CachedZones.Count},{ms},{week},{swing},{hire},{local}\n");
                }
            }
        }
    }
}
