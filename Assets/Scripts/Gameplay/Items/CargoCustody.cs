using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    // The original holder stays at the real site of a blocked spill. Reusing its
    // access policy, references and contents also preserves any outstanding grant.
    public sealed class CargoWreckPart : Part
    {
        public override string Name => "CargoWreck";
        public override bool HandleEvent(GameEvent e) => e.ID != "CanBeTraded";
    }

    // A landing is retained until the lot leaves the ground in real custody.
    public sealed class CargoGroundLotPart : Part
    {
        public override string Name => "CargoGroundLot";
    }

    internal static class CargoCustody
    {
        internal static bool Retains(Zone zone)
        {
            foreach (var item in zone.GetReadOnlyEntities())
            {
                if (item.HasPart<CargoWreckPart>() || item.HasPart<CargoGroundLotPart>() || item.HasPart<CommercialLotPart>()
                    || item.HasPart<PublicCargoStoragePart>() || item.HasPart<CargoPermitPart>()
                    || item.HasPart<CargoSledPart>() || item.HasPart<CargoFittingsPart>()) return true;
                var pack = item.GetPart<InventoryPart>();
                if (pack != null && !item.HasTag("Player") && pack.Objects.Any(entry =>
                    entry?.HasPart<CargoPermitPart>() == true || entry?.HasPart<CargoFittingsPart>() == true
                    || entry?.HasPart<CommercialLotPart>() == true)) return true;
            }
            return false;
        }

        internal static bool Observed(Entity host, Zone zone)
            => !host.HasPart<PublicCargoStoragePart>() || zone != null && MessageLog.CanObserve(host)
                && zone.GetReadOnlyEntities().Any(actor => actor.HasTag("Player"));

        internal static void MarkLanding(Entity item)
        {
            if (!item.HasPart<CargoGroundLotPart>() && !item.HasPart<CommercialLotPart>()) item.AddPart(new CargoGroundLotPart());
        }

        internal static void ClearLanding(Entity item)
        {
            if (item.SpatialZone == null && item.GetPart<CargoGroundLotPart>() is { } landed)
                item.RemovePart(landed);
        }

        internal static bool RetainBlocked(Entity host, Zone zone)
        {
            if (!host.HasPart<PublicCargoStoragePart>() || zone == null || zone.GetEntityCell(host) == null
                || host.GetPart<ContainerPart>()?.Contents?.Count is not > 0) return false;
            if (!host.HasPart<CargoWreckPart>()) host.AddPart(new CargoWreckPart());
            if (host.GetPart<PhysicsPart>() is { } physical) physical.Solid = false;
            if (host.GetPart<RenderPart>() is { } render) render.DisplayName = "wrecked cargo box";
            if (host.GetPart<CargoFittingsPart>() is { } fittings) host.RemovePart(fittings);
            return true;
        }

        internal static void ClearWreckWhenEmpty(Entity host, Zone zone, InventoryTransaction tx)
        {
            if (!host.HasPart<CargoWreckPart>()) return;
            tx.AfterCommit(() =>
            {
                if (host.SpatialZone == zone && host.HasPart<CargoWreckPart>()
                    && host.GetPart<ContainerPart>()?.Contents?.Count == 0) zone.RemoveEntity(host);
            });
        }
    }
}
