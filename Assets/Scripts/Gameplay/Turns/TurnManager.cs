using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Energy-based turn system faithful to Qud's design.
    ///
    /// Each entity has a Speed stat (default 100). Every tick, each entity gains
    /// energy equal to its Speed. When energy reaches the threshold (1000), the
    /// entity gets to take an action. Faster entities act more often.
    ///
    /// Qud's actual formula: entities gain Speed energy per tick, act at 1000.
    /// Speed 100 = normal. Speed 200 = twice as fast. Speed 50 = half speed.
    /// </summary>
    public partial class TurnManager
    {
        public const int ActionThreshold = 1000;
        public const int DefaultSpeed = 100;

        /// <summary>
        /// Visual divider line emitted to the message log when an actor's turn
        /// produces any new messages. Snapshot of <c>MessageLog.Count</c> is
        /// taken when <see cref="CurrentActor"/> is assigned (i.e. turn start),
        /// and re-compared at end of <see cref="EndTurn"/> — divider fires only
        /// if anything was logged across the whole turn (action + status-effect
        /// ticks + end-of-turn cleanup). Silent turns don't produce dividers,
        /// so the log doesn't fill with consecutive blank dividers.
        /// Width chosen to match a typical in-game message-panel column on the
        /// 80×25 CP437 tilemap. Uses CP437 codepoint 0xCD (the box-drawing
        /// double-horizontal "═" glyph) directly so the sidebar's narrow-text
        /// tileset can render it as a real glyph. Earlier this string used
        /// the Unicode equivalent U+2550, which falls outside the 0–255
        /// CP437 cache and caused every divider char to fall back to the
        /// '?' tile after triggering a 2ms atlas rebuild — sidebar render
        /// stuttered ~200ms per combat turn until that miss path was fixed.
        /// </summary>
        private const string TURN_DIVIDER = "\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD\xCD";

        /// <summary>
        /// MessageLog.Count snapshot taken at the start of the current actor's
        /// turn. Compared against MessageLog.Count at the end of EndTurn() to
        /// decide whether to emit the per-turn divider line. Reset when
        /// CurrentActor changes.
        /// </summary>
        private int _turnStartMessageCount;

        /// <summary>
        /// The singleton world entity to receive TickEnd events. Set by GameBootstrap.
        /// </summary>
        public static Entity World;

        /// <summary>
        /// All entities participating in the turn order.
        /// </summary>
        private List<TurnEntry> _entries = new List<TurnEntry>();

        /// <summary>
        /// The entity currently taking a turn (null between turns).
        /// </summary>
        public Entity CurrentActor { get; private set; }

        /// <summary>
        /// Process-wide reference to the active <see cref="TurnManager"/> for
        /// systems that need to query the current actor without an instance
        /// hand-off (notably <see cref="StatusEffectsPart"/>'s mid-action
        /// effect-application path).
        ///
        /// Set in the constructor, cleared by GameBootstrap on teardown so a
        /// new game session doesn't read a stale reference. Tests can also
        /// instantiate <c>new TurnManager()</c> freely — the most recent
        /// instance wins, which mirrors production where exactly one
        /// TurnManager exists per running game.
        /// </summary>
        public static TurnManager Active { get; private set; }

        /// <summary>
        /// Total ticks elapsed.
        /// </summary>
        public int TickCount { get; private set; }

        // The last tick played on the original calendar. This never advances.
        internal int LongDayStartTick { get; set; }

        /// <summary>
        /// True if we're waiting for the current actor to choose an action.
        /// </summary>
        public bool WaitingForInput { get; private set; }

        // A sustained action block yields before BeginTakeAction. That is different
        // from an open turn that acquired a status during a paid action.
        private bool _waitingBeforeBlockedBegin;

        internal bool TryResumeBlockedInput(Entity actor)
        {
            if (!_waitingBeforeBlockedBegin || !WaitingForInput || actor == null
                || CurrentActor != actor || !IsRegistered(actor) || GetEnergy(actor) < ActionThreshold)
                return false;

            _waitingBeforeBlockedBegin = false;
            WaitingForInput = false;
            return true;
        }

        // Older saves have no separate phase bit. Only a settled action block at
        // an input boundary can represent this yield. Entity bodies and hooks must
        // be restored before querying effects or tags.
        internal void ReconcileLoadedInput()
        {
            _waitingBeforeBlockedBegin = false;
            if (!WaitingForInput || CurrentActor == null || !CurrentActor.HasTag("Player")
                || !IsRegistered(CurrentActor) || GetEnergy(CurrentActor) < ActionThreshold) return;
            var effects = CurrentActor.GetPart<StatusEffectsPart>()?.GetAllEffects();
            if (effects == null) return;
            foreach (var effect in effects)
                if (!effect.JustApplied && !effect.AllowAction(CurrentActor))
                {
                    _waitingBeforeBlockedBegin = true;
                    return;
                }
        }

        /// <summary>
        /// BETA AUDIT 🔴 recovery hatch — if an exception escapes the
        /// turn pipeline mid-processing, WaitingForInput is stuck
        /// false and ALL input dies silently (the audit's #1 finding:
        /// every latent turn-loop bug amplified into a session-killing
        /// freeze). InputHandler's catch calls this so a buggy NPC
        /// turn costs one turn, not the session.
        /// </summary>
        public void ForceYieldToPlayer()
        {
            _waitingBeforeBlockedBegin = false;
            WaitingForInput = true;
        }

        private class TurnEntry
        {
            public Entity Entity;
            public int Energy;
        }

        public struct SavedTurnEntry
        {
            public Entity Entity;
            public int Energy;
        }

        /// <summary>
        /// Construct a new TurnManager and register it as the process-wide
        /// <see cref="Active"/> instance. Mirroring Qud's "one game loop"
        /// shape: only one TurnManager runs at a time, and effect
        /// application paths can query the current actor through the static
        /// without threading the instance through every call site.
        /// </summary>
        public TurnManager() : this(activate: true) { }

        /// <summary>Load candidates remain unpublished until their session validates.</summary>
        internal TurnManager(bool activate)
        {
            if (activate) Activate();
        }

        internal void Activate() => Active = this;

        /// <summary>
        /// Register an entity to participate in turns.
        /// </summary>
        public void AddEntity(Entity entity)
        {
            if (entity == null) return;
            if (FindEntry(entity) != null) return;
            if (entity.GetPart<JourneyPart>() is { Enrolled: true } journey)
            {
                AdmitJourney(entity, journey);
                return;
            }
            _entries.Add(new TurnEntry { Entity = entity, Energy = 0 });
        }

        /// <summary>
        /// Remove an entity from the turn order (e.g., on death).
        /// </summary>
        public void RemoveEntity(Entity entity)
        {
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                if (_entries[i].Entity == entity)
                {
                    _entries.RemoveAt(i);
                    break;
                }
            }
        }

        /// <summary>
        /// True if <paramref name="entity"/> is registered in the turn
        /// queue. Used by tests + diag tooling to probe queue
        /// membership without exposing the underlying entry list.
        /// Pinned by the May-2026 cold-eye-review fix that adds
        /// <see cref="RemoveEntity"/> calls from
        /// <see cref="CombatSystem.HandleDeath"/> — needed a way to
        /// assert "yes, the dead creature is no longer scheduled."
        /// </summary>
        public bool IsRegistered(Entity entity)
        {
            return FindEntry(entity) != null;
        }

        /// <summary>
        /// Get the speed of an entity (from its Speed stat, or default).
        /// </summary>
        public int GetSpeed(Entity entity)
        {
            return entity.GetStatValue("Speed", DefaultSpeed);
        }

        /// <summary>
        /// Get the current energy of an entity.
        /// </summary>
        public int GetEnergy(Entity entity)
        {
            var entry = FindEntry(entity);
            return entry?.Energy ?? 0;
        }

        /// <summary>
        /// Advance the simulation by one tick. All entities gain energy equal to
        /// their Speed. Returns the first entity that has enough energy to act,
        /// or null if no one is ready (shouldn't happen with standard speeds).
        /// </summary>
        public Entity Tick()
        {
            using (PerformanceMarkers.Turns.Tick.Auto())
            {
                if (advancingWork) return null;
                TickCount++;

                // Grant energy to all entities. Saturating add — an
                // extreme Speed value (buffs stacking, a malformed
                // blueprint, or literally int.MaxValue) must not silently
                // WRAP the accumulator negative via plain int overflow.
                // A wrapped-negative Energy value falls below
                // ActionThreshold and skips that entity's turn on the very
                // next tick, then wraps back positive the tick after —
                // entities alternate acting/not-acting every other tick
                // instead of acting every tick as their Speed implies.
                for (int i = 0; i < _entries.Count; i++)
                {
                    // Reconcile current physical hauling support before Speed
                    // grants energy. Pure GetSpeed queries remain side-effect free.
                    var entity = _entries[i].Entity;
                    if (entity.HasPart<DragPart>()) DragSystem.ValidateLink(entity, entity.SpatialZone);
                    int speed = GetSpeed(_entries[i].Entity);
                    _entries[i].Energy = SaturatingAdd(_entries[i].Energy, speed);
                }

                // Registered travelers already received their grant. Only
                // dormant workers need a separate opportunity on a normal tick.
                AdvanceScheduledWork(skipping: false);
                return FindNextActor();
            }
        }

        /// <summary>
        /// Advance the global clock by <paramref name="additionalTicks"/>
        /// without assigning tactical player actions. Explicitly scheduled
        /// work continues during elapsed time, for example when the
        /// player taking a single step on the world-map zone represents
        /// many in-world ticks of long-distance travel. Mirrors Qud's
        /// <c>Game.TimeTicks += N</c> pattern (TerrainTravel.cs:222-264)
        /// where each parasang step burns ticks without spawning per-tick
        /// NPC actions.
        ///
        /// <para>Negative or zero values are no-ops.</para>
        /// </summary>
        public void AdvanceClock(int additionalTicks)
        {
            if (additionalTicks <= 0 || advancingWork) return;
            int target = SaturatingAdd(TickCount, additionalTicks);
            while (TickCount < target)
            {
                TickCount = NextWorkTick(target);
                SettlementRuntime.ReconcileActiveStructurePatches(SettlementRuntime.ActiveZone, this);
                AdvanceScheduledWork(skipping: true);
            }
        }

        /// <summary>
        /// Process turns until we need player input or run out of actors.
        /// Call this in the game loop. Returns the entity that needs input
        /// (typically the player), or null if all NPC turns were processed.
        /// </summary>
        public Entity ProcessUntilPlayerTurn() => ProcessUntilInput(out _);

        // Damage at Begin can wake the player before a veto. Let the input
        // boundary know whether a blocked player turn actually ended.
        internal Entity ProcessUntilInput(out bool spentBlockedTurn)
        {
            spentBlockedTurn = false;
            using (PerformanceMarkers.Turns.ProcessUntilPlayerTurn.Auto())
            {
                // Consume at most one ongoing status block per input. Let other
                // ready actors act, and start the next legal turn normally on
                // recovery. An arbitrary part veto still gets the old spin guard.
                bool playerAlreadyBlocked = false;
                bool checkRecovery = false;

                while (true)
                {
                    // Freeze guard (mid-turn player death). If the player is no
                    // longer in the turn queue — killed during ANOTHER actor's
                    // turn (a lifesteal drain, a normal NPC blow, an effect tick)
                    // — there is no player turn left to reach, and the player
                    // branch at the bottom of this loop can never fire. Without
                    // this, the loop spins through NPC turns forever (hard freeze).
                    // Return so the per-frame death-screen handler in InputHandler
                    // takes over. (Mirrors the _entries.Count == 0 bail below.)
                    if (_entries.Count > 0 && !HasPlayerInQueue())
                        return null;

                    Entity actor = FindNextActor();

                    if (actor == null)
                    {
                        // No one has enough energy — tick to grant more
                        if (_entries.Count == 0) return null;
                        actor = Tick();
                        if (actor == null) continue;
                    }

                    Zone actorZone = ResolveActorZone(actor);
                    if (actor.HasTag("Player"))
                        SettlementRuntime.ReconcileActiveStructurePatches(actorZone, this);

                    if (playerAlreadyBlocked && actor.HasTag("Player"))
                    {
                        bool locked = actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true;
                        if (locked || !checkRecovery)
                        {
                            _waitingBeforeBlockedBegin = locked;
                            CurrentActor = actor;
                            WaitingForInput = true;
                            return actor;
                        }
                    }

                    _waitingBeforeBlockedBegin = false;
                    CurrentActor = actor;
                    _turnStartMessageCount = MessageLog.Count;

                    // D2.4 diag hook (Docs/D2-HOOKS-PLAN.md §4 D2.4) —
                    // turn boundary marker. Even blocked turns produce
                    // a Begin record (paired with the End below); a
                    // turn that's "spent" via stun-block is still a
                    // turn that consumed energy.
                    //
                    // Wx opt review §3a — NPC boundaries go to the
                    // off-by-default "turn-verbose" channel: at 18 NPCs
                    // they were 38 records per player action, rotating
                    // the 8192-slot ring in ~215 player turns and
                    // evicting all other history (the buffer comment
                    // below measured dropped_records: 17733). The
                    // player's Begin/End stay on "turn" — the round
                    // anchor the debugging workflow keys on. Pairing
                    // survives per-actor within each channel. See
                    // DiagChannelSplitTests.
                    string beginChannel = actor != null && actor.HasTag("Player")
                        ? "turn" : "turn-verbose";
                    if (Diag.IsChannelEnabled(beginChannel))
                    {
                        Diag.Record(
                            category: beginChannel,
                            kind: "Begin",
                            actor: actor,
                            payload: new
                            {
                                // ActorId is already populated by the `actor:`
                                // arg above — don't duplicate. Payload-only
                                // fields are blueprintName + hp at the boundary,
                                // matching the D1.2/D2.1/D2.2 convention where
                                // ID lives in the top-level field, not payload.
                                blueprintName = actor?.BlueprintName,
                                hp = actor?.GetStatValue("Hitpoints", -1)
                            });
                    }

                    // Qud-style pre-action event seam: status effects and other parts can
                    // block the action before AI/input executes.
                    if (actor.GetPart<JourneyPart>()?.Enrolled == true)
                        JourneyEnvironment.PrepareStatus(actor, TickCount);
                    var beginTakeAction = GameEvent.New("BeginTakeAction");
                    if (actorZone != null)
                        beginTakeAction.SetParameter("Zone", (object)actorZone);

                    if (!actor.FireEventAndRelease(beginTakeAction))
                    {
                        // Distinguish a real pre-action veto from an ordinary
                        // paid input. Native clock evidence joins this witness
                        // to this actor's preceding Begin and following End.
                        if (Diag.IsChannelEnabled(beginChannel))
                            Diag.Record(beginChannel, "ActionBlocked", actor: actor,
                                payload: new { phase = "BeginTakeAction" });
                        if (actor.HasTag("Player"))
                        {
                            checkRecovery = !playerAlreadyBlocked
                                && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true;
                            playerAlreadyBlocked = true;
                            spentBlockedTurn = true;
                        }
                        EndTurn(actor, actorZone);
                        continue;
                    }

                    // If it's the player, pause and wait for input
                    if (actor.HasTag("Player"))
                    {
                        WaitingForInput = true;
                        return actor;
                    }

                    if (ReactOnJourney(actor, actorZone))
                    {
                        EndTurn(actor, actor.SpatialZone ?? actorZone);
                        continue;
                    }

                    // NPC: fire a TakeTurn event so AI parts can decide actions
                    var turnEvent = GameEvent.New("TakeTurn");
                    turnEvent.SetParameter("BeginTakeActionProcessed", true);
                    if (actorZone != null)
                        turnEvent.SetParameter("Zone", (object)actorZone);
                    actor.FireEventAndRelease(turnEvent);

                    // An NPC can cross a real zone boundary on its own turn. Finish that
                    // action where it landed, then let zone activation schedule its next turn.
                    var afterAction = actor.SpatialZone;
                    bool leftActiveZone = afterAction != null && afterAction != actorZone
                        && WorldLocationContext.For(actorZone) is { } world && world.ActiveZone == actorZone
                        && WorldLocationContext.For(afterAction) == world;
                    EndTurn(actor, leftActiveZone ? afterAction : actorZone);
                    if (leftActiveZone && actor.SpatialZone == afterAction
                        && WorldLocationContext.For(afterAction)?.ActiveZone != afterAction) LeaveActiveZone(actor);
                }
            }
        }

        /// <summary>
        /// Called after the player (or any actor) completes their action.
        /// Spends their energy and resumes processing.
        /// </summary>
        private bool _endingTurn;
        private int _walkingSurcharge;

        internal bool HasUnsettledWalkingCost => _walkingSurcharge > 0;

        internal void RecordWalkingFooting(Entity actor, Cell destination)
        {
            if (CurrentActor != actor || _endingTurn) return;
            // An action with more than one voluntary relocation pays the hardest
            // of its steps once. Forced relocation never records a surcharge.
            _walkingSurcharge = System.Math.Max(_walkingSurcharge, WalkingFootingPart.EntrySurcharge(destination));
        }

        public void EndTurn(Entity actor, Zone zone = null)
        {
            if(_endingTurn)return;
            bool ownerBoundary=actor!=null && CurrentActor==actor && IsRegistered(actor) && GetEnergy(actor)>=ActionThreshold;
            _endingTurn=true;
            try
            {
            using (PerformanceMarkers.Turns.EndTurn.Auto())
            {
                try
                {
                // Fire EndTurn event so parts can react (cooldown ticking, regeneration, etc.)
                var endTurn = GameEvent.New("EndTurn");
                if (zone != null)
                    endTurn.SetParameter("Zone", (object)zone);
                actor.FireEventAndRelease(endTurn);
                LocalPorterLedgerPart.Reconcile(actor, zone);
                GleanersClayBuyerPart.Reconcile(actor, zone);
                PeatWorksClayOrderPart.Reconcile(actor, zone);
                SeventhPositionPart.OnPlayerTurnEnded(actor, zone);
                WorldAmbience.OnPlayerTurnEnded(actor, zone);

                // D2.4 diag hook — turn boundary marker (paired with
                // turn/Begin above). Records ALL EndTurn calls, including
                // those triggered after a blocked BeginTakeAction.
                // Wx §3a: NPC Ends go verbose, mirroring Begin above.
                string endChannel = actor != null && actor.HasTag("Player")
                    ? "turn" : "turn-verbose";
                if (Diag.IsChannelEnabled(endChannel))
                {
                    Diag.Record(
                        category: endChannel,
                        kind: "End",
                        actor: actor,
                        payload: new
                        {
                            // ActorId already populated by `actor:` arg above —
                            // see the matching turn/Begin hook for rationale.
                            blueprintName = actor?.BlueprintName,
                            hp = actor?.GetStatValue("Hitpoints", -1)
                        });
                }

                // Compare against the snapshot taken when CurrentActor was
                // assigned (turn START). Captures messages from the actor's
                // action (logged BEFORE EndTurn fires — e.g. "you hit X" from
                // PerformMeleeAttack), plus stun-block lines from
                // BeginTakeAction, plus end-of-turn cleanup messages. Silent
                // turns produce no divider.
                if (MessageLog.Count > _turnStartMessageCount)
                    MessageLog.Add(TURN_DIVIDER);

                }
                finally
                {
                    // A failed observer cannot refund the completed action or
                    // leave its mandatory owner cooldown boundary unclosed.
                    // These operations run once; no event handler is retried.
                    try
                    {
                        if (ownerBoundary) actor.GetPart<HuntsBySoundPart>()?.EndOpportunity();
                        if(ownerBoundary && actor.GetPart<RiposteAllowancePart>() is RiposteAllowancePart allowance)allowance.Spent=false;
                        if (ownerBoundary && WaitingForInput) CivilianCourtesyPart.OnRequesterInputEnded(actor);
                        if (ownerBoundary) ThrowingRules.OnOwnerTurnEnded(actor, zone);
                    }
                    finally
                    {
                        SpendEnergy(actor, ownerBoundary ? _walkingSurcharge : 0);
                        _walkingSurcharge = 0;
                        _waitingBeforeBlockedBegin = false;
                        CurrentActor = null;
                        WaitingForInput = false;
                    }
                }

                if (ownerBoundary && actor.GetPart<JourneyPart>()?.Arrived == true)
                    World?.GetPart<JourneySchedulePart>()?.CompleteIfHome(actor);
                if (World != null && scheduledActor == null)
                {
                    var tickEnd = GameEvent.New("TickEnd");
                    // Wx opt review §0 — TickEnd fires once per ACTOR, and
                    // listeners that want per-ROUND semantics (gas, crops)
                    // must be able to tell whose turn ended. The player's
                    // EndTurn fires exactly once per round — including
                    // blocked/stunned rounds via playerAlreadyBlocked — so
                    // "Actor is the player" is the round boundary. An
                    // unstamped TickEnd (benches, tests) means "a round
                    // passed". See TickEndActorGateTests.
                    tickEnd.SetParameter("Actor", (object)actor);
                    World.FireEvent(tickEnd);
                    tickEnd.Release();
                }
            }
            }
            finally {_endingTurn=false;}
        }

        /// <summary>
        /// Spend the action threshold and any committed walking cost.
        /// Idempotency guard: only deducts if the entry currently holds
        /// enough energy to justify it (matches the exact gate
        /// <see cref="FindNextActor"/> uses to have selected this actor in
        /// the first place). Without this, a second <see cref="EndTurn"/>
        /// call for the same actor's already-spent turn silently deducts
        /// another ActionThreshold, driving Energy deeply negative and
        /// stalling that actor for many subsequent ticks — a real
        /// exploitable/rogue-call-path bug, not just a synthetic double-call.
        /// </summary>
        private void SpendEnergy(Entity entity, int walkingSurcharge)
        {
            var entry = FindEntry(entity);
            if (entry != null && entry.Energy >= ActionThreshold)
                entry.Energy -= ActionThreshold + walkingSurcharge;
        }

        /// <summary>
        /// Find the entity with the highest energy that meets the action threshold.
        /// Ties broken by speed (faster acts first), then by insertion order.
        /// </summary>
        private Entity FindNextActor()
        {
            TurnEntry best = null;
            int bestEnergy = ActionThreshold - 1;
            // (Beta audit #9: a dead `you` lookup here NRE'd on any
            // queue entity without a RenderPart and allocated a
            // closure per call — deleted.)

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Energy > bestEnergy)
                {
                    bestEnergy = entry.Energy;
                    best = entry;
                }
                else if (entry.Energy == bestEnergy && best != null)
                {
                    // Tie-break: higher speed acts first
                    if (GetSpeed(entry.Entity) > GetSpeed(best.Entity)
                        || GetSpeed(entry.Entity) == GetSpeed(best.Entity) && FirstJourney(entry.Entity, best.Entity))
                        best = entry;
                }
            }

            return best?.Entity;
        }

        private TurnEntry FindEntry(Entity entity)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Entity == entity)
                    return _entries[i];
            }
            return null;
        }

        /// <summary>
        /// Add two ints, clamping to int.MinValue/MaxValue instead of
        /// silently wrapping on overflow. Used for Energy accumulation,
        /// where a pathological Speed value must not wrap the accumulator
        /// negative.
        /// </summary>
        private static int SaturatingAdd(int a, int b)
        {
            long sum = (long)a + b;
            if (sum > int.MaxValue) return int.MaxValue;
            if (sum < int.MinValue) return int.MinValue;
            return (int)sum;
        }

        /// <summary>
        /// True if any entry in the turn queue is the player. Used by
        /// <see cref="ProcessUntilPlayerTurn"/> to detect a player removed
        /// mid-loop (death during another actor's turn) and bail out instead
        /// of spinning through NPC turns forever.
        /// </summary>
        private bool HasPlayerInQueue()
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                var ent = _entries[i].Entity;
                if (ent != null && ent.HasTag("Player"))
                    return true;
            }
            return false;
        }

        private Zone ResolveActorZone(Entity actor)
        {
            if (actor == null)
                return null;

            // The Player's AI brain can retain its launch zone after travel.
            // Turn-start bodily effects need the exact current physical owner,
            // including an already-loaded Player with that stale brain. Do not
            // substitute global ActiveZone or change dormant NPC brain policy.
            if (actor.HasTag("Player"))
            {
                var zone = actor.SpatialZone;
                var cell = zone?.GetEntityCell(actor);
                if (cell == null || cell.ParentZone != zone
                    || !ReferenceEquals(zone.GetCell(cell.X, cell.Y), cell)
                    || !cell.Objects.Contains(actor)) return null;
                var manager = WorldLocationContext.For(zone);
                if (manager != null && (zone.ZoneID == null || manager.CachedZones == null
                    || !manager.CachedZones.TryGetValue(zone.ZoneID, out var current)
                    || !ReferenceEquals(current, zone))) return null;
                return zone;
            }

            var brain = actor.GetPart<BrainPart>();
            if (brain != null && brain.CurrentZone != null)
                return brain.CurrentZone;

            return null;
        }

        /// <summary>
        /// Number of registered entities.
        /// </summary>
        public int EntityCount => _entries.Count;

        /// <summary>
        /// Read-only iteration of every registered entity, in insertion order.
        /// Zero-allocation enumerator (yield-based). The sequence is stable only
        /// between AddEntity/RemoveEntity calls — don't mutate during iteration.
        ///
        /// Primary consumer: test helpers (Phase 3b's <c>AdvanceTurns</c>). If
        /// production code needs this, consider whether it should go through
        /// <see cref="ProcessUntilPlayerTurn"/> or <see cref="Tick"/> instead.
        /// </summary>
        public IEnumerable<Entity> Entities
        {
            get
            {
                for (int i = 0; i < _entries.Count; i++)
                    yield return _entries[i].Entity;
            }
        }

        public List<SavedTurnEntry> GetSavedEntries()
        {
            var result = new List<SavedTurnEntry>(_entries.Count);
            for (int i = 0; i < _entries.Count; i++)
            {
                result.Add(new SavedTurnEntry
                {
                    Entity = _entries[i].Entity,
                    Energy = _entries[i].Energy
                });
            }
            return result;
        }

        public void RestoreSavedState(
            int tickCount,
            bool waitingForInput,
            Entity currentActor,
            List<SavedTurnEntry> entries)
        {
            TickCount = tickCount;
            _waitingBeforeBlockedBegin = false;
            WaitingForInput = waitingForInput;
            CurrentActor = currentActor;
            _walkingSurcharge = 0;
            _entries.Clear();

            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].Entity == null)
                    continue;

                _entries.Add(new TurnEntry
                {
                    Entity = entries[i].Entity,
                    Energy = entries[i].Energy
                });
            }
        }
    }
}
