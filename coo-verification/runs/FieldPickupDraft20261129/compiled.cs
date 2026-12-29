var type=typeof(CavesOfOoo.Core.FieldSitePart).Assembly.GetType("CavesOfOoo.Core.FieldPickupPlanPart");
return new { compiling=EditorApplication.isCompiling, playing=EditorApplication.isPlaying,
    ready=type?.GetField("MachineGround")!=null, privateRoot=CavesOfOoo.Core.SaveGameService.SaveRootOverride };
