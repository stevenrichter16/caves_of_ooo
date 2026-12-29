const string owner="Codex.ProofingTroughReader20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var merchant=zone.GetReadOnlyEntities().Single(e=>e.ID=="12510"&&e.BlueprintName=="Tinker");
var stock=merchant.GetPart<CavesOfOoo.Core.InventoryPart>();
var kit=stock.Objects.Single(e=>e.ID=="12515"&&e.BlueprintName=="CampTrough");
var price=CavesOfOoo.Core.TradeSystem.GetBuyPrice(kit,CavesOfOoo.Core.TradeSystem.GetTradePerformance(actor),merchant);
var at=zone.GetEntityCell(merchant);
var here=zone.GetEntityCell(actor);
var threats=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SariSnake" && zone.GetEntityCell(e)!=null)
    .Select(e=>new {e.ID,x=zone.GetEntityCell(e).X,y=zone.GetEntityCell(e).Y,hp=e.GetStatValue("Hitpoints")}).ToArray();
return new {zone=zone.ZoneID, actor=new[]{here.X,here.Y},merchant=merchant.GetDisplayName(),merchantID=merchant.ID,merchantAt=new[]{at.X,at.Y},
    actualStock=kit.ID,listedInStock=stock.Objects.Contains(kit),stockHolder=kit.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID,
    price, purse=CavesOfOoo.Core.TradeSystem.GetDrams(actor), tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),threats};
