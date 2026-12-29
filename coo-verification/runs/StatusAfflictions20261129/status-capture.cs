const string owner = "Codex.EquipmentPlacement20261129.";
const string output = "/Users/steven/coo-verification/runs/StatusAfflictions20261129/frames";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected a private Continue.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var renderer = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.ZoneRenderer>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var playerCell = zone.GetEntityCell(player);
if (zone.ZoneID != "Overworld.17.7.0" || input.TurnManager.TickCount != 5980 || player?.ID != "2699"
    || playerCell.X != 56 || playerCell.Y != 4 || input.InventoryUI.IsOpen || !renderer.FlatPixelModeActive)
    throw new System.InvalidOperationException("Expected the private Peat Works checkpoint in the world view.");
var ressa = zone.GetReadOnlyEntities().Single(e => e.ID == "17836" && e.BlueprintName == "PeatCutter");
var ressaCell = zone.GetEntityCell(ressa);
var creatureCell = zone.GetCell(58, 6);
if (!ressaCell.IsVisible || !creatureCell.IsVisible || creatureCell.IsSolid()
    || creatureCell.GetTopVisibleObject()?.BlueprintName != "StoneFloor")
    throw new System.InvalidOperationException("Capture positions have changed.");

var creature = ((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Factory.CreateEntity("MarlbackScrabbler");
creature.GetPart<CavesOfOoo.Core.BrainPart>().Passive = true;
if (!zone.AddEntity(creature, creatureCell.X, creatureCell.Y))
    throw new System.InvalidOperationException("Could not place the controlled creature.");
renderer.MarkDirty();
var targets = new[] { player, ressa, creature };
var effects = new CavesOfOoo.Core.Effect[] {
    new CavesOfOoo.Core.BurningEffect(3f),
    new CavesOfOoo.Core.PoisonedByGasEffect { Duration = 9 },
    new CavesOfOoo.Core.ElectrifiedEffect(3f),
};

var tiles = (UnityEngine.Tilemaps.Tilemap)typeof(CavesOfOoo.Rendering.ZoneRenderer).GetField(
    "_tilemap", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(renderer);
var camera = UnityEngine.Camera.main;
var anchors = targets.Select((actor, index) =>
{
    var cell = zone.GetEntityCell(actor);
    var tile = new UnityEngine.Vector3Int(cell.X, CavesOfOoo.Core.Zone.Height - 1 - cell.Y, 0);
    var center = tiles.GetCellCenterWorld(tile);
    var normalized = camera.WorldToViewportPoint(center);
    var east = camera.WorldToViewportPoint(tiles.GetCellCenterWorld(tile + UnityEngine.Vector3Int.right));
    var north = camera.WorldToViewportPoint(tiles.GetCellCenterWorld(tile + UnityEngine.Vector3Int.up));
    return new { actor.ID, actor.BlueprintName, name = actor.GetDisplayName(), cell.X, cell.Y,
        label = new[] { "burning", "poison", "shock" }[index], u = normalized.x, v = normalized.y,
        du = east.x - normalized.x, dv = north.y - normalized.y };
}).ToArray();
if (anchors.Any(a => a.u < .08f || a.u > .92f || a.v < .10f || a.v > .90f))
    throw new System.InvalidOperationException("Capture bodies are not inside the viewport.");

int turn = input.TurnManager.TickCount;
int[] hitpoints = targets.Select(actor => actor.GetStatValue("Hitpoints")).ToArray();
double start = EditorApplication.timeSinceStartup + .5;
double next = start;
int frameIndex = -8;
int elapsedSamples = 0;
bool applied = false, cured = false;
var lines = new System.Collections.Generic.List<string>();
EditorApplication.CallbackFunction frame = null;
frame = () =>
{
    try
    {
        if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != root
            || input.CurrentZone != zone || input.TurnManager.TickCount != turn)
            throw new System.InvalidOperationException("Private capture ended or world advanced.");
        double now = EditorApplication.timeSinceStartup;
        if (now < next) return;
        next = now + 1d / 12d;

        if (frameIndex == 0 && !applied)
        {
            for (int i = 0; i < targets.Length; i++)
                if (!targets[i].ApplyEffect(effects[i], null, zone))
                    throw new System.InvalidOperationException("A canonical effect failed to apply.");
            renderer.MarkDirty();
            applied = true;
        }

        if (frameIndex == 48 && !cured)
        {
            if (effects.Where((effect, i) => effect.Owner != targets[i] || effect.Duration <= 0).Any())
                throw new System.InvalidOperationException("An active effect did not survive the capture.");
            player.RemoveEffect<CavesOfOoo.Core.BurningEffect>();
            ressa.RemoveEffect<CavesOfOoo.Core.PoisonedByGasEffect>();
            creature.RemoveEffect<CavesOfOoo.Core.ElectrifiedEffect>();
            renderer.MarkDirty();
            cured = true;
        }

        if (frameIndex == 56)
        {
            if (!hitpoints.SequenceEqual(targets.Select(actor => actor.GetStatValue("Hitpoints")))
                || targets.Any(actor => actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetBodyAfflictions() != CavesOfOoo.Core.BodyAffliction.None))
                throw new System.InvalidOperationException("Curing or capture changed hitpoints, or a status remained.");
            System.IO.File.WriteAllLines(System.IO.Path.Combine(output, "capture.tsv"), lines);
            System.IO.File.WriteAllText(System.IO.Path.Combine(output, "done"), $"frames={elapsedSamples}; turn={turn}; applied={applied}; cured={cured}");
            EditorApplication.update -= frame;
            return;
        }

        var phase = frameIndex < 0 ? "control" : frameIndex < 48 ? "effect" : "cured";
        var name = $"{phase}-{frameIndex + 8:D3}.png";
        UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(output, name));
        lines.Add($"{name}\t{now - start:F4}\t{UnityEngine.Time.unscaledTimeAsDouble:F4}\t{string.Join(",", effects.Select(e => e.Owner == null ? 0 : e.Duration))}");
        elapsedSamples++;
        frameIndex++;
    }
    catch (System.Exception ex)
    {
        EditorApplication.update -= frame;
        System.IO.File.WriteAllText(System.IO.Path.Combine(output, "error"), ex.ToString());
    }
};
EditorApplication.update += frame;
return new { anchors, turn, size = new[] { UnityEngine.Screen.width, UnityEngine.Screen.height } };
