const string owner="Codex.ExactBuyerLanding20261129.";
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner+"root", "") || input?.CurrentZone?.ZoneID != "Overworld.11.10.0")
    throw new InvalidOperationException("Outside the isolated Gleaners playtest");
var z=input.CurrentZone;
var pl=input.PlayerEntity;
var here=z.GetEntityCell(pl);
var post=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="GleanersLoadingMarker");
var p=post.GetPart<CavesOfOoo.Core.GleanersClayBuyerPart>();
var buyer=p.Buyer;
var b=z.GetEntityCell(buyer);
var pack=pl.GetPart<CavesOfOoo.Core.InventoryPart>();
var box=p.Box;
var privateBox=box.GetPart<CavesOfOoo.Core.ContainerPart>();
var publicPorter=post.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>();
return new { tick=input.TurnManager.TickCount, x=here?.X,y=here?.Y,hp=pl.GetStatValue("Hitpoints"), drams=CavesOfOoo.Core.TradeSystem.GetDrams(pl),
    post=post.ID, postX=z.GetEntityCell(post).X, postY=z.GetEntityCell(post).Y, buyer=buyer.ID,bx=b?.X,by=b?.Y,goal=buyer.GetPart<CavesOfOoo.Core.BrainPart>()?.PeekGoal()?.GetType().Name, target=buyer.GetPart<CavesOfOoo.Core.BrainPart>()?.Target?.ID, buyerHP=buyer.GetStatValue("Hitpoints"),
    phase=p.Phase.ToString(), p.Budget,p.Escrow,p.Payout,p.HasPickupStance,p.PickupX,p.PickupY,p.OrderID,p.Note,p.HomeX,p.HomeY, seller=p.Seller?.ID, cargo=p.Cargo?.ID, stock=p.Stock?.ID,
    box=box.ID, boxPlace=z.GetEntityCell(box)==null?null:z.GetEntityPosition(box).ToString(), holder=box.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
    contained=privateBox.Contents.Select(e=>new{e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    well=p.Well.ID, wellReady=p.Well.GetPart<CavesOfOoo.Core.WellPart>().IsUsable, publicPhase=publicPorter.Phase.ToString(), publicWorker=publicPorter.Worker.ID, publicBox=publicPorter.Box?.ID,
    inventory=pack.Objects.Where(e=>e.BlueprintName.Contains("Clay") || e.BlueprintName.Contains("Flask")||e.BlueprintName=="HealingTonic").Select(e=>new{e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
    recent=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(8).Select(e=>e.Text).ToArray() };
