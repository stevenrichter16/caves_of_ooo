using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Skills;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _collectorHurler;
        const string CollectorHurlerTarget="Overworld.13.8.0";
        const string CollectorHurlerNeighbor="Overworld.12.8.0";
        const string CollectorHurlerIntent="Enter the seed 29 candidate across its west edge from the neighboring surface. If a collector is present, observe whether it can bring its chosen loose item home while the uninvested traveler stands aside.";
        const string CollectorHurlerLimits="Single source-guided route with full-map pathfinding and actor/stock observations. The arrival turn already runs local AI. The traveler can affect detection by being present. A refused site or a failed trip is a measured outcome. The scout neither buys a skill nor takes the item.";
        static readonly string[] CollectorHurlerChecks={"ordinary_start","collector_fresh_hurler","collector_west_entry","collector_scout_outcome","collector_scout_restored"};
        bool CollectorHurlerEvidence=>HasYardCapture("collector-west-arrival") && HasYardCapture("collector-scout-outcome") && HasYardCapture("collector-scout-restored");

        public void InitializeCollectorHurler(ScenarioContext context)
        {
            _collectorHurler=true;
            _openingExpectedSeed=29;
            foreach(var channel in new[]{"ai","worldgen"})
            {
                _oldChannels[channel]=Diag.IsChannelEnabled(channel);
                Diag.SetChannel(channel,true);
            }
            Initialize(context,connectedBuild:"hurler");
        }

        Entity[] CollectorOwners()=>Zone.GetReadOnlyEntities().Where(e=>e.GetPart<SpreadCollectorPart>()?.Configured==true).ToArray();
        static string CollectorContents(Entity home)=>home?.GetPart<ContainerPart>() is ContainerPart c
            ? string.Join("|",c.Contents.OrderBy(i=>i.ID).Select(i=>i.BlueprintName+"#"+i.ID+"x"+Units(i))) : null;
        string CollectorHolder(string targetId,string homeId)
        {
            if(Owner(targetId) is Entity floor)return "ground "+Zone.GetEntityPosition(floor);
            if(Owner(homeId)?.GetPart<ContainerPart>()?.Contents.Any(i=>i.ID==targetId)==true)return "home "+homeId;
            var carrier=Zone.GetReadOnlyEntities().FirstOrDefault(e=>e.GetPart<InventoryPart>()?.Objects.Any(i=>i.ID==targetId)==true);
            return carrier==null?"absent from surveyed owners":"pack "+carrier.ID;
        }
        object CollectorActors()=>Zone.GetReadOnlyEntities().Where(e=>e.HasPart<BrainPart>() && e!=Player).OrderBy(e=>e.ID).Select(e=>new
        {
            e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString(),hp=e.GetStatValue("Hitpoints"),
            target=e.GetPart<BrainPart>().Target?.ID,visible=Zone.GetEntityCell(e)?.IsVisible,dead=CombatSystem.IsDeathHandled(e)
        }).ToArray();
        string CollectorSnapshot(string birdId,string itemId,string homeId)
        {
            if(birdId==null)return "unplaced "+Manager.Exploration.DispositionFor(CollectorHurlerTarget)+" configured="+CollectorOwners().Length;
            var bird=Owner(birdId);var role=bird?.GetPart<SpreadCollectorPart>();var home=Owner(homeId);
            return birdId+" "+(bird==null?"absent":Zone.GetEntityPosition(bird)+" hp="+bird.GetStatValue("Hitpoints"))
                +" phase="+role?.Phase+" actions="+role?.Actions+" item="+itemId+" "+CollectorHolder(itemId,homeId)
                +" copies="+CountGraphId(itemId)+" home="+homeId+" contents="+CollectorContents(home);
        }

        IEnumerator CollectorHurlerJourney()
        {
            int startTick=Tick,startLocal=_localInputs,startMap=_mapSteps;
            string skills=WetHurlerSkills(),playerId=Player.ID;
            Check("collector_fresh_hurler",Manager.WorldSeed==29 && Player.GetStatValue("SP")==0
                && Player.GetProperty(StartingBuildService.PropertyName)=="hurler" && StartingBuildService.PrimaryHandWeapon(Player)?.BlueprintName=="Dagger"
                && !Player.GetPart<SkillsPart>().HasSkill("Throwing_DrivingThrow") && !Player.GetPart<SkillsPart>().HasSkill("Throwing_FocusedSplash"));
            yield return TravelSurface(CollectorHurlerNeighbor);
            Require(!Manager.CachedZones.ContainsKey(CollectorHurlerTarget),"collector site has not been visited before the boundary approach");
            int edge=Zone.Width-1;
            // Prefer row 14. A blocked or occupied eastern edge on the
            // neighboring surface can move the crossing a few rows.
            var stand=Enumerable.Range(10,9).OrderBy(y=>Math.Abs(y-14))
                .Select(y=>Zone.GetCell(edge,y)).FirstOrDefault(c=>PathTo(at=>at==c)!=null);
            Require(stand!=null,"walkable approach to the eastern border of the neighboring surface near row 14");
            yield return DistrictWalk(stand,170);
            var beforeCross=Zone.GetEntityPosition(Player);
            int crossingWindow=_windows.Count;
            yield return Paid(Tap(Direction(1,0)),"local","collector-west-boundary-entry");
            Check("collector_west_entry",Zone.ZoneID==CollectorHurlerTarget && beforeCross.x==edge && At!=null && At.X==0);
            Require(Zone.ZoneID==CollectorHurlerTarget,"normal eastward keyboard crossing entered the selected surface");
            int arrival=Tick,arrivalHP=Player.GetStatValue("Hitpoints");
            int disposition=Manager.Exploration.DispositionFor(CollectorHurlerTarget);
            var assignment=Manager.Exploration.Find(CollectorHurlerTarget);
            var birds=CollectorOwners();
            var bird=birds.SingleOrDefault();var role=bird?.GetPart<SpreadCollectorPart>();
            string birdId=bird?.ID,itemId=role?.Target?.ID,homeId=role?.Home?.ID;
            var contents=role?.Home?.GetPart<ContainerPart>()?.Contents;
            int? initialHomeRows=contents?.Count,initialHomeUnits=contents?.Sum(Units);
            _observations.Add(new{phase="collector-west-entry",worldSeed=Manager.WorldSeed,zone=Zone.ZoneID,version=Manager.Exploration.Version,
                neighbor=CollectorHurlerNeighbor,previousX=beforeCross.x,previousY=beforeCross.y,x=At?.X,y=At?.Y,
                startTick,arrival,routeLocal=_localInputs-startLocal,atlasSteps=_mapSteps-startMap,elapsed=arrival-startTick,arrivalHP,
                family=assignment?.Family.ToString(),eligible=assignment?.PlacementEligible,disposition,birdId,itemId,homeId,
                item=role?.Target?.BlueprintName,quantity=role?.Quantity,targetX=role?.TargetX,targetY=role?.TargetY,
                home=role?.Home?.BlueprintName,homeX=role?.HomeX,homeY=role?.HomeY,initialHomeRows,initialHomeUnits,homeStock=CollectorContents(role?.Home),
                graph=CollectorSnapshot(birdId,itemId,homeId),actors=CollectorActors()});
            yield return Capture("collector-west-arrival");
            yield return CutbankSave("collector-west-arrival");
            string arrivalHash=_checkpointHash;
            int waits=0;
            bool FinishedTrip()=>bird!=null && (CombatSystem.IsDeathHandled(bird) || bird.GetStatValue("Hitpoints")<=0
                || role.Phase==SpreadCollectorPhase.Deposited || role.Phase==SpreadCollectorPhase.Stopped);
            // Waiting uses the ordinary clock and full active population. A
            // lethal or threatened observation is not a successful delivery.
            while(bird!=null && !FinishedTrip() && waits<60 && Player.GetStatValue("Hitpoints")>10)
            {
                if(Threats(Zone).Any(e=>SpatialQuery.Distance(Zone,Player,e)<=1))break;
                yield return Paid(Tap(Key.Period),"local","collector-stand-aside");
                waits++;
                _observations.Add(new{phase="collector-clock",waits,tick=Tick,hp=Player.GetStatValue("Hitpoints"),
                    graph=CollectorSnapshot(birdId,itemId,homeId),actors=CollectorActors()});
            }
            string outcome=bird==null ? (disposition==1?"site-refused":disposition==0?"site-unaccepted":"committed-site-without-observed-owner") :
                CombatSystem.IsDeathHandled(bird)||bird.GetStatValue("Hitpoints")<=0 ? "bird-died" :
                FinishedTrip() ? role.Phase.ToString() : "observation-interrupted";
            var events=YardRows(crossingWindow).Where(e=>e.Kind=="CollectorProgress" || e.Category=="damage" || e.Category=="worldgen").ToArray();
            string state=CollectorSnapshot(birdId,itemId,homeId);
            bool delivered=role?.Phase==SpreadCollectorPhase.Deposited && role.Home?.GetPart<ContainerPart>()?.Contents.Contains(role.Target)==true
                && role.Target?.GetPart<PhysicsPart>()?.InInventory==role.Home && CountGraphId(itemId)==1;
            _observations.Add(new{phase="collector-scout-outcome",outcome,waits,tick=Tick,elapsed=Tick-arrival,hp=Player.GetStatValue("Hitpoints"),
                arrivalHash,homeId,initialHomeRows,initialHomeUnits,finalHomeRows=contents?.Count,finalHomeUnits=contents?.Sum(Units),
                finalHomeStock=CollectorContents(role?.Home),graph=state,delivered,actors=CollectorActors(),events});
            bool negative=bird==null && disposition<2;
            Check("collector_scout_outcome",(negative || (FinishedTrip() && (role.Phase!=SpreadCollectorPhase.Deposited || delivered)))
                && WetHurlerSkills()==skills && Player.ID==playerId);
            yield return Capture("collector-scout-outcome");
            if(Player.GetStatValue("Hitpoints")<=10 || CombatSystem.IsDeathHandled(Player))yield break;
            string savedStats=Stats(Player),gear=Gear(Player);int savedTick=Tick;
            var savedPosition=Zone.GetEntityPosition(Player);var oldPlayer=Player;
            yield return CutbankSave("collector-west-outcome");
            string savedHash=_checkpointHash;
            yield return Reload(oldPlayer);
            Check("collector_scout_restored",HashFile(SaveFile())==savedHash && !ReferenceEquals(oldPlayer,Player) && Player.ID==playerId
                && Tick==savedTick && Zone.ZoneID==CollectorHurlerTarget && Zone.GetEntityPosition(Player)==savedPosition
                && CollectorSnapshot(birdId,itemId,homeId)==state && Stats(Player)==savedStats && Gear(Player)==gear && WetHurlerSkills()==skills);
            yield return Capture("collector-scout-restored");
        }
    }
}
