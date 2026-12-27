using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.UI;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class TradeUI
    {
        private const float CanvasWidth = 1280;
        private const float CanvasHeight = 800;
        private const float TradeRowHeight = 25;
        private const int VisibleRows = 18;
        private static readonly Rect TradeReceiptsButton = new Rect(913, 24, 156, 36);
        private static readonly Rect TradeModeButton = new Rect(1082, 24, 174, 36);
        private static readonly Rect TradeConfirmButton = new Rect(674, 500, 252, 42);
        private static readonly Rect TradeCancelButton = new Rect(354, 500, 252, 42);
        private static readonly Rect TradeExamineButton = new Rect(1055, 662, 186, 34);
        private static readonly Rect TradeConfirmExamineButton = new Rect(750, 269, 180, 35);
        private static readonly Rect TradeAmountLess = new Rect(736, 389, 39, 29);
        private static readonly Rect TradeAmountMore = new Rect(782, 389, 39, 29);
        private static readonly Rect TradeAmountAll = new Rect(828, 389, 102, 29);
        private static readonly Rect TradeAmountMax = new Rect(805, 461, 125, 29);
        private static Rect TradeList(int side) => new Rect(24 + side * 625, 173, 607, TradeRowHeight * VisibleRows);
        private readonly List<Image> _tradeImages = new List<Image>();
        private readonly List<Text> _tradeLabels = new List<Text>();
        private RectTransform _tradeView;
        private GameObject _tradeRoot;
        private Font _tradeFont;
        private int _tradeImageCount, _tradeLabelCount;

        private void EnsureTradeView()
        {
            if (_tradeRoot != null) return;
            _tradeRoot = new GameObject("MerchantTrade", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _tradeRoot.transform.SetParent(transform, false);
            var canvas = _tradeRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = _tradeRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CanvasWidth, CanvasHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var background = TradeGraphic<Image>("TradeBackground", _tradeRoot.transform);
            background.color = LBackground;
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
            _tradeView = new GameObject("TradeContent", typeof(RectTransform)).GetComponent<RectTransform>();
            _tradeView.SetParent(_tradeRoot.transform, false);
            _tradeView.anchorMin = _tradeView.anchorMax = new Vector2(.5f, .5f);
            _tradeView.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);
            _tradeFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private void SetTradeViewVisible(bool visible)
        {
            if (_tradeRoot != null) _tradeRoot.SetActive(visible);
        }

        private bool TryTradePoint(Vector2 screen, out Vector2 point)
        {
            point = default;
            if (_tradeView == null || !_tradeRoot.activeInHierarchy
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(_tradeView, screen, null, out var local))
                return false;
            var rect = _tradeView.rect;
            point = new Vector2(local.x - rect.xMin, rect.yMax - local.y);
            return _tradeView.rect.Contains(local);
        }

        private static T TradeGraphic<T>(string name, Transform parent) where T : Graphic
        {
            var result = new GameObject(name, typeof(RectTransform), typeof(T)).GetComponent<T>();
            result.transform.SetParent(parent, false);
            result.raycastTarget = false;
            return result;
        }

        private static void PlaceTradeGraphic(Graphic graphic, Rect bounds)
        {
            graphic.gameObject.SetActive(true);
            graphic.transform.SetAsLastSibling();
            var rect = graphic.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(bounds.x, -bounds.y);
            rect.sizeDelta = bounds.size;
        }

        private void TradeBox(Rect bounds, Color color, Sprite sprite = null)
        {
            if (_tradeImageCount == _tradeImages.Count)
                _tradeImages.Add(TradeGraphic<Image>("Shape", _tradeView));
            var image = _tradeImages[_tradeImageCount++];
            PlaceTradeGraphic(image, bounds);
            image.color = color;
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
        }

        private void TradeFrame(Rect bounds, Color edge, Color fill)
        {
            TradeBox(bounds, edge);
            TradeBox(new Rect(bounds.x + 1, bounds.y + 1, bounds.width - 2, bounds.height - 2), fill);
        }

        private void TradeText(Rect bounds, string value, Color color, int size = 18,
            FontStyle style = FontStyle.Normal, TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (string.IsNullOrEmpty(value)) return;
            if (_tradeLabelCount == _tradeLabels.Count)
            {
                var label = TradeGraphic<Text>("TradeText", _tradeView);
                label.font = _tradeFont;
                label.supportRichText = false;
                _tradeLabels.Add(label);
            }
            var result = _tradeLabels[_tradeLabelCount++];
            PlaceTradeGraphic(result, bounds);
            result.fontStyle = style;
            result.fontSize = size;
            result.alignment = alignment;
            result.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            result.verticalOverflow = VerticalWrapMode.Truncate;
            result.color = color;
            result.text = value;
            if (!wrap && result.preferredWidth > bounds.width)
                result.text = FitTradeText(result, value, bounds.width);
        }

        private static string FitTradeText(Text label, string text, float width)
        {
            int lower = 0, upper = text.Length;
            while (lower < upper)
            {
                int length = (lower + upper + 1) / 2;
                label.text = text.Substring(0, length) + "…";
                if (label.preferredWidth <= width) lower = length;
                else upper = length - 1;
            }
            return text.Substring(0, lower) + "…";
        }

        private void Render()
        {
            using (PerformanceMarkers.Ui.TradeRender.Auto())
            {
                if (!_isOpen) return;
                PerformanceDiagnostics.RecordTradeRender();
                _tradePad = NativeGamepadInput.ShowHints;
                EnsureTradeView();
                SetTradeViewVisible(true);
                _tradeImageCount = _tradeLabelCount = 0;
                RenderTradeHeader();
                RenderTradeList(0, _leftRows, _leftScroll, _leftCursor);
                RenderTradeList(1, _rightRows, _rightScroll, _rightCursor);
                RenderTradeSelection();
                if (_order != null) RenderPartsOrder();
                else if (_confirmActive) RenderTradeConfirmation();
                for (int i = _tradeImageCount; i < _tradeImages.Count; i++) _tradeImages[i].gameObject.SetActive(false);
                for (int i = _tradeLabelCount; i < _tradeLabels.Count; i++) _tradeLabels[i].gameObject.SetActive(false);
            }
        }

        private void RenderTradeHeader()
        {
            string title = _tender == TenderKind.Barter ? "Barter" : _deal != null ? "Deal" : "Trade";
            TradeText(new Rect(24, 15, 214, 52), title, LInk, 42, FontStyle.Bold);
            TradeText(new Rect(218, 23, 680, 44), _trader.GetDisplayName(), LGold, 30);
            TradeButton(TradeReceiptsButton, _tradePad ? "Receipts   [RS]" : "Receipts   [R]", false);
            if (_tender == TenderKind.Drams)
            {
                string mode = _deal == null ? "Deal" : _deal.IsEmpty ? "Shop" : "Discard";
                TradeButton(TradeModeButton, mode + (_tradePad ? "   [LT+Y]" : "   [D]"), false);
            }
            TradeBox(new Rect(24, 68, 1232, 1), LBorder);
            string stock = MerchantStockService.Describe(_trader).TrimStart('*', ' ');
            string benefit = MerchantStockService.ProjectBenefit(_trader);
            if (benefit.Length == 0) benefit = PlaceConsequences.WorkingPriceNote(_trader);
            string terms = _tender == TenderKind.Barter ? "Goods and salt" : "Trade performance " + (int)(_performance * 100) + "%";
            TradeText(new Rect(24, 72, 193, 28), terms, LMuted, 16);
            TradeText(new Rect(226, 69, 1030, 18), stock, LMuted, 15);
            TradeText(new Rect(226, 87, 1030, 18), benefit, LGreen, 15);
        }

        /// <summary>
        /// What the money line over a list says. Buying, it is the counter's purse, which
        /// is what you can spend against. Selling, it was only your own purse — so a
        /// player carrying a twenty-dram lot to a counter holding two learnt the ceiling
        /// by being refused. It now names both, because a counter's purchasing power is
        /// the one number that decides whether a haul is worth the walk.
        /// </summary>
        public static string MoneyLine(bool buying, int traderDrams, int playerDrams)
            => buying ? Drams(traderDrams) : Drams(playerDrams) + " · they hold " + traderDrams;

        private static string Drams(long value) => value == 1 ? "1 dram" : value + " drams";

        private void RenderTradeList(int side, List<TradeRow> rows, int scroll, int cursor)
        {
            bool buying = side == 0;
            bool active = side == _panel;
            Rect list = TradeList(side);
            float x = list.x;
            TradeFrame(new Rect(x, 106, list.width, list.yMax - 106 + 4), active ? LGold : LBorder, LPanel);
            string title = _deal == null ? (buying ? "Buy from merchant" : "Sell from your pack")
                : (buying ? "Merchant’s goods" : "Your pack");
            TradeText(new Rect(x + 13, 111, 310, 29), title, active ? LGold : LInk, 21, FontStyle.Bold);
            if (_tender == TenderKind.Drams)
                TradeText(new Rect(x + 324, 111, 269, 29),
                    MoneyLine(buying, TradeSystem.GetDrams(_trader), TradeSystem.GetDrams(PlayerEntity)),
                    LInk, 19, FontStyle.Normal, TextAnchor.MiddleRight);
            TradeBox(new Rect(x + 12, 143, list.width - 24, 1), LBorder);
            TradeText(new Rect(x + 14, 146, 280, 24), "Item", LMuted, 15);
            TradeText(new Rect(x + 411, 146, 82, 24), _deal != null ? "In offer" : "Qty", LMuted, 15,
                FontStyle.Normal, TextAnchor.MiddleRight);
            string tender = _tender == TenderKind.Drams ? "Drams" : "Value";
            TradeText(new Rect(x + 493, 146, 99, 24), tender, LMuted, 15,
                FontStyle.Normal, TextAnchor.MiddleRight);
            if (rows.Count == 0)
            {
                TradeText(new Rect(x + 13, list.y, 560, 36), buying ? "Nothing for sale." : "Nothing to sell.", LMuted);
                return;
            }

            // The rightmost values have independent columns, including on a long item name.
            for (int i = scroll; i < rows.Count && i < scroll + VisibleRows; i++)
                RenderTradeRow(rows[i], buying, active && i == cursor, x, list.y + (i - scroll) * TradeRowHeight, i);
            if (scroll > 0 || scroll + VisibleRows < rows.Count)
                TradeText(new Rect(x + 14, 626, 580, 17),
                    $"{scroll + 1}–{Mathf.Min(rows.Count, scroll + VisibleRows)} of {rows.Count}   ·   Scroll or PgUp / PgDn", LMuted, 14);
        }

        private const int PartsStart = 256, PartsEnd = 400, MinusStart = 402, MinusEnd = 438;

        private void RenderTradeRow(TradeRow row, bool buying, bool selected, float x, float y, int index)
        {
            if (selected)
            {
                TradeBox(new Rect(x + 3, y, 601, TradeRowHeight), LSelected);
                TradeBox(new Rect(x + 3, y + 2, 3, TradeRowHeight - 4), LGold);
            }
            else if ((index & 1) == 0) TradeBox(new Rect(x + 3, y, 601, TradeRowHeight), LBackground);

            var icon = InventoryItemIcons.For(row.Item);
            if (icon != null) TradeBox(new Rect(x + 14, y + 3, 18, 18), Color.white, icon);
            float nameX = x + (icon != null ? 41 : 14);
            bool parts = CanStartOrder(row.Item);
            float nameRight = x + (parts ? PartsStart - 5 : row.Special ? 308 : 401);
            TradeText(new Rect(nameX, y, nameRight - nameX, TradeRowHeight), row.Name, LInk, 18,
                selected ? FontStyle.Bold : FontStyle.Normal);
            if (parts)
                TradeButton(new Rect(x + PartsStart, y, PartsEnd - PartsStart, TradeRowHeight), "Order parts", false);
            else if (row.Special)
                TradeText(new Rect(x + 312, y, 100, TradeRowHeight), "Special stock", LGold, 14);
            int units = row.Units;
            int marked = _deal == null ? 0 : MarkedCount(row, buying);
            string count = _deal == null ? "×" + units : marked + " / " + units;
            if (marked > 0)
                TradeButton(new Rect(x + MinusStart, y, MinusEnd - MinusStart, TradeRowHeight), "−", false);
            TradeText(new Rect(x + (marked > 0 ? MinusEnd : 407), y, marked > 0 ? 66 : 86, TradeRowHeight), count, marked > 0 ? LGreen : LMuted,
                16, FontStyle.Normal, TextAnchor.MiddleRight);
            bool loan = RentalSystem.IsRented(row.Item);
            string value = loan ? "On loan" : RowPrice(row, buying, marked).ToString();
            // A shelf of identical fixtures quotes one piece. An ordinary stack quotes the
            // entire stack, which need not cost its first unit's price times its size.
            if (!loan && units > 1)
                value += _deal == null ? (row.Lot != null ? " each" : " total")
                    : marked == 0 ? " for 1" : " total";
            // Reserve enough room for all digits even at the purse limit.
            int size = Mathf.Min(17, 170 / value.Length);
            TradeText(new Rect(x + 496, y, 96, TradeRowHeight), value, LInk, size, FontStyle.Normal, TextAnchor.MiddleRight);
        }

        private void RenderTradeSelection()
        {
            var row = SelectedRow();
            string loan = InventoryDecisionDetails.TradeLoanTerms(row.Item);
            TradeFrame(new Rect(24, 648, 1232, 85), LBorder, LPanel);
            if (loan != null)
                TradeText(new Rect(38, 683, 805, 23), $"{row.TotalWeight} lb   ·   {loan}", LGold, 17);
            else if (row.Item != null)
            {
                bool buying = _panel == 0;
                int units = row.Units;
                int marked = _deal == null ? 0 : MarkedCount(row, buying);
                bool choose = _deal == null && units > 1 && row.CanDivide;
                string quantity = _deal != null ? marked + " / " + units + " in offer"
                    : units == 1 ? "1 item" : choose ? $"{units} available" : units + " items · whole stack only";
                int value = RowPrice(row, buying, marked);
                string quote = _tender == TenderKind.Drams ? Drams(value) : value + " value";
                if (choose)
                {
                    quote += row.Lot != null ? " each" : $" for all {units}";
                    quote += NativeGamepadInput.ShowHints ? " · A to choose quantity" : " · Enter to choose quantity";
                }
                if (_deal != null) quote += marked == 0 ? " for one" : " for the marked goods";
                string load = marked > 0 ? $"{InventoryDecisionDetails.TradeWeight(row.Item, marked)} lb marked"
                    : (_deal != null || row.Lot != null) && units > 1 ? $"{InventoryDecisionDetails.TradeWeight(row.Item, 1)} lb each"
                    : $"{row.TotalWeight} lb total";
                TradeText(new Rect(38, 683, 805, 23), $"{quantity}   ·   {load}   ·   {quote}", LMuted, 17);
                if (_deal == null)
                {
                    string previous = MarketReceipts.LastPrice(PlayerEntity, row.Name, buying);
                    if (previous != null)
                        TradeText(new Rect(38, 707, 1180, 23), "Last trade   " + previous, LGold, 17);
                }
            }
            if (row.Item != null)
            {
                string title = row.Name;
                if (_panel == 0 && row.Special && MerchantStockService.WorkshopNote(_trader, row.Item) is string note)
                    title += "   ·   " + note;
                else if (loan == null && InventoryDecisionDetails.SaltPriceNote(_trader, row.Item) is string local)
                    title += "   ·   " + local;
                TradeText(new Rect(38, 653, 805, 29), title, LInk, 21, FontStyle.Bold);
                if (CanOrderParts) TradeButton(OrderPartsButton, _tradePad ? "Order parts   [X]" : "Order parts   [P]", true);
                else if (_deal != null && !_deal.IsEmpty) TradeButton(OrderPartsButton, _tradePad ? "Offer   [X]" : "Offer   [O]", false);
                TradeButton(TradeExamineButton, _tradePad ? "Examine   [LT+RT]" : "Examine   [F1]", false);
            }
            if (_deal != null)
            {
                string balance = DealSummary(out var color);
                Color tone = color == QudColorParser.BrightRed ? LRed : color == QudColorParser.BrightGreen ? LGreen : LGold;
                TradeText(new Rect(38, 707, 680, 23), balance, tone, 17, FontStyle.Bold);
                string load = _deal.PackPreview(out var loadStatus);
                TradeText(new Rect(725, 707, 515, 23), load, loadStatus == BarterDeal.LoadStatus.Fits ? LMuted : LRed, 17, alignment: TextAnchor.MiddleRight);
            }
            TradeText(new Rect(24, 735, 1232, 26), _statusMessage, LRed, 18, FontStyle.Bold);
            string controls = _deal != null
                ? (loan == null ? "[Enter / →] Add one     [←] Remove one     [A] All     " : "")
                    + "[S] Balance with salt     " + (!_deal.IsEmpty ? "[O / X] Offer     " : "") + "[Tab] Switch side     [Esc] Close"
                : (loan != null ? "" : _panel == 0 ? "[Enter] Buy     " : "[Enter] Sell     ")
                    + "[Tab] Switch side     [D] Compose deal     [Esc] Close";
            if (_tradePad)
            {
                const string sides = "[Y] Switch side     [B] Close";
                if (_deal != null)
                    controls = (loan == null ? "[A] Add one     [←] Remove one     [LT+A] All     " : "")
                        + "[LT+X] Balance with salt     " + (!_deal.IsEmpty ? "[X] Offer     " : "") + sides;
                else
                    controls = (loan != null ? "" : _panel == 0 ? "[A] Buy     " : "[A] Sell     ")
                        + "[LT+Y] Compose deal     " + sides;
            }
            TradeText(new Rect(24, 766, 1232, 28), controls, LMuted, 17);
        }

        private const int ReceiptSize = 6;
        private int _receiptPages = 1;
        private Rect _previousReceipt, _nextReceipt;

        private static int ReceiptRows(int count) => (Mathf.Min(ReceiptSize, count) + 1) / 2;

        private void RenderDealGoods(string side, IReadOnlyList<BarterDeal.Line> lines, float y)
        {
            int start = _receiptPage * ReceiptSize;
            if (start >= lines.Count) return;
            TradeText(new Rect(275, y, 96, 32), side, LMuted, 17, FontStyle.Bold);
            float width = lines.Count - start == 1 ? 637 : 318;
            for (int i = 0; i < ReceiptSize && start + i < lines.Count; i++)
            {
                var line = lines[start + i];
                string name = line.Item.BlueprintName == "TimberWallPanel" ? BarterDeal.PanelName(line.Item)
                    : StorageLabels.ChoiceName(line.Item, includeStackCount: false);
                TradeText(new Rect(372 + i % 2 * width, y + i / 2 * 31, width - 8, 32), $"{line.Count} × {name}", LInk, 17);
            }
        }

        private void RenderTradeConfirmation()
        {
            TradeBox(new Rect(0, 0, CanvasWidth, CanvasHeight), new Color(0, 0, 0, .78f));
            var received = _confirmDeal ? _deal.Summary(true) : null;
            var given = _confirmDeal ? _deal.Summary(false) : null;
            int getRows = ReceiptRows(received?.Count ?? 0);
            int giveRows = ReceiptRows(given?.Count ?? 0);
            float rise = Mathf.Max(0, getRows + giveRows - 2) * 31;
            float edge = _confirmDeal ? 250 : 326;
            TradeFrame(new Rect(edge, 252 - rise, CanvasWidth - 2 * edge, 309 + rise), LGold, LPanel);
            bool buying = _confirmPanel == 0;
            var loadStatus = BarterDeal.LoadStatus.Fits;
            string load = _confirmDeal ? _deal.PackPreview(out loadStatus) : "";
            _editOfferOnly = loadStatus == BarterDeal.LoadStatus.Blocked;
            string title = _editOfferOnly ? "This load won't fit" : _confirmDeal ? "Offer this deal" : buying ? "Buy item" : "Sell item";
            TradeText(new Rect(edge + 24, 270 - rise, 580, 40), title, LGold, 31, FontStyle.Bold);
            TradeBox(new Rect(edge + 24, 317 - rise, CanvasWidth - 2 * edge - 48, 1), LBorder);
            bool funded = true;
            if (_confirmDeal)
            {
                _receiptPages = Mathf.Max(1, (Mathf.Max(received.Count, given.Count) + ReceiptSize - 1) / ReceiptSize);
                if (_receiptPages > 1)
                {
                    _previousReceipt = new Rect(666, 270 - rise, 122, 38);
                    _nextReceipt = new Rect(882, 270 - rise, 122, 38);
                    TradeButton(_previousReceipt, _tradePad ? "Prev [RS ↑]" : "Prev [PgUp]", false);
                    TradeText(new Rect(788, 270 - rise, 94, 38), $"{_receiptPage + 1} / {_receiptPages}", LInk, 18, alignment: TextAnchor.MiddleCenter);
                    TradeButton(_nextReceipt, _tradePad ? "Next [RS ↓]" : "Next [PgDn]", false);
                }
                RenderDealGoods("You get", received, 326 - rise);
                int onPage = Mathf.Max(0, received.Count - _receiptPage * ReceiptSize);
                RenderDealGoods("You give", given, 326 - rise + ReceiptRows(onPage) * 31 + (onPage > 0 ? 4 : 0));
                TradeText(new Rect(275, 399, 730, 48), DealSummary(out _), LGold, 20, FontStyle.Bold, wrap: true);
                TradeText(new Rect(275, 451, 730, 35), load, loadStatus == BarterDeal.LoadStatus.Fits ? LMuted : LRed, 19, FontStyle.Bold);
            }
            else
            {
                TradeButton(TradeConfirmExamineButton, _tradePad ? "Examine   [LT+RT]" : "Examine   [F1]", false);
                TradeText(new Rect(350, 325, 580, 58), _confirmRow.Name, LInk, 23, FontStyle.Bold, wrap: true);
                string verb = buying ? "Buy" : "Sell";
                string price = CanChooseTradeAmount ? $"{verb} {_confirmCount} / {_confirmStockCount} · {Drams(_confirmRow.Price)}"
                    : (_confirmCount > 1 ? "Whole stack · " + _confirmCount + " items · " : "") + Drams(_confirmRow.Price);
                TradeText(new Rect(350, 388, CanChooseTradeAmount ? 375 : 580, 31), price, LGold, 23, FontStyle.Bold);
                if (CanChooseTradeAmount)
                {
                    TradeButton(TradeAmountLess, "← −", false);
                    TradeButton(TradeAmountMore, "+ →", false);
                    TradeButton(TradeAmountAll, _tradePad ? "All [LT+A]" : "All [A]", false);
                }
                long after = (long)TradeSystem.GetDrams(PlayerEntity) + (buying ? -_confirmRow.Price : _confirmRow.Price);
                long tradedWeight = InventoryDecisionDetails.TradeWeight(_confirmRow.Item, _confirmCount);
                long weight = (PlayerEntity.GetPart<InventoryPart>()?.GetCarriedWeight() ?? 0L)
                    + (buying ? 1L : -1L) * tradedWeight;
                var limit = CashLimit();
                string blocked = PieceLoadBlocker();
                _pieceLoadBlocked = blocked != null;
                funded = !_pieceLoadBlocked && _confirmRow.Price <= limit.Budget;
                string summary = _pieceLoadBlocked ? blocked : funded
                    ? $"After trade   ·   {Drams(after)}   ·   {weight} lb carried"
                    : limit.ReceiverLimited ? $"This payment exceeds purse space by {Drams(_confirmRow.Price - limit.Budget)}."
                    : $"Short by {Drams(_confirmRow.Price - limit.Budget)}.";
                TradeText(new Rect(350, 421, 580, 38), summary, funded ? LMuted : LRed, 18, wrap: true);
                if (limit.Units < _confirmStockCount)
                {
                    TradeText(new Rect(350, 459, 450, 34), InventoryDecisionDetails.CashLimitText(buying, _confirmStockCount, limit),
                        LInk, 18, wrap: true);
                    if (limit.Units > 0) TradeButton(TradeAmountMax,
                        _tradePad ? $"Max {limit.Units} [X]" : $"Max {limit.Units} [M]", false);
                }
            }
            if (_editOfferOnly)
            {
                TradeButton(TradeConfirmButton, _tradePad ? "Edit offer   [A / B]" : "Edit offer   [Enter / Esc]", true);
                return;
            }
            TradeButton(TradeCancelButton, _tradePad
                ? (_confirmChoice == 1 ? "No, cancel   [A / B]" : "No, cancel   [B]")
                : "No, cancel   [N / Esc]", _confirmChoice == 1);
            if (funded) TradeButton(TradeConfirmButton, _tradePad
                ? (_confirmChoice == 0 ? "Yes, confirm   [A]" : "Yes, confirm")
                : "Yes, confirm   [Y]", _confirmChoice == 0);
            else TradeText(TradeConfirmButton, _pieceLoadBlocked ? "Load too heavy" : "Payment unavailable", LMuted, 17, alignment: TextAnchor.MiddleCenter);
        }

        private void TradeButton(Rect bounds, string caption, bool selected)
        {
            TradeFrame(bounds, selected ? LGold : LBorder, selected ? LSelected : LPanel);
            TradeText(bounds, caption, selected ? LGold : LInk, 17, FontStyle.Bold, TextAnchor.MiddleCenter);
        }
    }
}
