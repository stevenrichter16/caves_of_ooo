if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) throw new InvalidOperationException("Unity is busy");
AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
return new { compiling = EditorApplication.isCompiling };
