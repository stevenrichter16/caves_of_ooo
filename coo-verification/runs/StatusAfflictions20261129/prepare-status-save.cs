const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the owned private Continue.");

var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var player = input.PlayerEntity;
var ressa = zone.GetReadOnlyEntities().Single(e => e.ID == "17836");
var at = zone.GetEntityCell(player);
if (input.TurnManager.TickCount != 5980 || at.X != 56 || at.Y != 4)
    throw new System.InvalidOperationException("Expected the matching private fixture.");
var creatureCell = zone.GetCell(58, 6);
if (!creatureCell.Explored || !creatureCell.IsVisible || creatureCell.IsSolid()) throw new System.InvalidOperationException("Unsafe witness cell.");
var factory = ((CavesOfOoo.Core.OverworldZoneManager)input.ZoneManager).Factory;
var creature = factory.CreateEntity("MarlbackScrabbler");
creature.GetPart<CavesOfOoo.Core.BrainPart>().Passive = true;
if (creature.ID != "17880" || !zone.AddEntity(creature,58,6)
    || !player.ApplyEffect(new CavesOfOoo.Core.BurningEffect(3f), null, zone)
    || !ressa.ApplyEffect(new CavesOfOoo.Core.PoisonedByGasEffect { Duration = 9 }, null, zone)
    || !creature.ApplyEffect(new CavesOfOoo.Core.ElectrifiedEffect(3f), null, zone))
    throw new System.InvalidOperationException("Could not apply controlled statuses.");
return new { root, x = at.X, creature = creature.ID };
