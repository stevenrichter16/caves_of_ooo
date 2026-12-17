using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using UnityEngine;
using static CavesOfOoo.Rendering.LedgerPalette;

namespace CavesOfOoo.Rendering
{
    public partial class TradeUI
    {
        // A drawing fills in an ordinary, still editable offer. Merely reading
        // this screen neither reserves goods nor generates demonstration items.
        private sealed class PartsOrder
        {
            internal Entity Drawing, Holder;
            internal ShelterPlanPart Plan;
            internal string DrawingId;
            internal bool Full;
            internal readonly List<(ShelterPlanPart.Requirement part, TradeRow row, int available)> Lines = new();
            internal int Want(ShelterPlanPart.Requirement part) => Full ? part.Needed : part.Missing;
            internal int Count(ShelterPlanPart.Requirement part, TradeRow row)
                => Mathf.Min(Want(part), row.Stock?.Count ?? 0);
        }

        private PartsOrder _order;
        private static readonly Rect OrderPartsButton = new Rect(851, 662, 190, 34);
        private static readonly Rect OrderMissingButton = new Rect(248, 206, 379, 40);
        private static readonly Rect OrderAllButton = new Rect(653, 206, 379, 40);
        private static readonly Rect OrderCancelButton = new Rect(248, 578, 287, 44);
        private static readonly Rect OrderEditButton = new Rect(618, 578, 414, 44);

        private bool CanStartOrder(Entity item) => _tender == TenderKind.Drams && _deal?.IsEmpty != false
            && item?.GetPart<ShelterPlanPart>()?.Known == true;

        private bool CanOrderParts => CanStartOrder(SelectedRow().Item);

        private bool HasDrawing(PartsOrder order)
        {
            var sheet = order.Drawing;
            return sheet.ID == order.DrawingId && !string.IsNullOrEmpty(sheet.ID)
                && order.Plan?.Known == true && sheet.GetPart<ShelterPlanPart>() == order.Plan && order.Plan.ParentEntity == sheet
                && sheet.GetPart<PhysicsPart>()?.InInventory == order.Holder && sheet.SpatialZone == null
                && order.Holder.GetPart<InventoryPart>()?.Objects.Count(e => e?.ID == sheet.ID) == 1
                && LooseStock.IsFree(sheet) && (order.Holder == PlayerEntity
                    || order.Holder == _trader && TradeSystem.CanBeTraded(sheet, PlayerEntity, _trader, "Buy"));
        }

        private bool PreviewParts()
        {
            if (SelectedRow().Item?.HasPart<ShelterPlanPart>() != true) return false;
            if (!CanOrderParts)
            {
                _statusMessage = "Finish or clear this offer before ordering parts.";
                Render();
                return true;
            }

            var sheet = SelectedRow().Item;
            var order = new PartsOrder { Drawing = sheet, Plan = sheet.GetPart<ShelterPlanPart>(),
                DrawingId = sheet.ID, Holder = _panel == 0 ? _trader : PlayerEntity };
            if (!HasDrawing(order)) return OrderChanged();
            foreach (var part in order.Plan.Requirements(PlayerEntity))
            {
                if (part.Blueprint == null) return OrderChanged();
                // Never add a labelled spare, used door or filled box as a substitute.
                var offers = _leftRows.Where(r => r.Stock != null && r.Item.BlueprintName == part.Blueprint).ToList();
                // Each non-panel fitting occupies its own row. Show the
                // whole shelf, but bind the order to one specific piece.
                order.Lines.Add((part, offers.FirstOrDefault(), offers.Sum(r => r.Stock.Count)));
            }
            _order = order;
            _statusMessage = null;
            Render();
            return true;
        }

        private bool OrderChanged()
        {
            _order = null;
            Rebuild();
            _statusMessage = "The drawing, supplies or prices changed. Check the order again.";
            Render();
            return true;
        }

