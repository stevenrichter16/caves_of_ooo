using System;
using System.Collections;
using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;

namespace CavesOfOoo.Scenarios.Custom
{
    public sealed partial class SpreadDiscoveryNativePlayer
    {
        const string TineTimber = "SalvagedTimber", TineOak = "OakHaftComponent", TineRough = "FieldHaftComponent";
        Entity TineWeir => Zone.GetReadOnlyEntities().SingleOrDefault(e => e.GetPart<PlaceSiteObjectPart>() is PlaceSiteObjectPart part
            && part.Place == "Tine" && part.SiteId == "Weir");
        PlaceSiteData TineTerms => PlaceSiteCatalog.Get("Tine", "Weir");
        RepairableSiteState TineState => PlaceSites.Site("Tine", "Weir");
        int TineStakes => PlaceSiteRepairs.CarriedAmount(Player, TineTerms.Lasting.Materials.Single(m => m.Blueprint == TineOak));
        int TineTimberNeeded => 2 + Math.Max(0, 2 - TineStakes);
        Entity[] TineOwned() => Player.GetPart<InventoryPart>().Objects.Concat(Player.GetPart<InventoryPart>().GetAllEquipped())
            .Distinct().Where(i => Owns(Player, i)).ToArray();
        Entity TineHatchet => TineOwned().FirstOrDefault(i => i.BlueprintName == "Hatchet");
        string TineStock() => string.Join("|", TineOwned().Where(i => i.BlueprintName == "Hatchet" || i.BlueprintName == TineTimber
            || i.BlueprintName == TineOak || i.BlueprintName == TineRough).OrderBy(i => i.ID, StringComparer.Ordinal)
            .Select(i => i.BlueprintName + "#" + i.ID + "=" + Units(i) + (InventorySystem.IsEquipped(Player, i) ? " equipped" : " packed")));
        string TineStage() => TineState == null ? "missing" : TineState.Stage + "/" + TineState.ResolvedByMethod + "/" + TineState.ResolvedAtTurn;
        int TinePerch() => Zone.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>())
            .SelectMany(e => TradeSystem.GetTraderStock(e)).Where(i => i.BlueprintName == FishTrapPart.FishBlueprint).Sum(Units);

        IEnumerator TineReadWeir(string label)
        {
            yield return WorldAction(TineWeir, "Examine");
            yield return CutbankReadAndClose(label);
            _observations.Add(new { phase="tine-weir-reader", label, tick=Tick, owner=TineWeir.ID,
                stage=TineStage(), stock=TineStock(), reader=_readerText });
        }

        IEnumerator TineQuote(string label)
        {
            yield return OpenWorldOwnerMenu(TineWeir);
            var rows = SillMenu.Where(a => a.Name == "PlaceSiteMend" || a.Name == "PlaceSitePatch").ToArray();
            var mend = rows.SingleOrDefault(a => a.Name == "PlaceSiteMend");
            _observations.Add(new { phase="tine-weir-actual-menu", label, owner=TineWeir.ID, stage=TineStage(), tick=Tick,
                stock=TineStock(), originalLockerHaft=_peatOakHaftId, purse=TradeSystem.GetDrams(Player),
                rows=rows.Select(a => new { a.Name, a.Display, a.Command, a.Hint, a.DisabledCode, a.DisabledReason }).ToArray(),
                required=PlaceSiteRepairs.Needs(TineTerms.Lasting, Player), missing=PlaceSiteRepairs.Missing(TineTerms.Lasting, Player) });
            yield return Capture(label);
            if (label == "tine-weir-hand-quote")
                Check("tine_weir_quote", mend != null && (mend.IsDisabled
                    || mend.Command == PlaceSiteObjectPart.RepairPrefix + PlaceSiteObjectPart.LastingToken));
            yield return CloseNormal();
        }

