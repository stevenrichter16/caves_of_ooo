namespace CavesOfOoo.Core
{
    /// <summary>
    /// W2.3 — a well you can actually drink from. Wells were inert props
    /// (Render + Physics) even though canon makes them the wasteland's
    /// nodes of power ("water is the truest wealth and is given, never
    /// sold, to a guest" — Lore/History/08_MaterialCulture.md:161).
    /// Ordinary drawing clears <see cref="ParchedEffect"/> entirely.
    /// Explicit finite metering instead prices one stack per water unit.
    ///
    /// <para>Mirrors <see cref="SanctuaryPart"/>'s action idiom exactly
    /// (declare on GetInventoryActions, act on InventoryAction).</para>
    /// </summary>
    public class WellPart : Part, IMenuStatus, IDescribeQuickWorldState
    {
        public override string Name => "Well";
        /// <summary>Ordinary wells work; an authored structural fault disables both drinking and filling.</summary>
        public bool IsUsable => !RepairablePart.BlocksFunction(ParentEntity);

        /// <summary>Units of water left. -1 (the default) is an endless well or spring. A finite well
        /// (a waysite rain cistern, Docs/CHUNK-ACTIVITY.md) spends one unit per drink and one per
        /// waterskin charge, and offers nothing once dry. A well with its own LiquidPool counts that
        /// pool instead. Stock is a drawn supply separate from ground spills;
        /// an attached pool or tile-state source retains occupied-cell purity checks.
        /// Plain public: it round-trips through the reflection save path.</summary>
        public int Stock = -1;

        /// <summary>Opt-in source tariff: finite water relieves one Parched
        /// stack per unit in one paid batch. Defaults false for old saves and
        /// ordinary sources. An endless well retains its free full recovery.</summary>
        public bool MeteredHydration;

        /// <summary>False only for a finite well that has run dry.</summary>
        public bool HasWater => Stock != 0;

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 30;

        public string DescribeState(DescribeContext context)
        {
            var owner = ParentEntity;
            var zone = context?.Zone;
            var cell = context?.Cell;
            if (owner == null || context?.Owner != owner || owner.GetPart<WellPart>() != this || owner.HasTag("Creature")
                || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || !WorldResourceActions.Nearby(context.Viewer, owner, zone)
                || SpatialQuery.DistanceToCell(zone, context.Viewer, cell.X, cell.Y) > 1) return null;

            if (WellDrinkingService.SiteRefusal(owner, zone) is string reason) return reason;

            // Report the physical reserve even when a fault or ice prevents drawing.
            // A pool owns the supply, including its last unit. Never fall back to Stock.
            var pool = owner.GetPart<LiquidPoolPart>();
            if (pool != null && (pool.ParentEntity != owner || pool.LiquidId != "water")) return null;
            int units = WellDrinkingService.Water(this);
            if (units < 0) return null;
            if (units == 0) return "No water left.";
            return units == 1 ? "Water remaining: 1 unit." : $"Water remaining: {units} units.";
        }

        public void AppendMenuStatus(DescribeContext context, System.Collections.Generic.List<string> lines)
        {
            string state = DescribeState(context);
            if (state != null) lines.Add(state);
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var queryingActor = e.GetParameter<Entity>("Actor");
                WellDrinkingService.AddAction(queryingActor, this,
                    e.GetParameter<Zone>("Zone") ?? queryingActor?.SpatialZone ?? SettlementRuntime.ActiveZone,
                    e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }
            if (e.ID == "InventoryAction")
            {
                string command = e.GetStringParameter("Command");
                if (!WellDrinkingService.IsDrinkCommand(command)) return true;
                var actor = e.GetParameter<Entity>("Actor");
                if (!WellDrinkingService.TryDrink(actor, this, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone ?? SettlementRuntime.ActiveZone,
                    e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"), command)) return true;
                e.Handled = true;
                return false;
            }
            return true;
        }
    }
}
