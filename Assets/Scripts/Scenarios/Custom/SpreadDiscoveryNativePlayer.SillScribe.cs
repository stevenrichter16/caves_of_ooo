using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using UnityEngine.InputSystem;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        bool _sillScribe, _sillScout;
        const string PatientId = "10070";
        const string SecondScribeId = "10202";
        const string SillIntent = "Continue from the earned wound, inspect the named scribe and his real stock, and compare treatment and retaining the dose on a return with a used book.";
        const string SillLimits = "Authenticated earlier seed-65 play supplies the starting wound, purse and inventory. Known world routes and stock observation guide a scripted player. Comparison replays select isolated copies of earned F5 bytes before native F6.";
        static readonly string[] SillFirstChecks = { "sill_earned_continue", "sill_actual_medicine_and_prices", "sill_tonic_treats_wound" };
        string[] SillScribeChecks => _sillScout ? SillFirstChecks : SillFirstChecks.Concat(new[] {
            "sill_held_medicine_return", "sill_independent_ink_paid", "sill_care_return_offer",
            "sill_spare_vial_transferred", "sill_gift_saved_and_spent", "sill_refilled_rite_used"
        }).ToArray();
        bool SillEvidenceComplete => _screenshots.Any(s => Path.GetFileName(s) == "sill-first-treatment-menu.png")
            && _screenshots.Any(s => Path.GetFileName(s) == "sill-healed-patient-page-0.png")
            && (_sillScout || _screenshots.Any(s => Path.GetFileName(s) == "sill-return-favor-menu.png"));

        public void InitializeSillScribe(ScenarioContext context, bool scout)
        {
            _sillScribe = true;
            _sillScout = scout;
            Initialize(context, connectedBuild:"duelist", fieldwork:true);
        }

        List<InventoryAction> SillMenu => (List<InventoryAction>)Field(_input.WorldActionMenuUI,"_actions");
        Entity SillPatient => Owner(PatientId);
        int SillStock(Entity seller) => TradeSystem.GetTraderStock(seller).Where(i => i.BlueprintName == "InkVial").Sum(Units);

        IEnumerator SillScribeJourney(BootMenuController boot)
        {
            Require(boot?.IsActive == true,"native Continue menu over isolated earned save");
            yield return Tap(Key.C);
            if (State == "AwaitingTalkDirection") yield return Tap(Key.Escape);
            yield return CloseNormal();
            _started = true;
            _connectedOriginalDaggerId = StartingBuildService.PrimaryHandWeapon(Player)?.ID;
            var patient = SillPatient;
            var other = Owner(SecondScribeId);
            Require(patient != null && other != null,"two distinct scribes loaded from the earned checkpoint");
            Check("sill_earned_continue",Zone.ZoneID == WorldMap.StartingZoneID && Manager.WorldSeed == 65
                && Tick == 2260 && At.X == 37 && At.Y == 9 && patient.GetStatValue("Hitpoints") == 13
                && Player.GetStatValue("Hitpoints") == 40 && Packed("HealingTonic") == 2
                && TradeSystem.GetDrams(Player) == 5 && !DevMode.Enabled);
            var stock = new[] { patient, other }.SelectMany(s => TradeSystem.GetTraderStock(s)
                .Where(i => i.BlueprintName == "InkVial").Select(i => new { scribe=s.ID, item=i.ID,
                    units=Units(i), unitPrice=TradeSystem.GetBuyPrice(i,TradeSystem.GetTradePerformance(Player),s,1),
                    postedPrice=TradeSystem.GetBuyPrice(i,TradeSystem.GetTradePerformance(Player),s) })).ToArray();
            _observations.Add(new { phase="sill-earned-stock", at=Zone.GetEntityPosition(patient).ToString(), stock,
                manifest=Manager.Exploration.Version, wet=Manager.Exploration.Entries.Where(e=>e.Family==SpreadExplorationFamily.WetCrossing).Select(e=>e.ZoneID).ToArray(),
                pack=Player.GetPart<InventoryPart>().Objects.Select(i=>new { i.ID, i.BlueprintName, units=Units(i), saleQuote=TradeSystem.GetSellPrice(i,TradeSystem.GetTradePerformance(Player),other) }).ToArray() });
            yield return OpenWorldOwnerMenu(patient);
            var treat = SillMenu.Single(a => a.Command.StartsWith("TreatPatient|",StringComparison.Ordinal));
            _observations.Add(new { phase="sill-initial-interaction", patient=patient.ID,
                options=SillMenu.Select(a=>a.Display).ToArray(), purse=TradeSystem.GetDrams(Player) });
            Check("sill_actual_medicine_and_prices", treat.Display.Contains("treat") && stock.Length == 2
                && stock.Any(s=>s.scribe==PatientId && s.units==4) && stock.Any(s=>s.scribe==SecondScribeId && s.units==1)
                && stock.All(s=>s.unitPrice>TradeSystem.GetDrams(Player)) && !SillMenu.Any(a=>a.Command.StartsWith("AcceptScribeInk|",StringComparison.Ordinal)));
            yield return Capture("sill-first-treatment-menu");
            if (!_sillScout)
            {
                yield return Tap(Key.Escape); yield return CloseNormal();
                yield return CutbankSave("sill-before-treatment");
                yield return SillReturn(false);
                yield return CutbankReloadComparison();
                patient = SillPatient;
                Require(Tick==2260 && patient.GetStatValue("Hitpoints")==13 && Packed("HealingTonic")==2 && TradeSystem.GetDrams(Player)==5,"both decisions begin with the same earned purse, wound and doses");
                yield return OpenWorldOwnerMenu(patient);
                treat = SillMenu.Single(a => a.Command.StartsWith("TreatPatient|",StringComparison.Ordinal));
            }
            yield return Paid(MenuAction(treat.Command),"local","sill-treat-with-one-real-tonic");
            Check("sill_tonic_treats_wound",patient.GetStatValue("Hitpoints")==20 && Packed("HealingTonic")==1
                && Player.GetStatValue("Hitpoints")==40 && SillStock(patient)==4 && Packed("InkVial")==0);
            yield return SillMeet(patient);
            yield return WorldAction(patient,"Examine");
            yield return CutbankReadAndClose("sill-healed-patient");
            if (!_sillScout) yield return SillReturn(true);
        }

        static readonly string[] SaleBooks = { "PurifyWaterGrimoire", "KindleRiteGrimoire", "MendingRiteGrimoire", "WateringGrimoire" };
        Entity SillCarriedBook => Player.GetPart<InventoryPart>().Objects.Single(i => i.ID == _connectedBookId);

        Entity _sillReachedTrader;

        IEnumerator SillMeet(Entity resident, bool canSellElsewhere=false)
        {
            int waits=0;
            for(int step=0;step<160;step++)
            {
                yield return ConnectedDuelistDefense();
                var candidates=new[] { resident }.Concat(canSellElsewhere
                    ? Zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Merchant" && e.HasPart<ConversationPart>()
                        && e!=resident && TradeSystem.GetDrams(e)>=22).OrderBy(e=>SpatialQuery.Distance(Zone,Player,e)).ThenBy(e=>e.ID)
                    : Enumerable.Empty<Entity>()).Where(e=>e!=null && e.GetStatValue("Hitpoints")>0).ToArray();
                List<(int x,int y)> route=null;
                foreach(var candidate in candidates)
                {
                    if(SpatialQuery.Distance(Zone,Player,candidate)<=1)
                    { _sillReachedTrader=candidate; yield break; }
                    route=PathTo(c=>SpatialQuery.DistanceToCell(Zone,candidate,c.X,c.Y)<=1);
                    if(route!=null && route.Count>0)
                    {
                        if(candidate!=resident)
                            _observations.Add(new { phase="sill-alternate-customer",preferred=resident.ID,available=candidate.ID,
                                tick=Tick,from=Zone.GetEntityPosition(Player).ToString(),door=Zone.GetCell(26,2).Occupants.Select(e=>e.BlueprintName+"#"+e.ID).ToArray() });
                        break;
                    }
                }
                if(route!=null && route.Count>0)
                    yield return StepTo(route[0].x,route[0].y);
                else
                {
                    _observations.Add(new {phase="sill-occupied-approach",tick=Tick,zone=Zone.ZoneID,waits,
                        residents=candidates.Select(e=>new {e.ID,e.BlueprintName,at=Zone.GetEntityPosition(e).ToString()}).ToArray(),
                        entrance=Zone.ZoneID==WorldMap.StartingZoneID?Zone.GetCell(26,2).Occupants.Select(e=>e.BlueprintName+"#"+e.ID).ToArray():Array.Empty<string>()});
                    Require(waits++<10,"no ordinary route opens to the resident after ten actual local waits");
                    yield return Paid(Tap(Key.Period),"local","sill-wait-for-shop-approach");
                }
            }
            Require(false,"bounded walk to actual Sill resident or indexer");
        }

        IEnumerator SillTrade(Entity seller, Entity item, bool buy, string label)
        {
            Require(Zone.GetEntityCell(seller)!=null && item!=null,"real trader and merchandise remain in the current graph");
            yield return SillMeet(seller);
            yield return Chat(seller);
            yield return Choice(c=>c.Actions?.Any(a=>a.Key=="StartTrade")==true);
            Require(State=="TradeOpen","ordinary trade screen for the selected supplier");
            if (!buy) yield return Tap(Key.Tab);
            string side=buy?"_left":"_right";
            var rows=(IList)Field(_input.TradeUI,side+"Rows");
            int index=-1;
            for(int i=0;i<rows.Count;i++) if(ReferenceEquals(Field(rows[i],"Item"),item)) index=i;
            Require(index>=0,"the selected item appears as a physical row on the chosen side");
            for(int i=0;(int)Field(_input.TradeUI,side+"Cursor")!=index;i++)
            {
                Require(i<100,"bounded native trader row selection");
                yield return Tap((int)Field(_input.TradeUI,side+"Cursor")<index ? Key.DownArrow : Key.UpArrow);
            }
            int purse=TradeSystem.GetDrams(Player), till=TradeSystem.GetDrams(seller);
            double perf=TradeSystem.GetTradePerformance(Player);
            int price=buy?TradeSystem.GetBuyPrice(item,perf,seller):TradeSystem.GetSellPrice(item,perf,seller);
            int prior=Packed(item.BlueprintName),units=Units(item);
            yield return Tap(Key.Enter);
            Require((bool)Field(_input.TradeUI,"_confirmActive"),"visible trade confirmation");
            yield return Capture(label);
            yield return Tap(Key.Enter);
            yield return CloseNormal();
            int change=buy?-price:price;
            Require(TradeSystem.GetDrams(Player)==purse+change && TradeSystem.GetDrams(seller)==till-change
                && Packed(item.BlueprintName)==prior+(buy?units:-units),"actual money and physical merchandise exchanged");
            _observations.Add(new {phase="sill-trade",label,zone=Zone.ZoneID,seller=seller.ID, item=item.ID,
                item.BlueprintName, buy, units, price, purseBefore=purse, purseAfter=TradeSystem.GetDrams(Player), tillBefore=till, tillAfter=TradeSystem.GetDrams(seller)});
        }

        IEnumerator SillRaiseDrams(int goal, string label)
        {
            var customer=Owner(SecondScribeId);
            Require(customer!=null,"named alternative Sill scribe is available for ordinary business");
            if(!Player.GetPart<InventoryPart>().Objects.Any(i=>SaleBooks.Take(3).Contains(i.BlueprintName)))
            {
                var chest=Owner("9986");
                var goods=chest?.GetPart<ContainerPart>()?.Contents.ToArray();
                Require(goods?.Length==3 && goods.All(i=>SaleBooks.Take(3).Contains(i.BlueprintName)),"actual original public utility book chest");
                yield return DistrictApproach(chest,120);
                yield return Paid(DistrictTakeCache(chest,goods),"local","sill-collect-public-utility-books");
                Require(goods.All(i=>Owns(Player,i)) && chest.GetPart<ContainerPart>().Contents.Count==0,"the three original books pass from village chest to pack");
            }
            for(int n=0;n<4 && TradeSystem.GetDrams(Player)<goal;n++)
            {
                yield return SillMeet(Owner(SecondScribeId),true);
                customer=_sillReachedTrader;
                int missing=goal-TradeSystem.GetDrams(Player);
                var choices=Player.GetPart<InventoryPart>().Objects.Where(i=>SaleBooks.Contains(i.BlueprintName))
                    .Select(i=>new {item=i,price=TradeSystem.GetSellPrice(i,TradeSystem.GetTradePerformance(Player),customer)})
                    .Where(o=>o.price>0 && o.price<=TradeSystem.GetDrams(customer))
                    .OrderBy(o=>o.price>=missing ? 0 : 1)
                    .ThenBy(o=>o.price>=missing ? o.price : -o.price)
                    .ThenBy(o=>Array.IndexOf(SaleBooks,o.item.BlueprintName)).ToArray();
                Require(choices.Length>0,"the seller can raise the required drams using actual utility books");
                yield return SillTrade(customer,choices[0].item,false,label+"-sale-"+n);
            }
            Require(TradeSystem.GetDrams(Player)>=goal,"posted purchase price funded by actual sales");
        }

        IEnumerator SillFindCast(string label, bool outside)
        {
            var observed=new[] {Zone.ZoneID}.Concat(Manager.CachedZones.Where(pair=>!WorldMap.IsWorldMapZoneID(pair.Key)
                && WorldMap.FromZoneID(pair.Key).z==0 && Threats(pair.Value).Length>0).Select(pair=>pair.Key)
                .OrderBy(id=>id,StringComparer.Ordinal)).Concat(new[] {"Overworld.11.14.0"}).Distinct().ToArray();
            foreach(string address in observed.Where(id=>!outside || id!=WorldMap.StartingZoneID))
            {
                yield return TravelSurface(address);
                var threats=Threats(Zone);
                bool cone=ConnectedRimeDirection(At.X,At.Y,out _,out _,out _);
                var path=cone || threats.Length==0 ? null : PathTo(c=>threats.Any(t=>SpatialQuery.DistanceToCell(Zone,t,c.X,c.Y)<=5)
                    && ConnectedRimeDirection(c.X,c.Y,out _,out _,out _));
                _observations.Add(new {phase="sill-rite-ground",label,address,at=Zone.GetEntityPosition(Player).ToString(),cone,approach=path?.Count,
                    threats=threats.Select(t=>new { t.ID, t.BlueprintName, hp=t.GetStatValue("Hitpoints"), at=Zone.GetEntityPosition(t).ToString() }).ToArray()});
                if(!cone && (path==null || path.Count==0)) continue;
                yield return ConnectedRimeCastOnHostile(label);
                yield break;
            }
            Require(false,"a physically visited surface has a lawful reachable target for the earned book");
        }

        IEnumerator SillReturn(bool care)
        {
            string branch=care?"care":"kept";
            _connectedRimeCasts=0;
            yield return SillRaiseDrams(48,branch+"-book");
            yield return TravelSurface(MarrowstyeCompositionPlan.ZoneID);
            var indexer=Zone.GetReadOnlyEntities().Single(i=>i.BlueprintName=="CurationJuniorIndexer");
            var book=TradeSystem.GetTraderStock(indexer).Single(i=>i.BlueprintName=="ShatteredRimeGrimoire");
            Require(book.GetPart<GrimoireChargePart>()?.Charges==10,"indexer has the unspent, physical rite book");
            _connectedBookId=book.ID;
            yield return SillTrade(indexer,book,true,branch+"-buy-indexed-rime");
            yield return SillFindCast(branch+"-rite-away",true);
            Require(book.GetPart<GrimoireChargePart>().Charges==9 && Packed("InkVial")==0,"earned book debited by a real rite during the outing");
            yield return TravelSurface(WorldMap.StartingZoneID);
            var patient=SillPatient;
            yield return SillMeet(patient);
            yield return WorldAction(patient,"Examine");
            yield return CutbankReadAndClose(branch+"-return-patient");
            yield return OpenWorldOwnerMenu(patient);
            var offers=SillMenu.Where(a=>a.Command.StartsWith("AcceptScribeInk|",StringComparison.Ordinal)).ToArray();
            int purse=TradeSystem.GetDrams(Player), stock=SillStock(patient);
            _observations.Add(new { phase="sill-return-interaction",branch,patient=patient.ID,book=book.ID,
                charges=book.GetPart<GrimoireChargePart>().Charges, purse, stock, tonic=Packed("HealingTonic"),
                options=SillMenu.Select(a=>new { a.Display,a.Hint,a.DisabledReason }).ToArray(), reader=_readerText });
            if(!care)
            {
                Check("sill_held_medicine_return",offers.Length==0 && Packed("HealingTonic")==2 && stock==4);
                yield return Capture("sill-kept-medicine-return-menu");
                yield return Tap(Key.Escape); yield return CloseNormal();
                var other=Owner(SecondScribeId);
                var vial=TradeSystem.GetTraderStock(other).Single(i=>i.BlueprintName=="InkVial" && Units(i)==1);
                int cost=TradeSystem.GetBuyPrice(vial,TradeSystem.GetTradePerformance(Player),other);
                yield return SillRaiseDrams(cost,"kept-ink");
                yield return SillTrade(other,vial,true,"kept-real-vial-confirmation");
                yield return Paid(ItemAction(book,GrimoireChargePart.ReinkCommand),"local","sill-paid-vial-reinks-original");
                Check("sill_independent_ink_paid",book.GetPart<GrimoireChargePart>().Charges==10 && Packed("InkVial")==0
                    && Packed("HealingTonic")==2 && SillStock(other)==0 && SillStock(patient)==4);
                yield break;
            }
            Check("sill_care_return_offer",offers.Length==1 && Packed("HealingTonic")==1 && stock==4
                && NormalizeText(_readerText).IndexOf("medicine",StringComparison.OrdinalIgnoreCase)>=0);
            Require(offers.Length==1,"one personal offer for this returning healer");
            yield return Capture("sill-return-favor-menu");
            yield return Paid(MenuAction(offers[0].Command),"local","sill-accept-kessets-own-ink");
            Check("sill_spare_vial_transferred",TradeSystem.GetDrams(Player)==purse && SillStock(patient)==stock-1
                && Packed("InkVial")==1 && book.GetPart<GrimoireChargePart>().Charges==9 && Packed("HealingTonic")==1);
            var gift=Player.GetPart<InventoryPart>().Objects.Single(i=>i.BlueprintName=="InkVial");
            string giftId=gift.ID;
            yield return Tap(Key.F5); yield return Settled();
            Require(MessageLog.GetLast()=="Game saved.","ordinary F5 with the handed-over vial still in the pack");
            yield return Reload(Player);
            book=SillCarriedBook;
            Require(Owns(Player,OwnerOrCarried(giftId)) && SillStock(SillPatient)==stock-1 && book.GetPart<GrimoireChargePart>().Charges==9,"real F6 restores the committed transfer with the book still spent");
            yield return SillMeet(SillPatient);
            yield return OpenWorldOwnerMenu(SillPatient);
            Require(!SillMenu.Any(a=>a.Command.StartsWith("AcceptScribeInk|",StringComparison.Ordinal)),"reloading the spent favor cannot offer a duplicate");
            yield return Tap(Key.Escape); yield return CloseNormal();
            yield return Paid(ItemAction(book,GrimoireChargePart.ReinkCommand),"local","sill-spend-the-given-ink-on-original-book");
            Check("sill_gift_saved_and_spent",book.GetPart<GrimoireChargePart>().Charges==10 && Packed("InkVial")==0
                && SillStock(SillPatient)==3 && TradeSystem.GetDrams(Player)==purse);
            yield return SillFindCast("sill-refilled-rite",false);
            Check("sill_refilled_rite_used",book.GetPart<GrimoireChargePart>().Charges==9 && Packed("InkVial")==0 && _connectedRimeCasts==2);
        }
    }
}
