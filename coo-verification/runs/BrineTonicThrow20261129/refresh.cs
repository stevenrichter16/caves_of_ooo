if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty
    || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Cannot refresh an active play session");
AssetDatabase.Refresh();
return new {compiling=EditorApplication.isCompiling, scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path};
