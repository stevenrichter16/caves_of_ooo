using CavesOfOoo.Core;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        private const string WatchPorterCommand = "WatchPorter";
        private const float PorterWatchTicksPerSecond = 5f;

        private Entity _watchedPorter, _porterWatchPlayer;
        private Zone _porterWatchZone;
        private LocalPorterLedgerPart _porterWatchOrder;
        private string _porterWatchOrderId;
        private bool _porterWatchPlaying;
        private float _nextPorterWatchStep;

        private bool CanWatchPorter(Entity porter, Cell cell) => DevMode.Enabled
            && PlayerEntity != null && porter != null && porter != PlayerEntity
            && CurrentZone != null && cell?.IsVisible == true && cell.Explored
            && CurrentZone.GetEntityCell(porter) == cell && LocalGatheringClaims.Alive(porter)
            && porter.GetPart<LocalPorterPart>()?.Ledger?.GetPart<LocalPorterLedgerPart>()
                is { Active: true } order && order.Worker == porter && order.SiteCurrent(CurrentZone);

        private bool TryStartPorterWatch(Entity porter, Cell cell)
        {
            if (!CanWatchPorter(porter, cell)) return false;

            StopPorterWatch();
            CancelStairTravel(null);
            ExitLookMode();
            _watchedPorter = porter;
            _porterWatchPlayer = PlayerEntity;
            _porterWatchZone = CurrentZone;
            _porterWatchOrder = porter.GetPart<LocalPorterPart>().Ledger.GetPart<LocalPorterLedgerPart>();
            _porterWatchOrderId = _porterWatchOrder.OrderID;
            CameraFollow?.SetOverrideTargetCell(cell.X, cell.Y);
            ZoneRenderer?.SetPorterWatchReveal(true);
            return true;
        }

        public void StopPorterWatch()
        {
            if (_watchedPorter == null) return;

            _watchedPorter = _porterWatchPlayer = null;
            _porterWatchZone = null;
            _porterWatchOrder = null;
            _porterWatchOrderId = null;
            _porterWatchPlaying = false;
            _nextPorterWatchStep = 0;
            ZoneRenderer?.SetPorterWatchReveal(false);
            CameraFollow?.ClearOverrideTarget();
            CameraFollow?.SnapToPlayer();
        }

        private bool HandlePorterWatchInput(float now)
        {
            if (_watchedPorter == null) return false;
            if (InputHelper.GetKeyboardKeyDown(KeyCode.Escape) || !FollowWatchedPorter())
            {
                StopPorterWatch();
                return true;
            }
            if (!TurnManager.WaitingForInput || TurnManager.CurrentActor != PlayerEntity) return true;

            if (InputHelper.GetKeyboardKeyDown(KeyCode.Space))
            {
                _porterWatchPlaying = !_porterWatchPlaying;
                _nextPorterWatchStep = now;
                return true;
            }

            bool step = _porterWatchPlaying ? now >= _nextPorterWatchStep
                : InputHelper.GetKeyboardKeyDown(KeyCode.Period);
            if (!step) return true;

            var turns = TurnManager;
            int before = turns.TickCount;
            var watchedOrder = _porterWatchOrder;
            bool advanced = EndTurnAndProcessChecked();
            if (_porterWatchOrder != watchedOrder) return true;
            if (!advanced || !FollowWatchedPorter())
            {
                StopPorterWatch();
                return true;
            }
            // Keep a full scheduler round together. Slow actors cost more
            // clock ticks per round, so give them a longer playback interval.
            int elapsed = Mathf.Max(1, turns.TickCount - before);
            _nextPorterWatchStep = now + elapsed / PorterWatchTicksPerSecond;
            ZoneRenderer?.SetPorterWatchReveal(true);
            return true;
        }

        private bool FollowWatchedPorter()
        {
            var marker = _porterWatchOrder?.ParentEntity;
            if (!DevMode.Enabled || CurrentZone != _porterWatchZone || PlayerEntity != _porterWatchPlayer
                || !LocalGatheringClaims.Alive(PlayerEntity) || !LocalGatheringClaims.Alive(_watchedPorter)
                || marker == null || !_porterWatchOrder.Active || _porterWatchOrder.OrderID != _porterWatchOrderId
                || _porterWatchOrder.Worker != _watchedPorter
                || CurrentZone.GetEntityCell(marker) == null
                || marker.GetPart<LocalPorterLedgerPart>() != _porterWatchOrder
                || _watchedPorter.GetPart<LocalPorterPart>()?.Ledger != marker)
                return false;

            Cell cell = CurrentZone.GetEntityCell(_watchedPorter);
            if (cell == null) return false;
            if (CameraFollow != null && (!CameraFollow.HasOverrideTarget
                || CameraFollow.OverrideZoneCell.x != cell.X || CameraFollow.OverrideZoneCell.y != cell.Y))
                CameraFollow.SetOverrideTargetCell(cell.X, cell.Y);
            return true;
        }

        private bool RenderPorterWatchControls()
        {
            if (_watchedPorter == null || !DevMode.Enabled) return false;

            Camera camera = Camera.main;
            Rect viewport = camera != null ? camera.pixelRect : new Rect(0, 0, Screen.width, Screen.height);
            string controls = _porterWatchPlaying ? "Space pause" : "Space play · . step";
            string state = _porterWatchPlaying ? "Playing" : "Paused";
            GUI.Box(new Rect(viewport.x + 8, Screen.height - viewport.y - 33,
                Mathf.Min(viewport.width - 16, 500), 26),
                $"Watching {_watchedPorter.GetDisplayName()} · {state}   |   {controls} · Esc return");
            return true;
        }
    }
}
