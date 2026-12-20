using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // Private test source. Place beside TradeFoundingTests only in a disposable build.
    // One worker and one fresh process per seed + mode for cold-start comparisons.
    public sealed partial class TradeFoundingTests
    {
        [Test]
        public void TradeCostStudy()
        {
            string path=Environment.GetEnvironmentVariable("STUDY_COSTS") ?? "costs.csv";
            foreach (string value in (Environment.GetEnvironmentVariable("STUDY_SEEDS") ?? "64,1,10").Split(','))
            foreach (string mode in (Environment.GetEnvironmentVariable("STUDY_MODES") ?? "off,one,all").Split(','))
                MeasureTradeCost(path,int.Parse(value,CultureInfo.InvariantCulture),mode);
        }

        readonly struct CostSample
        {
            readonly long begin, allocated;
            public CostSample(bool start)
            {
                allocated=GC.GetAllocatedBytesForCurrentThread();
                begin=Stopwatch.GetTimestamp();
            }

            public double Elapsed => (Stopwatch.GetTimestamp()-begin)*1000d/Stopwatch.Frequency;
            public long Bytes => GC.GetAllocatedBytesForCurrentThread()-allocated;
        }

        void MeasureTradeCost(string path,int seed,string mode)
        {
            var keys=new List<string>();
            var values=new List<string>();
            void RecordCost(string label,object value)
            {
                keys.Add(label);
                values.Add(value is double d ? d.ToString("F6",CultureInfo.InvariantCulture)
                    : Convert.ToString(value,CultureInfo.InvariantCulture));
            }
            void Single(string label,CostSample timer)
            {
                double ms=timer.Elapsed;
                long bytes=timer.Bytes;
                RecordCost(label+"MS",ms); RecordCost(label+"B",bytes);
            }
            void Distribution(string label,double[] samples,int count,long alloc)
            {
                Array.Sort(samples,0,count);
                double Percentile(double p) => count==0 ? -1 : samples[(int)Math.Ceiling(p*count)-1];
                RecordCost(label+"N",count); RecordCost(label+"P50MS",Percentile(.5));
                RecordCost(label+"P95MS",Percentile(.95)); RecordCost(label+"MaxMS",Percentile(1));
                RecordCost(label+"MeanB",count==0 ? 0 : alloc/count);
            }

            RecordCost("seed",seed);
            RecordCost("mode",mode);
            scope.Seed(seed);
            TraderPart.Rng=null;
            long baseline=GC.GetTotalMemory(true),peak=baseline;
            int peakZones=0,peakTravel=0,peakGuard=0;
            var launch=new CostSample(true);
            TurnManager.World=world=new Entity { BlueprintName="World" };
            world.SetTag("WorldEntity");
            NarrativeStatePart.Current=new NarrativeStatePart();
            world.AddPart(NarrativeStatePart.Current);
            world.AddPart(new GasSystemPart());
            world.AddPart(new CropSystemPart());
            map=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            player=scope.Factory.CreateEntity("Player");
            NewGameLoadout.Grant(player,scope.Factory);
            RecipeBookPart.GrantStarter(player,scope.Factory);
            if (!FreshGameStart.TryPlace(map,player,"",out var zone)) Assert.Fail("No start");
            map.SetActiveZone(zone);
            SettlementRuntime.ActiveZone=zone;
            clock=new TurnManager();
            map.SetTurnProvider(()=>clock.TickCount);
            int zonesBefore=map.CachedZones.Count;
            var enroll=new CostSample(true);
            if (mode=="all")
            {
                if (!TradeFounding.Enroll(map,clock,world,watches:true,rounds:50)) Assert.Fail("No enrollment");
            }
            else if (mode=="one") TradeFounding.Start(map,clock,world,rounds:50);
            else if (mode!="off") Assert.Fail("Expected off, one, or all");
            double founding=mode=="off" ? 0 : enroll.Elapsed;
            long foundingAlloc=mode=="off" ? 0 : enroll.Bytes;

            int ordinal=0;
            foreach (var actor in zone.GetEntitiesWithTag("Creature"))
            {
                clock.AddEntity(actor);
                if (actor.GetPart<BrainPart>() is not { } brain) continue;
                brain.CurrentZone=zone;
                if (actor.HasPart<JourneyPart>()) continue;
                brain.Rng=new Random(unchecked(seed+ordinal++));
                var pos=zone.GetEntityPosition(actor);
                brain.StartingCellX=pos.x;
                brain.StartingCellY=pos.y;
            }
            double opening=launch.Elapsed;
            long openBytes=launch.Bytes;
            var current=clock.ProcessUntilPlayerTurn();
            Single("input",launch);
            Assert.AreSame(player,current);
            RecordCost("openMS",opening); RecordCost("openB",openBytes);
            RecordCost("foundMS",founding); RecordCost("foundB",foundingAlloc);
            RecordCost("spawn",zone.ZoneID); RecordCost("actors",clock.EntityCount);
            RecordCost("preZones",zonesBefore); RecordCost("openZones",map.CachedZones.Count);
            var lines=world.Parts.OfType<TradeServicePart>().ToArray();
            var exchange=world.GetPart<BarterCircuitPart>();
            var schedule=world.GetPart<JourneySchedulePart>();
            var watch=world.GetPart<WatchCommissionPart>();
            RecordCost("lines",lines.Length+(exchange==null ? 0 : 1));
            RecordCost("guardRoster",watch?.Roster.Count ?? 0);
            void Observe(bool memory)
            {
                peakZones=Math.Max(peakZones,map.CachedZones.Count);
                peakTravel=Math.Max(peakTravel,schedule?.Workers.Count ?? 0);
                int onDuty=0;
                if (watch!=null)
                    foreach (var guard in watch.Roster) if (guard.GetPart<GuardDutyPart>()?.HasActiveDuty==true) onDuty++;
                peakGuard=Math.Max(peakGuard,onDuty);
                if (memory) peak=Math.Max(peak,GC.GetTotalMemory(false));
            }
            Observe(true);
            RecordCost("openLiveB",GC.GetTotalMemory(true)-baseline);

            // End the player's action and process all active actors up to the next input.
            var turns=new double[64];
            int from=clock.TickCount;
            long turnAlloc=0;
            for (int i=0;i<turns.Length;i++)
            {
                var timer=new CostSample(true);
                clock.EndTurn(player,zone);
                current=clock.ProcessUntilPlayerTurn();
                turns[i]=timer.Elapsed;
                turnAlloc+=timer.Bytes;
                Assert.AreSame(player,current,"lost input at "+i);
                Observe(true);
            }
            Distribution("turn",turns,turns.Length,turnAlloc);
            RecordCost("turnTicks",clock.TickCount-from);

            // Time the clock cost only. Display, movement, healing and threat checks are excluded.
            void Elapse(string name,int amount,int count)
            {
                var durations=new double[count];
                long bytes=0;
                for (int i=0;i<count;i++)
                {
                    var timer=new CostSample(true);
                    clock.AdvanceClock(amount);
                    durations[i]=timer.Elapsed;
                    bytes+=timer.Bytes;
                    Observe(true);
                }
                Distribution(name,durations,count,bytes);
            }
            Elapse("map",new WorldMapTravelCostPart().WorldMapStepTurns,32);
            Elapse("rest",RestSystem.RestClockTurns,12);

            // Sample a whole two-day period. Comparing physical positions outside the
            // stopwatch also catches retried crossings and shared workers exactly once.
            var people=lines.Select(s=>s.Worker).Concat(new[]{exchange?.Worker})
                .Where(e=>e!=null).Distinct().ToArray();
            var previous=people.Select(e=>e.SpatialZone).ToArray();
            var ticks=new double[2*WorldClock.DayLengthTicks];
            var crossings=new double[ticks.Length];
            int crossed=0, worstAt=-1;
            string worst="none";
            double longest=-1;
            long tickBytes=0, crossingBytes=0;
            for (int i=0;i<ticks.Length;i++)
            {
                var timer=new CostSample(true);
                clock.AdvanceClock(1);
                ticks[i]=timer.Elapsed;
                long bytes=timer.Bytes;
                tickBytes+=bytes;
                bool changed=false;
                for (int n=0;n<people.Length;n++)
                {
                    var next=people[n].SpatialZone;
                    if (previous[n]==next) continue;
                    if (previous[n]!=null && next!=null)
                    {
                        changed=true;
                        if (ticks[i]>longest)
                        {
                            longest=ticks[i]; worstAt=clock.TickCount;
                            worst=previous[n].ZoneID+">"+next.ZoneID;
                        }
                    }
                    previous[n]=next;
                }
                if (changed) { crossings[crossed++]=ticks[i]; crossingBytes+=bytes; }
                Observe((i&127)==0);
            }
            Distribution("tick",ticks,ticks.Length,tickBytes);
            Distribution("cross",crossings,crossed,crossingBytes);
            RecordCost("worstTick",worstAt); RecordCost("worstSeam",worst);
            int rest=RestSystem.NextBandAdvance(clock.TickCount);
            RecordCost("bandTicks",rest);
            var band=new CostSample(true);
            clock.AdvanceClock(rest);
            Single("band",band);
            Observe(true);

            int weekFrom=clock.TickCount;
            RecordCost("weekFrom",weekFrom);
            var week=new CostSample(true);
            clock.AdvanceClock(7*WorldClock.DayLengthTicks);
            Single("week",week);
            Assert.AreEqual(weekFrom+7*WorldClock.DayLengthTicks,clock.TickCount);
            Observe(true);
            RecordCost("dispatches",lines.Sum(s=>s.Departures)+(exchange?.Departures ?? 0));
            RecordCost("receipts",lines.Sum(s=>s.Away.Parts.OfType<CommercialOrderPart>().Count(o=>
                o.Seller==s.Home && o.Purpose==s.Use && o.Phase==CommercialPhase.Accepted))
                +(exchange?.Home.GetPart<ForwardStockPart>()?.Returns ?? 0));
            RecordCost("bookings",watch?.Bookings ?? 0);
            RecordCost("peakTravel",peakTravel); RecordCost("peakGuard",peakGuard);
            RecordCost("peakZones",peakZones);
            RecordCost("endZones",map.CachedZones.Count);
            RecordCost("endLiveB",GC.GetTotalMemory(true)-baseline);
            RecordCost("samplePeakB",peak-baseline);

            var saving=new CostSample(true);
            using var file=new MemoryStream();
            var state=GameSessionState.Capture("bench","trade",map,clock,player,world:world);
            state.Save(new SaveWriter(file));
            Single("save",saving);
            RecordCost("fileB",file.Length);
            file.Position=0;
            int tick=clock.TickCount;
            var reading=new CostSample(true);
            var restored=GameSessionState.Load(new SaveReader(file,scope.Factory));
            Single("reload",reading);
            RecordCost("loadedZones",restored.ZoneManager.CachedZones.Count);
            Assert.AreEqual(tick,restored.TurnManager.TickCount);
            Assert.AreEqual(map.CachedZones.Count,restored.ZoneManager.CachedZones.Count);
            Assert.AreEqual(lines.Length,restored.World.Parts.OfType<TradeServicePart>().Count());
            string header=string.Join(",",keys);
            if (!File.Exists(path) || new FileInfo(path).Length==0)
                File.WriteAllText(path,header+"\n");
            else Assert.AreEqual(header,File.ReadLines(path).First());
            File.AppendAllText(path,string.Join(",",values)+"\n");
        }
    }
}