        private bool OrderKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Escape: _order = null; break;
                case KeyCode.LeftArrow: _order.Full = false; break;
                case KeyCode.RightArrow: _order.Full = true; break;
                case KeyCode.Return: return EditOrder();
                default: return false;
            }
            Render();
            return true;
        }

        private void OrderClick(Vector2 point)
        {
            if (OrderMissingButton.Contains(point)) OrderKey(KeyCode.LeftArrow);
            else if (OrderAllButton.Contains(point)) OrderKey(KeyCode.RightArrow);
            else if (OrderCancelButton.Contains(point)) OrderKey(KeyCode.Escape);
            else if (OrderEditButton.Contains(point)) OrderKey(KeyCode.Return);
        }

        private bool EditOrder()
        {
            var order = _order;
            if (!HasDrawing(order) || _deal?.IsEmpty == false || Tender.For(_trader) != _tender
                || !order.Plan.Requirements(PlayerEntity).SequenceEqual(order.Lines.Select(x => x.part)))
                return OrderChanged();

            // Stage on a fresh deal. A refusal on the last piece must leave no
            // earlier marks or stock lease behind.
            var draft = new BarterDeal(PlayerEntity, _trader);
            try
            {
                foreach (var (part, row, _) in order.Lines)
                {
                    int count = order.Count(part, row);
                    if (count > 0 && !draft.SetPieces(row.Stock, count)) return OrderChanged();
                }
                if (draft.IsEmpty) return true;
                if (draft.Takes.Any(l => !l.Lot.OfferedBy(_trader, PlayerEntity, l.Item))) return OrderChanged();
                int index = _leftRows.FindIndex(row => row.Item == draft.Takes[0].Item);
                if (index < 0) return OrderChanged();
                MerchantStockService.ForgetOffer(_deal);
                _deal = draft;
                _order = null;
                _panel = 0;
                SetCursor(index);
                Render();
                return true;
            }
            finally
            {
                if (_deal != draft) MerchantStockService.ForgetOffer(draft);
            }
        }

        private void RenderPartsOrder()
        {
            var order = _order;
            TradeBox(new Rect(0, 0, CanvasWidth, CanvasHeight), new Color(0, 0, 0, .78f));
            TradeFrame(new Rect(218, 109, 844, 542), LGold, LPanel);
            TradeText(new Rect(248, 127, 780, 40), order.Drawing.GetDisplayName(false), LGold, 28, FontStyle.Bold);
            TradeText(new Rect(248, 166, 790, 27), "Drawing sold separately. Pack counts loose parts. Shop counts new parts.", LMuted, 18);
            TradeButton(OrderMissingButton, "←   Missing from pack", !order.Full);
            TradeButton(OrderAllButton, "Full set   →", order.Full);

            void Number(int right, float y, string value, Color color, int size = 19)
                => TradeText(new Rect(right - 109, y, 106, 32), value, color, size, FontStyle.Bold, TextAnchor.MiddleRight);
            TradeText(new Rect(248, 258, 280, 32), "PART", LMuted, 16, FontStyle.Bold);
            Number(596, 258, "PLAN", LMuted, 16);
            Number(694, 258, "PACK", LMuted, 16);
            Number(802, 258, "SHOP", LMuted, 16);
            Number(908, 258, "ORDER", LMuted, 16);
            Number(1032, 258, "DRAMS", LMuted, 16);

            int y = 296;
            long weight = 0, cost = 0;
            int shortages = 0, panelsShort = 0;
            foreach (var (part, row, available) in order.Lines)
            {
                int count = order.Count(part, row);
                bool shortLine = count < order.Want(part);
                if (shortLine)
                {
                    shortages++;
                    if (part.Blueprint == "TimberWallPanel") panelsShort = order.Want(part) - count;
                }
                long lineCost = (long)row.Price * count;
                cost += lineCost;
                weight += (long)row.Weight * count;
                string label = part.Label + (part.Note == "" ? "" : $"  ·  {part.Note}");
                TradeText(new Rect(248, y, 292, 32), label, part.Note == "" ? LInk : LGold, 18);
                Number(596, y, part.Needed.ToString(), LMuted);
                Number(694, y, part.Packed.ToString(), LInk);
                Number(802, y, available.ToString(), shortLine ? LRed : LInk);
                Number(908, y, count.ToString(), count == 0 ? LMuted : LGreen);
                Number(1032, y, lineCost.ToString(), count == 0 ? LMuted : LGold);
                y += 38;
            }
            TradeBox(new Rect(248, 454, 784, 1), LBorder);
            var pack = PlayerEntity.GetPart<InventoryPart>();
            long after = pack.GetCarriedWeight() + weight;
            int limit = CarriedStorage.CombinedWeightLimit(pack);
            long over = limit < 0 ? 0 : after - limit;
            long shortBy = cost - TradeSystem.GetDrams(PlayerEntity);
            string money = Drams(cost) + (shortBy > 0 ? $"   ·   {Drams(shortBy)} short" : "");
            string load = $"+{weight} lb   ·   {after} lb after" + (over > 0 ? $"   ·   {over} lb over" : "");
            TradeText(new Rect(248, 466, 380, 36), money, shortBy > 0 ? LRed : LGold, 20, FontStyle.Bold);
            TradeText(new Rect(618, 466, 414, 36), load, over > 0 ? LRed : LInk, 19, FontStyle.Bold, TextAnchor.MiddleRight);

            bool shortStock = shortages > 0;
            string hint = shortages == 1 && panelsShort > 0
                ? $"Partial order. The shop needs {panelsShort} more wall panel{(panelsShort == 1 ? "" : "s")} to fill this order."
                : shortStock ? "Partial order. The shop is short of the parts marked in red."
                : cost == 0 ? "All parts in your pack. Choose Full set to order another."
                : "Edit quantities or offer your own goods before paying.";
            TradeText(new Rect(248, 513, 784, 40), hint, shortStock ? LGold : LInk, 18);
            TradeButton(OrderCancelButton, "Back   [Esc]", false);
            if (cost > 0) TradeButton(OrderEditButton, shortStock ? "Edit partial order   [Enter]" : "Edit order   [Enter]", true);
            else if (shortStock) TradeText(OrderEditButton, "No matching stock", LMuted, 18, alignment: TextAnchor.MiddleCenter);
        }
    }
}
