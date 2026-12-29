const string owner="Codex.PeatWorksOpenedCrossing20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var p=input.PlayerEntity;var z=input.CurrentZone;
var buyer=z.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.PeatWorksCutterPart>().Single();
var boxID=SessionState.GetString(owner+"box","17872");
var box=z.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==boxID && e.BlueprintName=="CampBox");
var rig=buyer.GetPart<CavesOfOoo.Core.PeatWorksCutterPart>().Rig;
var notice=z.GetCell(8,11).Objects.Single(e=>e.BlueprintName=="SoddenRouteNotice");
var sale=notice.GetPart<CavesOfOoo.Core.PeatWorksClayOrderPart>();
var still=z.GetReadOnlyEntities().Concat(p.GetPart<CavesOfOoo.Core.InventoryPart>().Objects).FirstOrDefault(e=>e.ID=="17835");
var plan=still?.GetPart<CavesOfOoo.Core.FieldPickupPlanPart>();
Func<CavesOfOoo.Core.Entity,object> read=e=>new{e.ID,e.BlueprintName,units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
    volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume,liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,
    held=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID};
Func<CavesOfOoo.Core.Entity,int[]> at=e=>e!=null&&z.GetEntityCell(e) is CavesOfOoo.Core.Cell c ? new[]{c.X,c.Y}:null;
var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
var ready=(bool)typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("CanDoLocalWork",flags).Invoke(null,new object[]{buyer,z});
return new{tick=input.TurnManager.TickCount,player=at(p),hp=p.GetStatValue("Hitpoints"),drams=CavesOfOoo.Core.TradeSystem.GetDrams(p),
    pack=p.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(read).ToArray(),buyer=at(buyer),buyerHP=buyer.GetStatValue("Hitpoints"),ready,
    buyerPack=buyer.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(read).ToArray(),box=at(box),still=at(still),
    reserved=box?.GetPart<CavesOfOoo.Core.LocalPorterReservationPart>()?.OrderID,contents=box?.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(read).ToArray(),
    plan=plan==null?null:new{plan.Revision,storage=plan.Storage?.ID,location=new[]{plan.LoadingX,plan.LoadingY}},
    order=sale==null?null:new{phase=sale.Phase.ToString(),sale.Budget,sale.Payout,sale.Escrow,sale.Revision,cargo=sale.Cargo?.ID,stock=sale.Stock?.ID,sale.ExpiresAt,
        buyer=sale.Buyer?.ID,rig=sale.Rig?.ID,box=sale.Box?.ID,still=sale.Still?.ID,landing=new[]{sale.LoadingX,sale.LoadingY}},
    rig=new{rig.ID,repaired=rig.GetPart<CavesOfOoo.Core.RepairablePart>().Repaired},
    nativeMire=z.GetCell(34,8).Objects.FirstOrDefault(e=>e.ID=="16178")?.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume,
    residents=z.GetReadOnlyEntities().Where(e=>e.HasTag("Creature")&&e!=p&&e!=buyer).Select(e=>new{e.ID,e.BlueprintName,at=at(e)}).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(10).Select(e=>e.Text).ToArray()};
