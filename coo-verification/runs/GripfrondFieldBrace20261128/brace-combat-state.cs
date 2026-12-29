var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity; var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
var z=input.CurrentZone; var at=z.GetEntityCell(actor);
var focus=z.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="33194");
var position=focus==null?null:z.GetEntityCell(focus);
var brace=actor.GetEffect<CavesOfOoo.Core.EquipmentBraceEffect>();
var crate=z.GetReadOnlyEntities().FirstOrDefault(e=>e.ID=="30985");
var cp=crate==null?null:z.GetEntityCell(crate);
return new {zone=z.ZoneID,x=at.X,y=at.Y,tick=input.TurnManager.TickCount,hp=actor.GetStatValue("Hitpoints"),speed=actor.GetStatValue("Speed"),
    focus=focus==null?null:new{id=focus.ID,x=position?.X,y=position?.Y,visible=position?.IsVisible,
        cd=focus.GetPart<CavesOfOoo.Core.ActivatedAbilitiesPart>()?.AbilityList.FirstOrDefault(a=>a.Command=="CommandSlam")?.CooldownRemaining},
    braced=brace==null?null:new{brace.Duration,brace.Armed,equipment=brace.Equipment?.ID,handhold=brace.Handhold?.ID,valid=brace.IsCurrent(actor,z)},
    stun=actor.GetEffect<CavesOfOoo.Core.StunnedEffect>()?.Duration,
    crate=crate==null?null:new{x=cp?.X,y=cp?.Y,id=crate.ID,inventory=crate.GetPart<CavesOfOoo.Core.ContainerPart>()?.Contents.Select(e=>new{id=e.ID,bp=e.BlueprintName}).ToArray()},
    worn=pack.EquippedItems.Values.Distinct().Select(e=>new{id=e.ID,bp=e.BlueprintName}).ToArray(),
    carried=pack.Objects.Select(e=>new{id=e.ID,bp=e.BlueprintName}).ToArray()};
