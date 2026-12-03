namespace CavesOfOoo.Core
{
    /// <summary>A line from the trappers' front wicket to its original exterior wall.
    /// Only a witnessed firing of the linked one-shot trigger can drop the arm.</summary>
    public sealed class DispatchWicketIndicatorPart : Part, IDescribeQuickWorldState
    {
        const string WallLink = "DispatchWicket.IndicatorWall";
        const string WallAddress = "DispatchWicket.IndicatorCell";
        enum Reading { Disconnected, Armed, Fired, Wedged }

        public override string Name => "DispatchWicketIndicator";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 10;
        public string Site, WallId, TriggerId;
        public int WallX, WallY, WicketX, WicketY;
        public bool Fired;

        internal static DispatchWicketIndicatorPart Install(string site, Entity wall, (int x, int y) at,
            Entity trap, (int x, int y) wicket, int rotation)
        {
            var render = wall.GetPart<RenderPart>();
            if (wall.BlueprintName != "StoneWall" || !wall.HasTag("Wall") || render?.Visible != true
                || wall.GetPart<PhysicsPart>()?.Solid != true || wall.HasPart<DispatchWicketIndicatorPart>()
                || trap.BlueprintName != "SpikeTrap" || !TrapJammingPart.IsSupported(trap)
                || trap.GetPart<SpikeTrapTriggerPart>() is not { ConsumeOnTrigger: true, TriggerFaction: null }
                || string.IsNullOrEmpty(wall.ID) || string.IsNullOrEmpty(trap.ID) || wall.ID == trap.ID)
                return null;

            var indicator = new DispatchWicketIndicatorPart
            {
                Site = site, WallId = wall.ID, WallX = at.x, WallY = at.y,
                TriggerId = trap.ID, WicketX = wicket.x, WicketY = wicket.y
            };
            trap.Properties[WallLink] = wall.ID;
            trap.SetIntProperty(WallAddress, at.y * Zone.Width + at.x);
            wall.AddPart(indicator);
            render.DisplayName = "wicket telltale";
            var examine = wall.GetPart<ExaminablePart>();
            if (examine == null) { examine = new ExaminablePart(); wall.AddPart(examine); }
            string front = rotation == 0 ? "east" : "south";
            string service = rotation == 0 ? "west" : "north";
            examine.Text = $"A wire follows the wall {front} to the front wicket's spike plate. Setting the spring raises the brass arm. Firing it lets the arm fall. The service entrance and its hauling beam lie {service}.";
            return indicator;
        }

        bool OnOriginalWall(Zone zone)
        {
            var wall = ParentEntity;
            return zone != null && zone.ZoneID == Site && wall?.ID == WallId && wall?.BlueprintName == "StoneWall"
                && wall.HasTag("Wall") && wall.GetProperty(SpreadExplorationWorksites.RoleKey) == "broken-wall"
                && wall.GetPart<PhysicsPart>()?.Solid == true
                && wall.GetPart<DispatchWicketIndicatorPart>() == this
                && zone.GetEntityCell(wall) is Cell cell && cell.X == WallX && cell.Y == WallY;
        }

        bool Linked(Entity trap, Zone zone, Cell wicket)
            => trap?.ID == TriggerId && trap?.BlueprintName == "SpikeTrap" && trap.GetProperty(WallLink) == WallId
                && trap.GetIntProperty(WallAddress, -1) == WallY * Zone.Width + WallX
                && trap.GetProperty(SpreadExplorationWorksites.RoleKey) == "trap"
                && zone.GetEntityCell(trap) == wicket && TrapJammingPart.IsSupported(trap)
                && trap.GetPart<SpikeTrapTriggerPart>() is { ConsumeOnTrigger: true, TriggerFaction: null };

        Reading Read(Zone zone)
        {
            var wicket = zone?.GetCell(WicketX, WicketY);
            if (wicket == null || !OnOriginalWall(zone)) return Reading.Disconnected;
            Entity mechanism = null;
            foreach (var owner in wicket.Occupants)
            {
                // A separate trap can share the entrance without pulling this wire.
                if (owner.ID != TriggerId) continue;
                if (mechanism != null || !Linked(owner, zone, wicket)) return Reading.Disconnected;
                mechanism = owner;
            }
            if (mechanism == null) return Fired ? Reading.Fired : Reading.Disconnected;
            if (Fired) return Reading.Disconnected;
            return TrapJammingPart.IsJammed(mechanism) ? Reading.Wedged : Reading.Armed;
        }

        internal bool OriginallySet(Zone zone) => Read(zone) == Reading.Armed;

        bool Disclosed(Zone zone, Cell cell)
            => zone != null && ParentEntity != null && cell is { Explored: true, IsVisible: true }
                && cell == zone.GetEntityCell(ParentEntity)
                && ParentEntity.GetPart<RenderPart>()?.Visible == true;

        public string DescribeState(DescribeContext context)
        {
            if (context == null || !Disclosed(context.Zone, context.Cell)) return null;
            return Read(context.Zone) switch
            {
                Reading.Armed => "The wire is taut. Its brass arm stands high against the upper stop.",
                Reading.Fired => "The brass arm has dropped to the lower stop. The wire hangs loose beneath it.",
                Reading.Wedged => "The line holds partway up. The front mechanism is wedged.",
                _ => "The line is disconnected. The arm gives no reading of the front plate."
            };
        }

        internal (string Glyph, string Color) Appearance(Zone zone)
        {
            if (ParentEntity == null || !Disclosed(zone, zone?.GetEntityCell(ParentEntity))) return default;
            return Read(zone) switch
            {
                Reading.Armed => ("|", "&Y"),
                Reading.Fired => ("_", "&c"),
                Reading.Wedged => ("=", "&W"),
                _ => ("?", "&y")
            };
        }

        // Reciprocal saved identities and the two original cells bind this local wire.
        // Neither endpoint retains a removed physical owner in the save graph.
        internal static DispatchWicketIndicatorPart LinkedIndicator(Entity trap, Zone zone, Cell cell)
        {
            if (trap?.BlueprintName != "SpikeTrap" || zone == null || cell == null) return null;
            int address = trap.GetIntProperty(WallAddress, -1);
            if (address < 0 || address >= Zone.Width * Zone.Height) return null;
            var wall = zone.GetCell(address % Zone.Width, address / Zone.Width);
            foreach (var owner in wall.Occupants)
            {
                var link = owner.GetPart<DispatchWicketIndicatorPart>();
                if (link != null && link.OnOriginalWall(zone) && link.WicketX == cell.X && link.WicketY == cell.Y
                    && !link.Fired && link.Linked(trap, zone, cell)) return link;
            }
            return null;
        }

        internal void MarkDirty(Zone zone) => ZoneRenderHooks.MarkCellDirty(zone?.GetEntityCell(ParentEntity), "DispatchWicket");

        internal void RecordFiring(Zone zone)
        {
            Fired = true;
            MarkDirty(zone);
        }
    }
}
