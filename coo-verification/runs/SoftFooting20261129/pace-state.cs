const string owner = "Codex.EquipmentPlacement20261129.";
if (!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride == null
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != SessionState.GetString(owner+"root", ""))
    throw new InvalidOperationException("Observe only the private Gleaners pace run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var player=input.PlayerEntity;
if (zone.ZoneID!="Overworld.11.10.0") throw new InvalidOperationException("Need the exact Gleaners zone.");
var ledger=zone.GetReadOnlyEntities().Select(e=>e.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>())
    .Single(p=>p?.Worker?.ID=="2697");
var worker=ledger.Worker;
var pack=worker.GetPart<CavesOfOoo.Core.InventoryPart>();
Func<CavesOfOoo.Core.Entity, int[]> Position = e => {
    var cell = zone.GetEntityCell(e);
    return cell == null ? null : new[] { cell.X, cell.Y };
};
var route=(System.Collections.Generic.List<CavesOfOoo.Core.Cell>)typeof(CavesOfOoo.Core.LocalPorterPart)
    .GetMethod("Route",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)
    .Invoke(null,new object[]{worker,ledger.Shelf,zone,null});
return new { tick=input.TurnManager.TickCount, zone=zone.ZoneID, player=Position(player), worker=worker.ID,
    porter=Position(worker), marker=Position(ledger.ParentEntity), markerId=ledger.ParentEntity.ID,
    Box=ledger.Box.ID, boxAt=Position(ledger.Box), held=ledger.Box.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID,
    cargo=ledger.Box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>e.ID).ToArray(),
    phase=ledger.Phase.ToString(), ledger.OrderID, ledger.Fare, workerHp=worker.GetStatValue("Hitpoints"),
    speed=input.TurnManager.GetSpeed(worker), energy=input.TurnManager.GetEnergy(worker),
    playerSpeed=input.TurnManager.GetSpeed(player), playerHp=player.GetStatValue("Hitpoints"),
    purse=CavesOfOoo.Core.TradeSystem.GetDrams(player), pay=CavesOfOoo.Core.TradeSystem.GetDrams(worker),
    shelf=ledger.Shelf.ID, shelfContents=ledger.Shelf.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>e.ID).ToArray(),
    gear=pack.GetAllEquipped().Select(e=>new{e.ID,e.BlueprintName}).ToArray(),
    route=route?.Select(c=>new[]{c.X,c.Y}).ToArray()
};
