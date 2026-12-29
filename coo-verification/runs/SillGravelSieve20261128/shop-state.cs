var h=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=h.CurrentZone;
var a=h.PlayerEntity;
var at=z.GetEntityCell(a);
var merchants=z.GetReadOnlyEntities().Where(e=>e.HasTag("Creature")&&e!=a).Select(e=>{
 var p=z.GetEntityCell(e);
 var items=e.GetPart<CavesOfOoo.Core.InventoryPart>()?.Objects.Where(o=>o.BlueprintName=="HandSieve"||o.BlueprintName=="LiquidFlask").Select(o=>new{o.ID,o.BlueprintName}).ToArray();
 var stops=new[]{(1,0),(0,-1),(0,1),(-1,0),(1,-1),(-1,-1),(1,1),(-1,1)}.Select(d=>z.GetCell(p.X+d.Item1,p.Y+d.Item2))
  .Where(c=> c!=null&&!c.BlocksMovement(a)&&!c.Occupants.Any(o=>o.HasPart<CavesOfOoo.Core.LiquidPoolPart>())).Select(c=>new{c.X,c.Y}).ToArray();
 return new{e.ID,e.BlueprintName,name=e.GetDisplayName(),hp=e.GetStatValue("Hitpoints"),p.X,p.Y,items,stops};
}).Where(e=>e.items!=null&&e.items.Length>0).ToArray();
var pack=a.GetPart<CavesOfOoo.Core.InventoryPart>();
return new{zone=z.ZoneID,at.X,at.Y,tick=h.TurnManager.TickCount,hp=a.GetStatValue("Hitpoints"),drams=CavesOfOoo.Core.TradeSystem.GetDrams(a),
  weight=pack.GetCarriedWeight(),cap=pack.MaxWeight,merchants};
