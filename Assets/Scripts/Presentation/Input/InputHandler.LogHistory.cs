using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        public WorldLogHistoryUI LogHistoryUI {get;private set;}
        InputState _logHistoryReturnState;
        Entity _logHistoryActor;Zone _logHistoryZone;TurnManager _logHistoryTurns;

        /// <summary>Read recorded messages during play, Look, or from the death prompt.</summary>
        public void OpenLogHistory()
        {
            if (PlayerEntity == null || CurrentZone == null || TurnManager == null) return;
            if (!_deathScreenController.IsActive &&
                ((_inputState != InputState.Normal && _inputState != InputState.LookMode)
                || !TurnManager.WaitingForInput || TurnManager.CurrentActor != PlayerEntity
                || _pauseMenuUI?.IsOpen == true || AnnouncementUI?.IsOpen == true)) return;
            var foreground=AnnouncementUI?.Tilemap??ZoneRenderer?.CenteredPopupFgTilemap;
            if(foreground==null)return; // No hidden input-blocking popup without a canvas.
            if(LogHistoryUI==null)LogHistoryUI=gameObject.GetComponent<WorldLogHistoryUI>()??gameObject.AddComponent<WorldLogHistoryUI>();
            LogHistoryUI.Tilemap=foreground;
            LogHistoryUI.BgTilemap=AnnouncementUI?.BgTilemap??ZoneRenderer?.CenteredPopupBgTilemap;
            LogHistoryUI.PopupCamera=AnnouncementUI?.PopupCamera??CameraFollow?.PopupOverlayCamera;
            LogHistoryUI.UseLedgerView=AnnouncementUI?.UseLedgerView==true;
            _logHistoryReturnState=_inputState;_logHistoryActor=PlayerEntity;_logHistoryZone=CurrentZone;_logHistoryTurns=TurnManager;
            _inputState=InputState.LogHistoryOpen;EnterCenteredPopupOverlayView();LogHistoryUI.Open();
        }
        void HandleLogHistoryInput()
        {
            bool current=_logHistoryActor==PlayerEntity&&_logHistoryZone==CurrentZone&&_logHistoryTurns==TurnManager;
            if(!current||LogHistoryUI==null||!LogHistoryUI.IsOpen){CloseLogHistory(current);return;}
            LogHistoryUI.HandleInput();if(!LogHistoryUI.IsOpen)CloseLogHistory(true);
        }
        void CloseLogHistory(bool restore)
        {
            LogHistoryUI?.Close();_inputState=restore?_logHistoryReturnState:InputState.Normal;
            _logHistoryActor=null;_logHistoryZone=null;_logHistoryTurns=null;ExitCenteredPopupOverlayViewToGameplay();_lastMoveTime=Time.time;
        }
    }
}
