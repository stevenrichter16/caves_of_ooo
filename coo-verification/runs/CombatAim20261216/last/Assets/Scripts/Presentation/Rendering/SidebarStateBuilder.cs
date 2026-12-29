using System;
using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;

namespace CavesOfOoo.Rendering
{
    /// <summary>
    /// Builds the pure data snapshot consumed by the gameplay sidebar renderer.
    /// </summary>
    public static class SidebarStateBuilder
    {
        public const int SidebarLogMessageLimit = 30;

        /// <summary>
        /// Scratch buffer reused across <see cref="Build"/> calls so the
        /// per-frame sidebar refresh doesn't allocate a fresh
        /// <c>List&lt;MessageLog.Entry&gt;</c>. Cleared at the start of each
        /// <see cref="BuildRecentLogEntries"/> call. Safe because the
        /// returned <see cref="SidebarLogEntry"/> list is consumed
        /// synchronously by <c>SidebarRenderer.Render</c> before the next
        /// frame's Build call overwrites the buffer. Tier-B Fix #4.
        /// </summary>
        private static readonly List<MessageLog.Entry> _getRecentEntriesScratch =
            new List<MessageLog.Entry>(SidebarLogMessageLimit);

        /// <summary>
        /// Pre-allocated entry list returned by
        /// <see cref="BuildRecentLogEntries"/>. Reused per call (cleared
        /// first). Same lifetime contract as <see cref="_getRecentEntriesScratch"/>.
        /// </summary>
        private static readonly List<SidebarLogEntry> _logEntryScratch =
            new List<SidebarLogEntry>(SidebarLogMessageLimit);

        private static readonly (string Name, int X, int Y)[] Compass =
        {
            ("N", 0, -1), ("NE", 1, -1), ("E", 1, 0), ("SE", 1, 1),
            ("S", 0, 1), ("SW", -1, 1), ("W", -1, 0), ("NW", -1, -1)
        };

        // Resolve from the live board. A held stick is a direction, never a
        // persistent reference to whoever occupied the cell on a prior frame.
        public static LookSnapshot BuildAdjacentFocus(Entity player, Zone zone, WorldCursorState cursor)
        {
            if (cursor?.Active != true || cursor.Mode != WorldCursorMode.InspectTarget
                || zone == null || cursor.Zone != zone || player == null) return null;
            var origin = zone.GetEntityCell(player);
            if (origin == null || origin.X != cursor.AnchorX || origin.Y != cursor.AnchorY) return null;
            int dx = cursor.X - origin.X, dy = cursor.Y - origin.Y;
            foreach (var direction in Compass)
            {
                if (direction.X != dx || direction.Y != dy) continue;
                var cell = zone.GetCell(cursor.X, cursor.Y);
                var contact = player.GetPart<PhysicsPart>()?.VisibleMeleeContact(zone, cell);
                if (contact == null) return null;
                return new LookSnapshot(cell.X, cell.Y, direction.Name + "  " + contact.GetDisplayName(),
                    HealthReadout.CreatureCondition(contact), Array.Empty<string>(), contact, cell);
            }
            return null;
        }

