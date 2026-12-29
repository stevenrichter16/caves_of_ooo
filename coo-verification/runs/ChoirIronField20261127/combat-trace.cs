var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
return CavesOfOoo.Diagnostics.Diag.Snapshot(8192).Where(e=>e.ActorId==actor.ID&&(e.Category=="damage"||e.Category=="enhancement")).TakeLast(100).ToArray();
