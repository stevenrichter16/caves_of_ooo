var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
var at = zone.GetEntityCell(actor);
var f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var entities = zone.GetReadOnlyEntities().Where(e => e != actor && e.HasTag("Creature")).Select(e => new { entity = e, cell = zone.GetEntityCell(e) })
    .Where(e => e.cell != null && System.Math.Max(System.Math.Abs(e.cell.X - at.X), System.Math.Abs(e.cell.Y - at.Y)) <= 10)
    .OrderBy(e => System.Math.Max(System.Math.Abs(e.cell.X - at.X), System.Math.Abs(e.cell.Y - at.Y)))
    .Select(e => new { id = e.entity.ID, bp = e.entity.BlueprintName, x = e.cell.X, y = e.cell.Y, visible = e.cell.IsVisible, hp = e.entity.GetStatValue("Hitpoints") }).ToArray();
return new { at.X, at.Y, zone = zone.ZoneID, tick = input.TurnManager.TickCount, hp = actor.GetStatValue("Hitpoints"), entities,
    mode = typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(),
    status = actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>().GetAllEffects().Select(e => new { type = e.GetType().Name, duration = e.Duration, owner = e.Owner.ID }).ToArray() };
