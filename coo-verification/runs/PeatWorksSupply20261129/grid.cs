const string owner = "Codex.PeatWorksSupply20261129.";
var ownedRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || ownedRoot == null || ownedRoot != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Observe only the owned private Peat Works session.");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var at=zone.GetEntityCell(input.PlayerEntity);
var rows=new System.Collections.Generic.List<string>();
for(int y=0;y<CavesOfOoo.Core.Zone.Height;y++){
    var line=new System.Text.StringBuilder();
    for(int x=0;x<CavesOfOoo.Core.Zone.Width;x++){
        var c=zone.GetCell(x,y);
        line.Append(x==at.X&&y==at.Y?'@':c.Objects.Any(e=>e.HasTag("Creature"))?'!':c.Objects.Any(e=>e.BlueprintName=="ChoirIronVein")?'V':c.Objects.Any(e=>e.HasPart<CavesOfOoo.Core.ForgePart>())?'F':c.BlocksMovement()?'#':c.Objects.Any(e=>e.HasPart<CavesOfOoo.Core.LiquidPoolPart>())?'~':'.');
    }
    rows.Add(line.ToString());
}
return new{zone=zone.ZoneID,x=at.X,y=at.Y,rows};
