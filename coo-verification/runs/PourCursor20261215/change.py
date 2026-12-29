from pathlib import Path
ui,inp,picker,pad,cursor,renderer,vessel,service,*tests=[Path(x) for x in (Path(__file__).parent/'owned').read_text().splitlines()]
def sub(p,a,b):
 s=p.read_text();assert s.count(a)==1,(p,a);p.write_text(s.replace(a,b))
def before(p,a,b):sub(p,a,b+a)
before(service,'        // Only quoted cooling commands', '''        // Pack targeting keeps the existing per-cell quotes. A similarly named
        // action from a different Part must not be swallowed by the picker.
        public static bool IsGroundPour(InventoryAction action, bool one) =>
            action?.Name == (one ? "PourOneLiquid" : "PourLiquid")
            && action.Command?.StartsWith(one ? OnePrefix : PourPrefix, StringComparison.Ordinal) == true
            && action.TargetCells?.Count == 1;

        public static bool CanAimPour(Entity actor, Entity item, Zone zone) =>
            Validate(actor, item, zone, out var part) == null && part.Volume > 0;

''')
sub(vessel,'Choose Pour or Pour one on your square or one beside you.', 'Choose Pour, then aim at the ground under you or beside you. Pour one unit or switch to all.')
before(ui,'        private Entity _pendingHoe;', '''        PendingPourRequest _pendingPour;
''')
before(ui,'        private class ModTargetPopupState', '''        // Own the exact quotes displayed when the player opened this particular
        // flask, including any quantity-dependent cooling and footing warnings.
        internal sealed class PendingPourRequest
        {
            internal readonly Entity Actor, Item;
            internal readonly Zone Zone;
            internal readonly Cell Origin;
            internal readonly string Liquid;
            internal readonly int Volume;
            readonly LiquidVesselPart _contents;
            readonly List<InventoryAction> _quotes = new List<InventoryAction>();

            internal PendingPourRequest(Entity actor, Entity item, Zone zone)
            {
                Actor = actor; Item = item; Zone = zone; Origin = zone.GetEntityCell(actor);
                _contents = item.GetPart<LiquidVesselPart>();
                Liquid = _contents.LiquidId; Volume = _contents.Volume;
            }

            internal bool Current(Entity actor, Zone zone) =>
                actor == Actor && zone == Zone && Zone.GetEntityCell(Actor) == Origin
                && Item.GetPart<LiquidVesselPart>() == _contents
                && _contents.Volume == Volume && _contents.LiquidId == Liquid
                && LiquidVesselService.CanAimPour(actor, Item, zone);

            internal void Add(InventoryAction action) => _quotes.Add(action);

            internal InventoryAction QuoteAt(int x, int y, bool all)
            {
                foreach (var action in _quotes)
                    if (action.ActsOnCell(x,y) && LiquidVesselService.IsGroundPour(action, !all))
                        return action;
                return null;
            }
        }

        internal PendingPourRequest ConsumePendingPour()
        {
            var request = _pendingPour;
            _pendingPour = null;
            return request;
        }

''')
before(ui,'            public PutInContainerCommand DepositQuote;', '            public PendingPourRequest Pour;\n')
before(ui,'            _pendingThrowRequest = null;\n            _pendingHoe = null;', '            _pendingPour = null;\n')
before(ui,'                for (int i = 0; i < itemDisplay.Actions.Count; i++)', '                PendingPourRequest pour = null;\n')
before(ui,'                    actions.Add(ItemAction.FromInventoryAction(a, item));','''                    if ((LiquidVesselService.IsGroundPour(a, true) || LiquidVesselService.IsGroundPour(a, false))
                        && item.HasPart<LiquidVesselPart>() && CurrentZone != null)
                    {
                        if (pour == null)
                        {
                            pour = new PendingPourRequest(PlayerEntity, item, CurrentZone);
                            actions.Add(new ItemAction { Label = "Pour >>", Command = "pour_target", Pour = pour,
                                Hint = "Choose the ground under you or one tile away. Starts with one unit." });
                        }
                        pour.Add(a);
                        continue;
                    }
''')
before(ui,'                case HoePart.AimCommand:', '''                case "pour_target":
                    _pendingPour = action.Pour;
                    Close();
                    return;
''')
before(inp,'            if (_hoe != null) { HandleHoeTargeting(); return; }','            if (_pour != null) { HandlePourTargeting(); return; }\n')
before(inp,'            if (InventoryUI.ConsumePendingHoe() is { } hoe)', '''            if (InventoryUI.ConsumePendingPour() is { } pour)
            {
                CloseInventory();
                BeginPourTargeting(pour);
                return;
            }

''')
sub(inp,'|| IsMoveTargeting || IsHoeTargeting;', '|| IsMoveTargeting || IsHoeTargeting || IsPourTargeting;')
sub(pad,'|| IsMoveTargeting || IsHoeTargeting)', '|| IsMoveTargeting || IsHoeTargeting || IsPourTargeting)')
sub(pad,'&& !IsMoveTargeting && !IsHoeTargeting)', '&& !IsMoveTargeting && !IsHoeTargeting && !IsPourTargeting)')
sub(cursor,'        public void SetPlaceValid(bool valid) { PlaceValid = valid; }','''        public LookSnapshot PlaceFocus { get; private set; }
        public void SetPlaceValid(bool valid, LookSnapshot focus = null)
        {
            PlaceValid = valid;
            PlaceFocus = focus;
        }''')
sub(cursor,'            PlaceValid = false;', '            SetPlaceValid(false);')
before(cursor,'            Active = false;', '            SetPlaceValid(false);\n')
before(renderer,'                var focus = _worldCursorState.ThrowFocus;', '''                if (_worldCursorState.Mode == WorldCursorMode.PlaceTarget)
                {
                    var place = _worldCursorState.PlaceFocus;
                    if (place != null && cell != null && ReferenceEquals(place.Cell, cell)
                        && place.X == x && place.Y == y && cell.IsVisible && cell.Explored)
                    {
                        if (!ReferenceEquals(_currentLookSnapshot, place)) SetLookSnapshot(place);
                    }
                    else if (_currentLookSnapshot != null) ClearLookSnapshot();
                    return;
                }
''')
picker.write_text(picker.read_text().replace('GetHoeDirection(', 'GetAdjacentDirection('))
before(picker,'        void BeginHoeTargeting(Entity hoe)',(Path(__file__).parent/'picker.cs').read_text())
