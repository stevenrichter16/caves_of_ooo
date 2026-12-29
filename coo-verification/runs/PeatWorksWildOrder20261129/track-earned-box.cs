const string owner="Codex.PeatWorksWildOrder20261129.";
var root=CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(root==null||root!=SessionState.GetString(owner+"root",""))throw new InvalidOperationException("Private run only");
var player=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>().PlayerEntity;
var owned=player.GetPart<CavesOfOoo.Core.InventoryPart>().Objects.Single(e=>e.BlueprintName=="CampBox");
SessionState.SetString(owner+"box",owned.ID);
return owned.ID;
