var i=UnityEngine.Object.FindFirstObjectByType<CavesOfOoo.Rendering.InputHandler>();
var c=i?.CurrentZone?.GetEntityCell(i.PlayerEntity);
return new{playing=EditorApplication.isPlaying,compiling=EditorApplication.isCompiling, root=CavesOfOoo.Core.SaveGameService.SaveRootOverride, zone=i?.CurrentZone?.ZoneID, x=c?.X, y=c?.Y, tick=i?.TurnManager?.TickCount, keyJob=SessionState.GetBool("Codex.WestBankCourier20261129.keyJob",false), focused=EditorWindow.focusedWindow?.GetType().Name};
