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
        const string CartZone = "Overworld.10.11.0", CartId = "12336", CartGame = "c6079358f8fc4e4d83fd8416612932e3";
        const string CartSources = "Docs/DesignLab/evidence/2026-12-03-cart-setback";
        const string CartColdHash = "c1a1ea0bbdbbcb47f8de5d35b7161e2aa4cc1b15fd9251112767e579e3290413";
        const string CartColdMeta = "2b30355ecdb19f5ea329f17f3df9bcb7d2fec506a5f42524f6472b0b2c774c05";
        const string CartDousedHash = "fbbde976b8d66adcffe21b591b464479a7fc936a485bb5702630f7a036c411a9";
        const string CartDousedMeta = "58d6b0b6c20ebecb28509d5da085c75b181095a6c6860640e5c82269b72b2220";
        const string CartBinding = "LeatherBindingComponent", CartOffcut = "CuredLeatherOffcut";
        const string CartSetbackIntent = "Compare cutting the fallen cart's loose harness before lighting it with losing the leather to its fire. Test what can still be made or obtained.";
        const string CartSetbackLimits = "Guided native inputs begin beside one real cart from an archived seed-65 journey. The two timings replay the same cold save. A separate recovery uses its archived doused branch. Wildlife and combat rolls remain live; towns and stock leads are known to the driver.";
        bool _cartSetback, _cartFallback, _cartDidWork;
        string[] CartSetbackChecks => _cartFallback
            ? new[] { "cart_authenticated_start", "cart_post_loss_reader", "cart_replacement_search", "cart_recovery_outcome" }
            : new[] { "cart_authenticated_start", "cart_trim_banked", "cart_trim_fire_outcome", "cart_cold_replay", "cart_burned_harness", "cart_fire_recovery_outcome" };
        bool CartSetbackEvidence => _cartFallback ? HasYardCapture("cart-doused-reader-page-0") && HasYardCapture("cart-replacement-outcome")
            : HasYardCapture("cart-cut-choice") && HasYardCapture("cart-trim-saved") && HasYardCapture("cart-loss-reader-page-0")
                && HasYardCapture("cart-trim-fire-outcome") && HasYardCapture("cart-burn-fire-outcome");

        public void InitializeCartSetback(ScenarioContext context, bool fallback = false)
        {
            _cartSetback = true;
            _cartFallback = fallback;
            _openingExpectedSeed = 65;
            Initialize(context, connectedBuild: "duelist");
        }

        Entity ActualCart => Manager.CachedZones.TryGetValue(CartZone, out var original)
            ? original.GetReadOnlyEntities().SingleOrDefault(e => e.ID == CartId && e.BlueprintName == "OverturnedCart") : null;
        Entity[] CartStock()
        {
            var pack = Player.GetPart<InventoryPart>();
            return pack.Objects.Concat(pack.GetAllEquipped()).Distinct().Where(i => Owns(Player,i)).OrderBy(i => i.ID).ToArray();
        }
        Entity CartFlask => CartStock().SingleOrDefault(i => i.ID == "9873");
        bool CartAlive => !WetHurlerDead(Player) && At != null;

        string CartGoods()
        {
            if (!Manager.CachedZones.TryGetValue(CartZone, out var origin)) return null;
            return string.Join(";", new[] { "12333", "12337", "12338", "12390" }.Select(id =>
            {
                var item = origin.GetReadOnlyEntities().SingleOrDefault(e => e.ID==id);
                return item == null ? id+" missing" : id+"="+item.BlueprintName+" "+string.Join(",",
                    item.GetPart<ContainerPart>()?.Contents.Select(i=>i.ID+":"+i.BlueprintName+":"+Units(i)) ?? Enumerable.Empty<string>());
            }));
        }

        void ObserveCart(string stage)
        {
            var cart = ActualCart;
            var harness = cart?.GetPart<CartHarnessPart>();
            _observations.Add(new { phase="fallen-cart",stage,tick=Tick,player=Player.ID,zone=Zone.ZoneID,x=At?.X,y=At?.Y,
                hp=Player.GetStatValue("Hitpoints"), bleeding=Player.GetEffect<BleedingEffect>()?.Duration,
                poison=Player.GetEffect<PoisonedEffect>()?.Duration, alive=CartAlive,drams=TradeSystem.GetDrams(Player),
                cart=cart?.ID,cut=harness?.Cut,charred=harness?.Charred,structuralHP=cart?.GetPart<DestructiblePart>()?.HP,
                burning=cart?.GetEffect<BurningEffect>()?.Duration,goods=CartGoods(),
                inventory=CartStock().Select(i=>new { i.ID,i.BlueprintName,units=Units(i),equipped=i.GetPart<PhysicsPart>()?.Equipped?.ID,
                    fuel=i.GetPart<FuelPart>()?.FuelMass,liquid=i.GetPart<LiquidVesselPart>()?.LiquidId,volume=i.GetPart<LiquidVesselPart>()?.Volume }).ToArray(),
                recent=MessageLog.GetRecent(7).ToArray() });
            WriteReport();
        }

        bool CartSourceFacts(bool charred) => Manager.WorldSeed==65 && Zone.ZoneID==CartZone && Player.ID=="2699" && At?.X==61 && At.Y==2
            && Tick==(charred?2490:2470) && Player.GetStatValue("Hitpoints")== (charred?15:27) && TradeSystem.GetDrams(Player)==17
            && ActualCart?.GetPart<CartHarnessPart>() is { Cut: false } h && h.Charred==charred && ActualCart.GetPart<DestructiblePart>().HP==(charred?10:12)
            && CartStock().Any(i=>i.ID=="9881" && i.BlueprintName=="RawMeat") && CartStock().Any(i=>i.ID=="2703" && i.BlueprintName=="Dagger")
            && CartFlask?.GetPart<LiquidVesselPart>()?.Volume==(charred?11:12) && !DevMode.Enabled;

        IEnumerator CartSetbackJourney(BootMenuController boot)
        {
            string quick=Path.Combine(_ownedRoot,CartGame,"Quick.sav.gz");
            Require(boot?.IsActive==true && SaveGameService.SaveRootOverride==_ownedRoot && SaveGameService.FlushPendingSaves()
                && File.Exists(Path.Combine(UnityEngine.Application.dataPath,"..",".design-lab-verification"))
                && HashFile(quick)==(_cartFallback?CartDousedHash:CartColdHash)
                && HashFile(HydroMetadataPath(quick))==(_cartFallback?CartDousedMeta:CartColdMeta), "marked isolated Continue with the exact archived cart pair");
            yield return Tap(Key.C);
            if(State=="AwaitingTalkDirection") yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started=true;
            _connectedOriginalDaggerId="2703";
            bool authentic=CartSourceFacts(_cartFallback);
            ObserveCart("ordinary Continue");
            Check("cart_authenticated_start", authentic);
            Require(authentic,"original cart, buyer, meat, flask and harness history survived Continue");

            if(_cartFallback) { yield return CartReplacement(); yield break; }
            string cargo=CartGoods();
            yield return CartWork("CutCartHarness|",null,"cart-cut-choice");
            bool trimmed = CartAlive && _cartDidWork && ActualCart.GetPart<CartHarnessPart>().Cut && Packed(CartOffcut)==1 && CartGoods()==cargo;
            if(trimmed)
            {
                // The offcut is a bankable result even if an opponent kills the traveler while cooking.
                yield return CartBank("cart-trim-saved");
                trimmed = ActualCart.GetPart<CartHarnessPart>().Cut && Packed(CartOffcut)==1 && CartGoods()==cargo;
            }
            Check("cart_trim_banked",trimmed);
            if(trimmed) yield return CartFireArm(true,cargo);
            else { ObserveCart("cut unavailable or traveler fell"); yield return Capture("cart-trim-fire-outcome"); Check("cart_trim_fire_outcome",false); }

            _wetHurlerLoadingDeath=!CartAlive;
            yield return LoadArchivedCampaignSave(CartSources+"/cold","Quick",CartGame,CartColdHash,CartColdMeta);
            _wetHurlerLoadingDeath=false;
            Check("cart_cold_replay",CartSourceFacts(false) && CartGoods()==cargo);
            Require(CartSourceFacts(false),"original matched cold start for lighting first");
            yield return CartFireArm(false,cargo);
        }

        IEnumerator CartBank(string label)
        {
            string inventory=string.Join("|",CartStock().Select(i=>i.ID+":"+Units(i)+":"+i.GetPart<PhysicsPart>()?.Equipped?.ID));
            string cargo=CartGoods();
            int tick=Tick,hp=Player.GetStatValue("Hitpoints"),wallet=TradeSystem.GetDrams(Player),water=CartFlask.GetPart<LiquidVesselPart>().Volume;
            var cart=ActualCart; bool? cut=cart?.GetPart<CartHarnessPart>()?.Cut,charred=cart?.GetPart<CartHarnessPart>()?.Charred;
            int? structure=cart?.GetPart<DestructiblePart>()?.HP,burn=cart?.GetEffect<BurningEffect>()?.Duration;
            yield return CutbankSave();
            string copy=CopyEarnedCheckpoint(label), meta=HydroMetadataPath(copy);
            File.Copy(HydroMetadataPath(SaveFile()),meta,false);
            string sha=HashFile(copy),metasha=HashFile(meta);
            var oldPlayer=Player;
            yield return Reload(oldPlayer);
            Require(!ReferenceEquals(Player,oldPlayer) && HashFile(SaveFile())==sha && HashFile(HydroMetadataPath(SaveFile()))==metasha
                && Tick==tick && hp==Player.GetStatValue("Hitpoints") && wallet==TradeSystem.GetDrams(Player) && CartGoods()==cargo
                && water==CartFlask.GetPart<LiquidVesselPart>().Volume && ActualCart?.GetPart<CartHarnessPart>()?.Cut==cut
                && ActualCart?.GetPart<CartHarnessPart>()?.Charred==charred && ActualCart?.GetPart<DestructiblePart>()?.HP==structure
                && ActualCart?.GetEffect<BurningEffect>()?.Duration==burn
                && inventory==string.Join("|",CartStock().Select(i=>i.ID+":"+Units(i)+":"+i.GetPart<PhysicsPart>()?.Equipped?.ID)), "cart checkpoint and actual cold-loaded player, cargo and materials");
            _observations.Add(new {phase="cart-f5-f6",label,tick,hp,sha,metasha,save=Path.GetFileName(copy),metadata=Path.GetFileName(meta)});
            ObserveCart(label);
            yield return Capture(label);
        }

        IEnumerator CartWork(string prefix,string group,string label)
        {
            _cartDidWork=false;
            var cart=ActualCart;
            if(!CartAlive || cart==null || Zone.GetEntityCell(cart)==null || SpatialQuery.Distance(Zone,Player,cart)>1) yield break;
            yield return OpenWorldOwnerMenu(cart);
            if(!SillMenu.Any(a=>a.Command.StartsWith(prefix,StringComparison.Ordinal)) && group!=null
                && SillMenu.Any(a=>a.Command==WorldInteractionSystem.ToolGroupPrefix+group))
                yield return MenuAction(WorldInteractionSystem.ToolGroupPrefix+group);
            var row=SillMenu.FirstOrDefault(a=>!a.IsDisabled && a.Command.StartsWith(prefix,StringComparison.Ordinal)
                && (prefix!="TouchTorch|" || a.Command.Contains("|"+CartId+"|")));
            _observations.Add(new {phase="cart-native-menu",label,tick=Tick,cart=cart.ID,rows=SillMenu.Select(a=>new {a.Display,a.Command,a.Hint,a.DisabledReason,source=a.Via?.ID}).ToArray()});
            yield return Capture(label);
            if(row==null) { yield return Tap(Key.Escape); yield return CloseNormal(); yield break; }
            yield return Paid(MenuAction(row.Command),"local",label);
            _cartDidWork=true;
            ObserveCart(label+" after action");
        }

        IEnumerator CartRead(string label,string phrase)
        {
            yield return WorldAction(ActualCart,"Examine");
            yield return CutbankReadAndClose(label);
            Require(_readerText.IndexOf(phrase,StringComparison.OrdinalIgnoreCase)>=0,"original cart reader reports "+phrase);
        }

        IEnumerator CartFireArm(bool cut,string cargo)
        {
            string arm=cut?"trim":"burn";
            var torch=CartStock().Single(i=>i.BlueprintName=="Torch");
            if(torch.GetPart<PhysicsPart>().Equipped!=Player)
            {
                yield return ItemAction(torch,"equip_auto");
                if(Field(_input.InventoryUI,"_displaceConfirm")!=null) yield return Tap(Key.Enter);
                yield return CloseNormal();
            }
            Require(torch.GetPart<PhysicsPart>().Equipped==Player,"equip the actual lit torch for contact");
            var sourceMeat=CartStock().Single(i=>i.ID=="9881");
            yield return CartWork("TouchTorch|",ToolGroups.Ignite,"cart-"+arm+"-ignition");
            bool lit=ActualCart?.HasEffect<BurningEffect>()==true && ActualCart.GetPart<CartHarnessPart>().Charred;
            if(!cut)
            {
                bool lost=CartAlive && lit && !ActualCart.GetPart<CartHarnessPart>().Cut && Packed(CartOffcut)==0;
                if(lost)
                {
                    yield return CartRead("cart-loss-reader","burned through");
                    yield return OpenWorldOwnerMenu(ActualCart);
                    lost=!SillMenu.Any(a=>a.Command.StartsWith("CutCartHarness|",StringComparison.Ordinal));
                    yield return Tap(Key.Escape); yield return CloseNormal();
                }
                Check("cart_burned_harness",lost);
            }

            bool produced=false,doused=false;
            if(CartAlive && lit)
            {
                yield return CartWork("CookAt|"+CartZone+"|62|2|"+CartId,ToolGroups.Cook,"cart-"+arm+"-cook");
                produced=_cartDidWork && !Owns(Player,sourceMeat) && Packed("RawMeat")==0 && Packed("CookedMeat")==1;
                if(CartAlive && ActualCart?.HasEffect<BurningEffect>()==true && Player.GetStatValue("Hitpoints")>0)
                {
                    int before=CartFlask.GetPart<LiquidVesselPart>().Volume;
                    yield return CartWork("DouseWorld|"+CartId,ToolGroups.Extinguish,"cart-"+arm+"-douse");
                    doused=CartAlive && _cartDidWork && CartFlask?.GetPart<LiquidVesselPart>()?.Volume==before-1 && ActualCart!=null && !ActualCart.HasEffect<BurningEffect>();
                }
            }
            if(CartAlive && cut && produced && Packed(CartOffcut)==1)
            {
                // Leave contact before the extra paid crafting turn, as on the archived binding trip.
                yield return WetHurlerUntilDeath(TravelSurface(WorldMap.StartingZoneID),Player);
                if(CartAlive) yield return CartMakeBinding(CartStock().Single(i=>i.BlueprintName==CartOffcut));
            }
            bool alive=CartAlive;
            _observations.Add(new {phase="cart-fire-arm",arm,sourceMeat=sourceMeat.ID,lit,produced,doused,alive,tick=Tick,
                securedAtEarlierSave=cut, binding=Packed(CartBinding),unchangedOtherCargo=CartGoods()==cargo});
            ObserveCart(arm+" final");
            if(alive) yield return CartBank("cart-"+arm+"-fire-outcome");
            else yield return Capture("cart-"+arm+"-fire-outcome");
            Check(cut?"cart_trim_fire_outcome":"cart_fire_recovery_outcome",lit && CartGoods()==cargo && (produced || !alive));
        }

        IEnumerator CartMakeBinding(Entity leather)
        {
            var action=InventorySystem.GetActions(Player,leather).FirstOrDefault(a=>!a.IsDisabled && a.Command.StartsWith("MaterialProcess|cut_binding|", StringComparison.Ordinal));
            _observations.Add(new {phase="cart-material-choices",item=leather.ID,choices=InventorySystem.GetActions(Player,leather).Select(a=>new {a.Display,a.Command,a.DisabledReason}).ToArray()});
            if(action==null) yield break;
            yield return Paid(ItemAction(leather,"MaterialProcess|cut_binding|", matchCommandPrefix: true),"local","cart-cut-bought-or-earned-leather");
            if(CartAlive) Require(Packed(CartBinding)==1 && !Owns(Player,leather),"one binding cut from the actual leather");
        }

        IEnumerator CartBuyOne(Entity seller, Entity source, int expectedQuote)
        {
            yield return PeatApproach(seller,90);
            if(!CartAlive || !PeatNear(seller))
            {
                _observations.Add(new {phase="cart-replacement-approach-ended",seller=seller.ID,reason=_peatWalkStop,tick=Tick});
                yield break;
            }
            yield return Chat(seller);
            yield return Choice(c=>c.Actions?.Any(a=>a.Key=="StartTrade")==true);
            var ui=_input.TradeUI;
            Require(State=="TradeOpen" && ReferenceEquals(Field(ui,"_trader"),seller),"speaking to the merchant who owns the replacement");
            if(!ui.IsDealMode) yield return Tap(Key.D);
            Require(ui.IsDealMode,"native single-unit barter");
            _westBridgeStop=null;
            yield return WestBridgeMarkTradeRow(source,true,1);
            Require(_westBridgeStop==null && ui.Deal.Taking(source)==1,"one actual unit selected from the merchant's stock");
            int before=TradeSystem.GetDrams(Player),till=TradeSystem.GetDrams(seller),prior=Packed(source.BlueprintName);
            int Stock() => TradeSystem.GetTraderStock(seller).Where(i=>i.BlueprintName==source.BlueprintName).Sum(Units);
            int onShelf=Stock(),price=ui.Deal.TakeValue;
            Require(price==expectedQuote && ui.Deal.GiveValue==0 && ui.Deal.Refusal()==null,"exact single-unit cash quote is funded");
            yield return Tap(Key.O);
            Require((bool)Field(ui,"_confirmDeal") && (bool)Field(ui,"_confirmActive"),"the actual single-unit trade confirmation");
            yield return Capture("cart-sill-actual-trade");
            yield return Tap(Key.Y);
            Require(TradeSystem.GetDrams(Player)==before-price && TradeSystem.GetDrams(seller)==till+price
                && Stock()==onShelf-1 && Packed(source.BlueprintName)==prior+1,"one paid physical unit crossed the counter");
            _observations.Add(new {phase="cart-paid-single-unit",seller=seller.ID,source=source.ID,price,before,
                after=TradeSystem.GetDrams(Player),tillBefore=till,tillAfter=TradeSystem.GetDrams(seller),stockBefore=onShelf,
                stockAfter=Stock(),carried=CartStock().Where(i=>i.BlueprintName==source.BlueprintName).Select(i=>new { i.ID,units=Units(i) }).ToArray()});
            yield return CloseNormal();
        }

        IEnumerator CartReplacement()
        {
            string cargo=CartGoods();
            yield return CartRead("cart-doused-reader","burned through");
            // On 15 HP the atlas leaves contact on the first movement input. The two-step northern boundary is another walk.
            Check("cart_post_loss_reader",CartSourceFacts(true) && Packed(CartOffcut)==0);
            yield return WetHurlerUntilDeath(TravelSurface(WorldMap.StartingZoneID),Player);
            bool inspected=false, acquired=false, affordable=false;
            if(CartAlive)
            {
                double perf=TradeSystem.GetTradePerformance(Player);
                var choices=Zone.GetReadOnlyEntities().Where(s=>s.HasPart<TraderPart>() && s.HasPart<ConversationPart>())
                    .SelectMany(s=>TradeSystem.GetTraderStock(s).Where(i=>i.BlueprintName==CartBinding || i.BlueprintName==CartOffcut)
                        .Select(i=>new {seller=s,item=i,quote=TradeSystem.GetBuyPrice(i,perf,s,1),whole=TradeSystem.GetBuyPrice(i,perf,s)}))
                    .OrderBy(o=>o.quote).ThenBy(o=>SpatialQuery.Distance(Zone,Player,o.seller)).ToArray();
                inspected=Zone.ZoneID==WorldMap.StartingZoneID;
                _observations.Add(new {phase="cart-sill-stock",tick=Tick,drams=TradeSystem.GetDrams(Player),offers=choices.Select(o=>new {seller=o.seller.ID,item=o.item.ID,o.item.BlueprintName,o.quote,o.whole,units=Units(o.item)}).ToArray()});
                var offer=choices.FirstOrDefault(o=>o.quote<=TradeSystem.GetDrams(Player));
                if(offer!=null)
                {
                    affordable=true;
                    yield return WetHurlerUntilDeath(CartBuyOne(offer.seller,offer.item,offer.quote),Player);
                    var bought=CartStock().SingleOrDefault(i=>i.BlueprintName==CartOffcut);
                    if(CartAlive && bought!=null) yield return CartMakeBinding(bought);
                    acquired=CartAlive && Packed(CartBinding)>0;
                }
            }
            Check("cart_replacement_search",inspected || !CartAlive);
            _observations.Add(new {phase="cart-sill-recovery",acquired,inspected,alive=CartAlive,originalCartStillBurned=ActualCart?.GetPart<CartHarnessPart>()?.Charred,inventoryBinding=Packed(CartBinding)});
            ObserveCart("post-loss ordinary substitution outcome");
            if(CartAlive) yield return CartBank("cart-replacement-outcome");
            else yield return Capture("cart-replacement-outcome");
            Check("cart_recovery_outcome",(!CartAlive || inspected && (!affordable || acquired || (!string.IsNullOrEmpty(_peatWalkStop) && _peatWalkStop!="adjacent"))) && ActualCart?.GetPart<CartHarnessPart>()?.Charred==true && CartGoods()==cargo);
        }
    }
}
