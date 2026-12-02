using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using NUnit.Framework;
using WorldZone = CavesOfOoo.Core.Zone;

namespace CavesOfOoo.Tests
{
    public sealed partial class DesignLabGeneratedDiversionTests
    {
        sealed class ResourceCensusReport
        {
            public int seed;
            public string method="Read-only starter-blade shave/skim resource census in the same three nearest ordinary Spread depth12 caves per reserved seed64/65. " +
                "Ordinary faction/proofing content and Classic starter dagger; no supplied source, stock, bone, tray, creature or custom RNG seed. " +
                "No paid actions, scheduler advance, harvest, loot opening, pickup, work, stock attachment/reconciliation or resource debit. " +
                "Source classification invokes the actual ScraperPart rime/pool predicates. Connected source cells share one StockHolder budget. " +
                "At most eight distinct safe assisted work approaches per deposit; hazardous but potentially lawful positions are outside this census. Normal FOV and actual expanded C menu rows identify the exact blade/source. " +
                "Existing container contents are privileged census knowledge, not player discovery. Bone props are future harvest opportunities, not already acquired Bone units. " +
                "Only an actual generated Bone instance with an unlocked clean ground/container acquisition path is used to forecast throw range/trajectory. " +
                "Far landing scan covers all cells at hunter Chebyshev distances5..10, within actual Bone range/hearing, visible from work approach, " +
                "farther from the work approach than the listener hearing radius, with an actual occupied-body investigation path of at most8 steps. " +
                "The first qualifying candidate in fixed deposit/approach/hunter/bone/radius/y/x order is retained before any outcome; later landing searches stop. " +
                "This forecasts a future one-reagent or existing finite-batch comparison against direct work/wait/actually installed quiet tray. It establishes no diversion benefit or completed acquisition.";
            public readonly List<object> zones=new List<object>();
            public int sourceCells,sourceDeposits,enabledDaggerApproaches,hunterOverlapApproaches;
            public object firstCandidate;
            public bool crossZoneCarryHypothesis;
            public object carriedBoneOpportunity;
            public readonly List<object> carriedBoneProbes=new List<object>();
        }
        sealed class CensusSource
        {
            public Entity source,holder;
            public ProofingElement kind;
            public string work;
        }
        sealed class CensusBone
        {
            public Entity item,owner;
            public string custody,zone;
            public bool availableWithoutCombat;
        }
        sealed class CensusLanding
        {
            public int x,y,hunterDistance,workDistance,hearingRadius,throwRange,investigationSteps;
            public string limitation="Static occupied-body route and lawful trajectory only; investigating may take time, and live prey still takes priority.";
        }
        sealed class CensusProofingScope:IDisposable
        {
            readonly FieldInfo loadedField=typeof(ProofingRegistry).GetField("loaded",BindingFlags.Static|BindingFlags.NonPublic);
            readonly List<ProofingElement> elements;
            readonly ProofingElement[] original;
            readonly bool loaded;
            public CensusProofingScope()
            {
                elements=(List<ProofingElement>)typeof(ProofingRegistry).GetField("Elements",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                original=elements.ToArray();loaded=(bool)loadedField.GetValue(null);
                ProofingRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Data/Alchemy/Proofing.json")));
            }
            public void Dispose(){elements.Clear();elements.AddRange(original);loadedField.SetValue(null,loaded);}
        }

        [TestCase(64)]
        [TestCase(65)]
        [Explicit("DL-010 bounded read-only census; a completed census is not a usefulness result.")]
        public void CensusGeneratedNoisyWorkAndExistingCheapClatter(int seed)=>RunResourceCensus(seed,false);

        [Test]
        [Explicit("DL-010 seed64 cross-zone carried-bone hypothesis only; no acquisition or outcome is executed.")]
        public void CensusCrossZoneCarryFromGeneratedBoneCache()=>RunResourceCensus(64,true);

