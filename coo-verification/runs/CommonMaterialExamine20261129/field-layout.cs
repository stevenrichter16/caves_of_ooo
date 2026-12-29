const string owner = "Codex.CommonMaterialExamine20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Outside the private Peat Works trial");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
var p = input.PlayerEntity;
var pack = p.GetPart<CavesOfOoo.Core.InventoryPart>();
var here = z.GetEntityCell(p);
var still = pack.Objects.Concat(z.GetReadOnlyEntities()).Single(e => e.ID == "15138");
var box = z.GetReadOnlyEntities().Single(e => e.ID == "15190" && e.BlueprintName == "CampBox");
var plan = still.GetPart<CavesOfOoo.Core.FieldPickupPlanPart>();
var c = z.GetEntityCell(still);
var b = z.GetEntityCell(box);
var route = typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("RouteToCell",
    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
var from = z.GetCell(55, 5);
var landing = z.GetCell(41, 3);
Func<CavesOfOoo.Core.Cell, bool> choose = cell => cell == landing;
var trace = (List<CavesOfOoo.Core.Cell>)route.Invoke(null, new object[] {p, b, z, choose, from});
return new {
  zone=z.ZoneID, tick=input.TurnManager.TickCount, x=here.X, y=here.Y, hp=p.GetStatValue("Hitpoints"),
  drams=CavesOfOoo.Core.TradeSystem.GetDrams(p), placement=still.GetPart<CavesOfOoo.Core.PackableFixturePart>().PlacementSerial,
  plan = plan == null ? null : new {plan.Revision, owner=plan.SiteOwner?.ID, box=plan.Storage?.ID,plan.LoadingX,plan.LoadingY,
      plan.MachinePlacement,plan.StoragePlacement,machineGround=plan.MachineGround?.ID,storageGround=plan.StorageGround?.ID,loadingGround=plan.LoadingGround?.ID},
  stillPosition=c == null ? null : new[] {c.X,c.Y}, boxPosition=new[] {b.X,b.Y}, stillOwner=still.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
  stock=box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>new {e.ID,e.BlueprintName,stack=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
  clayInPack=pack.Objects.Where(e=>e.BlueprintName=="FireClay").Select(e=>e.ID).ToArray(),
  routeProbe=trace?.Count, routeUsesSouthDoor=trace?.Any(cell => cell.X==54 && cell.Y==10),
  intakeOrGuard=still.GetPart<CavesOfOoo.Core.FieldSitePart>()!=null,
  wildlife=z.GetReadOnlyEntities().Where(e=>e.HasTag("Creature") && e!=p).Select(e=>new {e.ID,e.BlueprintName, assigned=e.GetPart<CavesOfOoo.Core.FieldSiteAttackerPart>()?.Site?.ID}).ToArray()
};
