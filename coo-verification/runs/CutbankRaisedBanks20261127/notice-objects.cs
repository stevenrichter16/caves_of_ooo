var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var z=input.CurrentZone;
var notice=z.GetCell(18,11).Objects.Single(e=>e.BlueprintName=="SoddenRouteNotice");
var post=z.GetCell(36,2).Objects.Single(e=>e.BlueprintName=="SoddenPassagePost");
return new {notice=new{notice.ID,raw=notice.GetPart<CavesOfOoo.Core.ExaminablePart>().Text},post=new{post.ID,raw=post.GetPart<CavesOfOoo.Core.ExaminablePart>().Text},tick=input.TurnManager.TickCount};
