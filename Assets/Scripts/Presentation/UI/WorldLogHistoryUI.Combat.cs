using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public sealed partial class WorldLogHistoryUI
    {
        const int CombatRows = 5, CombatWidth = 860, CombatHeight = 304;
        int combatPage, drawnRevision;
        readonly List<CombatLogView.Row> rows = new();
        CombatInteraction showing;
        string costs = "";
        internal bool ViewingCombat => open && CombatLogView.Combat;
        internal int FirstFact => combatPage * CombatRows;
        internal int PageCount => Mathf.Max(1, (rows.Count + CombatRows - 1) / CombatRows);
        readonly Rect[] buttons = {
            new(20, 258, 95, 32), new(121, 258, 95, 32), new(229, 258, 98, 32),
            new(333, 258, 98, 32), new(444, 258, 128, 32), new(584, 258, 142, 32), new(738, 258, 102, 32)
        };

        internal void ShowWorld() { CombatLogView.Show(false); Render(); }

        internal void SwitchLog()
        {
            CombatLogView.Show(!CombatLogView.Combat);
            Render();
        }

        internal void ChooseEntry(int index)
        {
            CombatLogView.Select(index);
            combatPage = 0;
            Render();
        }

        void CombatAction(int action)
        {
            switch (action)
            {
                case 0: ChooseEntry(CombatLogView.Index - 1); break;
                case 1: ChooseEntry(CombatLogView.Index + 1); break;
                case 2: combatPage = Mathf.Max(0, combatPage - 1); Render(); break;
                case 3: combatPage = Mathf.Min(PageCount - 1, combatPage + 1); Render(); break;
                case 4: ChooseEntry(CombatHistory.Count - 1); break;
                case 5: SwitchLog(); break;
                case 6: Close(); break;
            }
        }

        void CombatInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.UpArrow)) CombatAction(0);
            else if (InputHelper.GetKeyDown(KeyCode.DownArrow)) CombatAction(1);
            else if (InputHelper.GetKeyDown(KeyCode.Home)) ChooseEntry(0);
            else if (InputHelper.GetKeyDown(KeyCode.End) || NativeGamepadInput.GetKeyDown(KeyCode.I)) CombatAction(4);
            else if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.PageUp)) CombatAction(2);
            else if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.PageDown)
                || InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.Space)) CombatAction(3);
            else if (LedgerModalView.ReadPointer(out var pointer))
            {
                if (UseLedgerView && _ledgerView != null && _ledgerView.TryPoint(pointer, out var at))
                {
                    for (int i = 0; i < buttons.Length; i++)
                        if (buttons[i].Contains(at)) { CombatAction(i); break; }
                }
                else if (!UseLedgerView && CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap,
                    pointer, out int x, out int y) && topY - y == 31)
                    CombatAction(Mathf.Clamp((x - originX - 2) / 8, 0, 6));
            }
            if (open && (drawnRevision != CombatLogView.Revision || lastGamepad != NativeGamepadInput.ShowHints)) Render();
        }

        void PaintCombat()
        {
            drawnRevision = CombatLogView.Revision;
            var entry = CombatLogView.Current;
            if (showing != entry)
            {
                showing = entry;
                costs = CombatLogView.BuildRows(entry, rows);
                combatPage = 0;
            }
            combatPage = Mathf.Clamp(combatPage, 0, PageCount - 1);
            string title = entry == null ? "No combat yet" : CombatLogView.Heading(entry);
            string spell = CombatLogView.SpellName(entry);
            bool casting = spell.Length > 0;
            int newer = CombatLogView.Newer;
            string age = newer > 0 ? newer + " newer" : "Latest";
            string location = entry != null && entry.Location.Length > 0 ? "At " + entry.Location : "";
            string page = PageCount > 1 ? $"   /   Page {combatPage + 1} of {PageCount}" : "";
            if (UseLedgerView)
            {
                ClearRegion();
                _ledgerView ??= LedgerModalView.Create(transform, "WorldLogLedger");
                var card = _ledgerView;
                card.Begin(PopupCamera, CombatWidth, CombatHeight, dim: false, bottom: true);
                card.Frame(new Rect(0, 0, CombatWidth, CombatHeight), CombatLogView.Cyan, LBackground);
                card.Box(new Rect(0, 0, 5, 68), LGold);
                card.Label(new Rect(23, 8, 236, 21), "COMBAT HISTORY", LGold, 15, bold: true);
                card.Label(new Rect(225, 8, 610, 21), location + page + "      " + age, LMuted, 16, TextAnchor.MiddleRight, fit: true);
                int costWidth = casting ? 0 : Mathf.Min(398, costs.Length * 9);
                var icon = entry == null ? SkillHudIcon.Fallback : CombatLogView.Icon(entry);
                bool marked = !casting && icon != SkillHudIcon.Fallback;
                if (marked) card.Icon(new Rect(22, 31, 28, 28), HudSkillIconAtlas.GetTile(icon).sprite);
                card.Label(new Rect(marked ? 61 : 22, 29, (marked ? 770 : 809) - costWidth, 33), title, LInk, 23, bold: true, fit: true);
                if (costWidth > 0)
                    card.Label(new Rect(836 - costWidth, 29, costWidth, 33), costs, LMuted, 17, TextAnchor.MiddleRight, fit: true);
                card.Box(new Rect(22, 68, 814, 1), LBorder);
                card.Box(new Rect(22, 246, 814, 1), LBorder);
                int end = Mathf.Min(FirstFact + CombatRows, rows.Count);
                if (entry == null) card.Label(new Rect(24, 89, 790, 32), "Visible encounters will appear here.", LMuted);
                // The spell stays in the weapon position on every page.
                // Leave all five outcome rows available for marks and payoffs.
                int pitch = casting && end - FirstFact == CombatRows ? 28 : 32;
                if (casting)
                {
                    if (icon != SkillHudIcon.Fallback)
                        card.Icon(new Rect(20, 76, 24, 24), HudSkillIconAtlas.GetTile(icon).sprite);
                    card.Label(new Rect(54, 73, 345, 30), spell, CombatLogView.SpellInk, 19, bold: true, fit: true);
                    card.Label(new Rect(403, 73, 432, 30), costs, LMuted, 17, TextAnchor.MiddleRight, fit: true);
                }
                for (int i = FirstFact; i < end; i++)
                {
                    var row = rows[i];
                    var fact = row.Fact;
                    int y = (casting ? 103 : 78) + (i - FirstFact) * pitch;
                    card.Box(new Rect(31, y, 2, i == end - 1 ? 17 : pitch), LBorder);
                    card.Box(new Rect(31, y + 15, 13, 2), LGold);
                    bool linked = row.Source.Length > 0;
                    int changeWidth = !linked ? 571 : fact.Kind is CombatChange.Healing or CombatChange.Damage or CombatChange.Death ? 364 : 221;
                    bool outcome = fact.Kind is CombatChange.Damage or CombatChange.Death or CombatChange.Healing;
                    bool repeat = !outcome && i > FirstFact && rows[i - 1].Fact.Subject == fact.Subject &&
                        rows[i - 1].IsSkill == row.IsSkill;
                    if (!repeat) card.Label(new Rect(54, y, 202, 31), fact.Subject,
                        row.IsSkill ? CombatLogView.SkillInk : LInk, 18, bold: row.IsSkill, fit: true);
                    card.Label(new Rect(264, y, changeWidth, 31), CombatLogView.Detail(fact),
                        CombatLogView.ColorFor(fact.Kind), 19, bold: outcome, fit: true);
                    if (linked) card.Label(new Rect(269 + changeWidth, y, 566 - changeWidth, 31), row.Source, LMuted, 17, TextAnchor.MiddleRight, fit: true);
                }
                string[] labels = lastGamepad
                    ? new[] { "Up Older", "Dn Newer", "LB Page", "RB Page", "X Latest", "Y World", "B Close" }
                    : new[] { "Up Older", "Dn Newer", "< Page", "Page >", "End Latest", "Tab World", "Esc Close" };
                for (int i = 0; i < buttons.Length; i++)
                    DrawLedgerAction(buttons[i], labels[i], i switch
                    {
                        0 => CombatLogView.Index > 0, 1 or 4 => newer > 0, 2 => combatPage > 0, 3 => combatPage + 1 < PageCount, _ => true
                    });
                card.End();
                return;
            }

            _ledgerView?.Hide();
            ClearRegion();
            if (Tilemap == null) return;
            originX = CenteredPopupLayout.GetCenteredOriginX(Width);
            topY = CenteredPopupLayout.GetCenteredTopY(Height);
            var block = CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.SolidBlock);
            if (BgTilemap != null && block != null)
                for (int y = 17; y < Height; y++) for (int x = 0; x < Width; x++)
                {
                    var pos = new Vector3Int(originX + x, topY - y, 0);
                    BgTilemap.SetTile(pos, block);
                    BgTilemap.SetTileFlags(pos, TileFlags.None);
                    BgTilemap.SetColor(pos, LBackground);
                }
            Text(2, 17, "COMBAT HISTORY   " + location + page + "   " + age, LGold);
            Text(2, 18, title, LInk);
            if (casting) Text(2, 19, spell, CombatLogView.SpellInk);
            if (costs.Length > 0) Text(2, casting ? 30 : 19, costs, LMuted);
            if (entry != null)
                for (int i = FirstFact; i < Mathf.Min(rows.Count, FirstFact + CombatRows); i++)
                {
                    var row = rows[i];
                    var fact = row.Fact;
                    Text(2, 20 + (i - FirstFact) * 2, fact.Subject + "   " + row.Source,
                        row.IsSkill ? CombatLogView.SkillInk : LInk);
                    Text(4, 21 + (i - FirstFact) * 2, CombatLogView.Detail(fact), CombatLogView.ColorFor(fact.Kind));
                }
            Text(2, 31, "Older   Newer   < Page  Page >  Latest  World   Close", LInk);
            Text(2, 33, lastGamepad ? "D-pad select  LB/RB page  X latest  Y world  B close"
                : "Up/Dn select  L/R page  End latest  Tab world  Esc close", LMuted);
            drawn = true;
        }
    }
}
