return new { compiling=EditorApplication.isCompiling, ready=typeof(CavesOfOoo.Core.Entity).Assembly.GetType("CavesOfOoo.Core.CartHarnessPart")!=null, playing=EditorApplication.isPlaying };
