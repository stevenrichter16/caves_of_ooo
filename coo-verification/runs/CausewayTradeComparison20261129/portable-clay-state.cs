const string owner = "Codex.CausewayTradeComparison20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "")) throw new System.InvalidOperationException("Owned private save required");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var at = zone.GetEntityCell(actor);
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var targets = new HashSet<string> { "15138", "9873", "10242", "13481", "15135", "15136", "13167", "17799", "5af19e50c1904d1bae18f0978a67e61a" };
var owners = pack.Objects.Concat(pack.EquippedItems.Values).Concat(zone.GetReadOnlyEntities())
    .Where(e => e != null && (targets.Contains(e.ID) || e.BlueprintName == "FireClay"
        || e.BlueprintName == "FrogOil" || e.BlueprintName == "HandPump" || e.BlueprintName == "PouredLiquidPool" || e.BlueprintName == "AbandonedFieldWorkRig" || e.HasPart<CavesOfOoo.Core.CampfirePart>())).Distinct();
var objects = owners.Select(e => {
    var cell = zone.GetEntityCell(e);
    var physics = e.GetPart<CavesOfOoo.Core.PhysicsPart>();
    var vessel = e.GetPart<CavesOfOoo.Core.LiquidVesselPart>();
    var pool = e.GetPart<CavesOfOoo.Core.LiquidPoolPart>();
    var thermal = e.GetPart<CavesOfOoo.Core.ThermalPart>();
    var fuel = e.GetPart<CavesOfOoo.Core.FuelPart>();
    return new { e.ID, e.BlueprintName, x = cell?.X, y = cell?.Y, visible = cell?.IsVisible,
        held = physics?.InInventory?.ID, equipped = physics?.Equipped?.ID,
        units = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1,
        liquid = vessel?.LiquidId ?? pool?.LiquidId, volume = vessel?.Volume ?? pool?.Volume,
        temperature = thermal?.Temperature, flame = thermal?.IsAflame,
        fuel = fuel?.FuelMass, maxFuel = fuel?.MaxFuel,
        wet = e.GetEffect<CavesOfOoo.Core.WetEffect>()?.Moisture,
        standing = e.GetPart<CavesOfOoo.Core.InstallablePart>()?.State,
        repaired = e.GetPart<CavesOfOoo.Core.RepairablePart>()?.Repaired };
}).ToArray();
var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
return new { zone = zone.ZoneID, x = at.X, y = at.Y, tick = input.TurnManager.TickCount,
    hp = actor.GetStatValue("Hitpoints"), actor = actor.ID,
    mode = input.GetType().GetField("_inputState", flags).GetValue(input).ToString(),
    weight = pack.GetCarriedWeight(), capacity = pack.MaxWeight, objects,
    drams = CavesOfOoo.Core.TradeSystem.GetDrams(actor),
    merchants = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "Merchant").Select(e => new
    {e.ID,name=e.GetDisplayName(),x=zone.GetEntityCell(e)?.X,y=zone.GetEntityCell(e)?.Y,drams=CavesOfOoo.Core.TradeSystem.GetDrams(e)}).ToArray(),
    patches = new[] { (52,3),(53,3),(53,2),(54,2) }.Select(pos=>new {x=pos.Item1,y=pos.Item2,
        mire=zone.TileState.HasCoating(pos.Item1,pos.Item2,"bog-mire"), passable=zone.GetCell(pos.Item1,pos.Item2).IsPassable()}).ToArray(),
    events = CavesOfOoo.Diagnostics.Diag.Snapshot(CavesOfOoo.Diagnostics.Diag.BufferCapacity)
        .Where(e => e.ActorId == actor.ID && (e.Category == "liquid" && (e.Kind == "Baked" || e.Kind == "Settled" || e.Kind == "GroundLiquidPumped" || e.Kind == "VesselFilled") || e.Category == "furniture" && e.Kind == "ObjectRepaired"))
        .Select(e => new { e.TraceId, e.Turn, e.TargetId, e.PayloadJson }).ToArray(),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(14).Select(e => e.Text).ToArray() };
