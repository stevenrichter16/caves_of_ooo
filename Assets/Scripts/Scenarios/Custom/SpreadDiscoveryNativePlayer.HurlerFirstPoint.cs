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
        bool _wetHurlerFirstPoint;
        const string DrivingChild="Throwing_DrivingThrow", SplashChild="Throwing_FocusedSplash";
        const string HurlerPointIntent="Earn one unspent point as the original seed 29 Hurler, look for a lawful heavy throwable, save on arrival at the wet crossing and compare both one-point purchases in the native Field Manual.";
        const string HurlerPointLimits="Guided finite-source progression and a matched F5/F6 purchase comparison. Stock is inspected in visited locations only. An offered skill, successful purchase, and an available item do not by themselves establish a tactical payoff.";
        static readonly string[] HurlerPointChecks = {"ordinary_start","hurler_starts_uninvested","throwing_natural_finite_sources","hurler_first_point","hurler_unspent_fork","hurler_bought_driving","hurler_point_restored","hurler_bought_splash"};
        bool HurlerPointEvidence => new[]{"hurler-unspent-point","opening-skill-"+DrivingChild,"hurler-driving-owned","opening-skill-"+SplashChild,"hurler-splash-owned"}.All(HasYardCapture);

        public void InitializeWetHurlerFirstPoint(ScenarioContext context)
        {
            _wetHurlerFirstPoint=true;
            _openingExpectedSeed=29;
            _throwingNaturalSeed=29; // Geometry of the existing real cellar walk.
            Initialize(context,connectedBuild:"hurler");
        }

        bool HurlerHeavy(Entity item) => item!=null && HandlingService.GetWeight(item)>=8 && ThrowingRules.IsPhysical(item)
            && HandlingService.CanThrow(Player,item,out _);

        Entity[] HurlerHeavyPack()=>Player.GetPart<InventoryPart>().Objects.Concat(Player.GetPart<InventoryPart>().EquippedItems.Values)
            .Distinct().Where(i=>Owns(Player,i) && HurlerHeavy(i)).OrderBy(i=>i.ID).ToArray();

        IEnumerator HurlerProgressWalk(Func<Cell,bool> goal,int budget)
        {
            for(int i=0;i<budget;i++)
            {
                Require(At!=null && Player.GetStatValue("Hitpoints")>0,"the traveling Hurler is still standing");
                if(goal(At))yield break;
                var cautious=PathTo(goal);
                var path=cautious ?? PathTo(goal,clearance:0);
                var guard=Threats(Zone).Where(e=>SpatialQuery.Distance(Zone,Player,e)==1)
                    .OrderBy(e=>e.GetStatValue("Hitpoints")).ThenBy(e=>e.ID).FirstOrDefault();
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

        IEnumerator HurlerFindHeavy()
        {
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
            Check("hurler_starts_uninvested",Player.GetStatValue("SP")==0 && Player.GetStatValue("Level")==1 &&
                starter.HasSkill("ThrowingSkill") && starter.HasSkill("Throwing_MeasuredThrow") && starter.HasSkill("Throwing_RecoveringStep")
                && !starter.HasSkill(DrivingChild) && !starter.HasSkill(SplashChild));
            yield return ThrowingNaturalEarnPoint();
            int firstPoint=Player.GetStatValue("SP");
            var progress=Player.GetPart<ConnectedSpreadProgressPart>();
            Check("hurler_first_point",firstPoint==1 && Player.GetStatValue("Level")==2 && progress?.Awards==15 && WetHurlerSkills()==originSkills);
            Require(firstPoint==1,"the comparison has one actual finite unspent point");
            _observations.Add(new{phase="hurler-earned-point",tick=Tick,level=Player.GetStatValue("Level"),experience=Player.GetStatValue("Experience"),
                sp=firstPoint,awards=progress?.Awards,paid=NaturalActions,gear=Gear(Player),sources=_connectedGrainIds,crate=_connectedCrateId,dryCrop=_connectedDryId});
            yield return HurlerFindHeavy();
            yield return TravelSurface("Overworld.13.12.0");
            var skills=Player.GetPart<SkillsPart>();
            int tick=Tick,energy=Energy,purse=TradeSystem.GetDrams(Player);
            string gear=Gear(Player),stats=Stats(Player);
            var heavy=HurlerHeavyPack().Select(i=>new{i.ID,i.BlueprintName,weight=HandlingService.GetWeight(i)}).ToArray();
            var tonics=Player.GetPart<InventoryPart>().Objects.Where(i=>i.GetPart<TonicPart>()?.HasThrowablePayload()==true && Owns(Player,i))
                .Select(i=>new{i.ID,i.BlueprintName,units=Units(i)}).ToArray();
            var rows=new[]{DrivingChild,SplashChild}.Select(n=>new{child=n,power=SkillPurchaseEligibility.Evaluate(Player,n)}).ToArray();
            Require(rows.All(r=>r.power.Succeeded && r.power.Cost==1 && r.power.SpBefore==1),"both offered child powers have their real parent and cost one earned point");
            yield return CutbankSave("hurler-unspent-first-point");
            var info=SaveGameService.GetSaveInfo("Quick");
            string metadata=Path.ChangeExtension(Path.ChangeExtension(SaveFile(),null),".json");
            if(File.Exists(metadata))File.Copy(metadata,Path.Combine(DirectoryPath,"hurler-unspent-first-point.json"),false);
            Check("hurler_unspent_fork",Zone.ZoneID=="Overworld.13.12.0" && Manager.Exploration.DispositionFor(Zone.ZoneID)==2
                && !skills.HasSkill(DrivingChild) && !skills.HasSkill(SplashChild) && _checkpointHash!=null);
            _observations.Add(new{phase="hurler-unspent-fork",zone=Zone.ZoneID,at=Zone.GetEntityPosition(Player).ToString(),game=info.GameID,
                tick,energy,purse,level=Player.GetStatValue("Level"),banked=Player.GetStatValue("SP"),gear,stats,heavy,tonics,
                checkpoint=Path.GetFileName(_cutbankComparisonSave),sha256=_checkpointHash,
                eligible=rows.Select(r=>new{r.child,r.power.Cost,r.power.SpBefore,r.power.Succeeded,parent="ThrowingSkill"}).ToArray()});
            yield return Capture("hurler-unspent-point");
            yield return HurlerBuyChild(DrivingChild,SplashChild,"driving");
            var purchased=Player;
            yield return CutbankReloadComparison();
            skills=Player.GetPart<SkillsPart>();
            Check("hurler_point_restored",!ReferenceEquals(purchased,Player) && Tick==tick && Energy==energy && TradeSystem.GetDrams(Player)==purse
                && Gear(Player)==gear && Stats(Player)==stats && WetHurlerSkills()==originSkills && Player.GetStatValue("SP")==1 && !skills.HasSkill(DrivingChild));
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
            yield return Capture("hurler-"+label+"-owned");
        }
    }
}