        IEnumerator TineShop(string[] wanted)
        {
            double performance = TradeSystem.GetTradePerformance(Player);
            var traders = Zone.GetReadOnlyEntities().Where(e => e.HasPart<TraderPart>() && e.HasPart<ConversationPart>()).ToArray();
            var offers = traders.SelectMany(s => TradeSystem.GetTraderStock(s).Where(i => wanted.Contains(i.BlueprintName))
                .Select(i => new { seller=s, item=i, price=TradeSystem.GetBuyPrice(i, performance, s) }))
                .Where(o => o.price > 0).OrderBy(o => o.price).ThenBy(o => SpatialQuery.Distance(Zone, Player, o.seller)).ToArray();
            _observations.Add(new { phase="tine-local-supply", zone=Zone.ZoneID, wanted, tick=Tick, purse=TradeSystem.GetDrams(Player),
                merchants=traders.Select(s => s.ID + "/" + s.GetDisplayName()).ToArray(),
                offers=offers.Select(o => new { seller=o.seller.ID, owner=o.item.ID, o.item.BlueprintName, o.price, units=Units(o.item),
                    affordable=o.price<=TradeSystem.GetDrams(Player) }).ToArray() });
            foreach (var offer in offers)
            {
                if (offer.price > TradeSystem.GetDrams(Player)) continue;
                yield return PeatApproach(offer.seller, 150);
                if (SpatialQuery.Distance(Zone, Player, offer.seller) > 1) continue;
                if (!TradeSystem.GetTraderStock(offer.seller).Contains(offer.item)
                    || TradeSystem.GetBuyPrice(offer.item, TradeSystem.GetTradePerformance(Player), offer.seller) > TradeSystem.GetDrams(Player)) continue;
                yield return SillTrade(offer.seller, offer.item, true, "tine-buy-" + offer.item.ID);
                yield break;
            }
        }

        IEnumerator TinePublicStock(string address, int x, int y, string containerId, string itemId, string blueprint)
        {
            yield return TravelSurface(address);
            var container=Zone.GetCell(x,y).Objects.SingleOrDefault(e=>e.ID==containerId);
            var storage=container?.GetPart<ContainerPart>();
            var item=storage?.Contents.SingleOrDefault(e=>e.ID==itemId && e.BlueprintName==blueprint);
            _observations.Add(new {phase="tine-guided-container",address,x,y,containerId,itemId,blueprint,tick=Tick,
                found=item!=null, locked=container?.GetPart<LockPart>()?.IsLocked, owned=container?.HasTag("Owned")});
            if (item!=null && !container.HasTag("Owned") && !item.HasTag("Owned") && container.GetPart<LockPart>()?.IsLocked!=true)
            {
                yield return PeatApproach(container,160);
                if (PeatNear(container))
                {
                    int before=TineOwned().Where(i=>i.BlueprintName==blueprint).Sum(Units), units=Units(item);
                    var available=new TakeFromContainerCommand(container,item).Validate(new InventoryContext(Player,Zone));
                    if (available.IsValid)
                    {
                        yield return Paid(PeatTakeOnly(container,item,"tine-public-source-"+itemId),"local","tine-withdraw-public-"+blueprint);
                        Require(!storage.Contents.Contains(item) && TineOwned().Where(i=>i.BlueprintName==blueprint).Sum(Units)==before+units,
                            "ordinary withdrawal conserves the original source units in the pack");
                    }
                    else _observations.Add(new {phase="tine-guided-withdrawal-refused",itemId,available.ErrorMessage});
                }
            }
            yield return TravelSurface(TineCompositionPlan.ZoneID);
        }

        IEnumerator TinePrepare()
        {
            if (TineHatchet == null)
            {
                yield return TineShop(new[] { "Hatchet" });
                if (TineHatchet == null) yield return TinePublicStock("Overworld.10.10.0",23,14,"10173","10179","Hatchet");
            }
            if (TineHatchet != null && Packed(TineTimber) < TineTimberNeeded
                && Manager.CachedZones.TryGetValue(SoddenDistrictPlan.WorksZoneID, out var works)
                && works.GetReadOnlyEntities().Any(e => e.BlueprintName == "SoddenWorksSalvage"))
            {
                int departed=Tick;
                yield return TravelSurface(SoddenDistrictPlan.WorksZoneID);
                yield return PeatSalvageVisit("tine-return-works");
                yield return TravelSurface(TineCompositionPlan.ZoneID);
                _observations.Add(new { phase="tine-hatchet-return-to-works", departed, returned=Tick, hatchet=TineHatchet?.ID, stock=TineStock() });
            }
            if (Packed(TineTimber)<TineTimberNeeded)
                yield return TinePublicStock("Overworld.15.6.0",65,19,"23282","23283",TineTimber);
            // A currently stocked local timber or second stake competes with the
            // extra outing. Keep the two separate repair lengths when crafting.
            for (int i=0; i<3 && Packed(TineTimber)<TineTimberNeeded; i++)
            {
                int before=Packed(TineTimber);
                yield return TineShop(new[] { TineTimber });
                if (before==Packed(TineTimber)) break;
            }
            for (int i=0; i<2 && TineStakes<2 && TineHatchet!=null && Packed(TineTimber)>=2; i++)
            {
                int prior=TineStakes;
                if (Packed(TineTimber)>2)
                {
                    var timber=Player.GetPart<InventoryPart>().Objects.FirstOrDefault(e=>e.BlueprintName==TineTimber
                        && InventorySystem.GetActions(Player,e).Any(a=>a.Command=="PrepareRecipe|shape_haft" && !a.IsDisabled));
                    if (timber!=null)
                    {
                        int lengths=Packed(TineTimber);
                        yield return Paid(ItemAction(timber,"PrepareRecipe|shape_haft"),"local","tine-shape-real-field-haft");
                        Require(Packed(TineTimber)==lengths-1 && TineStakes==prior+1,"one carried timber produced one sound field stake");
                    }
                }
                if (prior==TineStakes) yield return TineShop(new[] { TineOak, TineRough });
                if (prior==TineStakes) break;
            }
            if (TineHatchet != null && InventorySystem.IsEquipped(Player,TineHatchet) && Packed("Hatchet")==0)
            {
                var tool=TineHatchet;
                yield return ItemAction(tool,"unequip"); yield return CloseNormal();
                Require(Packed("Hatchet")>0 && Owns(Player,tool),"hand repair requires its hatchet in the carried list");
            }
        }

