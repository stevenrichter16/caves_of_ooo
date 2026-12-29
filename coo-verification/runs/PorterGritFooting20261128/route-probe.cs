var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var player=input.PlayerEntity;
var here=zone.GetEntityCell(player);
var ledger=zone.GetReadOnlyEntities().Select(e=>e.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>()).SingleOrDefault(p=>p!=null && p.Worker?.BlueprintName=="GleanersPorter");
if(ledger==null) throw new InvalidOperationException("Retained Gleaners porter unavailable");
var get=typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("Route",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
var route=(System.Collections.Generic.List<CavesOfOoo.Core.Cell>)get.Invoke(null,new object[]{ledger.Worker,ledger.Shelf,zone,null});
var worker=zone.GetEntityCell(ledger.Worker);
return new {tick=input.TurnManager.TickCount, x=here.X, y=here.Y, ledger.Phase, ledger.Note, worker=ledger.Worker.ID,
    atX=worker.X, atY=worker.Y, box=ledger.Box.ID, custody=ledger.Box.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID,
    route=route?.Take(8).Select(c=>new {c.X,c.Y,c.IsVisible, occupants=c.Objects.Select(e=>e.BlueprintName).ToArray()}).ToArray(),
    nearby=zone.GetReadOnlyEntities().Where(e=>e.HasTag("Creature") && zone.GetEntityCell(e) is CavesOfOoo.Core.Cell
    && Math.Max(Math.Abs(zone.GetEntityCell(e).X-worker.X),Math.Abs(zone.GetEntityCell(e).Y-worker.Y))<7)
    .Select(e=>new{e.ID,e.BlueprintName,X=zone.GetEntityCell(e).X,Y=zone.GetEntityCell(e).Y}).ToArray(),
    stock=player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Select(e=>e.BlueprintName).ToArray()};
