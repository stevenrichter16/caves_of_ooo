using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public sealed partial class GameplaySidebarRenderer
    {
        int tabX, tabY, panelBottom;
        readonly int[] rowTops = new int[3], rowEnds = new int[3];

        internal bool HistoryPointer(Camera camera, Vector2 pixel, out bool inspect)
        {
            inspect = false;
            if (camera == null || !camera.pixelRect.Contains(pixel) || _lastShowedThoughts || !IsVisible) return false;
            var point = _tilemap.WorldToCell(camera.ScreenToWorldPoint(pixel));
            if (point.y > tabY || point.y < panelBottom) return false;
            if (point.y == tabY)
            {
                CombatLogView.Show(point.x < tabX + 8);
                return true;
            }
            if (CombatLogView.Combat)
            {
                if (point.y == panelBottom && point.x < tabX + 12) CombatLogView.Select(CombatHistory.Count - 1);
                else
                {
                    for (int i = 0; i < 3; i++)
                        if (point.y <= rowTops[i] && point.y >= rowEnds[i])
                            CombatLogView.Select(CombatLogView.First + i);
                    inspect = true;
                }
            }
            else inspect = true;
            return true;
        }

        void DrawHistoryTabs(int x, int y, int width, bool combat, string right)
        {
            tabX = x;
            tabY = y;
            DrawText(x, y, "COMBAT", combat ? LGold : LMuted, width);
            DrawText(x + 8, y, "WORLD", combat ? LMuted : LGold, width - 8);
            DrawText(x + Mathf.Max(14, width - right.Length), y, right, LMuted, width - 14);
        }

        void Bar(int x, int y, int width, Color color)
        {
            for (int i = 0; i < width; i++) DrawChar(x + i, y, CP437TilesetGenerator.BoxHorizontal, color);
        }

        // Only spend blank rows. A new note must never push the very hit
        // that taught it out of view, or leave half a sentence on screen.
        internal static System.Collections.Generic.List<string> DiscoveryLines(MessageLog.Discovery note, int width, int free)
        {
            var lines = new System.Collections.Generic.List<string>();
            if (note == null || free < 1 || width < 8) return lines;
            var latest = SidebarTextFormatter.WrapWithPrefixes(note.Latest, width, "+ ", "  ");
            if (note.Previous != null)
            {
                var previous = SidebarTextFormatter.WrapWithPrefixes(note.Previous, width, "+ ", "  ");
                if (previous.Count + latest.Count <= free || latest.Count > free && previous.Count <= free)
                    lines.AddRange(previous);
            }
            if (latest.Count <= free) lines.AddRange(latest);
            return lines;
        }

        void DrawCombatPanel(int x, int y, int bottom, int width, MessageLog.Discovery note)
        {
            int newer = CombatLogView.Newer;
            string right = newer > 0 ? newer + " newer" : CombatLogView.Current != null ? "Latest" : "";
            if (note != null)
            {
                right = "Notes +" + note.Count;
                if (!NativeGamepadInput.ShowHints && width >= 14 + right.Length + 8) right += "  Q, Tab";
            }
            DrawHistoryTabs(x, y, width, true, right);
            Bar(x, --y, width, LBorder);
            Bar(x, y, 6, LGold);
            int first = CombatLogView.First;
            int height = Mathf.Clamp((y - bottom - 1) / 3, 3, 6);
            if (CombatHistory.Count == 0) DrawText(x, y - 2, "No combat yet.", LMuted, width);
            for (int i = 0; i < 3; i++)
            {
                int index = first + i;
                var entry = CombatHistory.At(index);
                rowTops[i] = y - 1;
                rowEnds[i] = y - height + 1;
                if (entry == null || y - height < bottom) break;
                bool chosen = index == CombatLogView.Index;
                if (chosen)
                {
                    for (int row = y - 1; row >= rowEnds[i]; row--)
                    {
                        for (int col = x; col < x + width; col++)
                        {
                            var at = new Vector3Int(col, row, 0);
                            _backgroundTilemap.SetColor(at, new Color(.035f, .15f, .14f));
                        }
                        DrawChar(x, row, CP437TilesetGenerator.BoxVertical, LGold);
                    }
                }
                string heading = CombatLogView.Heading(entry, compact: true);
                int line = y - 1;
                int inset = 2;
                var icon = CombatLogView.Icon(entry);
                if (icon != SkillHudIcon.Fallback && width >= 24)
                {
                    var pos = new Vector3Int(x + 1, line, 0);
                    _tilemap.SetTile(pos, HudSkillIconAtlas.GetTile(icon));
                    _tilemap.SetTileFlags(pos, UnityEngine.Tilemaps.TileFlags.None);
                    _tilemap.SetColor(pos, Color.white);
                    _tilemap.SetTransformMatrix(pos, Matrix4x4.Translate(new Vector3(.25f, 0, 0)));
                    inset = 4;
                }
                int limit = width - inset;
                if (heading.Length > limit && height >= 5)
                {
                    int cut = heading.LastIndexOf(' ', limit);
                    if (cut <= 0) cut = limit;
                    DrawText(x + inset, line--, heading.Substring(0, cut), LInk, limit);
                    heading = heading.Substring(cut).TrimStart();
                }
                DrawText(x + inset, line--, CombatLogView.Short(heading, limit), LInk, limit);
                int maxLines = CombatLogView.SpellName(entry).Length > 0 ? 4 : 3;
                var facts = CombatLogView.Summary(entry, Mathf.Clamp(line - rowEnds[i] + 1, 1, maxLines), width - 5);
                for (int j = 0; j < facts.Count && line >= rowEnds[i]; j++, line--)
                {
                    DrawChar(x + 2, line, j == facts.Count - 1 ? (char)0xC0 : (char)0xC3, LGold);
                    DrawChar(x + 3, line, CP437TilesetGenerator.BoxHorizontal, LGold);
                    DrawText(x + 5, line, CombatLogView.Short(facts[j].Text, width - 5), facts[j].Ink, width - 5);
                }
                y -= height;
                Bar(x, y, width, LBorder);
            }
            if (note != null)
                foreach (var line in DiscoveryLines(note, width, y - bottom - 1))
                    DrawText(x, --y, line, LMuted, width);

            bool controller = NativeGamepadInput.ShowHints && CombatLogView.Reading;
            string jump = newer > 0 ? (controller ? "X Latest" : "End Latest")
                : CombatLogView.Reading ? "Up/Dn Pick" : "=/- Scroll";
            DrawText(x, bottom, jump, LMuted, 11);
            DrawText(x + width - 10, bottom, CombatLogView.Reading ? (controller ? "   B Close" : " Esc Close") : "F2 Inspect", LGold, 10);
        }
    }
}
