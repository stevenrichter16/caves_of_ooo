const string owner="Codex.ProofingTroughReader20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var pos=zone.GetEntityCell(actor);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var trough=zone.GetCell(39,10).Objects.Single(e=>e.ID=="2133");
var gear=pack.EquippedItems.Values.Where(e=>e!=null).Distinct().ToArray();
var cap=gear.Single(e=>e.ID=="19e161d0e4094b16b6746d8cd360cf38");
var proof=cap.GetPart<CavesOfOoo.Core.EnhancementProofed>();
Func<CavesOfOoo.Core.Entity,object> item=e=>{
    var v=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>();
    return new {e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
                volume=v?.Volume, liquid=v?.LiquidId, eName=e.GetDisplayName()};
};
return new {zone=zone.ZoneID, position=new[]{pos.X,pos.Y}, tick=input.TurnManager.TickCount, hp=actor.GetStatValue("Hitpoints"),
    maxHp=actor.GetStat("Hitpoints").Max, cold=actor.GetStatValue("ColdResistance"), trough=trough.ID,
    cap=cap.ID, capName=cap.GetDisplayName(), proof=proof==null?null:new {proof.Kind,proof.Amount},
    gear=gear.Select(item).ToArray(), pack=pack.Objects.Select(item).ToArray()};
