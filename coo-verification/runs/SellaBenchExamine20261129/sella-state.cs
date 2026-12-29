const string owner = "Codex.SellaBenchExamine20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (root == null || root != SessionState.GetString(owner + "root", "")) throw new InvalidOperationException("Owned private save required");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player = input.PlayerEntity;
var zone = input.CurrentZone;
var bench = zone.GetReadOnlyEntities().Single(entity => entity.ID == "18456");
var keeper = bench.GetPart<CavesOfOoo.Core.SoddenPreparationPart>().Worker;
Func<CavesOfOoo.Core.Entity, int[]> at = e => zone.GetEntityCell(e) is CavesOfOoo.Core.Cell cell ? new[] { cell.X, cell.Y } : null;
Func<CavesOfOoo.Core.Entity, object[]> items = e => e.GetPart<CavesOfOoo.Core.InventoryPart>().Objects
    .Select(item => (object)new { item.ID, item.BlueprintName, Count = item.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1 }).ToArray();
return new {
    tick = input.TurnManager.TickCount, hp = player.GetStatValue("Hitpoints"), player = at(player), zone = zone.ZoneID,
    playerDrams = CavesOfOoo.Core.TradeSystem.GetDrams(player), pack = items(player),
    bench = new { bench.ID, cell = at(bench), repaired = bench.GetPart<CavesOfOoo.Core.RepairablePart>().Repaired },
    keeper = new { keeper.ID, cell = at(keeper), hp = keeper.GetStatValue("Hitpoints"), drams = CavesOfOoo.Core.TradeSystem.GetDrams(keeper), pack = items(keeper) }
};
