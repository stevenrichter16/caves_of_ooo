from pathlib import Path
p=Path('Assets/Scripts/Gameplay/Economy/TradeSystem.cs');s=p.read_text();i=s.index('        /// <summary>\n        /// Get the drams');s=s[:i]+'''        /// <summary>How much of one cash lot the two purses can settle at its current price.</summary>
        internal static (int Budget, int Units, bool ReceiverLimited) GetCashLimit(
            Entity player, Entity trader, Entity item, bool buying)
        {
            int cash = GetDrams(buying ? player : trader);
            int room = int.MaxValue - GetDrams(buying ? trader : player);
            int budget = Math.Min(cash, room);
            int units = BarterDeal.Units(item);
            double performance = GetTradePerformance(player);
            int Price(int count) => buying ? GetBuyPrice(item, performance, trader, count)
                : GetSellPrice(item, performance, trader, count);
            if (Price(units) <= budget) return (budget, units, room < cash);
            if (units <= 1 || item?.GetPart<StackerPart>()?.CanSplit() != true)
                return (budget, 0, room < cash);

            // Rounding and finite local demand apply to the lot. Quoting a single unit
            // and multiplying can give the wrong boundary. No goods move during lookup.
            int low = 0, high = units - 1;
            while (low < high)
            {
                int count = low + (high - low + 1) / 2;
                if (Price(count) <= budget) low = count;
                else high = count - 1;
            }
            return (budget, low, room < cash);
        }

'''+s[i:];p.write_text(s)
p=Path('Assets/Scripts/Presentation/UI/InventoryDecisionDetails.cs');s=p.read_text();i=s.index('        public static string Trade(');s=s[:i]+'''        internal static string CashLimitText(bool buying, int stock, (int Budget, int Units, bool ReceiverLimited) limit)
        {
            if (limit.Units >= stock) return "";
            string amount = limit.Budget == 1 ? "1 dram" : limit.Budget + " drams";
            if (limit.ReceiverLimited)
                return (buying ? "The trader's purse" : "Your purse") + " can receive only " + amount + ".";
            string payer = buying ? "You" : "The trader";
            return limit.Units == 0
                ? payer + " cannot afford " + (stock > 1 ? "this lot" : "this item") + " (" + amount + " on hand)."
                : payer + " can afford " + limit.Units + " of " + stock + " (" + amount + " on hand).";
        }

'''+s[i:];s=s.replace('            string funds = after < 0\n                ? $"Need {-after} more dram{(after == -1 ? "" : "s")}."\n                : $"Drams after: {after}.";','''            var limit = TradeSystem.GetCashLimit(actor, trader, item, buying);
            string limitText = CashLimitText(buying, available, limit);
            string funds = price > limit.Budget
                ? $"Need {price - limit.Budget} more dram{(price - limit.Budget == 1 ? "" : "s")}."
                : $"Drams after: {after}.";
            if (limitText.Length > 0) funds += "\\n" + limitText;''');p.write_text(s)
p=Path('Assets/Scripts/Presentation/UI/TradeUI.cs');s=p.read_text()
s=s.replace('            _confirmStockCount = _confirmCount = BarterDeal.Units(_confirmRow.Item);','            _statusMessage = null;\n            _confirmStockCount = _confirmCount = BarterDeal.Units(_confirmRow.Item);')
s=s.replace('            _confirmCount = Mathf.Clamp(amount, 1, _confirmStockCount);','            _statusMessage = null;\n            _confirmCount = Mathf.Clamp(amount, 1, _confirmStockCount);')
i=s.index('        private void HandleConfirmInput()');s=s[:i]+'''        private void SelectAffordableAmount()
        {
            if (!CanChooseTradeAmount) return;
            int max = TradeSystem.GetCashLimit(PlayerEntity, _trader, _confirmRow.Item, _confirmPanel == 0).Units;
            if (max <= 0 || max >= _confirmStockCount) return;
            _quantityTyped = -1;
            SetTradeAmount(max);
            Render();
        }

'''+s[i:];s=s.replace('            if (CanChooseTradeAmount && InputHelper.TryAdjustQuantity','            if (CanChooseTradeAmount && InputHelper.GetKeyDown(KeyCode.M)) { SelectAffordableAmount(); return; }\n            if (CanChooseTradeAmount && InputHelper.TryAdjustQuantity')
s=s.replace('            _confirmActive = false;\n            if (_confirmDeal)\n            {\n                _confirmDeal = false;', '            if (!_confirmActive) return;\n            if (_confirmDeal)\n            {\n                _confirmActive = _confirmDeal = false;')
s=s.replace('            _confirmRow = default;\n            if (row.Item == null) return;','            if (row.Item == null) { CancelConfirmation(); return; }')
s=s.replace('            if (price != row.Price || BarterDeal.Units(row.Item) != _confirmStockCount)','''            if (Tender.For(_trader) != TenderKind.Drams)
            {
                Open(_trader);
                _statusMessage = "The trader’s payment terms changed. Review the offer again.";
                Render();
                return;
            }
            var owner = buying ? _trader : PlayerEntity;
            if (price != row.Price || BarterDeal.Units(row.Item) != _confirmStockCount
                || owner.GetPart<InventoryPart>()?.Contains(row.Item) != true
                || _confirmCount < _confirmStockCount && !CanChooseTradeAmount)''');s=s.replace('                _statusMessage = "The quantity or price changed.', '                _confirmActive = false;\n                _confirmRow = default;\n                _statusMessage = "The quantity or price changed.')
