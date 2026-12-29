var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var weather=CavesOfOoo.Core.RegionalWeather.Current(zone,input.TurnManager.TickCount,CavesOfOoo.Core.RegionalWeather.PolicyVersion);
return new {zone=zone.ZoneID,tick=input.TurnManager.TickCount,weather.Valid,weather.Window,weather.Season,weather.Raining,weather.UntilTick};
