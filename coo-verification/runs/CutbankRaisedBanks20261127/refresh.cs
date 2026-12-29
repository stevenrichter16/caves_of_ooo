if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new System.InvalidOperationException("Editor busy");
AssetDatabase.Refresh();
return "requested";