        string TineFishStock() => string.Join("|", Zone.GetReadOnlyEntities().Where(s=>s.HasPart<TraderPart>())
            .SelectMany(s=>TradeSystem.GetTraderStock(s).Where(i=>i.BlueprintName==FishTrapPart.FishBlueprint)
                .Select(i=>s.ID+"/"+s.GetDisplayName()+" "+i.ID+" x"+Units(i))).OrderBy(row=>row,StringComparer.Ordinal));

        IEnumerator TineNearbyFishOffer()
        {
            var vendor=Zone.GetReadOnlyEntities().Where(s=>s.HasPart<TraderPart>() && s.HasPart<ConversationPart>()
                && TradeSystem.GetTraderStock(s).Any(i=>i.BlueprintName==FishTrapPart.FishBlueprint))
                .OrderBy(s=>SpatialQuery.Distance(Zone,Player,s)).FirstOrDefault();
            if(vendor==null) yield break;
            var route=PathTo(c=>SpatialQuery.DistanceToCell(Zone,vendor,c.X,c.Y)<=1);
            if(!PeatNear(vendor) && (route==null || route.Count>12)) yield break;
            yield return PeatApproach(vendor,16);
            _observations.Add(new {phase="tine-fish-counter-approach",seller=vendor.ID,tick=Tick,distance=SpatialQuery.Distance(Zone,Player,vendor),reason=_peatWalkStop});
            if(!PeatNear(vendor)) yield break;
            yield return OpenWorldOwnerMenu(vendor);
            if(!SillMenu.Any(a=>a.Command=="Chat" && !a.IsDisabled)) { yield return CloseNormal(); yield break; }
            yield return MenuAction("Chat");
            if(ConversationManager.IsActive && ConversationManager.VisibleChoices.Count(c=>c.Actions?.Any(a=>a.Key=="StartTrade")==true)==1)
            {
                yield return Choice(c=>c.Actions?.Any(a=>a.Key=="StartTrade")==true);
                if(State=="TradeOpen")
                {
                    var rows=(IList)Field(_input.TradeUI,"_leftRows");
                    var fish=rows.Cast<object>().Select(row=>Field(row,"Item") as Entity)
                        .FirstOrDefault(item=>item?.BlueprintName==FishTrapPart.FishBlueprint);
                    if(fish!=null)
                    {
                        _observations.Add(new {phase="tine-fish-on-actual-trade-screen",seller=vendor.ID,stock=fish.ID,units=Units(fish),
                            price=TradeSystem.GetBuyPrice(fish,TradeSystem.GetTradePerformance(Player),vendor),tick=Tick});
                        yield return Capture("tine-return-fish-for-sale");
                    }
                }
            }
            yield return CloseNormal();
        }

