var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var zone=input.CurrentZone;
var at=zone.GetEntityCell(actor);
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var torch=pack.Objects.Concat(pack.EquippedItems.Values).FirstOrDefault(i=>i.BlueprintName=="Torch");
var gas=actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().OfType<CavesOfOoo.Core.PoisonedByGasEffect>().FirstOrDefault();
var items=zone.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.GasPoolPart>() || e.HasPart<CavesOfOoo.Core.BurnOffGasPart>()).Select(e=>new { ent=e, cell=zone.GetEntityCell(e)}).Where(e=>e.cell!=null)
    .OrderBy(e=>System.Math.Max(System.Math.Abs(e.cell.X-at.X),System.Math.Abs(e.cell.Y-at.Y))).Take(20)
    .Select(e=>new{ id=e.ent.ID, bp=e.ent.BlueprintName, x=e.cell.X,y=e.cell.Y, visible=e.cell.IsVisible, gasId=e.ent.GetPart<CavesOfOoo.Core.GasPoolPart>()?.GasId??e.ent.GetPart<CavesOfOoo.Core.BurnOffGasPart>()?.GasId, density=e.ent.GetPart<CavesOfOoo.Core.GasPoolPart>()?.Density, creator=e.ent.GetPart<CavesOfOoo.Core.GasPoolPart>()?.Creator?.ID, hp=e.ent.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP, burn=e.ent.GetPart<CavesOfOoo.Core.BurnOffGasPart>()?.DamageTaken, temperature=e.ent.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature }).ToArray();
return new {zone=zone.ZoneID, x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),items,
 gas=gas==null?null:new{type=gas.GetType().Name,gas.Duration,gas.GasTypeKey,gas.DamagePerTurn,source=gas.DamageSource?.ID},
 torch=torch==null?null:new{id=torch.ID,lit=torch.GetPart<CavesOfOoo.Core.LightSourcePart>()?.Enabled,fuel=torch.GetPart<CavesOfOoo.Core.FuelPart>()?.FuelMass,temperature=torch.GetPart<CavesOfOoo.Core.ThermalPart>()?.Temperature,equipped=pack.EquippedItems.Values.Contains(torch)},
 pad=pack.Objects.Where(i=>i.BlueprintName=="SumpsievePad").Select(i=>new{i.ID,count=i.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray(),
 mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(),
 log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(20).Select(i=>i.Text).ToArray() };
