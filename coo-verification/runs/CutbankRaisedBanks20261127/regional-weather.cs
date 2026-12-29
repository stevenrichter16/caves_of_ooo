var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
int tick=input.TurnManager.TickCount;
var atStart=CavesOfOoo.Core.RegionalWeather.Current(zone,7230,CavesOfOoo.Core.RegionalWeather.PolicyVersion);
var current=CavesOfOoo.Core.RegionalWeather.Current(zone,tick,CavesOfOoo.Core.RegionalWeather.PolicyVersion);
return new {atStart=new{tick=7230,atStart.Valid,atStart.Raining,atStart.Window},current=new{tick,current.Valid,current.Raining,current.Window}};
