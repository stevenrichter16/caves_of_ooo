import sys
from pathlib import Path
u,l,d=map(Path,sys.argv[1:])
s=u.read_text()
s=s.replace('MarkedCount(row.Item, buying)', 'MarkedCount(row, buying)')
s=s.replace('            return InventoryDecisionDetails.Trade(PlayerEntity, _trader, row.Item, buying, count,','''            if (row.Lot != null)
                return InventoryDecisionDetails.Pieces(PlayerEntity, _trader, row.Lot, count,
                    _confirmActive ? _confirmCount : 1);
            return InventoryDecisionDetails.Trade(PlayerEntity, _trader, row.Item, buying, count,''')
s=s.replace('_confirmStockCount > 1 && _confirmRow.Item?.GetPart<StackerPart>()?.CanSplit() == true;', '_confirmStockCount > 1 && (_confirmRow.Lot != null || _confirmRow.Item?.GetPart<StackerPart>()?.CanSplit() == true);')
s=s.replace('            public bool Special;', '''            public bool Special;
            public BarterDeal.PieceLot Lot;
            public int Units => Lot?.Count ?? BarterDeal.Units(Item);
            public int TotalWeight => Lot == null ? Weight : Weight * Units;''')
s=s.replace('            for (int i = 0; i < stock.Count; i++)','''            var lots = new Dictionary<string, BarterDeal.PieceLot>();
            for (int i = 0; i < stock.Count; i++)''')
s=s.replace('                _leftRows.Add(BuildRow(stock[i], price, MerchantStockService.IsSpecial(_trader, stock[i])));','''                var row = BuildRow(stock[i], price, MerchantStockService.IsSpecial(_trader, stock[i]));
                string key = MerchantStockService.PanelKey(_trader, stock[i]);
                if (key != null && price > 0)
                {
                    if (lots.TryGetValue(key, out var lot)) { lot.Add(stock[i]); continue; }
                    row.Lot = new BarterDeal.PieceLot(key, price);
                    row.Lot.Add(stock[i]);
                    lots.Add(key, row.Lot);
                }
                _leftRows.Add(row);''')
s=s.replace('        private int MarkedCount(Entity item, bool buying) => buying ? _deal.Taking(item) : _deal.Giving(item);','''        private int MarkedCount(TradeRow row, bool buying)
            => row.Lot != null ? _deal.Marked(row.Lot) : buying ? _deal.Taking(row.Item) : _deal.Giving(row.Item);

        private int RowPrice(TradeRow row, bool buying, int marked)
            => _deal == null ? row.Price : row.Lot?.Price(Mathf.Max(1, marked))
                ?? _deal.QuoteLine(row.Item, buying, Mathf.Max(1, marked));

        private (int Budget, int Units, bool ReceiverLimited) CashLimit()
            => _confirmRow.Lot?.CashLimit(PlayerEntity, _trader)
                ?? TradeSystem.GetCashLimit(PlayerEntity, _trader, _confirmRow.Item, _confirmPanel == 0);''')
s=s.replace('''            var item = rows[cursor].Item;
            int now = _panel == 0 ? _deal.Taking(item) : _deal.Giving(item);
            int units = BarterDeal.Units(item);''','''            var row = rows[cursor];
            var item = row.Item;
            int now = MarkedCount(row, _panel == 0);
            int units = row.Units;''')
s=s.replace('            bool changed = _panel == 0 ?', '''            bool changed = row.Lot != null ? _deal.SetPieces(row.Lot, next)
                : _panel == 0 ?''')
s=s.replace('_confirmCount = BarterDeal.Units(_confirmRow.Item);','_confirmCount = _confirmRow.Units;')
s=s.replace('            _confirmRow.Price = CashPrice(', '            _confirmRow.Price = _confirmRow.Lot?.Price(_confirmCount) ?? CashPrice(')
s=s.replace('int max = TradeSystem.GetCashLimit(PlayerEntity, _trader, _confirmRow.Item, _confirmPanel == 0).Units;', 'int max = CashLimit().Units;')
s=s.replace('int price = CashPrice(row.Item, buying, _confirmCount);', 'int price = row.Lot?.Price(_confirmCount) ?? CashPrice(row.Item, buying, _confirmCount);')
s=s.replace('price != row.Price || BarterDeal.Units(row.Item) != _confirmStockCount','price != row.Price || row.Units != _confirmStockCount')
s=s.replace('price > TradeSystem.GetCashLimit(PlayerEntity, _trader, row.Item, buying).Budget','price > CashLimit().Budget')
s=s.replace('            if (_confirmCount < _confirmStockCount)\n','            if (row.Lot != null || _confirmCount < _confirmStockCount)\n')
s=s.replace('                bool selected = buying ? deal.SetTake','''                bool selected = row.Lot != null ? deal.SetPieces(row.Lot, _confirmCount)
                    : buying ? deal.SetTake''')
