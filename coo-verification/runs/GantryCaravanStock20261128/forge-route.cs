var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var zone=input.CurrentZone; var actor=input.PlayerEntity;
if(zone.ZoneID!="Overworld.6.6.0") throw new InvalidOperationException("Use the public Cinderhold forge");
var a=zone.GetEntityCell(actor);
var near=CavesOfOoo.Core.ForgePart.IsNearForge(actor,zone);
var forges=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="TinkersForge" && e.HasPart<CavesOfOoo.Core.ForgePart>());
var options=forges.Select(e=>new { e,route=CavesOfOoo.Core.FindPath.ToContact(zone,actor,e,avoidHazards:true) })
    .Where(item=>item.route.Usable).OrderBy(item=>item.route.Steps.Count).ToArray();
return new { near, hp=actor.GetStatValue("Hitpoints"),x=a.X,y=a.Y,
    forge=options.FirstOrDefault()?.e.ID, steps=options.Length==0?null:options[0].route.Steps.Select(p=>new[]{p.Item1,p.Item2}).ToArray() };
