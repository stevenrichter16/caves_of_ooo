var recipes=typeof(CavesOfOoo.Core.PreparationRecipePart).Assembly.GetType("CavesOfOoo.Core.PreparationRecipeService");
return new { ready=recipes?.GetField("CampBoxRecipe",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic)!=null,
    EditorApplication.isCompiling, EditorApplication.isPlaying };
