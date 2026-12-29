var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=i.PlayerEntity;
if(!EditorApplication.isPlaying||CavesOfOoo.Core.SaveGameService.SaveRootOverride==null||actor.ID!="2699"||i.CurrentZone.ZoneID!="Overworld.15.8.0"||i.TurnManager.TickCount!=7070)
    throw new InvalidOperationException("Expected the exact isolated Brine Camp checkpoint");
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if(pack.Objects.Any(e=>e.BlueprintName=="HandBellows"))throw new InvalidOperationException("Already has bellows");
var bellows=i.EntityFactory.CreateEntity("HandBellows");
if(!pack.AddObject(bellows))throw new InvalidOperationException("Could not carry the fixture bellows");
return new{bellows.ID,bellows.BlueprintName,player=actor.ID};
