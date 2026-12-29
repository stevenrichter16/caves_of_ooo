using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Data;

public static class WorkerShadeSetup
{
    public static void Prepare()
    {
        if (!Application.isBatchMode || !Application.dataPath.EndsWith("/coo-verification/clone2/Assets")) throw new Exception("Wrong clone");
        var root = "/Users/steven/coo-verification/runs/WorkshopShift20261213";
        var src = Directory.GetDirectories(Path.Combine(root,"awning-control")).Single();
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        var state = SaveGameService.LoadState(Path.Combine(src,"Quick.sav.gz"),factory);
        var zone = state.ZoneManager.ActiveZone;
        var player = state.Player;
        var tile = zone.GetEntityCell(player);
        var worker = factory.CreateEntity("CinderholdWorkshopPorter");
        if (!zone.AddEntity(worker,tile.X+1,tile.Y)) throw new Exception("Could not place porter");
        state.TurnManager.AddEntity(worker);
        var bird = zone.GetAllEntities().Single(e=>e.HasPart<StoopPart>());
        bird.GetPart<BrainPart>().SetPersonallyHostile(worker,false);
        var stoop=bird.GetPart<StoopPart>();
        if (!stoop.TryAct(worker,zone,new System.Random(291),true)) throw new Exception("Missing shadow");
        var dest = Path.Combine(root,"resident-shadow-control",state.GameID);
        Directory.CreateDirectory(dest);
        using(var stream=File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip=new GZipStream(stream,CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"),Path.Combine(dest,"Quick.json"),true);
        foreach(string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("WORKER SHADOW: "+worker.ID+" next to traveler "+tile+" bird "+zone.GetEntityPosition(bird)+" turns "+stoop.Countdown);
    }
}