s=s.replace('                reason = buying ? "That stack cannot be bought."', '''                reason = row.Lot != null ? "The selected pieces changed. Review the order again."
                    : buying ? "That stack cannot be bought."''')
u.write_text(s)
s=l.read_text().replace('BarterDeal.Units(row.Item)', 'row.Units').replace('MarkedCount(row.Item, buying)', 'MarkedCount(row, buying)')
s=s.replace('_deal == null ? row.Price : _deal.QuoteLine(row.Item, buying, Mathf.Max(1, marked))','RowPrice(row, buying, marked)')
s=s.replace('string quantity = _deal == null ? (units == 1 ?', '''string quantity = _deal == null && row.Lot != null ? $"{units} available"
                    : _deal == null ? (units == 1 ?''')
s=s.replace('                if (_deal != null) quote +=', '''                if (_deal == null && row.Lot != null) quote += " each · Enter to choose quantity";
                if (_deal != null) quote +=''')
s=s.replace('{row.Weight} lb total', '{row.TotalWeight} lb total').replace('(long)_confirmRow.Weight /', '(long)_confirmRow.TotalWeight /')
s=s.replace('var limit = TradeSystem.GetCashLimit(PlayerEntity, _trader, _confirmRow.Item, buying);','var limit = CashLimit();')
s=s.replace('            int shown = lines.Count > 3 ? 2 : lines.Count;', '''            bool twoRows = lines.Count == 4 && side == "You get";
            int shown = lines.Count > 3 && !twoRows ? 2 : lines.Count;''')
s=s.replace('int columns = Mathf.Min(3, lines.Count);','int columns = twoRows ? 2 : Mathf.Min(3, lines.Count);')
s=s.replace('new Rect(372 + i * width, y, width - 8, 32)', 'new Rect(372 + i % columns * width, y + i / columns * 31, width - 8, 32)')
s=s.replace('            float edge = _confirmDeal ? 250 : 326;', '''            var received = _confirmDeal ? _deal.TakeSummary() : null;
            float rise = received?.Count == 4 ? 31 : 0;
            float edge = _confirmDeal ? 250 : 326;''')
s=s.replace('new Rect(edge, 252, CanvasWidth - 2 * edge, 309)', 'new Rect(edge, 252 - rise, CanvasWidth - 2 * edge, 309 + rise)')
s=s.replace('edge + 24, 270,', 'edge + 24, 270 - rise,').replace('edge + 24, 317,', 'edge + 24, 317 - rise,')
s=s.replace('RenderDealGoods("You get", _deal.Takes, 326);','RenderDealGoods("You get", received, 326 - rise);')
l.write_text(s)
s=d.read_text();i=s.index('        public static string Trade(')
s=s[:i]+'''        internal static string Pieces(Entity actor, Entity trader, BarterDeal.PieceLot lot, int? marked, int count)
        {
            var item = lot.At(0);
            if (!Owned(trader, item)) return null;
            int chosen = marked ?? count;
            string unit = Tender.For(trader) == TenderKind.Barter ? " value" : " drams";
            string action = marked.HasValue ? "In offer" : "Buy";
            string text = BaseItem(item) + $"\\n\\n{action} {chosen} of {lot.Count} from the merchant."
                + $"\\n{lot.UnitPrice}{unit} each. Total {lot.Price(chosen)}{unit}."
                + $"\\n{chosen * InventoryPart.GetItemWeight(item)} lb. Each piece can be placed separately.";
            if (marked.HasValue) return text + "\\nReview your full offer before paying.";
            var limit = lot.CashLimit(actor, trader);
            if (limit.Units < lot.Count) text += "\\n" + CashLimitText(true, lot.Count, limit);
            return text;
        }

'''+s[i:]
d.write_text(s)
