var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var b=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.GameBootstrap>();
var i=b.GetComponent<CavesOfOoo.Rendering.InputHandler>();
var t=b.GetType();
var player=(CavesOfOoo.Core.Entity)t.GetField("_player",flags).GetValue(b);
var zone=(CavesOfOoo.Core.Zone)t.GetField("_zone",flags).GetValue(b);
return new {playing=EditorApplication.isPlaying, paused=EditorApplication.isPaused, frames=UnityEngine.Time.frameCount,
 bootstrapPlayer=player==null?null:player.ID, bootstrapZone=zone==null?null:zone.ZoneID,
 camera=UnityEngine.Camera.main==null?null:UnityEngine.Camera.main.name,
 inputPlayer=i==null||i.PlayerEntity==null?null:i.PlayerEntity.ID,inputZone=i==null||i.CurrentZone==null?null:i.CurrentZone.ZoneID,
 inputCamera=i==null||i.CameraFollow==null?null:i.CameraFollow.name};
