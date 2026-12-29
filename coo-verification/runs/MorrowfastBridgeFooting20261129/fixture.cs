const string owner = "Codex.MorrowfastBridgeFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Expected isolated bridge run.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z = input.CurrentZone;
var at = z.GetEntityCell(input.PlayerEntity);
if (z.ZoneID != "Overworld.3.6.0" || at.X != 21 || at.Y != 14)
    throw new InvalidOperationException("Controlled carrier setup requires the retained west-bank player state.");
var f = input.EntityFactory;
var board = f.CreateEntity("GleanersLoadingMarker");
var box = f.CreateEntity("LiningClayParcel");
var shelf = f.CreateEntity("LiningClayReceivingShelf");
var worker = f.CreateEntity("GleanersPorter");
var clay = f.CreateEntity("PreparedLiningClay");
clay.GetPart<CavesOfOoo.Core.StackerPart>().StackCount = 2;
var ledger = board.GetPart<CavesOfOoo.Core.LocalPorterLedgerPart>();
ledger.Worker = worker; ledger.Box = box; ledger.Shelf = shelf;
worker.GetPart<CavesOfOoo.Core.LocalPorterPart>().Ledger = board;
var brain = worker.GetPart<CavesOfOoo.Core.BrainPart>();
brain.CurrentZone = z; brain.Rng = new System.Random(65);
if (!box.GetPart<CavesOfOoo.Core.ContainerPart>().AddItem(clay) || !z.AddEntity(board,21,13) ||
    !z.AddEntity(box,21,13) || !z.AddEntity(worker,22,14) || !z.AddEntity(shelf,27,14))
    throw new InvalidOperationException("Could not place controlled freight fixture.");
input.TurnManager.AddEntity(worker);
foreach (var property in new [] { (name:"board", id:board.ID), (name:"box", id:box.ID), (name:"shelf", id:shelf.ID),
    (name:"worker", id:worker.ID), (name:"clay", id:clay.ID) })
    SessionState.SetString(owner + property.name, property.id);
return new { board = board.ID, worker = worker.ID, shelf = shelf.ID, box = box.ID, clay = clay.ID,
    boxWeight = CavesOfOoo.Core.HandlingService.GetWeight(box), controlled = true };
