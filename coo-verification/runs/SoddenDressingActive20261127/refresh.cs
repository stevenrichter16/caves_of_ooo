if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Play already owned");
AssetDatabase.Refresh();
return new{compiling=EditorApplication.isCompiling,scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,dirty=UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty,overrideRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride};
