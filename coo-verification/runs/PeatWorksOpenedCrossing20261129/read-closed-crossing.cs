const string owner = "Codex.PeatWorksOpenedCrossing20261129.";
if (EditorApplication.isPlaying || CavesOfOoo.Core.SaveGameService.SaveRootOverride != null)
    throw new InvalidOperationException("Wait for the opened crossing playtest to finish.");
return SessionState.GetString(owner + "crossingWalk", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
