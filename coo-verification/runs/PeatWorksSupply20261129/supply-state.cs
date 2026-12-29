const string owner = "Codex.PeatWorksSupply20261129.";
var saveRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || saveRoot == null || saveRoot != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Observe only the owned private Peat Works session.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var player = input?.PlayerEntity;
if (zone?.ZoneID != "Overworld.17.7.0" || player?.ID != "2699" || zone.GetEntityCell(player) == null)
    throw new InvalidOperationException("Continue the original Peat Works fork first.");

var all = zone.GetReadOnlyEntities().ToArray();
var buyer = zone.GetReadOnlyEntitiesWithPart<CavesOfOoo.Core.PeatWorksCutterPart>().Single();
var rig = buyer.GetPart<CavesOfOoo.Core.PeatWorksCutterPart>().Rig;
var notice = zone.GetCell(8, 11).Objects.Single(e => e.BlueprintName == "SoddenRouteNotice");
var order = notice.GetPart<CavesOfOoo.Core.PeatWorksClayOrderPart>();
var pack = player.GetPart<CavesOfOoo.Core.InventoryPart>();
var buyerPack = buyer.GetPart<CavesOfOoo.Core.InventoryPart>();
var stills = all.Concat(pack.Objects).Where(e => e.BlueprintName == "CampStill").ToArray();
var boxes = all.Concat(pack.Objects).Where(e => e.BlueprintName == "CampBox").ToArray();
var still = stills.FirstOrDefault(e => e.ID == "17835");
var plan = still?.GetPart<CavesOfOoo.Core.FieldPickupPlanPart>();
var freight = order?.Box ?? plan?.Storage;
var landing = order != null && order.LoadingX > 0 ? zone.GetCell(order.LoadingX, order.LoadingY)
    : plan != null ? zone.GetCell(plan.LoadingX, plan.LoadingY) : null;
var home = zone.GetCell(55, 5);
var work = zone.GetCell(53, 4);
var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
var porter = typeof(CavesOfOoo.Core.LocalPorterPart);
var route = porter.GetMethod("RouteToCell", flags);
var clear = porter.GetMethod("ClearStep", flags);
var ready = porter.GetMethod("CanDoLocalWork", flags);
var manager = input.ZoneManager as CavesOfOoo.Core.OverworldZoneManager;
var boxSpec = CavesOfOoo.Core.PackableFixtureRegistry.Get(CavesOfOoo.Core.CampKinds.Box).Spec;
Func<CavesOfOoo.Core.Entity, int[]> position = entity =>
    entity != null && zone.GetEntityCell(entity) is CavesOfOoo.Core.Cell cell ? new[] { cell.X, cell.Y } : null;
