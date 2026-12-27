using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Data;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Central state machine for all active House Dramas.
    ///
    /// Responsibilities:
    ///   - Track pressure point activation states (dormant/active/resolved/failed)
    ///   - Record which path resolved each pressure point
    ///   - Maintain per-NPC witness knowledge
    ///   - Track corruption score (summed from path CorruptionContribution only)
    ///   - Evaluate crossover edges on state change
    ///   - Track closed paths (sealed by crossover edges like AntagonistReveal)
    ///
    /// Follows the static manager pattern of FactionManager and PlayerReputation.
    /// </summary>
    public static class HouseDramaRuntime
    {
        // The live dictionary belongs to the world's part. Detaching a session must
        // never clear the previous world's evidence or save the new slot into it.
        private static HouseDramaStatePart _session = new HouseDramaStatePart();
        private static Dictionary<string, ActiveDrama> _dramas => _session.Dramas;

        // ─────────────────────────────────────────────────────────────────────
        // Registration
        // ─────────────────────────────────────────────────────────────────────

        public static void RegisterDrama(HouseDramaData data)
        {
            if (data == null || string.IsNullOrEmpty(data.ID)) return;

            var drama = new ActiveDrama { Data = data };

            // Seed initial witness knowledge from JSON
            if (data.WitnessMap?.Entries != null)
            {
                foreach (var entry in data.WitnessMap.Entries)
                {
                    if (string.IsNullOrEmpty(entry.SubjectId)) continue;
                    var knowledge = new HashSet<string>();
                    if (entry.Knows != null)
                        foreach (var fact in entry.Knows)
                            if (!string.IsNullOrEmpty(fact))
                                knowledge.Add(fact);
                    drama.WitnessKnowledge[entry.SubjectId] = knowledge;
                }
            }

            // Seed pressure points as dormant
            if (data.PressurePoints != null)
                foreach (var pp in data.PressurePoints)
                    if (!string.IsNullOrEmpty(pp.Id))
                        drama.PressurePoints[pp.Id] = new PressurePointState();

            _dramas[data.ID] = drama;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Drama Activation
        // ─────────────────────────────────────────────────────────────────────

        public static void ActivateDrama(string dramaId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return;
            drama.IsActive = true;
            foreach (var pp in drama.PressurePoints.Values)
                if (pp.State == "dormant")
                    pp.State = "active";

            Debug.Log($"[HouseDramaRuntime] Drama '{dramaId}' activated.");
        }

        public static bool IsDramaActive(string dramaId) =>
            _dramas.TryGetValue(dramaId, out var d) && d.IsActive;

        /// <summary>Returns true if the drama has been registered, regardless of activation state.</summary>
        public static bool IsDramaRegistered(string dramaId) =>
            _dramas.ContainsKey(dramaId);

        // ─────────────────────────────────────────────────────────────────────
        // Pressure Point State
        // ─────────────────────────────────────────────────────────────────────

        public static string GetPressurePointState(string dramaId, string pointId)
        {
            if (_dramas.TryGetValue(dramaId, out var drama) &&
                drama.PressurePoints.TryGetValue(pointId, out var pp))
                return pp.State;
            return "dormant";
        }

        public static string GetPressurePointSubstate(string dramaId, string pointId)
        {
            if (_dramas.TryGetValue(dramaId, out var drama) &&
                drama.PressurePoints.TryGetValue(pointId, out var pp))
                return pp.Substate;
            return null;
        }

        public static string GetPathTaken(string dramaId, string pointId)
        {
            if (_dramas.TryGetValue(dramaId, out var drama) &&
                drama.PressurePoints.TryGetValue(pointId, out var pp))
                return pp.PathTaken;
            return null;
        }

        /// <summary>
        /// Transition a pressure point to a new state, optionally recording which path resolved it.
        /// Also accumulates corruption from the path's cost data and fires crossover edges.
        /// </summary>
        public static void AdvancePressurePoint(
            string dramaId, string pointId, string newState,
            string pathId = null, string substate = null)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return;

            if (!drama.PressurePoints.TryGetValue(pointId, out var pp))
            {
                pp = new PressurePointState();
                drama.PressurePoints[pointId] = pp;
            }

            pp.State = newState;
            if (substate != null) pp.Substate = substate;
            if (pathId != null) pp.PathTaken = pathId;

            // Accumulate corruption from path costs
            if (pathId != null)
            {
                var pathData = drama.Data?.GetPath(pointId, pathId);
                if (pathData != null)
                    drama.CorruptionScore = Math.Max(0, drama.CorruptionScore +
                        pathData.CorruptionContribution);
            }

            EvaluateCrossovers(dramaId, pointId, newState);

            Debug.Log($"[HouseDramaRuntime] '{dramaId}'.{pointId} → {newState}" +
                      (pathId != null ? $" (via {pathId})" : ""));
        }

        // ─────────────────────────────────────────────────────────────────────
        // Witness Map
        // ─────────────────────────────────────────────────────────────────────

        public static bool WitnessKnows(string dramaId, string npcId, string factId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return false;
            return drama.WitnessKnowledge.TryGetValue(npcId, out var knowledge) &&
                   knowledge.Contains(factId);
        }

        public static void RevealWitnessFact(string dramaId, string npcId, string factId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return;
            if (!drama.WitnessKnowledge.TryGetValue(npcId, out var knowledge))
            {
                knowledge = new HashSet<string>();
                drama.WitnessKnowledge[npcId] = knowledge;
            }
            knowledge.Add(factId);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Corruption
        // ─────────────────────────────────────────────────────────────────────

        public static int GetCorruption(string dramaId) =>
            _dramas.TryGetValue(dramaId, out var d) ? d.CorruptionScore : 0;

        public static void AddCorruption(string dramaId, int amount)
        {
            if (_dramas.TryGetValue(dramaId, out var drama))
                drama.CorruptionScore = Math.Max(0, drama.CorruptionScore + amount);
        }

        /// <summary>
        /// Computes the minimum total cost (mechanical + emotional) path sequence to Corrupted.
        /// Used for validation — if the computed path doesn't match the intended texture,
        /// fix individual path costs, not the gradient descriptor.
        /// </summary>
        public static int ComputeMinCorruptionPathCost(string dramaId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return int.MaxValue;
            if (drama.Data?.PressurePoints == null) return int.MaxValue;

            int total = 0;
            foreach (var pp in drama.Data.PressurePoints)
            {
                if (pp.Paths == null || pp.Paths.Count == 0) continue;

                // Find path with lowest mechanical + emotional cost
                int minCost = int.MaxValue;
                foreach (var path in pp.Paths)
                {
                    int cost = path.EmotionalCostMagnitude;
                    if (path.Costs != null)
                        foreach (var c in path.Costs)
                            cost += c.Magnitude;
                    if (cost < minCost) minCost = cost;
                }
                total += minCost;
            }
            return total;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Closed Paths (sealed by crossover edges)
        // ─────────────────────────────────────────────────────────────────────

        public static bool IsPathClosed(string dramaId, string pointId, string pathId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return false;
            return drama.ClosedPaths.TryGetValue(pointId, out var closed) &&
                   closed.Contains(pathId);
        }

        public static void ClosePath(string dramaId, string pointId, string pathId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return;
            if (!drama.ClosedPaths.TryGetValue(pointId, out var closed))
            {
                closed = new HashSet<string>();
                drama.ClosedPaths[pointId] = closed;
            }
            closed.Add(pathId);
        }

        // ─────────────────────────────────────────────────────────────────────
        // Manual Crossover Trigger (from conversation action)
        // ─────────────────────────────────────────────────────────────────────

        public static void ApplyCrossoverEffect(string dramaId, string effect)
        {
            if (!_dramas.ContainsKey(dramaId)) return;
            ExecuteEffect(dramaId, effect);
        }

        // ─────────────────────────────────────────────────────────────────────
        // End State Evaluation
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the ID of the end state whose PathSignature is a subset of paths taken
        /// and has the most entries (most specific match). Ties go to the earlier-listed
        /// end state. Returns null if no end state has been reached.
        /// </summary>
        public static string EvaluateEndState(string dramaId)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return null;
            if (drama.Data?.EndStates == null) return null;

            // Collect all pathsTaken across pressure points
            var pathsTaken = new HashSet<string>();
            foreach (var pp in drama.PressurePoints.Values)
                if (!string.IsNullOrEmpty(pp.PathTaken))
                    pathsTaken.Add(pp.PathTaken);

            // Find the most specific end state (largest PathSignature) that is a subset of paths taken
            string bestId = null;
            int bestScore = -1;
            foreach (var endState in drama.Data.EndStates)
            {
                if (endState.PathSignature == null || endState.PathSignature.Count == 0)
                    continue;
                bool allMatch = true;
                foreach (var sig in endState.PathSignature)
                    if (!pathsTaken.Contains(sig)) { allMatch = false; break; }
                if (allMatch && endState.PathSignature.Count > bestScore)
                {
                    bestId = endState.Id;
                    bestScore = endState.PathSignature.Count;
                }
            }
            return bestId;
        }

        // ─────────────────────────────────────────────────────────────────────
        // Internal
        // ─────────────────────────────────────────────────────────────────────

        private static void EvaluateCrossovers(string dramaId, string changedPointId, string newState)
        {
            if (!_dramas.TryGetValue(dramaId, out var drama)) return;
            if (drama.Data?.Crossovers == null) return;

            foreach (var edge in drama.Data.Crossovers)
            {
                if (edge.FromPointId != changedPointId) continue;
                if (!MatchesCondition(edge.FromCondition, newState)) continue;
                ExecuteEffect(dramaId, edge.ToEffect);
            }
        }

        private static bool MatchesCondition(string condition, string currentState)
        {
            if (string.IsNullOrEmpty(condition)) return true;

            // Format: "state:STATENAME"
            if (condition.StartsWith("state:", StringComparison.Ordinal))
            {
                string expected = condition.Substring(6);
                return currentState == expected;
            }
            return false;
        }

        private static void ExecuteEffect(string dramaId, string effect)
        {
            if (string.IsNullOrEmpty(effect)) return;

            // Effect formats:
            //   "state:PointID:NewState"      — advance a pressure point
            //   "reveal:NpcID:FactID"         — reveal witness fact
            //   "corruption:Amount"           — add corruption
            //   "close:PointID:PathID"        — mark a path closed

            var sep = effect.IndexOf(':');
            if (sep < 0) return;

            string verb = effect.Substring(0, sep);
            string rest = effect.Substring(sep + 1);

            switch (verb)
            {
                case "state":
                {
                    var parts = rest.Split(':');
                    if (parts.Length >= 2)
                        AdvancePressurePoint(dramaId, parts[0], parts[1]);
                    break;
                }
                case "reveal":
                {
                    var parts = rest.Split(':');
                    if (parts.Length >= 2)
                        RevealWitnessFact(dramaId, parts[0], parts[1]);
                    break;
                }
                case "corruption":
                {
                    if (int.TryParse(rest, out int amt))
                        AddCorruption(dramaId, amt);
                    break;
                }
                case "close":
                {
                    var parts = rest.Split(':');
                    if (parts.Length >= 2)
                        ClosePath(dramaId, parts[0], parts[1]);
                    break;
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────
        // Access and Reset
        // ─────────────────────────────────────────────────────────────────────

        public static ActiveDrama GetDrama(string dramaId) =>
            _dramas.TryGetValue(dramaId, out var d) ? d : null;

        /// <summary>Returns IDs of all registered dramas (active or not).</summary>
        public static List<string> GetAllDramaIds() =>
            new List<string>(_dramas.Keys);

        // Preview and detached travel maps must not acquire the running world's
        // residents, or activate a pressure point in that world by generating a zone.
        internal static IReadOnlyList<string> GenerationIds(OverworldZoneManager map)
            => _session.GenerationOwner == null || _session.GenerationOwner == map
                ? GetAllDramaIds() : Array.Empty<string>();

        // Testimony and the family record have one owner per world. Keep the
        // opening roll, then give each other household its own address. Never
        // use zone *generation order* to pick a home (roads can load towns early).
        internal static string HomeAt(OverworldZoneManager map, string zoneID)
        {
            var families = GenerationIds(map);
            if (families.Count == 0) return null;
            int first = ((map.WorldSeed ^ TradeFounding.Sill.GetHashCode()) & int.MaxValue) % families.Count;
            if (zoneID == TradeFounding.Sill) return families[first];
            if (families.Count < 2) return null;
            if (zoneID == TradeFounding.Wellmeet) return families[(first + 1) % families.Count];

            // Future houses get the remaining villages in authored order.
            int slot = 2;
            foreach (var place in WorldMapAuthoring.Places)
            {
                if (slot >= families.Count) break;
                string site = WorldMap.ToZoneID(place.X,place.Y);
                if (site == TradeFounding.Sill || site == TradeFounding.Wellmeet
                    || map.WorldMap.GetPOI(place.X,place.Y)?.Type != POIType.Village) continue;
                if (site == zoneID) return families[(first + slot) % families.Count];
                slot++;
            }
            return null;
        }

        // An older world can already have a family elsewhere. Leave every
        // resident and their possessions in place without adding a new copy.
        internal static bool AlreadyPlaced(OverworldZoneManager map, string family)
        {
            foreach (var pair in map.CachedZones)
            {
                if (!WorldMap.IsOverworldZoneID(pair.Key)) continue;
                foreach (var resident in pair.Value.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
                    if (resident.GetPart<HouseDramaPart>()?.DramaID == family) return true;
            }
            return false;
        }

        public static void Reset() => _session = new HouseDramaStatePart();

        internal static void BeginSession(HouseDramaStatePart part = null)
        {
            _session = part ?? new HouseDramaStatePart();
            var saved = _session.Dramas;
            _session.Dramas = new Dictionary<string, ActiveDrama>();
            // Village selection indexes this list. Always register in content order.
            foreach (var data in HouseDramaLoader.GetAll())
            {
                if (part != null && !saved.ContainsKey(data.ID)) continue;
                RegisterDrama(data);
                if (!saved.TryGetValue(data.ID, out var prior)) continue;
                var drama = _dramas[data.ID];
                // Restore results directly. Advancing a point would run costs and crossovers again.
                drama.IsActive = prior.IsActive;
                drama.CorruptionScore = prior.CorruptionScore;
                foreach (var point in prior.PressurePoints) drama.PressurePoints[point.Key] = point.Value;
                foreach (var witness in prior.WitnessKnowledge) drama.WitnessKnowledge[witness.Key] = witness.Value;
                drama.ClosedPaths = prior.ClosedPaths;
            }
        }

        internal static void BindForSave(Entity world, OverworldZoneManager map)
        {
            if (world == null || world.HasPart<HouseDramaStatePart>()) return;
            // A separate, unbound world must never borrow the live world's part.
            var bound = _session.ParentEntity == null && (_session.GenerationOwner == null || _session.GenerationOwner == map)
                ? _session : new HouseDramaStatePart();
            bound.GenerationOwner = map;
            world.AddPart(bound);
        }

        internal static void Restore(GameSessionState state)
        {
            var saved = state.World?.GetPart<HouseDramaStatePart>();
            BeginSession(saved);
            _session.GenerationOwner = state.ZoneManager;
            if (saved != null) return;

            // Pre-ledger villages don't regenerate on entry. Only the families actually
            // represented by a resident can be known to have been activated.
            BindForSave(state.World, state.ZoneManager);
            if (state.ZoneManager?.CachedZones == null) return;
            foreach (var zone in state.ZoneManager.CachedZones.Values)
                foreach (var resident in zone.GetReadOnlyEntitiesWithPart<HouseDramaPart>())
                {
                    string id = resident.GetPart<HouseDramaPart>()?.DramaID;
                    if (!string.IsNullOrEmpty(id) && !IsDramaActive(id)) ActivateDrama(id);
                }

            // Sael's only route from Breaks to After gives Theron the camp evidence.
            // After reveals the Valdris topic on entry, but its final reply is optional.
            var knowledge = state.Player?.GetPart<KnowledgePart>();
            if (!IsDramaActive("Vex") || knowledge == null) return;
            if (knowledge.Knows("vex.sael.war-camps", 3) && knowledge.Knows("vex.valdris.offer", 3))
                RevealWitnessFact("Vex", "theron", "poisons_reach_warlords");

            // Only LetterShared teaches this. The first reading already resolved it.
            if (knowledge.Knows("vex.vorus.letter", 3)
                && _dramas["Vex"].PressurePoints.TryGetValue("FounderLetter", out var letter))
            {
                letter.State = "resolved";
                letter.PathTaken = "LetterUncovered";
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Mutable family state. Definitions are supplied by HouseDramaLoader on activation.
    // ─────────────────────────────────────────────────────────────────────────

    public sealed class HouseDramaStatePart : Part, ISaveSerializable
    {
        public override string Name => "HouseDramaState";
        internal OverworldZoneManager GenerationOwner; // Runtime identity only.
        internal Dictionary<string, ActiveDrama> Dramas = new Dictionary<string, ActiveDrama>();

        public void Save(SaveWriter writer)
        {
            writer.Write(1);
            writer.Write(Dramas.Count);
            foreach (var family in Dramas)
            {
                writer.WriteString(family.Key);
                var drama = family.Value;
                writer.Write(drama.IsActive);
                writer.Write(drama.CorruptionScore);
                writer.Write(drama.PressurePoints.Count);
                foreach (var point in drama.PressurePoints.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    writer.WriteString(point.Key);
                    writer.WriteString(point.Value.State);
                    writer.WriteString(point.Value.Substate);
                    writer.WriteString(point.Value.PathTaken);
                }
                WriteSets(drama.WitnessKnowledge);
                WriteSets(drama.ClosedPaths);
            }

            void WriteSets(Dictionary<string, HashSet<string>> sets)
            {
                writer.Write(sets.Count);
                foreach (var pair in sets.OrderBy(p => p.Key, StringComparer.Ordinal))
                {
                    writer.WriteString(pair.Key);
                    writer.Write(pair.Value.Count);
                    foreach (var value in pair.Value.OrderBy(v => v, StringComparer.Ordinal)) writer.WriteString(value);
                }
            }
        }

        // SaveReader builds a detached graph first. A later parse failure must
        // leave every witness, sealed path and pressure point in the live game alone.
        public void Load(SaveReader reader)
        {
            if (reader.ReadInt() != 1) throw new InvalidDataException("Unsupported house drama version.");
            foreach (var id in Keys(reader))
            {
                var drama = new ActiveDrama { IsActive = reader.ReadBool(), CorruptionScore = reader.ReadInt() };
                if (drama.CorruptionScore < 0) throw new InvalidDataException("Negative house corruption.");
                foreach (var point in Keys(reader))
                    drama.PressurePoints.Add(point, new PressurePointState
                    {
                        State = reader.ReadString(), Substate = reader.ReadString(), PathTaken = reader.ReadString()
                    });
                ReadSets(drama.WitnessKnowledge);
                ReadSets(drama.ClosedPaths);
                Dramas.Add(id, drama);
            }

            void ReadSets(Dictionary<string, HashSet<string>> sets)
            {
                foreach (var key in Keys(reader)) sets.Add(key, new HashSet<string>(Keys(reader)));
            }
        }

        private static IEnumerable<string> Keys(SaveReader reader)
        {
            int count = reader.ReadInt();
            if (count < 0 || count > 4096) throw new InvalidDataException("Invalid house drama count.");
            var seen = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                string key = reader.ReadString();
                if (string.IsNullOrEmpty(key) || !seen.Add(key)) throw new InvalidDataException("Invalid house drama key.");
                yield return key;
            }
        }
    }

    public class ActiveDrama
    {
        public HouseDramaData Data;
        public bool IsActive;
        public Dictionary<string, PressurePointState> PressurePoints =
            new Dictionary<string, PressurePointState>();
        public Dictionary<string, HashSet<string>> WitnessKnowledge =
            new Dictionary<string, HashSet<string>>();
        public Dictionary<string, HashSet<string>> ClosedPaths =
            new Dictionary<string, HashSet<string>>();
        public int CorruptionScore;
    }

    public class PressurePointState
    {
        public string State = "dormant";
        public string Substate;
        public string PathTaken;
    }
}
