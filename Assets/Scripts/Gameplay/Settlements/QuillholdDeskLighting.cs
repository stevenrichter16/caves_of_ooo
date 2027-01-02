using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace CavesOfOoo.Core
{
    /// <summary>The copyists' saved supply keeps their two original work lamps lit.</summary>
    internal static class QuillholdDeskLighting
    {
        internal const string Condition = "Quillhold.DesksLit";
        private const string DeskBlueprint = "QuillholdCopyDesk";
        internal const int Radius = 3;
        internal const float Intensity = .65f;

        private sealed class DeskSites
        {
            internal readonly List<(int X, int Y)> Positions = new List<(int, int)>(2);

            internal DeskSites(OverworldZoneManager manager)
            {
                var plan = QuillholdCompositionPlan.Create(QuillholdCompositionPlan.ZoneID, manager.WorldSeed);
                var hall = plan.Rooms.Single(room => room.Role == "CopyHall");
                for (int y = hall.Y + 1; y < hall.Y + hall.Height - 1; y++)
                    for (int x = hall.X + 1; x < hall.X + hall.Width - 1; x++)
                        if (plan.ObjectAt(x, y) == DeskBlueprint) Positions.Add((x, y));
            }
        }

        private static readonly ConditionalWeakTable<OverworldZoneManager, DeskSites> Sites =
            new ConditionalWeakTable<OverworldZoneManager, DeskSites>();

        private static OverworldZoneManager Manager(Zone zone)
        {
            if (zone?.ZoneID != QuillholdCompositionPlan.ZoneID) return null;
            var manager = WorldLocationContext.For(zone);
            if (manager?.WorldMap == null || !manager.CachedZones.TryGetValue(zone.ZoneID, out var cached)
                || cached != zone || manager.WorldMap.GetBiome(14, 9) != BiomeType.Spread
                || !AreaCompositionScope.IsQuillholdSite(manager.WorldMap.GetPOI(14, 9))) return null;
            return manager;
        }

        private static bool Supplied(OverworldZoneManager manager)
            => manager.SettlementManager.HasExistingCondition(QuillholdCompositionPlan.ZoneID, Condition);

        private static Entity DeskAt(Zone zone, Cell cell)
        {
            if (cell?.IsInterior != true) return null;
            Entity desk = null;
            foreach (var owner in cell.Objects)
            {
                if (owner.BlueprintName != DeskBlueprint) continue;
                if (desk != null) return null;
                desk = owner;
            }
            return WorldResourceActions.Ground(desk, zone) && QuillholdCompositionBuilder.Valid(desk, DeskBlueprint)
                && !desk.HasPart<DraggedPart>() && desk.GetPart<RenderPart>().ParentEntity == desk
                && desk.GetPart<DestructiblePart>().ParentEntity == desk ? desk : null;
        }

        internal static (Cell Left, Cell Right) Sources(Zone zone)
        {
            var manager = Manager(zone);
            if (manager == null || !Supplied(manager)) return default;
            var sites = Sites.GetValue(manager, world => new DeskSites(world)).Positions;
            if (sites.Count != 2) return default;
            var left = zone.GetCell(sites[0].X, sites[0].Y);
            var right = zone.GetCell(sites[1].X, sites[1].Y);
            return (DeskAt(zone, left) != null ? left : null, DeskAt(zone, right) != null ? right : null);
        }

        internal static bool HasLitWick(Entity owner, Zone zone, Cell cell)
        {
            if (owner?.BlueprintName != DeskBlueprint || zone?.ZoneID != QuillholdCompositionPlan.ZoneID
                || cell == null || DeskAt(zone, cell) != owner) return false;
            var (left, right) = Sources(zone);
            return cell == left || cell == right;
        }

        internal static string Describe(Entity owner, Zone zone)
        {
            if (owner?.BlueprintName != DeskBlueprint) return null;
            var manager = Manager(zone);
            if (manager == null || zone.GetEntityCell(owner) is not Cell cell) return null;
            var positions = Sites.GetValue(manager, world => new DeskSites(world)).Positions;
            if (!positions.Contains((cell.X, cell.Y)) || DeskAt(zone, cell) != owner) return null;
            if (!Supplied(manager))
                return manager.SettlementManager.HasExistingCondition(zone.ZoneID, "Quillhold.ReportCollated")
                    ? "The desk lamp is out. The report is collated. The copyists still work by daylight."
                    : "The desk lamp is out. The scribe keeps the oil account.";

            // The lamp still lights the room when the desk is too wet or frozen to lend a flame.
            const string lit = "The desk lamp is lit. ";
            if (owner.HasEffect<FrozenEffect>()) return lit + "Let the desk thaw before borrowing a flame.";
            if (owner.GetEffect<WetEffect>()?.SuppressesIgnition == true)
                return lit + "Let the desk dry before borrowing a flame.";
            return lit + "Stand beside it. Equip one dry, unlit torch or wickrush candle with fuel, or set it nearby. "
                + "Choose Light from its item menu or, if equipped, from the desk.";
        }

        internal static float WorkFloorWeight(Zone zone, int x, int y)
        {
            if (zone?.ZoneID != QuillholdCompositionPlan.ZoneID || zone.GetCell(x, y) is not { IsInterior: true } cell
                || cell.IsWall()) return 0;
            var manager = Manager(zone);
            if (manager == null) return 0;
            // The real map still owns lamp light and area of effect. Keep
            // full response under the desk and its chairs. Ease the authored
            // marble out to its normal value before the last step of reach.
            int min = Radius * Radius + 1;
            foreach (var site in Sites.GetValue(manager, world => new DeskSites(world)).Positions)
            {
                int dx = x - site.X, dy = y - site.Y;
                min = System.Math.Min(min, dx * dx + dy * dy);
            }
            return min switch { 0 or 1 => 1, 2 => .72f, 4 => .38f, 5 => .22f, 8 => .07f, 9 => .04f, _ => 0 };
        }

        internal static void InvalidateActive(SettlementManager settlement, string zoneId)
        {
            var active = SettlementRuntime.ActiveZone;
            if (active?.ZoneID == zoneId && Manager(active)?.SettlementManager == settlement)
                SettlementRuntime.MarkZoneDirty();
        }
    }
}
