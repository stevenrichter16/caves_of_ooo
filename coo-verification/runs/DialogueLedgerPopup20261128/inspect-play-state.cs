var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
return new {path=scene.path,name=scene.name,loaded=scene.isLoaded,playing=EditorApplication.isPlaying,pending=EditorApplication.isPlayingOrWillChangePlaymode,
    count=scene.rootCount,
    roots=scene.GetRootGameObjects().Select(o=>new{o.name,o.activeInHierarchy}).ToArray(),
    input=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>()!=null,
    boot=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.GameBootstrap>()!=null,
    recent = CavesOfOoo.Core.MessageLog.GetAllEntries().TakeLast(3).Select(e=>e.Text).ToArray()};
