using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Data;

public static class CopyRoomTravelKit
{
    public static void Prepare()
    {
        if (!Application.isBatchMode || !Application.dataPath.EndsWith("/coo-verification/clone4/Assets")) throw new Exception("Wrong clone");
        var root = "/Users/steven/coo-verification/runs/WorkshopShift20261213";
        var src = Directory.GetDirectories(Path.Combine(root, "earned-at-quillhold")).Single();
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        TraderPart.Factory = TraderRestockSystem.Factory = factory;
        LootTableRegistry.Initialize(Resources.Load<TextAsset>("Content/Data/Loot/LootTables").text);
        var state = SaveGameService.LoadState(Path.Combine(src,"Quick.sav.gz"),factory);
        if (state.ZoneManager.ActiveZone.ZoneID != "Overworld.14.9.0") throw new Exception("Unexpected save");
        var pack = state.Player.GetPart<InventoryPart>();
        Entity Add(string bp, string liquid = null, int amount = 0) {
            var item = factory.CreateEntity(bp);
            if (liquid != null) {
                var vessel = item.GetPart<LiquidVesselPart>();
                if (vessel.Capacity < amount) throw new Exception("Vessel too small");
                vessel.LiquidId = liquid; vessel.Volume = amount;
            }
            if (!pack.AddObject(item)) throw new Exception("Pack refused " + bp);
            return item;
        }
        Add("ClayFlask","oil",2); Add("TonicFlask","oil",1); Add("LiquidFlask","water",4);
        var wood = factory.CreateEntity("SalvagedTimber"); wood.GetPart<StackerPart>().StackCount = 3;
        if (!pack.AddObject(wood)) throw new Exception("No wood");
        Add("Torch");
        var dest = Path.Combine(root, "two-supplied-flasks", state.GameID);
        Directory.CreateDirectory(dest);
        using(var stream=File.Create(Path.Combine(dest,"Quick.sav.gz")))
        using(var zip=new GZipStream(stream,CompressionMode.Compress)) state.Save(new SaveWriter(zip));
        File.Copy(Path.Combine(src,"Quick.json"),Path.Combine(dest,"Quick.json"),true);
        foreach(string file in new[]{"Quick.sav.gz","Quick.json"}) File.Copy(Path.Combine(dest,file),Path.Combine(dest,file+".bak"),true);
        Debug.Log("WORKSHOP SHIFT: two oil measures in clay, one oil in tonic glass, four water in separate flask; three timber and one torch.");
    }
}
