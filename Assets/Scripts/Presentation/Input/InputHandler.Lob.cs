using System;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        Entity _lobCaster;
        bool IsLobTargeting => _worldCursorState.Active && _worldCursorState.Mode == WorldCursorMode.LobTarget;

        // Direction keys still cast immediately. Tab (Y on a pad) opts into
        // choosing a distance with the same cursor used by throws and Vault.
        void BeginLobTargeting()
        {
            var source = PlayerEntity == null ? null : CurrentZone?.GetEntityCell(PlayerEntity);
            if (source == null || source.Level != WalkLevel.Ground)
            {
                CancelDirectionalAttack(SpellSkillPart.GroundRequired);
                return;
            }
            _lobCaster = PlayerEntity;
            _worldCursorState.Activate(WorldCursorMode.LobTarget, CurrentZone,
                source.X, source.Y, source.X, source.Y, Hydromancy_DrenchLob.LOB_RANGE);
            _lastLookMousePosition = Input.mousePosition;
            ZoneRenderer?.SetWorldCursorState(_worldCursorState, PlayerEntity);
        }

        void CloseLobCursor()
        {
            _lobCaster = null;
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
        }

        void HandleLobTargeting()
        {
            var source = PlayerEntity == null ? null : CurrentZone?.GetEntityCell(PlayerEntity);
            if (_lobCaster != PlayerEntity || _worldCursorState.Zone != CurrentZone
                || source == null || source.Level != WalkLevel.Ground
                || source.X != _worldCursorState.AnchorX || source.Y != _worldCursorState.AnchorY
                || _pendingAbility?.Command != "CommandDrenchLob" || !_pendingAbility.IsUsable)
            {
                CloseLobCursor();
                CancelDirectionalAttack("The situation changed. Choose your target again.");
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                CloseLobCursor();
                CancelDirectionalAttack("Cancelled.");
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Tab)) { CloseLobCursor(); return; }
            if (GetDirectionKeyDown(out int dx, out int dy))
            {
                MoveThrowCursor(dx, dy);
                _lastLookMousePosition = Input.mousePosition;
                return;
            }
            if (Input.GetMouseButtonDown(0))
            {
                if (!TryUpdateThrowCursorFromMouse(false)) return;
            }
            else if (!InputHelper.GetKeyDown(KeyCode.Return) && !InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                TryUpdateThrowCursorFromMouse(true);
                return;
            }

            var selected = CurrentZone.GetCell(_worldCursorState.X, _worldCursorState.Y);
            if (Hydromancy_DrenchLob.Preview(CurrentZone, PlayerEntity, selected).Impact == null)
            {
                MessageLog.Add("Choose a visible landing within six cells.");
                return;
            }
            CloseLobCursor();
            ResolveAbilityCommand(_pendingAbility, source, Math.Sign(selected.X - source.X),
                Math.Sign(selected.Y - source.Y), selected);
        }
    }
}
