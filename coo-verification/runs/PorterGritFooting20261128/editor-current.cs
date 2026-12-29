return new {compiled = typeof(CavesOfOoo.Core.LocalPorterPart).GetMethod("HasUsableFooting",
    System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!=null,
    compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying, changing=EditorApplication.isPlayingOrWillChangePlaymode};
