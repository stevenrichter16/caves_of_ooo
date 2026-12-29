const string owner = "Codex.InventoryEssentials20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
var input = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
if (root == null || root != SessionState.GetString(owner + "root", "") || EditorApplication.isCompiling
    || input?.PlayerEntity != null || !SessionState.GetBool(owner + "keyJob", false))
    throw new InvalidOperationException("The owned interrupted Perch key sequence could not be confirmed.");
SessionState.SetBool(owner + "keyJob", false);
return "Cleared the owned key sequence after the editor removed the runtime.";
