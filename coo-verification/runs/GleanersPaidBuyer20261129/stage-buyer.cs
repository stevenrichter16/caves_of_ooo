const string owner="Codex.GleanersPaidBuyer20261129.";
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner+"root", "")
    || input?.CurrentZone?.ZoneID != "Overworld.11.10.0" || input.TurnManager.TickCount != 1060)
    throw new InvalidOperationException("Expected originally earned, private Gleaners checkpoint");
var z=input.CurrentZone;
var original=z.GetReadOnlyEntities().Select(e=>e.ID).ToHashSet();
var installer=typeof(CavesOfOoo.Core.Zone).Assembly.GetType("CavesOfOoo.Core.GleanersBuyerSite")
    .GetMethod("TryInstall",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
if(!(bool)installer.Invoke(null,new object[] {z,input.EntityFactory})) throw new InvalidOperationException("The standard generation method refused the private archived copy");
var marker=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="GleanersLoadingMarker");
var order=marker.GetPart<CavesOfOoo.Core.GleanersClayBuyerPart>();
var n=order.Buyer;
n.GetPart<CavesOfOoo.Core.BrainPart>().CurrentZone=z;
if(!input.TurnManager.IsRegistered(n)) input.TurnManager.AddEntity(n);
var additions=z.GetReadOnlyEntities().Where(e=>!original.Contains(e.ID)).Select(e=>e.BlueprintName+":"+e.ID).ToArray();
return new { additions, post=marker.ID, buyer=n.ID, well=order.Well.ID, box=order.Box.ID, stock=order.Stock.ID, order.Budget, home=z.GetEntityPosition(n).ToString(),
    originalMatches=original.IsSubsetOf(z.GetReadOnlyEntities().Select(e=>e.ID)), tick=input.TurnManager.TickCount };
