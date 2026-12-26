using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        public WorldLogHistoryUI LogHistoryUI {get;private set;}
        InputState _logHistoryReturnState;
        Entity _logHistoryActor;Zone _logHistoryZone;TurnManager _logHistoryTurns;

        /// <summary>Opens a read-only history from normal play or Look. It does
        /// not publish/consume announcements or invoke a gameplay command.</summary>
        public void OpenLogHistory() => OpenHistory(false);

        void OpenHistory(bool postmortem)
        {
            if(!postmortem && ((_inputState!=InputState.Normal&&_inputState!=InputState.LookMode)
                ||PlayerEntity==null||CurrentZone==null||TurnManager==null
                ||!TurnManager.WaitingForInput||TurnManager.CurrentActor!=PlayerEntity
                ||_pauseMenuUI?.IsOpen==true||AnnouncementUI?.IsOpen==true))return;
            var foreground=AnnouncementUI?.Tilemap??ZoneRenderer?.CenteredPopupFgTilemap;
            if(foreground==null)return; // No hidden input-blocking popup without a canvas.
            if(LogHistoryUI==null)LogHistoryUI=gameObject.GetComponent<WorldLogHistoryUI>()??gameObject.AddComponent<WorldLogHistoryUI>();
            LogHistoryUI.Tilemap=foreground;
            LogHistoryUI.BgTilemap=AnnouncementUI?.BgTilemap??ZoneRenderer?.CenteredPopupBgTilemap;
            LogHistoryUI.PopupCamera=AnnouncementUI?.PopupCamera??CameraFollow?.PopupOverlayCamera;
            LogHistoryUI.UseLedgerView=AnnouncementUI?.UseLedgerView==true;
            _logHistoryReturnState=postmortem ? InputState.Normal : _inputState;_logHistoryActor=PlayerEntity;_logHistoryZone=CurrentZone;_logHistoryTurns=TurnManager;
            _inputState=InputState.LogHistoryOpen;EnterCenteredPopupOverlayView();LogHistoryUI.Open();
        }
        void HandleLogHistoryInput()
        {
            bool current=_logHistoryActor==PlayerEntity&&_logHistoryZone==CurrentZone&&_logHistoryTurns==TurnManager;
            if(!current||LogHistoryUI==null||!LogHistoryUI.IsOpen){CloseLogHistory(current);return;}
            if (!HistoryPointer(true)) LogHistoryUI.HandleInput();
            if(!LogHistoryUI.IsOpen)CloseLogHistory(true);
        }
        bool HistoryPointer(bool reader)
        {
            if (ZoneRenderer == null || !LedgerModalView.ReadPointer(out var at) ||
                !ZoneRenderer.TryHistoryPointer(at, out var inspect)) return false;
            if (reader)
            {
                if (CombatLogView.Combat) LogHistoryUI.ChooseEntry(CombatLogView.Index);
                else LogHistoryUI.ShowWorld();
            }
            else if (inspect) OpenLogHistory();
            return true;
        }

        LedgerModalView deathPrompt;
        void DeathHistory()
        {
            if (_inputState == InputState.LogHistoryOpen)
            {
                deathPrompt?.Hide();
                HandleLogHistoryInput();
                return;
            }
            if (deathPrompt == null) deathPrompt = LedgerModalView.Create(transform, "DeathHistoryPrompt", 125);
            bool pad = NativeGamepadInput.ShowHints;
            deathPrompt.Begin(CameraFollow?.PopupOverlayCamera, 640, 102, dim: false, bottom: true);
            deathPrompt.Frame(new Rect(0, 0, 640, 102), LedgerPalette.LBorder, LedgerPalette.LBackground);
            deathPrompt.Label(new Rect(23, 9, 595, 36), "YOU HAVE DIED", LedgerPalette.LRed, 22, bold: true);
            var review = new Rect(22, 52, 215, 34);
            deathPrompt.Box(review, LedgerPalette.LSelected);
            deathPrompt.Label(review, pad ? "Y   Review combat" : "F2   Review combat", LedgerPalette.LGold, 18, TextAnchor.MiddleCenter);
            deathPrompt.Label(new Rect(263, 52, 360, 34), pad ? "A   Load last save       X   Restart" : "L   Load last save       R   Restart", LedgerPalette.LInk, 18);
            deathPrompt.End();
            if (InputHelper.GetKeyboardKeyDown(KeyCode.F2) || NativeGamepadInput.GetKeyDown(KeyCode.Tab)
                || LedgerModalView.ReadPointer(out var pointer) && deathPrompt.TryPoint(pointer, out var local) && review.Contains(local))
            {
                CombatLogView.Show(true);
                CombatLogView.Select(CombatHistory.LastFatalHit());
                OpenHistory(true);
                if (_inputState == InputState.LogHistoryOpen) deathPrompt.Hide();
                return;
            }
            _deathScreenController.Tick(_deathGamepadProbe, _saveLoadService, _deathScreenRestarter, MessageLog.Add);
            if (!_deathScreenController.IsActive) deathPrompt.Hide();
        }

        void CloseLogHistory(bool restore)
        {
            LogHistoryUI?.Close();_inputState=restore?_logHistoryReturnState:InputState.Normal;
            _logHistoryActor=null;_logHistoryZone=null;_logHistoryTurns=null;ExitCenteredPopupOverlayViewToGameplay();_lastMoveTime=Time.time;
        }
    }
}