        void RunResourceCensus(int seed,bool crossZoneCarry)
        {
            var report=new ResourceCensusReport{seed=seed,crossZoneCarryHypothesis=crossZoneCarry};
            string directory=Path.Combine(Path.GetTempPath(),"coo-dl010-generated-diversion");Directory.CreateDirectory(directory);
            string stem=DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff")+(crossZoneCarry?"-cross-zone-bone-census-seed":"-resource-census-seed")+seed;
            string reportPath=Path.Combine(directory,stem+".json");
            if(crossZoneCarry)report.method+=" Separate prospective extension: a Bone stack genuinely generated in one of the same three caves may later be acquired normally and carried to another. " +
                "Same-zone firstCandidate is unchanged; carriedBoneOpportunity is a separate unexecuted hypothesis. All cross-zone donor stacks stay in their actual containers/ground. " +
                "The exported snapshot places the player at a verified cache acquisition approach, still tick0 with an empty turn queue, not a ready gameplay checkpoint; future prep must acquire legally and initialize ordinary scheduling. " +
                "TakeFromContainer takes the actual whole stack; a later ordinary throw consumes one unit and preserves the remainder. No quantity or custody is edited here.";
            try
            {
                using var factions=new OrdinaryFactionScope();using var proofing=new CensusProofingScope();
                using var scope=new HaulingContentScope();scope.Seed(seed);Factory=scope.Factory;
                CropSystem.Factory=SeedPart.Factory=HarvestablePart.Factory=MaterialReactionResolver.Factory=Factory;
                Assert.True(Zone.RemoveEntity(Actor));Actor=Factory.CreateEntity("Player");
                var build=StartingBuildService.ApplyClassicFallback(Actor,Factory);Assert.True(build.Success,string.Join("; ",build.Errors));
                var dagger=DensityLootTestScope.Gear(Actor).Single(e=>e.BlueprintName=="Dagger");
                Clock=new TurnManager();TurnManager.World=null;
                var manager=OverworldZoneManager.CreateDetached(Factory,seed,true);
                var origin=WorldMap.FromZoneID(WorldMap.StartingZoneID);
                var addresses=(from y in Enumerable.Range(0,WorldMap.Height) from x in Enumerable.Range(0,WorldMap.Width)
                    let id=WorldMap.ToZoneID(x,y,12)
                    let plan=UndergroundLayoutPlan.Select(seed,id,manager.WorldMap.GetBiome(x,y),manager.WorldMap.GetPOI(x,y),Factory)
                    where plan.IsOrdinaryColumn&&plan.SurfaceBiome==BiomeType.Spread&&ZoneTierPolicy.TierFor(id)==5
                    orderby Math.Abs(x-origin.x)+Math.Abs(y-origin.y),y,x select id).Take(3).ToArray();
                var crossZoneBones=new List<CensusBone>();
                if(crossZoneCarry)foreach(string address in addresses)
                    crossZoneBones.AddRange(CensusExistingBones(manager.GetZone(address)).Where(b=>b.availableWithoutCombat));
                var rime=typeof(ScraperPart).GetMethod("RimeElement",BindingFlags.Static|BindingFlags.NonPublic);
                var pool=typeof(ScraperPart).GetMethod("PoolElement",BindingFlags.Static|BindingFlags.NonPublic);
                Assert.NotNull(rime);Assert.NotNull(pool);
                foreach(string id in addresses)
                {
                    Zone=manager.GetZone(id);manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                    string before=CensusWorldSignature();
                    var owners=Zone.GetReadOnlyEntities().OrderBy(e=>Zone.GetEntityCell(e).Y)
                        .ThenBy(e=>Zone.GetEntityCell(e).X).ThenBy(e=>e.ID,StringComparer.Ordinal).ToArray();
                    var sources=new List<CensusSource>();
                    foreach(var owner in owners)
                    {
                        var cold=(ProofingElement)rime.Invoke(null,new object[]{owner});
                        var kind=cold??(ProofingElement)pool.Invoke(null,new object[]{owner});
                        if(kind!=null)sources.Add(new CensusSource{source=owner,kind=kind,work=cold==null?"SkimSource":"ShaveRime",
                            holder=ProofingSources.StockHolder(Zone,owner,kind)});
                    }
                    var bones=CensusExistingBones(Zone);
                    var hunters=owners.Where(EligibleHunter).ToArray();
                    var depositRows=new List<object>();
                    foreach(var deposit in sources.GroupBy(s=>s.holder.ID+"|"+s.kind.Id))
                    {
                        var first=deposit.First();var stock=first.holder.GetPart<SourceStockPart>();
                        int capacity=stock?.Capacity??SourceStockPart.CapacityFor(Zone,first.holder);
                        int available=stock?.AvailableAt(Clock.TickCount)??capacity;
                        var approaches=new List<object>();var visited=new HashSet<(int x,int y)>();
                        foreach(var member in deposit)
                        {
                            var sourceCell=Zone.GetEntityCell(member.source);
                            foreach(var d in Directions)
                            {
                                int x=sourceCell.X+d.x,y=sourceCell.Y+d.y;
                                if(visited.Count>=8)break;
                                if(!Safe(Zone,Zone.GetCell(x,y))||!visited.Add((x,y)))continue;
                                Assert.True(Zone.AddEntity(Actor,x,y));Observe();
                                try
                                {
                                    var all=CensusMenu(sourceCell);
                                    var work=all.Where(a=>a.Name==member.work).ToArray();
                                    string prefix=member.work+"|"+Uri.EscapeDataString(member.source.ID)+"|";
                                    var enabled=work.Where(a=>!a.IsDisabled&&a.Command.StartsWith(prefix,StringComparison.Ordinal)&&a.Via==dagger).ToArray();
                                    if(enabled.Length>0)report.enabledDaggerApproaches++;
                                    var audible=hunters.Where(h=>SpatialQuery.DistanceToCell(Zone,h,x,y)<=h.GetPart<BrainPart>().SightRadius).ToArray();
                                    if(enabled.Length>0&&audible.Length>0)report.hunterOverlapApproaches++;
                                    var boneRoutes=bones.Select(b=>new{bone=b,route=b.availableWithoutCombat?FindPath.ToContact(Zone,Actor,b.owner):null}).ToArray();
                                    object far=null;
                                    if(report.firstCandidate==null&&enabled.Length>0&&available>0)
                                    foreach(var hunter in audible)
                                    {
                                        foreach(var b in boneRoutes.Where(b=>b.route?.Usable==true&&b.route.Steps.Count<=16))
                                        {
                                            far=CensusFarLanding(hunter,b.bone.item);
                                            if(far==null)continue;
                                            report.firstCandidate=new{zone=id,sourceId=member.source.ID,sourceBlueprint=member.source.BlueprintName,
                                                stockHolderId=first.holder.ID,element=first.kind.Id,reagent=first.kind.Collects,available,
                                                approach=new{x,y},command=enabled[0].Command,daggerId=dagger.ID,hunterId=hunter.ID,
                                                boneId=b.bone.item.ID,boneOwnerId=b.bone.owner.ID,boneCustody=b.bone.custody,
                                                acquisitionContactMoves=b.route.Steps.Count,landing=far,
                                                scope="Census candidate only: existing Bone must still be lawfully acquired; actual menu action and timed counterfactuals remain unrun."};
                                            break;
                                        }
                                        if(far!=null)break;
                                    }
                                    if(crossZoneCarry&&enabled.Length>0&&available>0)
                                    {
                                        if(audible.Length==0)report.carriedBoneProbes.Add(new{zone=id,sourceId=member.source.ID,approach=new{x,y},reason="no-hunter-in-work-hearing-range"});
                                        foreach(var hunter in audible)
                                        {
                                            if(report.carriedBoneOpportunity!=null)
                                            {
                                                report.carriedBoneProbes.Add(new{zone=id,sourceId=member.source.ID,approach=new{x,y},hunterId=hunter.ID,reason="not-searched-after-first-prospective-candidate"});
                                                continue;
                                            }
                                            var donors=crossZoneBones.Where(b=>b.zone!=id).ToArray();
                                            if(donors.Length==0)report.carriedBoneProbes.Add(new{zone=id,sourceId=member.source.ID,approach=new{x,y},hunterId=hunter.ID,reason="no-actual-eligible-bone-donor-in-other-reserved-caves"});
                                            foreach(var donor in donors)
                                            {
                                                var failures=new Dictionary<string,int>();
                                                var predicted=CensusFarLanding(hunter,donor.item,failures);
                                                report.carriedBoneProbes.Add(new{zone=id,sourceId=member.source.ID,approach=new{x,y},hunterId=hunter.ID,
                                                    donorZone=donor.zone,donorStackId=donor.item.ID,donorOwnerId=donor.owner.ID,
                                                    donorQuantity=donor.item.GetPart<StackerPart>()?.StackCount??1,failures,landing=predicted});
                                                if(predicted==null)continue;
                                                var donorZone=manager.GetZone(donor.zone);var donorCell=donorZone.GetEntityCell(donor.owner);
                                                int donorQuantity=donor.item.GetPart<StackerPart>()?.StackCount??1;
                                                var workZone=Zone;byte[] bytes=null;object acquisitionMenu=null;int cacheX=-1,cacheY=-1;
                                                Assert.True(Zone.RemoveEntity(Actor));
                                                Zone=donorZone;manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                                                try
                                                {
                                                    foreach(var cacheDirection in Directions)
                                                    {
                                                        var approach=Zone.GetCell(donorCell.X+cacheDirection.x,donorCell.Y+cacheDirection.y);if(!Safe(Zone,approach))continue;
                                                        Assert.True(Zone.AddEntity(Actor,approach.X,approach.Y));Observe();
                                                        var acquire=CensusMenu(donorCell).FirstOrDefault(a=>!a.IsDisabled&&a.Command==(donor.custody=="container"?"OpenContainer":"Take"));
                                                        if(acquire!=null&&WorldInteractionSystem.ResolveTarget(donorCell,Actor)==donor.owner)
                                                        {cacheX=approach.X;cacheY=approach.Y;acquisitionMenu=CensusAction(acquire);bytes=Save(manager);break;}
                                                        Assert.True(Zone.RemoveEntity(Actor));
                                                    }
                                                }
                                                finally
                                                {
                                                    if(Zone.GetEntityCell(Actor)!=null)Assert.True(Zone.RemoveEntity(Actor));
                                                    Zone=workZone;manager.SetActiveZone(Zone);SettlementRuntime.ActiveZone=Zone;
                                                    Assert.True(Zone.AddEntity(Actor,x,y));Observe();
                                                }
                                                if(bytes==null)
                                                {
                                                    report.carriedBoneProbes.Add(new{zone=id,sourceId=member.source.ID,hunterId=hunter.ID,donorStackId=donor.item.ID,
                                                        reason="far-geometry-found-but-no-safe-visible-ordinary-acquisition-menu-at-donor"});
                                                    continue;
                                                }
                                                string checkpointFile=stem+".bin";
                                                File.WriteAllBytes(Path.Combine(directory,checkpointFile),bytes);
                                                var h=Zone.GetEntityCell(hunter);
                                                var recipe=new{seed,kind="source-work-carried-bone-hypothesis",evidenceSource="CensusCrossZoneCarryFromGeneratedBoneCache",
                                                    checkpointFile,checkpointSha256=CheckpointDigest(bytes),checkpointTick=Clock.TickCount,
                                                    checkpointPurpose="Pure census graph at verified donor approach before legal acquisition and normal scheduler startup",
                                                    checkpointZone=donor.zone,checkpointX=cacheX,checkpointY=cacheY,acquisitionMenu,reportPath,
                                                    playerId=Actor.ID,daggerId=dagger.ID,workZone=id,sourceId=member.source.ID,sourceBlueprint=member.source.BlueprintName,
                                                    sourceX=sourceCell.X,sourceY=sourceCell.Y,stockHolderId=first.holder.ID,element=first.kind.Id,reagent=first.kind.Collects,capacity,available,
                                                    workX=x,workY=y,workCommand=enabled[0].Command,hunterId=hunter.ID,hunterBlueprint=hunter.BlueprintName,hunterX=h.X,hunterY=h.Y,
                                                    hunterSpeed=hunter.GetStatValue("Speed"),hearingRadius=hunter.GetPart<BrainPart>().SightRadius,hearingWindow=hunter.GetPart<HuntsBySoundPart>().Window,
                                                    donorZone=donor.zone,donorOwnerId=donor.owner.ID,donorOwnerBlueprint=donor.owner.BlueprintName,donorX=donorCell.X,donorY=donorCell.Y,
                                                    donorStackId=donor.item.ID,donorQuantity,donorCustody=donor.custody,landing=predicted,
                                                    acquisition="Unexecuted. Use ordinary TakeFromContainer for the actual stack, then throw one unit; preserve all remaining units and original dagger."};
                                                string recipePath=Path.Combine(directory,stem+".recipe.json");
                                                File.WriteAllText(recipePath,JsonConvert.SerializeObject(recipe,Formatting.Indented));
                                                report.carriedBoneOpportunity=new{recipe,checkpointPath=Path.Combine(directory,checkpointFile),recipePath,
                                                    caveat="Cross-zone carry geometry only; original same-zone census and its negative outcome remain unchanged."};
                                                Assert.AreEqual(donorQuantity,donor.item.GetPart<StackerPart>()?.StackCount??1);
                                                Assert.False(Owned(donor.item.ID),"Census does not acquire the donor stack.");
                                                if(donor.custody=="container")Assert.Contains(donor.item,donor.owner.GetPart<ContainerPart>().Contents);
                                                TestContext.WriteLine("DL010_R2_RESOURCE_RECIPE "+recipePath);
                                                break;
                                            }
                                        }
                                    }
                                    approaches.Add(new{x,y,sourceId=member.source.ID,menu=work.Select(CensusAction).ToArray(),
                                        originalDaggerEnabled=enabled.Length>0,
                                        hunters=audible.Select(h=>new{h.ID,at=At(Zone,h),distance=SpatialQuery.DistanceToCell(Zone,h,x,y),
                                            radius=h.GetPart<BrainPart>().SightRadius,visible=CombatIntentReadout.IsVisibleActor(h,Zone)}).ToArray(),
                                        bones=boneRoutes.Select(b=>new{b.bone.item.ID,ownerId=b.bone.owner.ID,b.bone.custody,b.bone.availableWithoutCombat,
                                            contactMoves=b.route?.Usable==true?(int?)b.route.Steps.Count:null}).ToArray(),farLanding=far});
                                }
                                finally{Assert.True(Zone.RemoveEntity(Actor));}
                            }
                            if(visited.Count>=8)break;
                        }
                        depositRows.Add(new{holderId=first.holder.ID,holderAt=At(Zone,first.holder),element=first.kind.Id,reagent=first.kind.Collects,
                            capacity,available,stockAlreadyAttached=stock!=null,members=deposit.Select(s=>new{s.source.ID,s.source.BlueprintName,s.work,at=At(Zone,s.source)}).ToArray(),approaches});
                    }
                    report.sourceCells+=sources.Count;report.sourceDeposits+=depositRows.Count;
                    var boneProps=owners.Where(e=>e.GetPart<HarvestablePart>()?.YieldBlueprint=="Bone").ToArray();
                    var acquisitions=new List<object>();
                    foreach(var owner in boneProps.Concat(bones.Where(b=>b.availableWithoutCombat).Select(b=>b.owner)).Distinct())
                    {
                        var at=Zone.GetEntityCell(owner);object menu=null;
                        foreach(var d in Directions)
                        {
                            var cell=Zone.GetCell(at.X+d.x,at.Y+d.y);if(!Safe(Zone,cell))continue;
                            Assert.True(Zone.AddEntity(Actor,cell.X,cell.Y));Observe();
                            try{menu=new{approach=new{x=cell.X,y=cell.Y},rows=CensusMenu(at).Select(CensusAction).ToArray()};}
                            finally{Assert.True(Zone.RemoveEntity(Actor));}
                            break;
                        }
                        var harvest=owner.GetPart<HarvestablePart>();
                        acquisitions.Add(new{owner.ID,owner.BlueprintName,at=At(Zone,owner),menu,
                            harvest=harvest==null?null:new{harvest.Harvested,harvest.YieldBlueprint,harvest.YieldMin,harvest.YieldMax,harvest.YieldChance},
                            note="Unexecuted ordinary acquisition menu; harvest yield is not an existing item."});
                    }
                    var trays=owners.Where(e=>e.HasPart<SettlingTrayPart>()).Select(e=>new{e.ID,e.BlueprintName,at=At(Zone,e),
                        inertKit=PackableFixturePart.IsInertKit(e),projectedHeld=e.GetPart<SettlingTrayPart>().HeldNow(Zone,Clock.TickCount),
                        SettlingTrayPart.CatchTicks,installState=e.GetPart<InstallablePart>()?.State}).ToArray();
                    report.zones.Add(new{zone=id,residents=Roster(Zone),sourceCells=sources.Count,deposits=depositRows,
                        existingBones=bones.Select(b=>new{b.item.ID,quantity=b.item.GetPart<StackerPart>()?.StackCount??1,ownerId=b.owner.ID,
                            at=At(Zone,b.owner),b.custody,b.availableWithoutCombat,clatters=ClatteringPart.CanSoundOnLanding(b.item),
                            range=HandlingService.GetThrowRange(Actor,b.item)}).ToArray(),acquisitions,trays,
                        containedTrayKits=owners.Where(e=>e.GetPart<ContainerPart>()?.Contents.Any(i=>i.HasPart<SettlingTrayPart>())==true)
                            .Select(e=>new{e.ID,items=e.GetPart<ContainerPart>().Contents.Where(i=>i.HasPart<SettlingTrayPart>()).Select(i=>new{i.ID,i.BlueprintName}).ToArray()}).ToArray(),
                        quietAlternativeCaveat="A loose/contained tray kit is not an installed quiet source; ordinary kit placement is refused underground."});
                    Assert.AreEqual(before,CensusWorldSignature(),"Census queries preserve generated owners, stock, liquid, harvest, inventories and tile state.");
                    Assert.AreEqual(0,Clock.TickCount,"Census spends no action and advances no scheduler.");
                }
            }
            finally
            {
                File.WriteAllText(reportPath,JsonConvert.SerializeObject(report,Formatting.Indented));TestContext.WriteLine("DL010_R2_RESOURCE_CENSUS "+reportPath);
            }
        }

