using System;

namespace CavesOfOoo.Core
{
    /// <summary>A voluntary promise to a particular Sill resident, and the first sound heard afterward.</summary>
    public static class SillSoundAccount
    {
        const string Issuer = "SillSoundIssuer";
        const string IssuerName = "SillSoundIssuerName";
        const string Heard = "SillSoundObservation";
        const string Filed = "SillSoundFiled";
        const string Witness = "SillSoundWitness";

        public static bool CanBegin(Entity player) => player?.HasTag("Player") == true
            && !string.IsNullOrWhiteSpace(player.ID) && string.IsNullOrEmpty(player.GetProperty(Issuer));

        internal static bool CanBegin(Entity player, Entity scribe) => CanBegin(player) && AtResident(player, scribe)
            && string.IsNullOrEmpty(scribe.GetProperty(Witness));

        internal static bool Begin(Entity player, Entity scribe)
        {
            if (!CanBegin(player, scribe)) return false;
            player.Properties[Issuer] = scribe.ID;
            player.Properties[IssuerName] = scribe.GetProperty("LocalPersonalName");
            scribe.Properties[Witness] = player.ID;
            return true;
        }

        static bool AtResident(Entity player, Entity scribe)
        {
            var zone = player?.SpatialZone;
            var manager = WorldLocationContext.For(zone);
            return zone?.ZoneID == SillCourtComposition.ZoneID && manager?.ActiveZone == zone
                && scribe != null && !string.IsNullOrWhiteSpace(scribe.ID) && SecondExplorationActions.Live(scribe)
                && !FactionManager.IsHostile(scribe, player) && WorldResourceActions.Nearby(player, scribe, zone)
                && CivilianAidPart.FindSillScribe(zone, manager) == scribe;
        }

        static bool SameAccount(Entity player, Entity scribe) => scribe != null && player != null
            && !string.IsNullOrEmpty(scribe.ID) && !string.IsNullOrEmpty(player.ID)
            && player.GetProperty(Issuer) == scribe.ID && scribe.GetProperty(Witness) == player.ID;

        public static bool IsOpenFor(Entity player, Entity scribe) => SameAccount(player, scribe)
            && player.GetIntProperty(Filed) == 0;
        public static string Observation(Entity player) => player?.GetProperty(Heard) ?? "";
        public static bool CanFile(Entity player, Entity scribe) => IsOpenFor(player, scribe) && Observation(player).Length > 0;
        public static bool IsFiledWith(Entity player, Entity scribe) => SameAccount(player, scribe)
            && player.GetIntProperty(Filed) == 1 && Observation(player).Length > 0 && scribe.GetProperty(Heard) == Observation(player);

        internal static bool File(Entity player, Entity scribe)
        {
            if (!CanFile(player, scribe) || !AtResident(player, scribe)) return false;
            scribe.Properties[Heard] = Observation(player);
            player.IntProperties[Filed] = 1;
            return true;
        }

        // Called only by the two physical sound emissions. Reading folklore, seeing
        // an animal, restoring a save, and a hearing before the promise have no receipt.
        internal static void LogHearing(Entity player, Zone zone, string line)
        {
            string band = NoteFirstHearing(player, zone);
            MessageLog.Add(line);
            if (band != null) MessageLog.Add("Heard at " + band + ". You note the place for " + player.GetProperty(IssuerName) + ". [Q], [Tab] Field Notes.");
        }

        static string NoteFirstHearing(Entity player, Zone zone)
        {
            if (!WorldAmbience.IsPresentPlayer(player, zone) || string.IsNullOrEmpty(player.GetProperty(Issuer))
                || string.IsNullOrEmpty(player.GetProperty(IssuerName)) || player.GetIntProperty(Filed) != 0 || Observation(player).Length > 0) return null;
            var (x, y, depth) = WorldMap.FromZoneID(zone.ZoneID);
            if (!WorldMapAuthoring.InBounds(x, y) || depth < 0) return null;
            var band = WorldClock.BandName(WorldClock.GetBand(WorldClock.CurrentTick), depth);
            var map = WorldLocationContext.For(zone)?.WorldMap;
            string place = map != null ? new WorldMapZoneBuilder(map).GetCellAppearance(x, y).displayName
                : WorldMapZoneBuilder.GetBiomeRender(WorldMapAuthoring.BiomeAt(x, y)).displayName;
            string ground = depth == 0 ? $"on the surface at {place}" : $"at depth {depth} beneath {place}";
            player.Properties[Heard] = $"At {band} I heard sari, sari {ground}, world-map cell ({x},{y}).";
            return band;
        }

        public static string[] Read(Entity player)
        {
            string name = player?.GetProperty(IssuerName);
            if (string.IsNullOrEmpty(name)) return Array.Empty<string>();
            string heard = Observation(player);
            if (heard.Length == 0) return new[] { "I told " + name + ", the scribe in Sill, I would note where and when I heard the sound again." };
            return new[] { heard + (player.GetIntProperty(Filed) == 1
                ? " " + name + " entered my account in Sill's record."
                : " I promised to tell " + name + ", the scribe in Sill.") };
        }

        internal static bool Retain(OverworldZoneManager manager, string id) => id == SillCourtComposition.ZoneID
            && manager.CachedZones.TryGetValue(id, out var zone)
            && !string.IsNullOrEmpty(CivilianAidPart.FindSillScribe(zone, manager)?.GetProperty(Witness));
    }
}
