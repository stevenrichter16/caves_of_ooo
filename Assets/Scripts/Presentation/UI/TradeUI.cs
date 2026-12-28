using System.Collections.Generic;
using UnityEngine.InputSystem;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Rendering
{
    /// <summary>Merchant exchange controller for whole-stack shops and counted offers.</summary>
    public partial class TradeUI : MonoBehaviour
    {
        public Tilemap Tilemap;
        public Entity PlayerEntity;
        public Zone CurrentZone;

        private bool _isOpen;
        private bool _examineRequested;
        internal System.Action OpenReceipts;
        public bool IsOpen => _isOpen;

        public string SelectedDecisionDetails()
        {
            if (!_isOpen || _order != null || _confirmActive && _confirmDeal) return null;
            var row = _confirmActive ? _confirmRow : SelectedRow();
            if (row.Item == null) return null;
            bool buying = (_confirmActive ? _confirmPanel : _panel) == 0;
            int? count = _deal == null ? null : MarkedCount(row, buying);
            if (row.Lot != null)
                return InventoryDecisionDetails.Pieces(PlayerEntity, _trader, row.Lot, count,
                    _confirmActive ? _confirmCount : 1);
            return InventoryDecisionDetails.Trade(PlayerEntity, _trader, row.Item, buying, count,
                selectedCount: _confirmActive ? _confirmCount : null, deal: _deal);
        }

        internal bool ConsumeExamineRequest()
        {
            bool requested = _examineRequested;
            _examineRequested = false;
            return requested;
        }

        public void HideForDecisionReader()
        {
            SetTradeViewVisible(false);
            if (Tilemap != null) Tilemap.ClearAllTiles();
        }

        public void RestoreAfterDecisionReader()
        {
            if (!_isOpen) return;
            Rebuild();
            Render();
        }

        private Entity _trader;
        private double _performance;

        // EC6c: the deal being composed (null in the per-item shop) and what the trader accepts.
        private BarterDeal _deal;
        private bool _editOfferOnly, _pieceLoadBlocked, _tradePad;
        private TenderKind _tender;
        private bool _confirmDeal;
        public bool IsDealMode => _isOpen && _deal != null;
        public BarterDeal Deal => _deal;
        private string _statusMessage;
        public string StatusMessage => _statusMessage;
        private static readonly KeyCode[] DealKeys =
        {
            KeyCode.Return, KeyCode.RightArrow, KeyCode.L, KeyCode.LeftArrow, KeyCode.H,
            KeyCode.A, KeyCode.S, KeyCode.O, KeyCode.D
        };

        // 0 = left (buy from trader), 1 = right (sell to trader)
        private int _panel;
        private int _leftCursor, _leftScroll;
        private int _rightCursor, _rightScroll;

        private List<TradeRow> _leftRows = new List<TradeRow>();
        private List<TradeRow> _rightRows = new List<TradeRow>();

        // Confirmation popup state
        private bool _confirmActive;
        private int _confirmPanel;   // which panel the pending trade is on
        private TradeRow _confirmRow; // exact item and displayed quote
        private int _confirmCount;
        private int _confirmStockCount, _quantityTyped;
        private int _confirmChoice;  // 0 = Yes, 1 = No
        private bool CanChooseTradeAmount => _confirmActive && !_confirmDeal
            && _confirmStockCount > 1 && _confirmRow.CanDivide;

        private struct TradeRow
        {
            public Entity Item;
            public string Name;
            public int Price;
            public int Weight;
            public bool Special;
            public BarterDeal.PieceLot Stock;
            public BarterDeal.PieceLot Lot => Item?.BlueprintName == "TimberWallPanel" ? Stock : null;
            public int Units => Lot?.Count ?? BarterDeal.Units(Item);
            public bool CanDivide => Lot != null || Item?.GetPart<StackerPart>()?.CanSplit() == true;
            public int TotalWeight => Lot == null ? Weight : Weight * Units;
        }

        private System.IDisposable _stockView;
        private BarterDeal.Review _review;
        private int _receiptPage;

        public void Open(Entity trader)
        {
            if (PlayerEntity == null || trader == null) return;
            MerchantStockService.ForgetOffer(_deal);
            _order = null;
            _review = null;
            _stockView?.Dispose();
            PlaceConsequences.OpenCounter(PlayerEntity, trader, CurrentZone);
            MerchantStockService.Reconcile(trader, trader.SpatialZone, TurnManager.Active?.TickCount ?? 0);
            _stockView = MerchantStockService.BeginView(trader);
            _trader = trader;
            _isOpen = true;
            _examineRequested = false;
            _panel = 0;
            _statusMessage = null;
            _confirmActive = _confirmDeal = false;
            _confirmRow = default;
            _lastPointer = new Vector2(float.NaN, float.NaN);
            ClearWorldTiles();
            _tender = Tender.For(trader);
            _deal = _tender == TenderKind.Barter ? new BarterDeal(PlayerEntity, trader) : null;
            _leftCursor = _leftScroll = 0;
            _rightCursor = _rightScroll = 0;
            Rebuild();
            if (RoadTravelerPart.SinglePurchase(trader) && _rightRows.Count > 0) _panel = 1;
            Render();
        }

        public void Close()
        {
            MerchantStockService.ForgetOffer(_deal);
            _deal = null;
            _order = null;
            _review = null;
            _stockView?.Dispose(); _stockView = null;
            _isOpen = false;
            _examineRequested = false;
            SetTradeViewVisible(false);
            _confirmRow = default;
            ClearWorldTiles();
        }

        private void ClearWorldTiles()
        {
            if (Tilemap == null) return;
            Tilemap.ClearAllTiles();
            PerformanceDiagnostics.RecordTilemapClear();
        }

        private void OnDisable() { Close(); }

        // ===== Data =====

        private void Rebuild()
        {
            _leftRows.Clear();
            _rightRows.Clear();
            _performance = TradeSystem.GetTradePerformance(PlayerEntity);

            bool changed = BuildRows(_leftRows, TradeSystem.GetTraderStock(_trader), buying: true);
            if (PlayerEntity.GetPart<InventoryPart>() is {} pack)
                changed |= BuildRows(_rightRows, pack.Objects, buying: false);
            if (changed)
            {
                _confirmActive = _confirmDeal = false;
                _statusMessage = "The panels or fittings changed. Check the remaining offer before paying.";
            }
            else if (_confirmActive && !_confirmDeal && RefuseLoan(_confirmRow.Item))
            {
                _confirmActive = false;
                _confirmRow = default;
            }

            ClampCursor(ref _leftCursor, ref _leftScroll, _leftRows.Count);
            ClampCursor(ref _rightCursor, ref _rightScroll, _rightRows.Count);
        }

        private bool BuildRows(List<TradeRow> rows, IReadOnlyList<Entity> stock, bool buying)
        {
            var lots = new Dictionary<string, BarterDeal.PieceLot>();
            var pieces = new List<BarterDeal.PieceLot>();
            for (int i = 0; i < stock.Count; i++)
            {
                var item = stock[i];
                if (!buying && (item.GetPart<CommercePart>() == null
                    || !TradeSystem.AllowsTraderItem(_trader, item, fromTrader: false))) continue;
                // Keep loans inspectable without pricing them or firing CanBeTraded while browsing.
                if (RentalSystem.IsRented(item))
                {
                    rows.Add(BuildRow(item, 0));
                    continue;
                }
                int price = buying ? TradeSystem.GetBuyPrice(item, _performance, _trader)
                    : TradeSystem.GetSellPrice(item, _performance, _trader);
                string key = buying ? MerchantStockService.OrderPieceKey(_trader, item)
                    : MerchantStockService.PanelKey(PlayerEntity, item);
                // A limited local premium has to be priced in offer order.
                bool pinned = key != null && price > 0 && (buying || !RoadTravelerPart.SinglePurchase(_trader) && PlaceDemandPart.PremiumUnits(_trader, item, 1) == 0);
                bool group = pinned && item.BlueprintName == "TimberWallPanel";
                if (group && lots.TryGetValue(key, out var lot)) { lot.Add(item); continue; }
                var row = BuildRow(item, price, buying && MerchantStockService.IsSpecial(_trader, item));
                if (pinned)
                {
                    row.Stock = new BarterDeal.PieceLot(key, price, buying);
                    row.Stock.Add(item);
                    pieces.Add(row.Stock);
                    if (group) lots.Add(key, row.Stock);
                }
                rows.Add(row);
            }
            return _deal?.DropChangedLots(pieces, buying) == true;
        }

        private static TradeRow BuildRow(Entity item, int price, bool special = false)
        {
            return new TradeRow
            {
                Item = item,
                Name = item.BlueprintName == "TimberWallPanel" ? BarterDeal.PanelName(item)
                    : item.GetDisplayName(includeStackCount: false)
                        + (item.GetPart<ShelterPlanPart>()?.HasSketch == true ? " (sketched)" : ""),
                Price = price,
                Weight = InventoryPart.GetItemWeight(item),
                Special = special
            };
        }

        private TradeRow SelectedRow()
        {
            var rows = _panel == 0 ? _leftRows : _rightRows;
            int cursor = _panel == 0 ? _leftCursor : _rightCursor;
            return cursor >= 0 && cursor < rows.Count ? rows[cursor] : default;
        }

        private int MarkedCount(TradeRow row, bool buying)
            => row.Lot != null ? _deal.Marked(row.Lot) : buying ? _deal.Taking(row.Item) : _deal.Giving(row.Item);

        private int RowPrice(TradeRow row, bool buying, int marked)
            => _deal == null ? row.Price : row.Lot?.Price(Mathf.Max(1, marked))
                ?? _deal.QuoteLine(row.Item, buying, Mathf.Max(1, marked));

        private (int Budget, int Units, bool ReceiverLimited) CashLimit()
            => _confirmRow.Lot?.CashLimit(PlayerEntity, _trader)
                ?? TradeSystem.GetCashLimit(PlayerEntity, _trader, _confirmRow.Item, _confirmPanel == 0);

        private void ClampCursor(ref int cursor, ref int scroll, int count)
        {
            if (count == 0) { cursor = 0; scroll = 0; return; }
            if (cursor >= count) cursor = count - 1;
            if (cursor < 0) cursor = 0;
            if (cursor < scroll) scroll = cursor;
            if (cursor >= scroll + VisibleRows) scroll = cursor - VisibleRows + 1;
        }

        // ===== Input =====

        public void HandleInput()
        {
            if (!_isOpen) return;
            if (_tradePad != NativeGamepadInput.ShowHints) Render();

            if (_order != null)
            {
                if (InputHelper.GetKeyDown(KeyCode.Escape)) DealKey(KeyCode.Escape);
                else if (InputHelper.GetKeyDown(KeyCode.LeftArrow)) DealKey(KeyCode.LeftArrow);
                else if (InputHelper.GetKeyDown(KeyCode.RightArrow)) DealKey(KeyCode.RightArrow);
                else if (InputHelper.GetKeyDown(KeyCode.Return)) DealKey(KeyCode.Return);
                else if (InputHelper.GetKeyDown(KeyCode.Tab)) DealKey(KeyCode.Tab);
                else HandleTradePointer();
                return;
            }
            if (_confirmActive)
            {
                HandleConfirmInput();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }

            // Both the physical X key and the west face button open a preview.
            // Neither accepts a trade.
            bool preview = NativeGamepadInput.GetKeyDown(KeyCode.I) || InputHelper.GetKeyboardKeyDown(KeyCode.X);
            if (CanOrderParts && (InputHelper.GetKeyDown(KeyCode.P) || preview))
            {
                DealKey(KeyCode.P);
                return;
            }
            if (preview && _deal != null && !_deal.IsEmpty)
            {
                DealKey(KeyCode.O);
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.R))
            {
                OpenReceipts?.Invoke();
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Tab))
            {
                _panel = 1 - _panel;
                Render();
                return;
            }

            int move = 0;
            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K)) move = -1;
            else if (InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J)) move = 1;
            else if (InputHelper.GetKeyDown(KeyCode.PageUp)) move = -VisibleRows;
            else if (InputHelper.GetKeyDown(KeyCode.PageDown)) move = VisibleRows;
            if (move != 0)
            {
                MoveCursor(move);
                Render();
                return;
            }

            if (_deal != null)
            {
                foreach (var key in DealKeys)
                    if (InputHelper.GetKeyDown(key)) { DealKey(key); return; }
            }
            else
            {
                if (InputHelper.GetKeyDown(KeyCode.D)) { DealKey(KeyCode.D); return; }
                if (InputHelper.GetKeyDown(KeyCode.Return)) { ShowConfirmation(); return; }
            }
            HandleTradePointer();
        }

        /// <summary>EC6c: one deal-mode key (the input seam; public so tests can drive the screen without a
        /// keyboard). Enter/→/L add one unit of the selected row, ←/H remove one, A toggles the whole stack,
        /// S balances with salt, O offers the deal, D toggles deal mode at a dram trader. Returns whether the key
        /// meant anything here.</summary>
        public bool DealKey(KeyCode key)
        {
            if (!_isOpen) return false;
            if (_confirmActive)
            {
                if (!_confirmDeal || (key != KeyCode.PageUp && key != KeyCode.PageDown)) return false;
                _receiptPage = Mathf.Clamp(_receiptPage + (key == KeyCode.PageDown ? 1 : -1), 0, _receiptPages - 1);
                Render();
                return true;
            }
            if (_order != null) return OrderKey(key);
            if (key == KeyCode.P) return PreviewParts();
            if (key == KeyCode.D)
            {
                if (_tender != TenderKind.Drams) return false;
                MerchantStockService.ForgetOffer(_deal);
                _deal = _deal == null ? new BarterDeal(PlayerEntity, _trader) : null;
                _statusMessage = null; Render(); return true;
            }
            if (_deal == null) return false;
            _statusMessage = null;
            switch (key)
            {
                case KeyCode.Return: case KeyCode.RightArrow: case KeyCode.L: AdjustSelected(+1, false); break;
                case KeyCode.LeftArrow: case KeyCode.H: AdjustSelected(-1, false); break;
                case KeyCode.A: AdjustSelected(0, true); break;
                case KeyCode.S:
                    int moved = _deal.BalanceWithSalt();
                    if (_deal.Balance < 0 && (_tender == TenderKind.Barter || moved == 0))
                    {
                        _statusMessage = "You have no salt available to add.";
                        foreach (var line in _deal.Gives)
                        {
                            if (!line.Item.HasTag(RegionalValue.SaltTag)) continue;
                            _statusMessage = "Your available salt is already marked.";
                            break;
                        }
                    }
                    break;
                case KeyCode.O:
                    string refusal = _deal.Refusal();
                    if (refusal != null) _statusMessage = Barter.Explain(refusal);
                    else
                    {
                        _review = new BarterDeal.Review(_deal);
                        _receiptPage = _confirmChoice = 0;
                        _confirmActive = _confirmDeal = true;
                    }
                    break;
                default: return false;
            }
            Render();
            return true;
        }

        private void AdjustSelected(int delta, bool toggleAll)
        {
            var rows = _panel == 0 ? _leftRows : _rightRows;
            int cursor = _panel == 0 ? _leftCursor : _rightCursor;
            if (rows.Count == 0 || cursor < 0 || cursor >= rows.Count) return;
            var row = rows[cursor];
            var item = row.Item;
            int now = MarkedCount(row, _panel == 0);
            int units = row.Units;
            int next = toggleAll ? (now < units ? units : 0) : now + delta;
            if (next > now && RefuseLoan(item)) return;
            bool changed = row.Stock != null ? _deal.SetPieces(row.Stock, next)
                : _panel == 0 ? _deal.SetTake(item, next) : _deal.SetGive(item, next);
            if (!changed && next > now) _statusMessage = $"You can't trade {item.GetDisplayName()}.";
        }

        private void MoveCursor(int delta)
        {
            _statusMessage = null;
            if (_panel == 0)
            {
                _leftCursor += delta;
                ClampCursor(ref _leftCursor, ref _leftScroll, _leftRows.Count);
            }
            else
            {
                _rightCursor += delta;
                ClampCursor(ref _rightCursor, ref _rightScroll, _rightRows.Count);
            }
        }

        private void SetCursor(int index)
        {
            _statusMessage = null; // stale failure text clears on move
            if (_panel == 0)
            {
                _leftCursor = index;
                ClampCursor(ref _leftCursor, ref _leftScroll, _leftRows.Count);
            }
            else
            {
                _rightCursor = index;
                ClampCursor(ref _rightCursor, ref _rightScroll, _rightRows.Count);
            }
        }

        private bool RefuseLoan(Entity item)
        {
            if (!RentalSystem.IsRented(item)) return false;
            _statusMessage = "You can't trade an item on loan.";
            return true;
        }

        private void ShowConfirmation()
        {
            _confirmRow = SelectedRow();
            if (_confirmRow.Item == null) return;
            if (RefuseLoan(_confirmRow.Item)) { CancelConfirmation(); return; }
            _statusMessage = null;
            _confirmStockCount = _confirmCount = _confirmRow.Units;
            _confirmActive = true;
            _confirmDeal = false;
            _confirmPanel = _panel;
            _confirmChoice = 0;
            _quantityTyped = -1;
            if (CanChooseTradeAmount) SetTradeAmount(1);
            Render();
        }

        private void SetTradeAmount(int amount)
        {
            _statusMessage = null;
            _confirmCount = Mathf.Clamp(amount, 1, _confirmStockCount);
            _confirmRow.Price = _confirmRow.Lot?.Price(_confirmCount) ?? CashPrice(_confirmRow.Item, _confirmPanel == 0, _confirmCount);
        }

        private int CashPrice(Entity item, bool buying, int count)
        {
            double performance = TradeSystem.GetTradePerformance(PlayerEntity);
            return buying ? TradeSystem.GetBuyPrice(item, performance, _trader, count)
                : TradeSystem.GetSellPrice(item, performance, _trader, count);
        }

        private void SelectAffordableAmount()
        {
            if (!CanChooseTradeAmount) return;
            int max = CashLimit().Units;
            if (max <= 0 || max >= _confirmStockCount) return;
            _quantityTyped = -1;
            SetTradeAmount(max);
            Render();
        }

        private void HandleConfirmInput()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape) || InputHelper.GetKeyDown(KeyCode.N))
            {
                CancelConfirmation();
                return;
            }
            if (_confirmDeal && InputHelper.GetKeyDown(KeyCode.PageUp)) { DealKey(KeyCode.PageUp); return; }
            if (_confirmDeal && InputHelper.GetKeyDown(KeyCode.PageDown)) { DealKey(KeyCode.PageDown); return; }
            if (InputHelper.GetKeyDown(KeyCode.Y)) { ConfirmTrade(); return; }
            if (CanChooseTradeAmount && (InputHelper.GetKeyDown(KeyCode.M) || NativeGamepadInput.GetKeyDown(KeyCode.I)))
            { SelectAffordableAmount(); return; }
            if (CanChooseTradeAmount && NativeGamepadInput.GetKeyDown(KeyCode.A))
            {
                _quantityTyped = -1;
                SetTradeAmount(_confirmStockCount);
                Render();
                return;
            }
            if (CanChooseTradeAmount && InputHelper.TryAdjustQuantity(_confirmStockCount, ref _confirmCount, ref _quantityTyped))
            {
                SetTradeAmount(_confirmCount);
                Render();
                return;
            }
            if (InputHelper.GetKeyDown(KeyCode.Return))
            {
                if (_confirmChoice == 0) ConfirmTrade();
                else CancelConfirmation();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.UpArrow) || InputHelper.GetKeyDown(KeyCode.K)
                || InputHelper.GetKeyDown(KeyCode.DownArrow) || InputHelper.GetKeyDown(KeyCode.J)
                || InputHelper.GetKeyDown(KeyCode.LeftArrow) || InputHelper.GetKeyDown(KeyCode.H)
                || InputHelper.GetKeyDown(KeyCode.RightArrow) || InputHelper.GetKeyDown(KeyCode.L))
            {
                _confirmChoice = 1 - _confirmChoice;
                Render();
                return;
            }
            HandleTradePointer();
        }

        // A direct count purchase has no composed offer. Keep its quantity
        // controls live even if the requested lot exceeds a hard pack limit.
        private string PieceLoadBlocker()
        {
            if (_confirmRow.Lot == null) return null;
            bool buying = _confirmPanel == 0;
            var pack = (buying ? PlayerEntity : _trader).GetPart<InventoryPart>();
            if (pack == null || pack.MaxWeight < 0) return null;
            long excess = pack.GetCarriedWeight() + (long)_confirmRow.Weight * _confirmCount - pack.MaxWeight;
            if (excess <= 0) return null;
            return buying ? $"{excess} lb over your pack limit." : $"{excess} lb over the trader's limit.";
        }

        private void ConfirmTrade()
        {
            if (!_confirmActive) return;
            if (_confirmDeal)
            {
                // A blocked load shows only Edit. Never treat that click as
                // consent to pay, even if room opened since the preview.
                if (_editOfferOnly) { CancelConfirmation(); return; }
                _confirmActive = _confirmDeal = false;
                ExecuteDeal();
                return;
            }

            var row = _confirmRow;
            if (row.Item == null || RefuseLoan(row.Item)) { CancelConfirmation(); return; }
            bool buying = _confirmPanel == 0;
            int price = row.Lot?.Price(_confirmCount) ?? CashPrice(row.Item, buying, _confirmCount);
            if (Tender.For(_trader) != TenderKind.Drams)
            {
                Open(_trader);
                _statusMessage = "The trader’s payment terms changed. Review the offer again.";
                Render();
                return;
            }
            var owner = buying ? _trader : PlayerEntity;
            if (price != row.Price || row.Units != _confirmStockCount
                || owner.GetPart<InventoryPart>()?.Contains(row.Item) != true
                || _confirmCount < _confirmStockCount && !CanChooseTradeAmount)
            {
                _confirmActive = false;
                _confirmRow = default;
                _statusMessage = "The quantity or price changed. Review the current quote before trading.";
                Rebuild();
                Render();
                return;
            }
            // A failed funding check never changes the quantity or commits a smaller sale.
            if (price > CashLimit().Budget || _pieceLoadBlocked || PieceLoadBlocker() != null)
            {
                Render();
                return;
            }
            string reason;
            bool ok;
            if (row.Lot != null || _confirmCount < _confirmStockCount)
            {
                var deal = new BarterDeal(PlayerEntity, _trader);
                bool selected = row.Lot != null ? deal.SetPieces(row.Lot, _confirmCount)
                    : buying ? deal.SetTake(row.Item, _confirmCount) : deal.SetGive(row.Item, _confirmCount);
                reason = row.Lot != null ? "The selected pieces changed. Review the order again."
                    : buying ? "That stack cannot be bought." : "That stack cannot be sold.";
                ok = selected && Barter.TryDeal(deal, out reason);
                MerchantStockService.ForgetOffer(deal);
            }
            else
            {
                ok = buying ? TradeSystem.BuyFromTrader(PlayerEntity, _trader, row.Item, out reason)
                    : TradeSystem.SellToTrader(PlayerEntity, _trader, row.Item, out reason);
            }
            _statusMessage = ok ? null : reason;
            _confirmActive = false;
            _confirmRow = default;
            Rebuild();
            Render();
        }

        private void CancelConfirmation()
        {
            _confirmActive = false;
            _confirmDeal = false;
            _confirmRow = default;
            Render();
        }

        /// <summary>EC6c: offer the composed deal. Success starts a fresh deal; a refusal keeps the deal and
        /// shows its reason on the screen.</summary>
        private void ExecuteDeal()
        {
            if (_deal == null) return;
            bool ok = Barter.TryReviewedDeal(_deal, _review, out string reason);
            _review = null;
            _statusMessage = ok ? null : reason;
            if (ok) _deal = new BarterDeal(PlayerEntity, _trader);
            Rebuild();
            Render();
        }

        /// <summary>Confirm the pending deal popup, as [Y] would (tests drive the screen through this).</summary>
        public void ConfirmPendingDeal()
        {
            if (_confirmActive && _confirmDeal) ConfirmTrade();
        }

        private void HandleTradePointer()
        {
            var mouse = Mouse.current;
            if (mouse != null && !mouse.enabled) mouse = null;
            Vector2 position = mouse != null ? mouse.position.ReadValue() : (Vector2)Input.mousePosition;
            bool moved = position != _lastPointer;
            _lastPointer = position;
            if (!TryTradePoint(position, out var point)) return;

            bool click = mouse != null ? mouse.leftButton.wasPressedThisFrame : Input.GetMouseButtonDown(0);
            if (_order != null)
            {
                if (click) OrderClick(point);
                return;
            }
            if (click && RequestExamineAt(point)) return;
            if (_confirmActive)
            {
                if (click && _confirmDeal && _receiptPages > 1 && _previousReceipt.Contains(point)) DealKey(KeyCode.PageUp);
                else if (click && _confirmDeal && _receiptPages > 1 && _nextReceipt.Contains(point)) DealKey(KeyCode.PageDown);
                else if (click && TradeConfirmButton.Contains(point)) ConfirmTrade();
                else if (click && TradeCancelButton.Contains(point)) CancelConfirmation();
                else if (click && CanChooseTradeAmount)
                {
                    if (TradeAmountMax.Contains(point)) { SelectAffordableAmount(); return; }
                    int amount = TradeAmountLess.Contains(point) ? _confirmCount - 1
                        : TradeAmountMore.Contains(point) ? _confirmCount + 1
                        : TradeAmountAll.Contains(point) ? _confirmStockCount : _confirmCount;
                    if (amount != _confirmCount) { _quantityTyped = -1; SetTradeAmount(amount); Render(); }
                }
                return;
            }

            if (click && OrderPartsButton.Contains(point))
            {
                if (CanOrderParts) DealKey(KeyCode.P);
                else if (_deal != null && !_deal.IsEmpty) DealKey(KeyCode.O);
                return;
            }
            if (click && TradeReceiptsButton.Contains(point))
            {
                OpenReceipts?.Invoke();
                return;
            }
            if (click && _tender == TenderKind.Drams && TradeModeButton.Contains(point))
            {
                DealKey(KeyCode.D);
                return;
            }

            int panel = TradeList(0).Contains(point) ? 0 : TradeList(1).Contains(point) ? 1 : -1;
            if (panel < 0) return;
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > .01f)
            {
                _panel = panel;
                MoveCursor(wheel > 0 ? -3 : 3);
                Render();
                return;
            }

            int index = (panel == 0 ? _leftScroll : _rightScroll)
                + Mathf.FloorToInt((point.y - TradeList(panel).y) / TradeRowHeight);
            var rows = panel == 0 ? _leftRows : _rightRows;
            if (index >= rows.Count || (!moved && !click)) return;
            if (click || panel != _panel || index != (panel == 0 ? _leftCursor : _rightCursor))
            {
                _panel = panel;
                float x = point.x - TradeList(panel).x;
                SetCursor(index);
                if (!click) Render();
                else if (CanOrderParts && x >= PartsStart && x < PartsEnd) DealKey(KeyCode.P);
                else if (_deal != null && x >= MinusStart && x < MinusEnd && MarkedCount(rows[index], panel == 0) > 0)
                    DealKey(KeyCode.LeftArrow);
                else if (_deal != null) DealKey(KeyCode.Return);
                else ShowConfirmation();
            }
        }

        private bool RequestExamineAt(Vector2 point)
        {
            if (!_isOpen) return false;
            bool shown = _confirmActive
                ? !_confirmDeal && _confirmRow.Item != null && TradeConfirmExamineButton.Contains(point)
                : SelectedRow().Item != null && TradeExamineButton.Contains(point);
            if (shown) _examineRequested = true;
            return shown;
        }

        private Vector2 _lastPointer;

        /// <summary>EC6c: the deal line on row 41.</summary>
        public string DealSummary(out Color color)
        {
            color = QudColorParser.White;
            if (_deal == null) return "";
            int give = _deal.GiveValue, take = _deal.TakeValue, balance = give - take;
            if (_deal.IsEmpty) { color = QudColorParser.Gray; return "Mark goods on either side."; }
            // These are the two prices. The actual item counts appear on
            // separate lines in the offer and can differ even in a fair swap.
            string text = $"Value   Yours {give}   Theirs {take}   ";
            if (_tender == TenderKind.Barter)
            {
                if (balance < 0) { color = QudColorParser.BrightRed; return text + "Short " + (-balance) + ". Offer more or ask for less."; }
                if (balance > 0) { color = QudColorParser.BrightYellow; return text + "They keep the extra " + balance + "."; }
                color = QudColorParser.BrightGreen; return text + "Even.";
            }
            if (balance == 0) { color = QudColorParser.BrightGreen; return text + "Even."; }
            int amount = System.Math.Abs(balance);
            string unit = amount == 1 ? "dram" : "drams";
            text += (balance < 0 ? "You pay " : "You receive ") + amount + " " + unit + ".";
            int missing = _deal.MissingDrams(balance);
            color = missing > 0 ? QudColorParser.BrightRed : QudColorParser.BrightYellow;
            if (missing == 0) return text;
            string who = balance < 0 ? "You need" : "Trader needs";
            return text + $" {who} {missing} more {(missing == 1 ? "dram" : "drams")}.";
        }

    }
}
