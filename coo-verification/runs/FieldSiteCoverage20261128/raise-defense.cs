const string owner="Codex.FieldSiteCoverage20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root",""))
    throw new System.InvalidOperationException("Outside the private field-site test");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var site=input.CurrentZone.GetReadOnlyEntities().Single(e=>e.ID=="71584").GetPart<CavesOfOoo.Core.FieldSitePart>();
var response=site.Defense.GetPart<CavesOfOoo.Core.FieldSiteDefensePart>();
if (site.Attempted || response.Strength!=5 || input.TurnManager.TickCount!=8460)
    throw new System.InvalidOperationException("The matched baseline is not loaded");
response.Strength=6;
return response.Strength;
