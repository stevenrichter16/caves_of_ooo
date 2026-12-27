using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        LedgerModalView _throwLedger, _attackLedger;
        readonly List<Rect> _throwLedgerRows = new List<Rect>();
        static readonly Rect CancelAttackRow = new Rect(24, 133, 282, 43);
        static readonly Rect ConfirmAttackRow = new Rect(318, 133, 282, 43);

        bool UseAuxiliaryLedger => WorldActionMenuUI?.UseLedgerView == true;

        void RenderLedgerThrowPopup()
        {
            if (_throwPopup == null) return;
            ClampThrowPopupScroll();
            const int width = 760, step = 41;
            int count = Mathf.Min(10, _throwPopup.Options.Count);
            _throwLedger ??= LedgerModalView.Create(transform, "ThrowLedger");
            _throwLedger.Begin(WorldActionMenuUI.PopupCamera, width, 128 + Mathf.Max(1, count) * step);
            _throwLedger.Card(_throwPopup.Title ?? "Throw", NativeGamepadInput.ShowHints ? "A Select    B Back" : "Enter Select    Esc Back");
            _throwLedgerRows.Clear();
            if (count == 0) _throwLedger.Label(new Rect(28, 74, width - 56, 34), "No actions available", LMuted);
            for (int i = 0; i < count && _throwPopup.ScrollOffset + i < _throwPopup.Options.Count; i++)
            {
                int index = _throwPopup.ScrollOffset + i;
                var option = _throwPopup.Options[index];
                var row = new Rect(24, 74 + i * step, width - 48, step - 5);
                _throwLedgerRows.Add(row);
                _throwLedger.Row(row, option.Label, index == _throwPopup.CursorIndex,
                    icon: option.Item != null ? InventoryItemIcons.For(option.Item) : null);
            }
            _throwLedger.End();
        }

        void RenderLedgerAttackConfirmation(Entity target)
        {
            _attackLedger ??= LedgerModalView.Create(transform, "AttackConfirmationLedger");
            _attackLedger.Begin(WorldActionMenuUI.PopupCamera, 624, 231);
            string verb = _drenchAttack != null ? "Drench" : _throwAttack != null ? "Throw" : _areaAttack?.IsSpell == true ? "Cast" : "Attack";
            string title = _drenchAttack != null ? "Confirm drench" : _throwAttack != null ? "Confirm throw" : _areaAttack?.IsSpell == true ? "Confirm spell" : "Confirm attack";
            bool pad = NativeGamepadInput.ShowHints;
            string yes = pad ? "A" : OathAtRisk ? "Enter" : "Y";
            string no = pad ? "B" : OathAtRisk ? "Esc" : "N";
            _attackLedger.Card(title, $"{yes} {verb}    {no}" + (pad || OathAtRisk ? "" : " or Esc") + " Cancel");
            if (OathAtRisk)
            {
                _attackLedger.Label(new Rect(24, 67, 576, 30), OathQuestion(target.GetDisplayName()), LInk, 22, fit: true);
                _attackLedger.Label(new Rect(24, 97, 576, 28), OathCost, LRed, 19, fit: true);
            }
            else _attackLedger.Label(new Rect(24, 74, 576, 47), AttackQuestion(target), LInk, 22, fit: true);
            _attackLedger.Row(CancelAttackRow, "Cancel", false, no);
            _attackLedger.Row(ConfirmAttackRow, verb, false, yes);
            _attackLedger.End();
        }

        bool HandleLedgerAttackClick()
        {
            if (!UseAuxiliaryLedger || _attackLedger == null || !LedgerModalView.ReadPointer(out var pointer)
                || !_attackLedger.TryPoint(pointer, out var point)) return false;
            bool attack = ConfirmAttackRow.Contains(point);
            if (!attack && !CancelAttackRow.Contains(point)) return false;
            ResolveAttackConfirmation(attack);
            return true;
        }
    }
}
