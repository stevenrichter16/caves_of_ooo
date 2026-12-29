using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEditor;
using UnityEngine;

public static class ReadShiftQuarry
{
    public static void Directions()
    {
        var factory = new EntityFactory();
        factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
        var root="/Users/steven/coo-verification/runs/WorkshopShift20261213/quarry-with-ore";
        var state=SaveGameService.LoadState(Directory.GetFiles(root,"Quick.sav.gz",SearchOption.AllDirectories).Single(),factory);
        var zone=state.ZoneManager.GetZone(state.ActiveZoneID);
        var target=StairTravel.FindTarget(zone,state.Player,false);
        if(target.HasValue)Debug.Log($"Quarry stairs up {state.ActiveZoneID} ({target.Value.x},{target.Value.y})");
        else Debug.Log("Quarry has no reachable stairs");
        EditorApplication.Exit(0);
    }
}
