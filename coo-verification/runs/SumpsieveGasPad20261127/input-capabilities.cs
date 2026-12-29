var s=UnityEngine.InputSystem.InputSystem.settings;
return new { background=s.backgroundBehavior.ToString(), editor=s.editorInputBehaviorInPlayMode.ToString(),
 names=System.Enum.GetNames(s.editorInputBehaviorInPlayMode.GetType()), backgrounds=System.Enum.GetNames(s.backgroundBehavior.GetType()) };
