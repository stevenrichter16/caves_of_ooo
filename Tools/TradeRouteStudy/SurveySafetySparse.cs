using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using NUnit.Framework;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo.Tests;

// Isolated cold-cache experiment. Producer and consumer always run in
// separate processes. The incomplete pipeline is a negative control only.
public partial class RouteStudyTests
{
    static string Channel => Environment.GetEnvironmentVariable("SURVEY_CHANNEL");
    const int MaxRequests = 8;
    record Request(int Seed, string Zone, int Weight, int Policy, string Profile);
    record Answer(Request Key, byte[] Out, byte[] Home, bool Refused, int Cached,
        double InitMs, long InitBytes, double GenerateMs, long GenerateBytes, double PackMs, long PackBytes);

    static void Publish(string name, object data)
    {
        string path = Path.Combine(Channel,name);
        File.WriteAllText(path+".pending",JsonConvert.SerializeObject(data));
        File.Move(path+".pending",path);
    }

    static T Receive<T>(string name)
    {
        string path = Path.Combine(Channel,name);
        var t = Stopwatch.StartNew();
        while (!File.Exists(path))
        {
            Check(!File.Exists(Path.Combine(Channel,"abort")) && t.Elapsed.TotalSeconds < 90, "producer timeout");
            System.Threading.Thread.Sleep(5);
        }
        return JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
    }

    sealed class SampleWorld : OverworldZoneManager
    {
        readonly bool omit;
        internal SampleWorld(EntityFactory f,int seed,bool omit) : base(f,seed,activate:false)
        {
            this.omit = omit;
        }
        protected override ZoneGenerationPipeline GetPipelineForZone(string id)
        {
            var pipeline = base.GetPipelineForZone(id);
            if (omit)
            {
                pipeline.RemoveBuilders<TradeStockBuilder>();
                pipeline.RemoveBuilders<ContainerBuilder>();
                pipeline.RemoveBuilders<HaulablePropBuilder>();
            }
            return pipeline;
        }
    }

    static Answer MakeAnswer(DensityLootTestScope scope,Request r,bool omit)
    {
        var t = Stopwatch.StartNew();
        long before = GC.GetAllocatedBytesForCurrentThread();
        scope.Seed(r.Seed);
        TraderPart.Rng = null;
        var clock = new TurnManager();
        SettlementRuntime.ActiveZone = null;
        var world = new SampleWorld(scope.Factory,r.Seed,omit);
        world.SetTurnProvider(()=>clock.TickCount);
        var profile = scope.Factory.CreateEntity("GleanersPorter");
        Check(profile.BlueprintName==r.Profile && world.Exploration.Version==r.Policy &&
            TravelPlanner.CanSurveyTerrain(world.WorldMap,r.Zone),"incompatible request");
        double initMs=t.Elapsed.TotalMilliseconds;
        long initBytes=GC.GetAllocatedBytesForCurrentThread()-before;
        t.Restart();
        before=GC.GetAllocatedBytesForCurrentThread();
        var zone=world.GetZone(r.Zone);
        double generateMs=t.Elapsed.TotalMilliseconds;
        long generateBytes=GC.GetAllocatedBytesForCurrentThread()-before;
        t.Restart();
        before=GC.GetAllocatedBytesForCurrentThread();
        var loaded=SparseTravelSurvey.Capture(world,r.Zone,profile,r.Weight);
        var empty=SparseTravelSurvey.Capture(world,r.Zone,profile,0);
        double packMs=t.Elapsed.TotalMilliseconds;
        long packBytes=GC.GetAllocatedBytesForCurrentThread()-before;
        Check(world.CachedZoneCount<=1 && (zone==null)==(loaded==null) && (zone==null)==(empty==null),
            "unexpected cache or capture");
        return new(r,loaded,empty,zone==null,world.CachedZoneCount,initMs,initBytes,generateMs,generateBytes,packMs,packBytes);
    }

