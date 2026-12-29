var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
return new { scene.path, scene.name, scene.isLoaded, scene.rootCount,
    objects = scene.GetRootGameObjects().Select(gameObject => gameObject.name).ToArray(),
    bootstrap = UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.GameBootstrap>() != null,
    playing=EditorApplication.isPlaying, changing=EditorApplication.isPlayingOrWillChangePlaymode };
