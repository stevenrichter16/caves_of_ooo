const string owner = "Codex.PeatWorksBuyerRoute20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "")) throw new InvalidOperationException("Private game only");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
if (zone.ZoneID != "Overworld.17.7.0" || input.PlayerEntity.ID != "2699") throw new InvalidOperationException("Wrong Peat Works checkpoint");
var actor = zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.PeatWorksCutterPart>().Single();
var role = actor.GetPart<CavesOfOoo.Core.PeatWorksCutterPart>();
var rig = role.Rig;
var home = zone.GetCell(55, 5);
var loading = zone.GetCell(41, 3);
if ((zone.GetEntityCell(rig)?.X != 56 || zone.GetEntityCell(rig)?.Y != 5) || zone.GetEntityCell(actor) != home)
    throw new InvalidOperationException("Native cutter/rig invalid");
var box = zone.GetCell(40, 3).Objects.SingleOrDefault(e => e.BlueprintName == "CampBox");
var porter = typeof(CavesOfOoo.Core.LocalPorterPart);
var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var route = porter.GetMethod("RouteToCell", flags);
Func<CavesOfOoo.Core.Cell, bool> loadingOnly = c => c == loading;
Func<CavesOfOoo.Core.Cell, bool> homeOnly = c => c == home;
var outbound = box == null ? null : (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null,
    new object[] {actor, zone.GetEntityCell(box), zone, loadingOnly, null});
var inbound = box == null ? null : (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null,
    new object[] {actor, zone.GetEntityCell(rig), zone, homeOnly, loading});
var ground = zone.TileState.Get(loading.X,loading.Y);
var landingDetails = new { clear = (bool)porter.GetMethod("ClearStep",flags).Invoke(null,new object[]{actor,zone,loading}),
    occupants = loading.Occupants.Select(e=>new {e.ID,e.BlueprintName}).ToArray(),
    heat = ground == null ? 0 : ground.Heat, cold = ground == null ? 0 : ground.Cold,
    charge = ground == null ? 0 : ground.Charge, cloud = ground == null ? null : ground.Cloud,
    residue = ground == null ? null : ground.Residues.Select(liquid=>liquid.Id).ToArray(),
    coating = ground == null ? null : ground.Coatings.Select(liquid=>liquid.Id).ToArray() };
var ready = (bool)porter.GetMethod("CanDoLocalWork",flags).Invoke(null,new object[]{actor,zone});
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var pools = zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.LiquidPoolPart>().OrderBy(e=>e.ID).Select(e=>new {e.ID, x=zone.GetEntityCell(e).X, y=zone.GetEntityCell(e).Y, v=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>().Volume}).ToArray();
var actorCell = zone.GetEntityCell(input.PlayerEntity);
return new { version= ((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Exploration.Version, tick = CavesOfOoo.Core.WorldClock.CurrentTick, rig = rig.ID, box = box?.ID, actor = actor.ID, name = actor.GetDisplayName(),
    x = actorCell.X, y = actorCell.Y, ready, hp = actor.GetStatValue("Hitpoints"), load = pack.GetCarriedWeight(), capacity = pack.GetMaxCarryWeight(),
    at = new [] {home.X,home.Y}, landingDetails, pools,
    outward = outbound?.Select(c => new [] {c.X,c.Y}).ToArray(), inward = inbound?.Select(c => new [] {c.X,c.Y}).ToArray() };
