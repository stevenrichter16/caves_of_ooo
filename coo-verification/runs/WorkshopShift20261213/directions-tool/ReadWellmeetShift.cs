using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEditor;
using UnityEngine;
public static class ReadWellmeetShift
{
    public static void Directions()
    {
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var root="/Users/steven/coo-verification/runs/WorkshopShift20261213/earned-3-ballast";
        var state=SaveGameService.LoadState(Directory.GetFiles(root,"Quick.sav.gz",SearchOption.AllDirectories).Single(),factory);
        foreach(var id in new[]{state.ActiveZoneID,"Overworld.6.5.0","Overworld.10.10.0"}) {
            var zone=state.ZoneManager.GetZone(id);
            foreach(var e in zone.GetAllEntities()) {
                var shop=e.GetPart<TraderPart>();
                if(shop==null && !e.HasPart<StairsDownPart>() && !e.BlueprintName.Contains("Pocket") && !e.BlueprintName.Contains("Gravel")) continue;
                var c=zone.GetEntityCell(e);
                string shelf=shop==null?"":string.Join(", ",e.GetPart<InventoryPart>()?.Objects.Select(i=>i.GetDisplayName())??new string[0]);
                Debug.Log($"Shift landmark {id} {e.GetDisplayName()} ({c.X},{c.Y}) {shop?.StockTable} {shelf}");
            }
        }
        EditorApplication.Exit(0);
    }
}
