using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace CavesOfOoo.Core
{
    /// One status per body, one clock per network. The first body is the
    /// anchor. Distance, removal and dispels sever strands permanently.
    public sealed class SharedWoundEffect : Effect
    {
        public const int Reach = 4, Turns = 4, MaxMembers = 5;
        public override string DisplayName => "shared wound";
        public override int GetEffectType() => TYPE_GENERAL | TYPE_NEGATIVE;
        public override bool CanApply(Entity target) => Primary != null && !target.HasEffect<SharedWoundEffect>();

        // Save only the identifier. The zone's small index and references are
        // rebuilt after the save graph is complete, without replaying a cast.
        public string PrimaryId;
        public Entity Primary { get; private set; }
        Zone indexed;

        public static event Action<Entity, Zone> Linked;
        public static event Action<Entity, Entity, Entity, Cell, Cell> Sending;
        public static event Action<Entity, Entity, Entity, int, Cell, Cell> Echoed;

        static int Distance(Cell a, Cell b) => Math.Max(Math.Abs(a.X-b.X), Math.Abs(a.Y-b.Y));

        // CombatIntentReadout uses the ground ray. The same disclosure
        // checks here have to resolve the actor's actual elevation.
        public static bool VisibleActor(Entity actor, Zone zone)
        {
            if (actor == null || zone == null || actor.SpatialZone != zone || string.IsNullOrWhiteSpace(actor.ID)
                || !actor.HasTag("Creature") || actor.GetStatValue("Hitpoints")<=0
                || CombatSystem.IsDeathHandled(actor)) return false;
            var at = zone.GetEntityCell(actor);
            var physical = actor.GetPart<PhysicsPart>();
            return at != null && at.ParentZone == zone && zone.GetCell(at.X,at.Y,at.Level) == at
                && at.ShowsOccupant(actor) && at.Objects.Contains(actor) && actor.GetPart<RenderPart>().ParentEntity == actor
                && physical?.ParentEntity == actor && physical.InInventory == null && physical.Equipped == null;
        }

        static bool Available(Entity actor, Entity caster, Zone zone) =>
            actor != caster && VisibleActor(actor,zone)
            && !actor.HasTag("Corpse") && !actor.HasEffect<SharedWoundEffect>();

        // Walk rings in a fixed order so the preview and the committed cast
        // pick the same neighbours even after a save or a change in draw order.
        public static void Preview(Entity caster, Entity primary, Zone zone, List<Entity> members)
        {
            members.Clear();
            if (zone == null || caster == null || caster.SpatialZone != zone ||
                !Available(primary,caster,zone)) return;
            var anchor = zone.GetEntityCell(primary);
            if (zone.GetEntityCell(caster) is not Cell origin || origin.Level != anchor.Level ||
                Distance(origin,anchor) > 6) return;
            members.Add(primary);
            for (int r=1; r<=Reach; r++)
            for (int dy=-r; dy<=r; dy++)
            for (int dx=-r; dx<=r; dx++)
            {
                if (Math.Max(Math.Abs(dx),Math.Abs(dy)) != r) continue;
                var cell = zone.GetCell(anchor.X+dx,anchor.Y+dy,anchor.Level);
                if (cell is not { IsVisible:true, Explored:true }) continue;
                foreach (var body in cell.Objects)
                {
                    if (!Available(body,caster,zone)) continue;
                    // Don't trace a filament through a wall or hidden ground.
                    bool clear = true;
                    for (int i=1;i<r;i++)
                    {
                        var via = zone.GetCell(anchor.X+(int)Math.Round(dx*i/(double)r),
                            anchor.Y+(int)Math.Round(dy*i/(double)r),anchor.Level);
                        if (via is not { IsVisible:true, Explored:true } ||
                            SpellTargeting.HasVisiblePreviewSolid(via,caster,false))
                        { clear = false; break; }
                    }
                    if (!clear) continue;
                    members.Add(body);
                    if (members.Count == MaxMembers) return;
                }
            }
        }

        public static bool CanLink(Entity caster, Entity primary, Zone zone)
        {
            using var pool = ListPool<Entity>.Get(out var bodies);
            Preview(caster,primary,zone,bodies);
            return bodies.Count >= 2;
        }

        public static bool TryLink(Entity caster, Entity primary, Zone zone)
        {
            using var pool = ListPool<Entity>.Get(out var bodies);
            Preview(caster,primary,zone,bodies);
            if (bodies.Count < 2) return false;
            var root = new SharedWoundEffect { Primary = primary, PrimaryId = primary.ID, Duration = Turns };
            if (!primary.ApplyEffect(root,caster,zone)) return false;
            for (int i=1; i<bodies.Count; i++)
            {
                if (root.indexed == null) return false;
                var other = bodies[i];
                if (!Available(other,caster,zone)) continue;
                other.ApplyEffect(new SharedWoundEffect
                    { Primary = primary, PrimaryId = primary.ID, Duration = Turns },caster,zone);
            }
            if (!root.HasBranch())
            {
                root.Cut();
                return false;
            }
            try { Linked?.Invoke(primary,zone); }
            catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
            return true;
        }

        public static void Collect(Zone zone, List<SharedWoundEffect> links)
        {
            links.Clear();
            if (zone?.WoundLinks is { Count: > 0 } active) links.AddRange(active);
        }

        public override void Applied(Entity target)
        {
            indexed = target.SpatialZone;
            (indexed.WoundLinks ??= new List<SharedWoundEffect>(MaxMembers)).Add(this);
        }

        public override void OnAfterLoad(SaveReader reader)
        {
            if (Owner?.SpatialZone is not Zone zone || string.IsNullOrEmpty(PrimaryId)) return;
            foreach (var actor in zone.GetReadOnlyEntities())
                if (actor.ID == PrimaryId && actor.GetEffect<SharedWoundEffect>()?.PrimaryId == PrimaryId)
                {
                    Primary = actor;
                    Applied(Owner);
                    return;
                }
        }

        bool HasBranch()
        {
            if (indexed == null) return false;
            foreach (var link in indexed.WoundLinks)
                if (link.Primary == Primary && link.Owner != Primary) return true;
            return false;
        }

        public override void OnTurnEnd(Entity target)
        {
            if (indexed == null) { Duration=0; return; }
            if (target != Primary) return;
            base.OnTurnEnd(target);
            foreach (var link in indexed.WoundLinks)
                if (link.Primary == Primary) link.Duration = Duration;
        }

        void Cut() => Owner?.GetPart<StatusEffectsPart>()?.RemoveEffect(this);

        public override void OnRemove(Entity target)
        {
            if (indexed == null) return;
            var links = indexed.WoundLinks;
            links.Remove(this);
            indexed = null;
            if (target == Primary)
            {
                // A branch can be removed by one of the cleanup callbacks.
                for (int i=links.Count-1; i>=0; i--)
                    if (i<links.Count && links[i].Primary == target) links[i].Cut();
            }
            else if (Primary?.GetEffect<SharedWoundEffect>() is { } root && !root.HasBranch())
                root.Cut();
        }

        internal static void Moved(Zone zone, Entity mover)
        {
            var links = zone.WoundLinks;
            for (int i=links.Count-1; i>=0; i--)
            {
                if (i>=links.Count) continue;
                var link = links[i];
                if (link.Primary != mover && link.Owner != mover) continue;
                var anchor = zone.GetEntityCell(link.Primary);
                var at = zone.GetEntityCell(link.Owner);
                if (anchor == null || at == null || anchor.Level != at.Level || Distance(anchor,at)>Reach)
                    link.Cut();
            }
        }

        // Called once on committed HP loss, before the original body can be
        // removed by death. Snapshot recipients because echoes can kill too.
        internal static void Share(Zone zone, Entity hit, Entity source, int amount)
        {
            if (zone.SharingWound || amount<=0 || hit.GetEffect<SharedWoundEffect>() is not { } wound ||
                wound.indexed != zone) return;
            var primary = wound.Primary;
            var start = zone.GetEntityCell(hit);
            using var pool = ListPool<SharedWoundEffect>.Get(out var recipients);
            foreach (var link in zone.WoundLinks)
                if (link.Primary == primary && link.Owner != hit && link.Owner != primary) recipients.Add(link);
            // A lethal echo on the anchor must not cancel the other branches.
            if (hit != primary && primary.GetEffect<SharedWoundEffect>() is { } root) recipients.Add(root);
            int share = Math.Max(1,(int)((amount*3L+5)/10));
            zone.SharingWound = true;
            try
            {
                foreach (var link in recipients)
                {
                    var other = link.Owner;
                    if (link.indexed != zone || other == null || other.GetStatValue("Hitpoints") <= 0) continue;
                    var end = zone.GetEntityCell(other);
                    if (end == null) continue;
                    try { Sending?.Invoke(primary,hit,other,start,end); }
                    catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
                    int actual = CombatSystem.ApplyDamageAndGetAmount(other,new Damage(share),source,zone,
                        lossText: CombatSystem.DamageLossText.ForSkill(source,other,zone,"shared wound"));
                    try { Echoed?.Invoke(primary,hit,other,actual,start,end); }
                    catch (Exception ex) { UnityEngine.Debug.LogException(ex); }
                }
            }
            finally { zone.SharingWound = false; }
        }
    }
}
