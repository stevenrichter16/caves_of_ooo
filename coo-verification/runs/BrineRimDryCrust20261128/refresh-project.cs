if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Editor is in use");
AssetDatabase.Refresh();
return true;
