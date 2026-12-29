using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

public static class CodexSecondBowlAudit
{
    const string Work = "/Users/steven/coo-verification/runs/SecondBowlPerchSale20261130";
    const string Game = "50e670c30b6d48feb82756df64bd1cbc";

    static void Check(bool ok,string why)
    {
        if(!ok) throw new InvalidOperationException(why);
    }

    public static void Verify()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets","Not the isolated project");
        var factory=new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        string rawId=null, servingId=null;
        int firstCash=-1, sellerCash=-1;
        var proof=new List<object>();
        foreach(var label in new[] {"caught","held","stocked","reloaded","bought"})
        {
            var state=SaveGameService.LoadState(Path.Combine(Work,label,Game,"Quick.sav.gz"),factory);
            var active=state.ZoneManager.ActiveZone;
            var player=state.Player;
            var carried=player.GetPart<InventoryPart>();
            var purse=TradeSystem.GetDrams(player);
            var trapZone=state.ZoneManager.CachedZones["Overworld.2.5.0"];
            var anchor=trapZone.GetReadOnlyEntities().Single(e=>e.ID=="58374").GetPart<FishStockPart>();
            Check(anchor.Capacity==7 && anchor.Available==6,"The finite catch was changed");
            var trap=trapZone.GetReadOnlyEntities().Single(e=>e.ID=="71547").GetPart<FishTrapPart>();
            Check(trap.Held==0,"The perch was collected twice or did not leave the trap");
            if(label=="caught")
            {
                Check(active==trapZone,"The actual catch should be archived in the Stump");
                var fish=carried.Objects.Single(e=>e.BlueprintName=="LakePerch");
                rawId=fish.ID;
                firstCash=purse;
                proof.Add(new {label,rawId,purse,tick=state.TurnManager.TickCount,anchor.Available,anchor.Capacity});
                continue;
            }
            Check(active.ZoneID==MorrowfastSceneRuntime.ZoneID,"Wrong recipient");
            var buyer=MorrowfastSceneRuntime.FindOwner(active,"southern-food-vendor");
            var stove=MorrowfastSceneRuntime.FindOwner(active,"inn-outdoor-stove");
            Check(buyer.GetPart<MerchantKitchenPart>()?.Stove==stove,"No exact stove bound after load");
            var stock=buyer.GetPart<InventoryPart>();
            var raw=stock.Objects.Where(e=>e.BlueprintName=="LakePerch").ToArray();
            var cooked=stock.Objects.Where(e=>e.BlueprintName=="RoastedLakePerch").ToArray();
            var (x,y)=active.GetEntityPosition(player);
            var buyerCell=active.GetEntityPosition(buyer);
            if(label=="held")
            {
                Check((x,y)==(48,20) && buyerCell==(47,20),"Buyer must wait beside the occupied stove approach");
                Check(raw.Length==1 && raw[0].ID==rawId && cooked.Length==0,"Wait changed the paid fish");
                Check(purse>firstCash && carried.Objects.All(e=>e.ID!=rawId),"The exact payment or transfer was missing");
                sellerCash=purse;
            }
            else if(label=="bought")
            {
                Check(raw.Length==0 && cooked.Length==0 && purse<sellerCash,"Purchase duplicated stock or changed no money");
                Check(carried.Objects.Single(e=>e.BlueprintName=="RoastedLakePerch").ID==servingId,"Purchased a different serving");
            }
            else
            {
                Check(raw.Length==0 && cooked.Length==1 && purse==sellerCash,"Cooking altered the ledger or duplicated food");
                Check(servingId==null || cooked[0].ID==servingId,"Continue changed the cooked serving");
                servingId=cooked[0].ID;
            }
            proof.Add(new {label,rawId,servingId,purse,x,y,merchantX=buyerCell.x,merchantY=buyerCell.y,
                tick=state.TurnManager.TickCount,anchor.Available,anchor.Capacity});
        }
        File.WriteAllText(Path.Combine(Work,"verified-native.json"),JsonConvert.SerializeObject(proof,Formatting.Indented));
    }
}
