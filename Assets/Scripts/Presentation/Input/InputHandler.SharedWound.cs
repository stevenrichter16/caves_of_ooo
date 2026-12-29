using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using UnityEngine;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        Entity _woundCaster;
        Cell _woundOrigin;
        bool IsWoundTargeting => _pendingAbility?.Command == Spellcraft_SharedWound.Command
            && _worldCursorState.Active && _worldCursorState.Mode == WorldCursorMode.SharedWound;

        void BeginWoundTargeting(ActivatedAbility ability, Cell source)
        {
            _pendingAbility = ability;
            _woundCaster = PlayerEntity;
            _woundOrigin = source;
            _inputState = InputState.AwaitingDirection;
            _worldCursorState.Activate(WorldCursorMode.SharedWound,CurrentZone,
                source.X,source.Y,source.X,source.Y,Spellcraft_SharedWound.Range,true);
            _lastLookMousePosition = Input.mousePosition;
            ZoneRenderer?.SetWorldCursorState(_worldCursorState,PlayerEntity);
            SyncHotbarState();
            MessageLog.Add("Choose a creature within 6 cells. All outlined creatures will share wounds, including allies. Press Enter to bind or Esc to cancel.");
        }

        void ExitWoundTargeting()
        {
            _worldCursorState.Deactivate();
            ZoneRenderer?.ClearWorldCursor();
            _woundCaster = null;
            _woundOrigin = null;
            _pendingAbility = null;
            _inputState = InputState.Normal;
            SyncHotbarState();
        }

        void HandleWoundTargeting()
        {
            if (!IsWoundTargeting || PlayerEntity != _woundCaster || CurrentZone != _worldCursorState.Zone ||
                CurrentZone.GetEntityCell(PlayerEntity) != _woundOrigin || !_pendingAbility.IsUsable ||
                InputHelper.GetKeyDown(KeyCode.Escape))
            {
                ExitWoundTargeting();
                return;
            }
            if (GetDirectionKeyDown(out int dx,out int dy))
            {
                MoveThrowCursor(dx,dy);
                _lastLookMousePosition = Input.mousePosition;
                return;
            }
            if (!InputHelper.GetKeyDown(KeyCode.Return) && !InputHelper.GetKeyDown(KeyCode.KeypadEnter))
            {
                bool click = Input.GetMouseButtonDown(0);
                if (!TryUpdateThrowCursorFromMouse(!click) || !click) return;
            }
            var origin = _woundOrigin;
            var cell = _worldCursorState.FocusCell(PlayerEntity);
            if (!Spellcraft_SharedWound.Preview(PlayerEntity,CurrentZone,cell,new List<Entity>(5)))
            {
                MessageLog.Add("The threads need two unbound creatures within 4 cells of each other.");
                return;
            }
            var ability = _pendingAbility;
            ExitWoundTargeting();
            DispatchAbilityCommand(ability,origin,Math.Sign(cell.X-origin.X),Math.Sign(cell.Y-origin.Y),cell,null);
        }
    }
}
