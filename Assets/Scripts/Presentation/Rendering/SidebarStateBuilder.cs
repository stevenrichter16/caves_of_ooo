using System;
using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using WallPlacement = CavesOfOoo.Skills.Cryomancy_GlacialWall.Placement;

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
                var cell=cursor.FocusCell(player);
                if (cell==null || cell.Level!=origin.Level) return null;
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
            if (skill == null || skill.ActivatedAbilityID != pending.ID
                || (!(skill is IFirstContactSpell) && !(skill is IWholeLineSpell)
                    && !(skill is IReachAttackSkill) && !(skill is Cryomancy_GlacialWall))) return null;
            var origin = zone.GetEntityCell(player);
            if (origin == null || !origin.IsVisible || !origin.Explored) return null;
            var spec = skill.DeclareActivatedAbility(player);
            if (spec == null || spec.Command != pending.Command) return null;

            if (skill is Cryomancy_GlacialWall)
                return WallFocus(origin, spec);
            if (skill is IWholeLineSpell sweep)
                return WholeLineFocus(player, origin, spec, sweep.LineAim);

            var reach = skill as IReachAttackSkill;
            if (reach != null && (spec.TargetingMode != AbilityTargetingMode.DirectionLine || reach.MeleeReach < 1
                || !SkillCombatHelpers.IsPlacedSkillOwner(player, zone))) return null;
            int range = reach?.MeleeReach ?? spec.Range;
            string header = reach == null ? skill.DisplayName + " - range " + range : spec.DisplayName + " - reach " + range;
            if (reach?.MissingRequirement(player) is string missing)
                return new LookSnapshot(origin.X, origin.Y, header, "", new[] { missing }, null, origin);

            string hint = reach == null ? ((IFirstContactSpell)skill).FirstContactHint : "Strike without moving.";
            var lines = new List<string>(10) { hint, "First visible in each line" };
            List<string> distant = null;
            foreach (var direction in Compass)
            {
                // A blade passes over loose items, a spell may hit them.
                // Both previews stop at gaps in sight and prioritize nearby contacts.
                bool blocked = false;
                int distance;
                var target = reach != null
                    ? LineTargeting.FirstVisibleMeleeContact(origin, player, direction.X, direction.Y, out distance)
                    : SkillLine.FirstVisibleContact(origin, player, direction.X, direction.Y,
                        Math.Max(Zone.Width, Zone.Height), out distance, out blocked, aimAtCoals: skill is Pyromancy_Kindle);
                if (target == null && !blocked) continue;
                if (distance > range)
                {
                    if (target == null || !target.HasTag("Creature")) continue;
                    (distant ??= new List<string>()).Add(SpellContactRow(direction.Name, distance, target, " (too far)"));
                    continue;
                }
                lines.Add(SpellContactRow(direction.Name, distance, target));
            }
            if (distant != null) lines.AddRange(distant);
            if (lines.Count == 2) lines[1] = "No visible targets in line.";
            return new LookSnapshot(origin.X, origin.Y, header, "", lines, null, origin);
        }

        private static LookSnapshot WallFocus(Cell origin, ActivatedAbilitySpec spec)
        {
            var lines = new List<string>(10) { "Face  Left   Mid    Right" };
            foreach (var direction in Compass)
            {
                var (name, dx, dy) = direction;
                string prefix = name.PadRight(6);
                var path = Cryomancy_GlacialWall.Approach(origin, dx, dy, observedOnly: true);
                if (path != WallPlacement.Ice)
                {
                    lines.Add(prefix + (path == WallPlacement.Unknown ? "Out of sight" :
                        path == WallPlacement.Edge ? "Off map" : "Path blocked"));
                    continue;
                }

                var left = Cryomancy_GlacialWall.Slot(origin, dx, dy, -1, true, out _);
                var mid = Cryomancy_GlacialWall.Slot(origin, dx, dy, 0, true, out _);
                var right = Cryomancy_GlacialWall.Slot(origin, dx, dy, 1, true, out _);
                lines.Add(prefix + (Closed(left) && Closed(mid) && Closed(right)
                    ? "No room" : Mark(left).PadRight(7) + Mark(mid).PadRight(7) + Mark(right)));
            }
            lines.Add("As seen. ? = out of sight");
            return new LookSnapshot(origin.X, origin.Y, spec.DisplayName + " - " + spec.Range + " ahead",
                "", lines, null, origin);

            static bool Closed(WallPlacement slot) => slot != WallPlacement.Ice && slot != WallPlacement.Unknown;
            static string Mark(WallPlacement slot) => slot switch
            {
                WallPlacement.Ice => "ice",
                WallPlacement.Gap => "gap",
                WallPlacement.Solid => "solid",
                WallPlacement.Edge => "edge",
                _ => "?"
            };
        }

        // Keep the distance and the reason intact. A resident's profession
        // is less useful here than their name when space is tight.
        private static string SpellContactRow(string side, int distance, Entity target, string suffix = "")
        {
            const int width = 26;
            string prefix = side + " " + distance + "  ";
            string name = target == null ? "blocked" : target.GetDisplayName();
            int room = width - prefix.Length - suffix.Length;
            if (name.Length > room && target?.HasTag("Creature") == true)
            {
                int title = name.IndexOf(", ", StringComparison.Ordinal);
                if (title > 0)
                {
                    name = name.Substring(0, title);
                    int space = name.LastIndexOf(' ');
                    if (name.Length > room && space > 0 && space + 1 < name.Length)
                        name = name.Substring(0, space + 2) + ".";
                }
            }
            return prefix + HudHotbarPresentation.Fit(name, room) + suffix;
        }

        private static LookSnapshot WholeLineFocus(Entity player, Cell origin,
            ActivatedAbilitySpec spec, WholeLineAim aim)
        {
            var contacts = new List<(Entity Target, int Distance)>();
            var rows = new List<(string Side, int Distance, Entity Target, string Barrier)>(8);
            foreach (var direction in Compass)
            {
                SkillLine.VisibleContacts(origin, player, direction.X, direction.Y, spec.Range,
                    contacts, out int distance, out bool blocked);
                string side = direction.Name;
                // Oilmark needs a square of open floor before applying oil to
                // anything. Other spells can hit even a solid first contact.
                if (blocked && distance == 1 && aim.Requirement == LineRequirement.OpenGround) contacts.Clear();
                if (contacts.Count == 0 && blocked)
                {
                    string label = side + " " + distance + "  blocked";
                    if (aim.Requirement != LineRequirement.Contact && distance > 1)
                        label = side + "  " + (distance - 1) + " open tile" + (distance == 2 ? "" : "s") + " then stop";
                    rows.Add((side, distance, null, label));
                    continue;
                }
                foreach (var contact in contacts)
                    rows.Add((side, contact.Distance, contact.Target, null));
            }

            // Eleven lines including the header. Reserve one row per direction,
            // then use the space left over to name additional visible contacts.
            var lines = new List<string>(10) { aim.Hint, "Visible targets by line" };
            int extra = Math.Max(0, rows.Count - 8);
            for (int i = 0; i < rows.Count; i++)
            {
                int skipped = 0;
                while (skipped < extra && i + skipped + 1 < rows.Count
                    && rows[i + skipped + 1].Side == rows[i].Side) skipped++;
                int show = i;
                // A second person behind an enemy should not disappear into
                // a count. Keep the distance of the person actually named.
                if (skipped > 0)
                    for (int j = i; j <= i + skipped; j++)
                    {
                        var target = rows[j].Target;
                        if (target != null && target.HasTag("Creature") && !FactionManager.IsHostile(player, target))
                        {
                            show = j;
                            break;
                        }
                    }
                var row = rows[show];
                string suffix = skipped == 0 ? "" : " +" + skipped + " more";
                // A large body's contacting edge need not be its anchor.
                if (aim.Pulls && row.Distance == 1 && row.Target?.HasTag("Creature") == true
                    && !row.Target.HasPart<SpatialFootprintPart>())
                    suffix = skipped == 0 ? " (no pull)" : " (no pull) +" + skipped;
                lines.Add(row.Barrier ?? SpellContactRow(row.Side, row.Distance, row.Target, suffix));
                i += skipped;
                extra -= skipped;
            }
            if (rows.Count == 0) lines[1] = "No visible targets in line.";
            return new LookSnapshot(origin.X, origin.Y, spec.DisplayName + " - range " + spec.Range,
                "", lines, null, origin);
        }

        static string TimeAndWeather(Zone zone, int tick)
        {
            string band = WorldClock.BandName(WorldClock.GetBand(tick), WorldMap.GetDepth(zone?.ZoneID));
            var weather = RegionalWeather.Current(zone, tick, RegionalWeather.PolicyVersion);
            if (!weather.Valid) return "TIME " + band;
            return "TIME " + band + (weather.Raining ? " Rain " : " Dry ") + weather.SeasonName;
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
                ComposeDualLine("AV", hasInventory ? InventoryScreenData.ArmorValueText(player) : "0", "DV", hasInventory ? CombatSystem.GetDV(player).ToString() : "0"),
                ComposeDualLine(
                    "WT",
                    hasInventory ? LoadLine(inventory) : "0/0",
                    "DR",
                    hasInventory ? TradeSystem.GetDrams(player).ToString() : "0"),
                TimeAndWeather(zone, WorldClock.CurrentTick)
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
                vitalLines, statusText, focusSnapshot, logEntries, thoughtEntries)
            {
                Discovery = player?.HasTag("Player") == true && player.SpatialZone == zone
                    ? MessageLog.RecentDiscovery(zone?.ZoneID) : null
            };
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

        private static string LoadLine(InventoryPart pack)
        {
            // WT describes how much we can both pack and walk with. Strength
            // can exceed the pack's capacity, or fall below it after an injury.
            int limit = pack.MaxWeight < 0 ? pack.GetMaxCarryWeight() : CarriedStorage.CombinedWeightLimit(pack);
            return pack.GetCarriedWeight() + "/" + (limit < 0 ? "-" : limit.ToString());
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