        /// <summary>Read the current sight line, never a retained target. The
        /// cast itself resolves against the world when a direction is committed.</summary>
        public static LookSnapshot BuildSpellFocus(Entity player, Zone zone, ActivatedAbility pending)
        {
            if (pending == null || !pending.IsUsable || player == null || zone == null
                || player.GetPart<ActivatedAbilitiesPart>()?.GetAbility(pending.ID) != pending)
                return null;
            var skill = player.GetPart<SkillsPart>()?.GetSkill(pending.SourcePowerClass);
            if (!(skill is IFirstContactSpell spell) || skill.ActivatedAbilityID != pending.ID)
                return null;
            var origin = zone.GetEntityCell(player);
            if (origin == null || !origin.IsVisible || !origin.Explored) return null;
            var spec = skill.DeclareActivatedAbility(player);
            if (spec == null || spec.Command != pending.Command) return null;

            var lines = new List<string>(10) { spell.FirstContactHint, "First visible in each line" };
            List<string> distant = null;
            foreach (var direction in Compass)
            {
                // Follow sight only as far as the first disclosed contact or
                // gap. Range still limits the cast, even when sight goes farther.
                var target = SkillLine.FirstVisibleContact(origin, player, direction.X, direction.Y,
                    Math.Max(Zone.Width, Zone.Height), out int distance, out bool blocked);
                if (target == null && !blocked) continue;
                const int rowWidth = 26;
                if (distance > spec.Range)
                {
                    if (target == null || !target.HasTag("Creature")) continue;
                    const string suffix = " (too far)";
                    (distant ??= new List<string>()).Add(HudHotbarPresentation.Fit(
                        direction.Name + " " + distance + "  " + target.GetDisplayName(), rowWidth - suffix.Length) + suffix);
                    continue;
                }
                string name = target == null ? "blocked" : target.GetDisplayName();
                lines.Add(HudHotbarPresentation.Fit(direction.Name + " " + distance + "  " + name, rowWidth));
            }
            if (distant != null) lines.AddRange(distant);
            if (lines.Count == 2) lines[1] = "No visible targets in line.";
            return new LookSnapshot(origin.X, origin.Y, skill.DisplayName + " - range " + spec.Range,
                "", lines, null, origin);
        }

        public static SidebarSnapshot Build(
            Entity player,
            Zone zone,
            LookSnapshot currentLookSnapshot,
            int maxRecentMessages = SidebarLogMessageLimit,
            bool showThoughts = false)
        {
            // The sidebar needs authoritative vitals, not item categories,
            // actions, equipment display rows or a paperdoll. Query mutable
            // weight/defense directly so changes do not depend on revision hooks.
            var inventory = player?.GetPart<InventoryPart>();
            bool hasInventory = inventory != null;

            var vitalLines = new List<string>(5)
            {
                ComposeDualLine("HP", hasInventory ? ReadVitalStat(player, "Hitpoints", "HP", "0") : "0", "MP", hasInventory ? ReadVitalStat(player, "MP", "MP", "-") : "-"),
                ComposeDualLine("LV", hasInventory ? ReadVitalStat(player, "Level", "LV", GetLevel(player).ToString()) : GetLevel(player).ToString(), "XP", GetXpLine(player)),
                ComposeDualLine("AV", hasInventory ? CombatSystem.GetAV(player).ToString() : "0", "DV", hasInventory ? CombatSystem.GetDV(player).ToString() : "0"),
                ComposeDualLine(
                    "WT",
                    hasInventory ? inventory.GetCarriedWeight() + "/" + inventory.GetMaxCarryWeight() : "0/0",
                    "DR",
                    hasInventory ? TradeSystem.GetDrams(player).ToString() : "0"),
                "TIME " + WorldClock.BandName(WorldClock.GetBand(WorldClock.CurrentTick), WorldMap.GetDepth(zone?.ZoneID))
            };

            string haul = InventoryDecisionDetails.Haul(player, zone);
            if (!string.IsNullOrEmpty(haul))
            {
                var grip = player.GetPart<DragPart>();
                vitalLines.Add("HAUL -" + grip.AppliedPenalty + " Sp " + grip.Dragged.GetDisplayName());
            }
            string statusText = BuildStatusText(player);
            LookSnapshot focusSnapshot = currentLookSnapshot ?? BuildFallbackFocus(player, zone);
            IReadOnlyList<SidebarLogEntry> logEntries = BuildRecentLogEntries(maxRecentMessages);

            // Phase 10 — when the 't' toggle is on, populate thought entries
            // so the sidebar renderer swaps LOG for THOUGHTS in the bottom
            // panel. Null (default) → LOG mode. Populated → THOUGHTS mode.
            IReadOnlyList<SidebarThoughtEntry> thoughtEntries =
                showThoughts ? BuildThoughtEntries(zone) : null;

            return new SidebarSnapshot(
                vitalLines, statusText, focusSnapshot, logEntries, thoughtEntries);
        }

