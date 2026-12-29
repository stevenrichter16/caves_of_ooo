const string owner = "Codex.MorrowfastBridgeFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected isolated bridge run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
var board = z.GetReadOnlyEntities().Single(e => e.ID == SessionState.GetString(owner+"board", ""));
var shelf = z.GetReadOnlyEntities().Single(e => e.ID == SessionState.GetString(owner+"shelf", ""));
var worker = z.GetReadOnlyEntities().Single(e => e.ID == SessionState.GetString(owner+"worker", ""));
var ledger = board.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>();
var boxId = SessionState.GetString(owner+"box", "");
var box = z.GetReadOnlyEntities().FirstOrDefault(e => e.ID == boxId)
    ?? worker.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.FirstOrDefault(e => e.ID == boxId)
    ?? shelf.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.FirstOrDefault(e => e.ID == boxId);
var clay = box?.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Single();
var at = z.GetEntityCell(worker);
return new { tick = input.TurnManager.TickCount, at.X, at.Y, hp = worker.GetStatValue("Hitpoints"),
    wet = worker.HasEffect<CavesOfOoo.Core.WetEffect>(), coat = worker.HasEffect<CavesOfOoo.Core.LiquidCoveredEffect>(),
    stage = ledger.Phase.ToString(), order = ledger.OrderID, ledger.Fare, board = board.ID, box = box?.ID, clay = clay?.ID,
    count = clay?.GetPart<CavesOfOoo.Core.StackerPart>().StackCount,
    holder = box?.GetPart<CavesOfOoo.Core.PhysicsPart>().InInventory?.ID,
    receiving = shelf.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>e.ID).ToArray(),
    escrow = CavesOfOoo.Core.TradeSystem.GetDrams(board), workerMoney = CavesOfOoo.Core.TradeSystem.GetDrams(worker),
    playerMoney = CavesOfOoo.Core.TradeSystem.GetDrams(input.PlayerEntity) };
