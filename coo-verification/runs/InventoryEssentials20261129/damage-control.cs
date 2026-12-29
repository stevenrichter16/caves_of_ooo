const string owner = "Codex.InventoryEssentials20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || string.IsNullOrEmpty(root) || root != SessionState.GetString(owner + "root", ""))
    throw new InvalidOperationException("Private run only");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor = input.PlayerEntity;
var dagger = actor.GetPart<CavesOfOoo.Core.InventoryPart>().EquippedItems.Values.Single(i=>i.ID=="2721" && i.BlueprintName=="Dagger");
if (dagger.GetPart<CavesOfOoo.Core.PhysicsPart>().Equipped != actor || dagger.HasEffect<CavesOfOoo.Core.BrokenEffect>()
    || dagger.GetPart<CavesOfOoo.Core.RepairablePart>() == null) throw new InvalidOperationException("Wrong repair control");
if (!dagger.ApplyEffect(new CavesOfOoo.Core.BrokenEffect())) throw new InvalidOperationException("Damage control failed");
return new { dagger.ID, dagger.BlueprintName, tick=CavesOfOoo.Core.WorldClock.CurrentTick, suppliedDamage=true };
