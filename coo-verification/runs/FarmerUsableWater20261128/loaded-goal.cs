var engine = typeof(CavesOfOoo.Core.AIWellVisitorPart).Assembly;
return new { compiling=EditorApplication.isCompiling, available=engine.GetType("CavesOfOoo.Core.VisitWaterSourceGoal")!=null };
