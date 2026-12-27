using System;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>Physical evaluation only. Permission and disclosure belong to the holder.</summary>
    public readonly struct CargoCapacity
    {
        public readonly int Limit, Used, Gross, FreeEntries, GripRequired;
        public readonly bool Valid, CanHaul;

        public bool Fits => Valid && Used <= Limit && FreeEntries >= 0;
        internal CargoCapacity(int limit, int used, int gross, int freeEntries, int grip, Entity hauler)
        {
            Valid = true;
            Limit = limit;
            Used = used;
            Gross = gross;
            FreeEntries = freeEntries;
            GripRequired = DragRules.RequiredStrength(gross, grip);
            CanHaul = hauler != null && hauler.GetStatValue("Strength", 0) >= GripRequired;
        }
    }

    public static class CargoCapacityRules
    {
        internal static int Limit(Entity host, bool supported = true)
        {
            if (host?.HasPart<PublicCargoStoragePart>() != true || host.HasPart<CargoWreckPart>()) return -1;
            return LimitWith(host, supported && CargoSledSupport.Paired(host, host.GetPart<SledLoadPart>()?.Sled)
                ? host.GetPart<SledLoadPart>().Sled : null);
        }

        internal static bool Safe(Entity host, Entity support = null, bool project = false)
        {
            if (host?.HasPart<PublicCargoStoragePart>() != true) return true;
            var state = Measure(host, null);
            return state.Valid && state.FreeEntries >= 0 && state.Used <= (project ? LimitWith(host, support) : state.Limit);
        }

        static int LimitWith(Entity host, Entity sled)
        {
            int own = CargoFittingsPart.FrameOf(host);
            return LimitForFrame(host, Math.Max(own, CargoFittingsPart.FrameOf(sled)));
        }

        internal const int FrameStep = 12;
        internal static int LimitForFrame(Entity host, int best)
        {
            var profile = host.GetPart<CargoProfilePart>();
            if (profile != null && (!profile.Valid || host.Parts.Count(p => p is CargoProfilePart) != 1)) return -1;
            int maximum = profile?.MaxPayload ?? 48;
            int baseline = profile?.BasePayload ?? PublicCargoStoragePart.CargoLimit;
            return Math.Min(maximum, baseline + best * FrameStep);
        }

        internal static bool Admits(ContainerPart box, Entity item, Entity actor, bool merge)
        {
            var host = box.ParentEntity;
            if (CargoFittingsPart.Installed(item) || item?.HasPart<CargoPermitPart>() == true) return false;
            if (host?.HasPart<PublicCargoStoragePart>() != true) return true;
            // Generation stocks the bare shell before enrolling an upgraded host.
            // All later writers require a real actor through the storage command.
            if (host.HasPart<CargoWreckPart>() || actor == null && (host.HasPart<CargoFittingsPart>() || host.HasPart<CargoPermitPart>())) return false;
            return host.GetPart<ContainerPart>() == box && !box.IsLocked && !LocalPorterReservationPart.Blocks(host)
                && !DragSystem.IsBeingDragged(host) && PublicCargoStoragePart.LooseGoods(item)
                && CargoPermitPart.Allows(host, actor, CargoUse.Deposit)
                && Measure(host, actor, item, merge).Fits;
        }

        // Do not expose an undisclosed container's packed weight through a preview.
        public static CargoCapacity Inspect(Entity host, Entity actor, Entity incoming = null)
        {
            if (host?.GetPart<ContainerPart>() is not { IsLocked: false } || host.HasPart<GuestLockerPart>()
                || !CargoPermitPart.Allows(host, actor, CargoUse.Open)
                || actor == null || actor.SpatialZone == null || actor.SpatialZone != host.SpatialZone
                || actor.HasTag("Player") && !WorldResourceActions.DisclosedGroundOccupant(host, host.SpatialZone,
                    host.SpatialZone.GetEntityCell(host))) return default;
            return Measure(host, actor, incoming);
        }

        // Forecast the entire stack before mutating even the first merge destination.
        internal static CargoCapacity Measure(Entity host, Entity actor, Entity incoming = null, bool merge = true)
        {
            int limit = Limit(host);
            if (limit < 0 || host.GetPart<ContainerPart>() is not { Contents: { } goods } box
                || box.ParentEntity != host || box.MaxItems < 1 || host.HasPart<StackerPart>()
                || host.GetPart<ContainerLoadPart>() is not { } load
                || host.GetPart<HandlingPart>() is not { Weight: > 0 } handling
                || host.Parts.Count(p => p is ContainerPart) != 1
                || host.Parts.Count(p => p is ContainerLoadPart) != 1
                || goods.Any(item => !ValidLot(item) || item.HasPart<ContainerPart>())) return default;

            int payload = load.Weight(0);
            if (payload == int.MaxValue) return default;
            int gross = HandlingService.GetWeight(host);
            if (gross == int.MaxValue) return default;
            int entries = box.MaxItems - goods.Count;
            if (incoming != null)
            {
                if (!ValidLot(incoming) || incoming.HasPart<ContainerPart>() || incoming.ID == host.ID
                    || goods.Any(item => item.ID == incoming.ID) || incoming.ID == host.GetPart<SledLoadPart>()?.Sled?.ID)
                    return default;
                int count = incoming.GetPart<StackerPart>()?.StackCount ?? 1;
                int unit = HandlingService.GetWeight(incoming);
                long weight = (long)count * unit;
                if (weight < 0 || weight >= int.MaxValue - gross) return default;
                payload += (int)weight;
                gross += (int)weight;

                if (merge && incoming.HasPart<StackerPart>())
                {
                    foreach (var existing in goods)
                    {
                        var stack = existing.GetPart<StackerPart>();
                        if (stack == null || stack.StackCount == stack.MaxStack || !stack.CanStackWith(incoming)) continue;
                        if (HandlingService.GetWeight(existing) != unit || MaterialProcessService.IsProtected(existing)
                            || MaterialProcessService.IsProtected(incoming) || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(existing)
                            || ContainedLiquidSourcePart.IsRecoveryCustodyProtected(incoming)) return default;
                        count -= Math.Min(count, stack.MaxStack - stack.StackCount);
                        if (count == 0) break;
                    }
                }
                if (count > 0) entries--;
            }
            return new CargoCapacity(limit, payload, gross, entries, handling.MinLiftStrength, actor);
        }

        static bool ValidLot(Entity item)
        {
            if (string.IsNullOrEmpty(item?.ID) || item.GetPart<PhysicsPart>() is not { Weight: >= 0 } physics
                || physics.ParentEntity != item || item.HasPart<SledLoadPart>()) return false;
            var stack = item.GetPart<StackerPart>();
            return stack == null || stack.ParentEntity == item && stack.StackCount > 0 && stack.StackCount <= stack.MaxStack;
        }
    }
}