a=s.index('            if (_confirmCount < _confirmStockCount)\n');b=s.index('        private void CancelConfirmation()',a)
s=s[:a]+'''            // A failed funding check never changes the quantity or commits a smaller sale.
            if (price > TradeSystem.GetCashLimit(PlayerEntity, _trader, row.Item, buying).Budget)
            {
                Render();
                return;
            }
            string reason;
            bool ok;
            if (_confirmCount < _confirmStockCount)
            {
                var deal = new BarterDeal(PlayerEntity, _trader);
                bool selected = buying ? deal.SetTake(row.Item, _confirmCount) : deal.SetGive(row.Item, _confirmCount);
                reason = buying ? "That stack cannot be bought." : "That stack cannot be sold.";
                ok = selected && Barter.TryDeal(deal, out reason);
                MerchantStockService.ForgetOffer(deal);
            }
            else
            {
                ok = buying ? TradeSystem.BuyFromTrader(PlayerEntity, _trader, row.Item, out reason)
                    : TradeSystem.SellToTrader(PlayerEntity, _trader, row.Item, out reason);
            }
            _statusMessage = ok ? null : reason;
            if (ok || owner.GetPart<InventoryPart>()?.Contains(row.Item) != true
                || BarterDeal.Units(row.Item) != _confirmStockCount)
            {
                _confirmActive = false;
                _confirmRow = default;
            }
            Rebuild();
            Render();
        }

'''+s[b:]
a=s.index('        // BETA AUDIT');b=s.index('        private void HandleTradePointer()',a);s=s[:a]+s[b:]
s=s.replace('                else if (click && CanChooseTradeAmount)\n                {','                else if (click && CanChooseTradeAmount)\n                {\n                    if (TradeAmountMax.Contains(point)) { SelectAffordableAmount(); return; }')
p.write_text(s)
p=Path('Assets/Scripts/Presentation/UI/TradeUI.LedgerView.cs');s=p.read_text().replace('new Rect(674, 475, 252, 42)','new Rect(674, 500, 252, 42)').replace('new Rect(354, 475, 252, 42)','new Rect(354, 500, 252, 42)');s=s.replace('        private static Rect TradeList', '        private static readonly Rect TradeAmountMax = new Rect(805, 461, 125, 29);\n        private static Rect TradeList')
s=s.replace('new Rect(326, 252, 628, 290)','new Rect(326, 252, 628, 309)');s=s.replace('            if (_confirmDeal)\n            {\n                TradeText','            bool funded = true;\n            if (_confirmDeal)\n            {\n                TradeText')
a=s.index('                TradeText(new Rect(350, 425, 580, 30)');b=s.index('        private void TradeButton',a)
s=s[:a]+'''                var limit = TradeSystem.GetCashLimit(PlayerEntity, _trader, _confirmRow.Item, buying);
                funded = _confirmRow.Price <= limit.Budget;
                string summary = !string.IsNullOrEmpty(_statusMessage) ? _statusMessage : funded
                    ? $"After trade   ·   {Drams(after)}   ·   {weight} lb carried"
                    : limit.ReceiverLimited ? $"This payment exceeds purse space by {Drams(_confirmRow.Price - limit.Budget)}."
                    : $"Short by {Drams(_confirmRow.Price - limit.Budget)}.";
                TradeText(new Rect(350, 421, 580, 38), summary, funded && string.IsNullOrEmpty(_statusMessage) ? LMuted : LRed, 18, wrap: true);
                if (limit.Units < _confirmStockCount)
                {
                    TradeText(new Rect(350, 459, 450, 34), InventoryDecisionDetails.CashLimitText(buying, _confirmStockCount, limit),
                        LInk, 18, wrap: true);
                    if (limit.Units > 0) TradeButton(TradeAmountMax, $"Max {limit.Units} [M]", false);
                }
            }
            TradeButton(TradeCancelButton, "No, cancel   [N / Esc]", _confirmChoice == 1);
            if (funded) TradeButton(TradeConfirmButton, "Yes, confirm   [Y]", _confirmChoice == 0);
            else TradeText(TradeConfirmButton, "Payment unavailable", LMuted, 17, alignment: TextAnchor.MiddleCenter);
        }

'''+s[b:];p.write_text(s)
