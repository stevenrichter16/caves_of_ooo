var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
return new { path=scene.path, name=scene.name, dirty=scene.isDirty, roots=scene.rootCount, paused=EditorApplication.isPaused, playing=EditorApplication.isPlaying, compiling=EditorApplication.isCompiling, root=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
