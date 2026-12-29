var app=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=app.PlayerEntity;
var entries=CavesOfOoo.Diagnostics.Diag.Snapshot(8192)
    .Where(e=>(e.ActorId=="33194" && (e.Kind=="TacticUsed"||e.PayloadJson?.Contains("CommandSlam")==true))
        || (e.ActorId==actor.ID && e.Kind=="EquipmentBraceAbsorbed"));
return entries.TakeLast(40).Select(e=>new{e.Category,e.Kind,e.Turn,e.ActorId,e.TargetId,e.PayloadJson}).ToArray();
