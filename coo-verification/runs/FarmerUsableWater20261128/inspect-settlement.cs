var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var at=zone.GetEntityCell(actor);
var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
var source=typeof(CavesOfOoo.Core.WellPart).Assembly.GetType("CavesOfOoo.Core.WellDrinkingService").GetMethod("SourceAvailable",flags);
var instance=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public;
var farmers=zone.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.AIWellVisitorPart>()).Select(e=>new {
    e.ID,e.BlueprintName,name=e.GetDisplayName(),x=zone.GetEntityCell(e).X,y=zone.GetEntityCell(e).Y,
    chance=e.GetPart<CavesOfOoo.Core.AIWellVisitorPart>().Chance,currentGoal=e.GetPart<CavesOfOoo.Core.BrainPart>().PeekGoal()?.GetType().Name,
    route=e.GetPart<CavesOfOoo.Core.BrainPart>().PeekGoal()?.GetDetails(),
    sourceId=(e.GetPart<CavesOfOoo.Core.BrainPart>().PeekGoal()?.GetType().GetField("Source",instance)?.GetValue(e.GetPart<CavesOfOoo.Core.BrainPart>().PeekGoal()) as CavesOfOoo.Core.Entity)?.ID,
    health=e.GetStatValue("Hitpoints")}).ToArray();
var wells=zone.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.WellPart>()).Select(e=>new{
    e.ID,e.BlueprintName,name=e.GetDisplayName(),x=zone.GetEntityCell(e).X,y=zone.GetEntityCell(e).Y,
    e.GetPart<CavesOfOoo.Core.WellPart>().Stock,available=(bool)source.Invoke(null,new object[]{e.GetPart<CavesOfOoo.Core.WellPart>(),zone,true})
}).ToArray();
return new {zone=zone.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,farmers,wells};