        /// <summary>
        /// Gather one <see cref="SidebarThoughtEntry"/> per Creature-tagged
        /// entity with a <see cref="BrainPart"/>, sorted alphabetically by
        /// display name so the panel doesn't jitter as entities tick in
        /// different orders between turns.
        /// </summary>
        private static IReadOnlyList<SidebarThoughtEntry> BuildThoughtEntries(Zone zone)
        {
            var result = new List<SidebarThoughtEntry>();
            if (zone == null) return result;

            foreach (var entity in zone.GetReadOnlyEntities())
            {
                if (entity == null) continue;
                if (!entity.HasTag("Creature")) continue;
                var brain = entity.GetPart<BrainPart>();
                if (brain == null) continue;

                string name = entity.GetDisplayName() ?? entity.BlueprintName ?? "?";
                result.Add(new SidebarThoughtEntry(name, brain.LastThought ?? string.Empty));
            }
            result.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            return result;
        }

        private static string ReadVitalStat(Entity player, string name, string label, string fallback)
        {
            if (player?.Statistics == null)
                return fallback;

            // Match InventoryScreenData's canonical-priority and case-insensitive
            // labels, including legacy HP/LV aliases, without constructing or
            // sorting a full stat display list.
            string foundName = name;
            if (!player.Statistics.TryGetValue(name, out Stat stat))
            {
                foundName = null;
                foreach (var pair in player.Statistics)
                {
                    if (!string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(pair.Key, label, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (foundName != null && StringComparer.OrdinalIgnoreCase.Compare(pair.Key, foundName) >= 0)
                        continue;
                    foundName = pair.Key;
                    stat = pair.Value;
                }
                if (foundName == null)
                    return fallback;
            }
            if (stat == null)
                return "0";
            if (string.Equals(foundName, "Hitpoints", StringComparison.OrdinalIgnoreCase))
                return stat.Value + "/" + (stat.Max > 0 ? stat.Max : stat.Value);
            return stat.Value.ToString();
        }

        private static int GetLevel(Entity player)
        {
            return player?.GetStatValue("Level", 1) ?? 1;
        }

        private static string GetXpLine(Entity player)
        {
            int level = GetLevel(player);
            int xp = player?.GetStat("Experience")?.Value ?? 0;
            int next = LevelingSystem.XPToNextLevel(level);
            return xp + "/" + next;
        }

        /// <summary>
        /// Reusable scratch buffer for <see cref="ComposeDualLine"/>. Avoids
        /// the 5-fragment string-concatenation chain that would allocate
        /// 4 intermediate strings per vital line × 4 lines per sidebar
        /// build × every-frame Build = significant GC pressure. The
        /// builder is cleared at the start of each compose call.
        /// </summary>
        private static readonly StringBuilder _dualLineScratch = new StringBuilder(64);

        private static string ComposeDualLine(string leftLabel, string leftValue, string rightLabel, string rightValue)
        {
            _dualLineScratch.Clear();
            _dualLineScratch.Append(leftLabel).Append(' ').Append(leftValue ?? "-")
                            .Append(" | ")
                            .Append(rightLabel).Append(' ').Append(rightValue ?? "-");
            return _dualLineScratch.ToString();
        }

        // Status-text cache: skip the sort + join when the effect set hasn't
        // changed since the last frame. Idle play has the same effects every
        // frame; combat changes them rarely (one effect-tick per turn).
        // Comparing the per-effect TickEnds + display names catches both
        // adds, removes, and tick decrements without rebuilding the string.
        private static readonly List<string> _statusNamesScratch = new List<string>(8);
        private static readonly HashSet<string> _statusSeenScratch =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static string _statusTextCache;
        private static int _statusEffectsCacheHash;

        private static string BuildStatusText(Entity player)
        {
            var effectsPart = player?.GetPart<StatusEffectsPart>();
            if (effectsPart == null || effectsPart.EffectCount <= 0)
                return "-";

            IReadOnlyList<Effect> effects = effectsPart.GetAllEffects();

            // Cheap hash over (count, name, duration) to catch both list
            // changes and visible state mutations (effect ticked down →
            // duration shifted). False positives are fine — they just
            // rebuild the string. False negatives would show stale status
            // text; the per-effect Duration update on each tick prevents
            // that.
            int hash = effects.Count;
            unchecked
            {
                for (int i = 0; i < effects.Count; i++)
                {
                    var e = effects[i];
                    if (e == null) continue;
                    hash = hash * 31 + (e.DisplayName != null ? e.DisplayName.GetHashCode() : 0);
                    hash = hash * 31 + e.Duration;
                }
            }
            if (hash == _statusEffectsCacheHash && _statusTextCache != null)
                return _statusTextCache;

            // Cache miss — rebuild. Reuse scratch list and hash set.
            var names = _statusNamesScratch;
            var seen = _statusSeenScratch;
            names.Clear();
            seen.Clear();
            for (int i = 0; i < effects.Count; i++)
            {
                string name = effects[i]?.DisplayName;
                if (string.IsNullOrWhiteSpace(name) || !seen.Add(name))
                    continue;
                names.Add(name);
            }

            string result = names.Count == 0 ? "-" : string.Join(", ", names);
            _statusTextCache = result;
            _statusEffectsCacheHash = hash;
            return result;
        }

        private static LookSnapshot BuildFallbackFocus(Entity player, Zone zone)
        {
            if (player == null || zone == null)
            {
                return new LookSnapshot(
                    -1,
                    -1,
                    "No focus",
                    "There is nothing to inspect.",
                    new List<string>(),
                    null,
                    null);
            }

            (int x, int y) = zone.GetEntityPosition(player);
            if (!zone.InBounds(x, y))
            {
                return new LookSnapshot(
                    -1,
                    -1,
                    "No focus",
                    "There is nothing to inspect.",
                    new List<string>(),
                    null,
                    null);
            }

            // Automatic focus runs every frame. Deliberate Looks can inspect
            // the basin; the map already paints its turn-based activity.
            return LookQueryService.BuildSnapshot(player, zone, x, y, includeFishActivity: false);
        }

        private static readonly IReadOnlyList<SidebarLogEntry> _logEntryView = _logEntryScratch.AsReadOnly();
        private static long _lastLogRevision = -1;
        private static int _lastLogLimit = -1;

        private static IReadOnlyList<SidebarLogEntry> BuildRecentLogEntries(int maxRecentMessages)
        {
            int limit = Math.Max(0, maxRecentMessages);
            if (_lastLogRevision == MessageLog.Revision && _lastLogLimit == limit) return _logEntryView;
            _lastLogRevision = MessageLog.Revision; _lastLogLimit = limit;
            var raw = _getRecentEntriesScratch;
            MessageLog.GetRecentEntries(limit, raw);

            var entries = _logEntryScratch;
            entries.Clear();
            if (raw.Count == 0)
                return _logEntryView;

            for (int i = raw.Count - 1; i >= 0; i--)
            {
                string currentText = raw[i].Text;
                int currentTick = raw[i].Tick;
                int currentSerial = raw[i].Serial;
                int count = 1;

                while (i - 1 >= 0 && raw[i - 1].Tick == currentTick &&
                    string.Equals(raw[i - 1].Text, currentText, StringComparison.Ordinal))
                {
                    count++;
                    i--;
                }

                entries.Add(new SidebarLogEntry(currentText, currentTick, count, currentSerial));
            }

            return _logEntryView;
        }
    }
}
