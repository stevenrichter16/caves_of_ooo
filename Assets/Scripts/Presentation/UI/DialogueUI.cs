using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Manages the current conversation's speech, reveal, paging and reply selection.
    /// </summary>
    public partial class DialogueUI : MonoBehaviour
    {
        public Tilemap Tilemap;
        public Tilemap BgTilemap;
        public Camera PopupCamera;
        public Entity PlayerEntity;
        public Zone CurrentZone;
        internal bool UseLedgerView;

        private const int POPUP_MAX_VISIBLE_CHOICES = 10;
        private const int POPUP_MIN_W = 32;
        private const int POPUP_MAX_W = 72;

        // Portrait panel: left gutter showing the speaker's glyph, faction,
        // and disposition word. The divider sits at col (PORTRAIT_W - 1), so
        // glyph/text content lives in cols 1..PORTRAIT_W-2 (8 cells wide).
        public bool UsePortraitPanel = true;
        private const int PORTRAIT_W = 10;

        // Opaque dark fill color for popup background (drawn on BgTilemap behind main glyphs)
        private static readonly Color PopupBgColor = new Color(0.05f, 0.05f, 0.08f, 0.92f);

        private bool _isOpen;
        private int _cursorIndex;
        private int _choiceScrollOffset;
        private int _textPage;
        internal int VisibleChoiceCount => UseLedgerView ? _ledgerVisibleChoices
            : Mathf.Min(DisplayedChoices.Count, POPUP_MAX_VISIBLE_CHOICES);
        // Keep an outer row on both sides of a full-height page for the font's ascenders and footer.
        private int TextPageCapacity => UseLedgerView ? LedgerTextCapacity
            : Mathf.Max(1, CenteredPopupLayout.GridHeight - VisibleChoiceCount - 6);
        private int TextPageCount => Mathf.Max(1, (_wrappedTextLines.Count + TextPageCapacity - 1) / TextPageCapacity);
        private int TextStart => _textPage * TextPageCapacity;
        private int VisibleTextLineCount => Mathf.Min(TextPageCapacity, Mathf.Max(0, _wrappedTextLines.Count - TextStart));
        private List<string> _wrappedTextLines = new List<string>();
        private bool _conversationEnded;
        private Vector2 _lastLedgerPointer;

        // Typewriter reveal state.
        private const float REVEAL_INTERVAL = 0.015f;
        private bool _revealing;
        private int _revealCount;       // cumulative characters revealed across all wrapped text lines
        private int _totalRevealChars;  // total chars in _wrappedTextLines (sum of lengths)
        private float _revealTimer;

        // Popup overlay-grid anchors (same top-left convention as PickupUI).
        // _popupW is computed per-render so the box shrinks/grows with content.
        private int _worldOriginX;
        private int _worldTopY;
        private int _popupH;
        private int _popupW;
        private int _maxTextWidth;
        private bool _bgDrawn;
        // Cached at DrawBgFill time so ClearBgRegion clears the rectangle we
        // ACTUALLY drew (popup width/origin may change between renders when
        // the dynamic-width popup shrinks or grows).
        private int _bgDrawnW;
        private int _bgDrawnH;
        private int _bgDrawnOriginX;
        private int _bgDrawnTopY;

        // Previously-drawn FG rectangle. Cached at Render time so the NEXT
        // Render/Close can erase the tiles we actually painted, even after
        // _popupW/_popupH/_worldOriginX/_worldTopY have shifted to the new
        // node's dimensions. Without this, advancing to a shorter dialogue
        // node left the prior node's top border / action bar painted
        // outside the new rectangle — ghost borders stacked above a
        // shrinking conversation box.
        private bool _fgDrawn;
        private int _fgDrawnW;
        private int _fgDrawnH;
        private int _fgDrawnOriginX;
        private int _fgDrawnTopY;

        public bool IsOpen => _isOpen;
        public bool ConversationEnded => _conversationEnded;
        /// <summary>Actual letter selecting the closing choice. Revealing text,
        /// navigation, mouse/confirm and Open leave this None.</summary>
        public KeyCode ClosingActivationKey { get; private set; }

        private QuartermasterRentalDialogue.Review _review;
        private string _rackNotice;
        private IReadOnlyList<ChoiceData> DisplayedChoices => _review?.Choices ?? ConversationManager.VisibleChoices;
        private string DisplayedText => _review?.Text ?? (_rackNotice + ConversationManager.CurrentText);
        private bool OnOffer => _review == null && _cursorIndex >= 0 && _cursorIndex < DisplayedChoices.Count
            && QuartermasterRentalDialogue.IsOffer(DisplayedChoices[_cursorIndex]);

        public void Open()
        {
            if (!ConversationManager.IsActive) return;
            _review = null;
            _rackNotice = null;
            _isOpen = true;
            _cursorIndex = 0;
            _conversationEnded = false;
            ClosingActivationKey = KeyCode.None;
            if (UseLedgerView) _lastLedgerPointer = ReadLedgerPointer(out _, out _);
            CapturePortrait();
            RebuildText();
            Render();
        }

        public void Close()
        {
            _review = null;
            _rackNotice = null;
            _isOpen = false;
            HideLedgerView();
            ClearPortrait();
            // Clear foreground glyphs (borders, text, choices, action bar)
            // using the rectangle cached at the last Render — not the
            // current _popupW/_popupH, which may have shifted from a prior
            // node's layout.
            ClearFgRegion();
            ClearBgRegion();
            if (ConversationManager.IsActive)
                ConversationManager.EndConversation();
        }

        /// <summary>
        /// Unity-driven per-frame tick. Advances the typewriter reveal while
        /// the dialog is open. Independent of HandleInput so the stream
        /// doesn't stall between input events.
        /// </summary>
        private void Update()
        {
            if (!_isOpen) return;
            if (UseLedgerView)
            {
                RefreshLedgerPortrait();
                if (_ledgerDrawnPad != NativeGamepadInput.ShowHints) Render();
            }
            if (!_revealing) return;
            _revealTimer += Time.deltaTime;
            bool rendered = false;
            while (_revealTimer >= REVEAL_INTERVAL && _revealCount < _totalRevealChars)
            {
                _revealTimer -= REVEAL_INTERVAL;
                _revealCount++;
                rendered = true;
            }
            if (_revealCount >= _totalRevealChars)
            {
                _revealing = false;
                _revealCount = _totalRevealChars;
                rendered = true;
            }
            if (rendered) Render();
        }

        public void HandleInput()
        {
            if (!_isOpen) return;
            ClosingActivationKey = KeyCode.None;

            bool click;
            Vector2 pointer;
            float wheel = 0f;
            if (UseLedgerView) pointer = ReadLedgerPointer(out click, out wheel);
            else
            {
                pointer = Input.mousePosition;
                click = Input.GetMouseButtonDown(0);
            }

            // A stationary pointer must not pull focus away from keyboard or controller navigation.
            if (!UseLedgerView || pointer != _lastLedgerPointer)
            {
                _lastLedgerPointer = pointer;
                int hoverRow = GetChoiceRowAtPointer(pointer);
                if (hoverRow >= 0 && hoverRow != _cursorIndex)
                {
                    _cursorIndex = hoverRow;
                    Render();
                }
            }

            var choices = DisplayedChoices;

            if (OnOffer && InputHelper.GetKeyDown(KeyCode.F1))
            {
                SelectChoice(_cursorIndex);
                return;
            }
            if (_review != null && InputHelper.GetKeyDown(KeyCode.Escape))
            {
                FinishReview(false);
                return;
            }

            // Escape to close (if allowed)
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                if (ConversationManager.CurrentNode == null ||
                    ConversationManager.CurrentNode.AllowEscape)
                {
                    _conversationEnded = true;
                    Close();
                    return;
                }
            }

            // Page movement is presentation only. At either endpoint it leaves
            // reveal state untouched, so it cannot eat the next confirmation.
            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.PageUp))
            { MoveTextPage(-1); return; }
            if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.PageDown))
            { MoveTextPage(1); return; }
            if (UseLedgerView && click && TryLedgerTextPageAtScreen(pointer, out int pageDelta))
            { MoveTextPage(pageDelta); return; }
            if (UseLedgerView && Mathf.Abs(wheel) > .01f && IsLedgerChoiceAreaAtScreen(pointer))
            { ScrollLedgerChoices(wheel > 0 ? -1 : 1); return; }

            // Dialogue has one safe reading input per device. A press after the
            // last character, even on the same frame, cannot spend a response.
            // Query the controller's X binding directly so keyboard I still
            // selects its own reply if shown.
            if (InputHelper.GetKeyDown(KeyCode.Space) || NativeGamepadInput.GetKeyDown(KeyCode.I))
            {
                if (_revealing) FinishText();
                return;
            }

            // Existing confirm and reply shortcuts can still skip the reveal.
            if (_revealing)
            {
                bool skip = InputHelper.GetKeyDown(KeyCode.Return) || click;
                if (!skip)
                {
                    for (int i = 0; i < choices.Count; i++)
                    {
                        var key = MenuShortcutMap.Key(MenuShortcutMap.Positional(i));
                        if (key == KeyCode.None) break;
                        if (InputHelper.GetKeyDown(key)) { skip = true; break; }
                    }
                }
                if (skip)
                {
                    FinishText();
                    return;
                }
                // Arrow keys are allowed to pre-position the cursor; fall through.
            }

            // Mouse click
            if (click)
            {
                int clickedRow = GetChoiceRowAtPointer(pointer);
                if (clickedRow >= 0 && clickedRow < choices.Count)
                {
                    SelectChoice(clickedRow);
                    return;
                }
            }

            // Up/Down navigation
            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K))
            {
                if (_cursorIndex > 0)
                    _cursorIndex--;
                Render();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J))
            {
                if (_cursorIndex < choices.Count - 1)
                    _cursorIndex++;
                Render();
                return;
            }

            // Enter to select
            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                if (choices.Count > 0)
                    SelectChoice(_cursorIndex);
                return;
            }

            // Labels remain absolute, but an unseen shortcut must not activate
            // an action outside the drawn window (including injected attack).
            for (int i = _choiceScrollOffset; i < _choiceScrollOffset + VisibleChoiceCount; i++)
            {
                var key = MenuShortcutMap.Key(MenuShortcutMap.Positional(i));
                if (key == KeyCode.None) break;
                if (InputHelper.GetKeyDown(key))
                {
                    ClosingActivationKey = key;
                    SelectChoice(i);
                    return;
                }
            }
        }

        private void SelectChoice(int index)
        {
            _rackNotice = null;
            if (_review != null)
            {
                FinishReview(index == 0 && _review.CanRent);
                return;
            }
            _review = QuartermasterRentalDialogue.Inspect(index);
            if (_review != null)
            {
                ShowImmediately(0);
                return;
            }
            bool continues = ConversationManager.SelectChoice(index);
            if (!continues)
            {
                _conversationEnded = true;
                Close();
                return;
            }

            _cursorIndex = 0;
            RebuildText();
            Render();
        }

        private void FinishReview(bool pay)
        {
            var review = _review;
            _review = null;
            bool rented = pay && ConversationManager.ConfirmRental(review);
            if (!ConversationManager.IsActive) { Close(); return; }
            if (pay && !rented) _rackNotice = "The offer changed. No Ink spent. Check the rack again.\n";
            ShowImmediately(rented ? 0 : review.Row);
        }

        private void ShowImmediately(int row)
        {
            _cursorIndex = Mathf.Clamp(row, 0, Mathf.Max(0, DisplayedChoices.Count - 1));
            RebuildText();
            _revealing = false;
            _revealCount = _totalRevealChars;
            Render();
        }

        private void RebuildText()
        {
            _wrappedTextLines.Clear();
            _textPage = 0;
            _choiceScrollOffset = 0;
            if (UseLedgerView)
            {
                WrapLedgerSpeech(DisplayedText);
                ResetReveal();
                return;
            }
            if (ConversationManager.CurrentNode == null)
            {
                _popupW = POPUP_MIN_W;
                _maxTextWidth = _popupW - 4;
                return;
            }

            string text = DisplayedText;

            // ----- Compute desired popup width -----
            // Layout budget per row:
            //   border(1) + padding(1) + content + padding(1) + border(1) = content + 4
            //
            // Text rows: scan pre-wrap paragraphs for the longest single line.
            int longestTextLine = 0;
            if (!string.IsNullOrEmpty(text))
            {
                string[] paragraphs = text.Split('\n');
                for (int p = 0; p < paragraphs.Length; p++)
                    if (paragraphs[p].Length > longestTextLine)
                        longestTextLine = paragraphs[p].Length;
            }

            // Choice rows: border(1) + cursor(1) + hotkey(2) + space(1) + tag(up to 8) +
            //   space(1) + choiceText + padding(1) + border(1) = choiceText + tagLen + 9
            int longestChoiceRow = 0;
            var choices = DisplayedChoices;
            for (int i = 0; i < choices.Count; i++)
            {
                InferChoiceTag(choices[i], out string tag, out Color _);
                int tagLen = string.IsNullOrEmpty(tag) ? 0 : tag.Length + 1; // tag + trailing space
                int txt = choices[i].Text != null ? choices[i].Text.Length : 0;
                int row = txt + tagLen + 9; // cursor + hotkey + spacing + borders
                if (row > longestChoiceRow) longestChoiceRow = row;
            }

            // Title: border(1) + horizontal bars(2) + "[ g NAME ]" + horizontal bars(2) + border(1)
            string speakerName = ConversationManager.Speaker != null
                ? (ConversationManager.Speaker.GetDisplayName() ?? "")
                : "";
            // Must match the Render formula: maxNameLen = _popupW - contentOffsetX - 14.
            // So to avoid truncation: _popupW >= 14 + contentOffsetX + nameLen.
            // portraitOverhead is added below, so titleMinW just needs 14 + nameLen.
            int titleMinW = 14 + speakerName.Length;

            int needed = Mathf.Max(titleMinW, longestTextLine + 4, longestChoiceRow);
            // Portrait panel eats PORTRAIT_W columns on the left, so the budget
            // for title/text/choices in the right panel needs that much more.
            int portraitOverhead = UsePortraitPanel ? PORTRAIT_W : 0;
            _popupW = Mathf.Clamp(needed + portraitOverhead, POPUP_MIN_W, POPUP_MAX_W);
            _maxTextWidth = _popupW - 4 - portraitOverhead;
            if (_maxTextWidth < 1) _maxTextWidth = 1;

            WrapText(text, _maxTextWidth, _wrappedTextLines);
            if (_wrappedTextLines.Count > TextPageCapacity)
            {
                // Long reports need room for paired keyboard/controller hints.
                // Ordinary nodes retain their existing dynamic width exactly.
                _popupW = POPUP_MAX_W;
                _maxTextWidth = _popupW - 4 - portraitOverhead;
                _wrappedTextLines.Clear();
                WrapText(text, _maxTextWidth, _wrappedTextLines);
            }
            ResetReveal();
        }

        private void MoveTextPage(int delta)
        {
            int page = Mathf.Clamp(_textPage + delta, 0, TextPageCount - 1);
            if (page == _textPage) return;
            _textPage = page;
            ResetReveal();
            Render();
        }

        private void ScrollLedgerChoices(int delta)
        {
            int visible = VisibleChoiceCount;
            int lastOffset = DisplayedChoices.Count - visible;
            int offset = Mathf.Clamp(_choiceScrollOffset + delta, 0, lastOffset);
            if (visible == 0 || offset == _choiceScrollOffset) return;
            _choiceScrollOffset = offset;
            _cursorIndex = Mathf.Clamp(_cursorIndex, offset, offset + visible - 1);
            Render();
        }

        private void FinishText()
        {
            _revealCount = _totalRevealChars;
            _revealing = false;
            Render();
        }

        private void ResetReveal()
        {
            _totalRevealChars = 0;
            for (int i = TextStart; i < TextStart + VisibleTextLineCount; i++)
                _totalRevealChars += _wrappedTextLines[i].Length;
            _revealCount = 0;
            _revealTimer = 0f;
            _revealing = _totalRevealChars > 0;
        }

        /// <summary>
        /// Word-wrap text into lines of maxWidth characters.
        /// </summary>
        private static void WrapText(string text, int maxWidth, List<string> lines)
        {
            if (string.IsNullOrEmpty(text))
            {
                lines.Add("");
                return;
            }

            // Split on explicit newlines first
            string[] paragraphs = text.Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                string para = paragraphs[p];
                if (para.Length <= maxWidth)
                {
                    lines.Add(para);
                    continue;
                }

                int pos = 0;
                while (pos < para.Length)
                {
                    int remaining = para.Length - pos;
                    if (remaining <= maxWidth)
                    {
                        lines.Add(para.Substring(pos));
                        break;
                    }

                    // Find last space within maxWidth
                    int breakAt = para.LastIndexOf(' ', pos + maxWidth - 1, maxWidth);
                    if (breakAt <= pos)
                        breakAt = pos + maxWidth; // force break

                    lines.Add(para.Substring(pos, breakAt - pos));
                    pos = breakAt;
                    if (pos < para.Length && para[pos] == ' ')
                        pos++; // skip the space
                }
            }
        }

        // ===== Rendering =====

        private void UpdateSelectionWindow()
        {
            var choices = DisplayedChoices;
            int choiceCount = VisibleChoiceCount;
            _cursorIndex = Mathf.Clamp(_cursorIndex, 0, Mathf.Max(0, choices.Count - 1));
            _choiceScrollOffset = Mathf.Clamp(_choiceScrollOffset, 0, Mathf.Max(0, choices.Count - choiceCount));
            if (_cursorIndex < _choiceScrollOffset) _choiceScrollOffset = _cursorIndex;
            if (_cursorIndex >= _choiceScrollOffset + choiceCount)
                _choiceScrollOffset = Mathf.Max(0, _cursorIndex - choiceCount + 1);
            _textPage = Mathf.Clamp(_textPage, 0, TextPageCount - 1);
        }

        private void ComputePopupPosition()
        {
            int choiceCount = VisibleChoiceCount;
            int textLines = VisibleTextLineCount;

            // Layout: top border (with embedded title) + text lines + blank + choices + bottom border + action bar
            // = 1 + textLines + 1 + choiceCount + 1 + 1
            int interiorRows = textLines + 1 + choiceCount;
            if (NativePortraitLayout) interiorRows = Mathf.Max(7, interiorRows);
            _popupH = interiorRows + 3;

            _worldOriginX = CenteredPopupLayout.GetCenteredOriginX(_popupW);
            _worldTopY = CenteredPopupLayout.GetCenteredTopY(_popupH);
        }

        private void Render()
        {
            using (PerformanceMarkers.Ui.DialogueRender.Auto())
            {
                PerformanceDiagnostics.RecordDialogueRender();
                if (!ConversationManager.IsActive)
                    return;
                UpdateSelectionWindow();
                if (UseLedgerView)
                {
                    RenderLedgerView();
                    return;
                }
                if (Tilemap == null) return;

                // Erase the PREVIOUS draw first (both FG and BG) using the
                // cached rectangles — popup width/height can change per
                // node, so we can't use the current values to clear the
                // old paint.
                ClearFgRegion();
                ClearBgRegion();

                ComputePopupPosition();

                var choices = DisplayedChoices;
                int choiceCount = VisibleChoiceCount;
                int textLines = VisibleTextLineCount;

                // Reuse the body backing across the complete owned footprint, including hints.
                DrawBgFill(0, 0, _popupW, _popupH);

                // ----- Top border with embedded title: ╞══[ g Speaker Name ]═════╡ -----
                var speaker = ConversationManager.Speaker;
                char speakerGlyph = '?';
                Color speakerGlyphColor = QudColorParser.White;
                string speakerName = "";
                if (speaker != null)
                {
                    var render = speaker.GetPart<RenderPart>();
                    if (render != null && !string.IsNullOrEmpty(render.RenderString))
                    {
                        speakerGlyph = render.RenderString[0];
                        speakerGlyphColor = QudColorParser.Parse(render.ColorString);
                    }

                    speakerName = speaker.GetDisplayName() ?? "";
                }

                int feeling = (speaker != null && PlayerEntity != null)
                    ? FactionManager.GetFeeling(speaker, PlayerEntity)
                    : 0;
                DispositionInfo(feeling, out Color borderColor, out Color dispoColor, out string dispoWord);

                int contentOffsetX = UsePortraitPanel ? PORTRAIT_W : 0;
                int dividerX = UsePortraitPanel ? (PORTRAIT_W - 1) : -1;

                int maxNameLen = _popupW - contentOffsetX - 14;
                if (maxNameLen < 1)
                    maxNameLen = 1;
                if (speakerName.Length > maxNameLen)
                    speakerName = speakerName.Substring(0, maxNameLen);
                int titleLen = 6 + speakerName.Length;
                int titleStart = contentOffsetX + 3;

                DrawChar(0, 0, CP437TilesetGenerator.BoxTopLeft, borderColor);
                DrawChar(_popupW - 1, 0, CP437TilesetGenerator.BoxTopRight, borderColor);
                for (int i = 1; i < titleStart; i++)
                    DrawChar(i, 0, CP437TilesetGenerator.BoxHorizontal, borderColor);
                for (int i = titleStart + titleLen; i < _popupW - 1; i++)
                    DrawChar(i, 0, CP437TilesetGenerator.BoxHorizontal, borderColor);
                if (dividerX > 0 && dividerX < titleStart)
                    DrawChar(dividerX, 0, CP437TilesetGenerator.BoxTeeDown, borderColor);

                int tx = titleStart;
                DrawChar(tx, 0, '[', QudColorParser.Gray); tx++;
                DrawChar(tx, 0, ' ', QudColorParser.Gray); tx++;
                DrawChar(tx, 0, speakerGlyph, speakerGlyphColor); tx++;
                DrawChar(tx, 0, ' ', QudColorParser.Gray); tx++;
                DrawText(tx, 0, speakerName, QudColorParser.BrightYellow); tx += speakerName.Length;
                DrawChar(tx, 0, ' ', QudColorParser.Gray); tx++;
                DrawChar(tx, 0, ']', QudColorParser.Gray);

                int y = 1;
                int revealedSoFar = 0;
                for (int i = 0; i < textLines; i++)
                {
                    DrawChar(0, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    DrawChar(_popupW - 1, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    if (dividerX > 0)
                        DrawChar(dividerX, y, CP437TilesetGenerator.BoxVertical, borderColor);

                    string line = _wrappedTextLines[TextStart + i];
                    int drawCount;
                    if (!_revealing)
                    {
                        drawCount = line.Length;
                    }
                    else
                    {
                        int remaining = _revealCount - revealedSoFar;
                        if (remaining <= 0)
                            drawCount = 0;
                        else if (remaining >= line.Length)
                            drawCount = line.Length;
                        else
                            drawCount = remaining;
                    }

                    if (drawCount > 0)
                        DrawText(contentOffsetX + 2, y, line.Substring(0, drawCount), QudColorParser.White);
                    revealedSoFar += line.Length;
                    y++;
                }

                DrawChar(0, y, CP437TilesetGenerator.BoxVertical, borderColor);
                DrawChar(_popupW - 1, y, CP437TilesetGenerator.BoxVertical, borderColor);
                if (dividerX > 0)
                    DrawChar(dividerX, y, CP437TilesetGenerator.BoxVertical, borderColor);
                if (choices.Count > choiceCount)
                    DrawText(contentOffsetX + 2, y, "Choices " + (_choiceScrollOffset + 1) + "-"
                        + (_choiceScrollOffset + choiceCount) + " of " + choices.Count, QudColorParser.DarkGray);
                y++;

                for (int row = 0; row < choiceCount; row++)
                {
                    int i = _choiceScrollOffset + row;
                    DrawChar(0, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    DrawChar(_popupW - 1, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    if (dividerX > 0)
                        DrawChar(dividerX, y, CP437TilesetGenerator.BoxVertical, borderColor);

                    bool selected = i == _cursorIndex;
                    if (selected && !_revealing)
                        DrawChar(contentOffsetX + 1, y, '>', QudColorParser.White);

                    int col = contentOffsetX + 2;
                    char hotkey = MenuShortcutMap.Positional(i);
                    if (hotkey != '\0')
                    {
                        string hk = hotkey + ")";
                        Color hkColor = _revealing
                            ? QudColorParser.DarkGray
                            : (selected ? QudColorParser.White : QudColorParser.Gray);
                        DrawText(col, y, hk, hkColor);
                        col += 3;
                    }

                    InferChoiceTag(choices[i], out string tag, out Color tagColor);
                    if (!string.IsNullOrEmpty(tag))
                    {
                        DrawText(col, y, tag, _revealing ? QudColorParser.DarkGray : tagColor);
                        col += tag.Length + 1;
                    }

                    string choiceText = choices[i].Text ?? "";
                    int maxLen = _popupW - 2 - col;
                    if (maxLen < 1)
                        maxLen = 1;
                    if (choiceText.Length > maxLen)
                        choiceText = choiceText.Substring(0, maxLen - 1) + "~";
                    Color textColor = _revealing
                        ? QudColorParser.DarkGray
                        : (selected ? QudColorParser.BrightCyan : QudColorParser.Gray);
                    DrawText(col, y, choiceText, textColor);
                    y++;
                }

                // Short native portraits need room below the choices. Append
                // padding here so the established choice and pointer rows stay put.
                while (y < _popupH - 2)
                {
                    DrawChar(0, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    DrawChar(_popupW - 1, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    if (dividerX > 0) DrawChar(dividerX, y, CP437TilesetGenerator.BoxVertical, borderColor);
                    y++;
                }

                DrawChar(0, y, CP437TilesetGenerator.BoxBottomLeft, borderColor);
                for (int i = 1; i < _popupW - 1; i++)
                    DrawChar(i, y, CP437TilesetGenerator.BoxHorizontal, borderColor);
                DrawChar(_popupW - 1, y, CP437TilesetGenerator.BoxBottomRight, borderColor);
                if (dividerX > 0)
                    DrawChar(dividerX, y, CP437TilesetGenerator.BoxTeeUp, borderColor);
                y++;

                if (UsePortraitPanel && dividerX > 0)
                {
                    int panelInnerWidth = dividerX - 1;
                    int interiorRows = _popupH - 3;
                    int gap = interiorRows >= 5 ? 2 : 1;

                    int glyphRow = 1;
                    int glyphCol = 1 + (panelInnerWidth - 1) / 2;
                    if (!NativePortraitLayout) DrawChar(glyphCol, glyphRow, speakerGlyph, speakerGlyphColor);

                    // The portrait panel was the last surface in the game
                    // printing a raw internal faction ID at the player —
                    // "Palimpsest" where every other surface (standings
                    // UI, reputation lines, NPC-relations lines) has long
                    // said "the Recension". IDs are frozen for save
                    // compat (Lore/TERMS.md); display names are not, and
                    // this panel never got the memo. Felling W0.3.
                    //
                    // The panel is eight characters wide, so the leading
                    // article is dropped before truncation: "Recension"
                    // fits where "the Recen" would not have.
                    string factionId = speaker != null ? FactionManager.GetFaction(speaker) : null;
                    string faction = string.IsNullOrEmpty(factionId)
                        ? null
                        : StripLeadingArticle(FactionManager.GetDisplayName(factionId));
                    if (!string.IsNullOrEmpty(faction))
                    {
                        int maxFacLen = panelInnerWidth;
                        string f = faction.Length > maxFacLen ? faction.Substring(0, maxFacLen) : faction;
                        int facRow = NativePortraitLayout ? 6 : glyphRow + gap;
                        int facCol = 1 + (panelInnerWidth - f.Length) / 2;
                        if (facRow <= interiorRows)
                            DrawText(facCol, facRow, f, QudColorParser.Gray);
                    }

                    string dispo = dispoWord;
                    if (!string.IsNullOrEmpty(dispo))
                    {
                        int maxDispoLen = panelInnerWidth;
                        string d = dispo.Length > maxDispoLen ? dispo.Substring(0, maxDispoLen) : dispo;
                        int dispoRow = NativePortraitLayout ? 7 : glyphRow + gap * 2;
                        int dispoCol = 1 + (panelInnerWidth - d.Length) / 2;
                        if (dispoRow <= interiorRows)
                            DrawText(dispoCol, dispoRow, d, dispoColor);
                    }
                }

                string actions = TextPageCount > 1
                    ? " [Left/LB]prev [Right/RB]next " + (_textPage + 1) + "/" + TextPageCount + " [Enter/A]select [Esc/B]close"
                    : " [Enter]select [a-z]quick [Esc]close";
                if (actions.Length > _popupW)
                    actions = actions.Substring(0, _popupW);
                DrawText(0, y, actions, QudColorParser.Gray);

                // Record the full FG footprint we just painted so the NEXT
                // Render/Close can erase it even if the popup's width,
                // height, or origin change with the next dialogue node.
                _fgDrawn = true;
                _fgDrawnW = _popupW;
                _fgDrawnH = _popupH;
                _fgDrawnOriginX = _worldOriginX;
                _fgDrawnTopY = _worldTopY;
            }
        }

        /// <summary>
        /// Derive border color, disposition color, and disposition word from a feeling value.
        /// Single source of truth — avoids comparing Color structs to infer disposition.
        /// </summary>
        private static void DispositionInfo(int feeling, out Color borderColor, out Color dispoColor, out string word)
        {
            if (feeling <= -10)      { borderColor = QudColorParser.BrightRed;    dispoColor = QudColorParser.BrightRed;    word = "hostile"; }
            else if (feeling >= 50)  { borderColor = QudColorParser.BrightGreen;  dispoColor = QudColorParser.BrightGreen;  word = "allied";  }
            else if (feeling >= 25)  { borderColor = QudColorParser.BrightYellow; dispoColor = QudColorParser.BrightYellow; word = "warm";    }
            else                     { borderColor = QudColorParser.Gray;         dispoColor = QudColorParser.Gray;         word = "neutral"; }
        }

        /// <summary>
        /// Inspect the choice's Actions and Target to produce a short semantic tag.
        /// </summary>
        private static void InferChoiceTag(ChoiceData choice, out string tag, out Color color)
        {
            if (choice is RegionalWorkChoice work)
            {
                tag = work.Tag;
                color = QudColorParser.BrightYellow;
                return;
            }
            if (choice != null && choice.Actions != null)
            {
                for (int i = 0; i < choice.Actions.Count; i++)
                {
                    string key = choice.Actions[i].Key;
                    if (key == Concerns.ConcernConversation.OpenAction)
                    {
                        string route = choice.Actions[i].Value ?? "";
                        tag = route.StartsWith("pitch|") ? "[Work]" : route.StartsWith("status|") ? "[Ongoing]"
                            : route.StartsWith("report|") ? "[Report]" : "[Ask]";
                        color = QudColorParser.BrightYellow;
                        return;
                    }
                    if (key == Concerns.ConcernConversation.AcceptAction) { tag = "[Accept]"; color = QudColorParser.BrightGreen; return; }
                    if (key == Concerns.ConcernConversation.RefuseAction)
                    {
                        string id = choice.Actions[i].Value;
                        bool active = !string.IsNullOrEmpty(id) && Storylets.StoryletPart.Current?.IsQuestActive(Concerns.ConcernRegistry.QuestIdFor(id)) == true;
                        tag = active ? "[Abandon]" : "[Ends offer]";
                        color = QudColorParser.BrightRed; return;
                    }
                    if (key == Concerns.ConcernConversation.OfferAction && choice.Actions[i].Value is string offer)
                    {
                        var parts = offer.Split('|');
                        var plan = parts.Length == 2 ? Concerns.ConcernRegistry.Get(parts[0])?.Approaches.Find(a => a.Id == parts[1]) : null;
                        if (plan?.HasDecisionReceipt == true && plan.HasRead)
                        { tag = "[Settle]"; color = QudColorParser.BrightYellow; return; }
                    }
                    if (key == Concerns.ConcernConversation.ReportAction) { tag = "[Collect]"; color = QudColorParser.BrightGreen; return; }
                    if (key == "SellMineral" && choice.Actions[i].Value == "PaleSalt")
                    { tag = "[Give]"; color = QudColorParser.BrightYellow; return; }
                    if (key == "StartAttack") { tag = "[Attack]"; color = QudColorParser.BrightRed; return; }
                    if (key == "RentItem") { tag = "[Inspect]"; color = QudColorParser.BrightYellow; return; }
                    if (key == "StartTrade")  { tag = "[Trade]";  color = QudColorParser.BrightGreen; return; }
                    // Action names describe the speaker. The player reads the response.
                    if (key == "GiveItem") { tag = "[Receive]"; color = QudColorParser.BrightYellow; return; }
                    if (key == "TakeItem" || key == "TakeItemWithTag" || key == "TakeItemCount")
                    { tag = "[Hand over]"; color = QudColorParser.BrightYellow; return; }
                    if (key == "CopyGrimoire") { tag = "[Copy]";  color = QudColorParser.BrightMagenta; return; }
                }
            }
            if (choice != null && choice.Target == "End") { tag = "[Leave]"; color = QudColorParser.DarkGray; return; }
            tag = "[Talk]";
            color = QudColorParser.DarkCyan;
        }

        /// <summary>
        /// Fills the popup rect on BgTilemap with opaque dark blocks.
        /// </summary>
        private void DrawBgFill(int gx, int gy, int width, int height)
        {
            if (BgTilemap == null) return;
            var blockTile = CP437TilesetGenerator.GetUiTile(CP437TilesetGenerator.SolidBlock);
            if (blockTile == null) return;
            for (int dy = 0; dy < height; dy++)
            {
                for (int dx = 0; dx < width; dx++)
                {
                    int wx = _worldOriginX + gx + dx;
                    int wy = _worldTopY - (gy + dy);
                    var pos = new Vector3Int(wx, wy, 0);
                    BgTilemap.SetTile(pos, blockTile);
                    BgTilemap.SetTileFlags(pos, TileFlags.None);
                    BgTilemap.SetColor(pos, PopupBgColor);
                }
            }
            _bgDrawn = true;
            _bgDrawnW = width;
            _bgDrawnH = height;
            _bgDrawnOriginX = _worldOriginX + gx;
            _bgDrawnTopY = _worldTopY - gy;
        }

        /// <summary>
        /// Clears the bg tiles we drew behind the last-rendered popup.
        /// Uses the rectangle geometry cached at DrawBgFill time because the
        /// popup's width + origin may have changed between renders.
        /// ZoneRenderer's unexplored-fog pass will rewrite these cells as needed on redraw.
        /// </summary>
        private void ClearBgRegion()
        {
            if (!_bgDrawn || BgTilemap == null) return;
            for (int dy = 0; dy < _bgDrawnH; dy++)
            {
                for (int dx = 0; dx < _bgDrawnW; dx++)
                {
                    int wx = _bgDrawnOriginX + dx;
                    int wy = _bgDrawnTopY - dy;
                    BgTilemap.SetTile(new Vector3Int(wx, wy, 0), null);
                }
            }
            _bgDrawn = false;
        }

        // ===== Mouse =====

        private static Vector2 ReadLedgerPointer(out bool click, out float wheel)
        {
            var mouse = Mouse.current;
            if (mouse != null && mouse.enabled)
            {
                click = mouse.leftButton.wasPressedThisFrame;
                wheel = mouse.scroll.ReadValue().y;
                return mouse.position.ReadValue();
            }
            click = Input.GetMouseButtonDown(0);
            wheel = Input.mouseScrollDelta.y;
            return Input.mousePosition;
        }

        private int GetChoiceRowAtPointer(Vector2 pointer)
        {
            if (UseLedgerView) return GetLedgerChoiceRowAtScreen(pointer);
            if (!CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap, pointer, out int gridX, out int gridY))
                return -1;

            return GetChoiceRowAtCell(gridX - _worldOriginX, _worldTopY - gridY);
        }

        // Shared by the actual pointer path and focused-window regression tests.
        private int GetChoiceRowAtCell(int gx, int gy)
        {
            int choicesStartY = 1 + VisibleTextLineCount + 1;
            int choiceCount = VisibleChoiceCount;

            // Only count clicks in the right panel (not the portrait column).
            int leftEdge = UsePortraitPanel ? PORTRAIT_W : 1;
            if (gx >= leftEdge && gx < _popupW - 1
                && gy >= choicesStartY && gy < choicesStartY + choiceCount)
            {
                return _choiceScrollOffset + gy - choicesStartY;
            }
            return -1;
        }

        // ===== Drawing Helpers (world-space, same as PickupUI) =====

        /// <summary>
        /// Erase the FG tiles painted by the previous Render() call, using
        /// the origin/size we recorded at that time — NOT the current
        /// _worldOriginX/_worldTopY/_popupW/_popupH, which may have been
        /// reassigned for the new dialogue node's layout.
        /// </summary>
        private void ClearFgRegion()
        {
            if (!_fgDrawn || Tilemap == null) return;

            for (int dy = 0; dy < _fgDrawnH; dy++)
            {
                for (int dx = 0; dx < _fgDrawnW; dx++)
                {
                    int wx = _fgDrawnOriginX + dx;
                    int wy = _fgDrawnTopY - dy;
                    Tilemap.SetTile(new Vector3Int(wx, wy, 0), null);
                }
            }

            _fgDrawn = false;
        }

        /// <summary>
        /// Drops a leading "the " so a faction's display name fits the
        /// portrait panel's eight columns. Display-only — the caller
        /// still holds the real name, and every wider surface prints it
        /// in full.
        /// </summary>
        public static string StripLeadingArticle(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            return name.StartsWith("the ", System.StringComparison.OrdinalIgnoreCase)
                ? name.Substring(4)
                : name;
        }

        private void DrawChar(int gx, int gy, char c, Color color)
        {
            if (Tilemap == null) return;
            int wx = _worldOriginX + gx;
            int wy = _worldTopY - gy;
            var tilePos = new Vector3Int(wx, wy, 0);
            var tile = CP437TilesetGenerator.GetUiTile(c);
            if (tile == null) return;
            Tilemap.SetTile(tilePos, tile);
            Tilemap.SetTileFlags(tilePos, UnityEngine.Tilemaps.TileFlags.None);
            Tilemap.SetColor(tilePos, color);
        }

        private void DrawText(int gx, int gy, string text, Color color)
        {
            if (text == null || Tilemap == null) return;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') continue;
                DrawChar(gx + i, gy, c, color);
            }
        }
    }
}
