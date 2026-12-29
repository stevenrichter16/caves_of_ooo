return new { compiled = typeof(CavesOfOoo.Core.LocalPorterPart).Assembly.GetType("CavesOfOoo.Core.WestBankProduceOrderPart") != null, compiling = EditorApplication.isCompiling, playing = EditorApplication.isPlaying, changing = EditorApplication.isPlayingOrWillChangePlaymode,
    root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
