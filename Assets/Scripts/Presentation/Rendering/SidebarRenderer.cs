using System.Collections.Generic;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Renders the persistent gameplay sidebar using the narrow text atlas.
    /// </summary>
    public sealed class GameplaySidebarRenderer
    {
        private static readonly Color SidebarBgColor = new Color(0.04f, 0.04f, 0.08f, 0.95f);

        private readonly Tilemap _tilemap;
        private readonly Tilemap _backgroundTilemap;
        private readonly Transform _gridTransform;
        private readonly float _referenceZoom;
        private readonly List<(Vector3Int position, Tile tile, Color tint)> _glyphs = new(512);
        private readonly Tile[] _runGlyphs = new Tile[256];
        private TileBase[] _displayed = System.Array.Empty<TileBase>();
        private int[] _positions = System.Array.Empty<int>();
        private RectInt _textBounds;

        private readonly List<SidebarTextFormatter.LogLine> _cachedLogLines = new List<SidebarTextFormatter.LogLine>();
        private readonly List<SidebarTextFormatter.LogLine> _visibleLogLines = new List<SidebarTextFormatter.LogLine>();
        private int _cachedLogWidth = -1;
        private int _cachedLogCount = -1;
        private int _cachedNewestSerial = -1;
        private int _cachedOldestSerial = -1;
        private int _cachedNewestCount = -1;
        private int _cachedOldestCount = -1;
        private readonly List<SidebarLogEntry> _retainedLogEntries = new List<SidebarLogEntry>(SidebarStateBuilder.SidebarLogMessageLimit);
        private int _logScrollOffsetRows;
        private int _maxLogScrollOffsetRows;
        private int _lastLogViewportHeight = -1;

        // Text, the solid rectangle and its flash tint change independently.
        // A zero-sized rectangle forces a full rebuild after Clear or Invalidate.
        private RectInt _backgroundBounds;
        private Color _backgroundTint;
        private float _lastScale;
        private bool _needsRedraw = true;
        private int _lastSnapshotFingerprint;
        private bool _lastFlashActive;
        private bool _lastShowedThoughts;
        private int _lastScrollOffset = -1;

        public GameplaySidebarRenderer(Tilemap tilemap, Tilemap backgroundTilemap, Transform gridTransform, float referenceZoom)
        {
            _tilemap = tilemap;
            _backgroundTilemap = backgroundTilemap;
            _gridTransform = gridTransform;
            _referenceZoom = referenceZoom;
        }

        public bool IsVisible { get; private set; }
        public int LogScrollOffsetRows => _logScrollOffsetRows;

        // World changes can affect any glyph. The backing tiles and the
        // wrapped log (checked against its entries and width) remain valid.
        internal void InvalidateContent() => _needsRedraw = true;

        public void Invalidate()
        {
            _backgroundBounds = default;
            _cachedLogWidth = -1;
            _cachedLogCount = -1;
            _cachedNewestSerial = -1;
            _cachedOldestSerial = -1;
            _cachedNewestCount = -1;
            _cachedOldestCount = -1;
            _cachedLogLines.Clear();
            _retainedLogEntries.Clear();
            _visibleLogLines.Clear();
            _needsRedraw = true;
        }

        public void Clear()
        {
            IsVisible = false;
            _backgroundBounds = default;
            _needsRedraw = true;
            if (_tilemap != null)
            {
                _tilemap.ClearAllTiles();
                PerformanceDiagnostics.RecordTilemapClear();
            }

            if (_backgroundTilemap != null)
            {
                _backgroundTilemap.ClearAllTiles();
                PerformanceDiagnostics.RecordTilemapClear();
            }
        }

        public bool ScrollOlder(int rows = 1)
        {
            int safeRows = Mathf.Max(1, rows);
            int next = Mathf.Clamp(_logScrollOffsetRows + safeRows, 0, _maxLogScrollOffsetRows);
            if (next == _logScrollOffsetRows)
                return false;

            _logScrollOffsetRows = next;
            _needsRedraw = true;
            return true;
        }

        public bool ScrollNewer(int rows = 1)
        {
            int safeRows = Mathf.Max(1, rows);
            int next = Mathf.Max(0, _logScrollOffsetRows - safeRows);
            if (next == _logScrollOffsetRows)
                return false;

            _logScrollOffsetRows = next;
            _needsRedraw = true;
            return true;
        }

        public void ResetLogScroll()
        {
            if (_logScrollOffsetRows != 0)
            {
                _logScrollOffsetRows = 0;
                _needsRedraw = true;
            }
        }

        public void Render(SidebarSnapshot snapshot, Camera camera, int sidebarWidthChars, bool flashActive, float flashT, string actionHint = null)
        {
            using (PerformanceMarkers.Ui.SidebarRender.Auto())
            {
                if (_tilemap == null || _backgroundTilemap == null || _gridTransform == null || camera == null || sidebarWidthChars <= 0)
                    return;

                SidebarCameraMetrics metrics = GameplayViewportLayout.MeasureSidebarCamera(camera, _referenceZoom, sidebarWidthChars);
                var bounds = new RectInt(metrics.StartCharX, metrics.BottomTextY - 1, sidebarWidthChars, metrics.VisibleRowCount + 2);
                bool rebuild = !bounds.Equals(_backgroundBounds);
                Color tint = flashActive
                    ? Color.Lerp(SidebarBgColor, QudColorParser.DarkRed, Mathf.Clamp01(flashT))
                    : SidebarBgColor;

                // A zoom can change the grid scale without moving a single glyph.
                if (rebuild || metrics.Scale != _lastScale)
                {
                    _gridTransform.localScale = new Vector3(metrics.Scale, metrics.Scale, 1f);
                    _lastScale = metrics.Scale;
                }

                int fingerprint = unchecked(ComputeSnapshotFingerprint(snapshot) * 31 + (actionHint?.GetHashCode() ?? 0));
                bool textUnchanged = !_needsRedraw && !rebuild
                    && fingerprint == _lastSnapshotFingerprint
                    && (snapshot?.ThoughtEntries != null || LogEntriesEqual(snapshot?.LogEntriesNewestFirst))
                    && flashActive == _lastFlashActive
                    && (snapshot?.ThoughtEntries != null) == _lastShowedThoughts
                    && _logScrollOffsetRows == _lastScrollOffset;

                bool updateBackground = rebuild || tint != _backgroundTint;
                if (textUnchanged && !updateBackground)
                    return;

                PerformanceDiagnostics.RecordSidebarRender();
                if (updateBackground)
                    DrawBackground(bounds, tint, rebuild);
                if (textUnchanged)
                    return;

                _glyphs.Clear();
                // Borrow only within this one synchronous text pass. A font
                // rebuild or release between readouts must be observed.
                System.Array.Clear(_runGlyphs, 0, _runGlyphs.Length);

            int startX = metrics.StartCharX;
            int width = sidebarWidthChars;
            int rows = metrics.VisibleRowCount;
            int topY = metrics.TopTextY;
            int bottomY = metrics.BottomTextY;
            int contentX = startX + 2;
            int contentWidth = Mathf.Max(1, width - 3);

            // Background/divider still reach the screen edges; only text uses safe rows.
            DrawDivider(startX, bottomY - 1, rows + 2);

            int y = topY;
            DrawSectionHeader(startX, contentX, y, contentWidth, "VITALS", QudColorParser.White);
            y--;

            List<string> vitals = SidebarTextFormatter.FormatVitals(snapshot, contentWidth, 7);
            for (int i = 0; i < vitals.Count && y >= bottomY; i++, y--)
            {
                Color color = vitals[i].StartsWith("ST ", System.StringComparison.Ordinal)
                    ? QudColorParser.Gray
                    : QudColorParser.White;
                DrawText(contentX, y, vitals[i], color, contentWidth);
            }

            if (y >= bottomY)
                y--;

            // Phase 10 — in THOUGHTS mode ('t' toggle on), skip the FOCUS
            // section entirely so the bottom THOUGHTS panel gets all of the
            // reclaimed vertical space. FOCUS is most useful for seeing a
            // single hovered creature's detail; when the player explicitly
            // asked to see all creatures' thoughts at once, that slot is
            // better spent on the thought list. Toggle back to LOG mode to
            // get FOCUS back.
            bool thoughtsMode = snapshot?.ThoughtEntries != null;

            if (!thoughtsMode)
            {
                DrawSectionHeader(startX, contentX, y, contentWidth, "FOCUS", QudColorParser.White);
                y--;

                int remainingAfterFocusHeader = y - bottomY + 1;
                // Phase 10 — when the AI goal-stack inspector is populated on the
                // focus snapshot, grant extra height to the focus panel so the
                // inspector block isn't clipped to 6 lines.
                bool inspectorActive = snapshot?.FocusSnapshot?.GoalStackLines != null
                    || snapshot?.FocusSnapshot?.LastThought != null;
                // 6 → 11: header+summary+HP already cost ~4-5 wrapped lines,
                // which starved the Afflicted block (live finding,
                // 2026-07-19). FormatFocus returns only real content lines,
                // so the extra ceiling costs nothing on effect-free targets.
                int focusCeiling = inspectorActive ? 14 : 11;
                int focusMaxLines = Mathf.Clamp(remainingAfterFocusHeader - 4, 2, focusCeiling);
                List<string> focusLines = SidebarTextFormatter.FormatFocus(snapshot?.FocusSnapshot, contentWidth, focusMaxLines, actionHint);
                for (int i = 0; i < focusLines.Count && y >= bottomY; i++, y--)
                {
                    Color color = i == 0
                        ? QudColorParser.White
                        : QudColorParser.Gray;
                    DrawText(contentX, y, focusLines[i], color, contentWidth);
                }

                if (y >= bottomY)
                    y--;
            }

            int bottomHeaderY = y;
            int bottomHeight = Mathf.Max(1, bottomHeaderY - bottomY);

            // Phase 10 — bottom panel is THOUGHTS when the 't' toggle is on
            // (SidebarStateBuilder populated ThoughtEntries), otherwise LOG.
            // Same tilemap, same container, same layout geometry — data-driven
            // swap. Text size parity is automatic: same panel rendering itself.
            if (thoughtsMode)
            {
                DrawThoughtsPanel(
                    startX, contentX, bottomHeaderY, bottomY, bottomHeight,
                    contentWidth, snapshot.ThoughtEntries);
            }
            else
            {
                DrawLogPanel(
                    startX, contentX, bottomHeaderY, bottomY, bottomHeight,
                    contentWidth, snapshot, flashActive);
            }

                SubmitGlyphs(bounds, rebuild);
                IsVisible = true;
                _needsRedraw = false;
                _lastSnapshotFingerprint = fingerprint;
                _lastFlashActive = flashActive;
                _lastShowedThoughts = snapshot?.ThoughtEntries != null;
                _lastScrollOffset = _logScrollOffsetRows;
            }
        }

        /// <summary>
        /// Cheap fingerprint over snapshot fields the sidebar visibly
        /// renders. Catches the common changes (HP/MP tick, focus target
        /// moved, new log line, vital flicker) so the Render fast-path can
        /// detect "nothing visibly changed, skip the redraw."
        ///
        /// <para>Stable across snapshot rebuilds when nothing changed:
        /// SidebarStateBuilder is a pure function of inputs, so identical
        /// inputs always produce identical lists. We hash by content, not
        /// by reference, since Build allocates fresh string instances.</para>
        ///
        /// <para>Not perfectly collision-free; collisions cause skipped
        /// renders which look like "stale sidebar". The default-FNV-style
        /// hash mixes well enough that real collisions are rare. Worst
        /// case: user hits any key (which calls MarkDirty → InvalidateContent)
        /// to force a refresh.</para>
        /// </summary>
        private static int ComputeSnapshotFingerprint(SidebarSnapshot snapshot)
        {
            if (snapshot == null) return 0;

            unchecked
            {
                int hash = 17;

                // Vital lines (HP, MP, AV, DV, WT, etc.) change often.
                if (snapshot.VitalLines != null)
                {
                    hash = hash * 31 + snapshot.VitalLines.Count;
                    for (int i = 0; i < snapshot.VitalLines.Count; i++)
                    {
                        var v = snapshot.VitalLines[i];
                        hash = hash * 31 + (v != null ? v.GetHashCode() : 0);
                    }
                }

                // Focus snapshot (hovered cell / creature stats / goal stack).
                var focus = snapshot.FocusSnapshot;
                if (focus != null)
                {
                    hash = hash * 31 + focus.X;
                    hash = hash * 31 + focus.Y;
                    hash = hash * 31 + (focus.Header != null ? focus.Header.GetHashCode() : 0);
                    hash = hash * 31 + (focus.Summary != null ? focus.Summary.GetHashCode() : 0);
                    hash = hash * 31 + (focus.LastThought != null ? focus.LastThought.GetHashCode() : 0);
                    if (focus.DetailLines != null)
                    {
                        hash = hash * 31 + focus.DetailLines.Count;
                        for (int i = 0; i < focus.DetailLines.Count; i++)
                            hash = hash * 31 + (focus.DetailLines[i] != null ? focus.DetailLines[i].GetHashCode() : 0);
                    }
                    if (focus.GoalStackLines != null)
                    {
                        hash = hash * 31 + focus.GoalStackLines.Count;
                        for (int i = 0; i < focus.GoalStackLines.Count; i++)
                            hash = hash * 31 + (focus.GoalStackLines[i] != null ? focus.GoalStackLines[i].GetHashCode() : 0);
                    }
                }

                // Log entries — newest-serial + count + text covers
                // insert, dedupe-stack-grew, and edit-in-place changes.
                // SidebarLogEntry is a struct so no null check needed.
                if (snapshot.LogEntriesNewestFirst != null)
                {
                    hash = hash * 31 + snapshot.LogEntriesNewestFirst.Count;
                    for (int i = 0; i < snapshot.LogEntriesNewestFirst.Count; i++)
                    {
                        var e = snapshot.LogEntriesNewestFirst[i];
                        hash = hash * 31 + e.NewestSerial;
                        hash = hash * 31 + e.Tick;
                        hash = hash * 31 + e.Count;
                        hash = hash * 31 + (e.Text != null ? e.Text.GetHashCode() : 0);
                    }
                }

                // Thought-mode entries (Phase 10 't' overlay).
                // SidebarThoughtEntry is a readonly struct.
                if (snapshot.ThoughtEntries != null)
                {
                    hash = hash * 31 + snapshot.ThoughtEntries.Count;
                    for (int i = 0; i < snapshot.ThoughtEntries.Count; i++)
                    {
                        var t = snapshot.ThoughtEntries[i];
                        hash = hash * 31 + (t.Name != null ? t.Name.GetHashCode() : 0);
                        hash = hash * 31 + (t.Thought != null ? t.Thought.GetHashCode() : 0);
                    }
                }

                // Status / weather text shown above the sidebar log.
                hash = hash * 31 + (snapshot.StatusText != null ? snapshot.StatusText.GetHashCode() : 0);

                return hash;
            }
        }

        /// <summary>Render the bottom panel as the live message log.</summary>
        private void DrawLogPanel(
            int startX, int contentX, int headerY, int bottomY, int height,
            int contentWidth, SidebarSnapshot snapshot, bool flashActive)
        {
            List<SidebarTextFormatter.LogLine> logLines = GetVisibleLogLines(
                snapshot,
                contentWidth,
                height,
                out bool hasOlderRows,
                out bool hasNewerRows);
            string logHeader = BuildLogHeader(hasOlderRows, hasNewerRows);
            Color logHeaderColor = flashActive ? QudColorParser.BrightYellow : QudColorParser.White;
            DrawSectionHeader(startX, contentX, headerY, contentWidth, logHeader, logHeaderColor);

            int firstLogY = bottomY + logLines.Count - 1;
            int maxAge = 0;
            for (int i = 0; i < logLines.Count; i++)
            {
                if (logLines[i].AgeIndex > maxAge)
                    maxAge = logLines[i].AgeIndex;
            }

            for (int i = 0; i < logLines.Count; i++)
            {
                SidebarTextFormatter.LogLine line = logLines[i];
                float t = maxAge <= 0 ? 0f : (float)line.AgeIndex / maxAge;
                Color lineColor = Color.Lerp(QudColorParser.White, QudColorParser.Gray, t);
                if (flashActive && line.AgeIndex == 0)
                    lineColor = QudColorParser.BrightYellow;

                int rowY = firstLogY - i;
                if (line.IsGroupSeparator)
                {
                    for (int column = 0; column < contentWidth; column++)
                        DrawChar(contentX + column, rowY, CP437TilesetGenerator.BoxHorizontal, new Color(.28f, .45f, .49f, 1));
                }
                else DrawText(contentX, rowY, line.Text, lineColor, contentWidth);
            }
        }

        /// <summary>
        /// Render the bottom panel as a per-creature thought list. Used when
        /// the renderer is instantiated as a standalone thought-overlay
        /// (Phase 10 't' toggle). Same tilemap + DrawText helpers as
        /// DrawLogPanel — that's what "reuse the same class as the logger"
        /// means in this refactor: one <c>GameplaySidebarRenderer</c> class
        /// serves both the main sidebar and the thought overlay, the only
        /// difference is which <c>SidebarSnapshot</c> it's given.
        /// </summary>
        private void DrawThoughtsPanel(
            int startX, int contentX, int headerY, int bottomY, int height,
            int contentWidth, IReadOnlyList<SidebarThoughtEntry> entries)
        {
            DrawSectionHeader(startX, contentX, headerY, contentWidth,
                "THOUGHTS", QudColorParser.BrightYellow);

            if (entries.Count == 0)
            {
                DrawText(contentX, headerY - 1, "(no creatures)",
                    QudColorParser.DarkGray, contentWidth);
                return;
            }

            int maxEntriesNoOverflow = Mathf.Max(1, height / 2);
            int maxEntriesWithOverflow = Mathf.Max(1, (height - 1) / 2);
            bool needsOverflow = entries.Count > maxEntriesNoOverflow;
            int shown = needsOverflow
                ? Mathf.Min(entries.Count, maxEntriesWithOverflow)
                : entries.Count;

            int y = headerY - 1;
            for (int i = 0; i < shown && y >= bottomY; i++)
            {
                var entry = entries[i];
                DrawText(contentX, y, entry.Name, QudColorParser.White, contentWidth);
                y--;
                if (y < bottomY) break;

                bool empty = string.IsNullOrEmpty(entry.Thought);
                string body = empty ? "  ..." : "  " + entry.Thought;
                Color color = empty ? QudColorParser.DarkGray : QudColorParser.Gray;
                DrawText(contentX, y, body, color, contentWidth);
                y--;
            }

            int overflow = entries.Count - shown;
            if (overflow > 0 && y >= bottomY)
            {
                DrawText(contentX, y, "... (" + overflow + " more)",
                    QudColorParser.DarkGray, contentWidth);
            }
        }

        private bool LogEntriesEqual(IReadOnlyList<SidebarLogEntry> entries)
        {
            int count = entries?.Count ?? 0;
            if (_retainedLogEntries.Count != count) return false;
            for (int i = 0; i < count; i++)
            {
                var a = _retainedLogEntries[i]; var b = entries[i];
                if (a.Text != b.Text || a.Tick != b.Tick || a.Count != b.Count || a.NewestSerial != b.NewestSerial)
                    return false;
            }
            return true;
        }

        private List<SidebarTextFormatter.LogLine> GetVisibleLogLines(
            SidebarSnapshot snapshot,
            int width,
            int height,
            out bool hasOlderRows,
            out bool hasNewerRows)
        {
            int logCount = snapshot?.LogEntriesNewestFirst?.Count ?? 0;
            int newestSerial = logCount > 0 ? snapshot.LogEntriesNewestFirst[0].NewestSerial : -1;
            int oldestSerial = logCount > 0 ? snapshot.LogEntriesNewestFirst[logCount - 1].NewestSerial : -1;
            int newestCount = logCount > 0 ? snapshot.LogEntriesNewestFirst[0].Count : 0;
            int oldestCount = logCount > 0 ? snapshot.LogEntriesNewestFirst[logCount - 1].Count : 0;
            bool cacheChanged = _cachedLogWidth != width ||
                                _cachedLogCount != logCount ||
                                _cachedNewestSerial != newestSerial ||
                                _cachedOldestSerial != oldestSerial ||
                                _cachedNewestCount != newestCount ||
                                _cachedOldestCount != oldestCount ||
                                !LogEntriesEqual(snapshot?.LogEntriesNewestFirst);

            bool viewportChanged = _lastLogViewportHeight != height;
            SidebarTextFormatter.LogLine? anchor = null;
            if (_logScrollOffsetRows > 0 && _cachedLogLines.Count > 0)
            {
                int oldEndExclusive = Mathf.Clamp(_cachedLogLines.Count - _logScrollOffsetRows, 1, _cachedLogLines.Count);
                anchor = _cachedLogLines[oldEndExclusive - 1];
            }

            if (cacheChanged)
            {
                _cachedLogLines.Clear();
                _cachedLogLines.AddRange(SidebarTextFormatter.FormatLog(snapshot?.LogEntriesNewestFirst, width));
                _cachedLogWidth = width;
                _cachedLogCount = logCount;
                _cachedNewestSerial = newestSerial;
                _cachedOldestSerial = oldestSerial;
                _cachedNewestCount = newestCount;
                _cachedOldestCount = oldestCount;
                _retainedLogEntries.Clear();
                if (snapshot?.LogEntriesNewestFirst != null)
                    for (int i = 0; i < snapshot.LogEntriesNewestFirst.Count; i++)
                        _retainedLogEntries.Add(snapshot.LogEntriesNewestFirst[i]);
            }

            if ((cacheChanged || viewportChanged) && anchor.HasValue)
            {
                int anchorIndex = FindMatchingAnchorIndex(_cachedLogLines, anchor.Value);
                if (anchorIndex >= 0)
                    _logScrollOffsetRows = Mathf.Max(0, _cachedLogLines.Count - (anchorIndex + 1));
            }

            _maxLogScrollOffsetRows = Mathf.Max(0, _cachedLogLines.Count - Mathf.Max(1, height));
            _logScrollOffsetRows = Mathf.Clamp(_logScrollOffsetRows, 0, _maxLogScrollOffsetRows);
            _lastLogViewportHeight = height;

            int endExclusive = _cachedLogLines.Count == 0
                ? 0
                : Mathf.Clamp(_cachedLogLines.Count - _logScrollOffsetRows, 1, _cachedLogLines.Count);
            int start = Mathf.Max(0, endExclusive - Mathf.Max(1, height));

            hasOlderRows = start > 0;
            hasNewerRows = endExclusive < _cachedLogLines.Count;

            _visibleLogLines.Clear();
            for (int i = start; i < endExclusive; i++)
                _visibleLogLines.Add(_cachedLogLines[i]);

            return _visibleLogLines;
        }

        private static int FindMatchingAnchorIndex(
            List<SidebarTextFormatter.LogLine> lines,
            SidebarTextFormatter.LogLine anchor)
        {
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                if (lines[i].MatchesIdentity(anchor))
                    return i;
            }

            if (anchor.EntryNewestSerial >= 0)
            {
                int bestIndex = -1;
                int bestDistance = int.MaxValue;
                for (int i = 0; i < lines.Count; i++)
                {
                    if (lines[i].EntryNewestSerial != anchor.EntryNewestSerial)
                        continue;

                    int distance = Mathf.Abs(lines[i].RowIndexWithinEntry - anchor.RowIndexWithinEntry);
                    if (distance < bestDistance || (distance == bestDistance && i > bestIndex))
                    {
                        bestDistance = distance;
                        bestIndex = i;
                    }
                }

                return bestIndex;
            }

            return -1;
        }

        private static string BuildLogHeader(bool hasOlderRows, bool hasNewerRows)
        {
            if (hasOlderRows && hasNewerRows)
                return "LOG ^v";
            if (hasOlderRows)
                return "LOG ^";
            if (hasNewerRows)
                return "LOG v";
            return "LOG";
        }

        private void DrawBackground(RectInt bounds, Color tint, bool rebuild)
        {
            Tile blockTile = null;
            if (rebuild)
            {
                _backgroundTilemap.ClearAllTiles();
                PerformanceDiagnostics.RecordTilemapClear();
                blockTile = HudPixelFont.GetTile(CP437TilesetGenerator.SolidBlock);
                if (blockTile == null)
                {
                    _backgroundBounds = default;
                    return;
                }
            }

            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    var pos = new Vector3Int(x, y, 0);
                    if (rebuild)
                    {
                        _backgroundTilemap.SetTile(pos, blockTile);
                        _backgroundTilemap.SetTileFlags(pos, TileFlags.None);
                    }
                    _backgroundTilemap.SetColor(pos, tint);
                }
            }
            _backgroundBounds = bounds;
            _backgroundTint = tint;
        }

        private void DrawDivider(int dividerX, int bottomY, int rows)
        {
            Tile dividerTile = HudPixelFont.GetTile(CP437TilesetGenerator.BoxVertical);
            if (dividerTile == null)
                return;

            for (int y = 0; y < rows; y++)
            {
                Vector3Int pos = new Vector3Int(dividerX, bottomY + y, 0);
                _glyphs.Add((pos, dividerTile, QudColorParser.DarkGray));
            }
        }

        private void DrawSectionHeader(int dividerX, int contentX, int y, int width, string title, Color color)
        {
            if (y < 0)
                return;

            DrawChar(dividerX, y, CP437TilesetGenerator.BoxTeeLeft, QudColorParser.DarkGray);
            for (int x = dividerX + 1; x < dividerX + width; x++)
                DrawChar(x, y, CP437TilesetGenerator.BoxHorizontal, QudColorParser.DarkGray);

            DrawText(contentX, y, title, color, width);
        }

        private void DrawText(int x, int y, string text, Color color, int maxChars)
        {
            if (_tilemap == null || string.IsNullOrEmpty(text) || maxChars <= 0)
                return;

            int len = Mathf.Min(text.Length, maxChars);
            for (int i = 0; i < len; i++)
            {
                char c = text[i];
                if (c == ' ')
                    continue;

                DrawChar(x + i, y, c, color);
            }
        }

        private void DrawChar(int x, int y, char c, Color color)
        {
            c = Cp437.Map(c);
            Tile tile = c < _runGlyphs.Length ? _runGlyphs[c] : null;
            if (ReferenceEquals(tile, null))
            {
                tile = HudPixelFont.GetTile(c);
                if (tile == null) return;
                if (c < _runGlyphs.Length) _runGlyphs[c] = tile;
            }

            _glyphs.Add((new Vector3Int(x, y, 0), tile, color));
        }

        // Turning a corner invalidates the readout even if only one numeral
        // changed. Resolve overlapping headers in draw order, then compare to
        // the actual map so external clears and recolors are repaired too.
        private void SubmitGlyphs(RectInt bounds, bool rebuild)
        {
            int count = bounds.width * bounds.height;
            if (_positions.Length < count)
            {
                _positions = new int[count];
                _displayed = new TileBase[count];
            }
            System.Array.Clear(_positions, 0, count);
            bool inside = true;
            for (int i = 0; i < _glyphs.Count; i++)
            {
                var p = _glyphs[i].position;
                int x = p.x - bounds.x, y = p.y - bounds.y;
                if ((uint)x >= bounds.width || (uint)y >= bounds.height) { inside = false; break; }
                ref int slot = ref _positions[y * bounds.width + x];
                slot = slot == 0 ? i + 1 : -1;
            }
            if (rebuild || !inside || _textBounds != bounds ||
                _tilemap.GetTilesBlockNonAlloc(new BoundsInt(bounds.x, bounds.y, 0, bounds.width, bounds.height, 1),
                    _displayed) != count)
            {
                _tilemap.ClearAllTiles();
                PerformanceDiagnostics.RecordTilemapClear();
                foreach (var glyph in _glyphs)
                {
                    _tilemap.SetTile(glyph.position, glyph.tile);
                    _tilemap.SetTileFlags(glyph.position, TileFlags.None);
                    _tilemap.SetColor(glyph.position, glyph.tint);
                }
                _textBounds = inside ? bounds : default;
                return;
            }
            for (int i = 0; i < count; i++)
            {
                if (_positions[i] <= 0)
                {
                    if (!ReferenceEquals(_displayed[i], null) && _displayed[i] != null)
                        _tilemap.SetTile(new Vector3Int(bounds.x + i % bounds.width, bounds.y + i / bounds.width, 0), null);
                    continue;
                }
                var (pos, tile, tint) = _glyphs[_positions[i] - 1];
                if (_displayed[i] != tile || _tilemap.GetTileFlags(pos) != TileFlags.None ||
                    _tilemap.GetTransformMatrix(pos) != tile.transform)
                {
                    if (_displayed[i] != null) _tilemap.SetTile(pos, null);
                    _tilemap.SetTile(pos, tile);
                    _tilemap.SetTileFlags(pos, TileFlags.None);
                }
                else if (_tilemap.GetColor(pos).Equals(tint)) continue;
                _tilemap.SetColor(pos, tint);
            }
            // A header writes a rule, then its title over the rule. Unity can
            // inherit the first glyph's transform. Replay the complete stack.
            foreach (var (pos, tile, tint) in _glyphs)
            {
                if (_positions[(pos.y - bounds.y) * bounds.width + pos.x - bounds.x] >= 0) continue;
                _tilemap.SetTile(pos, tile);
                _tilemap.SetTileFlags(pos, TileFlags.None);
                _tilemap.SetColor(pos, tint);
            }
        }
    }
}
