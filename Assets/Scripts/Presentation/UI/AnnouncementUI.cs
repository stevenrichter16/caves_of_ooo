using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using UnityEngine;
using UnityEngine.Tilemaps;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Renders a centered modal popup for important game announcements.
    /// Uses the centered popup overlay grid inside the gameplay viewport.
    /// Long announcements are paginated. Enter/Space/click advances or dismisses
    /// the final page; arrows/PageUp/PageDown navigate and Escape dismisses.
    /// </summary>
    public class AnnouncementUI : MonoBehaviour
    {
        public Tilemap Tilemap;
        public Tilemap BgTilemap;
        public Camera PopupCamera;
        internal bool UseLedgerView;
        /// <summary>Explicit current-world binding; portraits never find scene renderers.</summary>
        public ZoneRenderer WorldPresentation;

        private const int POPUP_W = 56;
        private const int MAX_TEXT_WIDTH = POPUP_W - 4; // 2 chars padding each side
        private const int LedgerExamineTextWidth = 72;
        public const int PageLineCapacity = 20;
        private const int PAGE_LINES = PageLineCapacity; // Leave space above the underlying inventory action rows.
        private static readonly Color PopupBgColor = new Color(.035f, .044f, .038f, 1f);
        private static readonly Color Bronze = new Color(.67f, .46f, .23f, 1f);
        private static readonly Color Ivory = new Color(.89f, .87f, .77f, 1f);
        private static readonly Color SeaGreen = new Color(.42f, .69f, .57f, 1f);
        private static readonly Color Amber = new Color(.97f, .72f, .32f, 1f);
        private static readonly Color RuleColor = new Color(.41f, .45f, .29f, 1f);
        private const int BodyTop = 8;
        private const float BodyLineAdvance = 1.25f;
        private const int LedgerWidth = 860;
        private const int LedgerInset = 24;
        private const int LedgerLineHeight = 23;
        private LedgerModalView _ledgerView;
        private Rect _ledgerPrevious, _ledgerNext, _ledgerContinue, _ledgerBack, _ledgerDetails;
        private bool _isPrompt;
        private int _ledgerActionsY;
        private bool _ledgerHasPortrait;
        private readonly List<LedgerLine> _ledgerLines = new List<LedgerLine>();
        private readonly List<string> _titleLines = new List<string>();
        public AnnouncementDocument Document { get; private set; }
        public int CurrentPage => _pageIndex;
        private bool? _controls;
        private bool ControllerFooter => _controls ?? NativeGamepadInput.ShowHints;
        public string FooterText => BuildFooter(ControllerFooter);
        private struct LedgerLine
        {
            public string Text; public Color Color; public string Label; public bool Heading;
            public LedgerLine(string text, Color color, string label = null, bool heading = false)
            { Text = text; Color = color; Label = label; Heading = heading; }
        }

        private bool _isOpen;
        private DocumentReadAudio _documentAudio;
        private ExaminePortraitRenderer _portraitRenderer;
        private FlatPixelPortraitDrawer _flatPortraitDrawer;
        private ExaminePortrait _portrait;
        private ZoneRenderer _portraitPresentation;
        private bool _portraitWasFlat;
        private bool _controllerHints;
        private string _message;
        private readonly List<string> _wrappedLines = new List<string>();
        private int _pageIndex;
        private int _overviewPage;
        private bool HasDetails => Document?.HasDetails == true;
        private bool _showDetails;
        private int TextWidth => UseLedgerView && HasDetails ? LedgerExamineTextWidth : MAX_TEXT_WIDTH;

        private int _worldOriginX;
        private int _worldTopY;
        private int _popupH;
        private bool _bgDrawn;
        private int _bgDrawnW;
        private int _bgDrawnH;
        private int _bgDrawnOriginX;
        private int _bgDrawnTopY;

        // Previously-drawn FG region, tracked so Render() can erase the
        // actual tiles from the last draw (even if position/size changed)
        // before painting the new popup. Without this, chaining Open() for
        // differently-sized messages left top-border / action-bar fragments
        // visible outside the new rectangle — 4 grimoires in a row produced
        // 4 ghost top-bars stacked above the active popup.
        private bool _fgDrawn;
        private int _fgDrawnW;
        private int _fgDrawnH;
        private int _fgDrawnOriginX;
        private int _fgDrawnTopY;

        public bool IsOpen => _isOpen;

        /// <summary>Number of pages in the current message, including its final partial page.</summary>
        public int PageCount => (_wrappedLines.Count + PAGE_LINES - 1) / PAGE_LINES;

        /// <summary>A detached snapshot of the current page's wrapped text, in reading order.</summary>
        public IReadOnlyList<string> VisibleLines => _wrappedLines.GetRange(
            _pageIndex * PAGE_LINES, VisibleLineCount);

        private int VisibleLineCount => System.Math.Min(PAGE_LINES,
            _wrappedLines.Count - _pageIndex * PAGE_LINES);

        /// <summary>Shows a zero-based page while open. Invalid indices leave the message unchanged.</summary>
        public bool GoToPage(int page)
        {
            if (!_isOpen || page < 0 || page >= PageCount) return false;
            bool changed=page!=_pageIndex;
            _pageIndex = page;
            Render();
            if(changed)_documentAudio?.TurnPage();
            return true;
        }

        public void Open(string message)=>Open(message,null,null);
        internal void Open(string message,DocumentReadAudio reading)=>Open(message,reading,null);
        public void OpenDocument(AnnouncementDocument document)
        {
            if (document == null) return;
            Open(document.ToPlainText(), null, document);
        }
        internal void OpenPrompt(string title, string message) => Open(message, null, null, title);

        internal void Open(string message, DocumentReadAudio reading, AnnouncementDocument document, string promptTitle = null, bool? controls = null)
        {
            if (string.IsNullOrEmpty(message)) return;
            _controls = controls;
            _isPrompt = promptTitle != null;
            _documentAudio=reading;
            _message = message;
            Document = document;
            _isOpen = true;
            _showDetails = false;
            _pageIndex = _overviewPage = 0;
            _titleLines.Clear();
            WrapText(controls.HasValue ? message : promptTitle ?? document?.Title ?? "Field notes", 32, _titleLines);
            BuildPages();
            _portrait = default;
            if (Application.isPlaying) RefreshPortrait();
            else _portraitRenderer?.Clear();
            Render();
        }

        private void BuildPages()
        {
            _wrappedLines.Clear(); _ledgerLines.Clear();
            var document = Document;
            if (_controls.HasValue)
            {
                foreach (var page in ControlsReference.Pages(_controls.Value))
                {
                    while (_ledgerLines.Count % PAGE_LINES != 0) AddLines("", Ivory);
                    foreach (var row in page)
                    {
                        if (string.IsNullOrEmpty(row.Key))
                            AddLines(row.What, row.Key == null ? SeaGreen : Ivory, heading: row.Key == null);
                        else if (UseLedgerView || (row.Key.Length <= 13 && row.What.Length <= MAX_TEXT_WIDTH - 15))
                        {
                            _ledgerLines.Add(new LedgerLine(row.What, Ivory, row.Key));
                            _wrappedLines.Add(row.Key + "  " + row.What);
                        }
                        else AddLines(row.Key + " - " + row.What, Ivory);
                    }
                }
            }
            else if (document == null) AddLines(_message, Ivory);
            else
            {
                foreach (var section in document.Sections)
                {
                    if (section.DetailsOnly != _showDetails || string.IsNullOrEmpty(section.Text)) continue;
                    if (_ledgerLines.Count > 0) AddLines("", Ivory);
                    if (!string.IsNullOrEmpty(section.Heading) && section.Heading != "Description")
                    {
                        var heading = new List<string>(); WrapText(section.Heading.ToUpperInvariant(), TextWidth, heading);
                        // Reserve heading + spacer + the first nonempty body line.
                        // Very long authored headings can span pages as ordinary prose.
                        int keep = heading.Count + 2;
                        var body = new List<string>(); WrapText(section.Text, TextWidth, body);
                        for (int i = 0; i < body.Count && string.IsNullOrWhiteSpace(body[i]); i++) keep++;
                        int remaining = PAGE_LINES - _ledgerLines.Count % PAGE_LINES;
                        if (keep <= PAGE_LINES && remaining < keep)
                            for (int i = 0; i < remaining; i++) AddLines("", Ivory);
                        AddLines(section.Heading.ToUpperInvariant(), section.Tone == AnnouncementTone.Warning ? Amber : SeaGreen,
                            heading: true);
                        AddLines("", Ivory);
                    }
                    AddLines(section.Text, section.Tone == AnnouncementTone.Warning ? Amber : Ivory);
                }
                if (!_showDetails)
                {
                    if (document.Facts.Count > 0 && _ledgerLines.Count > 0) AddLines("", Ivory);
                    foreach (var fact in document.Facts)
                    {
                        var values = new List<string>(); WrapText(fact.Value, TextWidth - 15, values);
                        for (int i = 0; i < values.Count; i++)
                        {
                            string label = i == 0 ? fact.Label : "";
                            // Long labels are wrapped as ordinary text, never silently clipped.
                            if (label.Length > 13) { AddLines(label, SeaGreen, heading: true); label = ""; }
                            _ledgerLines.Add(new LedgerLine(values[i], Ivory, label));
                            _wrappedLines.Add((label.Length == 0 ? "" : label + ": ") + values[i]);
                        }
                    }
                    if (_ledgerLines.Count == 0) AddLines(HasDetails ? document.Title : _message, Ivory);
                    if (_titleLines.Count > 2) { AddLines("Full name", SeaGreen, heading: true); AddLines(document.Title, Ivory); }
                }
            }
        }

        private void ToggleDetails()
        {
            if (!HasDetails) return;
            if (!_showDetails) _overviewPage = _pageIndex;
            _showDetails = !_showDetails;
            _pageIndex = _showDetails ? 0 : _overviewPage;
            BuildPages();
            Render();
        }

        // Called only on explicit popup open/refresh, never during repaint.
        private void RefreshPortrait()
        {
            _portrait = default;
            _portraitPresentation = WorldPresentation;
            _portraitWasFlat = WorldPresentation != null && WorldPresentation.FlatPixelModeActive;
            if (!ExaminePortraitRenderer.IsCurrentPresentationSubject(Document, WorldPresentation))
            { _portraitRenderer?.Clear(); return; }
            if (_portraitRenderer == null) _portraitRenderer = new ExaminePortraitRenderer();
            _portrait = _portraitRenderer.GetPortrait(Document, WorldPresentation);
        }

        // State changes require an explicit refresh to choose new art. Losing
        // authority or changing presentation may only hide the old cached image.
        private void ValidatePortrait()
        {
            if (_portrait.Texture == null) return;
            bool flat = WorldPresentation != null && WorldPresentation.FlatPixelModeActive;
            if (_portraitPresentation == WorldPresentation && _portraitWasFlat == flat
                && ExaminePortraitRenderer.IsCurrentPresentationSubject(Document, WorldPresentation)) return;
            _portrait = default;
            _portraitRenderer?.Clear();
        }

        private void AddLines(string text, Color color, bool heading = false)
        {
            var lines = new List<string>(); WrapText(text, TextWidth, lines);
            foreach (var line in lines) { _ledgerLines.Add(new LedgerLine(line, color, heading: heading)); _wrappedLines.Add(line); }
        }

        public void Close()
        {
            if (!_isOpen) return;
            ClearFgRegion();
            ClearBgRegion();
            _ledgerView?.Hide();
            _isOpen = false;
            _isPrompt = false;
            _documentAudio=null;
            Document=null;
            _portrait=default;
            _portraitRenderer?.Clear();
        }

        public void HandleInput()
        {
            if (!_isOpen) return;

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                Back();
                return;
            }
            if (HasDetails && InputHelper.GetKeyDown(KeyCode.Tab))
            {
                ToggleDetails();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.PageUp))
            {
                GoToPage(_pageIndex - 1);
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.PageDown))
            {
                GoToPage(_pageIndex + 1);
                return;
            }
            if (UseLedgerView)
            {
                if (_ledgerView != null && LedgerModalView.ReadPointer(out var pointer)
                    && _ledgerView.TryPoint(pointer, out var point))
                {
                    HandleLedgerPointer(point);
                    return;
                }
            }
            else if (Input.GetMouseButtonDown(0) && CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap,
                Input.mousePosition, out int gx, out int gy))
            {
                HandlePointerCell(gx, gy);
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Return) || InputHelper.GetKeyDown(KeyCode.Space)
                )
            {
                AdvanceOrClose();
                return;
            }
        }

        internal bool TryReadPromptButton(out bool save)
        {
            save = false;
            if (!_isOpen || !_isPrompt) return false;
            if (UseLedgerView)
            {
                if (!LedgerModalView.ReadPointer(out var pointer) || !_ledgerView.TryPoint(pointer, out var point)) return false;
                save = _ledgerContinue.Contains(point);
                return save || _ledgerBack.Contains(point);
            }
            if (!Input.GetMouseButtonDown(0) || !CenteredPopupLayout.ScreenToGrid(PopupCamera, Tilemap,
                Input.mousePosition, out int gx, out int gy) || gy != _worldTopY - (_popupH - 3)) return false;
            int x = gx - _worldOriginX - 2;
            string footer = BuildFooter(_controllerHints);
            if (x < 0 || x >= footer.Length) return false;
            save = x < footer.IndexOf(_controllerHints ? "[B]" : "[Esc]", System.StringComparison.Ordinal);
            return true;
        }

        private void HandleLedgerPointer(Vector2 point)
        {
            if (_ledgerDetails.Contains(point)) ToggleDetails();
            else if (_ledgerBack.Contains(point)) Back();
            else if (_ledgerPrevious.Contains(point)) GoToPage(_pageIndex - 1);
            else if (_ledgerNext.Contains(point)) GoToPage(_pageIndex + 1);
            else if (_ledgerContinue.Contains(point) || point.y < _ledgerActionsY) AdvanceOrClose();
        }

        private void AdvanceOrClose()
        {
            if (!GoToPage(_pageIndex + 1)) Back();
        }

        private void Back()
        {
            if (_showDetails) ToggleDetails();
            else Close();
        }

        private void HandlePointerCell(int gx,int gy)
        {
            if (!_isOpen || gx < _worldOriginX || gx >= _worldOriginX + POPUP_W || gy > _worldTopY || gy <= _worldTopY - _popupH) return;
            if (gy == _worldTopY - (_popupH - 3))
            {
                string footer=BuildFooter(_controllerHints);int x=gx-_worldOriginX-2;
                int back=footer.IndexOf(_controllerHints?"[B]":"[Esc]");
                int confirm=footer.IndexOf(_controllerHints?"[A]":"[Enter]");
                int next=footer.IndexOf(_controllerHints?"[RB]":"[Right]");
                int details=footer.IndexOf(_controllerHints?"[Y]":"[Tab]");
                if(x>=details && details>=0){ToggleDetails();return;}
                if(x>=back && back>=0){Back();return;}
                if(PageCount>1 && x>=0 && x<next){GoToPage(_pageIndex-1);return;}
                if(PageCount>1 && x>=next && x<confirm){GoToPage(_pageIndex+1);return;}
                if(x<confirm)return;
            }
            AdvanceOrClose();
        }

        private void Update()
        {
            if (!_isOpen) return;
            bool hadPortrait = UseLedgerView && _ledgerHasPortrait;
            if (hadPortrait) ValidatePortrait();
            if (_controllerHints != ControllerFooter || (hadPortrait && _portrait.Texture == null)) Render();
        }
        private void OnDestroy()
        {
            _portraitRenderer?.Dispose();_portraitRenderer=null;
            _flatPortraitDrawer?.Dispose();_flatPortraitDrawer=null;
        }
        private void OnDisable(){Close();}
        private void OnGUI()
        {
            if(!_isOpen || UseLedgerView || Event.current.type!=EventType.Repaint)return;
            ValidatePortrait();
            if(_portrait.Texture==null || PopupCamera==null || !PopupCamera.enabled || Tilemap==null)return;
            // Convert the header's tile rectangle through the same overlay camera.
            // The texture is captured only on Open, never in this repaint callback.
            var bottom=PopupCamera.WorldToScreenPoint(Tilemap.CellToWorld(new Vector3Int(_worldOriginX+43,_worldTopY-6,0)));
            var top=PopupCamera.WorldToScreenPoint(Tilemap.CellToWorld(new Vector3Int(_worldOriginX+54,_worldTopY,0)));
            var slot=new Rect(bottom.x,Screen.height-top.y,top.x-bottom.x,top.y-bottom.y);
            var rect=MeasurePortraitRect(slot,_portrait);
            if(rect.width<=0 || rect.height<=0)return;
            var color=GUI.color;int depth=GUI.depth;
            try
            {
                GUI.depth=-20;
                if(UsesFlatPixelPortraitDraw(_portrait,_portraitWasFlat))
                {
                    if(_flatPortraitDrawer==null)_flatPortraitDrawer=new FlatPixelPortraitDrawer();
                    _flatPortraitDrawer.Draw(rect,_portrait);
                }
                else
                {
                    GUI.color=_portrait.Tint;
                    GUI.DrawTextureWithTexCoords(rect,_portrait.Texture,_portrait.Uv,true);
                }
            }
            finally{GUI.color=color;GUI.depth=depth;}
        }

        internal static bool UsesFlatPixelPortraitDraw(ExaminePortrait portrait,bool flatPresentation)
            => flatPresentation && !portrait.IsModel && portrait.Texture!=null;

        /// <summary>
        /// Fits the selected atlas rectangle without stretching. Native sprites
        /// use whole source pixels at integer scale/position when space permits;
        /// tiny slots retain aspect. Existing model captures remain square.
        /// </summary>
        public static Rect MeasurePortraitRect(Rect slot, ExaminePortrait portrait)
        {
            if (portrait.Texture == null || slot.width <= 0 || slot.height <= 0
                || !Finite(slot.x) || !Finite(slot.y) || !Finite(slot.width) || !Finite(slot.height)) return Rect.zero;
            if (portrait.IsModel)
            {
                float side = Mathf.Min(slot.width, slot.height);
                return new Rect(slot.center.x - side * .5f, slot.center.y - side * .5f, side, side);
            }
            float width = portrait.Uv.width * portrait.Texture.width;
            float height = portrait.Uv.height * portrait.Texture.height;
            if (!Finite(width) || !Finite(height) || width < 1 || height < 1) return Rect.zero;
            // Sprite rectangles contain whole source pixels; remove normalized
            // UV roundoff before selecting an integer enlargement.
            width = Mathf.Round(width); height = Mathf.Round(height);
            float left = Mathf.Ceil(slot.xMin), top = Mathf.Ceil(slot.yMin);
            float right = Mathf.Floor(slot.xMax), bottom = Mathf.Floor(slot.yMax);
            float scale = Mathf.Floor(Mathf.Min((right - left) / width, (bottom - top) / height));
            if (scale >= 1)
            {
                width *= scale; height *= scale;
                float x = Mathf.Clamp(Mathf.Round(slot.center.x - width * .5f), left, right - width);
                float y = Mathf.Clamp(Mathf.Round(slot.center.y - height * .5f), top, bottom - height);
                return new Rect(x, y, width, height);
            }
            scale = Mathf.Min(slot.width / width, slot.height / height);
            width *= scale; height *= scale;
            return new Rect(slot.center.x - width * .5f, slot.center.y - height * .5f, width, height);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        // ===== Rendering =====

        private void ComputePopupPosition()
        {
            int bodyRows = Mathf.CeilToInt((System.Math.Max(1, VisibleLineCount) - 1) * BodyLineAdvance) + 1;
            _popupH = BodyTop + bodyRows + 4;
            _worldOriginX = CenteredPopupLayout.GetCenteredOriginX(POPUP_W);
            _worldTopY = CenteredPopupLayout.GetCenteredTopY(_popupH);
        }

        private string BuildFooter(bool controller)
        {
            if (_isPrompt) return controller ? "[A] Save   [B] Cancel" : "[Enter] Save   [Esc] Cancel";
            bool last = _pageIndex + 1 >= PageCount;
            if (HasDetails)
            {
                string pages = PageCount > 1 ? (controller ? "[LB] [RB] " : "[Left] [Right] ") : "";
                string action = last ? (_showDetails ? "overview" : "close") : "next";
                string keys = controller ? "[A] " + action + " [B] [Y] " : "[Enter] " + action + " [Esc] [Tab] ";
                return pages + keys + (_showDetails ? "Overview" : "Details");
            }
            if (controller) return PageCount > 1
                ? "[LB] prev [RB] next [A] " + (last ? "close" : "next") + "  [B] back"
                : "[A] Close   [B] Back";
            return PageCount > 1 ? "[Left] prev [Right] next [Enter] " + (last ? "close" : "next") + "  [Esc] back"
                : "[Enter] Close   [Esc] Back";
        }

        private void Render()
        {
            _controllerHints = ControllerFooter;
            if (UseLedgerView)
            {
                ClearFgRegion();
                ClearBgRegion();
                RenderLedger();
                return;
            }
            _ledgerView?.Hide();
            if (Tilemap == null) return;
            ClearFgRegion(); ClearBgRegion(); ComputePopupPosition();
            DrawBgFill(0, 0, POPUP_W, _popupH);
            for (int y = 1; y < _popupH - 1; y++)
            {
                DrawChar(0, y, CP437TilesetGenerator.BoxVertical, Bronze);
                DrawChar(POPUP_W - 1, y, CP437TilesetGenerator.BoxVertical, Bronze);
            }
            for (int x = 1; x < POPUP_W - 1; x++)
            {
                DrawChar(x, 0, CP437TilesetGenerator.BoxHorizontal, Bronze);
                DrawChar(x, _popupH - 1, CP437TilesetGenerator.BoxHorizontal, Bronze);
            }
            DrawChar(0, 0, CP437TilesetGenerator.BoxTopLeft, Bronze);
            DrawChar(POPUP_W - 1, 0, CP437TilesetGenerator.BoxTopRight, Bronze);
            DrawChar(0, _popupH - 1, CP437TilesetGenerator.BoxBottomLeft, Bronze);
            DrawChar(POPUP_W - 1, _popupH - 1, CP437TilesetGenerator.BoxBottomRight, Bronze);
            DrawText(2, 1, HudHotbarPresentation.Fit(_showDetails ? "DETAILS" : (_controls.HasValue ? "KEYS AND GESTURES" : Document?.Kind ?? "NOTICE"), 40), SeaGreen);
            for (int i = 0; i < System.Math.Min(2,_titleLines.Count); i++)
                DrawText(2, 3 + i*2, i == 1 && _titleLines.Count > 2 ? HudHotbarPresentation.Fit(_titleLines[i] + ">",32) : _titleLines[i], Amber, 2.1f, 1.25f);
            DrawRule(7);
            for (int i = 0; i < VisibleLineCount; i++)
            {
                var line = _ledgerLines[_pageIndex * PAGE_LINES + i];
                // Keep distinct logical cells; translate the entire row for readable leading.
                float offsetY = -i * (BodyLineAdvance - 1f);
                if (line.Label == null) DrawText(2, BodyTop + i, line.Text, line.Color, offsetY: offsetY);
                else
                {
                    DrawText(2, BodyTop + i, line.Label, SeaGreen, offsetY: offsetY);
                    DrawChar(16, BodyTop + i, CP437TilesetGenerator.BoxVertical, RuleColor, offsetY);
                    DrawText(17, BodyTop + i, line.Text, line.Color, offsetY: offsetY);
                }
            }
            DrawRule(_popupH - 4);
            DrawText(2, _popupH - 3, FooterText, Ivory);
            string pages = (_pageIndex + 1) + " / " + PageCount;
            DrawText(POPUP_W - 2 - pages.Length, _popupH - 2, pages, SeaGreen);
            _fgDrawn = true; _fgDrawnW = POPUP_W; _fgDrawnH = _popupH;
            _fgDrawnOriginX = _worldOriginX; _fgDrawnTopY = _worldTopY;
        }

        // The first line of each controls page doubles as its topic. Give it
        // the existing subtitle row and preview the next topic before paging.
        private string ControlTopic(int page)
            => _wrappedLines[page * PAGE_LINES].Replace("Controls  /  ", "");

        private void RenderLedger()
        {
            ValidatePortrait();
            if (_ledgerView == null) _ledgerView = LedgerModalView.Create(transform, "AnnouncementLedger", 110);
            const int innerWidth = LedgerWidth - 2 * LedgerInset;
            bool hasPortrait = _ledgerHasPortrait = _portrait.Texture != null;
            int bodyTop = hasPortrait ? 166 : 112;
            int bodyRows = Mathf.Clamp(_wrappedLines.Count, 3, PAGE_LINES);
            int height = bodyTop + bodyRows * LedgerLineHeight + 103;
            _ledgerActionsY = height - 87;
            _ledgerView.Begin(PopupCamera, LedgerWidth, height);
            string title = _titleLines.Count > 1 ? _titleLines[0] + " " + _titleLines[1] : _titleLines[0];
            if (_titleLines.Count > 2) title += "…";
            _ledgerView.Card(title, BuildFooter(_controllerHints));
            if (_controls.HasValue)
            {
                _ledgerView.Label(new Rect(LedgerInset, 74, innerWidth / 2, 24),
                    ControlTopic(_pageIndex).ToUpperInvariant(), LGreen, 17, bold: true, fit: true);
                if (_pageIndex + 1 < PageCount)
                    _ledgerView.Label(new Rect(LedgerWidth / 2, 74, innerWidth / 2, 24),
                        "Next  ›  " + ControlTopic(_pageIndex + 1), LMuted, 16, TextAnchor.MiddleRight, fit: true);
            }
            else
                _ledgerView.Label(new Rect(LedgerInset, 74, innerWidth - (hasPortrait ? 110 : 0), 24),
                    _showDetails ? "DETAILS" : Document?.Kind ?? "NOTICE", LMuted, 16, bold: true);
            if (hasPortrait)
            {
                var portraitFrame = new Rect(LedgerWidth - LedgerInset - 92, 73, 92, 78);
                _ledgerView.Frame(portraitFrame, LBorder, LPanel);
                _ledgerView.Portrait(MeasurePortraitRect(new Rect(portraitFrame.x + 5, portraitFrame.y + 5,
                    portraitFrame.width - 10, portraitFrame.height - 10), _portrait), _portrait);
            }
            _ledgerView.Box(new Rect(LedgerInset, bodyTop - 8, innerWidth, 1), LBorder);

            int first = _controls.HasValue ? 1 : 0;
            for (int i = first; i < VisibleLineCount; i++)
            {
                var line = _ledgerLines[_pageIndex * PAGE_LINES + i];
                if (_controls.HasValue && line.Heading && i > first) bodyTop += 8;
                int y = bodyTop + (i - first) * LedgerLineHeight;
                Color color = line.Color == Amber ? LGold : line.Heading ? LGreen : LInk;
                int textX = LedgerInset;
                if (line.Label != null)
                {
                    int column = _controls.HasValue ? 226 : 170;
                    _ledgerView.Label(new Rect(LedgerInset, y, column - 16, LedgerLineHeight), line.Label,
                        _controls.HasValue ? LGold : LMuted, 17, bold: true, fit: _controls.HasValue);
                    _ledgerView.Box(new Rect(LedgerInset + column - 12, y + 3, 1, LedgerLineHeight - 6), LBorder);
                    textX += column;
                }
                _ledgerView.Label(new Rect(textX, y, LedgerWidth - LedgerInset - textX, LedgerLineHeight),
                    line.Text, color, line.Heading ? 17 : 20, bold: line.Heading, fit: true);
            }

            _ledgerPrevious = _ledgerNext = Rect.zero;
            if (PageCount > 1)
            {
                _ledgerPrevious = new Rect(LedgerInset, _ledgerActionsY, 132, 31);
                _ledgerNext = new Rect(_ledgerPrevious.xMax + 8, _ledgerActionsY, 132, 31);
                DrawLedgerAction(_ledgerPrevious, "‹  Previous", _pageIndex > 0);
                DrawLedgerAction(_ledgerNext, "Next page  ›", _pageIndex + 1 < PageCount);
                _ledgerView.Label(new Rect(306, _ledgerActionsY, HasDetails ? 84 : 248, 31), $"{_pageIndex + 1} / {PageCount}",
                    LMuted, 16, TextAnchor.MiddleCenter);
            }
            _ledgerDetails = Rect.zero;
            if (HasDetails && !_showDetails)
            {
                _ledgerDetails = new Rect(400, _ledgerActionsY, 126, 31);
                DrawLedgerAction(_ledgerDetails, "Details", true);
            }
            bool last = _pageIndex + 1 == PageCount;
            int backWidth = _showDetails ? 126 : 100;
            _ledgerBack = new Rect(LedgerWidth - LedgerInset - backWidth, _ledgerActionsY, backWidth, 31);
            _ledgerContinue = Rect.zero;
            if (!_showDetails || !last)
            {
                _ledgerContinue = new Rect(_ledgerBack.xMin - 142, _ledgerActionsY, 134, 31);
                DrawLedgerAction(_ledgerContinue, _isPrompt ? "Save" : last ? "Close" : "Continue", true, true);
            }
            DrawLedgerAction(_ledgerBack, _isPrompt ? "Cancel" : _showDetails ? "Overview" : "Back", true, _showDetails && last);
            _ledgerView.End();
        }

        private void DrawLedgerAction(Rect bounds, string text, bool enabled, bool primary = false)
        {
            _ledgerView.Frame(bounds, primary ? LGold : LBorder, enabled ? LSelected : LBackground);
            _ledgerView.Label(bounds, text, enabled ? LInk : LMuted, 16, TextAnchor.MiddleCenter, bold: primary);
        }

        private void DrawRule(int y)
        {
            for (int x = 2; x < POPUP_W - 2; x++) DrawChar(x,y,CP437TilesetGenerator.BoxHorizontal,RuleColor);
        }

        // ===== Word Wrap =====

        private static void WrapText(string text, int maxWidth, List<string> lines)
        {
            if (string.IsNullOrEmpty(text))
            {
                lines.Add("");
                return;
            }

            string[] paragraphs = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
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

                    int breakAt = para.LastIndexOf(' ', pos + maxWidth - 1, maxWidth);
                    if (breakAt <= pos)
                        breakAt = pos + maxWidth;

                    lines.Add(para.Substring(pos, breakAt - pos));
                    pos = breakAt;
                    if (pos < para.Length && para[pos] == ' ')
                        pos++;
                }
            }
        }

        // ===== Drawing Helpers (world-space, same as DialogueUI) =====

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

        /// <summary>
        /// Erase the FG tiles painted by the previous Render() call, using
        /// the origin/size we recorded at that time (not the current ones —
        /// those may already have been reassigned for the NEW popup).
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

        private void DrawChar(int gx, int gy, char c, Color color, float offsetY = 0f)
        {
            if (Tilemap == null) return;
            int wx = _worldOriginX + gx;
            int wy = _worldTopY - gy;
            var tilePos = new Vector3Int(wx, wy, 0);
            var tile = CP437TilesetGenerator.GetUiTile(Cp437.Map(c));
            if (tile == null) return;
            Tilemap.SetTile(tilePos, tile);
            Tilemap.SetTileFlags(tilePos, TileFlags.None);
            Tilemap.SetColor(tilePos, color);
            Tilemap.SetTransformMatrix(tilePos, Matrix4x4.Translate(new Vector3(0, offsetY, 0)));
        }

        private void DrawText(int gx, int gy, string text, Color color, float scale=1.6f, float advance=1f, float offsetY=0f)
        {
            if (text == null || Tilemap == null) return;
            float cellWidth = Mathf.Abs(Tilemap.GetCellCenterLocal(Vector3Int.right).x - Tilemap.GetCellCenterLocal(Vector3Int.zero).x);
            if (advance > 1) scale = Mathf.Min(scale, cellWidth * advance * 2f);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') continue;
                var tilePos = new Vector3Int(_worldOriginX + gx + i, _worldTopY - gy, 0);
                Tilemap.SetTile(tilePos, HudPixelFont.GetTile(c));
                Tilemap.SetTileFlags(tilePos, TileFlags.None);
                Tilemap.SetColor(tilePos, color);
                Tilemap.SetTransformMatrix(tilePos, Matrix4x4.TRS(new Vector3(i*(advance-1)*cellWidth,offsetY,0),Quaternion.identity,new Vector3(scale,scale,1)));
            }
        }
    }
}
