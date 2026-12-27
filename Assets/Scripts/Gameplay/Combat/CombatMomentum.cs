using System;
using System.Collections.Generic;
using System.Text;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Player practice lives in the actor's existing saved integer properties.
    /// Each key owns its clock. Reading a score never updates the save, so the
    /// cost of decay is independent of the number of idle actors and frames.
    /// </summary>
    public static class CombatMomentum
    {
        public enum Discipline { Melee, Ranged, Magic }
        public enum Family
        {
            Unarmed, ShortBlades, LongBlades, Axes, Cudgels, Glaives, Cutting, Improvised,
            Pyromancy, Cryomancy, Galvanism, Corrosion, Hydromancy, Spellcraft, Rites, Slingshot
        }

        public const int LevelSize = 100, Cap = 400, Gain = 10;
        public const int GraceTicks = 300, DecayTicks = 50;
        const string Credit = "Momentum.SpellCredit";
        const int CooldownScale = 2000; // 100 points saves 5% of base recovery.
        static readonly Discipline[] Types = (Discipline[])Enum.GetValues(typeof(Discipline));
        static readonly Family[] Families = (Family[])Enum.GetValues(typeof(Family));

        readonly struct Track
        {
            public readonly string Points, Last;
            public Track(string id)
            {
                Points = "Momentum." + id;
                Last = Points + ".Tick";
            }
        }

        static readonly Track[,] Tracks = CreateTracks();
        static Track[,] CreateTracks()
        {
            var tracks = new Track[Types.Length, Families.Length + 1];
            foreach (var type in Types)
            {
                tracks[(int)type, 0] = new Track(type.ToString());
                foreach (var family in Families)
                    tracks[(int)type, (int)family + 1] = new Track(type + "." + family);
            }
            return tracks;
        }

        static Track Key(Discipline type, Family? family) =>
            Tracks[(int)type, family.HasValue ? (int)family.Value + 1 : 0];

        public static int Points(Entity actor, Discipline type, Family? family = null)
        {
            if (actor == null || !actor.HasTag("Player")) return 0;
            var key = Key(type, family);
            int stored = Math.Min(Cap, Math.Max(0, actor.GetIntProperty(key.Points)));
            if (stored % LevelSize == 0) return stored;
            long idle = (long)WorldClock.CurrentTick - actor.GetIntProperty(key.Last) - GraceTicks;
            return stored - (int)Math.Min(stored % LevelSize, Math.Max(0L, idle) / DecayTicks);
        }

        static int Practice(Entity actor, Discipline type, Family? family)
        {
            int before = Points(actor, type, family);
            if (before == Cap) return before;
            var key = Key(type, family);
            int after = Math.Min(Cap, before + Gain);
            bool first = !family.HasValue && !actor.IntProperties.ContainsKey(key.Points);
            actor.SetIntProperty(key.Last, WorldClock.CurrentTick);
            actor.SetIntProperty(key.Points, after);
            if (after / LevelSize > before / LevelSize)
            {
                string name = family.HasValue ? type + " / " + Label(family.Value) : type.ToString();
                MessageLog.Add($"{name} reaches permanent level {after / LevelSize}!");
            }
            else if (first) MessageLog.Add($"{type} practice gained. Press F3 to see progress.");
            return before; // Only subsequent actions benefit from this one.
        }

        public static Family WeaponFamily(MeleeWeaponPart weapon, bool thrown)
        {
            string tags = weapon?.Attributes ?? "";
            bool Has(string tag) => tags.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0;
            if (Has("Unarmed")) return Family.Unarmed;
            if (Has("LongBlades")) return Family.LongBlades;
            if (Has("Axe")) return Family.Axes;
            if (Has("Glaive")) return Family.Glaives;
            if (Has("Cudgel") || Has("Bludgeoning")) return Family.Cudgels;
            if (Has("Piercing") || Has("ShortBlades")) return Family.ShortBlades;
            if (Has("Cutting")) return Family.Cutting;
            return thrown || weapon?.ParentEntity != null ? Family.Improvised : Family.Unarmed;
        }

        public static Family School(string name)
        {
            int split = name.IndexOf('_');
            return split > 0 && Enum.TryParse(name.Substring(0, split), out Family school)
                && school >= Family.Pyromancy && school <= Family.Rites ? school : Family.Spellcraft;
        }

        // Capture once at the actual attack roll. No ambient "last weapon" to
        // leak into retaliation, elemental fields or a nested off-hand hit.
        public readonly struct Strike
        {
            public readonly int Power, ClassPoints;
            internal Strike(int power, int classPoints) { Power = power; ClassPoints = classPoints; }
            public int Penetration(Random rng) => Power / LevelSize
                + (Power % LevelSize != 0 && rng.Next(LevelSize) < Power % LevelSize ? 1 : 0);
            public bool RecoverMiss(Random rng) => Power > 0 && rng.Next(10000) < Power * 15;
        }

        public static Strike Attack(Entity actor, Entity target, MeleeWeaponPart weapon,
            bool thrown, bool concealed, bool bonusDamage = false, bool slingshot = false)
        {
            if (actor == null || !actor.HasTag("Player") || target == null || actor == target
                || !target.HasTag("Creature") || target.GetStatValue("Hitpoints", 0) <= 0) return default;
            var type = thrown ? Discipline.Ranged : Discipline.Melee;
            var family = thrown && slingshot ? Family.Slingshot : WeaponFamily(weapon, thrown);
            // An invisible collision must not disclose an enemy through the reader.
            if (concealed || bonusDamage) return new Strike(Points(actor, type), Points(actor, type, family));
            return new Strike(Practice(actor, type, null), Practice(actor, type, family));
        }

        public static int AfflictionChance(int baseline, int classPoints) =>
            baseline <= 0 || baseline >= 100 ? baseline : Math.Min(100, baseline + classPoints / 25);

        // Carry sub-turn savings across spells so even short cooldowns benefit
        // at low ranks. Never change the ability definition or make a free loop.
        public static int Cast(Entity actor, string skillName, int cooldown)
        {
            if (actor == null || !actor.HasTag("Player")) return cooldown;
            int points = Practice(actor, Discipline.Magic, null);
            Practice(actor, Discipline.Magic, School(skillName));
            if (cooldown <= 1 || points == 0) return cooldown;
            int credit = Math.Max(0, actor.GetIntProperty(Credit)) % CooldownScale;
            long total = credit + (long)points * cooldown;
            actor.SetIntProperty(Credit, (int)(total % CooldownScale), removeIfZero: true);
            return Math.Max(1, cooldown - (int)(total / CooldownScale));
        }

        static string Label(Family family) => family == Family.ShortBlades ? "Short blades"
            : family == Family.LongBlades ? "Long blades" : family.ToString();

        static string Progress(int points) => points >= Cap ? $"Lv {Cap / LevelSize}    MAX"
            : $"Lv {points / LevelSize}    {points % LevelSize}/100";

        public static AnnouncementDocument Overview(Entity actor)
        {
            var sections = new List<AnnouncementSection>();
            foreach (var type in Types)
            {
                int points = Points(actor, type);
                string perk = type == Discipline.Melee ? $"+{points / 100m:0.##} penetration on average"
                    : type == Discipline.Ranged ? $"{points * 0.15m:0.##}% chance to recover a miss"
                    : $"{points * 0.05m:0.##}% shorter spell cooldowns";
                var text = new StringBuilder(perk);
                foreach (var family in Families)
                {
                    if (actor == null || !actor.IntProperties.ContainsKey(Key(type, family).Points)) continue;
                    int n = Points(actor, type, family);
                    string effect = type == Discipline.Magic && family != Family.Galvanism
                        ? "No chance rolls" : $"+{n / 25} {(n / 25 == 1 ? "point" : "points")} to affliction rolls";
                    text.Append($"\n{Label(family)}     {Progress(n)}     {effect}");
                }
                sections.Add(new AnnouncementSection($"{type}     /     {Progress(points)}", text.ToString()));
            }
            sections.Add(new AnnouncementSection("Earning levels",
                "A swing or physical throw at a visible creature earns 10 points.\n" +
                "Each successful spell earns 10, including utility spells.\n" +
                "Your type and class both gain points. Every 100 locks in a level.\n" +
                "After 300 idle ticks, lose 1 spare point every 50 ticks.\n" +
                "Each track has its own clock. Level 4 is permanent mastery.", detailsOnly: true));
            sections.Add(new AnnouncementSection("Bonuses",
                "Each level gives +1 penetration, recovers 15% of misses or\n" +
                "cuts spell cooldowns by 5%. Partial levels help immediately.\n" +
                "Fractional turns saved carry over to future spells.\n" +
                "Every 25 class points adds one percentage point to existing\n" +
                "affliction chances. A 10% confusion roll becomes 11%.\n" +
                "Using a dagger up close and throwing it train separate classes.", detailsOnly: true));
            return new AnnouncementDocument("Combat Momentum", "LEVELS STAY   /   PARTIAL PROGRESS FADES WITH TIME", sections);
        }
    }
}
