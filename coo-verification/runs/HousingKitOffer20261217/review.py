from pathlib import Path
import sys
u,l,bs,ku=map(Path,sys.argv[1:])
s=bs.read_text()
i=s.index('public void HousingKitReviewCanPage');j=s.index('        [TestCase',i)
s=s[:i]+s[i:j].replace('            for (int i', '            TradeSystem.SetDrams(buyer, 10000);\n            for (int i').replace('Give(shop, "Dagger")','Give(shop, "CampBench")').replace('Assert.AreEqual(1000,','Assert.AreEqual(10000,')+s[j:]
bs.write_text(s)
s=u.read_text().replace('if (!_isOpen || _confirmActive) return false;','''if (!_isOpen) return false;
            if (_confirmActive)
            {
                if (!_confirmDeal || (key != KeyCode.PageUp && key != KeyCode.PageDown)) return false;
                _receiptPage = Mathf.Clamp(_receiptPage + (key == KeyCode.PageDown ? 1 : -1), 0, _receiptPages - 1);
                Render();
                return true;
            }''',1)
s=s.replace('            if (InputHelper.GetKeyDown(KeyCode.Y))', '''            if (_confirmDeal && InputHelper.GetKeyDown(KeyCode.PageUp)) { DealKey(KeyCode.PageUp); return; }
            if (_confirmDeal && InputHelper.GetKeyDown(KeyCode.PageDown)) { DealKey(KeyCode.PageDown); return; }
            if (InputHelper.GetKeyDown(KeyCode.Y))''')
s=s.replace('                if (click && TradeConfirmButton.Contains(point)) ConfirmTrade();','''                if (click && _confirmDeal && _receiptPages > 1 && _previousReceipt.Contains(point)) DealKey(KeyCode.PageUp);
                else if (click && _confirmDeal && _receiptPages > 1 && _nextReceipt.Contains(point)) DealKey(KeyCode.PageDown);
                else if (click && TradeConfirmButton.Contains(point)) ConfirmTrade();''')
s=s.replace('                SetCursor(index);\n                if (!click) Render();','''                float x = point.x - TradeList(panel).x;
                SetCursor(index);
                if (!click) Render();
                else if (CanOrderParts && x >= PartsStart && x < PartsEnd) DealKey(KeyCode.P);
                else if (_deal != null && x >= MinusStart && x < MinusEnd && MarkedCount(rows[index], panel == 0) > 0)
                    DealKey(KeyCode.LeftArrow);''')
u.write_text(s)
s=l.read_text()
s=s.replace('        private void RenderTradeRow(','''        private const int PartsStart = 256, PartsEnd = 400, MinusStart = 402, MinusEnd = 438;

        private void RenderTradeRow(''')
s=s.replace('            float nameRight = x + (row.Special ? 308 : 405);','''            bool parts = CanStartOrder(row.Item);
            float nameRight = x + (parts ? PartsStart - 5 : row.Special ? 308 : 401);''')
s=s.replace('            if (row.Special)\n', '''            if (parts)
                TradeButton(new Rect(x + PartsStart, y, PartsEnd - PartsStart, TradeRowHeight), "Order parts", false);
            else if (row.Special)
''')
s=s.replace('            TradeText(new Rect(x + 411, y, 82, TradeRowHeight), count,', '''            if (marked > 0)
                TradeButton(new Rect(x + MinusStart, y, MinusEnd - MinusStart, TradeRowHeight), "−", false);
            TradeText(new Rect(x + (marked > 0 ? MinusEnd : 407), y, marked > 0 ? 66 : 86, TradeRowHeight), count,''').replace('new Rect(x + 496, y, 96, TradeRowHeight)','new Rect(x + 506, y, 86, TradeRowHeight)')
s=s.replace('new Rect(38, 653, 1000, 29)','new Rect(38, 653, 805, 29)').replace('new Rect(38, 683, 1000, 23)','new Rect(38, 683, 805, 23)')
s=s.replace('"Order parts   [P]"','"Order parts   [P / X]"').replace('"Offer   [O]"','"Offer   [O / X]"')
a=s.index('        private void RenderDealGoods')
b=s.index('            float edge =',a)
s=s[:a]+'''        private const int ReceiptSize = 6;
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
''' +s[b:]
s=s.replace('''                RenderDealGoods("You get", received, 326 - rise, twoRows: received.Count == 4);
                RenderDealGoods("You give", _deal.Summary(false), _deal.Takes.Count == 0 ? 326 : 361);''','''                _receiptPages = Mathf.Max(1, (Mathf.Max(received.Count, given.Count) + ReceiptSize - 1) / ReceiptSize);
                if (_receiptPages > 1)
                {
                    _previousReceipt = new Rect(666, 270 - rise, 122, 38);
                    _nextReceipt = new Rect(882, 270 - rise, 122, 38);
                    TradeButton(_previousReceipt, "Prev [PgUp]", false);
                    TradeText(new Rect(788, 270 - rise, 94, 38), $"{_receiptPage + 1} / {_receiptPages}", LInk, 18, alignment: TextAnchor.MiddleCenter);
                    TradeButton(_nextReceipt, "Next [PgDn]", false);
                }
                RenderDealGoods("You get", received, 326 - rise);
                int onPage = Mathf.Max(0, received.Count - _receiptPage * ReceiptSize);
                RenderDealGoods("You give", given, 326 - rise + ReceiptRows(onPage) * 31 + (onPage > 0 ? 4 : 0));''')
l.write_text(s)
s=ku.read_text().replace('''        private bool CanOrderParts => _tender == TenderKind.Drams && _deal?.IsEmpty != false
            && SelectedRow().Item?.HasPart<ShelterPlanPart>() == true;''','''        private bool CanStartOrder(Entity item) => _tender == TenderKind.Drams && _deal?.IsEmpty != false
            && item?.HasPart<ShelterPlanPart>() == true;

        private bool CanOrderParts => CanStartOrder(SelectedRow().Item);''').replace('Drawing sold separately. Only loose parts in your pack count.', 'Drawing sold separately. Pack counts loose parts. Shop counts new parts.')
ku.write_text(s)
