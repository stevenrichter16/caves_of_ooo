using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// Each living section protects against one hit. Mask and Interrupted
    /// are saved so reloading preserves both the holes and the growth clock.
    public sealed class SaintsLaceEffect : Effect
    {
        public const int Turns = 8, Sections = 4, Capacity = 4, FullMask = (1 << Sections) - 1;
        public int Mask = FullMask;
        public bool Interrupted;
        public int Remaining => (Mask & 1) + ((Mask >> 1) & 1) + ((Mask >> 2) & 1) + ((Mask >> 3) & 1);

        public override string DisplayName => "Saint's Lace";
        public SaintsLaceEffect() { Duration = Turns; }
        public override bool CanApply(Entity target) => target != null && target.GetStatValue("Hitpoints") > 0
            && !target.HasEffect<SaintsLaceEffect>();
        public override bool OnStack(Effect incoming) => true;

        // Directions are clockwise from north. Broken also passes the amount
        // absorbed and the source, including on a completely blocked blow.
        public static event Action<Entity, Zone> Cast;
        public static event Action<Entity, Zone, int, int, Entity> Broken;
        public static event Action<Entity, Zone, int> Regrown;

        public override void Applied(Entity target)
        {
            try { Cast?.Invoke(target, target.SpatialZone); }
            catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
        }

        // The zone maintains this index across travel and save restoration.
        // Hydrating the art must never re-trigger the cast or refill a section.
        public static void Collect(Zone zone, List<SaintsLaceEffect> output)
        {
            output.Clear();
            if (zone == null) return;
            var owners = zone.GetReadOnlyEntitiesWithPart<StatusEffectsPart>();
            for (int i = 0; i < owners.Count; i++)
                if (owners[i].GetEffect<SaintsLaceEffect>() is { Duration: > 0, Mask: > 0 } lace)
                    output.Add(lace);
        }

        int Facing(Zone zone, Entity source)
        {
            if (zone == null || source == null || source == Owner) return 0;
            var origin = zone.GetEntityCell(source);
            var here = zone.GetEntityCell(Owner);
            if (origin == null || here == null || Owner.HasTag("Player") && !origin.ShowsOccupant(source)) return 0;
            int x = origin.X - here.X, y = origin.Y - here.Y;
            return Math.Abs(x) >= Math.Abs(y) ? (x > 0 ? 1 : 3) : (y > 0 ? 2 : 0);
        }

        internal bool Absorb(Damage damage, Entity source, Zone zone)
        {
            if (Duration <= 0 || (Mask & FullMask) == 0 || damage.Amount <= 0) return false;
            var target = Owner;
            zone = target.SpatialZone ?? zone;
            int section = Facing(zone, source);
            while ((Mask & (1 << section)) == 0) section = (section + 1) % Sections;
            int absorbed = Math.Min(Capacity, damage.Amount);
            damage.Amount -= absorbed;
            Mask &= ~(1 << section);
            Interrupted = true;
            if (Mask == 0) Duration = 0;

            string subject = target.HasTag("Player") ? "Your" : target.GetDisplayName() + "'s";
            MessageLog.AddObserved(target, subject + " lace absorbs " + absorbed + " damage."
                + (Mask == 0 ? " The last frond snaps." : ""));
            try { Broken?.Invoke(target, zone, section, absorbed, source); }
            catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
            if (Mask == 0) target.GetPart<StatusEffectsPart>()?.RemoveEffect(this);
            return true;
        }

        public override void OnTurnEnd(Entity target)
        {
            base.OnTurnEnd(target);
            // Hits between the owner's actions interrupt this interval. Wait
            // for a whole quiet interval before restoring a section.
            bool quiet = !Interrupted;
            Interrupted = false;
            if (!quiet || Duration <= 0 || Mask == FullMask) return;
            for (int i = 0; i < Sections; i++)
            {
                // A new fan must sprout from a surviving edge.
                int previous = (i + Sections - 1) % Sections;
                if ((Mask & (1 << i)) != 0 || (Mask & (1 << previous)) == 0) continue;
                Mask |= 1 << i;
                MessageLog.AddObserved(target, target.HasTag("Player") ? "A frond of your lace grows back."
                    : "A frond of lace grows back on " + target.GetDisplayName() + ".");
                try { Regrown?.Invoke(target, target.SpatialZone, i); }
                catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
                return;
            }
        }

        public override void OnRemove(Entity target)
        {
            if (Mask != 0 && target.HasTag("Player")) ReportRemoval("Your lace unravels.");
        }
    }
}
