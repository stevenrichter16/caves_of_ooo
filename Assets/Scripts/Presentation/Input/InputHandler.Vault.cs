using System;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using UnityEngine;
namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        Entity _vaultCursorActor; Zone _vaultCursorZone; VaultIntent _vaultChoice;
        bool _vaultAttackConfirmation;
        bool IsVaultTargeting=>_pendingAbility?.Command=="CommandVault"&&_worldCursorState.Active&&_worldCursorState.Mode==WorldCursorMode.AbilityTarget;
        void BeginVaultTargeting(ActivatedAbility ability,Cell source)
        {
            _pendingAbility=ability;_vaultCursorActor=PlayerEntity;_vaultCursorZone=CurrentZone;
            _worldCursorState.Activate(WorldCursorMode.AbilityTarget,CurrentZone,source.X,source.Y,source.X,source.Y,2,true);
            _lastLookMousePosition=Input.mousePosition;_inputState=InputState.AwaitingDirection;
            ZoneRenderer?.SetWorldCursorState(_worldCursorState,PlayerEntity);SyncHotbarState();
            MessageLog.Add("Vault: choose a visible tile within 2 cells. Red = melee target; yellow = landing. Confirm to vault, cancel to leave.");
        }
        void ExitVaultTargeting()
        {
            _worldCursorState.Deactivate();ZoneRenderer?.ClearWorldCursor();_pendingAbility=null;
            _vaultCursorActor=null;_vaultCursorZone=null;_vaultChoice=null;_vaultAttackConfirmation=false;
            _inputState=InputState.Normal;SyncHotbarState();
        }
        void HandleVaultTargeting()
        {
            if(PlayerEntity!=_vaultCursorActor||CurrentZone!=_vaultCursorZone||!IsVaultTargeting)
            {ExitVaultTargeting();return;}
            if(InputHelper.GetKeyDown(KeyCode.Escape)){ExitVaultTargeting();return;}
            if(GetDirectionKeyDown(out int dx,out int dy))
            {MoveThrowCursor(dx,dy);_lastLookMousePosition=Input.mousePosition;return;}
            if(InputHelper.GetKeyDown(KeyCode.Return)||InputHelper.GetKeyDown(KeyCode.KeypadEnter)){ConfirmVaultTarget();return;}
            if(Input.GetMouseButtonDown(0)){if(TryUpdateThrowCursorFromMouse(false))ConfirmVaultTarget();return;}
            TryUpdateThrowCursorFromMouse(true);
        }
        // Explain only the visible preview. Execution checks the physical
        // landing again and can still fail for an undisclosed reason.
        bool PreviewVault(out Cell landing, out Entity target, out string reason)
            => VaultTargeting.TryPreview(PlayerEntity, CurrentZone, _worldCursorState.X, _worldCursorState.Y,
                out landing, out target, out reason);

        static string VaultObstacle(string reason) => reason switch
        {
            "unseen" => "Vault  ·  Landing out of sight",
            "no_surface" => "Vault  ·  No visible landing on this level",
            "sealed_barrier" => "Vault  ·  A seal bars the way",
            "landing_blocked" => "Vault  ·  Landing blocked",
            "out_of_range" => "Vault  ·  Choose a tile 1 or 2 cells away",
            _ => "Vault  ·  No clear landing"
        };

        WorldGuide VaultGuide(bool pad)
        {
            if (PlayerEntity != _vaultCursorActor || CurrentZone != _vaultCursorZone)
                return WorldGuide.Hidden;
            if (!PreviewVault(out var landing, out var target, out var reason))
                return new WorldGuide(VaultObstacle(reason),
                    pad ? "Left stick  Aim   ·   B  Cancel" : "Move cursor   ·   Esc  Cancel");
            string action = target == null ? "Vault  ·  Land here"
                : landing == CurrentZone.GetEntityCell(PlayerEntity) ? "Vault  ·  Strike from here"
                : "Vault  ·  Land on gold, strike red";
            return new WorldGuide(action, null);
        }

        void ConfirmVaultTarget()
        {
            if(PlayerEntity!=_vaultCursorActor||CurrentZone!=_vaultCursorZone||_pendingAbility?.IsUsable!=true)
            {ExitVaultTargeting();return;}
            var selected = _worldCursorState.FocusCell(PlayerEntity);
            var source = CurrentZone.GetEntityCell(PlayerEntity);
            if (source == null || source.X != _worldCursorState.AnchorX || source.Y != _worldCursorState.AnchorY)
            {
                MessageLog.Add("Your position changed. Choose a new landing.");
                ExitVaultTargeting();
                return;
            }
            _vaultChoice = VaultIntent.Choose(PlayerEntity, CurrentZone, _pendingAbility, selected);
            if (_vaultChoice == null)
            {
                MessageLog.Add(PreviewVault(out _, out _, out var reason)
                    ? "No clear Vault landing there. Choose another tile."
                    : VaultObstacle(reason) + ".");
                return;
            }
            if (_vaultChoice.NeedsConfirmation)
            {
                _vaultAttackConfirmation = true;
                OpenAttackConfirmation(_vaultChoice.Target);
                return;
            }
            CompleteVaultTarget(_vaultChoice.Target);
        }
        void ResolveVaultAttackConfirmation(bool confirmed,Entity expected)
        {
            _vaultAttackConfirmation=false;ExitCenteredPopupOverlayViewToGameplay();
            if(!confirmed){MessageLog.Add("You decide against it.");ExitVaultTargeting();return;}
            CompleteVaultTarget(expected);
        }
        void CompleteVaultTarget(Entity expected)
        {
            var choice = _vaultChoice;
            if (choice == null || _pendingAbility != choice.Ability || expected != choice.Target
                || !choice.IsCurrent(PlayerEntity, CurrentZone, _pendingAbility.Command, choice.Source, choice.Selection))
            {
                MessageLog.Add("The Vault target or landing changed.");
                ExitVaultTargeting();
                return;
            }
            ExitVaultTargeting();
            DispatchAbilityCommand(choice.Ability, choice.Source, Math.Sign(choice.Selection.X - choice.Source.X),
                Math.Sign(choice.Selection.Y - choice.Source.Y), choice.Selection, null, choice);
        }
    }
}
