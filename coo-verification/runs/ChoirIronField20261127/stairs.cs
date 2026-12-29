var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=input.CurrentZone;
return z.GetReadOnlyEntities().Where(e=>e.HasPart<CavesOfOoo.Core.StairsDownPart>()||e.HasPart<CavesOfOoo.Core.StairsUpPart>()).Select(e=>new{e.ID,e.BlueprintName,x=z.GetEntityCell(e).X,y=z.GetEntityCell(e).Y,down=e.HasPart<CavesOfOoo.Core.StairsDownPart>()}).ToArray();
