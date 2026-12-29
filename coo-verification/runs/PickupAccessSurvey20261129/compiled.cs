return new { compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=typeof(CavesOfOoo.Core.FieldPickupPlanPart).GetMethod("DescribeSurveyDetails",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!=null,
    privateRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
