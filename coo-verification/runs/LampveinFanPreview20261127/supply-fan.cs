const string owner = "Codex.LampveinFanPreview20261127.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var actor=input.PlayerEntity;
if(!EditorApplication.isPlaying||root==null||root!=SessionState.GetString(owner+"root","")||
    actor.ID!="2699"||input.CurrentZone.ZoneID!="Overworld.15.8.0"||input.TurnManager.TickCount!=7120)
    throw new InvalidOperationException("Expected exact saved natural Brine Camp cloud");
var pack=actor.GetPart<CavesOfOoo.Core.InventoryPart>();
if(pack.Objects.Concat(pack.EquippedItems.Values).Any(e=>e.BlueprintName=="LampveinFan"))
    throw new InvalidOperationException("The traveler already has a fan");
var fan=input.EntityFactory.CreateEntity("LampveinFan");
if(fan==null||!pack.AddObject(fan))throw new InvalidOperationException("Could not supply one canonical fan");
return new { fan.ID, fan.BlueprintName };
