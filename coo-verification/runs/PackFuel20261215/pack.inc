    // The pack already identifies the source. Quote one destination per fire,
    // without contributing the pack rows to the fire's own fuel menu.
    internal static class CarriedFireFuel
    {
        const string Prefix = "FuelFromPack|";
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        internal static bool Handle(Part source, GameEvent e)
        {
            var item = source.ParentEntity;
            if (e.ID == "InventoryAction" && IsCommand(e.GetStringParameter("Command"))
                && RouteWorkMenu.Act(item, e, packSource: source))
            {
                e.Handled = true;
                return true;
            }
            if (e.ID != "GetInventoryActions" || e.GetParameter<Cell>("WorldToolCell") != null) return false;
            var actor = e.GetParameter<Entity>("Actor");
            var zone = PreparationActions.ZoneFor(e, actor);
            if (WorldResourceActions.Carried(actor, item, false) && RouteWorkMenu.ActorReady(actor, zone))
                RouteWorkMenu.Rows(item, actor, zone, e.GetParameter<InventoryActionList>("Actions"),
                    Choices(actor, item, source, zone), true, packSource: source);
            return false;
        }

        static System.Collections.Generic.IEnumerable<RouteWorkMenu.Entry> Choices(Entity actor, Entity item, Part source, Zone zone)
        {
            var origin = zone.GetEntityCell(actor);
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                var cell = zone.GetCell(origin.X + dx, origin.Y + dy);
                if (!RouteWorkMenu.Visible(cell)) continue;
                foreach (var hearth in cell.Objects)
                {
                    if (hearth.GetPart<CampfirePart>() is not { } fire
                        || !WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell)
                        || !CampfireWorkActions.ReadyToFeed(actor, fire, zone, out var fuel)
                        || fuel.FuelMass >= fuel.MaxFuel) continue;
                    string direction = cell == origin ? "here" : SoundingRodPart.Bearing(dx, dy);
                    string destination = "feed " + hearth.GetDisplayName() + " " + direction;
                    var entry = source switch
                    {
                        LiquidVesselPart _ => LiquidHearthFuel.Choices(actor, fire, zone, item, destination).SingleOrDefault(),
                        ReagentPart _ => ReagentFireFuel.PackChoice(actor, fire, zone, item, destination),
                        _ => Timber(actor, fire, zone, item, fuel, destination)
                    };
                    if (entry == null) continue;
                    var sameHearth = RouteWorkMenu.Identity(hearth);
                    var sameItem = RouteWorkMenu.Identity(item);
                    bool Current() => sameHearth() && sameItem() && zone.GetEntityCell(actor) == origin
                        && zone.GetEntityCell(hearth) == cell && WorldResourceActions.DisclosedGroundOccupant(hearth, zone, cell)
                        && CampfireWorkActions.ReadyToFeed(actor, fire, zone, out var live) && live == fuel;
                    var before = entry.Before;
                    var after = entry.After;
                    entry.Before = () => Current() && before();
                    entry.After = () => Current() && after();
                    entry.Actor = actor;
                    entry.Zone = zone;
                    entry.Cell = cell;
                    entry.Claims = new[] { hearth };
                    entry.Key = Prefix + Uri.EscapeDataString(hearth.ID) + "|" + entry.Key;
                    yield return entry;
                }
            }
        }

        static RouteWorkMenu.Entry Timber(Entity actor, CampfirePart fire, Zone zone, Entity item, FuelPart fuel, string destination)
        {
            var factory = ForgePart.Factory;
            var payload = MaterialProcessTemplate.Capture(factory, "SalvagedTimber")?.Snapshot(item, allowInstances: true);
            if (payload == null || CampfireWorkActions.FeedCount(fuel, 1) != 1) return null;
            var hearth = fire.ParentEntity;
            var heat = hearth.GetPart<ThermalPart>();
            float before = fuel.FuelMass, maximum = fuel.MaxFuel, rate = fuel.BurnRate, temperature = heat.Temperature;
            float filled = CampfireWorkActions.FedLevel(fuel, 1);
            double gain = (double)filled - before;
            if (gain <= 0 || gain > 10) return null;
            var physics = item.GetPart<PhysicsPart>();
            var stack = item.GetPart<StackerPart>();
            var pack = actor.GetPart<InventoryPart>();
            int count = stack?.StackCount ?? 1;
            bool Current(float level) => ForgePart.Factory == factory && payload.Matches() && actor.GetPart<InventoryPart>() == pack
                && heat.Temperature == temperature && fuel.MaxFuel == maximum && fuel.BurnRate == rate && fuel.FuelMass == level
                && !zone.GetReadOnlyEntities().Any(e => e.ID == item.ID);
            bool StillCarried(int amount) => WorldResourceActions.Carried(actor, item, false) && (stack?.StackCount ?? 1) == amount;
            return new RouteWorkMenu.Entry
            {
                Key = "timber",
                Label = destination + " (1 timber, " + CampfireWorkActions.Gain((float)gain) + ")",
                Hint = CampfireWorkActions.TimberHint(fire, fuel, 1),
                Before = () => Current(before) && StillCarried(count) && pack.CanConsumeOne(item),
                After = () => Current(filled) && (count > 1 ? StillCarried(count - 1)
                    : !pack.Objects.Any(e => e.ID == item.ID) && physics.InInventory == null && physics.Equipped == null
                        && item.SpatialZone == null && (stack?.StackCount ?? 1) == 1),
                Apply = tx =>
                {
                    if (!MaterialProcessService.ReserveInput(item, tx)
                        || !MaterialProcessPayment.Spend(actor, item, actor, zone, tx, payload.Matches)
                        || !Current(before)) return false;
                    tx.Do(() => fuel.FuelMass = filled, () =>
                    {
                        if (hearth.GetPart<FuelPart>() == fuel && fuel.ParentEntity == hearth
                            && WorldResourceActions.Finite(fuel.FuelMass) && WorldResourceActions.Finite(fuel.MaxFuel) && fuel.MaxFuel >= 0)
                            fuel.FuelMass = (float)Math.Max(0, Math.Min(fuel.MaxFuel, fuel.FuelMass - gain));
                    });
                    return true;
                },
                Publish = () =>
                {
                    hearth.GetPart<HearthGlowPart>()?.SyncLight();
                    ZoneRenderHooks.MarkCellDirty(zone.GetEntityCell(hearth), "TimberFed");
                    MessageLog.Add("You feed one salvaged timber to the coals" + CampfireWorkActions.TimberResult(fire, (float)gain));
                }
            };
        }
    }