    [Test]
    public void SurveyProducer()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        for (int i=0; i<=MaxRequests; i++)
        {
            var request = Receive<Request>("ask"+i);
            if (request==null) return;
            Check(i<MaxRequests,"over request budget");
            Publish("answer"+i,MakeAnswer(scope,request,false));
        }
    }

    [Test]
    public void SurveyOmissions()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        using var output = new StreamWriter("omitted.jsonl") { AutoFlush = true };
        for(int i=0; i<MaxRequests; i++)
        {
            var request = Receive<Request>("ask"+i);
            if(request==null) return;
            var full = Receive<Answer>("answer"+i);
            var light = MakeAnswer(scope,request,true);
            int changes = 0, risk = 0, landing = 0;
            if (full.Refused != light.Refused) changes=Zone.Width*Zone.Height;
            else if (!full.Refused)
                for (int j=0;j<full.Out.Length;j++)
                {
                    if (full.Out[j]==light.Out[j]) continue;
                    changes++;
                    if ((full.Out[j]&48)!=(light.Out[j]&48)) risk++;
                    int x=j%Zone.Width,y=j/Zone.Width;
                    if(x==0 || x==Zone.Width-1 || y==0 || y==Zone.Height-1) landing++;
                }
            output.WriteLine(JsonConvert.SerializeObject(new {request.Zone,changes,risk,landing,
                full.Refused,omissionRefused=light.Refused,light.GenerateMs,light.GenerateBytes}));
        }
    }

    [Test]
    public void SurveyCold()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        int seed = Seeds.Single();
        bool oracle = Environment.GetEnvironmentVariable("SURVEY_MODE")=="oracle";
        var t=Stopwatch.StartNew();
        long before=GC.GetAllocatedBytesForCurrentThread();
        var map = new Map(scope,seed);
        var game = map.Game;
        var first = FreshGameStart.CandidateZoneIds(game,null).First();
        game.SetActiveZone(first);
        var line = Lines[1];
        var origin=map.Shop(line.A);
        var destination=map.Shop(line.B);
        var spine=SurveySpine(line);
        var ids=spine.Concat(spine.SelectMany(p=>Dirs.Select(d=>(x:p.x+d.x,y:p.y+d.y))))
            .Distinct().Where(p=>p==spine[0] || p==spine[^1] ||
                game.WorldMap.GetPOI(p.x,p.y)==null && !MayClaimResident(game.WorldMap,p))
            .Select(p=>WorldMap.ToZoneID(p.x,p.y)).ToArray();
        if (oracle) foreach (var id in ids) game.GetZone(id);
        TravelPoint At(Cell c)=>new TravelPoint(c.ParentZone.ZoneID,c.X,c.Y,c.Level);
        var start=map.Stances(origin).Select(At).ToArray();
        var end=map.Stances(destination).Select(At).ToArray();
        int weight=HandlingService.GetWeight(scope.Factory.CreateEntity("LampOil"));
        double setupMs=t.Elapsed.TotalMilliseconds;
        long setupBytes=GC.GetAllocatedBytesForCurrentThread()-before;
        var state=LiveState(map,scope);
        int requested=0, passes=0;
        var inbound = new SparseTravelSurvey(game,map.Worker,weight);
        var home = new SparseTravelSurvey(game,map.Worker,0);
        bool Bind(SparseTravelSurvey survey,Answer a,int w,byte[] sample) =>
            survey.Bind(seed,WalkPlan.PolicyVersion,a.Key.Zone,w,sample,a.Refused);
        WalkPlan Leg(SparseTravelSurvey survey,TravelPoint[] from,TravelPoint[] to,int load)
        {
            if (oracle) return TravelPlanner.Plan(game,map.Worker,ids,from,to,new WalkRules { ExtraWeight=load });
            for (;;)
            {
                passes++;
                var result=survey.Inspect(ids,from,to,out string missing);
                if (missing==null) return result;
                Check(!result.Success && result.Steps.Count==0,"unverified walk escaped");
                if (requested>=MaxRequests) return result;
                var r=new Request(seed,missing,weight,game.Exploration.Version,map.Worker.BlueprintName);
                Publish("ask"+requested,r);
                var a=Receive<Answer>("answer"+requested++);
                Check(a.Key==r && Bind(inbound,a,weight,a.Out) && Bind(home,a,0,a.Home),"invalid response");
            }
        }

        t.Restart();
        before=GC.GetAllocatedBytesForCurrentThread();
        var outward=Leg(inbound,start,end,weight);
        var back=outward.Success ? Leg(home,new[]{outward.Steps[^1]},new[]{outward.Steps[0]},0) : null;
        double planMs=t.Elapsed.TotalMilliseconds;
        long planBytes=GC.GetAllocatedBytesForCurrentThread()-before;
        if(!oracle) Publish("ask"+requested,null);
        Check(LiveState(map,scope)==state,"live world changed");
        if (!oracle) Check(game.CachedZoneCount<=3,"survey attached intermediate terrain");
        if (oracle)
        {
            for (int i=0; i<MaxRequests; i++)
            {
                var r=Receive<Request>("ask"+i);
                if (r==null) break;
                var sample=Receive<Answer>("answer"+i);
                var now=SparseTravelSurvey.Capture(game,r.Zone,map.Worker,weight);
                var empty=SparseTravelSurvey.Capture(game,r.Zone,map.Worker,0);
                Check(now==null ? sample.Refused : now.SequenceEqual(sample.Out) && empty.SequenceEqual(sample.Home),
                    "detached mask differs from canonical "+r.Zone);
            }
            foreach (var leg in new[]{outward,back})
            {
                if (leg==null || !leg.Success) continue;
                var rules = new WalkRules { ExtraWeight=leg==outward?weight:0 };
                for (int i=1;i<leg.Steps.Count;i++)
                    Check(TravelPlanner.CanStep(game,map.Worker,leg.Steps[i-1],leg.Steps[i],rules),"failed live edge");
            }
        }
        File.WriteAllText("plan.json",JsonConvert.SerializeObject(new
        {
            seed,first,weight,cached=game.CachedZoneCount,setupMs,setupBytes,planMs,planBytes,requested,passes,outward,back
        }));
    }
}
