foreach(var category in new[]{"damage","enhancement"}) CavesOfOoo.Diagnostics.Diag.SetChannel(category,SessionState.GetBool("Codex.ChoirIronField20261127.diag."+category,false));
return true;
