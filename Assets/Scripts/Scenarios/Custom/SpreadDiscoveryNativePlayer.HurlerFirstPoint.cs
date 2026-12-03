using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _hurlerEarned, _wetHurlerFirstPoint, _hurlerSourceBanked, _hurlerMoistureCovered, _hurlerFirstPointFell;
        const string DrivingChild="Throwing_DrivingThrow", SplashChild="Throwing_FocusedSplash";
        const string HurlerPointIntent="Earn one unspent point as the original seed 29 Hurler, look for a lawful heavy throwable, save on arrival at the wet crossing and compare both one-point purchases in the native Field Manual.";
        const string HurlerPointLimits="Guided finite-source progression and a matched F5/F6 purchase comparison. Stock is inspected in visited locations only. An offered skill, successful purchase, and an available item do not by themselves establish a tactical payoff.";
        static readonly string[] FreshHurlerPointChecks = {"ordinary_start","hurler_starts_uninvested","throwing_natural_finite_sources","hurler_first_point","hurler_unspent_fork","hurler_bought_driving","hurler_driving_persists","hurler_point_restored","hurler_bought_splash","hurler_splash_persists"};
        string[] HurlerPointChecks=>_hurlerEarned ? new[]{"ordinary_start","hurler_earned_source_restored","hurler_first_point","hurler_unspent_fork","hurler_bought_driving","hurler_driving_persists","hurler_point_restored","hurler_bought_splash","hurler_splash_persists"} : FreshHurlerPointChecks;
        bool HurlerPointEvidence => new[]{"hurler-unspent-point","hurler-review-"+DrivingChild,"hurler-owned-"+DrivingChild,"hurler-driving-restored","hurler-review-"+SplashChild,"hurler-owned-"+SplashChild,"hurler-splash-restored"}.All(HasYardCapture);

        public void InitializeWetHurlerFirstPoint(ScenarioContext context,bool earned=false)
        {
            _wetHurlerFirstPoint=true; _hurlerEarned=earned;
            _openingExpectedSeed=29;
            _throwingNaturalSeed=29; // Geometry of the existing real cellar walk.
            Initialize(context,connectedBuild:"hurler");
        }

        bool HurlerHeavy(Entity item) => item!=null && HandlingService.GetWeight(item)>=8 && ThrowingRules.IsPhysical(item)
            && HandlingService.CanThrow(Player,item,out _);

        Entity[] HurlerHeavyPack()=>Player.GetPart<InventoryPart>().Objects.Concat(Player.GetPart<InventoryPart>().EquippedItems.Values)
            .Distinct().Where(i=>Owns(Player,i) && HurlerHeavy(i)).OrderBy(i=>i.ID).ToArray();

        IEnumerator HurlerRetainSource(string milestone)
        {
            yield return CutbankSave("hurler-"+milestone);
            var info=SaveGameService.GetSaveInfo("Quick");
            string metadata=Path.ChangeExtension(Path.ChangeExtension(SaveFile(),null),".json");
            Require(File.Exists(metadata),"the earned F5 has its real native metadata");
            string companion=Path.ChangeExtension(Path.ChangeExtension(_cutbankComparisonSave,null),".json");
            File.Copy(metadata,companion,false);
            _observations.Add(new{phase="hurler-earned-save",milestone,game=info.GameID,tick=Tick,zone=Zone.ZoneID,
                at=Zone.GetEntityPosition(Player).ToString(),sp=Player.GetStatValue("SP"),awards=Player.GetPart<ConnectedSpreadProgressPart>()?.Awards,
                checkpoint=Path.GetFileName(_cutbankComparisonSave),metadata=Path.GetFileName(companion),sha256=_checkpointHash});
            WriteReport();
        }

        IEnumerator HurlerCellarTreatment()
        {
            if(Zone.ZoneID!=GleanersCellarBuilder.ZoneID || Player.GetStatValue("Hitpoints")>=Player.GetStat("Hitpoints").Max
                || Packed("HealingTonic")==0 || !Threats(Zone).Any(e=>e.GetPart<BrainPart>()?.Target==Player || SpatialQuery.Distance(Zone,Player,e)<=10))yield break;
            var item=Player.GetPart<InventoryPart>().Objects.First(e=>e.BlueprintName=="HealingTonic");
            int hp=Player.GetStatValue("Hitpoints"),units=Packed("HealingTonic");
            yield return Paid(ItemAction(item,"ApplyTonic"),"local","hurler-threatened-cellar-tonic");
            _observations.Add(new{phase="hurler-cellar-recovery",hpBefore=hp,hpAfter=Player.GetStatValue("Hitpoints"),unitsBefore=units,unitsAfter=Packed("HealingTonic"),tick=Tick});
        }

        IEnumerator HurlerFinishWatering(Entity owner)
        {
            var crop=owner.GetPart<CropPart>();
            int Remaining()=>Math.Max(0,(2-crop.GrowthStage)*crop.TicksPerStage-crop.TicksInStage);
            yield return DistrictApproach(owner,160);
            for(int n=0;n<=crop.TicksPerStage && crop.MoistureTicks<Remaining();n++)
            {
                var rain=Player.GetPart<ActivatedAbilitiesPart>().AbilityList.Single(a=>a.Command=="CommandConjureRain");
                if(Remaining()<=Hydromancy_ConjureRain.MOISTURE_TICKS && rain.CooldownRemaining==0)
                {
                    int remaining=Remaining(),moisture=crop.MoistureTicks;
                    yield return ConnectedWater(owner);
                    _observations.Add(new{phase="hurler-paid-rain-top-up",before=moisture,after=crop.MoistureTicks,remainingBefore=remaining,remainingAfter=Remaining(),tick=Tick});
                    break;
                }
                yield return HurlerCellarTreatment();
                var contact=Threats(Zone).Where(e=>SpatialQuery.Distance(Zone,Player,e)==1).OrderBy(e=>e.GetStatValue("Hitpoints")).FirstOrDefault();
                if(contact!=null)
                {
                    var cell=SpatialQuery.ClosestCell(Zone,contact,At.X,At.Y);
                    yield return Paid(Tap(Direction(cell.X-At.X,cell.Y-At.Y)),"local","hurler-defend-while-crop-grows");
                }
                else yield return Paid(Tap(UnityEngine.InputSystem.Key.Period),"local","hurler-observe-moist-crop");
            }
            _hurlerMoistureCovered=crop.GrowthStage==2 || crop.MoistureTicks>=Remaining();
            _observations.Add(new{phase="hurler-crop-before-departure",stage=crop.GrowthStage,progress=crop.TicksInStage,
                length=crop.TicksPerStage,moisture=crop.MoistureTicks,remaining=Remaining(),coversRemainder=_hurlerMoistureCovered,tick=Tick});
        }

        IEnumerator HurlerProgressWalk(Func<Cell,bool> goal,int budget)
        {
            if(!_hurlerSourceBanked && Player.GetPart<ConnectedSpreadProgressPart>()?.Awards==15 && Player.GetStatValue("SP")>=1)
            {
                yield return HurlerRetainSource("first-point-at-source");
                _hurlerSourceBanked=true;
            }
            int occupiedWaits=0;
            for(int i=0;i<budget;i++)
            {
                Require(At!=null && Player.GetStatValue("Hitpoints")>0,"the traveling Hurler is still standing");
                yield return HurlerCellarTreatment();
                if(goal(At))yield break;
                var cautious=PathTo(goal);
                var path=cautious ?? PathTo(goal,clearance:0);
                var guard=Threats(Zone).Where(e=>SpatialQuery.Distance(Zone,Player,e)==1)
                    .OrderBy(e=>e.GetStatValue("Hitpoints")).ThenBy(e=>e.ID).FirstOrDefault();
                if(path==null && guard==null)
                {
                    var occupier=Zone.GetReadOnlyEntities().FirstOrDefault(e=>e!=Player && e.HasTag("Creature") && !CombatSystem.IsDeathHandled(e)
                        && Zone.GetEntityCell(e) is Cell c && goal(c));
                    if(occupier!=null)
                    {
                        bool Near(Cell c)=>SpatialQuery.DistanceToCell(Zone,occupier,c.X,c.Y)<=1;
                        _observations.Add(new{phase="hurler-occupied-destination",zone=Zone.ZoneID,tick=Tick,occupier=occupier.ID,occupier.BlueprintName,
                            target=Zone.GetEntityPosition(occupier).ToString(),origin=Zone.GetEntityPosition(Player).ToString()});
                        if(Near(At))
                        {
                            Require(occupiedWaits<16,"the ordinary occupant cleared the objective within sixteen paid waits");
                            occupiedWaits++;
                            yield return Paid(Tap(UnityEngine.InputSystem.Key.Period),"local","hurler-wait-for-occupied-destination");
                            continue;
                        }
                        cautious=PathTo(Near);
                        path=cautious ?? PathTo(Near,clearance:0);
                    }
                }
                if(guard!=null && Player.GetStatValue("Hitpoints")<=20 && Packed("HealingTonic")>0)
                {
                    var tonic=Player.GetPart<InventoryPart>().Objects.First(e=>e.BlueprintName=="HealingTonic");
                    yield return Paid(ItemAction(tonic,"ApplyTonic"),"local","hurler-errand-defensive-tonic");
                    continue;
                }
                if(path!=null && path.Count>0)
                {
                    int x=path[0].x,y=path[0].y;
                    if(cautious!=null) yield return StepTo(x,y);
                    else
                    {
                        var next=Zone.GetCell(x,y);
                        Require(Safe(Zone,next,0) && Zone.CanPlaceFootprint(Player,x,y),"the contact-adjacent detour is a legal open step");
                        _observations.Add(new{phase="hurler-errand-close-detour",zone=Zone.ZoneID,tick=Tick,fromX=At.X,fromY=At.Y,x,y,
                            contacting=guard?.ID,threats=Threats(Zone).Where(e=>SpatialQuery.DistanceToCell(Zone,e,x,y)<=1).Select(e=>e.ID).ToArray()});
                        yield return Paid(Tap(Direction(x-At.X,y-At.Y)),"local","hurler-errand-legal-contact-step");
                        Require(At==next,"the traveler actually moved to the selected dry square");
                    }
                    continue;
                }
                if(guard!=null)
                {
                    var target=SpatialQuery.ClosestCell(Zone,guard,At.X,At.Y);
                    yield return Paid(Tap(Direction(target.X-At.X,target.Y-At.Y)),"local","hurler-errand-adjacent-defense");
                    continue;
                }
                RouteDiagnostic("Hurler first-point errand",goal);
                Require(false,"no legal route and no adjacent threat to defend against");
            }
            Require(goal(At),"the finite Hurler errand reached its actual destination");
        }

        int HurlerOwnedUnits(string bp)
        {
            var inv=Player.GetPart<InventoryPart>();
            return inv.Objects.Concat(inv.EquippedItems.Values).Distinct().Where(i=>i.BlueprintName==bp && Owns(Player,i)).Sum(Units);
        }

        IEnumerator LoadArchivedHurler(string milestone,string saveHash,string metadataHash)
        {
            return LoadArchivedCampaignSave("Docs/DesignLab/evidence/2026-12-03-earned-hurler",milestone,"fac7506565a94a85ae3c5137df5f8833",saveHash,metadataHash);
        }

        IEnumerator LoadArchivedCampaignSave(string relativeDirectory,string milestone,string game,string saveHash,string metadataHash)
        {
            string project=Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,".."));
            Require(File.Exists(Path.Combine(project,".design-lab-verification")) && !string.IsNullOrEmpty(_ownedRoot)
                && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves(),"marked clone and its active isolated save root");
            string source=Path.Combine(project,relativeDirectory,milestone);
            Require(HashFile(source+".sav.gz")==saveHash && HashFile(source+".json")==metadataHash,"exact previously earned binary and metadata");
            string dir=Path.Combine(_ownedRoot,game);
            Directory.CreateDirectory(dir);
            File.Copy(source+".sav.gz",Path.Combine(dir,"Quick.sav.gz"),true);
            File.Copy(source+".json",Path.Combine(dir,"Quick.json"),true);
            SaveGameService.SetActiveGameID(game);
            yield return Reload(Player);
            _observations.Add(new{phase="hurler-authenticated-continuation",source,game,sha=saveHash,tick=Tick,zone=Zone.ZoneID,gear=Gear(Player),stats=Stats(Player)});
        }

        IEnumerator HurlerLoadEarnedSource()
        {
            yield return LoadArchivedHurler("first-point-at-source","f91e4c3ea669831396e2135a80b41cd6d47f947b31661d1f11f102e841c44a2d",
                "591abe5d0e017c7b72b9fa43cca68bfb3b97c17073003c57655eef36f332b736");
            _hurlerSourceBanked=true;
            var skills=Player.GetPart<SkillsPart>();
            Check("hurler_earned_source_restored",Manager.WorldSeed==29 && Zone.ZoneID==GleanersCellarBuilder.ZoneID && Tick==2960
                && Player.GetStatValue("Level")==2 && Player.GetStatValue("SP")==1 && Player.GetPart<ConnectedSpreadProgressPart>()?.Awards==15
                && Player.GetProperty(StartingBuildService.PropertyName)=="hurler" && skills.HasSkill("ThrowingSkill") && !skills.HasSkill(DrivingChild) && !skills.HasSkill(SplashChild));
            yield return NaturalLeaveCellar();
        }

        IEnumerator HurlerBuyMedicine()
        {
            if(Packed("HealingTonic")>0)yield break;
            foreach(string town in new[]{"Overworld.12.12.0",WorldMap.StartingZoneID,"Overworld.13.7.0"})
            {
                yield return TravelSurface(town);
                var merchants=Zone.GetReadOnlyEntities().Where(e=>e.HasPart<TraderPart>() && e.HasPart<ConversationPart>());
                double performance=TradeSystem.GetTradePerformance(Player);
                var singles=merchants.SelectMany(s=>TradeSystem.GetTraderStock(s).Where(i=>i.BlueprintName=="HealingTonic" && Units(i)==1)
                    .Select(i=>new{seller=s,item=i,price=TradeSystem.GetBuyPrice(i,performance,s)}))
                    .OrderBy(o=>o.price).ThenBy(o=>SpatialQuery.Distance(Zone,Player,o.seller)).ToArray();
                _observations.Add(new{phase="hurler-medicine-counter",town,purse=TradeSystem.GetDrams(Player),offers=singles.Select(o=>new
                    {vendor=o.seller.ID,o.seller.BlueprintName,stock=o.item.ID,o.price,at=Zone.GetEntityPosition(o.seller).ToString()}).ToArray()});
                foreach(var offer in singles)
                {
                    if(SpatialQuery.Distance(Zone,Player,offer.seller)>1 && PathTo(c=>SpatialQuery.DistanceToCell(Zone,offer.seller,c.X,c.Y)<=1)==null)continue;
                    int missing=offer.price-TradeSystem.GetDrams(Player);
                    if(missing>0)
                    {
                        var sale=Player.GetPart<InventoryPart>().Objects.Where(i=>Owns(Player,i) && new[]{"Buckler","DitchkeepersFootwork","WateringGrimoire"}.Contains(i.BlueprintName))
                            .Select(i=>new{item=i,value=TradeSystem.GetSellPrice(i,performance,offer.seller)})
                            .Where(o=>o.value>=missing && o.value<=TradeSystem.GetDrams(offer.seller)).OrderBy(o=>o.value).FirstOrDefault();
                        if(sale==null)continue;
                        yield return SillTrade(offer.seller,sale.item,false,"hurler-raise-medicine-price");
                        _observations.Add(new{phase="hurler-funded-dose",town,seller=offer.seller.ID,sold=sale.item.ID,sale.item.BlueprintName,sale.value});
                    }
                    int purse=TradeSystem.GetDrams(Player);
                    yield return SillTrade(offer.seller,offer.item,true,"hurler-purchase-medicine");
                    Require(Packed("HealingTonic")==1 && Owns(Player,offer.item) && offer.item.GetPart<TonicPart>()?.HasThrowablePayload()==true
                        && TradeSystem.GetDrams(Player)==purse-offer.price,"the paid original single healing payload is now carried");
                    _observations.Add(new{phase="hurler-purchased-medicine",town,seller=offer.seller.ID,sellerKind=offer.seller.BlueprintName,stock=offer.item.ID,
                        price=offer.price,before=purse,after=TradeSystem.GetDrams(Player),tick=Tick});
                    yield break;
                }
            }
            Require(false,"an actual affordable single healing tonic at the visited counters");
        }

        IEnumerator HurlerFindHeavy()
        {
            if(HurlerHeavyPack().Length>0)yield break;
            const string cudgelZone="Overworld.13.10.0";
            int tripTick=Tick,tripActions=NaturalActions;
            yield return TravelSurface(cudgelZone);
            var floor=Zone.GetCell(32,14);
            var cudgel=floor.Objects.SingleOrDefault(item=>item.BlueprintName=="Cudgel" && item.SpatialZone==Zone
                && item.GetPart<PhysicsPart>() is PhysicsPart physics && physics.Takeable && physics.InInventory==null && physics.Equipped==null
                && !item.HasTag("Owned") && !item.HasTag("QuestItem") && HurlerHeavy(item));
            _observations.Add(new{phase="hurler-loose-heavy-source",zone=cudgelZone,x=floor.X,y=floor.Y,tick=Tick,
                physicallyPresent=cudgel!=null,observed=cudgel?.ID,owners=floor.Objects.Select(e=>e.BlueprintName+"#"+e.ID).ToArray()});
            if(cudgel!=null)
            {
                yield return HurlerProgressWalk(c=>c==floor,160);
                bool stillHere=cudgel.SpatialZone==Zone && Zone.GetEntityCell(cudgel)==floor
                    && InventorySystem.GetTakeableItemsAtFeet(Player,Zone).Contains(cudgel);
                if(stillHere)
                {
                    int purse=TradeSystem.GetDrams(Player),count=HurlerOwnedUnits("Cudgel"),hp=Player.GetStatValue("Hitpoints");
                    yield return Capture("hurler-loose-cudgel");
                    yield return Paid(MendleafPickupBottle(cudgel),"local","hurler-recover-loose-cudgel");
                    Require(Owns(Player,cudgel) && CountGraphId(cudgel.ID)==1 && Zone.GetEntityCell(cudgel)==null
                        && HurlerOwnedUnits("Cudgel")==count+1 && TradeSystem.GetDrams(Player)==purse && HurlerHeavy(cudgel),
                        "the normal ground pickup moved the same loose qualifying cudgel into the Hurler's pack");
                    _observations.Add(new{phase="hurler-heavy-acquired",source="loose floor item",town=cudgelZone,x=floor.X,y=floor.Y,
                        actualItem=cudgel.ID,cudgel.BlueprintName,weight=HandlingService.GetWeight(cudgel),price=0,
                        equipped=cudgel.GetPart<PhysicsPart>().Equipped==Player,packCount=Packed("Cudgel"),totalOwned=HurlerOwnedUnits("Cudgel"),
                        walletBefore=purse,walletAfter=TradeSystem.GetDrams(Player),hpBeforePickup=hp,hpAfterPickup=Player.GetStatValue("Hitpoints"),
                        tripTicks=Tick-tripTick,tripPaidActions=NaturalActions-tripActions});
                    yield break;
                }
            }
            foreach(string town in new[]{GleanersDistrict.SurfaceID,"Overworld.13.7.0"})
            {
                if(HurlerHeavyPack().Length>0)yield break;
                yield return TravelSurface(town);
                int wallet=TradeSystem.GetDrams(Player);
                var sellers=Zone.GetReadOnlyEntities().Where(e=>e.HasPart<TraderPart>() && e.HasPart<ConversationPart>());
                var offers=sellers.SelectMany(s=>TradeSystem.GetTraderStock(s).Where(HurlerHeavy).Select(i=>new
                    {seller=s,item=i,price=TradeSystem.GetBuyPrice(i,TradeSystem.GetTradePerformance(Player),s)}))
                    .OrderBy(o=>o.price).ThenBy(o=>SpatialQuery.Distance(Zone,Player,o.seller)).ThenBy(o=>o.item.ID).ToArray();
                _observations.Add(new{phase="hurler-heavy-shop",town,wallet,tick=Tick,
                    offered=offers.Select(o=>new{seller=o.seller.ID,stock=o.item.ID,o.item.BlueprintName,weight=HandlingService.GetWeight(o.item),o.price}).ToArray()});
                var buy=offers.FirstOrDefault(o=>o.price<=wallet && (SpatialQuery.Distance(Zone,Player,o.seller)<=1 ||
                    PathTo(c=>SpatialQuery.DistanceToCell(Zone,o.seller,c.X,c.Y)<=1)!=null));
                if(buy==null)continue;
                yield return SillTrade(buy.seller,buy.item,true,"hurler-heavy-purchase");
                Require(Owns(Player,buy.item) && HurlerHeavy(buy.item) && TradeSystem.GetDrams(Player)==wallet-buy.price,
                    "the exact qualifying throwable was bought from actual stock at the quoted price");
                _observations.Add(new{phase="hurler-heavy-acquired",town,seller=buy.seller.ID,actualItem=buy.item.ID,buy.item.BlueprintName,
                    weight=HandlingService.GetWeight(buy.item),buy.price,walletBefore=wallet,walletAfter=TradeSystem.GetDrams(Player)});
                yield break;
            }
        }

        IEnumerator WetHurlerFirstPointJourney()
        {
            var starter=Player.GetPart<SkillsPart>();
            string originSkills=WetHurlerSkills();
            if(_hurlerEarned) yield return HurlerLoadEarnedSource();
            else
            {
                Check("hurler_starts_uninvested",Player.GetStatValue("SP")==0 && Player.GetStatValue("Level")==1 &&
                    starter.HasSkill("ThrowingSkill") && starter.HasSkill("Throwing_MeasuredThrow") && starter.HasSkill("Throwing_RecoveringStep")
                    && !starter.HasSkill(DrivingChild) && !starter.HasSkill(SplashChild));
                yield return ThrowingNaturalEarnPoint();
            }
            int firstPoint=Player.GetStatValue("SP");
            var progress=Player.GetPart<ConnectedSpreadProgressPart>();
            Check("hurler_first_point",firstPoint==1 && Player.GetStatValue("Level")==2 && progress?.Awards==15 && !Player.GetPart<SkillsPart>().HasSkill(DrivingChild) && !Player.GetPart<SkillsPart>().HasSkill(SplashChild));
            Require(firstPoint==1,"the comparison has one actual finite unspent point");
            _observations.Add(new{phase="hurler-earned-point",tick=Tick,level=Player.GetStatValue("Level"),experience=Player.GetStatValue("Experience"),
                sp=firstPoint,awards=progress?.Awards,paid=NaturalActions,gear=Gear(Player),sources=_connectedGrainIds,crate=_connectedCrateId,dryCrop=_connectedDryId});
            yield return HurlerFindHeavy();
            yield return HurlerBuyMedicine();
            yield return TravelSurface("Overworld.13.12.0");
            var skills=Player.GetPart<SkillsPart>();
            int tick=Tick,energy=Energy,purse=TradeSystem.GetDrams(Player);
            string gear=Gear(Player),stats=Stats(Player),earnedSkills=WetHurlerSkills();
            var heavy=HurlerHeavyPack().Select(i=>new{i.ID,i.BlueprintName,weight=HandlingService.GetWeight(i)}).ToArray();
            var tonics=Player.GetPart<InventoryPart>().Objects.Where(i=>i.GetPart<TonicPart>()?.HasThrowablePayload()==true && Owns(Player,i))
                .Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            var rows=new[]{DrivingChild,SplashChild}.Select(n=>new{child=n,power=SkillPurchaseEligibility.Evaluate(Player,n)}).ToArray();
            Require(rows.All(r=>r.power.Succeeded && r.power.Cost==1 && r.power.SpBefore==1),"both offered child powers have their real parent and cost one earned point");
            yield return HurlerRetainSource("unspent-first-point");
            var info=SaveGameService.GetSaveInfo("Quick");
            Check("hurler_unspent_fork",Zone.ZoneID=="Overworld.13.12.0" && Manager.Exploration.DispositionFor(Zone.ZoneID)==2
                && !skills.HasSkill(DrivingChild) && !skills.HasSkill(SplashChild) && _checkpointHash!=null);
            _observations.Add(new{phase="hurler-unspent-fork",zone=Zone.ZoneID,at=Zone.GetEntityPosition(Player).ToString(),game=info.GameID,
                tick,energy,purse,level=Player.GetStatValue("Level"),banked=Player.GetStatValue("SP"),gear,stats,heavy,tonics,
                checkpoint=Path.GetFileName(_cutbankComparisonSave),sha256=_checkpointHash,startingSkills=originSkills,earnedSkills,
                eligible=rows.Select(r=>new{r.child,r.power.Cost,r.power.SpBefore,r.power.Succeeded,parent="ThrowingSkill"}).ToArray()});
            yield return Capture("hurler-unspent-point");
            yield return HurlerBuyChild(DrivingChild,SplashChild,"driving");
            var purchased=Player;
            yield return CutbankReloadComparison();
            skills=Player.GetPart<SkillsPart>();
            Check("hurler_point_restored",!ReferenceEquals(purchased,Player) && Tick==tick && Energy==energy && TradeSystem.GetDrams(Player)==purse
                && Gear(Player)==gear && Stats(Player)==stats && WetHurlerSkills()==earnedSkills && Player.GetStatValue("SP")==1 && !skills.HasSkill(DrivingChild));
            yield return HurlerBuyChild(SplashChild,DrivingChild,"splash");
        }

        IEnumerator HurlerBuyChild(string wanted,string alternative,string label)
        {
            int tick=Tick,energy=Energy;
            yield return OpeningInspectSkill(wanted,false,true);
            var parts=Player.GetPart<SkillsPart>();
            Check("hurler_bought_"+label,parts.HasSkill(wanted) && !parts.HasSkill(alternative) && Player.GetStatValue("SP")==0 && tick==Tick && energy==Energy);
            _observations.Add(new{phase="hurler-paid-child",wanted,alternative,cost=1,sp=Player.GetStatValue("SP"),tick,skills=WetHurlerSkills(),
                heavy=HurlerHeavyPack().Select(i=>new{i.ID,i.BlueprintName,weight=HandlingService.GetWeight(i)}).ToArray(),
                remainingTonics=Packed("HealingTonic"),checkpoint=_checkpointHash});
            string forkHash=_checkpointHash,forkCopy=_cutbankComparisonSave;
            string gear=Gear(Player),skillState=OpeningSkillState(),walletStock=WetHurlerPack();
            int purse=TradeSystem.GetDrams(Player),tonics=Packed("HealingTonic");
            var slots=Player.GetPart<ActivatedAbilitiesPart>().SlotAssignments.ToArray();
            var savedPlayer=Player;
            yield return HurlerRetainSource(label+"-owned");
            string purchasedHash=_checkpointHash;
            yield return Reload(savedPlayer);
            var loaded=Player.GetPart<SkillsPart>();
            bool persisted=!ReferenceEquals(Player,savedPlayer) && loaded.HasSkill(wanted) && !loaded.HasSkill(alternative)
                && loaded.GetSkill(wanted).Rank==1 && Player.GetStatValue("SP")==0 && Gear(Player)==gear && WetHurlerPack()==walletStock
                && TradeSystem.GetDrams(Player)==purse && Packed("HealingTonic")==tonics && Tick==tick && Energy==energy
                && OpeningSkillState()==skillState && Player.GetPart<ActivatedAbilitiesPart>().SlotAssignments.SequenceEqual(slots);
            Check("hurler_"+label+"_persists",persisted);
            _observations.Add(new{phase="hurler-child-reloaded",label,wanted,alternative,persisted,checkpoint=purchasedHash,decisionCheckpoint=forkHash,
                tick,energy,purse,tonics,banked=Player.GetStatValue("SP"),heavy=HurlerHeavyPack().Select(i=>new{i.ID,i.BlueprintName}).ToArray(),slots});
            yield return Capture("hurler-"+label+"-restored");
            _cutbankComparisonSave=forkCopy; _checkpointHash=forkHash;
        }
    }
}
