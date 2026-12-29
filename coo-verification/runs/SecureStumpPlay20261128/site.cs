const string owner = "Codex.SecureStumpPlay20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", "")) throw new System.InvalidOperationException("No private Stump game");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var place = zone.GetEntityCell(actor);
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var objects = zone.GetReadOnlyEntities().Where(e => e.BlueprintName == "CampBox" || e.ID == "71547").Select(e => new {
    e.ID, e.BlueprintName, x=zone.GetEntityCell(e).X, y=zone.GetEntityCell(e).Y, 
    condition=e.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP,
    stock=e.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(v=>new {v.ID,v.BlueprintName, count=v.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1}).ToArray()
}).ToArray();
return new { x=place?.X,y=place?.Y,hp=actor.GetStatValue("Hitpoints"),tick=input.TurnManager.TickCount,objects,
    pack=pack.Objects.Select(e=>new {e.ID,e.BlueprintName, count=e.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1}).ToArray(),
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(e=>e.Text).ToArray(),
    effects=actor.GetPart<CavesOfOoo.Core.StatusEffectsPart>()?.GetAllEffects().Select(e=>new {type=e.GetType().Name, e.Duration}).ToArray() };
