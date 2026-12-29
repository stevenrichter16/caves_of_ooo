from pathlib import Path
import sys
p,se,desc=map(Path,sys.argv[1:])
s=p.read_text().replace('the grappler dies, leaves, or is no longer adjacent\n    /// (checked each turn start).', 'the grappler dies, loses the ability to act, or loses contact.')
i=s.index('        bool Holds(');j=s.index('        public override bool OnStack',i)
s=s[:i]+'''        // A haul advances two bodies in order. Only this pair may temporarily
        // separate between those moves. No transient movement state is saved.
        [NonSerialized] internal bool Hauling;

        internal static bool CanHold(Entity holder, Entity bearer)
            => holder?.SpatialZone != null && holder.SpatialZone == bearer?.SpatialZone
                && holder.GetStatValue("Hitpoints") > 0 && !CombatSystem.IsDeathHandled(holder)
                && holder.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        bool Holds(Entity bearer, Entity holder)
            => CanHold(holder, bearer) && (Hauling || SpatialQuery.Distance(bearer.SpatialZone, bearer, holder) == 1);

        internal void CheckContact(Entity bearer, Entity holder)
        {
            if (!Broken && !Holds(bearer, holder)) Release(bearer);
        }

        internal void Release(Entity bearer, bool duringMoveCheck = false, bool escaped = false)
        {
            if (Broken) return;
            Broken = true;
            Duration = 0;
            if (!CombatSystem.IsDeathHandled(bearer))
            {
                if (escaped)
                    MessageLog.AddObserved(bearer, bearer.HasTag("Player") ? "You tear free of the grip." : bearer.GetDisplayName() + " tears free.");
                else ReportFreedom(bearer);
            }
            // BeforeMove is iterating this list. The ordinary end-turn sweep
            // handles that path. Elsewhere remove the stale status immediately.
            if (!duringMoveCheck) bearer.GetPart<StatusEffectsPart>()?.RemoveEffect(this);
        }

        public override void OnApply(Entity target)
        {
            var holder = FindGrappler(target);
            string who = MessageLog.CanObserve(holder) ? MessageLog.CombatName(holder, target, target.SpatialZone) : "Something";
            ReportObservedOnset(target, who + (target.HasTag("Player") ? " seizes you!" : " seizes " + target.GetDisplayName() + "!"));
        }

        void ReportFreedom(Entity target)
            => ReportObservedRemoval(target, target.HasTag("Player") ? "You are free of the grip." : target.GetDisplayName() + " is free of the grip.");

        public override void OnRemove(Entity target)
        {
            if (!Broken) ReportFreedom(target);
        }

        public override bool HoldsInPlace(Entity target) => !Broken && Holds(target, FindGrappler(target));

        public override bool AllowMovement(Entity target)
        {
            if (Broken) return true;
            var grappler = FindGrappler(target);
            if (!Holds(target, grappler)) { Release(target, duringMoveCheck: true); return true; }
            int tick = WorldClock.CurrentTick;
            if (LastAttemptTick == tick) return false;
            LastAttemptTick = tick;
            int mine = Rng.Next(1, 21) + StatUtils.GetModifier(target, "Strength");
            int theirs = 10 + StatUtils.GetModifier(grappler, "Strength");
            if (mine > theirs)
            {
                Record("GrappleBroken", target, grappler, mine, theirs);
                Release(target, duringMoveCheck: true, escaped: true);
                return true;
            }
            Record("GrippedFast", target, grappler, mine, theirs);
            MessageLog.AddObserved(target, target.HasTag("Player")
                ? "You're still held. You can attack now or try moving next turn."
                : target.GetDisplayName() + " strains against the grip.");
            return false;
        }

        public override void OnTurnStart(Entity target)
        {
            if (Broken) return;
            var grappler = FindGrappler(target);
            CheckContact(target, grappler);
            if (Broken || SqueezeDamage <= 0) return;
            Record("Squeezed", target, grappler, SqueezeDamage, 0);
            ApplyPeriodicDamage(target, new Damage(SqueezeDamage), grappler, target.SpatialZone, "constriction");
        }

        internal void Drown(Entity target, Entity holder, int amount)
            => ApplyPeriodicDamage(target, new Damage(amount), holder, target.SpatialZone, "drowning");

'''+s[j:]
p.write_text(s)
s=se.read_text().replace('                PlayerSeatService.AfterMovement(ParentEntity);','''                var hold = GetEffect<GrappledEffect>();
                hold?.CheckContact(ParentEntity, hold.FindGrappler(ParentEntity));
                PlayerSeatService.AfterMovement(ParentEntity);''')
s=s.replace('                    MessageLog.AddObserved(ParentEntity, subject + _effects[i].DisplayName + " and cannot act!");','''                    MessageLog.AddObserved(ParentEntity, subject + _effects[i].DisplayName + " and cannot act!");
                    // A one-turn disable may expire before the victim acts.
                    ParentEntity.GetPart<GrapplePart>()?.ReleaseHolds();''')
se.write_text(s)
s=desc.read_text().replace('''                case GrappledEffect:
                    return "Held - moving tests Strength once per turn. Adjacent attacks do not use that attempt.";''','''                case GrappledEffect grip:
                    return "Held - moving tests Strength once per turn. Adjacent attacks do not use that attempt."
                        + (grip.SqueezeDamage > 0 ? " The grip squeezes you each turn." : "")
                        + " Push the holder out of reach or stop it from acting to break free.";''')
desc.write_text(s)
