const string owner = "Codex.FieldGuardAssign20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("Outside the private guard test");
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone;
var actor=input.PlayerEntity;
var box=zone.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="71584");
var site=box==null?null:box.GetPart<CavesOfOoo.Core.FieldSitePart>();
var report=site==null?null:CavesOfOoo.Core.FieldSiteCoverage.Survey(site,zone);
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
return new { zone=zone.ZoneID, actor=zone.GetEntityPosition(actor).ToString(), tick=input.TurnManager.TickCount, hp=actor.GetStatValue("Hitpoints"), drams=CavesOfOoo.Core.TradeSystem.GetDrams(actor),
   pack=pack.Objects.Select(item=>new { item.ID, item.BlueprintName, name=item.GetDisplayName(), count=item.GetPart<CavesOfOoo.Core.StackerPart>()==null?1:item.GetPart<CavesOfOoo.Core.StackerPart>().StackCount,
       weight=item.GetPart<CavesOfOoo.Core.PhysicsPart>()==null?0:item.GetPart<CavesOfOoo.Core.PhysicsPart>().Weight }).ToArray(),
   box=box==null?null:new { box.ID, at=zone.GetEntityPosition(box).ToString(), health=box.GetPart<CavesOfOoo.Core.DestructiblePart>().HP, assigned=site==null||site.Defense==null?null:site.Defense.ID, contents=box.GetPart<CavesOfOoo.Core.ContainerPart>().Contents.Select(i=>i.ID).ToArray() },
   guard=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CampGuard").Select(e=>new { e.ID, at=zone.GetEntityPosition(e).ToString(), held=CavesOfOoo.Core.HeldFixtureActions.IsPlayerHeld(e), assigned=e.GetPart<CavesOfOoo.Core.FieldSiteDefensePart>().Site==null?null:e.GetPart<CavesOfOoo.Core.FieldSiteDefensePart>().Site.ID }).ToArray(),
   lanes=report==null?null:report.Contacts.Select(c=>new{c.Strength,c.Direction}).ToArray(), weakest=report==null?null:report.WeakestStrength,
   attackPending=site!=null && site.Attacker!=null, attackResolved=site!=null && site.Attempted };