Func<CavesOfOoo.Core.Entity, object> item = entity => new
{
    entity.ID, entity.BlueprintName, at = position(entity),
    units = entity.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
    volume = entity.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume,
    capacity = entity.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Capacity,
    liquid = entity.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,
    custodian = entity.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID
};
Func<CavesOfOoo.Core.Cell, bool> clearForBuyer = cell => (bool)clear.Invoke(null, new object[] { buyer, zone, cell });
Func<CavesOfOoo.Core.Cell, CavesOfOoo.Core.Cell, CavesOfOoo.Core.Cell, int[][]> path = (target, endpoint, from) =>
{
    if (target == null || endpoint == null) return null;
    Func<CavesOfOoo.Core.Cell, bool> end = cell => cell == endpoint;
    var args = new object[] { buyer, target, zone, end, from };
    if (route.GetParameters().Length == 6) args = args.Append(null).ToArray();
    var cells = (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null, args);
    return cells?.Select(c => new[] { c.X, c.Y }).ToArray();
};
Func<int, int, object> tile = (x, y) =>
{
    var cell = zone.GetCell(x, y);
    var state = zone.TileState.Get(x, y);
    return new
    {
        x, y, cell.IsVisible, cell.Explored, dryFooting = clearForBuyer(cell),
        hazard = CavesOfOoo.Core.PlacementCheck.Hazard(zone, cell),
        heat = state?.Heat, cold = state?.Cold, charge = state?.Charge, cloud = state?.Cloud,
        coatings = state?.Coatings.Select(coating => coating.Id).ToArray(),
        residues = state?.Residues.Select(residue => residue.Id).ToArray(),
        occupants = cell.Occupants.Select(entity => new
        {
            entity.ID, entity.BlueprintName, solid = entity.GetPart<CavesOfOoo.Core.PhysicsPart>()?.Solid,
            volume = entity.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume,
            liquid = entity.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.LiquidId,
            persistentProjection = entity.HasPart<CavesOfOoo.Core.TileStateSourcePart>()
        }).ToArray()
    };
};
return new
{
    tick = input.TurnManager.TickCount, zone = zone.ZoneID, activeZone = manager?.ActiveZone?.ZoneID, saveRoot,
    player = position(player), hp = player.GetStatValue("Hitpoints"), purse = CavesOfOoo.Core.TradeSystem.GetDrams(player),
    pack = pack.Objects.Select(item).ToArray(),
    buyer = new { buyer.ID, at = position(buyer), hp = buyer.GetStatValue("Hitpoints"),
        ready = (bool)ready.Invoke(null, new object[] { buyer, zone }), pack = buyerPack.Objects.Select(item).ToArray() },
    rig = new { rig.ID, at = position(rig), repaired = rig.GetPart<CavesOfOoo.Core.RepairablePart>().Repaired },
    creatures = all.Where(e => e != player && e != buyer && e.HasTag("Creature"))
        .Select(e => new { e.ID, e.BlueprintName, at = position(e), hp = e.GetStatValue("Hitpoints") }).ToArray(),
    boxes = boxes.Select(box => new { box.ID, at = position(box),
        installation = box.GetPart<CavesOfOoo.Core.InstallationMarkerPart>()?.InstallationId,
        reserved = box.GetPart<CavesOfOoo.Core.LocalPorterReservationPart>()?.OrderID,
        contents = box.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(item).ToArray() }).ToArray(),
    stills = stills.Select(entity => new { entity.ID, at = position(entity) }).ToArray(),
    plan = plan == null ? null : new { plan.Revision, box = plan.Storage?.ID, loading = new[] { plan.LoadingX, plan.LoadingY } },
    order = order == null ? null : new { id = order.OrderID, phase = order.Phase.ToString(),
        order.Revision, order.Escrow, order.Payout, order.Budget, order.ExpiresAt,
        cargo = order.Cargo?.ID, stock = order.Stock?.ID, seller = order.Seller?.ID, box = order.Box?.ID,
        supplyBox = order.RouteSupplyBox?.ID, supplyVessel = order.RouteSupplyVessel?.ID, supplyPool = order.RouteSupplyPool?.ID,
        supplyStance = new[] { order.RouteSupplyX, order.RouteSupplyY } },
    actualRoutes = new
    {
        outward = freight == null ? null : path(zone.GetEntityCell(freight), landing, null),
        fromHome = freight == null ? null : path(zone.GetEntityCell(freight), landing, home),
        returnFromLoading = landing == null ? null : path(zone.GetEntityCell(rig), home, landing),
        toWork = path(zone.GetCell(53, 3), work, null),
        returnNow = path(zone.GetEntityCell(rig), home, null)
    },
    northBend = new[] { tile(52, 3), tile(53, 3), tile(52, 4), tile(53, 4), tile(53, 2), tile(34, 8) },
    padChecks = new[] { (54,5), (53,5), (52,5), (54,6), (40,3) }.Select(pos => new
    {
        x = pos.Item1, y = pos.Item2,
        reasons = CavesOfOoo.Core.PlacementCheck.Evaluate(manager, zone, pos.Item1, pos.Item2, boxSpec,
            boxes.FirstOrDefault(box => position(box)?.SequenceEqual(new[] { pos.Item1, pos.Item2 }) == true)).Reasons.ToArray()
    }).ToArray(),
    diagnostics = CavesOfOoo.Diagnostics.Diag.Snapshot(160).Where(entry => entry.Kind.IndexOf("Peat", StringComparison.OrdinalIgnoreCase) >= 0
        || entry.Kind.IndexOf("Supply", StringComparison.OrdinalIgnoreCase) >= 0)
        .Select(entry => new { entry.Kind, entry.Turn, entry.ActorId, entry.TargetId, entry.PayloadJson }).ToArray(),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(e => e.Text).ToArray()
};
