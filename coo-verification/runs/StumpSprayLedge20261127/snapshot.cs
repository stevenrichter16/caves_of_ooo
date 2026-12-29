const string owner = "Codex.StumpSprayLedge20261127.";
const string address = "Overworld.4.4.0";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("No owned Stump run");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var actor = input?.PlayerEntity;
if (zone == null || actor == null)
    return new { ready = false, root };

const System.Reflection.BindingFlags fields = System.Reflection.BindingFlags.Instance
    | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
var renderer = input.ZoneRenderer;
var env = renderer == null ? null : typeof(CavesOfOoo.Rendering.ZoneRenderer).GetField("_envSpriteRenderer", fields)?.GetValue(renderer)
    as CavesOfOoo.Rendering.EnvironmentSpriteRenderer;
var catalog = env == null ? null : typeof(CavesOfOoo.Rendering.EnvironmentSpriteRenderer).GetField("_flatPixelGreybox", fields)?.GetValue(env)
    as CavesOfOoo.Rendering.FlatPixelGreyboxCatalog;
var overlay = env == null ? null : typeof(CavesOfOoo.Rendering.EnvironmentSpriteRenderer).GetField("_overlayTilemap", fields)?.GetValue(env)
    as UnityEngine.Tilemaps.Tilemap;
var ground = renderer?.BgTilemap;

System.Func<UnityEngine.Sprite, object> Sprite = sprite => sprite == null ? null : new
{
    sprite.name,
    texture = sprite.texture.name,
    frame = (int)sprite.rect.x / 16,
    x = sprite.rect.x,
    y = sprite.rect.y,
    width = sprite.rect.width,
    height = sprite.rect.height
};

System.Func<int, int, object> CellAt = (x, y) =>
{
    var cell = zone.GetCell(x, y);
    var tileState = zone.TileState.Get(x, y);
    var tilePosition = new UnityEngine.Vector3Int(x, CavesOfOoo.Core.Zone.Height - 1 - y, 0);
    var view = default(CavesOfOoo.Rendering.FlatPixelGreyboxCell);
    bool presentation = catalog != null && catalog.TryResolvePresentation(zone, x, y, out view);
    return new
    {
        x,
        y,
        visible = cell.IsVisible,
        explored = cell.Explored,
        blocks = cell.BlocksMovement(),
        entities = cell.Objects.Select(entity =>
        {
            var physics = entity.GetPart<CavesOfOoo.Core.PhysicsPart>();
            var pool = entity.GetPart<CavesOfOoo.Core.LiquidPoolPart>();
            var damage = entity.GetPart<CavesOfOoo.Core.DestructiblePart>();
            return new
            {
                entity.ID,
                entity.BlueprintName,
                solid = physics?.Solid,
                hp = damage?.HP,
                wallGone = damage?.Gone,
                liquid = pool?.LiquidId,
                volume = pool?.Volume,
                fishWater = entity.HasTag("FishWater")
            };
        }).ToArray(),
        state = tileState == null ? null : new
        {
            tileState.Heat,
            tileState.Cold,
            tileState.Charge,
            tileState.Cloud,
            tileState.CloudTurns,
            coatings = tileState.Coatings.Select(layer => new { layer.Id, layer.Turns, layer.ProjectionOwnerId }).ToArray()
        },
        presentation = !presentation ? null : new
        {
            owner = view.Owner?.ID,
            blueprint = view.Owner?.BlueprintName,
            kind = view.Kind.ToString(),
            ground = view.GroundKind.ToString(),
            view.Remembered,
            view.NativeForeground,
            view.BlocksMovement,
            foregroundFrame = Sprite(view.ForegroundTile?.sprite),
            groundFrame = Sprite(view.GroundTile?.sprite),
            decorationFrame = Sprite(view.GroundDecorationTile?.sprite)
        },
        submittedForeground = Sprite(overlay?.GetSprite(tilePosition)),
        submittedGround = Sprite(ground?.GetSprite(tilePosition))
    };
};

var position = zone.GetEntityCell(actor);
var inventory = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var weather = CavesOfOoo.Core.RegionalWeather.Current(zone, CavesOfOoo.Core.WorldClock.CurrentTick,
    CavesOfOoo.Core.RegionalWeather.PolicyVersion);
return new
{
    ready = true,
    root,
    zone = zone.ZoneID,
    seed = (input.ZoneManager as CavesOfOoo.Core.OverworldZoneManager)?.WorldSeed,
    player = actor.ID,
    x = position?.X,
    y = position?.Y,
    hp = actor.GetStatValue("Hitpoints"),
    tick = input.TurnManager.TickCount,
    clock = CavesOfOoo.Core.WorldClock.CurrentTick,
    weather = new { weather.Valid, weather.Raining, weather.Season, weather.Window },
    rendered = env?.FlatPixelGreyboxEnabled,
    zone.EntityVersion,
    active = zone.ZoneID == address ? new { water = CellAt(41, 20), wall = CellAt(41, 21), south = CellAt(41, 22) } : null,
    flasks = inventory?.Objects.Where(item => item.GetPart<CavesOfOoo.Core.LiquidVesselPart>() != null)
        .Select(item =>
        {
            var vessel = item.GetPart<CavesOfOoo.Core.LiquidVesselPart>();
            return new { item.ID, item.BlueprintName, vessel.LiquidId, vessel.Volume, vessel.Capacity };
        }).ToArray(),
    playerForm = actor.GetProperty("StartingBuild"),
    log = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(entry => entry.Text).ToArray()
};
