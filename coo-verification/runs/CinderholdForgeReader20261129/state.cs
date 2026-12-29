const string owner="Codex.CinderholdForgeReader20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var cell=zone.GetEntityCell(actor);
var forge=zone.GetCell(55,5).Objects.Single(e=>e.ID=="25612");
return new {
    zone=zone.ZoneID, location=new[]{cell.X,cell.Y}, tick=input.TurnManager.TickCount,
    hp=actor.GetStatValue("Hitpoints"), drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),
    forge=forge.ID, pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(e=>new {
        e.ID,e.BlueprintName,units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1
    }).ToArray()
};
