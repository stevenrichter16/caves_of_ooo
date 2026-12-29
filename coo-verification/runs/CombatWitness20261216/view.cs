        // An NPC's ability to locate its opponent says nothing about what the
        // traveler saw. Take one snapshot before the attack can cause a reply.
        internal readonly struct CombatView
        {
            public readonly string Source, Target;
            public readonly bool HiddenSource, HiddenTarget, WithholdResult;

            public CombatView(Entity actor, Entity target, Zone zone)
            {
                bool watching = actor?.HasTag("Player") != true && target?.HasTag("Player") != true
                    && HasTraveler(zone);
                bool unseenActor = watching && actor != null && !VisibleContact(actor, zone);
                bool unseenTarget = watching && target != null && !VisibleContact(target, zone);
                HiddenSource = unseenActor;
                HiddenTarget = unseenTarget;
                Source = unseenActor ? "something" : CombatName(actor, target, zone, out HiddenSource);
                Target = unseenTarget ? "something" : CombatName(target, actor, zone, out HiddenTarget);
                WithholdResult = unseenTarget;
            }
        }

        private static readonly List<Entity> Travelers = new List<Entity>(1);

        private static bool HasTraveler(Zone zone)
        {
            if (zone == null) return false;
            zone.GetEntitiesWithTagNonAlloc("Player", Travelers);
            bool present = false;
            foreach (var traveler in Travelers)
                if (traveler.HasTag("Player") && zone.GetEntityCell(traveler) != null) { present = true; break; }
            Travelers.Clear();
            if (present) return true;
            // A tag assigned after placement may not have entered the index.
            foreach (var entity in zone.GetReadOnlyEntities())
                if (entity.HasTag("Player")) return true;
            return false;
        }

        private static bool VisibleContact(Entity subject, Zone zone)
        {
            foreach (var cell in zone.GetOccupiedCells(subject))
                if (ThrowTrajectory.IsKnownOwner(cell, subject)) return true;
            return false;
        }

        internal static bool HiddenFromTraveler(Entity subject, Zone zone)
            => subject != null && !subject.HasTag("Player") && HasTraveler(zone) && !VisibleContact(subject, zone);

