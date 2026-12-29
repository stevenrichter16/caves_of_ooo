using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
public static class ReadFreightArrival {
 public static void Directions() {
  var factory = new EntityFactory();
  factory.LoadBlueprints(Resources.Load<TextAsset>("Content/Blueprints/Objects").text);
  var root="/Users/steven/coo-verification/runs/WorkshopShift20261213/earned-arrival-at-counter";
  var state=SaveGameService.LoadState(Directory.GetFiles(root,"Quick.sav.gz",SearchOption.AllDirectories).Single(),factory);
  var zone=state.ZoneManager.ActiveZone;
  foreach (var e in zone.GetReadOnlyEntities().Where(e=>ConcordAccount.KeepsLedger(e) || e.BlueprintName=="LastCounterSign" || e.HasPart<TraderPart>())) {
   Debug.Log("Shift Last Counter "+e.BlueprintName+" "+e.GetDisplayName()+" at "+zone.GetEntityPosition(e)+" HP "+e.GetStatValue("Hitpoints"));
  }
  EditorApplication.Exit(0);
 }
}
