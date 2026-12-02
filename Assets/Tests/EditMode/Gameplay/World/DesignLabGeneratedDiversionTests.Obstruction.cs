using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using NUnit.Framework;
using WorldZone = CavesOfOoo.Core.Zone;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabGeneratedDiversionTests
    {
        const int StartupScreenBudget = 24;
        sealed class ObstructionReport
        {
            public int seed;
            public string method = "Prospective actual-obstruction experiment, separate from the original negative route-pressure experiment. " +
                "Production hearing only; reserved seeds64/65 and the same three nearest ordinary Spread depth12 caves. " +
                "Fixed cave/hunter/stair/radius4,5,6/direction order; at most24 legal hunter/stair/approach startups per cave. " +
                "Placement and <=12-step production route prefilter precedes startup. Selection uses the first actual input checkpoint after normal scheduling. " +
                "Only the player is transferred for setup. Natural actors/terrain are not repositioned, frozen, pacified, or assigned RNG seeds. " +
                "Read-only physical-route oracle compares the same world with only the selected hunter ignored versus every real body retained. " +
                "Pressure requires a 3–12-action hunter-ignored route and an occupied route at least3 actions longer or absent within16. " +
                "Easy control requires an equal-cost occupied route, at most6 actions, with the selected hunter at least3 cells from that route. " +
                "Both require the hunter currently visible and an ordinary lawful clear away landing. " +
                "The oracle uses CanPlaceFootprint, actual MovementSystem/Zone.MoveEntity diagonal legality, and one extra action per closed operable door. " +
                "It is a physical graph: hazards, movement callbacks and walking energy are resolved only by real replay, not forecast as safe. " +
                "No radius exclusion is used to manufacture an occupied-body detour. Direct/wait/throw follow the hunter-ignored route; detour follows the actual occupied route. " +
                "All replay and budget limitations of the original harness apply, including no bump combat and at most16 observed paid actions before stopping. " +
                "Scheduler overshoots invalidate comparison. Production save resets AI RNG, so arms are not RNG-matched causal trials. " +
                "Original strict Pareto criterion remains separate. Prospective protective tradeoff requires alive stair access, >=10HP more than the healthiest successful nonthrow arm, " +
                "and <=2 extra actions versus the fastest successful nonthrow arm. Dagger abandonment and optional recovery/return remain explicit costs. " +
                "Raw checkpoint bytes and native recipes preserve the selected graph across domain reload; selection is assisted, and native ascent/full journey is not established by this test.";
            public readonly List<object> screens = new List<object>();
            public readonly List<object> encounters = new List<object>();
            public bool observedAdvantage, observedAlternative, prospectiveProtectiveTradeoff, observedObstructionBenefit;
        }
        sealed class ObstructionProposal
        {
            public string zone, hunter, stair;
            public int ax, ay, sx, sy;
        }
        sealed class ObstructionSelection
        {
            public Candidate candidate;
            public byte[] bytes;
            public string observableState, checkpointFile, checkpointSha256;
            public object geometry;
        }
        sealed class PhysicalRoute
        {
            public int actions;
            public List<(int x,int y)> cells;
        }

        [TestCase(64)]
        [TestCase(65)]
        [Explicit("DL-010 prospective production-only actual-obstruction experiment; retain no-opportunity and negative results.")]
        public void GeneratedActualObstructionRequiresProspectiveAccessBenefit(int seed)
        {
            var report=new ObstructionReport{seed=seed};
            string directory=Path.Combine(Path.GetTempPath(),"coo-dl010-generated-diversion");
            Directory.CreateDirectory(directory);
            string stem=DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")+"-obstruction-seed"+seed;
            string reportPath=Path.Combine(directory,stem+".json");
            try
            {
                using var factions=new OrdinaryFactionScope();
                using var scope=new HaulingContentScope();scope.Seed(seed);Factory=scope.Factory;
                CropSystem.Factory=SeedPart.Factory=HarvestablePart.Factory=MaterialReactionResolver.Factory=Factory;
                Assert.True(Zone.RemoveEntity(Actor));Actor=Factory.CreateEntity("Player");
                var build=StartingBuildService.ApplyClassicFallback(Actor,Factory);
                Assert.True(build.Success,string.Join("; ",build.Errors));
                string daggerId=DensityLootTestScope.Gear(Actor).Single(e=>e.BlueprintName=="Dagger").ID;
                var manager=OverworldZoneManager.CreateDetached(Factory,seed,true);
                var origin=WorldMap.FromZoneID(WorldMap.StartingZoneID);
                var addresses=(from y in Enumerable.Range(0,WorldMap.Height)
                    from x in Enumerable.Range(0,WorldMap.Width)
                    let id=WorldMap.ToZoneID(x,y,12)
                    let plan=UndergroundLayoutPlan.Select(seed,id,manager.WorldMap.GetBiome(x,y),manager.WorldMap.GetPOI(x,y),Factory)
                    where plan.IsOrdinaryColumn&&plan.SurfaceBiome==BiomeType.Spread&&ZoneTierPolicy.TierFor(id)==5
                    orderby Math.Abs(x-origin.x)+Math.Abs(y-origin.y),y,x select id).Take(3).ToArray();
                var proposals=new Dictionary<string,List<ObstructionProposal>>();
                var startupRows=new Dictionary<string,List<object>>();
                foreach(string id in addresses)
                {
                    var zone=manager.GetZone(id);var reasons=new Dictionary<string,int>();
                    var rows=new List<object>();startupRows[id]=rows;
                    proposals[id]=ObstructionProposals(zone,reasons);
                    report.screens.Add(new{zone=id,residents=Roster(zone),prefilterRejections=reasons,
                        legalProposalCount=proposals[id].Count,startupBudget=StartupScreenBudget,
                        prefilterStoppedAtBudget=proposals[id].Count==StartupScreenBudget,actualStartups=rows});
                }
                var first=addresses.SelectMany(id=>proposals[id]).FirstOrDefault();
                if(first==null)Assert.Inconclusive("No legal approach in the reserved caves; prefilter failures retained.");
                Zone=manager.GetZone(first.zone);Assert.True(Zone.AddEntity(Actor,first.ax,first.ay));
                manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;Clock=new TurnManager();
                var world=new Entity{BlueprintName="World"};world.SetTag("WorldEntity");
                world.AddPart(new GasSystemPart());world.AddPart(new CropSystemPart());TurnManager.World=world;
                byte[] unplayed=Save(manager);
                var selected=new List<ObstructionSelection>();

                foreach(string id in addresses)
                foreach(var proposal in proposals[id])
                {
                    if(selected.Count==2)break;
                    manager=Restore(unplayed);Assert.True(Zone.RemoveEntity(Actor));
                    Zone=manager.GetZone(proposal.zone);Assert.True(Zone.AddEntity(Actor,proposal.ax,proposal.ay));
                    manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;Clock=new TurnManager();
                    foreach(var creature in Zone.GetEntitiesWithTag("Creature"))
                    {
                        Clock.AddEntity(creature);var brain=creature.GetPart<BrainPart>();
                        if(brain==null)continue;
                        brain.CurrentZone=Zone;brain.Rng=new Random();
                        var at=Zone.GetEntityPosition(creature);brain.StartingCellX=at.x;brain.StartingCellY=at.y;
                    }
                    if(!Clock.IsRegistered(Actor))Clock.AddEntity(Actor);
                    Clock.ProcessUntilPlayerTurn();Observe();
                    var hunter=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==proposal.hunter);
                    var stair=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==proposal.stair&&e.HasPart<StairsUpPart>());
                    string rejected=null,kind=null;
                    PhysicalRoute clear=null,occupied=null;Cell landing=null;
                    if(!Alive()||!Clock.WaitingForInput||Clock.CurrentActor!=Actor||Actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()==true)
                        rejected="player-not-ready-after-normal-startup";
                    else if(!EligibleHunter(hunter)||stair==null)rejected="hunter-or-stair-ineligible-after-startup";
                    else if(!CombatIntentReadout.IsVisibleActor(hunter,Zone))rejected="hunter-not-visible-at-checkpoint";
                    else
                    {
                        var destination=Zone.GetEntityCell(stair);
                        clear=PhysicalShortestRoute(destination.X,destination.Y,hunter);
                        occupied=PhysicalShortestRoute(destination.X,destination.Y,null);
                        if(clear==null||clear.actions<3||clear.actions>12)rejected="actual-clear-route-outside-three-to-twelve";
                        else
                        {
                            var body=Zone.GetOccupiedCells(hunter).ToArray();
                            bool pressure=occupied==null||occupied.actions>=clear.actions+3;
                            bool easy=occupied!=null&&occupied.actions==clear.actions&&occupied.actions<=6
                                &&clear.cells.All(p=>body.All(cell=>Distance(p.x,p.y,cell.X,cell.Y)>=3));
                            if(pressure&&!selected.Any(s=>s.candidate.kind=="pressure"))kind="pressure";
                            else if(easy&&!selected.Any(s=>s.candidate.kind=="easy-control"))kind="easy-control";
                            else rejected=pressure||easy?"matching-kind-already-selected":"actual-body-does-not-provide-required-pressure-or-easy-control";
                            if(kind!=null)
                            {
                                var dagger=DensityLootTestScope.Gear(Actor).Single(e=>e.ID==daggerId);
                                landing=Landing(Zone,hunter,dagger,clear.cells);
                                if(landing==null){rejected="no-visible-clear-away-landing-at-checkpoint";kind=null;}
                            }
                        }
                    }
                    var geometry=new{proposal.zone,proposal.hunter,proposal.stair,player=At(Zone,Actor),hunterAt=At(Zone,hunter),
                        hunterBody=hunter==null?null:Zone.GetOccupiedCells(hunter).Select(cell=>new{x=cell.X,y=cell.Y}).ToArray(),
                        stairAt=At(Zone,stair),tick=Clock.TickCount,clearActions=clear?.actions,occupiedActions=occupied?.actions,
                        clearRoute=Coordinates(clear?.cells),occupiedRoute=Coordinates(occupied?.cells),
                        landing=landing==null?null:new{x=landing.X,y=landing.Y},eligibility=hunter==null?null:HunterEligibility(hunter)};
                    startupRows[id].Add(new{proposal,selectedKind=kind,rejected,geometry});
                    if(kind==null)continue;
                    var stairCell=Zone.GetEntityCell(stair);
                    var candidate=new Candidate{kind=kind,zone=id,hunter=hunter.ID,stair=stair.ID,
                        ax=ActorCellX(),ay=ActorCellY(),sx=stairCell.X,sy=stairCell.Y,lx=landing.X,ly=landing.Y,
                        direct=clear.cells,detour=occupied?.cells};
                    byte[] bytes=Save(manager);
                    string checkpointFile=stem+"-"+kind+".bin";
                    string digest=CheckpointDigest(bytes);File.WriteAllBytes(Path.Combine(directory,checkpointFile),bytes);
                    var chosen=new ObstructionSelection{candidate=candidate,bytes=bytes,geometry=geometry,
                        observableState=State(candidate,daggerId),checkpointFile=checkpointFile,checkpointSha256=digest};
                    selected.Add(chosen);
                    WriteNativeRecipes(directory,stem,seed,reportPath,chosen,daggerId);
                    TestContext.WriteLine("DL010_R2_CHECKPOINT "+Path.Combine(directory,checkpointFile));
                }

                foreach(var choice in selected)
                {
                    var c=choice.candidate;var arms=new List<Arm>();
                    foreach(string policy in new[]{"direct","wait-two","detour","throw-up-to-two-waits"})
                    {
                        manager=Restore(choice.bytes);
                        Assert.AreEqual(choice.observableState,State(c,daggerId),"Same selected observable state from the exported checkpoint; no RNG-match claim.");
                        arms.Add(Replay(manager,c,daggerId,policy,c.direct));
                    }
                    var diversion=arms.Single(a=>a.policy=="throw-up-to-two-waits");
                    var alternatives=arms.Where(a=>a!=diversion).ToArray();
                    var successful=alternatives.Where(a=>a.reached).ToArray();
                    bool withinBudget=arms.All(a=>!a.budgetExceeded);
                    // Deliberately retain the original strict Pareto predicate.
                    bool advantage=withinBudget&&diversion.reached&&diversion.threw&&alternatives.All(a=>!a.reached||
                        diversion.accessActions<=a.accessActions&&diversion.accessHp>=a.accessHp&&
                        (diversion.accessActions<=a.accessActions-2||diversion.accessHp>=a.accessHp+10));
                    bool alternative=withinBudget&&alternatives.Any(a=>a.reached&&(!diversion.reached||
                        a.accessActions<=diversion.accessActions&&a.accessHp>=diversion.accessHp));
                    bool protective=withinBudget&&diversion.reached&&diversion.threw&&successful.Length>0
                        &&diversion.accessHp>=successful.Max(a=>a.accessHp)+10
                        &&diversion.accessActions<=successful.Min(a=>a.accessActions)+2;
                    report.observedAdvantage|=advantage;report.observedAlternative|=alternative;
                    report.prospectiveProtectiveTradeoff|=protective;
                    if(c.kind=="pressure")report.observedObstructionBenefit|=advantage||protective;
                    report.encounters.Add(new{candidate=c,choice.geometry,choice.checkpointFile,choice.checkpointSha256,
                        hearingPolicy="production",arms,observedAdvantage=advantage,observedAlternative=alternative,
                        prospectiveProtectiveTradeoff=protective,resourceDecision="Access and dagger recovery are separate decisions. Actual ascent is still required.",
                        inference="Prospectively classified observation; AI RNG resets under the production load contract. No claim of matched random futures."});
                }
                if(!selected.Any(s=>s.candidate.kind=="pressure"))
                    Assert.Inconclusive("No qualifying actual body obstruction in the bounded reserved caves; retain every startup rejection and easy comparison.");
                if(!report.observedObstructionBenefit)
                    Assert.Inconclusive("Actual obstruction comparisons produced no prospective production access benefit; the prior negative experiment remains unchanged.");
                if(!selected.Any(s=>s.candidate.kind=="easy-control")||!report.observedAlternative)
                    Assert.Inconclusive("Observed obstruction benefit lacks the required contrasting preferable ordinary alternative.");
            }
            finally
            {
                File.WriteAllText(reportPath,JsonConvert.SerializeObject(report,Formatting.Indented));
                TestContext.WriteLine("DL010_R2_OBSTRUCTION_REPORT "+reportPath);
            }
        }

        List<ObstructionProposal> ObstructionProposals(WorldZone zone,Dictionary<string,int> reasons)
        {
            var result=new List<ObstructionProposal>();
            var hunters=zone.GetReadOnlyEntities().Where(e=>e.HasPart<HuntsBySoundPart>())
                .OrderBy(e=>zone.GetEntityCell(e).Y).ThenBy(e=>zone.GetEntityCell(e).X)
                .ThenBy(e=>e.BlueprintName,StringComparer.Ordinal).ToArray();
            var stairs=zone.GetReadOnlyEntities().Where(e=>e.HasPart<StairsUpPart>())
                .OrderBy(e=>zone.GetEntityCell(e).Y).ThenBy(e=>zone.GetEntityCell(e).X).ToArray();
            foreach(var hunter in hunters)
            foreach(var stair in stairs)
            {
                if(!EligibleHunter(hunter)){Reject("hunter-ineligible");continue;}
                var h=zone.GetEntityCell(hunter);var s=zone.GetEntityCell(stair);
                foreach(int radius in new[]{4,5,6})foreach(var d in Directions)
                {
                    int x=h.X+d.x*radius,y=h.Y+d.y*radius;
                    if(!Safe(zone,zone.GetCell(x,y))){Reject("approach-occupied-or-hazardous");continue;}
                    var route=Route(zone,x,y,s.X,s.Y);
                    if(route==null||route.Count>12){Reject("prefilter-route-unavailable-or-over-twelve");continue;}
                    result.Add(new ObstructionProposal{zone=zone.ZoneID,hunter=hunter.ID,stair=stair.ID,ax=x,ay=y,sx=s.X,sy=s.Y});
                    if(result.Count==StartupScreenBudget)return result;
                }
            }
            return result;
            void Reject(string reason){reasons.TryGetValue(reason,out int n);reasons[reason]=n+1;}
        }
        bool EligibleHunter(Entity hunter)=>hunter!=null&&hunter.HasPart<HuntsBySoundPart>()&&!CombatSystem.IsDeathHandled(hunter)
            &&hunter.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true&&FactionManager.IsHostile(hunter,Actor)
            &&hunter.GetPart<BrainPart>() is {Wanders:true,WandersRandomly:true};

        // Dijkstra over at most2000 anchors and16 actions. It never mutates an
        // owner, door, tile or RNG. Ignoring one selected owner is a query, not a
        // temporary removal. Other natural creatures remain physical blockers.
        PhysicalRoute PhysicalShortestRoute(int gx,int gy,Entity ignoredHunter)
        {
            int width=WorldZone.Width,count=width*WorldZone.Height;
            int start=ActorCellY()*width+ActorCellX(),goal=gy*width+gx;
            if(start<0||goal<0||start>=count||goal>=count)return null;
            var costs=Enumerable.Repeat(int.MaxValue,count).ToArray();
            var previous=Enumerable.Repeat(-1,count).ToArray();
            var buckets=Enumerable.Range(0,Budget+1).Select(_=>new Queue<int>()).ToArray();
            costs[start]=0;buckets[0].Enqueue(start);
            bool wide=Actor.HasPart<SpatialFootprintPart>();
            for(int distance=0;distance<=Budget;distance++)while(buckets[distance].Count>0)
            {
                int node=buckets[distance].Dequeue();if(costs[node]!=distance)continue;
                if(node==goal)
                {
                    var cells=new List<(int x,int y)>();
                    for(int p=goal;p!=start;p=previous[p])cells.Add((p%width,p/width));
                    cells.Reverse();return new PhysicalRoute{actions=distance,cells=cells};
                }
                int x=node%width,y=node/width;
                foreach(var d in Directions)
                {
                    int nx=x+d.x,ny=y+d.y;
                    if(!Zone.CanPlaceFootprint(Actor,nx,ny,ignoring:ignoredHunter,allowOperableDoors:true))continue;
                    // Actual Zone.MoveEntity imposes this diagonal corner gate
                    // only on wide bodies; single-cell native input has no extra
                    // FindPath-only corner restriction.
                    if(wide&&d.x!=0&&d.y!=0
                        &&!Zone.CanPlaceFootprint(Actor,nx,y,ignoring:ignoredHunter)
                        &&!Zone.CanPlaceFootprint(Actor,x,ny,ignoring:ignoredHunter))continue;
                    var doors=new HashSet<Entity>();
                    foreach(var cell in Zone.GetOccupiedCells(Actor,nx,ny))foreach(var owner in cell.Occupants)
                        if(owner!=ignoredHunter&&owner.GetPart<DoorPart>()?.IsClosed==true)doors.Add(owner);
                    int nextCost=distance+1+doors.Count;if(nextCost>Budget)continue;
                    int next=ny*width+nx;if(nextCost>=costs[next])continue;
                    costs[next]=nextCost;previous[next]=node;buckets[nextCost].Enqueue(next);
                }
            }
            return null;
        }
        static object[] Coordinates(List<(int x,int y)> cells)=>cells?.Select(p=>(object)new{x=p.x,y=p.y}).ToArray();
        static string CheckpointDigest(byte[] bytes)
        {
            using var hash=SHA256.Create();return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
        }
        void WriteNativeRecipes(string directory,string stem,int seed,string reportPath,ObstructionSelection choice,string daggerId)
        {
            var c=choice.candidate;var hunter=Zone.GetReadOnlyEntities().Single(e=>e.ID==c.hunter);var h=Zone.GetEntityCell(hunter);
            foreach(string policy in new[]{"direct","throw"})
            {
                var recipe=new{seed,evidenceSource="GeneratedActualObstructionRequiresProspectiveAccessBenefit",kind=c.kind,zone=c.zone,policy,
                    hunterBlueprint=hunter.BlueprintName,choice.checkpointFile,choice.checkpointSha256,
                    checkpointPath=Path.Combine(directory,choice.checkpointFile),checkpointTick=Clock.TickCount,reportPath,
                    playerId=Actor.ID,daggerId,hunterId=c.hunter,stairId=c.stair,approachX=c.ax,approachY=c.ay,
                    hunterX=h.X,hunterY=h.Y,stairX=c.sx,stairY=c.sy,landingX=c.lx,landingY=c.ly,route=Coordinates(c.direct),
                    waits="For throw, wait only if the currently visible selected hunter physically occupies the next step, at most two paid waits.",
                    custodyDecision="At the real stair, actual ascent/abandonment is a separate choice from the instrument's optional recovery branch."};
                string path=Path.Combine(directory,stem+"-"+c.kind+"-"+policy+".recipe.json");
                File.WriteAllText(path,JsonConvert.SerializeObject(recipe,Formatting.Indented));
                TestContext.WriteLine("DL010_R2_NATIVE_RECIPE "+path);
            }
        }
    }
}
