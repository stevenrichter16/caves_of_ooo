using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using Newtonsoft.Json;
using UnityEngine;

internal static class CodexMerchantRouteSurvey
{
    public static void Verify()
    {
        const string root = "/Users/steven/coo-verification/runs/TradeRepeatMoss20261130";
        const string game = "c6079358f8fc4e4d83fd8416612932e3";
        if (!Application.isBatchMode || Application.dataPath != "/Users/steven/coo-verification/mac-82f5cc2df-20261127/Assets")
            throw new InvalidOperationException("Use isolated verification.");
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var method = typeof(LocalPorterPart).GetMethod("FindRoute", BindingFlags.Static | BindingFlags.NonPublic);
        var canWork = typeof(LocalPorterPart).GetMethod("CanDoLocalWork", BindingFlags.Static | BindingFlags.NonPublic);
        var labels = new[]{"scheduled","first-paid","returned-stocked","second-away","second-arrival"};
        var report = labels.Select(label => {
            var save = SaveGameService.LoadState(Path.Combine(root,label,game,"Quick.sav.gz"),factory);
            var zone = save.ZoneManager.ActiveZone;
            var buyer = zone.GetReadOnlyEntities().Single(e => e.ID == "33101");
            var worker = buyer.GetPart<MerchantPickupPart>().Worker;
            var box = zone.GetReadOnlyEntities().Single(e => e.ID == "33206");
            var target = zone.GetEntityCell(buyer);
            var boxCell = zone.GetEntityCell(box);
            List<Cell> Find(Cell to, Cell from, int steps, bool exact = false) => (List<Cell>)method.Invoke(
                null, new object[]{worker,to,zone,from,steps,exact,null,null});
            var outbound = Find(boxCell,null,32);
            var landing = outbound?.LastOrDefault() ?? zone.GetEntityCell(worker);
            var shortPath = Find(target,landing,32);
            var longerPath = Find(target,landing,64);
            var midpoint = zone.GetCell(40,11);
            return new { label, tick=save.TurnManager.TickCount, buyerAt=XY(target), workerAt=XY(zone.GetEntityCell(worker)), boxAt=XY(boxCell),
                landing = XY(landing), outbound=outbound?.Count, shortPath=shortPath?.Count, longerPath=longerPath?.Count,
                midpointOut=Find(midpoint,null,32)?.Count, midpointBack=Find(target,midpoint,32)?.Count,
                path=longerPath?.Select(XY).ToArray(), canWork = canWork.Invoke(null,new object[]{worker,zone}) };
        }).ToArray();
        File.WriteAllText(Path.Combine(root,"route-survey.json"),JsonConvert.SerializeObject(report,Formatting.Indented));

        static int[] XY(Cell cell) => new []{cell.X,cell.Y};
    }
}
