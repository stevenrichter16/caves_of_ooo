var h=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=h.CurrentZone;
var a=h.PlayerEntity;
var at=z.GetEntityCell(a);
var needed=new HashSet<string>{"9842","10038","9872","10015","9855","9991"};
var entities=z.GetReadOnlyEntities().Where(e=>needed.Contains(e.ID)).Select(e=>{
  var p=z.GetEntityCell(e);
  var pack=e.GetPart<CavesOfOoo.Core.InventoryPart>();
  var stocks=pack==null?null:pack.Objects.Select(o=>new{o.ID,o.BlueprintName,units=o.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray();
  var stops=new[]{(1,0),(0,-1),(0,1),(-1,0),(1,-1),(-1,-1),(1,1),(-1,1)}
    .Select(d=>z.GetCell(p.X+d.Item1,p.Y+d.Item2)).Where(c=>c!=null&&!c.BlocksMovement(a)&&!c.Occupants.Any(o=>o.HasPart<CavesOfOoo.Core.LiquidPoolPart>()))
    .OrderBy(c=>Math.Max(Math.Abs(c.X-at.X),Math.Abs(c.Y-at.Y))).Select(c=>new{c.X,c.Y}).ToArray();
  return new{e.ID,p.X,p.Y,name=e.GetDisplayName(),stocks,stops};
}).ToArray();
var inv=a.GetPart<CavesOfOoo.Core.InventoryPart>();
return new{zone=z.ZoneID,x=at.X,y=at.Y,drams=CavesOfOoo.Core.TradeSystem.GetDrams(a),entities,pack=inv.Objects.Select(e=>new{e.ID,e.BlueprintName,units=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount??1}).ToArray()};
