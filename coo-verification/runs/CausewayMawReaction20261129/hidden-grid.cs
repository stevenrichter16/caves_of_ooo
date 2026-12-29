const string owner="Codex.CausewayMawReaction20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(string.IsNullOrEmpty(root)||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Private run only");
var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=i.CurrentZone;
var p=i.PlayerEntity;var start=z.GetEntityCell(p);
var t=z.GetCell(13,19).Objects.Single(e=>e.BlueprintName=="MawToad");
var rows=new string[CavesOfOoo.Core.Zone.Height];
for(int y=0;y<rows.Length;y++){
 var chars=new char[CavesOfOoo.Core.Zone.Width];
 for(int x=0;x<chars.Length;x++){
  var c=z.GetCell(x,y);
  chars[x]=c.BlocksMovement(p)?'#':CavesOfOoo.Core.PlacementCheck.Hazard(z,c)?'~':
   Math.Max(Math.Abs(x-13),Math.Abs(y-19))<=t.GetPart<CavesOfOoo.Core.BrainPart>().SightRadius&&CavesOfOoo.Core.AIHelpers.HasLineOfSight(z,13,19,x,y)?'!':'.';
 }
 rows[y]=new string(chars);
}
return new{x=start.X,y=start.Y,rows};
