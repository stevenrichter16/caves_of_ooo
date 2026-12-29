var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var playerAt=zone.GetEntityCell(actor);
var world=CavesOfOoo.Core.WorldLocationContext.For(zone);
var cartZone=zone.ZoneID=="Overworld.10.11.0"?zone:world.CachedZones["Overworld.10.11.0"];
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var carts=cartZone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="OverturnedCart").Select(e=>{
    var h=e.GetPart<CavesOfOoo.Core.CartHarnessPart>();
    var c=cartZone.GetEntityCell(e);
    return new {e.ID,c.X,c.Y,c.IsVisible,cut=h?.Cut,charred=h?.Charred,hp=e.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP,
        burning=e.GetEffect<CavesOfOoo.Core.BurningEffect>()?.Duration,temperature=e.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature};
}).ToArray();
var flagged=new[]{"WaysiteNoteCarriage1","WaysiteNoteCarriage2","Sack","StrongBox"};
return new {
    zone=zone.ZoneID,x=playerAt?.X,y=playerAt?.Y,player=actor.ID,hp=actor.GetStatValue("Hitpoints"),tick=input.TurnManager.TickCount,
    rain=CavesOfOoo.Core.RegionalWeather.Current(cartZone,input.TurnManager.TickCount,CavesOfOoo.Core.RegionalWeather.PolicyVersion).Raining,
    drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),
    pack=pack.Objects.Select(e=>new {e.ID,e.BlueprintName,count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
        liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume}).ToArray(),
    worn=pack.EquippedItems.Values.Distinct().Select(e=>new {e.ID,e.BlueprintName}).ToArray(),
    carts=carts,
    wayGoods=cartZone.GetReadOnlyEntities().Where(e=>flagged.Contains(e.BlueprintName)&&cartZone.GetEntityCell(e)?.Y<=4)
        .Select(e=>new {e.ID,e.BlueprintName,contents=e.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(i=>i.ID).ToArray()}).ToArray()
};
