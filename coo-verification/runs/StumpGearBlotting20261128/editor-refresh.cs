if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return false; AssetDatabase.Refresh(); return true;
