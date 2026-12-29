var type = typeof(CavesOfOoo.Core.WestBankProduceOrderPart);
return new { compiled = type.GetField("BookedWalk") != null,
    compiling = EditorApplication.isCompiling, playing = EditorApplication.isPlaying, root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
