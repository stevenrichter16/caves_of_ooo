const string owner="Codex.SoundingRodHearing20261127.";
if(!EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride==null) throw new System.InvalidOperationException("No isolated session");
var s=UnityEngine.InputSystem.InputSystem.settings;
if(!SessionState.GetBool(owner+"backgroundChanged",false)){
    SessionState.SetInt(owner+"background", (int)s.backgroundBehavior);
    SessionState.SetInt(owner+"editorInput", (int)s.editorInputBehaviorInPlayMode);
    SessionState.SetBool(owner+"backgroundChanged",true);
}
s.backgroundBehavior=UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
s.editorInputBehaviorInPlayMode=UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
return new{background=s.backgroundBehavior.ToString(),editor=s.editorInputBehaviorInPlayMode.ToString()};
