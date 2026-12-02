using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using Newtonsoft.Json;
using NUnit.Framework;
using WorldZone = CavesOfOoo.Core.Zone;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabGeneratedDiversionTests
    {
        const int WorkBudget=32;
        sealed class WorkSite
        {
            public string zone,source,holder,reagent,hunter,bone,dagger,stair;
            public int x,y,bx,by,sx,sy,lx,ly,stock,boneUnits;
        }
        sealed class WorkArm
        {
            public string strategy,stop;
            public int paid,issued,ticks,hp,resourceGain,stockDebit,waits;
            public bool threw,acceptedSelectedClatter,reached,complete,roundtrip;
            public string boneCustody;
            public readonly List<object> steps=new List<object>();
        }
        // Borrow the actual nonvisual aftermath catalogs and reset only this
        // experiment's session counters; restore caller data and UI sinks exactly.
        sealed class WorkAftermathScope:IDisposable
        {
            readonly List<Action> restore=new List<Action>();
            public WorkAftermathScope()
            {
                try
                {
                    Keep(typeof(WorldClock),"_lastBand");Keep(typeof(BeatingGlareSystem),"_exposure");
                    Keep(typeof(MaterialSimSystem),"<LastCandidateCount>k__BackingField");
                    Keep(typeof(MaterialReactionResolver),"_reactions");Keep(typeof(MaterialReactionResolver),"_initialized");
                    Keep(typeof(TileReactionSystem),"_reactions");Keep(typeof(TileReactionSystem),"<IsInitialized>k__BackingField");
                    Keep(typeof(MessageLog),"OnMessage");Keep(typeof(SettlementRuntime),"<ZoneDirtyCallback>k__BackingField");
                    Keep(typeof(ZoneRenderHooks),"<CellDirtyCallback>k__BackingField");Keep(typeof(ZoneRenderHooks),"<FullDirtyCallback>k__BackingField");
                    MessageLog.OnMessage=null;SettlementRuntime.ZoneDirtyCallback=null;ZoneRenderHooks.CellDirtyCallback=null;ZoneRenderHooks.FullDirtyCallback=null;
                    WorldClock.Reset();BeatingGlareSystem.Reset();
                    MaterialReactionResolver.InitializeFromJsonSources(UnityEngine.Resources.LoadAll<UnityEngine.TextAsset>("Content/Data/MaterialReactions").Select(a=>a.text));
                    TileReactionSystem.ResetForTests();TileReactionSystem.EnsureInitialized();
                    Assert.Greater(MaterialReactionResolver.ReactionCount,0);Assert.True(TileReactionSystem.IsInitialized);
                }
                catch{Dispose();throw;}
            }
            void Keep(Type type,string name)
            {
                var field=type.GetField(name,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);Assert.NotNull(field,type.Name+"."+name);
                var value=field.GetValue(null);var list=value as IList;var rows=list?.Cast<object>().ToArray();
                restore.Add(()=>{if(!field.IsInitOnly)field.SetValue(null,value);if(list!=null){list.Clear();foreach(var row in rows)list.Add(row);}});
            }
            public void Dispose(){for(int i=restore.Count-1;i>=0;i--)restore[i]();restore.Clear();}
        }

        [TestCase(66)]
        [TestCase(67)]
        [Explicit("DL-010 prospective generated cold-work comparison; absence of useful advantage stays inconclusive.")]
        public void GeneratedColdWorkRequiresUsefulDiversion(int seed)=>RunGeneratedColdWork(seed,9,4);

        [TestCase(66)]
        [TestCase(67)]
        [Explicit("DL-010 prospective depth12 native-pack extension; retain absent or negative usefulness.")]
        public void GeneratedDeepColdWorkRequiresUsefulDiversion(int seed)=>RunGeneratedColdWork(seed,12,5);

        [TestCase(66)]
        [TestCase(67)]
        [Explicit("DL-010 bounded no-hunter contrast; genuine Bone acquisition precedes assisted carry to a generated cold source.")]
        public void GeneratedQuietColdWorkPrefersDirect(int seed)
        {
            string dir=Path.Combine(Path.GetTempPath(),"coo-dl010-generated-diversion");Directory.CreateDirectory(dir);
            string stem=DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")+"-quiet-cold-work-depth9-seed"+seed;
            var screens=new List<object>();var arms=new List<WorkArm>();WorkSite site=null;CensusBone donor=null;
            int acquisitionX=-1,acquisitionY=-1;var prep=new WorkArm{strategy="actual-acquisition-and-assisted-carry"};bool directPreferred=false;
            try
            {
                using var factions=new OrdinaryFactionScope();using var proofing=new CensusProofingScope();using var content=new HaulingContentScope();using var aftermath=new WorkAftermathScope();
                content.Seed(seed);Factory=content.Factory;CropSystem.Factory=SeedPart.Factory=HarvestablePart.Factory=MaterialReactionResolver.Factory=Factory;
                Assert.True(Zone.RemoveEntity(Actor));Actor=Factory.CreateEntity("Player");
                var build=StartingBuildService.ApplyClassicFallback(Actor,Factory);Assert.True(build.Success,string.Join("; ",build.Errors));
                string dagger=DensityLootTestScope.Gear(Actor).Single(e=>e.BlueprintName=="Dagger").ID;
                Clock=new TurnManager();TurnManager.World=null;var manager=OverworldZoneManager.CreateDetached(Factory,seed,true);
                var origin=WorldMap.FromZoneID(WorldMap.StartingZoneID);
                var addresses=(from y in Enumerable.Range(0,WorldMap.Height) from x in Enumerable.Range(0,WorldMap.Width)
                    let id=WorldMap.ToZoneID(x,y,9) let plan=UndergroundLayoutPlan.Select(seed,id,manager.WorldMap.GetBiome(x,y),manager.WorldMap.GetPOI(x,y),Factory)
                    where plan.IsOrdinaryColumn&&plan.SurfaceBiome==BiomeType.Spread&&ZoneTierPolicy.TierFor(id)==4
                    orderby Math.Abs(x-origin.x)+Math.Abs(y-origin.y),y,x select id).Take(3).ToArray();
                foreach(string id in addresses)manager.GetZone(id);
                var donors=addresses.SelectMany(id=>CensusExistingBones(manager.GetZone(id))).Where(b=>b.availableWithoutCombat).ToArray();
                // Select the first actually generated donor with a currently enabled
                // ordinary acquisition menu; this inspection itself transfers nothing.
                foreach(var candidate in donors)
                {
                    Zone=manager.GetZone(candidate.zone);manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;var at=Zone.GetEntityCell(candidate.owner);
                    var cells=candidate.custody=="ground"?new[]{at}:Directions.Select(d=>Zone.GetCell(at.X+d.x,at.Y+d.y)).ToArray();
                    foreach(var cell in cells)
                    {
                        if(!Safe(Zone,cell))continue;Assert.True(Zone.AddEntity(Actor,cell.X,cell.Y));Observe();
                        bool current=candidate.custody=="ground"?cell==at:CensusMenu(at).Any(a=>!a.IsDisabled&&a.Command=="OpenContainer")&&WorldInteractionSystem.ResolveTarget(at,Actor)==candidate.owner;
                        Assert.True(Zone.RemoveEntity(Actor));if(!current)continue;
                        donor=candidate;acquisitionX=cell.X;acquisitionY=cell.Y;break;
                    }
                    if(donor!=null)break;
                }
                foreach(string id in addresses)
                {
                    Zone=manager.GetZone(id);manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                    string before=CensusWorldSignature();int hunters=Zone.GetReadOnlyEntities().Count(e=>e.HasPart<HuntsBySoundPart>());
                    var selected=site==null&&donor!=null&&hunters==0?SelectQuietWorkSite(dagger,donor.item):null;
                    screens.Add(new{zone=id,soundHunters=hunters,availableBoneDonors=donors.Count(b=>b.zone==id),selected,notSearchedAfterFirst=site!=null});
                    Assert.AreEqual(before,CensusWorldSignature());if(selected!=null)site=selected;
                }
                if(site==null)Assert.Inconclusive("No quiet source, real Bone donor and legal throw in the same fixed three-cave pool.");
                Zone=manager.GetZone(donor.zone);manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;Assert.True(Zone.AddEntity(Actor,acquisitionX,acquisitionY));
                Clock=new TurnManager();var world=new Entity{BlueprintName="World"};world.SetTag("WorldEntity");world.AddPart(new GasSystemPart());world.AddPart(new CropSystemPart());TurnManager.World=world;
                RegisterQuietZone();if(!Clock.IsRegistered(Actor))Clock.AddEntity(Actor);Clock.ProcessUntilPlayerTurn();Observe();
                var witness=new PaidTurnWitness();Actor.AddPart(witness);int prepTick=Clock.TickCount;
                Assert.True(WorkReady(prep,8),"Actual selected acquisition must remain ready; no alternate donor after startup.");
                if(donor.custody=="container")
                {
                    var at=Zone.GetEntityCell(donor.owner);Assert.True(CensusMenu(at).Any(a=>!a.IsDisabled&&a.Command=="OpenContainer"));
                    Assert.True(InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(donor.owner,"OpenContainer"),Actor,Zone).Success);
                }
                var take=donor.custody=="ground"?InventorySystem.ExecuteCommand(new PickupCommand(donor.item),Actor,Zone)
                    :InventorySystem.ExecuteCommand(new TakeFromContainerCommand(donor.owner,donor.item),Actor,Zone);
                Assert.True(take.Success,"Actual Bone acquisition is required, not granted inventory.");WorkPay(prep,witness,site,"acquire-actual-bone");
                Assert.True(Owned(site.bone));Assert.True(Alive());
                var destination=manager.GetZone(site.zone);
                if(Zone!=destination)
                {
                    foreach(var creature in Zone.GetEntitiesWithTag("Creature").Where(e=>e!=Actor))Clock.RemoveEntity(creature);
                    Assert.True(Zone.TryTransferEntityTo(Actor,destination,site.x,site.y));Zone=destination;manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                    CropTime.ReconcileZone(Zone,Clock.TickCount);KitchenBatchPart.ReconcileZone(Zone);RegisterQuietZone();
                }
                else if(ActorCellX()!=site.x||ActorCellY()!=site.y)Assert.True(Zone.MoveEntity(Actor,site.x,site.y));
                Observe();WorkPay(prep,witness,site,"wait-after-assisted-carry");Actor.RemovePart(witness);prep.ticks=Clock.TickCount-prepTick;prep.hp=Actor.GetStatValue("Hitpoints");
                Assert.Zero(Zone.GetReadOnlyEntities().Count(e=>e.HasPart<HuntsBySoundPart>()));
                byte[] bytes=Save(manager);string file=stem+".bin";File.WriteAllBytes(Path.Combine(dir,file),bytes);
                var recipe=new{seed,depth=9,tier=4,phase="quiet-work",site,checkpointFile=file,checkpointSha256=CheckpointDigest(bytes),checkpointTick=Clock.TickCount,
                    checkpointZone=Zone.ZoneID,playerId=Actor.ID,playerX=ActorCellX(),playerY=ActorCellY(),sourceAt=At(Zone,WorkEntity(site.source)),
                    acquisition=new{donor.zone,ownerId=donor.owner.ID,donor.custody,acquisitionX,acquisitionY,prep},
                    assistance="Actual acquisition paid in original generated custody, followed by player-only assisted carry/placement and one paid wait; no journey, narrative arrival or native acquisition claim."};
                File.WriteAllText(Path.Combine(dir,stem+".recipe.json"),JsonConvert.SerializeObject(recipe,Formatting.Indented));
                string initial=WorkState(site,null);
                foreach(string strategy in new[]{"direct-work","unnecessary-throw-work"})
                {manager=Restore(bytes);WorldClock.Reset();BeatingGlareSystem.Reset();Assert.AreEqual(initial,WorkState(site,null));arms.Add(ReplayWork(manager,site,strategy));}
                var direct=arms[0];var thrown=arms[1];directPreferred=direct.complete&&thrown.threw&&arms.All(a=>a.paid<=WorkBudget)
                    &&(!thrown.complete||direct.hp>=thrown.hp&&direct.paid<thrown.paid);
                if(!directPreferred)Assert.Inconclusive("Bounded quiet contrast did not establish direct work as preferable; retain both outcomes.");
                void RegisterQuietZone()
                {
                    foreach(var creature in Zone.GetEntitiesWithTag("Creature"))
                    {Clock.AddEntity(creature);var brain=creature.GetPart<BrainPart>();if(brain==null)continue;brain.CurrentZone=Zone;brain.Rng=new Random();var at=Zone.GetEntityCell(creature);brain.StartingCellX=at.X;brain.StartingCellY=at.Y;}
                }
            }
            finally
            {
                string path=Path.Combine(dir,stem+".json");File.WriteAllText(path,JsonConvert.SerializeObject(new{seed,depth=9,tier=4,
                    method="Fixed first three ordinary Spread caves, first actual accessible Bone donor and first no-sound-hunter cold-work site. Full-map/custody knowledge and player-only carry placement are assisted; pickup/container withdrawal is real and paid. No hearing overrides. Same actual finite source, original dagger, stock/output conservation,32paid arm budget and production nonvisual aftermath as deep work. Two post-acquisition saved-byte arms compare direct gathering+stair-cell arrival against unnecessary legal throw+same objective; AI RNG resets on load. Native ascent and uncoached discovery are not established here.",
                    site,screens,prep,arms,directPreferred},Formatting.Indented));TestContext.WriteLine("DL010_R2_QUIET_WORK_REPORT "+path);
            }
        }

        WorkSite SelectQuietWorkSite(string dagger,Entity bone)
        {
            var rime=typeof(ScraperPart).GetMethod("RimeElement",BindingFlags.Static|BindingFlags.NonPublic);
            var owners=Zone.GetReadOnlyEntities().OrderBy(e=>Zone.GetEntityCell(e).Y).ThenBy(e=>Zone.GetEntityCell(e).X).ThenBy(e=>e.ID,StringComparer.Ordinal).ToArray();
            foreach(var source in owners)
            {
                var element=(ProofingElement)rime.Invoke(null,new object[]{source});if(element==null)continue;var at=Zone.GetEntityCell(source);
                var holder=ProofingSources.StockHolder(Zone,source,element);int stock=holder.GetPart<SourceStockPart>()?.AvailableAt(Clock.TickCount)??SourceStockPart.CapacityFor(Zone,holder);if(stock<=0)continue;
                foreach(var d in Directions)
                {
                    var work=Zone.GetCell(at.X+d.x,at.Y+d.y);if(!Safe(Zone,work))continue;Assert.True(Zone.AddEntity(Actor,work.X,work.Y));Observe();
                    try
                    {
                        if(WorkRow(source.ID,dagger)==null)continue;
                        var stair=owners.Where(e=>e.HasPart<StairsUpPart>()).Select(e=>new{entity=e,path=WorkPath(Zone.GetEntityCell(e).X,Zone.GetEntityCell(e).Y)})
                            .Where(p=>p.path!=null&&p.path.Count<=24).OrderBy(p=>p.path.Count).ThenBy(p=>Zone.GetEntityCell(p.entity).Y).ThenBy(p=>Zone.GetEntityCell(p.entity).X).FirstOrDefault();
                        if(stair==null)continue;
                        for(int radius=2;radius<=4;radius++)foreach(var offset in Directions)
                        {
                            var landing=Zone.GetCell(work.X+offset.x*radius,work.Y+offset.y*radius);if(!Safe(Zone,landing)||!landing.IsVisible)continue;
                            var trace=ThrowTrajectory.Trace(Zone,Actor,bone,ThrowIntent.Ground(landing.X,landing.Y),HandlingService.GetThrowRange(Actor,bone),true);
                            if(trace.RestCell!=landing||trace.HitEntity!=null||trace.BlockedBySolid||trace.Uncertain||trace.AmbiguousContact)continue;var s=Zone.GetEntityCell(stair.entity);
                            return new WorkSite{zone=Zone.ZoneID,source=source.ID,holder=holder.ID,reagent=element.Collects,bone=bone.ID,dagger=dagger,stair=stair.entity.ID,
                                x=work.X,y=work.Y,bx=work.X,by=work.Y,sx=s.X,sy=s.Y,lx=landing.X,ly=landing.Y,stock=stock,boneUnits=bone.GetPart<StackerPart>()?.StackCount??1};
                        }
                    }
                    finally{Assert.True(Zone.RemoveEntity(Actor));}
                }
            }
            return null;
        }

        void RunGeneratedColdWork(int seed,int depth,int tier)
        {
            string dir=Path.Combine(Path.GetTempPath(),"coo-dl010-generated-diversion");Directory.CreateDirectory(dir);
            string stem=DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")+"-cold-work-depth"+depth+"-seed"+seed;
            var screens=new List<object>();var comparisons=new List<object>();bool productionBenefit=false,experimentalBenefit=false;
            WorkSite site=null;
            var channels=(Dictionary<string,bool>)typeof(Diag).GetField("_channels",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            var detailed=(HashSet<string>)typeof(Diag).GetField("_explicitDetailedChannels",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
            bool hadWorldgen=channels.TryGetValue("worldgen",out bool oldWorldgen),oldDetailed=detailed.Contains("worldgen");
            try
            {
                Diag.SetChannel("worldgen",true);
                using var factions=new OrdinaryFactionScope();using var proofing=new CensusProofingScope();using var content=new HaulingContentScope();using var aftermath=new WorkAftermathScope();
                content.Seed(seed);Factory=content.Factory;
                CropSystem.Factory=SeedPart.Factory=HarvestablePart.Factory=MaterialReactionResolver.Factory=Factory;
                Assert.True(Zone.RemoveEntity(Actor));Actor=Factory.CreateEntity("Player");
                var build=StartingBuildService.ApplyClassicFallback(Actor,Factory);Assert.True(build.Success,string.Join("; ",build.Errors));
                string dagger=DensityLootTestScope.Gear(Actor).Single(e=>e.BlueprintName=="Dagger").ID;
                Clock=new TurnManager();TurnManager.World=null;
                var manager=OverworldZoneManager.CreateDetached(Factory,seed,true);
                var origin=WorldMap.FromZoneID(WorldMap.StartingZoneID);
                var addresses=(from y in Enumerable.Range(0,WorldMap.Height) from x in Enumerable.Range(0,WorldMap.Width)
                    let id=WorldMap.ToZoneID(x,y,depth)
                    let plan=UndergroundLayoutPlan.Select(seed,id,manager.WorldMap.GetBiome(x,y),manager.WorldMap.GetPOI(x,y),Factory)
                    where plan.IsOrdinaryColumn&&plan.SurfaceBiome==BiomeType.Spread&&ZoneTierPolicy.TierFor(id)==tier
                    orderby Math.Abs(x-origin.x)+Math.Abs(y-origin.y),y,x select id).Take(3).ToArray();
                foreach(string id in addresses)
                {
                    var priorTraces=Diag.Snapshot(Diag.BufferCapacity).Select(e=>e.TraceId).ToHashSet();
                    Zone=manager.GetZone(id);
                    var generation=Diag.Snapshot(Diag.BufferCapacity).Where(e=>!priorTraces.Contains(e.TraceId)&&e.Category=="worldgen"
                        &&(e.Kind=="ColdFeedingSiteSkipped"||e.Kind=="ColdFeedingSitePlaced"||e.Kind=="ColdFeedingGalleryPlaced"))
                        .Select(e=>new{e.TraceId,e.Kind,payload=JsonConvert.DeserializeObject(e.PayloadJson)}).ToArray();
                    manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                    string before=CensusWorldSignature();var rejected=new Dictionary<string,int>();object census=null;
                    var selected=site==null?SelectWorkSite(dagger,rejected,out census):null;
                    screens.Add(new{zone=id,generation,residents=Roster(Zone),census,rejected,selected,notSearchedAfterFirst=site!=null});
                    Assert.AreEqual(before,CensusWorldSignature(),"Read-only selection changes no generated owner or source.");
                    if(selected!=null)site=selected;
                }
                if(site==null)Assert.Inconclusive("No observable resource/Bone/far-landing opportunity in the three reserved caves.");
                Zone=manager.GetZone(site.zone);manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                Assert.True(Zone.AddEntity(Actor,site.bx,site.by),"Only the approach is assisted; acquisition is paid and real.");
                Clock=new TurnManager();var world=new Entity{BlueprintName="World"};world.SetTag("WorldEntity");
                world.AddPart(new GasSystemPart());world.AddPart(new CropSystemPart());TurnManager.World=world;
                foreach(var creature in Zone.GetEntitiesWithTag("Creature"))
                {
                    Clock.AddEntity(creature);var brain=creature.GetPart<BrainPart>();if(brain==null)continue;
                    var at=Zone.GetEntityCell(creature);brain.CurrentZone=Zone;brain.Rng=new Random();brain.StartingCellX=at.X;brain.StartingCellY=at.Y;
                }
                if(!Clock.IsRegistered(Actor))Clock.AddEntity(Actor);Clock.ProcessUntilPlayerTurn();Observe();
                byte[] acquisition=Save(manager);WriteCheckpoint("acquisition",acquisition);
                foreach(string hearingPolicy in new[]{"production","fixed10-experiment","listener-interval-experiment"})
                {
                    manager=Restore(acquisition);WorldClock.Reset();BeatingGlareSystem.Reset();var overrides=new List<object>();
                    foreach(var hunter in Zone.GetReadOnlyEntities().Where(e=>e.HasPart<HuntsBySoundPart>()))
                    {
                        var hearing=hunter.GetPart<HuntsBySoundPart>();int original=hearing.Window;
                        if(hearingPolicy=="fixed10-experiment")hearing.Window=10;
                        if(hearingPolicy=="listener-interval-experiment")hearing.Window=(int)Math.Ceiling(1000d/Math.Max(1,Clock.GetSpeed(hunter)));
                        overrides.Add(new{hunter.ID,speed=Clock.GetSpeed(hunter),original,window=hearing.Window});
                    }
                    // Each hearing policy owns its actual acquisition pressure;
                    // no target, sound stamp, goal, health or scheduler phase is reset.
                    var prep=new WorkArm{strategy="acquire-at-staging-cell"};var prepWitness=new PaidTurnWitness();Actor.AddPart(prepWitness);
                    int prepTick=Clock.TickCount;var bone=WorkEntity(site.bone);
                    if(!WorkReady(prep,8)||bone==null||Zone.GetEntityCell(bone)!=Zone.GetEntityCell(Actor))prep.stop="initial-acquisition-unavailable";
                    else
                    {
                        var pickup=InventorySystem.ExecuteCommand(new PickupCommand(bone),Actor,Zone);
                        if(pickup.Success||pickup.ActionCommitted)WorkPay(prep,prepWitness,site,"pickup");
                        else prep.stop="pickup-refused: "+pickup.ErrorMessage;
                    }
                    Actor.RemovePart(prepWitness);prep.ticks=Clock.TickCount-prepTick;prep.hp=Actor.GetStatValue("Hitpoints");
                    var arms=new List<WorkArm>();bool benefit=false;
                    if(prep.stop==null&&WorkReady(prep,8)&&ActorCellX()==site.bx&&ActorCellY()==site.by&&Owned(site.bone))
                    {
                        byte[] checkpoint=Save(manager);WriteCheckpoint(hearingPolicy,checkpoint);
                        string initial=WorkState(site,null);foreach(string strategy in new[]{"direct-work","wait-six-work","throw-wait-clear-work"})
                        {
                            manager=Restore(checkpoint);WorldClock.Reset();BeatingGlareSystem.Reset();Assert.AreEqual(initial,WorkState(site,null));
                            arms.Add(ReplayWork(manager,site,strategy));
                        }
                        var diversion=arms.Single(a=>a.threw||a.strategy=="throw-wait-clear-work");
                        var alternatives=arms.Where(a=>a!=diversion).ToArray();
                        var best=alternatives.Where(a=>a.complete).OrderByDescending(a=>a.hp).ThenBy(a=>a.paid).FirstOrDefault();
                        benefit=arms.All(a=>a.paid<=WorkBudget)&&diversion.complete&&diversion.threw&&diversion.acceptedSelectedClatter
                            &&(best==null||diversion.hp>=best.hp+10&&diversion.paid<=best.paid+8);
                        if(hearingPolicy=="production")productionBenefit|=benefit;else experimentalBenefit|=benefit;
                    }
                    else prep.stop??="staging-cell-not-ready-with-original-bone";
                    comparisons.Add(new{hearingPolicy,overrides,prep,arms,observedBenefit=benefit});
                }
                if(!productionBenefit)Assert.Inconclusive("Comparison retained: production diversion did not meet the preregistered useful-work objective.");
            }
            finally
            {
                if(hadWorldgen)channels["worldgen"]=oldWorldgen;else channels.Remove("worldgen");
                if(oldDetailed)detailed.Add("worldgen");else detailed.Remove("worldgen");
                var report=new{seed,depth,tier,method="First observable generated opportunity in fixed nearest three ordinary Spread depth"+depth+"/tier"+tier+" caves. Classic starter; assisted placement on an actual loose Bone outside the selected hunter's hearing radius; legal paid pickup under each hearing policy. " +
                    "One normal startup checkpoint precedes all policies; initial automatic NPC actions occur under production hearing. No source, stock, NPC, goal, health or noise edits. No fallback after a selected site's startup/preparation fails. " +
                    "Each paid command mirrors native nonvisual aftermath after scheduling: crop and kitchen reconciliation, material entities, tile reactions/decay, clock notification and glare, using the shipped material/tile catalogs. Presentation, narrative bootstrap and autosave flushing are absent. " +
                    "Each strategy starts from the same policy-specific post-acquisition bytes, but Brain.Rng resets on production load: this is not a matched-random-futures causal experiment. " +
                    "Harvest the full initially available finite deposit using exact live C-menu dagger rows, then reach the nearest originally selected actual up-stair alive within32 paid actions. Preparation is reported separately. " +
                    "Throw spends one actual Bone while the selected hunter is currently visible BEFORE noisy walking, then immediately begins the approach. A shared maximum8 waits covers clearance of only the next planned approach cell and each noisy work action. That cell must be outside the currently visible hunter's current hearing radius; no future position or whole-route clearance is predicted. Hidden hunters never count as observed clearance. " +
                    "Static landing selection prospectively maximizes legal separation from the work cell, then keeps hunter-distance/Y/X order and actual range/visibility/trajectory/eight-step path checks. No fallback follows a timed outcome. " +
                    "All pathfinding uses assisted knowledge of the complete generated terrain and current body occupancy, including unexplored cells; it is not an uncoached or player-knowledge navigation result. " +
                    "Success retains all harvested units and original dagger at the stair; actual ascent and native input remain separate verification. Useful diversion additionally requires the selected hunter to accept that exact landing/tick immediately before scheduler payment; an ignored throw never establishes benefit. It either succeeds while both alternatives fail, or saves10HP for at most8 extra actions against the highest-HP successful alternative.",
                    site,screens,comparisons,productionBenefit,experimentalBenefit};
                string path=Path.Combine(dir,stem+".json");File.WriteAllText(path,JsonConvert.SerializeObject(report,Formatting.Indented));
                TestContext.WriteLine("DL010_R2_COLD_WORK_REPORT "+path);
            }
            void WriteCheckpoint(string phase,byte[] bytes)
            {
                string file=stem+"-"+phase+".bin";File.WriteAllBytes(Path.Combine(dir,file),bytes);
                var recipe=new{seed,depth,tier,phase,site,checkpointFile=file,checkpointSha256=CheckpointDigest(bytes),checkpointTick=Clock.TickCount,
                    checkpointZone=Zone.ZoneID,playerId=Actor.ID,playerX=ActorCellX(),playerY=ActorCellY(),
                    sourceAt=At(Zone,WorkEntity(site.source)),sourceVisible=Zone.GetEntityCell(WorkEntity(site.source))?.IsVisible,
                    hunter=WorkHunter(site),boneQuantity=PhysicalOwners(site.bone).Sum(e=>e.GetPart<StackerPart>()?.StackCount??1),boneCustody=Custody(site.bone),
                    purpose=phase=="acquisition"?"Native Continue before actual ground pickup; normal scheduler is ready.":"Policy-specific actual pickup completed at staging cell; strategies share these saved bytes before their noisy approach.",
                    assistance="Approach-only placement, generated contents unchanged; no fresh-character journey or uncoached discovery claim."};
                string path=Path.Combine(dir,stem+"-"+phase+".recipe.json");File.WriteAllText(path,JsonConvert.SerializeObject(recipe,Formatting.Indented));
                TestContext.WriteLine("DL010_R2_COLD_WORK_RECIPE "+path);
            }
        }

        WorkSite SelectWorkSite(string dagger,Dictionary<string,int> rejected,out object census)
        {
            var rime=typeof(ScraperPart).GetMethod("RimeElement",BindingFlags.Static|BindingFlags.NonPublic);
            var owners=Zone.GetReadOnlyEntities().OrderBy(e=>Zone.GetEntityCell(e).Y).ThenBy(e=>Zone.GetEntityCell(e).X).ThenBy(e=>e.ID,StringComparer.Ordinal).ToArray();
            var bones=owners.Where(e=>e.BlueprintName=="Bone"&&ClatteringPart.CanSoundOnLanding(e)).ToArray();
            int coldSources=owners.Count(e=>rime.Invoke(null,new object[]{e})!=null),eligibleHunters=owners.Count(EligibleHunter);
            census=new{coldSourceCells=coldSources,eligibleHunters,looseClatterBones=bones.Length};
            if(coldSources==0)Reject("no-valid-cold-source");
            if(eligibleHunters==0)Reject("no-eligible-sound-hunter");
            if(bones.Length==0)Reject("no-actual-loose-clatter-bone");
            if(coldSources==0||eligibleHunters==0||bones.Length==0)return null;
            foreach(var source in owners)
            {
                var element=(ProofingElement)rime.Invoke(null,new object[]{source});if(element==null)continue;
                var holder=ProofingSources.StockHolder(Zone,source,element);int stock=holder.GetPart<SourceStockPart>()?.AvailableAt(Clock.TickCount)??SourceStockPart.CapacityFor(Zone,holder);
                if(stock<=0){Reject("spent-source");continue;}var sourceCell=Zone.GetEntityCell(source);
                foreach(var d in Directions)
                {
                    int x=sourceCell.X+d.x,y=sourceCell.Y+d.y;if(!Safe(Zone,Zone.GetCell(x,y))){Reject("unsafe-work-cell");continue;}
                    Assert.True(Zone.AddEntity(Actor,x,y));Observe();
                    try
                    {
                        if(WorkRow(source.ID,dagger)==null){Reject("no-exact-enabled-dagger-row");continue;}
                        var stair=owners.Where(e=>e.HasPart<StairsUpPart>()).Select(e=>new{entity=e,path=WorkPath(Zone.GetEntityCell(e).X,Zone.GetEntityCell(e).Y)})
                            .Where(p=>p.path!=null&&p.path.Count<=24).OrderBy(p=>p.path.Count).ThenBy(p=>Zone.GetEntityCell(p.entity).Y).ThenBy(p=>Zone.GetEntityCell(p.entity).X).FirstOrDefault();
                        if(stair==null){Reject("no-upstair-within-twenty-four-moves");continue;}
                        foreach(var hunter in owners.Where(EligibleHunter))
                        {
                            if(!CombatIntentReadout.IsVisibleActor(hunter,Zone)||SpatialQuery.DistanceToCell(Zone,hunter,x,y)>hunter.GetPart<BrainPart>().SightRadius)
                            {Reject("hunter-not-observable-in-work-range");continue;}
                            foreach(var bone in bones)
                            {
                                var b=Zone.GetEntityCell(bone);if(!Safe(Zone,b)||!b.IsVisible){Reject("bone-not-readable-on-safe-ground");continue;}
                                var path=WorkPath(b.X,b.Y);if(path==null||path.Count>6){Reject("bone-more-than-six-approach-moves");continue;}
                                if(SpatialQuery.DistanceToCell(Zone,hunter,b.X,b.Y)<=hunter.GetPart<BrainPart>().SightRadius)
                                {Reject("bone-staging-inside-hunter-hearing");continue;}
                                CensusLanding landing;
                                Assert.True(Zone.RemoveEntity(Actor));Assert.True(Zone.AddEntity(Actor,b.X,b.Y));Observe();
                                try{landing=WorkLanding(hunter,bone,x,y);}
                                finally{Assert.True(Zone.RemoveEntity(Actor));Assert.True(Zone.AddEntity(Actor,x,y));Observe();}
                                if(landing==null){Reject("no-visible-safe-far-throw-from-bone-staging");continue;}var s=Zone.GetEntityCell(stair.entity);
                                return new WorkSite{zone=Zone.ZoneID,source=source.ID,holder=holder.ID,reagent=element.Collects,hunter=hunter.ID,bone=bone.ID,dagger=dagger,
                                    stair=stair.entity.ID,x=x,y=y,bx=b.X,by=b.Y,sx=s.X,sy=s.Y,lx=landing.x,ly=landing.y,stock=stock,boneUnits=bone.GetPart<StackerPart>()?.StackCount??1};
                            }
                        }
                    }
                    finally{Assert.True(Zone.RemoveEntity(Actor));}
                }
            }
            return null;
            void Reject(string why){rejected.TryGetValue(why,out int count);rejected[why]=count+1;}
        }

        CensusLanding WorkLanding(Entity hunter,Entity bone,int workX,int workY)
        {
            if(!CombatIntentReadout.IsVisibleActor(hunter,Zone)||!HandlingService.CanThrow(Actor,bone,out _))return null;
            var h=Zone.GetEntityCell(hunter);int hearing=hunter.GetPart<BrainPart>().SightRadius,range=HandlingService.GetThrowRange(Actor,bone);
            // Maximum source separation first; triangle inequality bounds all legal landings.
            for(int margin=range+Distance(ActorCellX(),ActorCellY(),workX,workY)-hearing;margin>=1;margin--)
            for(int radius=1;radius<=HuntsBySoundPart.InvestigationActions;radius++)
            for(int y=h.Y-radius;y<=h.Y+radius;y++)for(int x=h.X-radius;x<=h.X+radius;x++)
            {
                if(Distance(x,y,h.X,h.Y)!=radius||radius>hearing||Distance(x,y,workX,workY)<hearing+margin
                    ||Distance(x,y,ActorCellX(),ActorCellY())>range)continue;
                var cell=Zone.GetCell(x,y);if(!Safe(Zone,cell)||!cell.IsVisible)continue;
                var trace=ThrowTrajectory.Trace(Zone,Actor,bone,ThrowIntent.Ground(x,y),range,true);
                if(trace.RestCell!=cell||trace.HitEntity!=null||trace.BlockedBySolid||trace.AmbiguousContact||trace.Uncertain)continue;
                var path=FindPath.Search(Zone,h.X,h.Y,x,y,ignoreCreatures:false,actor:hunter);
                if(!path.Usable||path.Steps.Count>HuntsBySoundPart.InvestigationActions)continue;
                return new CensusLanding{x=x,y=y,hunterDistance=radius,workDistance=Distance(x,y,workX,workY),hearingRadius=hearing,throwRange=range,investigationSteps=path.Steps.Count};
            }
            return null;
        }

        WorkArm ReplayWork(OverworldZoneManager manager,WorkSite site,string strategy)
        {
            var arm=new WorkArm{strategy=strategy};var witness=new PaidTurnWitness();Actor.AddPart(witness);int start=Clock.TickCount;
            int initialResource=WorkUnits(site.reagent),initialStock=WorkStock(site);string thrownId=null;
            if(strategy=="wait-six-work")for(int n=0;n<6&&WorkReady(arm,WorkBudget);n++)WorkPay(arm,witness,site,"wait-before-work");
            bool diversion=strategy=="throw-wait-clear-work";
            if((diversion||strategy=="unnecessary-throw-work")&&WorkReady(arm,WorkBudget))
            {
                var bone=DensityLootTestScope.Gear(Actor).SingleOrDefault(e=>e.ID==site.bone);var landing=Zone.GetCell(site.lx,site.ly);
                var trace=bone==null?null:ThrowTrajectory.Trace(Zone,Actor,bone,ThrowIntent.Ground(site.lx,site.ly),HandlingService.GetThrowRange(Actor,bone),true);
                var hunter=WorkEntity(site.hunter);
                if(diversion&&(hunter==null||!CombatIntentReadout.IsVisibleActor(hunter,Zone)))arm.stop="selected-hunter-no-longer-visible-before-throw";
                else if(trace==null||!landing.IsVisible||trace.RestCell!=landing||trace.HitEntity!=null||trace.BlockedBySolid||trace.Uncertain||trace.AmbiguousContact)arm.stop="landing-no-longer-clear";
                else
                {
                    var previous=Zone.GetReadOnlyEntities().Select(e=>e.ID).ToHashSet();
                    var result=InventorySystem.ExecuteCommand(new ThrowItemCommand(bone,ThrowIntent.Ground(site.lx,site.ly)),Actor,Zone);
                    arm.threw=result.ActionCommitted;
                    if(result.ActionCommitted)
                    {
                        arm.acceptedSelectedClatter=WorkAcceptedClatter(hunter,site);
                        var listeners=Zone.GetReadOnlyEntities().Where(e=>e.HasPart<HuntsBySoundPart>()).Select(e=>new{e.ID,e.BlueprintName,
                            at=At(Zone,e),accepted=WorkAcceptedClatter(e,site)}).ToArray();
                        arm.steps.Add(new{action="clatter-before-scheduler",tick=Clock.TickCount,arm.acceptedSelectedClatter,hunter=WorkHunter(site),listeners});
                        thrownId=Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.BlueprintName=="Bone"&&!previous.Contains(e.ID))?.ID;
                        WorkPay(arm,witness,site,"throw-bone");
                    }
                    if(!result.Success)arm.stop="throw-refused: "+result.ErrorMessage;
                }
            }
            if(arm.stop==null)WorkWalk(site.x,site.y,arm,witness,site,WorkBudget,diversion&&arm.threw);
            while(arm.stop==null&&WorkReady(arm,WorkBudget)&&WorkUnits(site.reagent)-initialResource<site.stock)
            {
                if(ActorCellX()!=site.x||ActorCellY()!=site.y){arm.stop="displaced-from-chosen-work-cell";break;}
                if(diversion&&arm.threw&&!WorkQuietCell(site,site.x,site.y))
                {
                    if(arm.waits>=8){arm.stop="shared-clearance-wait-budget-at-work";break;}
                    arm.waits++;WorkPay(arm,witness,site,"wait-before-noisy-work");continue;
                }
                var row=WorkRow(site.source,site.dagger);if(row==null){arm.stop="exact-work-row-unavailable";break;}
                int beforeStock=WorkStock(site),beforeUnits=WorkUnits(site.reagent);
                var result=InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(row.Via,row.Command),Actor,Zone);
                if(result.Success)
                {
                    Assert.AreEqual(beforeStock-1,WorkStock(site),"One successful work debit from the original shared deposit.");
                    Assert.AreEqual(beforeUnits+1,WorkUnits(site.reagent),"One successful work output; no free reagent.");
                }
                if(result.Success||result.ActionCommitted)WorkPay(arm,witness,site,"shave-rime");
                if(!result.Success)arm.stop="work-refused: "+result.ErrorMessage;
            }
            if(arm.stop==null&&WorkUnits(site.reagent)-initialResource==site.stock)WorkWalk(site.sx,site.sy,arm,witness,site,WorkBudget);
            arm.reached=Alive()&&ActorCellX()==site.sx&&ActorCellY()==site.sy&&WorkEntity(site.stair)?.HasPart<StairsUpPart>()==true;
            arm.hp=Actor.GetStatValue("Hitpoints");arm.ticks=Clock.TickCount-start;arm.resourceGain=WorkUnits(site.reagent)-initialResource;
            arm.stockDebit=initialStock-WorkStock(site);arm.boneCustody=Custody(site.bone)+(thrownId==null?"":"; split="+Custody(thrownId));
            arm.complete=arm.reached&&arm.resourceGain==site.stock&&arm.stockDebit==site.stock&&Owned(site.dagger)&&arm.paid<=WorkBudget;
            arm.stop??=arm.complete?"full-deposit-at-upstair-alive":!Alive()?"dead":arm.paid>=WorkBudget?"paid-action-budget":"incomplete";
            Assert.True(Actor.RemovePart(witness));
            Assert.AreEqual(1,PhysicalOwners(site.dagger).Count(),"Original dagger has exactly one physical owner.");
            var boneOwners=PhysicalOwners(site.bone).Concat(thrownId==null?Enumerable.Empty<Entity>():PhysicalOwners(thrownId)).Distinct().ToArray();
            Assert.AreEqual(site.boneUnits,boneOwners.Sum(e=>e.GetPart<StackerPart>()?.StackCount??1),"Acquired Bone units remain conserved, including a split ground unit.");
            string state=WorkState(site,thrownId);Restore(Save(manager));WorldClock.Reset();BeatingGlareSystem.Reset();Assert.AreEqual(state,WorkState(site,thrownId));arm.roundtrip=true;
            return arm;
        }

        Entity WorkEntity(string id)=>Zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==id);
        bool WorkAcceptedClatter(Entity hunter,WorkSite site)
        {
            var heard=hunter?.GetPart<HuntsBySoundPart>();return heard!=null&&heard.SoundZoneID==Zone.ZoneID&&heard.SoundX==site.lx&&heard.SoundY==site.ly
                &&heard.SoundTick==Clock.TickCount&&heard.InvestigationRemaining>0;
        }
        int WorkUnits(string blueprint)=>DensityLootTestScope.Gear(Actor).Where(e=>e.BlueprintName==blueprint).Sum(e=>e.GetPart<StackerPart>()?.StackCount??1);
        int WorkStock(WorkSite site)=>WorkEntity(site.holder)?.GetPart<SourceStockPart>()?.AvailableAt(Clock.TickCount)??site.stock;
        InventoryAction WorkRow(string sourceId,string daggerId)
        {
            var source=WorkEntity(sourceId);var cell=source==null?null:Zone.GetEntityCell(source);if(cell==null)return null;
            string prefix="ShaveRime|"+Uri.EscapeDataString(sourceId)+"|";
            return CensusMenu(cell).FirstOrDefault(a=>a.Name=="ShaveRime"&&!a.IsDisabled&&a.Via?.ID==daggerId&&a.Command.StartsWith(prefix,StringComparison.Ordinal));
        }
        bool WorkReady(WorkArm arm,int budget)=>arm.paid<budget&&Alive()&&Clock.WaitingForInput&&Clock.CurrentActor==Actor&&Actor.GetPart<StatusEffectsPart>()?.IsActionBlocked()!=true;
        void WorkPay(WorkArm arm,PaidTurnWitness witness,WorkSite site,string action)
        {
            arm.issued++;Clock.EndTurn(Actor,Zone);Clock.ProcessUntilPlayerTurn();
            // Same production calls/order as InputHandler.EndTurnAndProcessChecked;
            // one aftermath pass per issued player command, not per NPC action.
            CropTime.ReconcileZone(Zone,Clock.TickCount);KitchenBatchPart.ReconcileZone(Zone);
            MaterialSimSystem.TickMaterialEntities(Zone);ZoneTileStateSystem.OnPlayerTurnEnd(Zone);
            WorldClock.NotifyPlayerTurnEnd(Clock.TickCount);BeatingGlareSystem.OnPlayerTurnEnd(Actor,Zone,Clock.TickCount);
            Observe();arm.paid=witness.Count;
            arm.steps.Add(new{action,arm.paid,tick=Clock.TickCount,hp=Actor.GetStatValue("Hitpoints"),player=At(Zone,Actor),
                resource=WorkUnits(site.reagent),stock=WorkStock(site),hunter=WorkHunter(site),bone=Custody(site.bone)});
        }
        List<(int x,int y)> WorkPath(int x,int y)
        {
            var path=FindPath.Search(Zone,ActorCellX(),ActorCellY(),x,y,ignoreCreatures:false,actor:Actor);if(!path.Usable)return null;
            int ax=ActorCellX(),ay=ActorCellY();var cells=new List<(int x,int y)>();foreach(var d in path.Steps){ax+=d.dx;ay+=d.dy;cells.Add((ax,ay));}return cells;
        }
        bool WorkQuietCell(WorkSite site,int x,int y)
        {
            var hunter=WorkEntity(site.hunter);return hunter!=null&&CombatIntentReadout.IsVisibleActor(hunter,Zone)
                &&SpatialQuery.DistanceToCell(Zone,hunter,x,y)>hunter.GetPart<BrainPart>().SightRadius;
        }
        void WorkWalk(int x,int y,WorkArm arm,PaidTurnWitness witness,WorkSite site,int budget,bool requireQuietApproach=false)
        {
            while(WorkReady(arm,budget)&&(ActorCellX()!=x||ActorCellY()!=y))
            {
                var path=WorkPath(x,y);if(path==null||path.Count==0){arm.stop="no-current-body-aware-route";return;}
                var next=path[0];
                if(requireQuietApproach&&!WorkQuietCell(site,next.x,next.y))
                {
                    if(arm.waits>=8){arm.stop="shared-clearance-wait-budget-on-approach";return;}
                    arm.waits++;WorkPay(arm,witness,site,"wait-for-visible-next-step-clearance");continue;
                }
                var move=MovementSystem.TryMoveDetailed(Actor,Zone,next.x-ActorCellX(),next.y-ActorCellY());
                if(!move.Moved&&!move.ActionPerformed){arm.stop="movement-blocked: "+move.BlockedBy?.BlueprintName;return;}
                WorkPay(arm,witness,site,"move");
            }
        }
        object WorkHunter(WorkSite site)
        {
            var h=WorkEntity(site.hunter);var brain=h?.GetPart<BrainPart>();var sound=h?.GetPart<HuntsBySoundPart>();
            return new{at=At(Zone,h),visible=h!=null&&CombatIntentReadout.IsVisibleActor(h,Zone),target=brain?.Target?.ID,goal=brain?.PeekGoal()?.GetType().Name,
                sound=sound==null?null:new{sound.SoundX,sound.SoundY,sound.SoundTick,sound.InvestigationRemaining}};
        }
        string WorkState(WorkSite site,string split)=>JsonConvert.SerializeObject(new{zone=Zone.ZoneID,tick=Clock.TickCount,player=At(Zone,Actor),hp=Actor.GetStatValue("Hitpoints"),
            resource=WorkUnits(site.reagent),stock=WorkStock(site),dagger=Custody(site.dagger),bone=Custody(site.bone),split=split==null?null:Custody(split),hunter=WorkHunter(site),residents=Roster(Zone)});
    }
}
