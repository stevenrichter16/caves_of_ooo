from pathlib import Path
import sys
m=Path(__file__).parent
def change(f, old, new):
 t=f.read_text()
 assert t.count(old)==1,(str(f),old,t.count(old))
 f.write_text(t.replace(old,new))
fx,pick,iu,inp,controller=map(Path,sys.argv[1:])
change(fx,'            readonly string key;', '''            readonly string key;
            readonly int hp;
            public string Name => StorageLabels.ChoiceName(Piece);''')
change(fx,'                origin = zone?.GetEntityCell(actor);','''                origin = zone?.GetEntityCell(actor);
                hp = actor?.GetStatValue("Hitpoints", 0) ?? 0;''')
change(fx,'''            public bool Current(Entity player, Zone area)
            {
                if (Left == 0 || actor != player || zone != area || zone.GetEntityCell(actor) != origin''','''            public bool AtOrigin(Entity player, Zone area) => Left > 0 && actor == player && zone == area
                && zone.GetEntityCell(actor) == origin && actor.GetStatValue("Hitpoints", 0) >= hp;

            public bool Current(Entity player, Zone area)
            {
                if (!AtOrigin(player, area)''')
change(iu,'        private Entity _pendingHoe;', '''        private Entity _pendingHoe;
        HeldFixtureActions.PanelRun _pendingPanels;''')
change(iu,'            _pendingThrowRequest = null;\n            _pendingHoe = null;', '''            _pendingThrowRequest = null;
            _pendingPanels = null;
            _pendingHoe = null;''')
change(iu,'        internal Entity ConsumePendingHoe()', '''        internal HeldFixtureActions.PanelRun ConsumePendingPanels()
        {
            var panels = _pendingPanels;
            _pendingPanels = null;
            return panels;
        }

        internal Entity ConsumePendingHoe()''')
change(iu,'                case HoePart.AimCommand:', '''                case HeldFixtureActions.AimPanels:
                    _pendingPanels = new HeldFixtureActions.PanelRun(PlayerEntity, item);
                    Close();
                    return;
                case HoePart.AimCommand:''')
change(inp,'            if (_hoe != null) { HandleHoeTargeting(); return; }','''            if (_panels != null) { HandlePanelTargeting(); return; }
            if (_hoe != null) { HandleHoeTargeting(); return; }''')
change(inp,'            if (InventoryUI.ConsumePendingHoe() is { } hoe)','''            if (InventoryUI.ConsumePendingPanels() is { } panels)
            {
                CloseInventory();
                BeginPanelTargeting(panels);
                return;
            }

            if (InventoryUI.ConsumePendingHoe() is { } hoe)''')
for f in [inp,controller]:change(f,'|| IsHoeTargeting || IsPourTargeting','|| IsHoeTargeting || IsPanelTargeting || IsPourTargeting')
change(controller,'&& !IsHoeTargeting && !IsPourTargeting','&& !IsHoeTargeting && !IsPanelTargeting && !IsPourTargeting')
change(pick,'        void BeginHoeTargeting(Entity hoe)',(m/'input.cs').read_text()+'        void BeginHoeTargeting(Entity hoe)')
