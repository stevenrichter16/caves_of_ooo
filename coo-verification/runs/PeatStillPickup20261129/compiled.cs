return new { compiling = EditorApplication.isCompiling, playing = EditorApplication.isPlaying,
    ready = typeof(CavesOfOoo.Core.FieldPickupPlanPart).GetMethod("IsOwnedStandingStill",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic) != null,
    root = CavesOfOoo.Core.SaveGameService.SaveRootOverride };
