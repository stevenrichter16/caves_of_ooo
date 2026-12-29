var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var ui=input.SkillsScreenUI;
var m=ui.Model;
return new{ui.IsOpen, m.DisciplineIndex, m.SkillIndex, m.PendingPurchase, m.PendingCost, m.Notice, points=input.PlayerEntity.GetStatValue("SP"), selected=m.Selected.Class,
discip=m.Disciplines.Select((discipline,index)=>new{index,discipline.Name,discipline.Class, rows=discipline.Class=="PyromancySkill"?discipline.Rows.Select((row,idx)=>new{idx,row.Class,state=m.StateLabel(row),row.Cost}).ToArray():null}).ToArray()};
