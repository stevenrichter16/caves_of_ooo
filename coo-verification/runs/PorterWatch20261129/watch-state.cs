const string owner = "Codex.PorterWatch20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected an isolated porter-watch run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var worker = zone.GetReadOnlyEntities().Single(e => e.ID == "2697");
var marker = zone.GetReadOnlyEntities().Single(e => e.ID == "2696");
var order = marker.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>();
var box = zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == "2694") ?? order.Box;
var shelf = zone.GetReadOnlyEntities().Single(e => e.ID == "2695");
var workerCell = zone.GetEntityCell(worker);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var watched = (CavesOfOoo.Core.Entity)input.GetType().GetField("_watchedPorter", flags).GetValue(input);
var world = input.ZoneRenderer;
var camera = input.CameraFollow;
var at = zone.GetEntityCell(input.PlayerEntity);
return new { tick = input.TurnManager.TickCount, zone = zone.ZoneID, px = at.X, py = at.Y, hp = input.PlayerEntity.GetStatValue("Hitpoints"),
    worker = worker.ID, wx = workerCell.X, wy = workerCell.Y, visible = workerCell.IsVisible, explored = workerCell.Explored,
    focus = camera.HasOverrideTarget, fx = camera.OverrideZoneCell.x, fy = camera.OverrideZoneCell.y, watching = watched?.ID,
    playing = (bool)input.GetType().GetField("_porterWatchPlaying", flags).GetValue(input),
    reveal = (bool)world.GetType().GetProperty("PorterWatchReveal", flags).GetValue(world),
    dev = CavesOfOoo.Core.DevMode.Enabled, phase = order.Phase.ToString(), order.OrderID, held = box?.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
    shelf = shelf.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e => e.ID).ToArray(),
    escrow = CavesOfOoo.Core.TradeSystem.GetDrams(marker),
    scenes = UnityEngine.SceneManagement.SceneManager.sceneCount };
