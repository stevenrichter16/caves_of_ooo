var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
var kit=actor.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Single(o=>o.ID=="15138");
var list=new CavesOfOoo.Core.InventoryActionList();
CavesOfOoo.Core.HeldFixtureActions.AddActions(actor,kit,list);
var p=input.CurrentZone.GetEntityCell(actor);
return new{x=p.X,y=p.Y,rows=list.Actions.Select(a=>new{a.Command,a.Display,a.IsDisabled,a.DisabledCode,a.DisabledReason,a.TargetCells}).ToArray()};
