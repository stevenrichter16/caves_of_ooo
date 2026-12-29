var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
return new { compiling = EditorApplication.isCompiling, ready = typeof(CavesOfOoo.Rendering.InventoryUI).GetMethod("PackRecipeListLabels",flags)!=null };
