var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone; var player=input.PlayerEntity; var pack=player.GetPart<CavesOfOoo.Core.InventoryPart>(); var at=zone.GetEntityCell(player);
var torch=zone.GetReadOnlyEntities().Concat(pack.Objects).Concat(pack.EquippedItems.Values).FirstOrDefault(e=>e.ID=="5af19e50c1904d1bae18f0978a67e61a");
var cell=torch==null?null:zone.GetEntityCell(torch);
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=player.GetStatValue("Hitpoints"),
    torch=torch==null?null:new {id=torch.ID,x=cell?.X,y=cell?.Y,lit=torch.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,
        fuel=torch.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass, thermal=torch.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature,
        carried=pack.Objects.Contains(torch),worn=pack.EquippedItems.Values.Contains(torch)},
    hood=pack.Objects.Any(e=>e.ID=="15125")};
