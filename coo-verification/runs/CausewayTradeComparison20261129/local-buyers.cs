const string owner="Codex.CausewayTradeComparison20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new System.InvalidOperationException("Owned private save required");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var nearby=zone.GetReadOnlyEntities().Where(e=>e.HasTag("Creature") && e!=actor && e.GetPart<CavesOfOoo.Core.RenderPart>()?.Visible==true)
    .Select(e=>new { e, cell=zone.GetEntityCell(e) }).Where(v=>v.cell?.IsVisible==true && v.cell.Explored
        && Math.Max(Math.Abs(v.cell.X-at.X),Math.Abs(v.cell.Y-at.Y))<=8).ToArray();
return new { x=at.X, y=at.Y, tick=input.TurnManager.TickCount, hp=actor.GetStatValue("Hitpoints"),
    shoppers=nearby.Where(v=>CavesOfOoo.Core.ConversationManager.CanTrade(v.e) && (v.e.HasPart<CavesOfOoo.Core.TraderPart>() || v.e.BlueprintName=="Innkeeper"))
        .Select(v=>new{v.e.ID,v.e.BlueprintName,name=v.e.GetDisplayName(),x=v.cell.X,y=v.cell.Y,drams=CavesOfOoo.Core.TradeSystem.GetDrams(v.e)}).ToArray(),
    wildlife=nearby.Where(v=>!v.e.HasPart<CavesOfOoo.Core.ConversationPart>()).Select(v=>new{ v.e.BlueprintName,x=v.cell.X,y=v.cell.Y }).ToArray() };
