from pathlib import Path
def edit(name,*changes):
 p=Path("Assets/Scripts/Gameplay/"+name+'.cs');s=p.read_text()
 for a,b in changes:
  assert s.count(a)==1,(a,s.count(a))
  s=s.replace(a,b)
 p.write_text(s)
edit('Items/RouteWorkTools',
('        static readonly ConditionalWeakTable<Entity,Dictionary<string,Entry>> Menus=new ConditionalWeakTable<Entity,Dictionary<string,Entry>>();','''        // A wet tool can have both its own cell actions and a pack-only drying menu.
        // The producing Part keeps a separate set of quotes without replacing the tool's.
        static readonly ConditionalWeakTable<object,Dictionary<string,Entry>> Menus=new ConditionalWeakTable<object,Dictionary<string,Entry>>();'''),
('bool retain,int priority=19)','bool retain,int priority=19,Part packSource=null)'),
('Menus.GetValue(owner,','Menus.GetValue((object)packSource??owner,'),
('                rows.AddActionWithHint("RouteWork",q.Label,q.Command,q.Hint,\'\\0\',priority,false,q.Time).AtCell(q.Cell.X,q.Cell.Y);','''                var row=rows.AddActionWithHint("RouteWork",q.Label,q.Command,q.Hint,'\\0',priority,false,q.Time);
                if(packSource==null)row.AtCell(q.Cell.X,q.Cell.Y);'''),
('internal static bool Act(Entity owner,GameEvent e)','internal static bool Act(Entity owner,GameEvent e,Part packSource=null)'),
('Menus.TryGetValue(owner,out var rows)','Menus.TryGetValue((object)packSource??owner,out var rows)'))
edit('Installations/PackableFixtures',
('private IEnumerable<RouteWorkMenu.Entry> DryingChoices(Entity actor, Zone zone)','internal IEnumerable<RouteWorkMenu.Entry> DryingChoices(Entity actor, Zone zone, Entity selected = null)'),
('coveredPrefix: FairWeatherDryingPart.AwningPrefix);','coveredPrefix: FairWeatherDryingPart.AwningPrefix, selected: selected);'))
edit('Settlements/RestoredPlaceRestPart',
('        IEnumerable<RouteWorkMenu.Entry> DryingChoices(Entity actor, Zone zone)','        internal IEnumerable<RouteWorkMenu.Entry> DryingChoices(Entity actor, Zone zone, Entity selected = null)'),
('zone), underCover: true);','zone), underCover: true, selected: selected);'))
edit('Items/FairWeatherDryingPart',
('        const string Prefix = "DryInFairAir|";','''        const string Prefix = "DryInFairAir|";
        internal const string PackPrefix = "AirOutHere|";'''),
('''        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone)
            => ChoicesAt(ParentEntity, actor, zone, () => SurfaceReady(zone));''','''        IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Zone zone, Entity selected = null)
            => ChoicesAt(ParentEntity, actor, zone, () => SurfaceReady(zone), selected: selected);

        // The surface still decides whether it works. Only ask for the selected item's quote,
        // leaving both the surface's C menu and the item's other tool commands intact.
        internal static IEnumerable<RouteWorkMenu.Entry> FromPack(Entity item, Entity actor, Zone zone)
        {
            if (!RouteWorkMenu.ActorReady(actor, zone) || !WorldResourceActions.Carried(actor, item)) yield break;
            var origin = zone.GetEntityCell(actor);
            foreach (var (dx, dy) in CardinalSteps)
            {
                var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var surface in cell.Objects)
                {
                    if (!WorldResourceActions.DisclosedGroundOccupant(surface, zone, cell)) continue;
                    var choices = surface.GetPart<FairWeatherDryingPart>()?.Choices(actor, zone, item)
                        ?? surface.GetPart<RestoredPlaceRestPart>()?.DryingChoices(actor, zone, item)
                        ?? surface.GetPart<PackableFixturePart>()?.DryingChoices(actor, zone, item);
                    if (choices == null) continue;
                    foreach (var choice in choices) yield return choice;
                }
            }
        }

        static readonly (int dx, int dy)[] CardinalSteps = { (0, -1), (1, 0), (0, 1), (-1, 0) };'''),
('string coveredPrefix = null)','string coveredPrefix = null,\n            Entity selected = null)'),
('&& RouteWorkMenu.Visible(work) && DryFooting(origin, zone)', '&& WorldResourceActions.DisclosedGroundOccupant(surface, zone, work)\n                && DryFooting(origin, zone)'),
('            foreach (var item in pack.Objects)','''            string direction = work.X < origin.X ? "west" : work.X > origin.X ? "east"
                : work.Y < origin.Y ? "north" : "south";
            IEnumerable<Entity> candidates = selected == null ? pack.Objects : new[] { selected };
            foreach (var item in candidates)'''),
('''Actor = actor, Zone = zone, Cell = work, Claims = new[] { item },
                    Key = prefix + Uri.EscapeDataString(item.ID),
                    Label = "air out " + item.GetDisplayName() + " (" + Math.Round(before * 100)''','''Actor = actor, Zone = zone, Cell = work, Claims = new[] { selected == null ? item : surface },
                    Key = selected == null ? prefix + Uri.EscapeDataString(item.ID)
                        : PackPrefix + Uri.EscapeDataString(surface.ID),
                    Label = "air out " + (selected == null ? item.GetDisplayName() : place + " " + direction)
                        + " (" + Math.Round(before * 100)'''))
edit('Effects/StatusEffectsPart',
('public class StatusEffectsPart : Part\n','public class StatusEffectsPart : Part, IInventoryActionReceiptOwner\n'),
('''        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "BeginTakeAction")''','''        public bool OwnsInventoryReceipt(string command)
            => command?.StartsWith(FairWeatherDryingPart.PackPrefix, System.StringComparison.Ordinal) == true
                && ParentEntity?.GetPart<StatusEffectsPart>() == this;

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions" && GetEffect<WetEffect>() != null)
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = PreparationActions.ZoneFor(e, actor);
                RouteWorkMenu.Rows(ParentEntity, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    FairWeatherDryingPart.FromPack(ParentEntity, actor, zone), true, packSource: this);
            }
            if (e.ID == "InventoryAction" && OwnsInventoryReceipt(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(ParentEntity, e, packSource: this))
            {
                e.Handled = true;
                return false;
            }
            if (e.ID == "BeginTakeAction")'''))
