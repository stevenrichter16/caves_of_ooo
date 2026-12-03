using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _wetHurler;
        const string WetHurlerIntent = "Take the seed 29 Hurler to the generated wet crossing and recover the whole cache without buying a skill. Walk directly to an available dry cache-side square and preserve the ordinary guards when they can be bypassed.";
        const string WetHurlerLimits = "The route planner observes the generated map, cache and actors. This is a guided generalist baseline on one seed. Live actors and future rolls can vary. The player begins with the authored Hurler kit and common glade supplies.";
        static readonly string[] WetHurlerChecks = { "ordinary_start", "hurler_original_kit", "wet_source", "uninvested_cache_recovery", "wet_cache_saved" };
        bool WetHurlerEvidence => HasYardCapture("wet-hurler-arrival") && HasYardCapture("wet-hurler-original-cache") && HasYardCapture("wet-hurler-restored");

        public void InitializeWetHurler(ScenarioContext context)
        {
            _wetHurler = true;
            _openingExpectedSeed = 29;
            Initialize(context, connectedBuild:"hurler");
        }

        string WetHurlerSkills() => string.Join("|", Player.GetPart<SkillsPart>().SkillList.Select(s=>s.GetType().Name).OrderBy(s=>s));
        string WetHurlerPack() => string.Join("|",Player.GetPart<InventoryPart>().Objects.OrderBy(e=>e.ID).Select(e=>e.BlueprintName+"#"+e.ID+"x"+Units(e)));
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
            var original=goods.Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            string cacheId=cache.ID, zoneId=Zone.ZoneID;
            Check("wet_source",Manager.Exploration.DispositionFor(zoneId)==2 && goods.All(i=>i.GetPart<PhysicsPart>()?.InInventory==cache)
                && goods.Where(i=>i.BlueprintName=="Emberwheat").Sum(Units)>=2 && guards.All(g=>g.GetStatValue("Hitpoints")>0));
            yield return CutbankSave("uninvested-hurler-arrival");
            int tick=Tick, inputs=_localInputs, window=_windows.Count;
            _observations.Add(new{phase="wet-hurler-source",version=Manager.Exploration.Version,zone=zoneId,arrival=Zone.GetEntityPosition(Player).ToString(),
                cache=cacheId,cacheAt=Zone.GetEntityPosition(cache).ToString(),guards=WetHurlerActors(guards),goods=original,startingPack,startingSkills,startingSP,startingHp,
                equipped=Gear(Player),arrivalTick=tick,atlasSteps=_mapSteps,checkpoint=_checkpointHash,
                policy="Walk toward any legal dry cache-adjacent square. Prefer threat clearance when its route adds at most two steps. If blocked, defend in melee only at actual contact."});
            yield return Capture("wet-hurler-arrival");
            var trace=new List<object>();
            bool Adjacent(Cell c) => SpatialQuery.DistanceToCell(Zone,cache,c.X,c.Y)<=1;
            for(int n=0; n<120 && !Adjacent(At); n++)
            {
                var fast=PathTo(Adjacent,clearance:0);
                var cautious=PathTo(Adjacent);
                var path=(cautious!=null && (fast==null || cautious.Count<=fast.Count+2))?cautious:fast;
                var threat=Threats(Zone).Where(e=>SpatialQuery.Distance(Zone,Player,e)==1).OrderBy(e=>e.GetStatValue("Hitpoints")).FirstOrDefault();
                var from=At;
                string action;
                if(threat!=null && Player.GetStatValue("Hitpoints")<=15 && Packed("HealingTonic")>0)
                {
                    action="heal";
                    var tonic=Player.GetPart<InventoryPart>().Objects.First(e=>e.BlueprintName=="HealingTonic");
                    yield return Paid(ItemAction(tonic,"ApplyTonic"),"local","wet-hurler-defensive-tonic");
                }
                else if(path!=null && path.Count>0)
                {
                    var next=Zone.GetCell(path[0].x,path[0].y);
                    Require(Safe(Zone,next,0) && Zone.CanPlaceFootprint(Player,next.X,next.Y),"actual dry open footprint");
                    action="walk";
                    yield return Paid(Tap(Direction(next.X-from.X,next.Y-from.Y)),"local","wet-hurler-dry-step");
                    Require(At==next || Player.GetStatValue("Hitpoints")<=0,"actual cacheward step completed");
                }
                else
                {
                    Require(threat!=null,"walkable dry route or contacting blocking threat");
                    action="defend";
                    var cell=Zone.GetEntityCell(threat);
                    yield return Paid(Tap(Direction(cell.X-from.X,cell.Y-from.Y)),"local","wet-hurler-defend-blocked-way");
                }
                trace.Add(new{action,fromX=from.X,fromY=from.Y,x=At?.X,y=At?.Y,hp=Player.GetStatValue("Hitpoints"),tick=Tick,
                    cautiousLength=cautious?.Count,fastDryLength=fast?.Count});
                if(At==null || Player.GetStatValue("Hitpoints")<=0)
                {
                    _observations.Add(new{phase="wet-hurler-fell",trace,checkpoint=_checkpointHash,guards=WetHurlerActors(guards)});
                    Check("uninvested_cache_recovery",false);
                    yield return Capture("wet-hurler-fell");
                    yield break;
                }
            }
            Require(Adjacent(At),"the traveler reached the original cache");
            int beforeWallet=TradeSystem.GetDrams(Player);
            var amounts=goods.GroupBy(i=>i.BlueprintName).ToDictionary(g=>g.Key,g=>g.Sum(Units));
            var before=amounts.Keys.ToDictionary(bp=>bp,Packed);
            Require(goods.All(i=>container.Contents.Contains(i) && i.GetPart<PhysicsPart>()?.InInventory==cache),"the same source owners remain before collection");
            yield return Paid(DistrictTakeCache(cache,goods,"wet-hurler-original-cache"),"local","wet-hurler-collect");
            var after=amounts.Keys.ToDictionary(bp=>bp,Packed);
            int coins=amounts.TryGetValue("GoldCoin",out int gold)?gold:0;
            var sources=goods.Select(item=>new{item.ID,item.BlueprintName,units=Units(item),holder=item.GetPart<PhysicsPart>()?.InInventory?.ID,
                owned=Owns(Player,item),copies=CountGraphId(item.ID),zone=item.SpatialZone?.ZoneID}).ToArray();
            bool custody=container.Contents.Count==0 && TradeSystem.GetDrams(Player)==beforeWallet+coins*5
                && amounts.All(kv=>after[kv.Key]==before[kv.Key]+(kv.Key=="GoldCoin"?0:kv.Value))
                && sources.All(i=>i.owned ? i.holder==Player.ID && i.copies==1 && i.units>0
                    : i.holder==null && i.zone==null && i.copies==0 && i.units==0);
            var damage=YardRows(window).Where(e=>e.Category=="damage" && e.Kind=="DamageDealt").ToArray();
            _observations.Add(new{phase="wet-hurler-recovered",trace,original,sources,startingPack,finalPack=WetHurlerPack(),startingSP,finalSP=Player.GetStatValue("SP"),
                startTick=tick,endTick=Tick,elapsed=Tick-tick,localActions=_localInputs-inputs,startingHp,finalHp=Player.GetStatValue("Hitpoints"),
                beforeWallet,afterWallet=TradeSystem.GetDrams(Player),before,after,custody,damage,guards=WetHurlerActors(guards),remainingTonics=Packed("HealingTonic")});
            Check("uninvested_cache_recovery",custody && startingSkills==WetHurlerSkills() && Player.GetStatValue("Hitpoints")>0);
            int savedTick=Tick,savedSP=Player.GetStatValue("SP"),savedWallet=TradeSystem.GetDrams(Player);
            string savedPack=WetHurlerPack(),savedStats=Stats(Player);
            var prior=Player;
            yield return CutbankSave();
            yield return Reload(prior);
            var restored=Owner(cacheId);
            Check("wet_cache_saved",!ReferenceEquals(prior,Player) && Owner(cacheId)!=cache && restored?.GetPart<ContainerPart>()?.Contents.Count==0 && At!=null
                && Zone.ZoneID==zoneId && Tick==savedTick && TradeSystem.GetDrams(Player)==savedWallet && Player.GetStatValue("SP")==savedSP
                && WetHurlerPack()==savedPack && Stats(Player)==savedStats && WetHurlerSkills()==startingSkills);
            yield return Capture("wet-hurler-restored");
        }
    }
}
