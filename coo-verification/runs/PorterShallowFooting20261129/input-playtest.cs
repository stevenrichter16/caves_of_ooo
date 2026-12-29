const string owner="Codex.PorterShallowFooting20261129.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if (!EditorApplication.isPlaying || root == null || root != SessionState.GetString(owner + "root", ""))
    throw new System.InvalidOperationException("No isolated Porter shallow footing supply session");

var s=UnityEngine.InputSystem.InputSystem.settings;
if(!SessionState.GetBool(owner+"backgroundChanged",false)){
    SessionState.SetInt(owner+"background", (int)s.backgroundBehavior);
    SessionState.SetInt(owner+"editorInput", (int)s.editorInputBehaviorInPlayMode);
    SessionState.SetBool(owner+"backgroundChanged",true);
}
s.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
s.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
return new{background=s.backgroundBehavior.ToString(),editor=s.editorInputBehaviorInPlayMode.ToString()};
