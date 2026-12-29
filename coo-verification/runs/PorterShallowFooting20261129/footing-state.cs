var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
if (!EditorApplication.isPlaying || zone.ZoneID != "Overworld.11.10.0" || CavesOfOoo.Core.SaveGameService.SaveRootOverride == null)
    throw new InvalidOperationException("The isolated Gleaners fixture is unavailable.");
var ledger = zone.GetReadOnlyEntities().Select(e => e.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>())
    .Single(p => p != null && p.Worker.ID.ToString() == "2697");
var worker = ledger.Worker;
var at = zone.GetEntityCell(worker);
var here = zone.GetEntityCell(player);
var tile = zone.GetCell(27,19);
var footing = zone.TileState.Get(tile.X,tile.Y);
var part = player.GetPart<CavesOfOoo.Core.ActivatedAbilitiesPart>();
var route = (System.Collections.Generic.List<CavesOfOoo.Core.Cell>)typeof(CavesOfOoo.Core.LocalPorterPart)
    .GetMethod("Route",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
    .Invoke(null,new object[]{worker,ledger.Shelf,zone,null});
var cone = CavesOfOoo.Core.SpellTargeting.GetConeCells(zone,player,here.X,here.Y,-1,0,2);
return new {
    tick=input.TurnManager.TickCount, zone=zone.ZoneID, player=new[]{here.X,here.Y}, porter=new[]{at.X,at.Y},
    worker=worker.ID.ToString(), workerHp=worker.GetStatValue("Hitpoints"), wetWorker=worker.HasEffect<CavesOfOoo.Core.WetEffect>(),
    order=ledger.OrderID, phase=ledger.Phase.ToString(), fare=ledger.Fare, box=ledger.Box.ID.ToString(),
    holder=ledger.Box.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID.ToString(),
    shelf=ledger.Shelf.ID.ToString(), delivered=ledger.Shelf.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Contains(ledger.Box),
    cargo=ledger.Box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>e.ID.ToString()).ToArray(),
    water=zone.TileState.CoatingTurns(tile.X,tile.Y,"water"), charge=footing == null ? 0 : footing.Charge,
    pool=tile.Occupants.Any(e=>e.GetPart<CavesOfOoo.Core.LiquidPoolPart>()!=null),
    ground=tile.Occupants.Where(e=>e.HasTag("Terrain")).Select(e=>e.BlueprintName).ToArray(),
    route=route == null ? null : route.Select(cell=>new[]{cell.X,cell.Y}).ToArray(),
    abilities=Enumerable.Range(0,10).Select(i=>new{slot=i+1,command=part.GetAbilityBySlot(i)?.Command}).Where(x=>x.command!=null).ToArray(),
    cone=cone.Select(p=>new[]{p.X,p.Y}).ToArray(),
    targeted=CavesOfOoo.Core.SpellTargeting.GetCreaturesInCone(zone,player,here.X,here.Y,-1,0,2,false)
       .Select(e=>e.GetDisplayName()).ToArray()
};