        IEnumerator TineHaftFieldLeg()
        {
            int departed=Tick;
            yield return TravelSurface(TineCompositionPlan.ZoneID);
            var weir=TineWeir;
            Require(weir!=null && TineState!=null,"Tine's existing physical weir and saved settlement site");
            string id=weir.ID;
            if(_peatTimberMode!=null) yield return PeatTripApproach(weir,"carry the timber to Tine's weir");
            else yield return PeatApproach(weir,160);
            Require(SpatialQuery.Distance(Zone,Player,weir)<=1,"ordinary arrival beside Tine's fishing weir");
            yield return TineReadWeir("tine-weir-hands-and-alternatives");
            int perchBefore=TinePerch();
            yield return TineQuote("tine-weir-hand-quote");
            if (PlaceSiteRepairs.Check(TineTerms,TineState,true,Player)!=null && TineState.Stage<RepairStage.StableRepair)
                yield return TinePrepare();
            weir=TineWeir;
            if(_peatTimberMode!=null) yield return PeatTripApproach(weir,"carry the timber to Tine's weir");
            else yield return PeatApproach(weir,160);
            Require(weir?.ID==id && SpatialQuery.Distance(Zone,Player,weir)<=1,"return to original weir with gathered materials");
            yield return OpenWorldOwnerMenu(weir);
            var offer=SillMenu.SingleOrDefault(a=>a.Name=="PlaceSiteMend");
            int timber=Packed(TineTimber), stakes=TineStakes;
            string initialStage=TineStage(), hatchet=TineHatchet?.ID, stock=TineStock();
            int originalBefore=string.IsNullOrEmpty(_peatOakHaftId)?0:TineOwned().Where(i=>i.ID==_peatOakHaftId).Sum(Units);
            bool repaired=offer!=null && !offer.IsDisabled;
            if (repaired)
            {
                yield return Paid(MenuAction(offer.Command),"local","tine-spend-two-lengths-and-two-stakes");
                Require(TineState.Stage==RepairStage.StableRepair && TineState.ResolvedByMethod==RepairMethodId.ManualRepair
                    && Packed(TineTimber)==timber-2 && TineStakes==stakes-2 && hatchet!=null
                    && Owns(Player,OwnerOrCarried(hatchet)), "lasting hand repair spends the quoted bill and retains the same hatchet");
            }
            else yield return CloseNormal();
            int originalAfter=string.IsNullOrEmpty(_peatOakHaftId)?0:TineOwned().Where(i=>i.ID==_peatOakHaftId).Sum(Units);
            _observations.Add(new {phase="tine-weir-field-outcome",departed, tick=Tick, originalWeir=id, repaired,
                stageBefore=initialStage, stageAfter=TineStage(), before=stock, after=TineStock(), hatchet,
                originalLockerHaft=_peatOakHaftId, originalBefore, originalAfter, originalUsed=originalBefore>originalAfter,
                offer=offer?.Display, hint=offer?.Hint, refusal=offer?.DisabledReason, missing=PlaceSiteRepairs.Missing(TineTerms.Lasting,Player)});
            bool valid=repaired || offer!=null && offer.IsDisabled && stock==TineStock() && initialStage==TineStage();
            // Reading still costs no time while the successful command's actor is
            // standing at the weir. On return the shore may be occupied.
            yield return TineReadWeir("tine-weir-result-reader");
            yield return OpenWorldOwnerMenu(TineWeir);
            yield return Capture("tine-weir-final-state"); yield return CloseNormal();
            if (repaired)
            {
                yield return TravelSurface(WorldMap.ToZoneID(14,7,0)); yield return TravelSurface(TineCompositionPlan.ZoneID);
                weir=TineWeir;
                Require(weir?.ID==id && TineState.Stage==RepairStage.StableRepair,"the same hand-mended weir survived departure and return");
                yield return PeatApproach(weir,160);
                _observations.Add(new {phase="tine-real-return",tick=Tick,perchBefore,perchAfter=TinePerch(),fishStock=TineFishStock(),
                    weir=id,stage=TineStage(),approach=_peatWalkStop,distance=SpatialQuery.Distance(Zone,Player,weir),
                    player=Zone.GetEntityPosition(Player).ToString(),atWeir=Zone.GetEntityPosition(weir).ToString(),visible=Zone.GetEntityCell(weir).IsVisible});
                yield return Capture("tine-weir-return-view");
                yield return TineNearbyFishOffer();
            }
            string finalFish=TineFishStock();
            var previous=Player; string gear=Gear(Player),finalStock=TineStock(),stage=TineStage(); int tick=Tick,energy=Energy;
            yield return CutbankSave("tine-weir-field");
            string metadata=Path.ChangeExtension(Path.ChangeExtension(SaveFile(),null),".json");
            string archived=Path.ChangeExtension(Path.ChangeExtension(_cutbankComparisonSave,null),".json");
            File.Copy(metadata,archived,false);
            yield return Reload(previous);
            Check("tine_weir_field_result",valid && Player!=previous && TineWeir?.ID==id && stage==TineStage()
                && finalStock==TineStock() && finalFish==TineFishStock() && gear==Gear(Player) && Tick==tick && Energy==energy && HashFile(SaveFile())==_checkpointHash);
            _observations.Add(new {phase="tine-native-f5-f6",tick,zone=Zone.ZoneID,weir=id,repaired,stage,stock=finalStock,fishStock=finalFish,
                sha256=_checkpointHash,save=Path.GetFileName(_cutbankComparisonSave),metadata=Path.GetFileName(archived),metadataHash=HashFile(archived)});
            WriteReport();
        }
    }
}
