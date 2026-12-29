const string owner="Codex.FieldSiteContact20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root",""))
    throw new System.InvalidOperationException("Outside the private field-site test");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var mgr=(CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var z=input.CurrentZone;
var box=z.GetReadOnlyEntities().Single(e=>e.ID=="71584");
var snake=z.GetReadOnlyEntities().Single(e=>e.ID=="urqu:-1:s0");
var path=CavesOfOoo.Core.FindPath.ToContact(z,snake,box,128,true);
var at=z.GetEntityCell(snake);int x=at.X,y=at.Y;
foreach(var step in path.Steps){x+=step.Item1;y+=step.Item2;}
var spec=CavesOfOoo.Core.PackableFixtureRegistry.Get("camp-bench").Spec;
var valid=new System.Collections.Generic.List<object>();
for(int ix=43;ix<=47;ix++)for(int iy=11;iy<=15;iy++){
 var result=CavesOfOoo.Core.PlacementCheck.Evaluate(mgr,z,ix,iy,spec);
 if(result.Ok)valid.Add(new {x=ix,y=iy,dist=Math.Max(Math.Abs(ix-x),Math.Abs(iy-y))});
}
return new {valid,steps=path.Steps.Count,usable=path.Usable,contactX=x,contactY=y};
