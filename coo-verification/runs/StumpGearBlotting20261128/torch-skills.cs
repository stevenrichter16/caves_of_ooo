var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.SkillsScreenUI; var m=ui.Model; var actor=input.PlayerEntity;
var abilities=actor.GetPart<CavesOfOoo.Core.ActivatedAbilitiesPart>();
var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
return new {ui.IsOpen,m.DisciplineIndex,m.SkillIndex,m.Overview,m.PendingPurchase,m.PendingCost,m.Notice,m.CanAssign,m.AssignedSlot,ui.IsAssigning,points=actor.GetStatValue("SP"),selected=m.Selected.Class,
    hotbar=(int)input.GetType().GetField("_selectedHotbarSlot",fields).GetValue(input),
    slots=Enumerable.Range(0,10).Select(i=>new {i, name=abilities?.GetAbilityBySlot(i)?.DisplayName, command=abilities?.GetAbilityBySlot(i)?.Command}).ToArray(),
    disciplines=m.Disciplines.Select((discipline,index)=>new {index,discipline.Name,discipline.Class,rows=discipline.Class=="HydromancySkill"?discipline.Rows.Select((row,idx)=>new {idx,row.Class,state=m.StateLabel(row),row.Cost}).ToArray():null}).ToArray()};
