using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using Newtonsoft.Json;
using NUnit.Framework;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CavesOfOoo.Tests;

public partial class RouteStudyTests
{
    static string InventoryObservation(Entity owner, bool includeIds) =>
        JsonConvert.SerializeObject(new
        {
            id=includeIds ? owner.ID : null,
            owner.BlueprintName,
            purse=TradeSystem.GetDrams(owner),
            selection=owner.GetPart<MerchantStockPart>()?.SelectionRaw,
            contents=owner.GetPart<InventoryPart>().Objects.Select(item=>JsonConvert.SerializeObject(new
            {
                id=includeIds ? item.ID : null, item.BlueprintName, units=BarterDeal.Units(item),
                special=MerchantStockService.IsSpecial(owner,item),
                document=item.GetPart<ReadableDocumentPart>()?.DocumentId,
                ink=item.GetPart<InkVialPart>()?.InkAmount, skill=item.GetPart<GrimoirePart>()?.SkillClassName,
                hp=item.GetStat("Hitpoints")?.Value,broken=item.HasEffect<BrokenEffect>()
            })).OrderBy(s=>s,StringComparer.Ordinal)
        });

    [Test]
    public void SurveyFounding()
    {
        using var scope = new DensityLootTestScope();
        Initialize(scope);
        const string key="sill-quillhold";
        var seed=Seeds.Single();
        var mode=Environment.GetEnvironmentVariable("SURVEY_MODE");
        Check(mode is "control" or "founded" or "full","unknown founding mode");
        var owner=new Entity { ID="founding",BlueprintName="World" };
        owner.SetTag("WorldEntity");
        var t=Stopwatch.StartNew();
        long initial=GC.GetAllocatedBytesForCurrentThread();
        var map=new Map(scope,seed);
        var game=map.Game;
        var clock=TurnManager.Active;
        TurnManager.World=owner;
        var player=scope.Factory.CreateEntity("Player");
        Check(FreshGameStart.TryPlace(game,player,null,out var first),"no spawn");
        game.SetActiveZone(first);
        clock.AddEntity(player);
        var source=map.Shop(Lines[1].A);
        var target=map.Shop(Lines[1].B);
        Check(source!=null && target!=null,"no endpoint");
        var starts=TradePosts.Stances(source).ToArray();
        var goals=TradePosts.Stances(target).ToArray();
        var weight=HandlingService.GetWeight(scope.Factory.CreateEntity("LampOil"));
        var ids=RoadFounding.Corridor(game.WorldMap,SurveySpine(Lines[1]).Select(p=>WorldMap.ToZoneID(p.x,p.y)).ToArray());
        long setupBytes=GC.GetAllocatedBytesForCurrentThread()-initial;
        double setupMs=t.Elapsed.TotalMilliseconds;
        var worker=map.Worker;
        var before=game.CachedZoneCount;
        var playerCell=first.GetEntityCell(player);
        var workerStock=InventoryObservation(worker,true);
        var playerStock=InventoryObservation(player,true);
        var shopStock=InventoryObservation(source,true);
        var scribeStock=InventoryObservation(target,true);
        var visited=game.WorldMap.Visited.Cast<bool>().ToArray();
        var messages=MessageLog.NextSerialValue;
        var registry=SettlementManager.Current;
        int NextID() => (int)Newtonsoft.Json.Linq.JObject.Parse(LiveState(map,scope))["nextEntity"];
        var nextEntity=NextID();
        int tick=clock.TickCount;
        long heap=GC.GetTotalMemory(true);
        long peak=heap;
        var updates=new List<object>();
        double elapsed=0;
        long allocated=0;
        EstablishedRoad road=null;
        if (mode!="control")
        {
            t.Restart();
            initial=GC.GetAllocatedBytesForCurrentThread();
            if(mode=="full") foreach(string id in ids) game.GetZone(id);
            var job=new RoadFounding(game,worker,ids,starts,goals,weight,0);
            for(int i=0;i<=8 && job.State==RoadFoundingState.Pending;i++)
            {
                int cached=game.CachedZoneCount;
                long start=GC.GetAllocatedBytesForCurrentThread();
                var watch=Stopwatch.StartNew();
                int prior=job.Requests;
                var result=job.Advance();
                double ms=watch.Elapsed.TotalMilliseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
                peak=Math.Max(peak,GC.GetTotalMemory(false));
                Check(job.Requests-prior<=1 && game.CachedZoneCount-cached<=1,"materialization budget exceeded");
                updates.Add(new {zone=job.Requests==prior ? null : job.LastRequest,ms,bytes,state=result.ToString()});
            }
            Check(job.State==RoadFoundingState.Ready && job.TryPublish(owner,key),"held: "+job.Hold);
            Check(owner.GetPart<EstablishedRoadPart>().TryGet(key,out road),"no publication");
            elapsed=t.Elapsed.TotalMilliseconds;
            allocated=GC.GetAllocatedBytesForCurrentThread()-initial;
            peak=Math.Max(peak,GC.GetTotalMemory(false));
        }
        long retained=GC.GetTotalMemory(true)-heap;
        int idsConsumed=NextID()-nextEntity;
        Check(registry==SettlementManager.Current && messages==MessageLog.NextSerialValue && tick==clock.TickCount &&
            visited.SequenceEqual(game.WorldMap.Visited.Cast<bool>()) && game.ActiveZone==first &&
            first.GetEntityCell(player)==playerCell && worker.SpatialZone==null &&
            workerStock==InventoryObservation(worker,true) && playerStock==InventoryObservation(player,true) &&
            shopStock==InventoryObservation(source,true) && scribeStock==InventoryObservation(target,true),
            "existing actors, shops or discovery changed");

        // Prove the exact selected starting tile still works with the actual
        // traveler on it. Run the ordinary no-road control with a real worker too.
        var home=road?.Outward[0] ?? starts.First(p=>map.Clear(source.SpatialZone.GetCell(p.X,p.Y)));
        Check(source.SpatialZone.AddEntity(worker,home.X,home.Y),"no occupied stance");
        if (road!=null)
        {
            var again = new RoadFounding(game,worker,ids,new[]{home},goals,weight,0,0);
            Check(again.Advance()==RoadFoundingState.Ready && again.Requests==0 &&
                again.Outward.Steps.SequenceEqual(road.Outward) && again.Home.Steps.SequenceEqual(road.Home),
                "occupied stance changed walk");
        }

        int cachedAfter=game.CachedZoneCount;
        int upper=game.CachedZones.Values.Count(z=>z.UpperLayout!=null);
        int version=0;
        long wire=0;
        double saveMs=0,restoreMs=0;
        if(mode!="full")
        {
            using var bytes=new MemoryStream();
            t.Restart();
            var session=GameSessionState.Capture("found","test",game,clock,player,world:owner);
            session.Save(new SaveWriter(bytes));
            saveMs=t.Elapsed.TotalMilliseconds;
            wire=bytes.Length;
            bytes.Position=0;
            t.Restart();
            var copy=GameSessionState.Load(new SaveReader(bytes,scope.Factory));
            restoreMs=t.Elapsed.TotalMilliseconds;
            version=copy.SaveVersion;
            var saved=copy.World.GetPart<EstablishedRoadPart>();
            if(road==null) Check(saved==null,"control gained roads");
            else
            {
                Check(saved!=null && saved.TryGet(key,out var restored) &&
                    restored.WorldSeed==seed && restored.PolicyVersion==road.PolicyVersion &&
                    restored.Outward.SequenceEqual(road.Outward) && restored.Home.SequenceEqual(road.Home),
                    "lost exact walk");
            }
            Check(copy.ZoneManager.CachedZoneCount==cachedAfter && copy.ZoneManager.ActiveZone.ZoneID==first.ZoneID &&
                visited.SequenceEqual(copy.ZoneManager.WorldMap.Visited.Cast<bool>()) && copy.Player.ID==player.ID &&
                copy.ZoneManager.CachedZones[home.ZoneID].GetEntityCell(copy.ZoneManager.CachedZones[home.ZoneID]
                    .GetEntitiesWithTag("Creature").Single(e=>e.ID==worker.ID))==copy.ZoneManager.CachedZones[home.ZoneID].GetCell(home.X,home.Y),
                "restored world changed");
        }
        var third=map.Shop(Lines[0].B);
        File.WriteAllText("founding.json",JsonConvert.SerializeObject(new
        {
            seed,mode,weight,before,cachedAfter,upper,version,wire,setupMs,setupBytes,elapsed,allocated,
            sampledHeapPeakDelta=peak-heap,retained,updates,saveMs,restoreMs,visited=visited.Count(v=>v),
            third=InventoryObservation(third,false),road,idsConsumed
        }));
    }
}
