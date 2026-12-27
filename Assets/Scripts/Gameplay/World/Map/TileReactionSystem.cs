using System.Collections.Generic;
using UnityEngine;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// PALIMPSEST P3 — two things written on a tile produce a third.
    ///
    /// <para><b>Entirely data-driven.</b> No reaction logic lives in any
    /// ability. A skill writes water; a rite writes charge; neither
    /// knows the other exists. This system reads
    /// <c>Content/Data/TileReactions/Reactions.json</c> and decides what
    /// the combination means. That separation is the architectural rule
    /// both the plan and the external design conversation independently
    /// insisted on — <i>spells emit simple events, not combo
    /// logic</i>.</para>
    ///
    /// <para><b>Resolution order</b> (design §26), fixed so outcomes are
    /// deterministic. Each pass cancels opposing energy and runs
    /// reactions in priority order. World resolution also propagates
    /// charge up front and gives new paths one more spread.</para>
    ///
    /// <para><b>Loop guards</b> (design §27) are not optional. A player
    /// is allowed to build a ridiculous situation; the CPU is not
    /// allowed to join them. The same reaction cannot fire twice on the
    /// same tile within one originating action, and both generation
    /// depth and total reaction count are capped. Every refusal emits a
    /// record, because a chain that silently stops is otherwise
    /// indistinguishable from one that never started.</para>
    /// </summary>
    public static class TileReactionSystem
    {
        /// <summary>Max secondary passes from one originating action.</summary>
        public const int MaxGenerations = 4;

        /// <summary>Max reactions resolved from one originating action,
        /// across all generations.</summary>
        public const int MaxReactionsPerAction = 32;

        // ── Data ─────────────────────────────────────────────────

        [System.Serializable]
        public class TileReaction
        {
            public string ID = "";

            // Inputs. Empty string = "not required".
            public string InputCoating = "";
            public string InputResidue = "";
            /// <summary>"heat" | "cold" | "charge", or empty.</summary>
            public string InputEnergy = "";
            public int MinEnergy = 1;

            /// <summary>
            /// Require the CELL to be electrically conductive — a pipe, a
            /// railing, sheet ice, a brine pool.
            ///
            /// <para>Every other input asks about tile STATE (what has
            /// been written here); this one asks about what the tile IS.
            /// Without it the only rule that could shock anyone was
            /// electrify_water, which needs a coating — so a live copper
            /// pipe with no puddle on it was completely safe to stand on,
            /// reported from play.</para>
            /// </summary>
            public bool RequiresConductor;

            /// <summary>
            /// Skip this reaction when the cell carries this coating.
            /// Lets electrify_conductor be the DRY-conductor fallback:
            /// without it, a wet pipe matched both it and
            /// electrify_water and the occupant took both hits.
            /// </summary>
            public string ForbidCoating = "";

            // What the reaction eats.
            public bool ConsumeCoating;
            /// <summary>Exhaust recoverable local poured fuel represented by the
            /// consumed coating. Explicit opt-in; phase changes are not fuel use.</summary>
            public bool ConsumePhysicalLiquid;
            public bool ConsumeResidue;
            public int ConsumeEnergy;

            // What it leaves behind.
            public string OutputCoating = "";
            public int OutputCoatingTurns;
            public string OutputResidue = "";
            public int OutputResidueTurns;
            public string OutputCloud = "";
            public int OutputCloudTurns;

            /// <summary>Effect applied to creatures standing in the cell.
            /// Resolved by name so the data file stays free of C# types.</summary>
            public string OccupantEffect = "";
            public int OccupantDamage;
            public string DamageAttribute = "";

            /// <summary>What a traveler who sees this happen comes away knowing
            /// (<see cref="WorldLessons"/>). Reactions sharing an id are one
            /// lesson. States the rule, never a use for it.</summary>
            public string Lesson = "";
            public string LessonText = "";
            public string AffectedLessonText = "";

            /// <summary>Lower resolves first. Ties break on file order.</summary>
            public int Priority = 50;
        }

        [System.Serializable]
        private class ReactionFile
        {
            public List<TileReaction> Reactions = new List<TileReaction>();
        }

        private static readonly List<TileReaction> _reactions = new List<TileReaction>();
        public static bool IsInitialized { get; private set; }
        public static int Count => _reactions.Count;
        public static IReadOnlyList<TileReaction> All => _reactions;

        public static void ResetForTests()
        {
            _reactions.Clear();
            IsInitialized = false;
        }

        public static void Initialize(string json)
        {
            ResetForTests();
            if (string.IsNullOrWhiteSpace(json)) return;

            ReactionFile file;
            try { file = JsonUtility.FromJson<ReactionFile>(json); }
            catch (System.Exception) { return; }
            if (file?.Reactions == null) return;

            for (int i = 0; i < file.Reactions.Count; i++)
            {
                var r = file.Reactions[i];
                if (r == null || string.IsNullOrWhiteSpace(r.ID)) continue;
                _reactions.Add(r);
            }
            _reactions.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            IsInitialized = _reactions.Count > 0;
        }

        public static void EnsureInitialized()
        {
            if (IsInitialized) return;
            var assets = Resources.LoadAll<TextAsset>("Content/Data/TileReactions");
            if (assets == null) return;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] == null || string.IsNullOrWhiteSpace(assets[i].text)) continue;
                Initialize(assets[i].text);
                if (IsInitialized) return;
            }
        }

        // ── Resolution ───────────────────────────────────────────

        /// <summary>Guard key: one reaction may fire once per tile per
        /// originating action.</summary>
        private sealed class ResolutionFrame
        {
            internal readonly HashSet<long> Fired = new HashSet<long>();
            internal readonly List<int> Dirty = new List<int>(16), Next = new List<int>(16);
            internal readonly HashSet<(Entity owner, string reaction)> Hits = new HashSet<(Entity, string)>();
            internal int Resolved;
            // A single pulse often crosses empty water before reaching a creature.
            // Announce only the strongest observation for each lesson in this wave.
            internal readonly List<(TileReaction rule, int x, int y, bool affected)> Lessons = new();
            internal void Observe(Zone zone, int x, int y, TileReaction rule, bool affected)
            {
                if (string.IsNullOrEmpty(rule.Lesson) || zone.GetCell(x, y)?.IsVisible != true) return;
                for (int i = 0; i < Lessons.Count; i++)
                {
                    if (Lessons[i].rule.Lesson != rule.Lesson) continue;
                    if (affected && !Lessons[i].affected) Lessons[i] = (rule, x, y, true);
                    return;
                }
                Lessons.Add((rule, x, y, affected));
            }
        }
        private static readonly Stack<ResolutionFrame> Frames = new Stack<ResolutionFrame>();
        private static readonly ResolutionFrame SingleCell = new ResolutionFrame();
        private static ResolutionFrame CurrentFrame = SingleCell;
        private static HashSet<long> _firedThisAction => CurrentFrame.Fired;
        private static List<int> _dirtyCells => CurrentFrame.Dirty;
        private static List<int> _nextGeneration => CurrentFrame.Next;
        private static int _resolvedThisAction {get=>CurrentFrame.Resolved;set=>CurrentFrame.Resolved=value;}

        /// <summary>
        /// Resolves every reaction reachable from the cells that changed,
        /// following the fixed order and respecting the loop guards.
        /// Call once per originating action, not per write.
        /// </summary>
        public static int ResolveZone(Zone zone, Entity cause = null)
            => ResolveZone(zone, cause, propagate: false);

        // A second pass is a continuation of this wave. A nested cast, on
        // the other hand, must get a fresh frame and restore this one.
        internal static int ResolveZone(Zone zone, Entity cause, bool propagate)
        {
            if (zone == null) return 0;
            var outer = CurrentFrame;
            var frame = Frames.Count > 0 ? Frames.Pop() : new ResolutionFrame();
            frame.Fired.Clear();
            frame.Resolved = 0;
            CurrentFrame = frame;
            try
            {
                // A local reaction consumes charge. Let it reach the far end
                // of a connected puddle before resolving any of its cells.
                if (propagate) TilePropagationSystem.PropagateCharge(zone, cause);
                int total = IsInitialized ? ResolveZoneInFrame(zone, cause) : 0;
                if (propagate)
                {
                    // For example, a new ember can reach oil on another tile.
                    int spread = TilePropagationSystem.PropagateFire(zone, cause);
                    spread += TilePropagationSystem.PropagateCharge(zone, cause);
                    if (spread > 0 && IsInitialized && frame.Resolved < MaxReactionsPerAction)
                        total += ResolveZoneInFrame(zone, cause);
                }
                foreach (var observation in frame.Lessons)
                    WorldLessons.Witness(zone, observation.x, observation.y, observation.rule, observation.affected);
                return total;
            }
            finally
            {
                CurrentFrame = outer;
                frame.Hits.Clear();
                frame.Lessons.Clear();
                Frames.Push(frame);
            }
        }

        private static int ResolveZoneInFrame(Zone zone, Entity cause)
        {
            // Seed with every written tile. P4's propagation will narrow
            // this to a dirty set; for P3 the written set IS the dirty
            // set, and it is sparse by construction.
            _dirtyCells.Clear();
            var state = zone.TileState;
            state.CollectWrittenKeys(_dirtyCells);

            int total = 0;
            for (int gen = 0; gen < MaxGenerations && _dirtyCells.Count > 0; gen++)
            {
                _nextGeneration.Clear();

                for (int i = 0; i < _dirtyCells.Count; i++)
                {
                    int key = _dirtyCells[i];
                    int x = key % Zone.Width, y = key / Zone.Width;

                    // Step 3 of the resolution order: opposed energy
                    // cancels BEFORE reactions look at it, so a tile is
                    // never both very hot and very cold when a reaction
                    // reads it.
                    state.CancelOpposedEnergy(x, y);

                    int fired = ResolveCell(zone, x, y, cause);
                    if (fired > 0)
                    {
                        total += fired;
                        _nextGeneration.Add(key);
                    }

                    if (_resolvedThisAction >= MaxReactionsPerAction)
                    {
                        Diag.Record("tile", "ReactionSuppressed", cause, null,
                            new { reason = "generation_cap_reactions", cap = MaxReactionsPerAction });
                        return total;
                    }
                }

                if (_nextGeneration.Count == 0) break;

                if (gen == MaxGenerations - 1)
                {
                    Diag.Record("tile", "ReactionSuppressed", cause, null,
                        new { reason = "depth_cap", cap = MaxGenerations });
                    break;
                }

                _dirtyCells.Clear();
                _dirtyCells.AddRange(_nextGeneration);
            }

            return total;
        }

        /// <summary>
        /// Resolves whatever this one tile's contents allow. Returns how
        /// many reactions fired.
        /// </summary>
        public static int ResolveCell(Zone zone, int x, int y, Entity cause = null)
        {
            if (zone == null || !IsInitialized) return 0;
            var state = zone.TileState;
            if (state.Get(x, y) == null) return 0;

            int fired = 0;
            for (int i = 0; i < _reactions.Count; i++)
            {
                var r = _reactions[i];
                if (!Matches(zone, state, x, y, r)) continue;

                long guard = GuardKey(i, x, y);
                if (!_firedThisAction.Add(guard))
                {
                    // Already fired here this action. Without this a
                    // melt/freeze pair would oscillate forever.
                    Diag.Record("tile", "ReactionSuppressed", cause, null,
                        new { reason = "already_fired_this_action", reaction = r.ID, x, y });
                    continue;
                }

                Apply(zone, x, y, r, cause);
                fired++;
                _resolvedThisAction++;

                if (_resolvedThisAction >= MaxReactionsPerAction) break;
            }
            return fired;
        }

        /// <summary>
        /// Read-only: would one point of heat written at this cell light something? True only where a heat reaction's coating input is already present and that coating is
        /// combustible (oil), so a puddle that merely steams or ice that merely melts does not count. It writes nothing, fires no event and records no diag; it exists so a tool
        /// can offer a spark only where the shared reactions would catch (Docs/MACHINE-INVENTED-USES.md).
        /// </summary>
        public static bool HeatWouldIgnite(Zone zone, int x, int y)
        {
            if (zone == null || !IsInitialized) return false;
            var state = zone.TileState;
            if (state == null || state.Get(x, y) == null) return false;
            for (int i = 0; i < _reactions.Count; i++)
            {
                var r = _reactions[i];
                if (r.InputEnergy != "heat" || string.IsNullOrEmpty(r.InputCoating)) continue;
                if (r.RequiresConductor && !TilePropagationSystem.IsConductive(zone, x, y)) continue;
                if (!string.IsNullOrEmpty(r.ForbidCoating) && FindInputCoating(state, x, y, r.ForbidCoating) != null) continue;
                var coating = FindInputCoating(state, x, y, r.InputCoating);
                if (coating == null) continue;
                if (!string.IsNullOrEmpty(r.InputResidue) && !state.HasResidue(x, y, r.InputResidue)) continue;
                if ((LiquidRegistry.Get(coating)?.Combustibility ?? 0) <= 0) continue;
                // The real write adds one heat and then cancels opposed energy, so cold already on the cell eats the spark: net heat must still reach the reaction's minimum.
                if (System.Math.Max(0, state.Heat(x, y) + 1 - state.Cold(x, y)) < r.MinEnergy) continue;
                return true;
            }
            return false;
        }

        internal static bool ColdCanFreezeSpilledWater(int cold)
        {
            if (!IsInitialized || cold <= 0 || LiquidRegistry.Get("ice")?.Slippery != true) return false;
            foreach (var reaction in _reactions)
                if (reaction.InputCoating == "water" && reaction.InputEnergy == "cold"
                    && reaction.MinEnergy <= cold && reaction.OutputCoating == "ice" && reaction.OutputCoatingTurns > 0
                    && !reaction.RequiresConductor && string.IsNullOrEmpty(reaction.InputResidue)
                    && string.IsNullOrEmpty(reaction.ForbidCoating)) return true;
            return false;
        }

        private static long GuardKey(int reactionIndex, int x, int y)
            => ((long)reactionIndex << 32) | (uint)(y * Zone.Width + x);

        private static bool Matches(Zone zone, ZoneTileState state, int x, int y, TileReaction r)
        {
            if (r.RequiresConductor
                && !TilePropagationSystem.IsConductive(zone, x, y)) return false;

            if (!string.IsNullOrEmpty(r.ForbidCoating)
                && FindInputCoating(state, x, y, r.ForbidCoating) != null) return false;

            if (!string.IsNullOrEmpty(r.InputCoating)
                && FindInputCoating(state, x, y, r.InputCoating) == null) return false;
            if (!string.IsNullOrEmpty(r.InputResidue)
                && !state.HasResidue(x, y, r.InputResidue)) return false;

            if (!string.IsNullOrEmpty(r.InputEnergy))
            {
                int level = EnergyOf(state, x, y, r.InputEnergy);
                if (level < r.MinEnergy) return false;
            }

            // A reaction with no inputs at all would fire on every tile
            // forever. Refuse to treat that as a match. RequiresConductor
            // alone is NOT enough — it is a property of the terrain, not
            // something that changes, so a rule gated only on it would
            // fire on every pipe every turn regardless of state.
            return !string.IsNullOrEmpty(r.InputCoating)
                || !string.IsNullOrEmpty(r.InputResidue)
                || !string.IsNullOrEmpty(r.InputEnergy);
        }

        /// <summary>Whether a reaction asking for this coating would find it here.
        /// Spells that look before they cast must share the reaction's own rule.</summary>
        internal static bool HasCoatingFamily(ZoneTileState state, int x, int y, string required)
            => FindInputCoating(state, x, y, required) != null;

        // Match reaction families without writing fictitious pure water to the
        // tile. Consume the exact matched coat; collection still checks identity.
        private static string FindInputCoating(ZoneTileState state, int x, int y, string required)
        {
            if (state.HasCoating(x, y, required)) return required;
            var coatings = state.Get(x, y)?.Coatings;
            if (coatings == null) return null;
            foreach (var coating in coatings)
                if (coating.Turns > 0 && LiquidRegistry.Get(coating.Id)?.GroundReactionFamily == required)
                    return coating.Id;
            return null;
        }

        private static int EnergyOf(ZoneTileState state, int x, int y, string channel)
        {
            switch (channel)
            {
                case "heat": return state.Heat(x, y);
                case "cold": return state.Cold(x, y);
                case "charge": return state.Charge(x, y);
                default: return 0;
            }
        }

        private static void Apply(Zone zone, int x, int y, TileReaction r, Entity cause)
        {
            using var history = CombatHistory.Reaction(zone.GetCell(x, y), r, out string impact);
            SpellFxCapture.RecordGround(zone, x, y, "reaction", r.ID, 1);
            var state = zone.TileState;

            // Consume inputs first, so an output of the same id is a
            // replacement rather than a no-op refresh.
            string consumedCoating = r.ConsumeCoating && !string.IsNullOrEmpty(r.InputCoating)
                ? FindInputCoating(state, x, y, r.InputCoating) : null;
            if (consumedCoating=="water" && r.OutputCoating=="ice" && r.OutputCoatingTurns>0)
                RiverIcePart.Remember(zone,x,y);
            var thaw=consumedCoating=="ice" && r.OutputCoating=="water" ? RiverIcePart.Detach(zone,x,y) : null;
            long consumedLiquid = 0;
            if (consumedCoating != null && state.RemoveCoating(x, y, consumedCoating)
                && r.ConsumePhysicalLiquid)
                consumedLiquid = LiquidPoolPart.ConsumePouredFuel(zone, x, y, consumedCoating);
            if (r.ConsumeResidue && !string.IsNullOrEmpty(r.InputResidue))
                state.RemoveResidue(x, y, r.InputResidue);
            if (r.ConsumeEnergy > 0 && !string.IsNullOrEmpty(r.InputEnergy))
            {
                switch (r.InputEnergy)
                {
                    case "heat": state.AddHeat(x, y, -r.ConsumeEnergy); break;
                    case "cold": state.AddCold(x, y, -r.ConsumeEnergy); break;
                    case "charge": state.AddCharge(x, y, -r.ConsumeEnergy); break;
                }
            }

            if (!string.IsNullOrEmpty(r.OutputCoating))
                state.WriteCoating(x, y, r.OutputCoating, r.OutputCoatingTurns);
            thaw?.Thaw(zone,x,y);
            if (!string.IsNullOrEmpty(r.OutputResidue))
                state.WriteResidue(x, y, r.OutputResidue, r.OutputResidueTurns);
            if (!string.IsNullOrEmpty(r.OutputCloud))
            {
                bool rising = r.OutputCloud == "steam" && state.Cloud(x, y) != "steam";
                state.WriteCloud(x, y, r.OutputCloud, r.OutputCloudTurns);
                // A hot surface can react at turn end, after the cast is
                // already in history. Label the visible change where it
                // happened, without attributing it to the most recent action.
                if (rising && state.Cloud(x, y) == "steam" && MessageLog.Observed
                    && zone.GetCell(x, y) is { IsVisible: true, Explored: true } at)
                    foreach (var surface in at.Objects)
                        if (surface.GetPart<TileStateSourcePart>() is { Heat: > 0 }
                            && AsciiFxBus.CanShowEventText(zone, surface))
                        {
                            AsciiFxBus.EmitEventText(zone, surface, "Steam", "&C");
                            break;
                        }
            }

            if (!string.IsNullOrEmpty(r.OutputCoating))
                SpellFxCapture.RecordGround(zone, x, y, "coating", r.OutputCoating, r.OutputCoatingTurns);
            if (!string.IsNullOrEmpty(r.OutputResidue))
                SpellFxCapture.RecordGround(zone, x, y, "residue", r.OutputResidue, r.OutputResidueTurns);
            if (!string.IsNullOrEmpty(r.OutputCloud))
                SpellFxCapture.RecordGround(zone, x, y, "cloud", r.OutputCloud, r.OutputCloudTurns);
            int hit = ApplyToOccupants(zone, x, y, r, cause, impact, out bool witnessedEffect);
            // Fuel going up is flame on the tile too, whoever or whatever lit it.
            if (r.OutputResidue == "embers") CropFire.Touch(zone, x, y, cause);

            Diag.Record("tile", "ReactionFired", cause, null,
                new
                {
                    reaction = r.ID, x, y,
                    consumedCoating = consumedCoating ?? "",
                    consumedPhysicalLiquid = consumedLiquid,
                    consumedEnergy = r.ConsumeEnergy,
                    outputCoating = r.OutputCoating,
                    outputCloud = r.OutputCloud,
                    occupantsHit = hit,
                });
            if (CurrentFrame == SingleCell) WorldLessons.Witness(zone, x, y, r, witnessedEffect);
            else CurrentFrame.Observe(zone, x, y, r, witnessedEffect);
        }

        private static int ApplyToOccupants(Zone zone, int x, int y, TileReaction r, Entity cause, string impact, out bool witnessedEffect)
        {
            witnessedEffect = false;
            if (string.IsNullOrEmpty(r.OccupantEffect) && r.OccupantDamage <= 0) return 0;

            var cell = zone.GetCell(x, y);
            if (cell == null) return 0;

            int hit = 0;
            // Iterate a snapshot: damage can kill an occupant, and a
            // death removes it from cell.Objects mid-loop.
            var occupants = new List<Entity>(cell.Occupants.Count);
            for (int i = 0; i < cell.Occupants.Count; i++)
            {
                var e = cell.Occupants[i];
                if (e != null && e.Tags.ContainsKey("Creature")) occupants.Add(e);
            }

            for (int i = 0; i < occupants.Count; i++)
            {
                var target = occupants[i];
                if(zone.GetEntityCell(target)?.Objects.Contains(target) != true || !cell.Occupants.Contains(target)
                    || CombatSystem.IsDeathHandled(target) || target.GetStatValue("Hitpoints", 0) <= 0) continue;
                var bodyHits=CurrentFrame.Hits;
                if(target.HasPart<SpatialFootprintPart>() && bodyHits!=null && !bodyHits.Add((target,r.ID))) continue;
                // A reaction can be the spell's first (or lethal) contact, before its direct
                // hit loop. Record the reacting body cell after eligibility and deduplication.
                SpellFxCapture.TargetAt(zone, target, new Point(x, y));

                // A visible tile can contain a concealed creature. Capture visibility
                // before a fatal hit removes it. A resisted attempt proves nothing.
                bool visible = cell.IsVisible && CombatHistory.Seen(target);
                if (r.OccupantDamage > 0)
                {
                    var dmg = new Damage(r.OccupantDamage);
                    if (!string.IsNullOrEmpty(r.DamageAttribute))
                        dmg.AddAttribute(r.DamageAttribute);
                    int lost = CombatSystem.ApplyReactionDamage(target, dmg, cause, zone, impact);
                    witnessedEffect |= visible && lost > 0;
                }

                if (!string.IsNullOrEmpty(r.OccupantEffect)
                    && target.GetStatValue("Hitpoints", 0) > 0 && cell.Occupants.Contains(target)
                    && zone.GetEntityCell(target)?.Objects.Contains(target) == true)
                {
                    var fx = MakeEffect(r.OccupantEffect);
                    if (fx != null)
                    {
                        // A refresh can return true without attaching the incoming effect.
                        bool observable = visible && CombatHistory.Seen(target);
                        bool applied = target.ApplyEffect(fx, cause, zone);
                        witnessedEffect |= observable && applied && fx.Owner == target && fx.Duration != 0;
                    }
                }
                hit++;
            }
            return hit;
        }

        /// <summary>
        /// Effects are named in data, not typed. Kept to an explicit
        /// switch rather than reflection so an unknown name in content is
        /// a silent no-op instead of a runtime surprise, and so the set
        /// of effects a tile can inflict stays deliberately small.
        /// </summary>
        private static Effect MakeEffect(string name)
        {
            switch (name)
            {
                case "Electrified": return new ElectrifiedEffect(1.0f);
                case "Frozen":      return new FrozenEffect(0.6f);
                case "Wet":         return new WetEffect(0.8f);
                case "Confused":    return new ConfusedEffect(2);
                default:            return null;
            }
        }
    }
}
