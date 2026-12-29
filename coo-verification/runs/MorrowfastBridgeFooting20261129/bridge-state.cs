const string owner = "Codex.MorrowfastBridgeFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected isolated bridge run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
if (zone.ZoneID != "Overworld.3.6.0") throw new InvalidOperationException("Expected Morrowfast.");
var at = zone.GetEntityCell(actor);
var bridge = CavesOfOoo.Core.MorrowfastSceneRuntime.FindOwner(zone, "western-footbridge");
var actual = zone.GetCell(23,14);
var westPool = actual.Objects.Select(e => e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()).First(p => p != null);
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var route = typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("RouteToCell", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var path = (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null,new object[]{actor,zone.GetCell(27,14),zone,null,null});
return new { mode = input.GetType().GetField("_inputState",flags).GetValue(input).ToString(), tick = input.TurnManager.TickCount, at.X, at.Y, hp = actor.GetStatValue("Hitpoints"),
    wet = actor.HasEffect<CavesOfOoo.Core.WetEffect>(), coat = actor.HasEffect<CavesOfOoo.Core.LiquidCoveredEffect>(),
    bridge = bridge?.ID, pool = westPool.ParentEntity.ID, volume = westPool.Volume,
    grounding = CavesOfOoo.Core.CellStatusReadout.GroundLine(zone, actual), deckBlocks = actual.BlocksMovement(actor),
    route = path?.Select(c => new { c.X,c.Y }).ToArray(),
    pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName.StartsWith("Hearthbulb"))
        .Select(e => new { e.ID, e.BlueprintName, count = e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray() };
