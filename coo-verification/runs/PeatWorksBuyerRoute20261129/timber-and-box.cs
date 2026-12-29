const string owner = "Codex.PeatWorksBuyerRoute20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Outside the private joinery trial");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
var p = input.PlayerEntity;
var pack = p.GetPart<CavesOfOoo.Core.InventoryPart>();
var here = z.GetEntityCell(p);
var found = pack.Objects.Concat(z.GetReadOnlyEntities()).Where(e => e.BlueprintName=="SalvagedTimber" || e.BlueprintName=="CampBox"
    || e.GetProperty("SoddenRole")=="salvage").Distinct().Select(e=>{
    var cell=z.GetEntityCell(e);
    return new {e.ID,e.BlueprintName,xy=cell==null?null:new[]{cell.X,cell.Y},
        units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
        weight=CavesOfOoo.Core.InventoryPart.GetItemWeight(e),
        held=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
        place=e.GetPart<CavesOfOoo.Core.InstallablePart>()?.State,
        contents=e.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(item=>new {item.ID,item.BlueprintName}).ToArray()};
}).ToArray();
return new {tick=input.TurnManager.TickCount,x=here.X,y=here.Y, zone=z.ZoneID, hp=p.GetStatValue("Hitpoints"),found,
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(p),load=pack.GetCarriedWeight(),material=pack.Objects.Select(e=>e.ID).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(10).Select(e=>e.Text).ToArray()};
