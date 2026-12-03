using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _cartControl;
        const string CartControlIntent = "At the burned cart, try the locked strongbox without a key. Compare retreating at once with eating the traveler's dried meat before the same retreat.";
        const string CartControlLimits = "The doused seed-65 save starts at 15 HP. Contents of the locked box are verification observations. Enemies and poison act normally. The two branches replay the same archive; rolls can vary.";
        static readonly string[] CartControlChecks = { "cart_control_original", "cart_control_locked_box", "cart_control_immediate_retreat",
            "cart_control_replayed", "cart_control_food_response", "cart_control_field_retreat" };
        bool CartControlEvidence => HasYardCapture("cart-control-strongbox") && HasYardCapture("cart-control-lock-result")
            && HasYardCapture("cart-control-retreat-first") && HasYardCapture("cart-control-eat-first");
        public void InitializeCartControl(ScenarioContext context)
        {
            _cartControl=true;
            InitializeCartSetback(context,true);
        }

        Entity ControlBox => Manager.CachedZones.TryGetValue(CartZone,out var site)
            ? site.GetReadOnlyEntities().SingleOrDefault(e=>e.ID=="12338" && e.BlueprintName=="StrongBox") : null;
        bool CartOriginalBoxIntact()
        {
            var box=ControlBox;
            if(box?.GetPart<LockPart>() is not { KeyId:"iron", IsLocked:true } || box.GetPart<ContainerPart>() is not { } storage) return false;
            var tonic=storage.Contents.SingleOrDefault(i=>i.ID=="12345" && i.BlueprintName=="HealingTonic");
            var coins=storage.Contents.SingleOrDefault(i=>i.ID=="12339");
            return storage.Contents.Count==2 && tonic!=null && Units(tonic)==1 && tonic.GetPart<PhysicsPart>()?.InInventory==box
                && coins!=null && Units(coins)==6 && coins.GetPart<PhysicsPart>()?.InInventory==box;
        }

        void CartControlSample(string stage)
        {
            var box=ControlBox;
            var inArea=Zone.ZoneID==CartZone;
            _observations.Add(new { phase="cart-emergency",stage,tick=Tick,zone=Zone.ZoneID,x=At?.X,y=At?.Y,hp=Player.GetStatValue("Hitpoints"),
                poison=Player.GetEffect<PoisonedEffect>()?.Duration,confusion=Player.GetEffect<ConfusedEffect>()?.Duration,bleed=Player.GetEffect<BleedingEffect>()?.Duration,alive=CartAlive,
                dried=Packed("DriedMeat"),tonic=Packed("HealingTonic"),purse=TradeSystem.GetDrams(Player),box=box?.ID,
                locked=box?.GetPart<LockPart>()?.IsLocked,archivedBoxContents=box?.GetPart<ContainerPart>()?.Contents.Select(i=>new {i.ID,i.BlueprintName,quantity=Units(i)}).ToArray(),
                visibility=inArea && box!=null && Zone.GetEntityCell(box)?.IsVisible==true,
                visibleThreats=!CartAlive?null:Threats(Zone).Where(e=>Zone.GetEntityCell(e)?.IsVisible==true)
                    .Select(e=>new {e.ID,e.BlueprintName,distance=SpatialQuery.Distance(Zone,Player,e),hp=e.GetStatValue("Hitpoints")}).ToArray(),
                messages=MessageLog.GetRecent(9).ToArray() });
            WriteReport();
        }

        IEnumerator CartControlLoad()
        {
            _wetHurlerLoadingDeath=!CartAlive;
            yield return LoadArchivedCampaignSave(CartSources+"/doused","Quick",CartGame,CartDousedHash,CartDousedMeta);
            _wetHurlerLoadingDeath=false;
            Require(CartSourceFacts(true) && CartOriginalBoxIntact() && Packed("DriedMeat")==2,"same doused original and two dried meat after F6");
        }

        IEnumerator CartControlJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)==CartDousedHash && HashFile(HydroMetadataPath(quick))==CartDousedMeta,"title Continue on the authenticated emergency save");
            yield return Tap(Key.C);
            if(State=="AwaitingTalkDirection") yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started=true;
            _connectedOriginalDaggerId="2703";
            Check("cart_control_original",CartSourceFacts(true) && CartOriginalBoxIntact() && Packed("DriedMeat")==2 && Packed("HealingTonic")==0);
            var box=ControlBox;
            bool key=CartStock().Any(i=>i.GetPart<KeyPart>()?.KeyId=="iron");
            Require(!key && CartOriginalBoxIntact() && SpatialQuery.Distance(Zone,Player,box)<=1,"real adjacent original locked box and no carried iron key");
            yield return OpenWorldOwnerMenu(box);
            _observations.Add(new {phase="cart-strongbox-menu",tick=Tick,box=box.ID,rows=SillMenu.Select(a=>new {a.Display,a.Command,a.IsDisabled,a.DisabledReason}).ToArray()});
            yield return Capture("cart-control-strongbox");
            var unlock=SillMenu.SingleOrDefault(a=>a.Command=="Unlock" && !a.IsDisabled);
            Require(unlock!=null && !SillMenu.Any(a=>a.Command=="OpenContainer" && !a.IsDisabled),"locked box offers its actual unlock action");
            int before=Tick;
            yield return WetHurlerUntilDeath(MenuAction(unlock.Command),Player);
            if(CartAlive) yield return CloseNormal();
            _observations.Add(new {phase="cart-strongbox-native-refusal",before,after=Tick,state=State,messages=MessageLog.GetRecent(6).ToArray()});
            CartControlSample("after attempting the iron lock");
            Check("cart_control_locked_box",CartOriginalBoxIntact() && Packed("HealingTonic")==0 && TradeSystem.GetDrams(Player)==17
                && MessageLog.GetRecent(9).Any(m=>m.IndexOf("locked",StringComparison.OrdinalIgnoreCase)>=0));
            yield return Capture("cart-control-lock-result");

            // The failed interaction may have taken a turn. The movement comparisons both restart new graphs at tick 2490.
            yield return CartControlLoad();
            yield return CartControlArm(false);
            yield return CartControlLoad();
            Check("cart_control_replayed",CartSourceFacts(true) && Packed("DriedMeat")==2 && CartOriginalBoxIntact());
            yield return CartControlArm(true);
        }

        IEnumerator CartControlEat(string arm)
        {
            for(int dose=1;dose<=2 && CartAlive && Player.GetStatValue("Hitpoints")<Player.GetStat("Hitpoints").Max;dose++)
            {
                var meat=CartStock().SingleOrDefault(i=>i.ID=="2707" && i.BlueprintName=="DriedMeat");
                if(meat==null) yield break;
                Require(meat.GetPart<FoodPart>()?.Healing=="3d4" && InventorySystem.GetActions(Player,meat).Any(a=>a.Command=="Eat"&&!a.IsDisabled),
                    "the original dried meat offers ordinary healing food");
                int tick=Tick,hp=Player.GetStatValue("Hitpoints"),quantity=Packed("DriedMeat");
                var stamp=Mark("cart-food-and-native-harm-"+arm+"-"+dose);
                yield return Paid(ItemAction(meat,"Eat"),"local","cart-eat-"+arm+"-"+dose);
                var events=Window(stamp);
                _observations.Add(new {phase="cart-control-food",arm,dose,meat=meat.ID,healingDice=meat.GetPart<FoodPart>().Healing,
                    before=tick,after=Tick,hpBefore=hp,hpAfter=Player.GetStatValue("Hitpoints"),quantityBefore=quantity,quantityAfter=Packed("DriedMeat"),
                    messages=MessageLog.GetRecent(12).ToArray(),damage=events.Where(e=>e.Category=="damage" && e.Kind=="DamageDealt" && e.TargetId==Player.ID).ToArray()});
                CartControlSample(arm+" after meal "+dose);
                Require(Packed("DriedMeat")==quantity-1,"exactly one original dried meat spent per eating input");
            }
        }

        IEnumerator CartControlArm(bool field)
        {
            string label=field?"cart-control-eat-first":"cart-control-retreat-first";
            CartControlSample(label+" before");
            if(field)
            {
                yield return CartControlEat("at-cart");
                Check("cart_control_food_response",Packed("DriedMeat")<2 && CartOriginalBoxIntact());
            }
            if(CartAlive) yield return WetHurlerUntilDeath(TravelSurface(WorldMap.StartingZoneID),Player);
            bool arrived=CartAlive && Zone.ZoneID==WorldMap.StartingZoneID;
            CartControlSample(label+" arrival or casualty");
            if(!field && arrived)
            {
                // Record the value of reaching shelter without consuming food, before using the same two units there.
                yield return Capture("cart-control-before-town-meals");
                yield return CartControlEat("in-town-after-retreat");
            }
            if(CartAlive) yield return CartBank(label);
            else yield return Capture(label);
            CartControlSample(label+" final");
            Check(field?"cart_control_field_retreat":"cart_control_immediate_retreat",
                (arrived || !CartAlive) && CartOriginalBoxIntact() && TradeSystem.GetDrams(Player)==17 && Packed("HealingTonic")==0);
        }
    }
}
