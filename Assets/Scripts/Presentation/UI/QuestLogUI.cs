using UnityEngine;
using System.Collections.Generic;
using CavesOfOoo.Core;
using UnityEngine.Tilemaps;
using CavesOfOoo.Storylets;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Quest and field-note journal opened by the 'q' key. Shows quest
    /// stages, objectives and closure history, plus the recorded field notes.
    ///
    /// <para>Mirrors <see cref="InventoryUI"/>'s draw + open/close shape.
    /// <see cref="InputHandler"/> drives open/close (it owns the
    /// <c>InputState</c>, the camera UI-view switch, and
    /// <c>ZoneRenderer.Paused</c>); this component owns only the snapshot
    /// + rendering + the in-overlay close key. State comes from the world
    /// singleton <see cref="StoryletPart.Current"/> via
    /// <see cref="QuestLogStateBuilder"/>, so no per-open wiring is
    /// needed.</para>
    /// </summary>
    public partial class QuestLogUI : MonoBehaviour
    {
        /// <summary>The shared CP437 tilemap (assigned by GameBootstrap,
        /// same instance InventoryUI draws to).</summary>
        public Tilemap Tilemap;
        internal bool UseLedgerView;
        internal Camera GameplayCamera;

        // Fullscreen UI grid — matches InventoryUI (W=80, H=45) and the
        // CameraFollow.SetUIView dimensions InputHandler applies on open.
        private const int W = 80;
        private const int H = 45;

        private bool _isOpen;
        private bool _journalPad;
        private LedgerModalView _ledgerView;
        public bool IsOpen => _isOpen;

        private QuestLogSnapshot _snapshot;
        public bool NotesVisible => _section == 1;
        public int NotesPage { get; private set; }
        /// <summary>Zero-based quest page, independent of the field-note page.</summary>
        public int QuestPage { get; private set; }
        public int QuestPageCount { get; private set; } = 1;
        private const int QuestLinesPerPage = 36;
        private readonly List<JournalRow> _questRows = new List<JournalRow>();
        private readonly struct JournalRow
        {
            public readonly int X, MarkerX;
            public readonly string Text;
            public readonly Color Color;
            public readonly char Marker;
            public JournalRow(int x, string text, Color color, int markerX = -1, char marker = '\0')
            { X = x; Text = text; Color = color; MarkerX = markerX; Marker = marker; }
        }
        private const int NotesLinesPerPage=34;
        private readonly List<string> _noteLines=new List<string>();
        private readonly List<(int line, string name)> _sections = new List<(int, string)>();
        private string _noteIndex;
        private sealed class JournalKeys:IInputProbe {public bool GetKeyDown(KeyCode key)=>InputHelper.GetKeyDown(key);}
        private static readonly IInputProbe LiveKeys=new JournalKeys();

        // Status markers — plain ASCII, color-coded. CRITICAL (PlayMode
        // verification, 2026-05-23): all glyphs here render via
        // CP437TilesetGenerator.GetTextTile (the narrow TEXT atlas), NOT
        // GetTile. The GAME atlas overrides letters with entity glyphs
        // ('T' = tree, 's' = marlback, ...) — UI text drawn through GetTile
        // shows trees/marlbacks mid-word. The TEXT atlas has no such
        // overrides (it's the path Sidebar/Hotbar use for legible text),
        // so letters AND these ASCII markers render correctly. Status is
        // conveyed by marker + color (green/yellow/grey).
        private const char GLYPH_DONE = '*';     // done    (green)
        private const char GLYPH_CURRENT = '>';  // current (yellow)
        private const char GLYPH_PENDING = '-';
        private const char GLYPH_REFUSED = '-';  // pending (grey)

        private static readonly Color ColTitle = new Color(1f, 0.9f, 0.4f);
        private static readonly Color ColHeader = new Color(0.6f, 0.85f, 1f);
        private static readonly Color ColQuest = Color.white;
        private static readonly Color ColDone = new Color(0.4f, 0.85f, 0.4f);
        private static readonly Color ColCurrent = new Color(1f, 0.85f, 0.3f);
        private static readonly Color ColPending = new Color(0.55f, 0.55f, 0.55f);
        private static readonly Color ColDim = new Color(0.5f, 0.5f, 0.5f);

        public void Open()
        {
            _isOpen = true;
            _section = 0; NotesPage=0; QuestPage=0;
            var tracked = GuidedLesson.Tracked(StoryletPart.LocalPlayer);
            _lessonIndex = 0;
            for (int i = 0; i < GuidedLesson.All.Count; i++)
                if (GuidedLesson.All[i] == tracked) _lessonIndex = i;
            Rebuild();
            Render();
        }

        public void Close()
        {
            _isOpen = false;
            _ledgerView?.Hide();
            // Clear our glyphs (incl. rows 25-44 of the UI grid that the
            // zone re-render won't repaint); InputHandler.CloseQuestLog
            // restores the game camera view + un-pauses the renderer.
            if (!UseLedgerView && Tilemap != null) Tilemap.ClearAllTiles();
        }

        private void OnDisable()
        {
            HideGuide();
            if (_isOpen) Close();
        }

        /// <summary>Rebuild the snapshot from the world StoryletPart.</summary>
        public void Rebuild()
        {
            _snapshot = QuestLogStateBuilder.Build(StoryletPart.Current);
            _noteLines.Clear();
            _sections.Clear();
            AppendNotes(RegionalTravelNotes.Read(StoryletPart.LocalPlayer));
            AppendNotes(RegionalSituationNotes.ReadForJournal(StoryletPart.LocalPlayer));
            var player = StoryletPart.LocalPlayer;
            var zone = player?.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            // Current player graph supplies identity; opening a journal never
            // resolves a destination or manufactures an old world's key.
            string worldKey = zone != null && manager?.CachedZones != null
                && manager.CachedZones.TryGetValue(zone.ZoneID, out var current) && ReferenceEquals(current, zone)
                && zone.GetEntityCell(player) != null ? manager.Exploration?.WorldKey : null;
            AppendNotes(SpreadDiscoveryNotes.Read(player, worldKey));
            if (_noteLines.Count > 0) _sections.Add((0, "Travel"));
            AppendSection("Records", "Read along the way", CavesOfOoo.Concerns.ConcernWorld.ReadingNotes(player));
            AppendSection("Conversations", "Heard in conversation", HouseConversationNotes.Read(player));
            AppendSection("Discoveries", "Seen and worked out", WorldLessons.Read(player));
            var parts = new List<string>();
            foreach (var section in _sections)
                parts.Add(section.name + (_noteLines.Count > NotesLinesPerPage
                    ? " p." + (section.line / NotesLinesPerPage + 1) : ""));
            _noteIndex = parts.Count == 0 ? "No entries yet" : string.Join("   /   ", parts);
            NotesPage=Mathf.Clamp(NotesPage,0,Mathf.Max(0,(_noteLines.Count-1)/NotesLinesPerPage));
        }

        private void AppendSection(string name, string title, IReadOnlyList<string> notes)
        {
            if (notes.Count == 0) return;
            // Leave room under the heading for the first observation.
            while (_noteLines.Count % NotesLinesPerPage > NotesLinesPerPage - 3) _noteLines.Add("");
            _sections.Add((_noteLines.Count, name));
            _noteLines.Add(title);
            AppendNotes(notes);
        }

        private bool NoteHeading(int line) => _noteLines[line] == "Heard in conversation"
            || _noteLines[line] == "Seen and worked out";

        private void AppendNotes(IReadOnlyList<string> notes)
        {
            foreach (string note in notes)
            {
                _noteLines.AddRange(WrapJournalText(note, 74));
                _noteLines.Add("");
            }
        }

        /// <summary>Process input while open. Returns true (consumes the
        /// frame's input). Closes on 'q' or Escape. Uses GetKeyDown so the
        /// 'q' that OPENED the log doesn't immediately close it (that press
        /// is consumed by InputHandler the prior frame).</summary>
        public bool HandleInput()=>HandleInput(LiveKeys);
        public bool HandleInput(IInputProbe input)
        {
            if (!_isOpen || input==null) return false;
            if (_journalPad != NativeGamepadInput.ShowHints) { Rebuild(); Render(); }
            if (input.GetKeyDown(KeyCode.Q) || input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return true;
            }
            if (UseLedgerView && _ledgerView != null && LedgerModalView.ReadPointer(out var screen)
                && _ledgerView.TryPoint(screen, out var point) && HandleJournalClick(point)) return true;
            if (input.GetKeyDown(KeyCode.L)) { SelectSection(2); return true; }
            if (input.GetKeyDown(KeyCode.Tab)) { SelectSection((_section + 1) % 3); return true; }
            if (_section == 2)
            {
                if (input.GetKeyDown(KeyCode.DownArrow)) SelectLesson(_lessonIndex + 1);
                else if (input.GetKeyDown(KeyCode.UpArrow)) SelectLesson(_lessonIndex - 1);
                else if (input.GetKeyDown(KeyCode.Return) || input.GetKeyDown(KeyCode.KeypadEnter)) ToggleLesson();
                return true;
            }
            // ES.3: renounce lost acts aloud from the journal; only acts whose giver is gone are touched.
            if(!NotesVisible&&input.GetKeyDown(KeyCode.R)){if((StoryletPart.Current?.RenounceLost(StoryletPart.LocalPlayer)??0)>0){Rebuild();Render();}return true;}
            int delta=input.GetKeyDown(KeyCode.PageDown)||input.GetKeyDown(KeyCode.RightArrow)?1:
                input.GetKeyDown(KeyCode.PageUp)||input.GetKeyDown(KeyCode.LeftArrow)?-1:0;
            if(delta!=0)
            {
                if(NotesVisible) NotesPage+=delta; else QuestPage+=delta;
                Rebuild();Render();
            }
            return true;
        }

        private void Render()
        {
            _journalPad = NativeGamepadInput.ShowHints;
            if (_section == 2) { RenderLearn(); return; }
            if (!NotesVisible) BuildQuestRows();
            if (UseLedgerView)
            {
                RenderLedger();
                return;
            }
            _ledgerView?.Hide();
            if (Tilemap == null) return;
            Tilemap.ClearAllTiles();
            if(NotesVisible)
            {
                DrawText(2,1,"===== FIELD NOTES =====",ColTitle);
                if(_noteLines.Count==0)DrawText(2,3,"Ask a scribe or innkeeper for nearby destinations.",ColDim);
                for(int i=0;i<NotesLinesPerPage&&NotesPage*NotesLinesPerPage+i<_noteLines.Count;i++)
                {
                    int line = NotesPage * NotesLinesPerPage + i;
                    DrawText(2, 3 + i, _noteLines[line], NoteHeading(line) ? ColHeader : ColQuest);
                }
                DrawText(2, H-4, _noteIndex + "   Page " + (NotesPage+1) + " / " + Mathf.Max(1,(_noteLines.Count+NotesLinesPerPage-1)/NotesLinesPerPage), ColDim);
                DrawFooter();return;
            }

            DrawText(2, 1, "===== QUEST LOG =====", ColTitle);
            DrawText(2, 2, "Commitments  " + _snapshot.ClosureClosed + " closed  " + _snapshot.ClosureRefused
                + " refused  " + _snapshot.ClosureOpen + " open", ColDim);
            int first = QuestPage * QuestLinesPerPage;
            for (int i = 0; i < QuestLinesPerPage && first + i < _questRows.Count; i++)
            {
                var row = _questRows[first + i];
                if (row.MarkerX >= 0) DrawChar(row.MarkerX, 4 + i, row.Marker, row.Color);
                DrawText(row.X, 4 + i, row.Text, row.Color);
            }
            DrawText(2, H - 4, "Quests: page " + (QuestPage + 1) + " / " + QuestPageCount, ColDim);
            DrawFooter();
        }

        private void RenderLedger()
        {
            const int width = 1024;
            const int inset = 24;
            const int innerWidth = width - inset * 2;
            const int bodyTop = 154;
            int page = NotesVisible ? NotesPage : QuestPage;
            int pageCapacity = NotesVisible ? NotesLinesPerPage : QuestLinesPerPage;
            int pageCount = NotesVisible ? Mathf.Max(1, (_noteLines.Count + pageCapacity - 1) / pageCapacity) : QuestPageCount;
            int firstLine = page * pageCapacity;
            int lineCount = Mathf.Min(pageCapacity, (NotesVisible ? _noteLines.Count : _questRows.Count) - firstLine);
            int lineHeight = NotesVisible ? 21 : 19;
            int height = bodyTop + Mathf.Max(7, lineCount) * lineHeight + 62;
            if (_ledgerView == null) _ledgerView = LedgerModalView.Create(transform, "QuestJournalLedger");
            _ledgerView.Begin(GameplayCamera, width, height);
            _ledgerView.Card(NotesVisible ? "Field notes" : "Quest log", FooterHint());
            DrawTabs();
            string summary = NotesVisible ? _noteIndex
                : $"Commitments    {_snapshot.ClosureClosed} closed    {_snapshot.ClosureRefused} refused    {_snapshot.ClosureOpen} open";
            _ledgerView.Label(new Rect(inset, 117, 670, 26), summary, LMuted, 17, bold: true);
            _ledgerView.Label(new Rect(width - inset - 220, 117, 220, 26), $"Page {page + 1} / {pageCount}", LMuted, 16,
                TextAnchor.MiddleRight);
            _ledgerView.Box(new Rect(inset, 144, innerWidth, 1), LBorder);

            if (NotesVisible)
            {
                if (lineCount == 0)
                    _ledgerView.Label(new Rect(inset, bodyTop, innerWidth, lineHeight),
                        "Ask a scribe or innkeeper for nearby destinations.", LMuted, 18);
                for (int i = 0; i < lineCount; i++)
                {
                    bool heading = NoteHeading(firstLine + i);
                    _ledgerView.Label(new Rect(inset, bodyTop + i * lineHeight, innerWidth, lineHeight),
                        _noteLines[firstLine + i], heading ? LGold : LInk, 18, bold: heading, fit: true);
                }
            }
            else
            {
                for (int i = 0; i < lineCount; i++)
                    DrawLedgerQuestRow(_questRows[firstLine + i], bodyTop + i * lineHeight, width, inset, lineHeight);
            }
            _ledgerView.End();
        }

        private void DrawLedgerQuestRow(JournalRow row, int y, int width, int inset, int lineHeight)
        {
            if (string.IsNullOrEmpty(row.Text)) return;
            int x = inset + (row.X - 2) * 11;
            bool section = row.Color == ColHeader;
            bool current = row.Color == ColCurrent;
            Color tone = section || current ? LGold : row.Color == ColDone ? LGreen
                : row.Color == ColQuest ? LInk : LMuted;
            if (section)
                _ledgerView.Box(new Rect(x, y, width - inset - x, lineHeight), LPanel);
            if (row.MarkerX >= 0)
            {
                int markerX = inset + (row.MarkerX - 2) * 11;
                if (current) _ledgerView.Box(new Rect(markerX - 3, y, width - inset - markerX + 3, lineHeight), LSelected);
                string marker = row.Marker == GLYPH_DONE ? "✓" : row.Marker == GLYPH_CURRENT ? "›" : "–";
                _ledgerView.Label(new Rect(markerX, y, 18, lineHeight), marker, tone, 16, bold: true);
            }
            if (section) x += 6;
            _ledgerView.Label(new Rect(x, y, width - inset - x, lineHeight), row.Text, tone,
                section ? 15 : 17, bold: section || current || row.Color == ColQuest, fit: true);
        }

        // Build the entire presentation before selecting a page. Truncating
        // during layout used to permanently hide later objectives and history.
        // This runs only for explicit journal input/open/rebuild, never Update.
        private void BuildQuestRows()
        {
            _questRows.Clear();
            if (_snapshot.ActiveCount == 0 && _snapshot.CompletedCount == 0
                && _snapshot.RefusedCount == 0 && _snapshot.UnspokenCount == 0)
            {
                AddQuestText(2, "You have no quests yet.", ColDim);
                AddQuestText(2, "", ColDim);
                AddQuestText(2, "Look for ! above people offering work.", ColQuest);
                AddQuestText(2, NativeGamepadInput.ShowHints
                    ? "Stand beside them. Aim with the left stick, press A and choose Chat."
                    : "Stand beside them. Press C, then their direction, and choose Chat.", ColDim);
            }
            else
            {
                AddQuestText(2, "ACTIVE", ColHeader);
                if (_snapshot.ActiveCount == 0) AddQuestText(4, "(none)", ColDim);
                foreach (var entry in _snapshot.Active)
                {
                    string title = entry.DisplayTitle ?? StoryletPart.QuestDisplayName(entry.QuestId);
                    AddQuestText(3, GuidedLesson.IsLesson(entry.QuestId) ? title + " (lesson)" : title, ColQuest);
                    if (!string.IsNullOrEmpty(entry.PaymentOnReturn))
                        AddQuestText(6, "On return · " + entry.PaymentOnReturn, ColDim);
                    if (entry.Stages.Count == 0) AddQuestText(6, "stage " + (entry.CurrentStageIndex + 1), ColCurrent);
                    for (int j = 0; j < entry.Stages.Count; j++)
                    {
                        var stage = entry.Stages[j];
                        if (entry.WaitingToReport && stage.StageId == "report" && stage.Status == QuestLogStageStatus.Pending)
                            continue;
                        bool done = stage.Status == QuestLogStageStatus.Done;
                        bool current = stage.Status == QuestLogStageStatus.Current;
                        Color color = done ? ColDone : current ? ColCurrent : ColPending;
                        char marker = done ? GLYPH_DONE : current ? GLYPH_CURRENT : GLYPH_PENDING;
                        string label = current && entry.ChooseOneApproach ? "One approach is enough" : stage.Label;
                        AddQuestText(8, string.IsNullOrEmpty(label) ? "(stage " + (j + 1) + ")" : label, color, 6, marker);
                        if (!current) continue;
                        foreach (var objective in entry.CurrentObjectives)
                        {
                            string text = !string.IsNullOrEmpty(objective.Text) ? objective.Text
                                : !string.IsNullOrEmpty(objective.ObjectiveId) ? objective.ObjectiveId : "(objective)";
                            if (objective.HasProgress) text += " (" + objective.Current + "/" + objective.Target + ")";
                            if (objective.Optional && !entry.ChooseOneApproach) text += " (optional)";
                            AddQuestText(12, text, objective.Done ? ColDone : ColPending, 10, objective.Done ? GLYPH_DONE : GLYPH_PENDING);
                        }
                    }
                    AddQuestText(2, "", ColDim);
                }
                if (_snapshot.HasRegionalTravel)
                {
                    AddQuestText(3, NativeGamepadInput.ShowHints
                        ? "D-pad up  Map  ·  LS + RT  Travel  ·  RS  Look  ·  D-pad down  Visit here"
                        : "Shift + Comma  Map  ·  Move to travel  ·  L  Look  ·  Shift + Period  Visit", ColQuest);
                    AddQuestText(2, "", ColDim);
                }
                int lessons = _snapshot.CompletedLessonCount;
                string completed = lessons == 0 ? "COMPLETED"
                    : $"COMPLETED ({_snapshot.CompletedCount} including {lessons} {(lessons == 1 ? "lesson" : "lessons")})";
                AddQuestSection(completed, _snapshot.Completed, ColDim, GLYPH_DONE);
                AddQuestSection("UNSPOKEN", _snapshot.Unspoken, ColPending, GLYPH_PENDING);
                AddQuestSection("REFUSED", _snapshot.Refused, ColDim, GLYPH_REFUSED);
            }
            QuestPageCount = Mathf.Max(1, (_questRows.Count + QuestLinesPerPage - 1) / QuestLinesPerPage);
            QuestPage = Mathf.Clamp(QuestPage, 0, QuestPageCount - 1);
        }

        private void AddQuestSection(string label, IReadOnlyList<string> entries, Color color, char marker)
        {
            if (entries.Count == 0) return;
            AddQuestText(2, "", ColDim);
            AddQuestText(2, label, ColHeader);
            foreach (string text in entries)
            {
                string row = label == "UNSPOKEN" && NativeGamepadInput.ShowHints
                    ? text?.Replace("[R] renounces", "[LT+X] renounces") : text;
                AddQuestText(8, row, color, 6, marker);
            }
        }

        private void AddQuestText(int x, string text, Color color, int markerX = -1, char marker = '\0')
        {
            foreach (string line in WrapJournalText(text, W - x - 2))
            {
                _questRows.Add(new JournalRow(x, line, color, markerX, marker));
                markerX = -1;
            }
        }

        private static IEnumerable<string> WrapJournalText(string text, int width)
        {
            foreach (string paragraph in (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                string remaining = paragraph;
                while (remaining.Length > width)
                {
                    int cut = remaining.LastIndexOf(' ', width - 1, width);
                    if (cut < 1) cut = width;
                    yield return remaining.Substring(0, cut);
                    remaining = remaining.Substring(cut).TrimStart();
                }
                yield return remaining;
            }
        }

        private void DrawFooter()
        {
            DrawText(2, H - 2, FooterHint(), ColDim);
        }

        private string FooterHint()
        {
            string hint = NativeGamepadInput.ShowHints
                ? "[Y] Quests / Notes / Learn    [LB/RB] pages    [B] close"
                : "[Tab] Quests / Notes / Learn    [L] Learn    [PgUp/PgDn] pages    [Esc] close";
            if (!NotesVisible && _snapshot.LostCount > 0)
                return NativeGamepadInput.ShowHints
                    ? "[LT+X] Renounce lost   [Y] Tabs   [LB/RB] Pages   [B] Close"
                    : "[R] Renounce lost   [Tab] Tabs   [L] Learn   [PgUp/PgDn] Pages   [Esc] Close";
            return hint;
        }

        private void DrawChar(int x, int y, char c, Color color)
        {
            if (Tilemap == null || x < 0 || x >= W || y < 0 || y >= H) return;
            var pos = new Vector3Int(x, H - 1 - y, 0);
            // TEXT atlas (no entity-glyph overrides) — see GLYPH_* comment.
            var tile = CP437TilesetGenerator.GetTextTile(c);
            if (tile == null) return;
            Tilemap.SetTile(pos, tile);
            Tilemap.SetTileFlags(pos, TileFlags.None);
            Tilemap.SetColor(pos, color);
        }

        private void DrawText(int x, int y, string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;
            for (int i = 0; i < text.Length; i++)
            {
                int cx = x + i;
                if (cx >= W) break;
                DrawChar(cx, y, text[i], color);
            }
        }
    }
}
