var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player = input.PlayerEntity;
var pack = player.GetPart<CavesOfOoo.Core.InventoryPart>();
var zone = input.CurrentZone;
var here = zone.GetEntityCell(player);
var locker = zone.GetReadOnlyEntities().FirstOrDefault(e => e.BlueprintName == "SoddenWorksLocker");
var lockerAt = locker == null ? null : zone.GetEntityCell(locker);
var status = player.GetPart<CavesOfOoo.Core.StatusEffectsPart>();
var ground = Enumerable.Range(0, 9).Select(i => zone.GetCell(here.X + i % 3 - 1, here.Y + i / 3 - 1)).Where(c => c != null);
return new {
    zone=zone.ZoneID, x=here.X, y=here.Y, tick=input.TurnManager.TickCount,hp=player.GetStatValue("Hitpoints"),
    resistance=player.GetStatValue("ElectricResistance"),weight=pack.GetCarriedWeight(),
    charge=player.GetEffect<CavesOfOoo.Core.ElectrifiedEffect>()?.Charge,
    duration=player.GetEffect<CavesOfOoo.Core.ElectrifiedEffect>()?.Duration,
    wet=player.GetEffect<CavesOfOoo.Core.WetEffect>()?.Moisture,
    stun=player.GetEffect<CavesOfOoo.Core.StunnedEffect>()?.Duration,blocked=status?.IsActionBlocked(),
    locker=locker==null ? null : new {id=locker.ID,x=lockerAt?.X,y=lockerAt?.Y, contents=locker.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>new {id=e.ID,bp=e.BlueprintName}).ToArray()},
    pack=pack.Objects.Where(e=>e.BlueprintName=="GroundwireScreen"||e.GetPart<CavesOfOoo.Core.TonicPart>()!=null||e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()!=null)
        .Select(e=>new{id=e.ID,bp=e.BlueprintName,name=e.GetDisplayName(),liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume}).ToArray(),
    equipped=pack.EquippedItems.Select(p=>new {id=p.Value.ID,bp=p.Value.BlueprintName}).Distinct().ToArray(),
    tiles=ground.Select(c=>new {c.X,c.Y, charge=zone.TileState.Charge(c.X,c.Y), 
        coatings=zone.TileState.Get(c.X,c.Y)?.Coatings.Select(p=>new {p.Id,p.Turns}).ToArray(),
        pools=c.Objects.Where(e=>e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()!=null).Select(e=>new {id=e.ID,vol=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>().Volume}).ToArray()}).ToArray()
};
