return !EditorApplication.isCompiling && typeof(CavesOfOoo.Core.CellStatusReadout).GetMethod(
    "PoisonGasLine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static) != null;
