return new { compiling=EditorApplication.isCompiling, ready=typeof(CavesOfOoo.Core.Entity).Assembly.GetType("CavesOfOoo.Core.BrineRimStockPart")!=null, playing=EditorApplication.isPlaying };
