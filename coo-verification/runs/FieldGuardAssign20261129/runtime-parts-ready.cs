return new { compiling = EditorApplication.isCompiling,
    loaded = typeof(CavesOfOoo.Core.FieldSitePart).Assembly.GetType("CavesOfOoo.Core.FieldSiteAssignments") != null };
