const string owner = "Codex.FieldSiteNatural20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Outside the private Stump encounter");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone = input.CurrentZone;
var actor = input.PlayerEntity;
var loc = zone.GetEntityCell(actor);
var box = zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == "71584");
var origin = box == null ? null : zone.GetEntityCell(box);
var site = box == null ? null : box.GetPart<CavesOfOoo.Core.FieldSitePart>();
var trap = zone.GetReadOnlyEntities().FirstOrDefault(e => e.ID == "71547");
var fishTrap = trap == null ? null : trap.GetPart<CavesOfOoo.Core.FishTrapPart>();
System.Func<CavesOfOoo.Core.Entity,int> stack = i => i.GetPart<CavesOfOoo.Core.StackerPart>()?.StackCount ?? 1;
var pack = actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Where(e => e.BlueprintName == "LakePerch" || e.BlueprintName == "HealingTonic" || e.BlueprintName == "VenomGland").Select(e => new { e.ID, e.BlueprintName, count=stack(e) }).ToArray();
return new { zone=zone.ZoneID, tick=input.TurnManager.TickCount, x=loc?.X, y=loc?.Y, hp=actor.GetStatValue("Hitpoints"), xp=actor.GetStatValue("Experience"),
    box=box?.ID, boxHP=box?.GetPart<CavesOfOoo.Core.DestructiblePart>()?.HP, stock=box?.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(e=>new{e.ID,e.BlueprintName,count=stack(e)}).ToArray(),
    AttackerID=site?.AttackerID, attackActor=site?.Attacker?.ID, attempted=site?.Attempted, intercepted=site?.Intercepted, defense=site?.Defense?.ID,
    defenseAt=site?.Defense==null?null:zone.GetEntityPosition(site.Defense).ToString(), storedFish=fishTrap?.Held, pack,
    snakes=zone.GetReadOnlyEntities().Where(e => e.BlueprintName=="SariSnake" || e.BlueprintName=="SkySari").Select(e=>{
        var cell=zone.GetEntityCell(e); var brain=e.GetPart<CavesOfOoo.Core.BrainPart>(); var goal=brain.PeekGoal();
        var claimed=e.GetPart<CavesOfOoo.Core.FieldSiteAttackerPart>();
        return new {e.ID,e.BlueprintName,x=cell.X,y=cell.Y,target=brain.Target?.ID,goal=goal?.GetType().Name, details=goal?.GetDetails(),
            playerSight=loc!=null && CavesOfOoo.Core.AIHelpers.TryGetVisibleTargetCell(e,actor,zone,brain.SightRadius,out _),
            boxSight=origin!=null && CavesOfOoo.Core.AIHelpers.ChebyshevDistance(cell.X,cell.Y,origin.X,origin.Y)<=brain.SightRadius
                && CavesOfOoo.Core.AIHelpers.HasLineOfSight(zone,cell.X,cell.Y,origin.X,origin.Y),
            field=claimed?.Site?.ID,natural=claimed?.Natural,remaining=claimed?.RemainingApproachActions};
    }).ToArray(),
    corpses=zone.GetReadOnlyEntities().Where(e => e.BlueprintName=="CreatureCorpse" && (e.GetProperty("SourceID")??"").StartsWith("urqu:-1:s", StringComparison.Ordinal)).Select(e=>{
        var cell=zone.GetEntityCell(e); var harvest=e.GetPart<CavesOfOoo.Core.HarvestablePart>();
        return new {e.ID,x=cell.X,y=cell.Y,source=e.GetProperty("SourceID"),killer=e.GetProperty("KillerID"),yield=harvest?.YieldBlueprint,spent=harvest?.Harvested};
    }).ToArray(), log=CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(14).Select(e=>e.Text).ToArray() };
