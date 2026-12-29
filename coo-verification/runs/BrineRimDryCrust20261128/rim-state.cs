var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var position = zone.GetEntityCell(actor);
var location = CavesOfOoo.Core.WorldLocationContext.For(zone);
var rimZone = zone.ZoneID=="Overworld.17.13.0" ? zone : location.CachedZones["Overworld.17.13.0"];
var manager = input.TurnManager;
var weather = CavesOfOoo.Core.RegionalWeather.Current(rimZone, manager.TickCount, CavesOfOoo.Core.RegionalWeather.PolicyVersion);
var held = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
return new {
  zone = zone.ZoneID, position = new[]{position.X,position.Y}, tick = manager.TickCount,
  coatDuration = actor.GetEffect<CavesOfOoo.Core.SteepedAcidEffect>()?.Duration, hp = actor.GetStatValue("Hitpoints"), shock=actor.GetStatValue("ElectricResistance"), rain = weather.Raining, valid = weather.Valid, weather.Window,
  pack = held.Objects.Select(e=>new {e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount,liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume}),
  worn = held.EquippedItems.Values.Distinct().Select(e=>new {e.ID,e.BlueprintName,display=e.GetDisplayName(), coat=e.Parts.OfType<CavesOfOoo.Core.EnhancementSteeped>().Select(c=>new {c.Kind,c.Amount,c.TurnsLeft,c.TurnsTotal}).ToArray()}),
  rim = Enumerable.Range(12,4).Select(y=>new {
    y, interior=rimZone.GetCell(40,y).IsInterior, visible=rimZone.GetCell(40,y).IsVisible, blocked=rimZone.GetCell(40,y).BlocksMovement(actor),
    actors=rimZone.GetCell(40,y).Objects.Select(e=>new {e.ID,e.BlueprintName,parts=e.Parts.Select(p=>p.Name),volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume, spent=e.GetPart<CavesOfOoo.Core.BrineRimStockPart>()?.Spent})})
};
