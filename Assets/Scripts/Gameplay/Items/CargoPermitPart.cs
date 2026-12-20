using System;
using System.Linq;

namespace CavesOfOoo.Core
{
    [Flags]
    public enum CargoUse
    {
        Haul = 1, Open = 2, Deposit = 4, Withdraw = 8, Couple = 16, Refit = 32, Repair = 64
    }

    /// <summary>Optional authority on one piece of freight. This never authorizes a sale.
    /// A sponsor may restrict the named worker to a site and an absolute expiry.</summary>
    public sealed class CargoPermitPart : Part
    {
        public override string Name => "CargoPermit";
        public Entity Principal, Worker;
        public int Revision, Allowed, Expires;
        public string Site;

        public bool Assign(Entity by, Entity worker, CargoUse allowed, int expires, string site = null)
        {
            if (by == null || by != Principal || worker == null || expires <= WorldClock.CurrentTick
                || Revision == int.MaxValue || ParentEntity?.GetPart<CargoPermitPart>() != this) return false;
            Worker = worker;
            Allowed = (int)allowed;
            Expires = expires;
            Site = site;
            Revision++;
            return true;
        }

        public bool ChangeOwner(Entity by, Entity successor)
        {
            if (by == null || by != Principal || successor == null || Revision == int.MaxValue) return false;
            Principal = successor;
            Worker = null;
            Site = null;
            Allowed = Expires = 0;
            Revision++;
            return true;
        }

        public bool Revoke(Entity by) => ChangeOwner(by, Principal);
        public override bool HandleEvent(GameEvent e) => e.ID != "CanBeTraded";

        public static bool Allows(Entity host, Entity actor, CargoUse action)
        {
            if (host?.GetPart<CargoLeasePart>() is { } lease
                && ((action & (CargoUse.Refit | CargoUse.Couple | CargoUse.Deposit | CargoUse.Withdraw)) != 0
                    || (action & CargoUse.Haul) != 0 && lease.Worker != actor)) return false;
            return Granted(host, actor, action);
        }

        internal static bool Granted(Entity host, Entity actor, CargoUse action)
        {
            if (host == null) return false;
            var grant = host.GetPart<CargoPermitPart>();
            if (grant == null) return true;
            if (grant.ParentEntity != host || actor == null || grant.Principal == null
                || host.Parts.Count(p => p is CargoPermitPart) != 1) return false;
            if (actor == grant.Principal) return true;
            return actor == grant.Worker && (grant.Allowed & (int)action) == (int)action
                && WorldClock.CurrentTick < grant.Expires
                && (string.IsNullOrEmpty(grant.Site) || actor.SpatialZone?.ZoneID == grant.Site
                    && (host.SpatialZone == null || host.SpatialZone == actor.SpatialZone));
        }

        internal static Func<bool> Snapshot(Entity host)
        {
            var grant = host.GetPart<CargoPermitPart>();
            int revision = grant?.Revision ?? 0;
            return () => host.GetPart<CargoPermitPart>() == grant && (grant?.Revision ?? 0) == revision;
        }

        internal static bool CanHaul(Entity host, Entity actor)
        {
            if (!Allows(host, actor, CargoUse.Haul)) return false;
            var sled = host.GetPart<SledLoadPart>()?.Sled;
            return sled == null || !CargoSledSupport.Paired(host, sled) || Allows(sled, actor, CargoUse.Haul);
        }

        internal static bool MayEnter(Entity host, Entity actor, string zoneID)
        {
            var grant = host?.GetPart<CargoPermitPart>();
            return Allows(host, actor, CargoUse.Haul) && (grant == null || grant.Principal == actor
                || string.IsNullOrEmpty(grant.Site) || grant.Site == zoneID);
        }
    }
}
