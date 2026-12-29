const string owner="Codex.FieldSiteCoverage20261128.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root",""))
    throw new System.InvalidOperationException("Outside the private field-site test");
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var player=input.PlayerEntity;
var zone=input.CurrentZone;
var site=zone.GetReadOnlyEntities().Single(e=>e.ID=="71584").GetPart<CavesOfOoo.Core.FieldSitePart>();
var box=site.ParentEntity;
var snake=zone.GetReadOnlyEntities().SingleOrDefault(e=>e.ID==site.AttackerID);
var brain=snake==null ? null : snake.GetPart<CavesOfOoo.Core.BrainPart>();
var corpse=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CreatureCorpse" && e.GetProperty("SourceID")==site.AttackerID)
    .Select(e=>new {e.ID,killer=e.GetProperty("KillerID"),at=zone.GetEntityPosition(e).ToString()}).ToArray();
return new {site.Attempted,site.Intercepted,hp=player.GetStatValue("Hitpoints"),xp=player.GetStatValue("Experience"),
    boxHP=box.GetPart<CavesOfOoo.Core.DestructiblePart>().HP, boxAt=zone.GetEntityPosition(box).ToString(),
    defense=site.Defense.ID, rank=site.Defense.GetPart<CavesOfOoo.Core.FieldSiteDefensePart>().Strength,
    contents=box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(e=>e.ID).ToArray(),
    snakeAt=snake==null ? null : zone.GetEntityPosition(snake).ToString(),
    target=brain==null || brain.Target==null ? null : brain.Target.ID, snakeGoal=brain==null||brain.PeekGoal()==null?null:brain.PeekGoal().GetType().Name,
    current=input.TurnManager.CurrentActor==null?null:input.TurnManager.CurrentActor.ID,corpse,tick=input.TurnManager.TickCount,
    log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(12).Select(e=>e.Text).ToArray() };
