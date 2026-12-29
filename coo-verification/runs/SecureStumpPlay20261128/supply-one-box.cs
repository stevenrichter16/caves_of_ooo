const string owner = "Codex.SecureStumpPlay20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")) throw new System.InvalidOperationException("No private Stump game");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var at = zone.GetEntityCell(actor);
var manager = (CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager;
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if (manager.WorldSeed != 65 || input.TurnManager.TickCount != 8450 || zone.ZoneID != "Overworld.2.5.0"
 || at.X != 44 || at.Y != 12 || pack.Objects.Any(e => e.BlueprintName == "CampBox"))
 throw new System.InvalidOperationException("Checkpoint or one-box fixture mismatch");
var box = manager.Factory.CreateEntity("CampBox");
if (!pack.AddObject(box) || !pack.Objects.Contains(box)) throw new System.InvalidOperationException("Could not stage the one box");
return new { supplied = box.ID, bp=box.BlueprintName, hp=actor.GetStatValue("Hitpoints"), tick=input.TurnManager.TickCount };
