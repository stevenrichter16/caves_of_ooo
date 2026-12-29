
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var zone = input.CurrentZone;
var at = zone.GetEntityCell(actor);
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
System.Func<CavesOfOoo.Core.Entity,object> item = e => new {
    e.ID,e.BlueprintName,name=e.GetDisplayName(),count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
    holder=e.GetPart<CavesOfOoo.Core.PhysicsPart>()?.InInventory?.ID,
    value=e.GetPart<CavesOfOoo.Core.CommercePart>()?.Value,
    fuel=e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,
    light=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,
    liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume,
};
var targets = zone.GetReadOnlyEntities().Where(e => e.ID=="7187" || e.ID=="7132" || e.BlueprintName=="ChoirIronVein"
    || e.BlueprintName=="CampHearth" || e.HasPart<CavesOfOoo.Core.CampfirePart>()
    || e.HasTag("Creature") || e.HasPart<CavesOfOoo.Core.FieldHarvestPart>() || e.HasPart<CavesOfOoo.Core.HarvestablePart>()
    || e.BlueprintName=="SalvagedTimber" || e.BlueprintName=="FireMoss" || e.BlueprintName=="KnotflaxChaff" || e.BlueprintName=="RawMeat" ).Select(e => {
    var c = zone.GetEntityCell(e);
    return new { e.ID,e.BlueprintName,name=e.GetDisplayName(),x=c.X,y=c.Y,c.IsVisible,
        request=e.GetPart<CavesOfOoo.Core.RegionalRequestPart>()?.DefinitionId,
        cookingFire=e.HasPart<CavesOfOoo.Core.CampfirePart>(),
        fuel=e.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,
        heat=e.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature,
        light=e.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,
        install=e.GetPart<CavesOfOoo.Core.InstallablePart>()?.State,
        marker=e.GetPart<CavesOfOoo.Core.InstallationMarkerPart>()?.InstallationId,
        stock=e.HasPart<CavesOfOoo.Core.TraderPart>() ? e.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Select(item).ToArray() : null };
}).ToArray();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),actor=actor.ID,pack=pack.Objects.Select(item).ToArray(), targets,
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(32).Select(e=>e.Text).ToArray()};