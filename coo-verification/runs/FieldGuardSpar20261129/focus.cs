var view=UnityEditor.EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));
view.Focus();
return new {focused=UnityEditor.EditorWindow.focusedWindow?.GetType().Name};
