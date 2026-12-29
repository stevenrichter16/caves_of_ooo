var type = typeof(CavesOfOoo.Core.WestBankProduceCourierPart);
return new { compiled = type.GetField("ReadyToCross") != null,
    compiling = EditorApplication.isCompiling, playing = EditorApplication.isPlaying, root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
