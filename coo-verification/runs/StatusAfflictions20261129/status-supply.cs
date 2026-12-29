const string owner = "Codex.EquipmentPlacement20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Expected the private status animation test.");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var targets = new[] { input.PlayerEntity, zone.GetReadOnlyEntities().Single(e => e.ID == "17836" && e.BlueprintName == "PeatCutter"),
    zone.GetReadOnlyEntities().Single(e => e.ID == "17880" && e.BlueprintName == "MarlbackScrabbler") };

if (input.TurnManager.TickCount != 5980 || zone.ZoneID != "Overworld.17.7.0" ||
    targets.Any(actor => actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetBodyAfflictions() != CavesOfOoo.Core.BodyAffliction.None))
    throw new System.InvalidOperationException("Cure capture must finish before the save witness.");
var effects = new CavesOfOoo.Core.Effect[] {
    new CavesOfOoo.Core.BurningEffect(3f),
    new CavesOfOoo.Core.PoisonedByGasEffect { Duration = 9 },
    new CavesOfOoo.Core.ElectrifiedEffect(3f),
};
for (int i=0; i<effects.Length; i++)
    if (!targets[i].ApplyEffect(effects[i], null, zone)) throw new System.InvalidOperationException("Capture status did not apply.");
return new { actors = targets.Select(e => e.ID).ToArray(), durations = effects.Select(e => e.Duration).ToArray() };
