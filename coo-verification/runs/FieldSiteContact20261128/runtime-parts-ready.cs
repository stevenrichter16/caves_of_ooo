return new { exists=typeof(CavesOfOoo.Core.Part).Assembly.GetType("CavesOfOoo.Core.FieldSitePart")!=null,
 compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying };
