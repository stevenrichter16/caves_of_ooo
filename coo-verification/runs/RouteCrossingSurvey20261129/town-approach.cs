var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var start = zone.GetEntityCell(actor);
if(zone.ZoneID != "Overworld.3.6.0") throw new InvalidOperationException("Wrong town");
var role = typeof(CavesOfOoo.Core.LocalPorterPart);
var route = role.GetMethod("RouteToCell", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var reports = new[]{ (x:22,y:14,name:"Before the bridge"),(x:24,y:14,name:"Bridge"),(x:29,y:14,name:"Beyond the bridge"),(x:34,y:14,name:"Dry Hem approach") }.Select(target => {
    var spot=zone.GetCell(target.Item1,target.Item2);
    var ordinary=CavesOfOoo.Core.FindPath.Search(zone,start.X,start.Y,spot.X,spot.Y,actor:actor,avoidHazards:true);
    var porterWalk=(System.Collections.Generic.List<CavesOfOoo.Core.Cell>)route.Invoke(null,new object[]{actor,spot,zone,null,null});
    return new { target=target.Item3, spot.X,spot.Y, ordinary = ordinary.Usable ? ordinary.Steps.Select(d=>new{ dx=d.Item1,dy=d.Item2 }).ToArray() : null, porterSteps=porterWalk?.Count };
}).ToArray();
var bridge=new[]{ 13,14 }.SelectMany(y=>new[]{23,24,25}.Select(x=>{
    var tile=zone.GetCell(x,y);
    return new { x,y, blocked = tile.BlocksMovement(actor), owners=tile.Objects.Select(e=>new { e.BlueprintName, e.ID, pool=e.HasPart<CavesOfOoo.Core.LiquidPoolPart>()}).ToArray() };
})).ToArray();
return new { start.X,start.Y, tick=input.TurnManager.TickCount, reports, bridge };
