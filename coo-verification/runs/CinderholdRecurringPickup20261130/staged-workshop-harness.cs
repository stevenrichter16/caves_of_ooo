using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;

public static class CodexDailyMossAudit
{
    const string Work = "/Users/steven/coo-verification/runs/CinderholdRecurringPickup20261130";
    const string Old = "/Users/steven/coo-verification/runs/CinderholdPorterSale20261130/fixture/";
    const string Game = "c6079358f8fc4e4d83fd8416612932e3";
    const string Town = "Overworld.6.6.0";

    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static EntityFactory Factory()
    {
        Check(Application.isBatchMode && Application.dataPath == "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets",
            "Wrong project");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        return factory;
    }

    public static void Build()
    {
        var factory = Factory();
        var source = Path.Combine(Old, Game);
        var state = SaveGameService.LoadState(Path.Combine(source, "Quick.sav.gz"),factory);
        var zone = state.ZoneManager.ActiveZone;
        Check(zone.ZoneID == Town && state.TurnManager.TickCount == 7290,"Old pickup control missing");
        var buyer = zone.GetReadOnlyEntities().Single(e=>e.ID=="33101");
        var order = buyer.GetPart<MerchantPickupPart>();
        var box = zone.GetReadOnlyEntities().Single(e=>e.ID=="33206");
        var original = box.GetPart<ContainerPart>().Contents.Single();
        Check(original.ID=="30805" && original.BlueprintName=="FireMoss" && original.GetPart<StackerPart>().StackCount==3
            && order.ScheduleBox==null && order.Revision==0,"Old save should keep normal pickup defaults");
        var second = original.GetPart<StackerPart>().SplitStack(2);
        Check(second != null && state.Player.GetPart<InventoryPart>().AddObject(second),"Could not split natural harvest");
        Check(zone.MoveEntity(state.Player,54,8),"Buyer approach unavailable");
        typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(state.TurnManager,8350);
        buyer.GetPart<MerchantStockPart>().LastSpecialTick = 8400 - WorldClock.DayLengthTicks;
        var folder = Path.Combine(Work,"fixture",Game);
        Directory.CreateDirectory(folder);
        var meta = JObject.Parse(File.ReadAllText(Path.Combine(source,"Quick.json")));
        meta["Turn"] = state.TurnManager.TickCount;
        File.WriteAllText(Path.Combine(folder,"Quick.json"),meta.ToString());
        File.Copy(Path.Combine(folder,"Quick.json"),Path.Combine(folder,"Quick.json.bak"),true);
        using (var file = File.Create(Path.Combine(folder,"Quick.sav.gz")))
        using (var gzip = new GZipStream(file,CompressionMode.Compress))
            state.Save(new SaveWriter(gzip));
        File.Copy(Path.Combine(folder,"Quick.sav.gz"),Path.Combine(folder,"Quick.sav.gz.bak"),true);
        File.WriteAllText(Path.Combine(Work,"native-setup.json"), JsonConvert.SerializeObject(new {
            clock = state.TurnManager.TickCount, firstDawn=8400, secondDawn=9600, box=box.ID,
            buyer=buyer.ID, worker=order.Worker.ID, first=original.ID, second=second.ID,
            aim="U", steps = new string[0], purse=TradeSystem.GetDrams(state.Player)
        },Formatting.Indented));
        CodexCandidateBuild.Run();
    }

