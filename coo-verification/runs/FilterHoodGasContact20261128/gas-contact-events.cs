var app=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=app.PlayerEntity;
var rows=CavesOfOoo.Diagnostics.Diag.Snapshot(8192).Where(e=>
    (e.Category=="gas" && ((e.Kind=="Applied"&&e.ActorId=="11384"&&e.TargetId==actor.ID)
        || (e.ActorId=="15125"&&(e.Kind=="MaskDamageReduced"||e.Kind=="MaskIntakeReduced"))))
    || (e.Category=="damage" && e.TargetId==actor.ID && e.Kind=="DamageDealt"));
return new {active=CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("gas"),
    tick=app.TurnManager.TickCount, events=rows.TakeLast(25).Select(e=>new {e.Category,e.Kind,e.Turn,e.ActorId,e.TargetId,e.PayloadJson}).ToArray()};
