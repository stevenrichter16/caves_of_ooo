using System;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Breadth pass B.4 (Docs/BREADTH-PASS.md): the *sari… sari…* as the log hears it.
    /// Canon (FELLING-WORLD-DESIGN §2.3, §6): a MessageLog ambient system whose frequency
    /// follows the authored tier — never on tier-1 farmland, audible from tier 3, loudest
    /// at the Felling-Site and the Root. Here: at the end of a player turn in a zone of
    /// tier 3 or more a line may be written (a per-mille chance by tier, lines at least
    /// <see cref="Spacing"/> turns apart), and arriving in a tier-5 place always carries it
    /// once. The endings change it: after the vessel path or Gathered it is never heard
    /// again (canon: it stops); after the practice path it is heard with its changed pitch
    /// (canon); after Kept it is heard as before (derived: sealing the Root fills no
    /// seventh — recorded as CoO-original in the plan).
    ///
    /// <para>Per player turn this does two integer reads and one hash, and parses the zone
    /// id only when the zone changes; lines are const. The roll is a hash of the zone id
    /// and the turn, so a given zone and turn always answer the same.</para>
    /// </summary>
    public static class SariAmbience
    {
        public const int MinTier = 3, ArrivalTier = 5, Spacing = 60;
        /// <summary>Arrival lines are never closer than this, so pacing across a tier-5 border does not repeat them.</summary>
        public const int ArrivalSpacing = 20;
        /// <summary>Chance per player turn, per mille, by tier 0..5.</summary>
        public static readonly int[] PerMille = { 0, 0, 0, 4, 8, 16 };

        public static readonly string[] Lines =
        {
            "Somewhere below hearing: sari... sari... The sound a name makes letting go.",
            "sari... sari... from nowhere you can point to, and then not again.",
            "The air goes thin for a breath. sari... sari...",
        };
        /// <summary>After the practice path: the sound of naming being done, not failing.</summary>
        public static readonly string[] ChangedLines =
        {
            "sari, sari: steady now, many voices far off, naming and naming.",
            "Everywhere at once and too quiet to place: sari, sari, not letting go now but holding on.",
        };
        public const string VariantPlain = "plain", VariantChanged = "changed";

        private static Zone lastZone; private static int lastTier; private static uint lastZoneHash; private static bool arrivalPending;
        private static int lastHeardTurn = int.MinValue / 2;

        public static void ResetForTests() { lastZone = null; lastTier = 0; lastZoneHash = 0; arrivalPending = false; lastHeardTurn = int.MinValue / 2; }

        /// <summary>The authored tier of a zone for the *sari*: the world map's tier table, plus one
        /// below ground (canon: sinkhole floors are surface tier + 1), capped at 5; 0 for anything
        /// that is not an overworld chunk (the world-map view, test zones).</summary>
        public static int TierOf(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId) || !WorldMap.IsOverworldZoneID(zoneId) || WorldMap.IsWorldMapZoneID(zoneId)) return 0;
            var (x, y, z) = WorldMap.FromZoneID(zoneId);
            if (x < 0 || !WorldMapAuthoring.InBounds(x, y)) return 0;
            return Math.Min(5, WorldMapAuthoring.TierAt(x, y) + (z > 0 ? 1 : 0));
        }

        /// <summary>Called by the turn manager after every actor's turn; answers only the player.
        /// Returns true when a line was written.</summary>
        public static bool OnPlayerTurnEnded(Entity actor, Zone zone, int turn)
        {
            if (actor == null || zone == null || !actor.HasTag("Player")) return false;
            if (!ReferenceEquals(zone, lastZone))
            {
                lastZone = zone; lastTier = TierOf(zone.ZoneID); lastZoneHash = Fnv(zone.ZoneID);
                arrivalPending = lastTier >= ArrivalTier;
            }
            if (lastTier < MinTier) return false;
            bool arrival = arrivalPending && turn - lastHeardTurn >= ArrivalSpacing; arrivalPending = false;
            int ending = EndingSpine.Enacted(actor);
            if (ending == EndingSpine.VesselPath || ending == EndingSpine.GatheredPath)
            {
                if (arrival && Diag.IsChannelEnabled("event"))
                    Diag.Record("event", "SariStilled", target: actor, payload: new { zone = zone.ZoneID, tier = lastTier, ending });
                return false;
            }
            uint roll = Mix(lastZoneHash, turn);
            if (!arrival && (turn - lastHeardTurn < Spacing || roll % 1000 >= (uint)PerMille[lastTier])) return false;
            bool changed = ending == EndingSpine.PracticePath;
            var lines = changed ? ChangedLines : Lines;
            MessageLog.Add(lines[(roll / 1000) % (uint)lines.Length]);
            lastHeardTurn = turn;
            if (Diag.IsChannelEnabled("event"))
                Diag.Record("event", "SariHeard", target: actor,
                    payload: new { zone = zone.ZoneID, tier = lastTier, reason = arrival ? "arrival" : "chance", variant = changed ? VariantChanged : VariantPlain, ending });
            return true;
        }

        private static uint Fnv(string s)
        {
            uint h = 2166136261; if (s == null) return h;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; }
            return h;
        }
        private static uint Mix(uint zoneHash, int turn)
        {
            unchecked
            {
                uint h = zoneHash ^ (uint)turn * 2654435761u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return h;
            }
        }
    }
}
