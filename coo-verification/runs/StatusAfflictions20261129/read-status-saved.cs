const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the owned private Continue.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var ressa = zone.GetReadOnlyEntities().Single(e => e.ID == "17836");
var at = zone.GetEntityCell(player);
var creature = zone.GetReadOnlyEntities().Single(e => e.ID == "17880");
return new { root, turn = input.TurnManager.TickCount, x = at.X, y = at.Y,
    fire = player.GetEffect<CavesOfOoo.Core.BurningEffect>()?.Duration ?? 0,
    gas = ressa.GetEffect<CavesOfOoo.Core.PoisonedByGasEffect>()?.Duration ?? 0,
    shock = creature.GetEffect<CavesOfOoo.Core.ElectrifiedEffect>()?.Duration ?? 0,
    hp = new [] { player.GetStatValue("Hitpoints"), ressa.GetStatValue("Hitpoints"), creature.GetStatValue("Hitpoints") } };
