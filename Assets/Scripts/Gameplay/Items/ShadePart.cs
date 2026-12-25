using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Shade as a capability (Docs/MACHINE-INVENTED-USES.md 3o). The Beating's glare (<see cref="BeatingGlareSystem"/>) asks one question of a traveller's cell: is there shade here? Until now only a
    /// roof (an interior cell) or something worn on the head answered it. A thing that stands in the world and carries this Part also does: it shades its own cell and the cells within
    /// <see cref="Radius"/> of it (at most <see cref="MaxRadius"/>), for anyone who stands there, while it stands. A kit that is carried, dropped or taken up shades nothing. Any future awning, canopy
    /// or cloth carries the same Part and gets the same rule, with no edit to the glare system.
    /// </summary>
    public sealed class ShadePart : Part, IDescribeState, IDescribeUse
    {
        public override string Name => "Shade";
        public const int MaxRadius = 2;

        /// <summary>Cells around it that it covers: 1 is its own cell and the ring around it.</summary>
        public int Radius = 1;

        /// <summary>True when this one is standing in the world (set down and installed), so it is giving shade now.</summary>
        public bool Shading => ParentEntity?.SpatialZone != null && !PackableFixturePart.IsInertKit(ParentEntity);

        /// <summary>Whether any standing shade covers the cell. Read-only; looks only at the few cells around it.</summary>
        public static bool Covers(Zone zone, Cell cell)
            => Covers(zone, cell, overhead: false);

        /// <summary>Roofs and intact standing canopies cover the footprint below them.</summary>
        public static bool CoversFromAbove(Zone zone, Cell cell)
            => cell != null && zone != null && cell.ParentZone == zone
                && (cell.IsInterior || Covers(zone, cell, overhead: true));

        /// <summary>An intact cloth or roof section only. Leaves shade a cell and
        /// hide it from a dive, but rain still drips through them.</summary>
        internal static bool CanopyFromAbove(Zone zone, Cell cell)
            => zone != null && cell != null && FixtureCovers(zone, cell, overhead: true, disclosedOnly: false);

        // Presentation only. Concealed providers still protect against real attacks.
        internal static bool VisibleFixtureFromAbove(Zone zone, Cell cell)
            => FixtureCovers(zone, cell, overhead: true, disclosedOnly: true);

        private static bool Covers(Zone zone, Cell cell, bool overhead, bool disclosedOnly = false)
        {
            if (zone == null || cell == null) return false;
            return LeafCover.At(zone, cell, disclosedOnly) || FixtureCovers(zone, cell, overhead, disclosedOnly);
        }

        private static bool FixtureCovers(Zone zone, Cell cell, bool overhead, bool disclosedOnly)
        {
            for (int dx = -MaxRadius; dx <= MaxRadius; dx++)
                for (int dy = -MaxRadius; dy <= MaxRadius; dy++)
                {
                    var at = zone.GetCell(cell.X + dx, cell.Y + dy, cell.Level); if (at == null) continue;
                    int reach = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    for (int i = 0; i < at.Objects.Count; i++)
                    {
                        var shade = at.Objects[i]?.GetPart<ShadePart>();
                        if (shade == null || shade.ParentEntity != at.Objects[i] || !shade.Shading || Math.Min(shade.Radius, MaxRadius) < reach) continue;
                        if (disclosedOnly && !WorldResourceActions.DisclosedGroundOccupant(shade.ParentEntity, zone, at)) continue;
                        if (!overhead || shade.IntactCanopy()) return true;
                    }
                }
            return false;
        }

        // Look describes the square under the cursor. An unseen canopy can
        // still deflect a dive, but cannot be discovered by scanning the map.
        internal static string CanopyLine(Zone zone, Cell cell)
        {
            if (!RouteWorkMenu.Visible(cell) || cell.ParentZone != zone) return null;
            if (LeafCover.At(zone, cell, true))
                return $"Under leaves. Dives blocked. Harder to spot beyond {LeafCover.ClearRange} steps.";
            if (!FixtureCovers(zone, cell, overhead: false, disclosedOnly: true)) return null;
            if (cell.IsInterior || VisibleFixtureFromAbove(zone, cell))
                return "Cover blocks dives here.";
            // Describe the visible cloth only. An unseen overlapping
            // provider must not change this line or its presence.
            return "This cloth gives shade only.";
        }

        // At a fitting, report what the traveler experiences where they are,
        // not what protects the bench. Never name the source or an attacker.
        internal static string WhereStanding(Zone zone, Cell here, Cell fitting, bool hasBoundary)
        {
            if (CoversFromAbove(zone, here)) return "Overhead cover blocks dives where you stand.";
            if (Covers(zone, here)) return "Shade only. Dives can still reach you.";
            return hasBoundary || CanopyLine(zone, fitting) != null ? "Open sky above you." : null;
        }

        internal bool IntactCanopy()
            => !ParentEntity.HasEffect<BrokenEffect>() && !RepairablePart.BlocksFunction(ParentEntity)
                && ParentEntity.GetPart<DestructiblePart>() is not { Gone: true } and not { HP: <= 0 };

        // ── reader ──

        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 45;

        public string DescribeState(DescribeContext context)
            => Shading
                ? Radius==0 ? "This panel shades only the square beneath it." : "It shades the ground " + (Math.Min(Radius, MaxRadius) == 1 ? "under it and the cells around it" : "within " + Math.Min(Radius, MaxRadius) + " cells of it") + " from the glare, for whoever stands there." + (Shades(context) ? " You are standing in it." : "")
                : null;

        /// <summary>How the shade works and what it is for, from the live constants (the owner, 2026-11-21). It offers no verbs of its own: the kit rows carry the "right now" line.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            int reach = Math.Min(Radius, MaxRadius);
            bool standing = !PackableFixturePart.IsInertKit(ParentEntity) && ParentEntity?.SpatialZone != null;
            if(reach==0 && BuildingBlocks.Roofing(ParentEntity)!=BuildingBlocks.Roof.None)
            {
                guide.How.Add("Stand under this roof section to block a sky-sari’s dive. Adjacent sections give their own cover.");
                return;
            }
            guide.How.Add((standing ? "Stand under it: it shades" : "Set it down and stand under it: it shades") + " its own cell and the cells within " + reach + " of it.");
            guide.How.Add("An intact canopy blocks a sky-sari’s dive over the ground it covers. The bird can still approach on foot.");
            guide.Limits.Add("In the Beating at the Height of the day, bareheaded in the open you gain a stack of Parched every " + BeatingGlareSystem.ExposureTurnsPerStack + " turns, and under shade the count does not run. A hat or a roof does the same. Carried or taken up, it shades nothing.");
        }

        /// <summary>Whether the viewer (only the full reader passes one) stands within this one's reach: a plain geometric fact about where they are, so a reader can say the shade is theirs.</summary>
        bool Shades(DescribeContext context)
        {
            var zone = context.Zone ?? ParentEntity?.SpatialZone; if (context.Viewer == null || zone == null || ParentEntity == null) return false;
            var me = zone.GetEntityCell(ParentEntity); var you = zone.GetEntityCell(context.Viewer); if (me == null || you == null || me.Level != you.Level) return false;
            return Math.Max(Math.Abs(me.X - you.X), Math.Abs(me.Y - you.Y)) <= Math.Min(Radius, MaxRadius);
        }
    }
}
