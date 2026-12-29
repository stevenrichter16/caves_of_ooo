var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var z=input.CurrentZone;
var at=z.GetEntityCell(actor);
var tile=z.GetCell(PROBE_X,PROBE_Y);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
return new {
 zone=z.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"), mode=typeof(CavesOfOoo.Rendering.InputHandler).GetField("_inputState",f).GetValue(input).ToString(),
 effects=actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().Select(e=>new{type=e.GetType().Name,e.Duration}).ToArray(),
 target=new {x=tile.X,y=tile.Y,visible=tile.IsVisible,passable=tile.IsPassable(),ice=z.TileState.CoatingTurns(tile.X,tile.Y,"ice"),water=z.TileState.CoatingTurns(tile.X,tile.Y,"water"),
 contents=tile.Objects.Select(e=>new{e.ID,e.BlueprintName,name=e.GetDisplayName(),liquid=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.LiquidId,volume=e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()?.Volume,armed=e.GetPart<CavesOfOoo.Core.SpringTrapPart>()?.Armed,kind=e.GetPart<CavesOfOoo.Core.SpringTrapPart>()?.Kind}).ToArray()},
 load=pack.Objects.Where(e=>e.BlueprintName=="SpringTrap"||e.BlueprintName=="FrostLichen"||e.HasPart<CavesOfOoo.Core.LiquidVesselPart>()).Select(e=>new{e.ID,e.BlueprintName,
   count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1,
   volume=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.Volume,liquid=e.GetPart<CavesOfOoo.Core.LiquidVesselPart>()?.LiquidId,
   loaded=e.GetPart<CavesOfOoo.Core.SpringTrapKitPart>()?.Loaded,kind=e.GetPart<CavesOfOoo.Core.SpringTrapKitPart>()?.Kind}).ToArray(),
 log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(16).Select(e=>e.Text).ToArray()};
