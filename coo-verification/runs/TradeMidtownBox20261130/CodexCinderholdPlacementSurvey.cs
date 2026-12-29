using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexCinderholdPlacementSurvey
{
    public static void Verify()
    {
        const string root = "/Users/steven/coo-verification/runs/TradeMidtownBox20261130";
        const string dawn = "/Users/steven/coo-verification/runs/TradeLongReturn20261130/old-dawn";
        const string game = "c6079358f8fc4e4d83fd8416612932e3";
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use isolated verification.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var method = typeof(LocalPorterPart).GetMethod("FindRoute", BindingFlags.Static | BindingFlags.NonPublic);
        var snapshots = new [] { "pre-dawn", "lifted", "packed-midpoint" }.Select(label => {
            var state = SaveGameService.LoadState(Path.Combine(root,label,game,"Quick.sav.gz"),factory);
            var zone = state.ZoneManager.ActiveZone;
            var buyer = zone.GetReadOnlyEntities().Single(e => e.ID=="33101");
            var order = buyer.GetPart<MerchantPickupPart>();
            var box = order.ScheduleBox;
            return new { label, tick=state.TurnManager.TickCount, at=zone.GetEntityPosition(state.Player).ToString(),
               boxInPack=state.Player.GetPart<InventoryPart>().Objects.Contains(box),
               placementSerial=box.GetPart<PackableFixturePart>().PlacementSerial, order.ScheduleId, order.NextCollectionTick,
               order.Payout, order.Escrow, order.ScheduleNote, boxID=box.ID, boxAt=(zone.GetEntityCell(box) != null?zone.GetEntityPosition(box).ToString():null),
               cargo=box.GetPart<ContainerPart>().Contents.Select(moss => new { moss.ID,count=moss.GetPart<StackerPart>().StackCount }).ToArray(),
               purse=TradeSystem.GetDrams(state.Player), hp=state.Player.GetStatValue("Hitpoints")
            };
        }).ToArray();
        var mapSave = SaveGameService.LoadState(Path.Combine(dawn,game,"Quick.sav.gz"),factory);
        var packSave = SaveGameService.LoadState(Path.Combine(root,"packed-midpoint",game,"Quick.sav.gz"),factory);
        var zones = new [] { (name:"dawn", save:mapSave), (name:"packed", save:packSave) };
        var outcomes = zones.Select(selection => {
            var save=selection.save;
            var zone=save.ZoneManager.ActiveZone;
            var buyer=zone.GetReadOnlyEntities().Single(e=>e.ID=="33101");
            var worker=buyer.GetPart<MerchantPickupPart>().Worker;
            var kit=buyer.GetPart<MerchantPickupPart>().ScheduleBox;
            var spec=PackableFixtureRegistry.Get(kit.GetPart<PackableFixturePart>().Kind).Spec;
            var batch=new PlacementCheck.PlacementBatch(save.ZoneManager,zone);
            List<Cell> Find(Cell target,Cell from) => (List<Cell>)method.Invoke(null,new object[]{worker,target,zone,from,32,false,null,null});
            var probe = new [] {(40,11),(66,12)};
            var sites = Enumerable.Range(32,17).SelectMany(x=>Enumerable.Range(5,15).Select(y=>(x,y))).Concat(probe).Distinct().Select(pos=>{
                var cell=zone.GetCell(pos.Item1,pos.Item2);
                var verdict=batch.Evaluate(pos.Item1,pos.Item2,spec,kit);
                if (!probe.Contains(pos) && verdict.Reasons.Any(reason=>reason!=PlacementCheck.PoiZone)) return null;
                var outwalk=Find(cell,null);
                var at=outwalk?.LastOrDefault() ?? zone.GetEntityCell(worker);
                var back=outwalk==null?null:Find(zone.GetEntityCell(buyer),at);
                return new { x=pos.Item1,y=pos.Item2, verdict.Reasons, terrain=cell.Objects.Select(e=>e.BlueprintName).ToArray(),
                   outbound=outwalk?.Count, home=back?.Count };
            }).Where(row=>row!=null).ToArray();
            return new { selection.name, tick=save.TurnManager.TickCount, buyer=zone.GetEntityPosition(buyer).ToString(),sites };
        }).ToArray();
        File.WriteAllText(Path.Combine(root,"verge-survey.json"),JsonConvert.SerializeObject(new { snapshots,outcomes },Formatting.Indented));
    }
}
