const string owner = "Codex.PeatWorksPortableClay20261128.";
var root = CavesOfOoo.Core.SaveGameService.SaveRootOverride;
if(!EditorApplication.isPlaying || root==null || root!=SessionState.GetString(owner+"root","")) throw new InvalidOperationException("Not owned");
return CavesOfOoo.Diagnostics.Diag.Snapshot(CavesOfOoo.Diagnostics.Diag.BufferCapacity)
    .Where(e => e.Turn >= 3140 && (e.ActorId == "2699" || e.TargetId == "15138"))
    .TakeLast(60).Select(e=>new{e.Turn,e.Category,e.Kind,e.ActorId,e.TargetId,e.PayloadJson}).ToArray();
