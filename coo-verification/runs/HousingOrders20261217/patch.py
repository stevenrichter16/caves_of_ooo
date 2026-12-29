from pathlib import Path
import sys
b,u,c,s=map(Path,sys.argv[1:])
a=b.read_text().replace('        // Preview only. The transaction','''        internal enum LoadStatus { Fits, Overburdened, Blocked }

        // Preview only. The transaction''').replace('PackPreview(out bool warning)','PackPreview(out LoadStatus status)').replace('warning = false;', 'status = LoadStatus.Fits;').replace('warning = true;', 'status = LoadStatus.Blocked;')
a=a.replace('''            if (strength >= 0 && after > strength)
                return label + $"   ·   Overburdened by {after - strength} lb.";''','''            if (strength >= 0 && after > strength)
            {
                status = LoadStatus.Overburdened;
                return label + $"   ·   Overburdened by {after - strength} lb.";
            }''')
b.write_text(a)
a=u.read_text().replace('PackPreview(out bool warning)', 'PackPreview(out var loadStatus)').replace('warning ? LRed : LMuted','loadStatus == BarterDeal.LoadStatus.Fits ? LMuted : LRed')
a=a.replace('''                string name = line.Item.GetDisplayName(includeStackCount: false);
                if (StorageLabels.TryRead(line.Item, out var mark) && mark.Display.Length > 0)
                    name = mark.Display + " · " + name;''','''                string name = StorageLabels.ChoiceName(line.Item, includeStackCount: false);''')
a=a.replace('''            string title = _confirmDeal ? "Offer this deal" : buying ? "Buy item" : "Sell item";''','''            var loadStatus = BarterDeal.LoadStatus.Fits;
            string load = _confirmDeal ? _deal.PackPreview(out loadStatus) : "";
            _editOfferOnly = loadStatus == BarterDeal.LoadStatus.Blocked;
            string title = _editOfferOnly ? "This load won't fit" : _confirmDeal ? "Offer this deal" : buying ? "Buy item" : "Sell item";''')
a=a.replace('''                string load = _deal.PackPreview(out var loadStatus);
                TradeText(new Rect(275''','''                TradeText(new Rect(275''')
a=a.replace('''            TradeButton(TradeCancelButton, "No, cancel   [N / Esc]", _confirmChoice == 1);''','''            if (_editOfferOnly)
            {
                TradeButton(TradeConfirmButton, "Edit offer   [Enter / Esc]", true);
                return;
            }
            TradeButton(TradeCancelButton, "No, cancel   [N / Esc]", _confirmChoice == 1);''')
u.write_text(a)
a=c.read_text().replace('        private BarterDeal _deal;', '''        private BarterDeal _deal;
        private bool _editOfferOnly;''')
a=a.replace('''            if (_confirmDeal)
            {
                _confirmActive = _confirmDeal = false;''','''            if (_confirmDeal)
            {
                // A blocked load shows only Edit. Never treat that click as
                // consent to pay, even if room opened since the preview.
                if (_editOfferOnly) { CancelConfirmation(); return; }
                _confirmActive = _confirmDeal = false;''')
c.write_text(a)
a=s.read_text().replace('            CarriedStorage.RestoreBasket(entity, reader.Factory);','''            CarriedStorage.RestoreBasket(entity, reader.Factory);
            RestoreDoorPrice(entity, reader.Factory);''')
i=a.index('        private static void RestoreWardOilRecipeParts')
a=a[:i]+'''        // Saved bodies replace blueprint parts. Keep the door and its actual
        // condition, adding just the catalogue value absent from early doors.
        private static void RestoreDoorPrice(Entity entity, EntityFactory factory)
        {
            if (entity.BlueprintName != "HingedTimberDoor" || entity.HasPart<CommercePart>()
                || entity.GetPart<PackableFixturePart>()?.Kind != CampKinds.Door
                || !entity.HasTag("Item") || entity.HasTag("Creature") || entity.HasTag("Terrain")
                || !entity.HasPart<DestructiblePart>() || factory?.Blueprints == null
                || !factory.Blueprints.TryGetValue(entity.BlueprintName, out var blueprint) || blueprint?.Parts == null
                || !blueprint.Parts.TryGetValue("Commerce", out var fields) || fields == null
                || !fields.TryGetValue("Value", out var price) || !int.TryParse(price, out var value) || value <= 0) return;
            entity.AddPart(new CommercePart { Value = value });
        }

'''+a[i:];s.write_text(a)
