const string owner="Codex.CausewayMawReaction20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Private run only");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=i.CurrentZone; var p=i.PlayerEntity;
if(p?.ID!="2699"||zone.ZoneID!="Overworld.19.7.0"||i.TurnManager.TickCount!=5600)
    throw new System.InvalidOperationException("Exact matching checkpoint required");
var s=zone.GetReadOnlyEntities().Where(e=>e.ID=="urqu:-1:s0"||e.ID=="urqu:-1:s1").OrderBy(e=>e.ID).ToArray();
if(s.Length!=2||s.Any(e=>e.BlueprintName!="SariSnake"||e.GetPart<CavesOfOoo.Core.BrainPart>()?.Target!=p))
    throw new System.InvalidOperationException("Only exact pursuing snakes may be excluded in this match");
var t=zone.GetCell(13,19).Objects.Single(e=>e.BlueprintName=="MawToad");
if(t.ID!="18104"||t.GetStatValue("Hitpoints")!=22||t.GetPart<CavesOfOoo.Core.BrainPart>()?.Target!=null)
    throw new System.InvalidOperationException("Original resident must be healthy, idle and untouched");
foreach(var snake in s){
    i.TurnManager.RemoveEntity(snake);
    if(!zone.RemoveEntity(snake))throw new System.InvalidOperationException("Control removal failed");
}
return new {excluded=s.Select(e=>e.ID).ToArray(),resident=t.ID,tick=i.TurnManager.TickCount};
