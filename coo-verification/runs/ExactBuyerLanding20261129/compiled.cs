return new { compiling = EditorApplication.isCompiling, playing = EditorApplication.isPlaying,
    ready = typeof(CavesOfOoo.Core.GleanersClayBuyerPart).GetField("HasPickupStance") != null,
    privateRoot = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
