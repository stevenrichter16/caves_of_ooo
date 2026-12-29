var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input?.CurrentZone;
var resident = zone.GetReadOnlyEntities().Single(e => e.ID == "10062");
var goal = resident.GetPart<CavesOfOoo.Core.BrainPart>().PeekGoal() as CavesOfOoo.Core.VisitWaterSourceGoal;
var source = zone.GetReadOnlyEntities().Single(e => e.ID == "10242");
return new { exactOwner = object.ReferenceEquals(goal?.Source, source), exactZone = zone.ZoneID == goal?.ZoneId,
    ground = zone.GetEntityCell(source)?.Objects.Contains(source) == true, tick = input.TurnManager.TickCount };