    public static void Verify()
    {
        var factory=Factory();
        var setup=JObject.Parse(File.ReadAllText(Path.Combine(Work,"native-setup.json")));
        var proofs=new List<object>();
        foreach (string label in new [] {"scheduled","first","refilled","second","stopped"})
        {
            var state=SaveGameService.LoadState(Path.Combine(Work,label,Game,"Quick.sav.gz"),factory);
            var zone=state.ZoneManager.ActiveZone;
            Entity Exact(string key)=>zone.GetReadOnlyEntities().Single(e=>e.ID==(string)setup[key]);
            var buyer=Exact("buyer");
            var box=Exact("box");
            var worker=Exact("worker");
            var order=buyer.GetPart<MerchantPickupPart>();
            var stock=buyer.GetPart<InventoryPart>().Objects.Where(e=>e.BlueprintName=="FireMoss").Select(e=>e.ID).ToArray();
            var contents=box.GetPart<ContainerPart>().Contents.Where(e=>e.BlueprintName=="FireMoss").Select(e=>e.ID).ToArray();
            int tick=state.TurnManager.TickCount;
            bool firstWasReceived = label is "first" or "refilled";
            bool secondWasReceived = label is "second" or "stopped";
            Check(zone.ZoneID==Town && zone.GetEntityPosition(box)==(66,12) && HeldFixtureActions.IsPlayerHeld(box),
                "Box or zone changed");
            Check(order.Worker==worker && order.Revision==(secondWasReceived ? 2 : firstWasReceived ? 1 : 0),
                "Wrong number of bookings at "+label);
            Check(label=="stopped" ? order.ScheduleId==null : order.ScheduleBox==box && order.ScheduleSeller==state.Player
                && order.NextCollectionTick==(secondWasReceived ? 10800 : firstWasReceived ? 9600 : 8400),
                "Saved schedule changed at "+label);
            if (label=="scheduled") Check(contents.Contains((string)setup["first"]) && order.Payout==0 &&
                tick<8400 && !LocalPorterReservationPart.Blocks(box),"Schedule booked before Dawn");
            if (firstWasReceived) Check(stock.Contains((string)setup["first"]) && order.Payout>0
                && order.Phase==MerchantPickupPhase.Delivered && tick>=8400 && tick<9600,
                "First dispatch or payment missing");
            if (label=="refilled") Check(contents.Contains((string)setup["second"]) &&
                !LocalPorterReservationPart.Blocks(box),"Later lot should wait in the same box");
            if (secondWasReceived) Check(stock.Contains((string)setup["second"]) && contents.Length==0 &&
                order.Phase==MerchantPickupPhase.Delivered && tick>=9600 && order.Escrow==0, "Second delivery missing");
            proofs.Add(new {label, tick, order.Phase, order.Revision, order.NextCollectionTick, order.Payout, stock, contents,
                cash=TradeSystem.GetDrams(state.Player), buyerCash=TradeSystem.GetDrams(buyer), workerCash=TradeSystem.GetDrams(worker),
                specialty=buyer.GetPart<MerchantStockPart>().Specials.Select(e=>e.GetDisplayName()).ToArray()});
        }
        var after = SaveGameService.LoadState(Path.Combine(Work,"workshop",Game,"Quick.sav.gz"),factory);
        var afterBuyer=after.ZoneManager.ActiveZone.GetReadOnlyEntities().Single(e=>e.ID==(string)setup["buyer"]);
        var afterOrder=afterBuyer.GetPart<MerchantPickupPart>();
        var remainder=afterBuyer.GetPart<InventoryPart>().Objects.Where(e=>e.BlueprintName=="FireMoss").ToArray();
        var specials=afterBuyer.GetPart<MerchantStockPart>().Specials.Select(e=>e.GetDisplayName()).ToArray();
        Check(afterOrder.ScheduleId==null && afterOrder.Payout==0 && afterOrder.Revision==2, "Stopping or trade changed custody");
        Check(remainder.Length==1 && remainder[0].ID==(string)setup["second"]
            && remainder[0].GetPart<StackerPart>().StackCount==2, "The first exact order was not used");
        Check(specials.Count(n=>n=="flame-quenched long sword")==1, "Expected one workshop special");
        var result=JArray.FromObject(proofs);
        Check((int)result[3]["Payout"]>(int)result[1]["Payout"] && (int)result[4]["Payout"]==0
            && (int)result[4]["cash"]==(int)setup["purse"]+(int)result[3]["Payout"],"Uncollected payments lost or duplicated");
        File.WriteAllText(Path.Combine(Work,"verified-native.json"),result.ToString());
        File.WriteAllText(Path.Combine(Work,"verified-workshop.json"), JsonConvert.SerializeObject(new {
            tick=after.TurnManager.TickCount, exactFirstConsumed=(string)setup["first"], exactSecondRemaining=remainder[0].ID,
            remainingUnits=remainder[0].GetPart<StackerPart>().StackCount, specials, afterOrder.Payout
        }, Formatting.Indented));
    }
}
