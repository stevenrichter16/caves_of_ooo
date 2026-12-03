using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _wetHurler;
        bool _wetHurlerLoadingDeath;
        const string WetHurlerIntent = "Take the seed 29 Hurler to the wet crossing and recover the original cache twice without buying a skill. Compare the direct dry route with a wider dry detour around live threats from the same arrival save.";
        const string WetHurlerLimits = "The driver knows the map and current actors. The cautious traveler can fall back when all dry approaches pass close to a threat. Both arms start from the same earned arrival, but F6 does not reproduce future AI rolls. This is one guided seed and build.";
        static readonly string[] WetHurlerChecks = { "ordinary_start", "hurler_original_kit", "wet_source", "uninvested_cache_recovery", "wet_cache_saved",
            "wet_matched_arrival", "cautious_cache_recovery", "cautious_cache_saved" };
        bool WetHurlerEvidence => HasYardCapture("wet-hurler-arrival") && new[]{"direct","cautious"}.All(arm=>
            HasYardCapture("wet-hurler-"+arm+"-original-cache") && HasYardCapture("wet-hurler-"+arm+"-restored"));

        public void InitializeWetHurler(ScenarioContext context)
        {
            _wetHurler = true;
            _openingExpectedSeed = 29;
            Initialize(context, connectedBuild:"hurler");
        }

        string WetHurlerSkills() => string.Join("|", Player.GetPart<SkillsPart>().SkillList.Select(s=>s.GetType().Name).OrderBy(s=>s));
        string WetHurlerPack() => string.Join("|",Player.GetPart<InventoryPart>().Objects.OrderBy(e=>e.ID).Select(e=>e.BlueprintName+"#"+e.ID+"x"+Units(e)));
        static bool WetHurlerDead(Entity actor) => actor.GetStatValue("Hitpoints")<=0 || CombatSystem.IsDeathHandled(actor);

        // A paid key may kill the traveler before an inventory helper tries to
        // dismiss its modal. Stop that nested input sequence immediately.
        IEnumerator WetHurlerUntilDeath(IEnumerator action,Entity actor)
        {
            var stack=new Stack<IEnumerator>();
            stack.Push(action);
            try
            {
                while(stack.Count>0 && !WetHurlerDead(actor))
                {
                    var current=stack.Peek();
                    if(!current.MoveNext()) { (stack.Pop() as IDisposable)?.Dispose(); continue; }
                    if(current.Current is IEnumerator child) stack.Push(child);
                    else yield return current.Current;
                }
            }
            finally
            {
                while(stack.Count>0) (stack.Pop() as IDisposable)?.Dispose();
                if(WetHurlerDead(actor)) InputSystem.QueueStateEvent(_keyboard,new KeyboardState());
            }
        }

        void WetHurlerFatalWindow(Entity actor,string label,string marker,int beforeEnergy,int beforeTick,int speed)
        {
            var rows=Window(marker);
            int endEnergy=_input.TurnManager.GetEnergy(actor);
            bool clockVerified=DensityCampaignNativeEvidence.TryClock(rows,marker,actor.ID,"local",beforeEnergy,endEnergy,Tick-beforeTick,speed,out var receipt);
            _windows.Add(new{label,kind="local",marker,beforeEnergy,afterEnergy=endEnergy,beforeTick,afterTick=Tick,clockVerified,receipt,rows});
            _localInputs++;
            if(clockVerified){_completedTurns+=receipt.CompletedTurns;_pureClock+=receipt.PureClock;}
        }
        string WetHurlerStock(Entity cache) => string.Join("|",cache.GetPart<ContainerPart>().Contents.OrderBy(e=>e.ID)
            .Select(e=>e.BlueprintName+"#"+e.ID+"x"+Units(e)+"@"+e.GetPart<PhysicsPart>()?.InInventory?.ID));
        string WetHurlerGuardState(IEnumerable<string> ids) => string.Join("|",ids.Select(id=>
        {
            var owner=Owner(id);
            return owner==null ? id+" absent" : id+" "+owner.BlueprintName+" "+Zone.GetEntityPosition(owner)+" "+owner.GetStatValue("Hitpoints")
                +" "+CombatSystem.IsDeathHandled(owner)+" target="+owner.GetPart<BrainPart>()?.Target?.ID;
        }));
        object WetHurlerActors(IEnumerable<Entity> guards) => guards.Select(e=>new
        {
            e.ID, e.BlueprintName, at=Zone.GetEntityCell(e)==null?null:Zone.GetEntityPosition(e).ToString(),
            hp=e.GetStatValue("Hitpoints"), dead=CombatSystem.IsDeathHandled(e), target=e.GetPart<BrainPart>()?.Target?.ID
        }).ToArray();

        IEnumerator WetHurlerJourney()
        {
            var skills = Player.GetPart<SkillsPart>();
            string startingSkills=WetHurlerSkills(), startingPack=WetHurlerPack();
            int startingSP=Player.GetStatValue("SP"), startingHp=Player.GetStatValue("Hitpoints");
            bool originalKit=skills.HasSkill("ThrowingSkill") && skills.HasSkill("Throwing_MeasuredThrow")
                && skills.HasSkill("Throwing_RecoveringStep") && !skills.HasSkill("Throwing_DrivingThrow")
                && !skills.HasSkill("Throwing_FocusedSplash") && Packed("Dagger")==3
                && StartingBuildService.PrimaryHandWeapon(Player)?.BlueprintName=="Dagger";
            Check("hurler_original_kit",originalKit && startingSP==0);
            var planned=Manager.Exploration.Entries.SingleOrDefault(e=>e.Family==SpreadExplorationFamily.WetCrossing);
            Require(planned!=null && planned.ZoneID=="Overworld.13.12.0","the ordinary seed 29 plan contains the surveyed wet crossing");
            yield return TravelSurface(planned.ZoneID);
            var pools=Zone.GetReadOnlyEntities().Where(e=>e.GetProperty(ConnectedSpreadSatellite.RoleKey)=="wet-lane").ToArray();
            var cache=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.GetPart<ContainerPart>()?.Contents.Any(i=>i.BlueprintName=="ShatteredRimeGrimoire")==true);
            var guards=Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="MarlbackScrabbler").OrderBy(e=>e.ID).ToArray();
            Require(cache!=null && pools.Length==4 && guards.Length==2,"original generated wet lane, stocked crate and two live Scrabblers");
            var container=cache.GetPart<ContainerPart>();
            var goods=container.Contents.ToArray();
            string cacheId=cache.ID, zoneId=Zone.ZoneID;
            Check("wet_source",Manager.Exploration.DispositionFor(zoneId)==2 && goods.All(i=>i.GetPart<PhysicsPart>()?.InInventory==cache)
                && goods.Where(i=>i.BlueprintName=="Emberwheat").Sum(Units)>=2 && guards.All(g=>g.GetStatValue("Hitpoints")>0));
            yield return CutbankSave("uninvested-hurler-arrival");
            string arrivalFile=_cutbankComparisonSave, arrivalHash=_checkpointHash, playerId=Player.ID;
            var arrivalPosition=Zone.GetEntityPosition(Player);
            var guardIds=guards.Select(e=>e.ID).ToArray();
            string arrivalGear=Gear(Player), arrivalStats=Stats(Player), arrivalStock=WetHurlerStock(cache), arrivalGuards=WetHurlerGuardState(guardIds);
            int arrivalTick=Tick, arrivalEnergy=Energy, arrivalWorld=WorldClock.CurrentTick, arrivalWallet=TradeSystem.GetDrams(Player);
            _observations.Add(new{phase="wet-hurler-source",version=Manager.Exploration.Version,zone=zoneId,arrival=Zone.GetEntityPosition(Player).ToString(),
                cache=cacheId,cacheAt=Zone.GetEntityPosition(cache).ToString(),guards=WetHurlerActors(guards),goods=arrivalStock,startingPack,startingSkills,startingSP,startingHp,
                equipped=arrivalGear,arrivalTick,atlasSteps=_mapSteps,checkpoint=arrivalHash});
            yield return Capture("wet-hurler-arrival");
            yield return WetHurlerArm(cache,guardIds,false);
            var oldPlayer=Player;
            _cutbankComparisonSave=arrivalFile;
            _checkpointHash=arrivalHash;
            _wetHurlerLoadingDeath=WetHurlerDead(oldPlayer);
            _observations.Add(new{phase="wet-hurler-return-to-arrival",method=_wetHurlerLoadingDeath?"death screen L":"F6",expected=arrivalHash});
            try { yield return CutbankReloadComparison(); }
            finally { _wetHurlerLoadingDeath=false; }
            var restored=Owner(cacheId);
            bool matched=HashFile(SaveFile())==arrivalHash && !ReferenceEquals(oldPlayer,Player) && Player.ID==playerId
                && Zone.ZoneID==zoneId && Zone.GetEntityPosition(Player)==arrivalPosition && Tick==arrivalTick && Energy==arrivalEnergy
                && WorldClock.CurrentTick==arrivalWorld && TradeSystem.GetDrams(Player)==arrivalWallet && Stats(Player)==arrivalStats
                && Gear(Player)==arrivalGear && WetHurlerSkills()==startingSkills && restored!=null && restored!=cache
                && WetHurlerStock(restored)==arrivalStock && WetHurlerGuardState(guardIds)==arrivalGuards;
            Check("wet_matched_arrival",matched);
            Require(matched,"the cautious route starts from the exact earned disk save, guards, cache and traveler");
            yield return Capture("wet-hurler-cautious-arrival");
            yield return WetHurlerArm(restored,guardIds,true);
        }

        IEnumerator WetHurlerArm(Entity cache,string[] guardIds,bool wide)
        {
            string arm=wide?"cautious":"direct", prefix="wet-hurler-"+arm+"-";
            string recoveredCheck=wide?"cautious_cache_recovery":"uninvested_cache_recovery";
            string savedCheck=wide?"cautious_cache_saved":"wet_cache_saved";
            var container=cache.GetPart<ContainerPart>();
            var goods=container.Contents.ToArray();
            var original=goods.Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            var guards=guardIds.Select(Owner).ToArray();
            string cacheId=cache.ID, zoneId=Zone.ZoneID, startingSkills=WetHurlerSkills(), startingPack=WetHurlerPack();
            int tick=Tick, inputs=_localInputs, window=_windows.Count, startingSP=Player.GetStatValue("SP"), startingHp=Player.GetStatValue("Hitpoints");
            _observations.Add(new{phase="wet-hurler-route-start",arm,tick,startingHp,startingSP,checkpoint=_checkpointHash,
                guardState=WetHurlerGuardState(guardIds),stock=WetHurlerStock(cache),startingPack,
                policy=wide?"Accept any length of dry route keeping every step more than two cells from current hostiles. If unavailable, try clearance one, then a legal dry route at clearance zero."
                    :"Prefer clearance one only if it adds at most two steps over the shortest legal dry route."});
            var trace=new List<object>();
            bool Adjacent(Cell c) => SpatialQuery.DistanceToCell(Zone,cache,c.X,c.Y)<=1;
            bool NeedsTonic(Entity[] threats) => Player.GetStatValue("Hitpoints")<=22 && Packed("HealingTonic")>0
                && threats.Any(e=>SpatialQuery.Distance(Zone,Player,e)<=2);
            IEnumerator RecordCasualty(string action)
            {
                var damage=YardRows(window).Where(e=>e.Category=="damage" && e.Kind=="DamageDealt" && e.TargetId==Player.ID).ToArray();
                _observations.Add(new{phase="wet-hurler-fell",arm,action,trace,checkpoint=_checkpointHash,guards=WetHurlerActors(guards),
                    startTick=tick,endTick=Tick,localActions=_localInputs-inputs,startingHp,finalHp=Player.GetStatValue("Hitpoints"),damage,
                    cacheId,stockAfter=WetHurlerStock(cache),recoveryVerified=false});
                Check(recoveredCheck,false);
                yield return Capture(prefix+"fell");
            }
            for(int n=0; n<120; n++)
            {
                var threats=Threats(Zone);
                bool heal=NeedsTonic(threats);
                if(Adjacent(At) && !heal)break;
                var fast=PathTo(Adjacent,clearance:0);
                var cautious=PathTo(Adjacent);
                var detour=wide ? PathTo(Adjacent,clearance:2) : null;
                var path=wide ? (detour??cautious??fast) :
                    (cautious!=null && (fast==null || cautious.Count<=fast.Count+2) ? cautious : fast);
                int clearance=path==null ? -1 : ReferenceEquals(path,detour) ? 2 : ReferenceEquals(path,cautious) ? 1 : 0;
                string fallback=wide && detour==null ? (cautious!=null ? "no dry clearance-two route; using clearance one" :
                    fast!=null ? "no dry clearance-two or clearance-one route; using clearance zero" : "no unoccupied dry route") : null;
                var threat=threats.Where(e=>SpatialQuery.Distance(Zone,Player,e)==1).OrderBy(e=>e.GetStatValue("Hitpoints")).FirstOrDefault();
                var from=At;
                string action;
                if(heal)
                {
                    action="heal";
                    var tonic=Player.GetPart<InventoryPart>().Objects.First(e=>e.BlueprintName=="HealingTonic");
                    yield return Paid(ItemAction(tonic,"ApplyTonic"),"local",prefix+"defensive-tonic");
                }
                else if(path!=null && path.Count>0)
                {
                    var next=Zone.GetCell(path[0].x,path[0].y);
                    Require(Safe(Zone,next,clearance) && Zone.CanPlaceFootprint(Player,next.X,next.Y),"actual dry open footprint with chosen clearance");
                    action="walk";
                    yield return Paid(Tap(Direction(next.X-from.X,next.Y-from.Y)),"local",prefix+"dry-step");
                    Require(WetHurlerDead(Player) || At==next,"actual cacheward step completed");
                }
                else
                {
                    Require(threat!=null,"walkable dry route or contacting blocking threat");
                    action="defend";
                    var cell=Zone.GetEntityCell(threat);
                    yield return Paid(Tap(Direction(cell.X-from.X,cell.Y-from.Y)),"local",prefix+"defend-blocked-way");
                }
                trace.Add(new{action,fromX=from.X,fromY=from.Y,x=At?.X,y=At?.Y,hp=Player.GetStatValue("Hitpoints"),tick=Tick,
                    cautiousLength=cautious?.Count,fastDryLength=fast?.Count,detourLength=detour?.Count,clearance,fallback,
                    guards=WetHurlerActors(guards)});
                if(WetHurlerDead(Player))
                {
                    yield return RecordCasualty(action);
                    yield break;
                }
            }
            Require(Adjacent(At),"the traveler reached the original cache");
            int beforeWallet=TradeSystem.GetDrams(Player);
            var amounts=goods.GroupBy(i=>i.BlueprintName).ToDictionary(g=>g.Key,g=>g.Sum(Units));
            var before=amounts.Keys.ToDictionary(bp=>bp,Packed);
            Require(goods.All(i=>container.Contents.Contains(i) && i.GetPart<PhysicsPart>()?.InInventory==cache),"the same source owners remain before collection");
            yield return Paid(DistrictTakeCache(cache,goods,prefix+"original-cache"),"local",prefix+"collect");
            if(WetHurlerDead(Player))
            {
                yield return RecordCasualty("collect");
                yield break;
            }
            var after=amounts.Keys.ToDictionary(bp=>bp,Packed);
            int coins=amounts.TryGetValue("GoldCoin",out int gold)?gold:0;
            var sources=goods.Select(item=>new{item.ID,item.BlueprintName,units=Units(item),holder=item.GetPart<PhysicsPart>()?.InInventory?.ID,
                owned=Owns(Player,item),copies=CountGraphId(item.ID),zone=item.SpatialZone?.ZoneID}).ToArray();
            bool custody=container.Contents.Count==0 && TradeSystem.GetDrams(Player)==beforeWallet+coins*5
                && amounts.All(kv=>after[kv.Key]==before[kv.Key]+(kv.Key=="GoldCoin"?0:kv.Value))
                && sources.All(i=>i.owned ? i.holder==Player.ID && i.copies==1 && i.units>0
                    : i.holder==null && i.zone==null && i.copies==0 && i.units==0);
            var damage=YardRows(window).Where(e=>e.Category=="damage" && e.Kind=="DamageDealt").ToArray();
            _observations.Add(new{phase="wet-hurler-recovered",arm,trace,original,sources,startingPack,finalPack=WetHurlerPack(),startingSP,finalSP=Player.GetStatValue("SP"),
                startTick=tick,endTick=Tick,elapsed=Tick-tick,localActions=_localInputs-inputs,startingHp,finalHp=Player.GetStatValue("Hitpoints"),
                beforeWallet,afterWallet=TradeSystem.GetDrams(Player),before,after,custody,damage,guards=WetHurlerActors(guards),remainingTonics=Packed("HealingTonic")});
            Check(recoveredCheck,custody && startingSkills==WetHurlerSkills() && Player.GetStatValue("Hitpoints")>0);
            int savedTick=Tick,savedSP=Player.GetStatValue("SP"),savedWallet=TradeSystem.GetDrams(Player);
            string savedPack=WetHurlerPack(),savedStats=Stats(Player),savedGear=Gear(Player),savedGuards=WetHurlerGuardState(guardIds);
            var savedPosition=Zone.GetEntityPosition(Player);
            var prior=Player;
            yield return CutbankSave("uninvested-hurler-"+arm+"-aftermath");
            string savedHash=_checkpointHash;
            yield return Reload(prior);
            var restored=Owner(cacheId);
            bool retained=HashFile(SaveFile())==savedHash && !ReferenceEquals(prior,Player) && restored!=cache
                && restored?.GetPart<ContainerPart>()?.Contents.Count==0 && Zone.GetEntityPosition(Player)==savedPosition
                && Zone.ZoneID==zoneId && Tick==savedTick && TradeSystem.GetDrams(Player)==savedWallet && Player.GetStatValue("SP")==savedSP
                && WetHurlerPack()==savedPack && Gear(Player)==savedGear && Stats(Player)==savedStats && WetHurlerSkills()==startingSkills
                && WetHurlerGuardState(guardIds)==savedGuards;
            _observations.Add(new{phase="wet-hurler-restored",arm,savedHash,restoredHash=HashFile(SaveFile()),retained,
                tick=Tick,hp=Player.GetStatValue("Hitpoints"),guards=WetHurlerGuardState(guardIds),cacheId,stock=restored==null?null:WetHurlerStock(restored)});
            Check(savedCheck,retained);
            yield return Capture(prefix+"restored");
        }
    }
}