        List<InventoryAction> CensusMenu(Cell cell)
        {
            var target=WorldInteractionSystem.ResolveTarget(cell,Actor);
            var rows=WorldInteractionSystem.GatherCellActions(target,cell,Actor);
            var expanded=new List<InventoryAction>(rows);
            foreach(var row in rows.Where(r=>WorldInteractionSystem.IsToolGroupCommand(r.Command)))
                expanded.AddRange(WorldInteractionSystem.BuildToolGroupActions(cell,Actor,WorldInteractionSystem.ToolGroupHeading(row.Command),target));
            return expanded;
        }
        static object CensusAction(InventoryAction a)=>new{a.Name,a.Display,a.Command,a.Hint,a.IsDisabled,a.DisabledReason,via=a.Via?.ID,time=a.Time.ToString()};
        List<CensusBone> CensusExistingBones(WorldZone zone)
        {
            var bones=new List<CensusBone>();
            foreach(var owner in zone.GetReadOnlyEntities().OrderBy(e=>zone.GetEntityCell(e).Y).ThenBy(e=>zone.GetEntityCell(e).X).ThenBy(e=>e.ID,StringComparer.Ordinal))
            {
                if(owner.BlueprintName=="Bone")bones.Add(new CensusBone{item=owner,owner=owner,zone=zone.ZoneID,custody="ground",availableWithoutCombat=true});
                var container=owner.GetPart<ContainerPart>();
                if(container!=null)foreach(var item in container.Contents.Where(e=>e.BlueprintName=="Bone"))
                    bones.Add(new CensusBone{item=item,owner=owner,zone=zone.ZoneID,custody="container",availableWithoutCombat=!container.IsLocked&&container.AllowsCleanAccess&&!owner.HasTag("Creature")});
                foreach(var item in DensityLootTestScope.Gear(owner).Where(e=>e.BlueprintName=="Bone"))
                    bones.Add(new CensusBone{item=item,owner=owner,zone=zone.ZoneID,custody="creature-inventory",availableWithoutCombat=false});
            }
            return bones;
        }
        CensusLanding CensusFarLanding(Entity hunter,Entity bone,Dictionary<string,int> failures=null)
        {
            if(!CombatIntentReadout.IsVisibleActor(hunter,Zone)){Reject("hunter-not-visible-at-work-approach");return null;}
            if(!ClatteringPart.CanSoundOnLanding(bone)||!HandlingService.CanThrow(Actor,bone,out _)){Reject("actual-bone-not-throwable-clatter");return null;}
            var h=Zone.GetEntityCell(hunter);var a=Zone.GetEntityCell(Actor);int hearing=hunter.GetPart<BrainPart>().SightRadius;
            int range=HandlingService.GetThrowRange(Actor,bone);
            for(int radius=5;radius<=10;radius++)
            for(int y=h.Y-radius;y<=h.Y+radius;y++)for(int x=h.X-radius;x<=h.X+radius;x++)
            {
                if(Distance(x,y,h.X,h.Y)!=radius)continue;
                if(radius>hearing){Reject("landing-outside-hunter-hearing");continue;}
                if(Distance(x,y,a.X,a.Y)<=hearing){Reject("landing-still-within-work-hearing");continue;}
                if(Distance(x,y,a.X,a.Y)>range){Reject("beyond-actual-bone-throw-range");continue;}
                var cell=Zone.GetCell(x,y);if(!Safe(Zone,cell)){Reject("landing-unsafe-or-blocked-or-outside-zone");continue;}
                if(!cell.IsVisible){Reject("landing-not-visible-from-work-approach");continue;}
                var trace=ThrowTrajectory.Trace(Zone,Actor,bone,ThrowIntent.Ground(x,y),range,true);
                if(trace.RestCell!=cell||trace.HitEntity!=null||trace.BlockedBySolid||trace.AmbiguousContact||trace.Uncertain){Reject("flight-not-clear-to-exact-rest-cell");continue;}
                var path=FindPath.Search(Zone,h.X,h.Y,x,y,ignoreCreatures:false,actor:hunter);
                if(!path.Usable){Reject("no-occupied-investigation-route");continue;}
                if(path.Steps.Count>HuntsBySoundPart.InvestigationActions){Reject("investigation-route-exceeds-eight-actions");continue;}
                return new CensusLanding{x=x,y=y,hunterDistance=radius,workDistance=Distance(x,y,a.X,a.Y),hearingRadius=hearing,
                    throwRange=range,investigationSteps=path.Steps.Count};
            }
            return null;
            void Reject(string reason){if(failures==null)return;failures.TryGetValue(reason,out int n);failures[reason]=n+1;}
        }
        string CensusWorldSignature()=>JsonConvert.SerializeObject(new{owners=GeneratedOwners(Zone),tile=Zone.TileState.ToSaveString(),
            entities=Zone.GetReadOnlyEntities().Where(e=>e!=Actor).OrderBy(e=>e.ID,StringComparer.Ordinal).Select(e=>new{e.ID,
                parts=e.Parts.Select(p=>p.Name).ToArray(),stock=e.GetPart<SourceStockPart>() is { } s?new{s.Capacity,s.Available,s.LastTick}:null,
                liquid=e.GetPart<LiquidPoolPart>()?.Volume,harvested=e.GetPart<HarvestablePart>()?.Harvested,
                contents=e.GetPart<ContainerPart>()?.Contents.Select(i=>new{i.ID,quantity=i.GetPart<StackerPart>()?.StackCount??1}).ToArray(),
                gear=DensityLootTestScope.Gear(e).Select(i=>i.ID).OrderBy(id=>id,StringComparer.Ordinal).ToArray()}).ToArray(),
            starterGear=DensityLootTestScope.Gear(Actor).Select(e=>e.ID).OrderBy(id=>id,StringComparer.Ordinal).ToArray()});

        [TestCase("sole-hunter")]
        [TestCase("other-body")]
        [TestCase("terrain")]
        public void PhysicalOracleOmissionPreservesIndependentBlockers(string obstruction)
        {
            for(int x=0;x<WorldZone.Width;x++){Place("StoneWall",x,9);Place("StoneWall",x,11);}
            var hunter=Place("PaleStalker",11,10);
            if(obstruction=="other-body")Place("PaleStalker",12,10);
            if(obstruction=="terrain")Place("StoneWall",12,10);
            string before=GeneratedOwners(Zone);
            Assert.Null(PhysicalShortestRoute(12,10,null),"The actual hunter blocks the sole physical corridor.");
            var ignored=PhysicalShortestRoute(12,10,hunter);
            if(obstruction=="sole-hunter"){Assert.NotNull(ignored);Assert.AreEqual(2,ignored.actions);}
            else Assert.Null(ignored,"Ignoring one exact hunter does not clear a separate owner or an occupied terrain goal.");
            Assert.AreEqual(before,GeneratedOwners(Zone),"The physical oracle does not remove or move any owner.");
        }
    }
}
