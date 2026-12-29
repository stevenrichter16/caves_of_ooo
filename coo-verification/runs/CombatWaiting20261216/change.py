from pathlib import Path
d=Path(__file__).parent
p=list(map(Path,(d/'owned').read_text().splitlines()))
def edit(i,a,b):
 f=p[i];s=f.read_text();assert s.count(a)==1,(i,a);f.write_text(s.replace(a,b))
def before(i,a,b):edit(i,a,b+a)
before(2,'''        /// <summary>
        /// Return false to prevent the entity from moving (separate from''','''        /// <summary>Read-only movement restraint. Use this to distinguish an
        /// action in place from a walk, without rolling an escape attempt.</summary>
        public virtual bool HoldsInPlace(Entity target) => false;

''')
before(3,'''        public T GetEffect<T>() where T : Effect''','''        internal bool CanActWhileHeld()
        {
            for (int i = 0; i < _effects.Count; i++)
                if (_effects[i].HoldsInPlace(ParentEntity)) return !IsActionBlocked();
            return false;
        }

''')
edit(3,'''if (_effects[i] is RootedEffect root && ParentEntity.HasTag("Player"))''','''if (_effects[i] is RootedEffect root && ParentEntity.HasTag("Player") && !IsActionBlocked())''')
edit(4,'''        public override bool AllowMovement(Entity target) => false;''','''        public override bool HoldsInPlace(Entity target) => true;
        public override bool AllowMovement(Entity target) => false;''')
edit(4,'''            if (target.HasTag("Player")) ExplainHold();''','''            if (target.HasTag("Player"))
            {
                if (target.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true) ExplainHold();
            }''')
edit(4,'You can still use an item or wait.', 'Failed steps are free. You can attack an adjacent foe, use an item or wait.')
before(5,'''        public override bool AllowMovement(Entity target)''','''        public override bool HoldsInPlace(Entity target) => !Broken && Holds(target, out _);

''')
edit(6,'''                    return "Rooted - held in place" + ForTurns(rt.Duration) + ".";''','''                    return "Rooted" + ForTurns(rt.Duration) + " - cannot walk. Adjacent attacks still work.";
                case GrappledEffect:
                    return "Held - moving tests Strength once per turn. Adjacent attacks do not use that attempt.";''')
edit(6,'''            return duration > 0 ? " for " + duration + " turns" : "";''','''            return duration > 0 ? " for " + duration + (duration == 1 ? " turn" : " turns") : "";''')
edit(7,'''            { "stops", "stop" }, { "smolders", "smolder" },''','''            { "stops", "stop" }, { "smolders", "smolder" }, { "catches", "catch" }, { "breaks", "break" },''')
f=p[1];s=f.read_text();a=s.index('        private bool CheckCellBeforeMove(');b=s.index('            for (int i = 0;',a);c=s.index('                if (!isSolid) continue;',b);e=s.index('                // LK.3:',c)
assert s.endswith('            return true;\n        }\n    }\n}\n')
f.write_text(s[:a]+'''        // Same physical contact for walking and a stationary response.
        // Inspection alone must never open or unlock the obstruction.
        internal Entity FirstBlocker(Cell targetCell, out bool authored)
        {
            var owner = MorrowfastSceneRuntime.BlockingOwner(targetCell, ParentEntity);
            authored = owner != null;
            if (authored) return owner;

'''+s[b:c]+'''                if (isSolid) return other;
            }
            return null;
        }

        private bool CheckCellBeforeMove(GameEvent e, Cell targetCell)
        {
            var other = FirstBlocker(targetCell, out bool authored);
            if (other == null) return true;

            // An unlock uses the turn and leaves movement for the next step.
            if (!authored && other.GetPart<LockPart>() is LockPart lockPart && lockPart.IsLocked)
            {
                var otherPhysics = other.GetPart<PhysicsPart>();
                var attempt = GameEvent.New("AttemptUnlock");
                attempt.SetParameter("Actor", (object)e.GetParameter<Entity>("Actor"));
                other.FireEventAndRelease(attempt);
                if (!lockPart.IsLocked)
                {
                    if (otherPhysics != null) otherPhysics.Solid = false;
                    e.SetParameter("ActionPerformed", true);
                    ZoneRenderHooks.MarkFullDirty("Door.Unlocked");
                }
            }
            e.SetParameter("Blocked", true);
            e.SetParameter("BlockedBy", (object)other);
            return false;
        }
    }
}
''')
before(0,'''        // Shared by keyboard movement and the controller's explicit RT step.''','''        // A held player cannot walk into a foe. Resolve a visible, stationary
        // bump before BeforeMove can veto the step or roll to escape a grip.
        private Entity HeldContact(Cell origin, int dx, int dy)
        {
            if (origin == null || Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1
                || PlayerEntity.GetPart<StatusEffectsPart>()?.CanActWhileHeld() != true
                || !WorldResourceActions.ActorCurrent(PlayerEntity, CurrentZone)) return null;

            var physics = PlayerEntity.GetPart<PhysicsPart>();
            foreach (var cell in CurrentZone.GetOccupiedCells(PlayerEntity, origin.X + dx, origin.Y + dy))
            {
                if (cell == null) return null;
                var other = physics.FirstBlocker(cell, out bool authored);
                if (other == null) continue;
                // Never search behind a wall or choose a different nearby opponent.
                if (authored || !other.HasTag("Creature") || other.GetPart<LockPart>()?.IsLocked == true
                    || !WorldResourceActions.DisclosedGroundOccupant(other, CurrentZone, cell)
                    || other.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(other)
                    || SpatialQuery.Distance(CurrentZone, PlayerEntity, other) != 1) return null;
                return other;
            }
            return null;
        }

        private bool TryBumpAttack(Entity other)
        {
            if (other == null || !other.HasTag("Creature")) return false;
            // Current enforcement permits self-defense without permanent hostility.
            if (!FactionManager.IsHostile(PlayerEntity, other)
                && other.GetPart<SpreadTerritoryPart>()?.IsEnforcingAgainst(PlayerEntity, CurrentZone) != true)
                return false;
            CombatSystem.PerformMeleeAttack(PlayerEntity, other, CurrentZone, _combatRng);
            EndTurnAndProcess();
            return true;
        }

''')
before(0,'''                int beforeStep = MessageLog.NextSerialValue;''','''                if (TryBumpAttack(HeldContact(oldCell, dx, dy))) return;

''')
f=p[0];s=f.read_text();a=s.index('                else if (blockedBy != null && blockedBy.HasTag("Creature")');b=s.index('                else if (DestructionSystem.IsBreakable(blockedBy))',a)
f.write_text(s[:a]+'''                else if (TryBumpAttack(blockedBy)) return;
'''+s[b:])
