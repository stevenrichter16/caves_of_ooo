return new { compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=typeof(CavesOfOoo.Core.UseGuide).GetField("Notes")!=null && typeof(CavesOfOoo.Rendering.InventoryUI).GetMethod("SelectedDecisionPresentation").GetParameters().Length == 2,
    privateRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
