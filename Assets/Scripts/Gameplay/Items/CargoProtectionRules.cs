using System.Linq;

namespace CavesOfOoo.Core
{
    public static class CargoProtectionRules
    {
        static bool Physical(Damage blow) => blow?.Attributes is { Count: > 0 }
            && blow.Attributes.All(a => a == "Bludgeoning" || a == "Cudgel");

        internal static int Guard(Entity host) => host?.GetPart<CargoFittingsPart>() is { Known: true } part
            && CargoSledSupport.Sound(host) ? part.Guard : 0;

        public static int Cover(Entity target, Damage blow)
        {
            if (target == null || blow?.Amount <= 0 || !Physical(blow)) return 0;
            int own = Guard(target);
            if (!target.HasPart<PublicCargoStoragePart>()) return own;
            var sled = target.GetPart<SledLoadPart>()?.Sled;
            return CargoSledSupport.Paired(target, sled) ? System.Math.Max(own, Guard(sled)) : own;
        }

        internal static bool Runners(Entity host) => CargoSledSupport.PlainSled(host)
            && host.GetPart<CargoFittingsPart>() is { Known: true, RunnerFault: false }
            && !host.HasPart<DestructiblePart>();

        internal static bool CanStrikeRunners(Entity host, Entity actor, Zone zone) => Runners(host)
            && actor != null && zone != null && WorldResourceActions.Ground(host, zone)
            && DestructionSystem.IsWithinStrikeReach(actor, host, zone)
            && (!actor.HasTag("Player") || WorldResourceActions.DisclosedGroundOccupant(host, zone, zone.GetEntityCell(host)));

        // Runners are a component fault, independent of HP and BrokenEffect.
        // A loose attack packet is never changed to reflect the guard.
        internal static void HitRunners(Entity host, Damage blow, Entity source, Zone zone)
        {
            if (!Physical(blow) || zone == null || !WorldResourceActions.Ground(host, zone)) return;
            var part = host.GetPart<CargoFittingsPart>();
            var at = zone.GetEntityCell(host);
            var e = GameEvent.New("TakeDamage");
            e.SetParameter("Target", (object)host);
            e.SetParameter("Source", (object)source);
            e.SetParameter("Amount", blow.Amount);
            e.SetParameter("Damage", (object)blow);
            if (!host.FireEventAndRelease(e) || !Runners(host) || part != host.GetPart<CargoFittingsPart>()
                || zone.GetEntityCell(host) != at || !Physical(blow) || blow.Amount - Cover(host, blow) < 6) return;
            part.RunnerFault = true;
            if (part.RunnerRevision < int.MaxValue) part.RunnerRevision++;
            DragSystem.ValidateEntity(host.GetPart<CargoSledPart>().Load, zone);
            if (source?.HasTag("Player") == true) MessageLog.Add("The sled runners snap.");
        }
    }
}
