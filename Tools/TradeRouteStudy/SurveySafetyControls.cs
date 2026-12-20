using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using Newtonsoft.Json;
using NUnit.Framework;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo.Tests;

// Feature-off controls. No dispatch, payroll, site reservation or journal.
public partial class RouteStudyTests
{
    [Test]
    public void SurveyGeometry()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        TestSurveyFailures(scope);
        using var file = new StreamWriter("geometry.csv") { AutoFlush = true };
        file.WriteLine("seed,service,from,to,cargo,return,shortSteps,shortExposure,plannedSteps,plannedExposure,receiver,counterExposure,status");
        foreach (int seed in Seeds)
        {
            var map = new Map(scope,seed);
            map.Shop(Lines[3].A); // Preserve Dispatch's first visit to Tally.
            foreach (var service in Network)
            {
                var line = Lines[service.Index];
                var source = map.Shop(line.A with { Role=service.Source ?? line.A.Role });
                var buyer = map.Shop(line.B);
                var prefix = $"{seed},{service.Index},{line.A.Place},{line.B.Place},{service.Goods},{service.Return}";
                if (source == null || buyer == null)
                {
                    file.WriteLine(prefix + ",,,,,,,missing-post");
                    continue;
                }
                map.Weight = Math.Max(HandlingService.GetWeight(scope.Factory.CreateEntity(service.Goods)),
                    service.Return == null ? 0 : HandlingService.GetWeight(scope.Factory.CreateEntity(service.Return)));
                var spine = SurveySpine(line);
                var direct = map.Walk(source,buyer,spine,false,true);
                var planned = map.Walk(source,buyer,spine,false,true,true);
                if (direct == null || planned == null)
                {
                    file.WriteLine(prefix + ",,,,,,,no-path");
                    continue;
                }
                int fixedRisk = map.Exposure(planned);
                if (service.Index == 3 && fixedRisk > 0)
                {
                    var alt = map.Shop(line.B with { Role="Quartermaster" });
                    if (alt != null && Tender.For(alt)==TenderKind.Barter && Units(alt,"PaleSalt")>=Rounds)
                    {
                        var detour = map.Walk(source,alt,spine,false,true,true);
                        if (detour != null && map.Exposure(detour)<fixedRisk) (planned,buyer)=(detour,alt);
                    }
                }
                int risk = map.Exposure(planned);
                foreach (var step in planned.Concat(direct).Select(World).Distinct())
                    Check(!MayClaimResident(map.Game.WorldMap,step),
                        $"walk needs canonical terrain: {prefix} at {step}");
                file.WriteLine($"{prefix},{direct.Count-1},{map.Exposure(direct)},{planned.Count-1},{risk},"+
                    $"{buyer.BlueprintName},{fixedRisk},{(risk>0 ? "exposed" : "clear")}");
            }
        }
    }

    static void TestSurveyFailures(DensityLootTestScope scope)
    {
        // Two synthetic, otherwise identical flat zones. The coins only mark
        // coordinates for Map.Walk's stance interface. Neither is a buyer.
        foreach (bool wall in new[] {false,true})
        {
            var map = new Map(scope,64);
            var z = new Zone(WorldMap.StartingZoneID);
            map.Game.SetActiveZone(z);
            var a = scope.Factory.CreateEntity("GoldCoin");
            var b = scope.Factory.CreateEntity("GoldCoin");
            Check(z.AddEntity(a,10,10) && z.AddEntity(b,60,10), "invalid waypoints");
            if (wall)
                for (int y=0; y<H; y++)
                    Check(z.AddEntity(scope.Factory.CreateEntity("Wall"),40,y), "invalid barrier");
            Check(map.Shop(Lines[1].A) == null, "unexpected buyer");
            var path = map.Walk(a,b,new[] {Point("Sill")},false);
            Check(wall ? path == null : path?.Count>1, "barrier control failed");
        }
    }

    [Test]
    public void SurveyFootprint()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("footprint.jsonl") { AutoFlush = true };
        bool consume = Environment.GetEnvironmentVariable("SURVEY_MODE")=="surveyed";
        foreach (var seed in Seeds) MeasureStart(seed,null,scope,consume,file);
        MeasureStart(65,"Overworld.13.5.0",scope,consume,file);
        MeasureStart(65,"Overworld.6.6.0",scope,consume,file);
    }

    // Cost of generating the endpoints alone. There are no jobs or services
    // here. Never substitute this for a test with actual post bindings.
    [Test]
    public void SurveyEndpoints()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var file = new StreamWriter("endpoints.jsonl") { AutoFlush = true };
        var mode = Environment.GetEnvironmentVariable("SURVEY_MODE");
        int[] services = mode switch
        {
            "start" => Array.Empty<int>(),
            "pair" => new[] {1},
            "network" => Network.Select(s => s.Index).ToArray(),
            _ => throw new InvalidOperationException("missing endpoint control")
        };
        var towns = services.SelectMany(i => new[] { Lines[i].A.Place, Lines[i].B.Place }).Distinct();
        MeasureStart(64,null,scope,false,file,towns.ToArray());
    }

    static void MeasureStart(int seed,string configured,DensityLootTestScope scope,bool consume,StreamWriter file,
        string[] towns=null)
    {
        scope.Seed(seed);
        TraderPart.Rng = null;
        SettlementRuntime.ActiveZone = null;
        var t = Stopwatch.StartNew();
        long start = GC.GetAllocatedBytesForCurrentThread();
        var clock = new TurnManager();
        var manager = new OverworldZoneManager(scope.Factory,seed);
        manager.SetTurnProvider(() => clock.TickCount);
        var player = scope.Factory.CreateEntity("Player");
        Check(FreshGameStart.TryPlace(manager,player,configured,out var zone),"placement failed " + configured);
        manager.SetActiveZone(zone);
        clock.AddEntity(player);
        if (towns!=null)
            foreach (var town in towns)
            {
                var p=Point(town);
                Check(manager.GetZone(WorldMap.ToZoneID(p.x,p.y))!=null,"missing endpoint " + town);
            }
        double startMs=t.Elapsed.TotalMilliseconds;
        long startBytes=GC.GetAllocatedBytesForCurrentThread()-start;
        var cached=manager.CachedZoneCount;
        int raised=manager.CachedZones.Values.Count(z => z.UpperLayout!=null);
        int expected=raised==0 ? 8 : 9;
        if(configured!=null)
            Check(expected == (configured=="Overworld.13.5.0" ? 8 : 9),"fixture layout unexpected " + configured);
        if (consume)
        {
            var masks = JsonConvert.DeserializeObject<SurveyMask[]>(File.ReadAllText(seed+".json"));
            Check(masks.Length>1,"empty preview");
        }
        var original=zone.GetEntityCell(player);
        using var bytes=new MemoryStream();
        t.Restart();
        start=GC.GetAllocatedBytesForCurrentThread();
        var session=GameSessionState.Capture("probe","route-study",manager,clock,player);
        session.Save(new SaveWriter(bytes));
        double saveMs=t.Elapsed.TotalMilliseconds;
        long saveBytes=GC.GetAllocatedBytesForCurrentThread()-start;
        Check(session.CreateInfo().SaveVersion==expected,"wire format changed on write");
        bytes.Position=0;
        t.Restart();
        start=GC.GetAllocatedBytesForCurrentThread();
        var copy=GameSessionState.Load(new SaveReader(bytes,scope.Factory));
        double restoreMs=t.Elapsed.TotalMilliseconds;
        long restoreBytes=GC.GetAllocatedBytesForCurrentThread()-start;
        var restored=copy.ZoneManager.ActiveZone;
        var location=restored.GetEntityCell(copy.Player);
        Check(copy.SaveVersion==expected && copy.WorldSeed==seed && copy.Player.ID==player.ID &&
            restored.ZoneID==zone.ZoneID && copy.ZoneManager.CachedZoneCount==cached &&
            copy.ZoneManager.CachedZones.Values.Count(z => z.UpperLayout!=null)==raised &&
            location.X==original.X && location.Y==original.Y && location.Level==original.Level &&
            copy.ZoneManager.WorldMap.Visited.Cast<bool>().SequenceEqual(manager.WorldMap.Visited.Cast<bool>()),
            "restore changed world " + seed);
        file.WriteLine(JsonConvert.SerializeObject(new
        {
            seed,configured,towns,zone.ZoneID,cached,raised,version=copy.SaveVersion,wireBytes=bytes.Length,
            player.ID,location.X,location.Y,location.Level,startMs,startBytes,saveMs,saveBytes,restoreMs,restoreBytes
        }));
    }
}
