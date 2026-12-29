foreach(var category in new[]{"damage","enhancement"})
{
    SessionState.SetBool("Codex.ChoirIronField20261127.diag."+category,CavesOfOoo.Diagnostics.Diag.IsChannelEnabled(category));
    CavesOfOoo.Diagnostics.Diag.SetChannel(category,true);
}
return true;
