using System;
using System.Collections.Generic;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Static message log for combat and game messages.
    /// Tests inspect GetLast(). Runtime wires OnMessage to Debug.Log.
    /// </summary>
    public static class MessageLog
    {
        public struct Entry
        {
            public readonly string Text;
            public readonly int Tick;
            public readonly int Serial;

            public Entry(string text, int tick, int serial)
            {
                Text = text ?? string.Empty;
                Tick = tick;
                Serial = serial;
            }
        }

        private static readonly List<string> Messages = new List<string>();
        private static readonly List<int> Ticks = new List<int>();
        private static readonly List<int> Serials = new List<int>();
        private static readonly Queue<string> Announcements = new Queue<string>();
        // Kept parallel to the historical text queue; no save format changes.
        // Public Restore/Clear intentionally discard transient physical origins.
        private readonly struct AnnouncementOrigin
        {
            internal readonly string Text;internal readonly DocumentReadAudio Reading;internal readonly AnnouncementDocument Presentation;
            internal AnnouncementOrigin(string text,DocumentReadAudio reading,AnnouncementDocument presentation=null){Text=text;Reading=reading;Presentation=presentation;}
        }
        private static readonly Queue<AnnouncementOrigin> AnnouncementOrigins=new Queue<AnnouncementOrigin>();
        private static int NextSerial;
        /// <summary>In-memory change stamp for readers; not serialized.</summary>
        public static long Revision { get; private set; }
        /// <summary>Changes on Clear/Restore, even when count and serials match.</summary>
        public static long HistoryGeneration { get; private set; }
        public const int MaximumHistoryRange = 64;

        /// <summary>Copies a detached chronological range into a reusable list.
        /// Negative starts clamp to zero; nonpositive counts read nothing.
        /// A single read is capped at64 entries, with overflow-safe bounds.</summary>
        public static int CopyEntryRange(int start, int count, List<Entry> output)
        {
            if (output == null) return 0;
            output.Clear();
            if (count <= 0) return 0;
            start = Math.Max(0, Math.Min(start, Messages.Count));
            int length = Math.Min(Math.Min(count, MaximumHistoryRange), Messages.Count - start);
            for (int i = 0; i < length; i++)
            {
                int index = start + i;
                output.Add(new Entry(Messages[index], index < Ticks.Count ? Ticks[index] : 0,
                    index < Serials.Count ? Serials[index] : index));
            }
            return length;
        }


        /// <summary>
        /// Callback fired when a new message is added.
        /// Wire this to Debug.Log in GameBootstrap for console output.
        /// </summary>
        public static Action<string> OnMessage;

        /// <summary>
        /// Source of the current game tick — wired at bootstrap so the log can
        /// stamp each message with the turn/tick it occurred on. Returns 0
        /// if unwired (e.g. in tests).
        /// </summary>
        public static Func<int> TickProvider;

        /// <summary>
        /// Stamp that increments every time an announcement (critical event)
        /// is posted. UI consumers compare against a cached value to detect
        /// new announcements and flash accordingly.
        /// </summary>
        public static int FlashStamp;

        public static void Add(string message) => AddRaw(PlayerMessageGrammar.Normalize(message));

        // Combat may cover World just as an observation is made. Keep up to two
        // lines from the latest event for the live sidebar. These are the actual
        // earned notices, never reconstructed from today's world or from a save.
        internal sealed class Discovery
        {
            public readonly string ZoneId, Previous, Latest;
            public readonly int Tick, Count, Serial;
            internal Discovery(string zoneId, string text, int tick, Discovery prior)
            {
                ZoneId = zoneId;
                Tick = tick;
                Serial = NextSerial;
                Latest = text;
                bool together = prior != null && prior.ZoneId == zoneId && prior.Tick == tick;
                Count = together ? prior.Count + 1 : 1;
                Previous = together ? prior.Latest : null;
            }
        }
        static Discovery discovery;

        internal static void AddDiscovery(Zone zone, string text)
        {
            if (!Observed || string.IsNullOrWhiteSpace(text)) return;
            discovery = new Discovery(zone?.ZoneID, text, TickProvider?.Invoke() ?? 0, discovery);
            Add("You notice: " + text);
        }

        internal static Discovery RecentDiscovery(string zoneId)
        {
            if (discovery == null || zoneId == null || zoneId != discovery.ZoneId) return null;
            int age = (TickProvider?.Invoke() ?? 0) - discovery.Tick;
            return age >= 0 && age < 30 ? discovery : null;
        }

        /// <summary>Report an entity's local effect without revealing an unseen
        /// NPC. This gates text only; simulation and diagnostics remain native.</summary>
        public static void AddObserved(Entity owner, string message)
        {
            if (CanObserve(owner)) Add(message);
        }

        // A lethal effect may remove its subject from the zone before it can be reported.
        // A cached departure cell can retain last frame's visibility bits.
        // Those bits are never an observer of a later incident.
        internal static bool AwayFromPlayer(Zone zone) => zone != null
            && WorldLocationContext.For(zone) is { } map && map.ActiveZone != zone
            && map.CachedZones.TryGetValue(zone.ZoneID, out var attached) && attached == zone;

        internal static bool CanObserve(Entity owner)
        {
            if (owner == null || unobserved > 0) return false;
            if (owner.HasTag("Player")) return true;
            var zone = owner.SpatialZone;
            if (zone == null)
            {
                // A carried object has no cell. Validate both ends of the direct
                // link so a dropped item or someone else's pack stays private.
                var physics = owner.GetPart<PhysicsPart>();
                var carrier = physics?.InInventory ?? physics?.Equipped;
                if (carrier?.HasTag("Player") != true || owner.HasTag("Creature")) return false;
                if (physics.InInventory != null)
                    return physics.Equipped == null && carrier.GetPart<InventoryPart>()?.Objects.Contains(owner) == true;
                return InventorySystem.IsEquipped(carrier, owner);
            }

            if (AwayFromPlayer(zone)) return false;
            var cell = zone.GetEntityCell(owner);
            if (cell == null || cell.ParentZone != zone || !cell.Objects.Contains(owner)
                || owner.GetPart<RenderPart>()?.Visible == false) return false;
            // A large body can extend into view while its anchor is hidden.
            return cell.IsVisible || (owner.HasPart<SpatialFootprintPart>() && VisibleContact(owner, zone));
        }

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

        // Give a direction only when the traveler could confuse two nearby creatures.
        // Snapshot the name at contact, before a reply or a lethal hit removes the actor.
        internal static string CombatName(Entity subject, Entity other, Zone zone)
            => CombatName(subject, other, zone, out _);

        internal static string CombatName(Entity subject, Entity other, Zone zone, out bool concealed)
        {
            concealed = false;
            if (subject == null) return "something";
            if (other?.HasTag("Player") != true || subject.HasTag("Player") || !subject.HasTag("Creature"))
                return subject.GetDisplayName();

            var origin = zone?.GetEntityCell(other);
            if (origin == null) return subject.GetDisplayName();
            Cell contact = null;
            foreach (var cell in zone.GetOccupiedCells(subject))
            {
                if (!ThrowTrajectory.IsKnownOwner(cell, subject)) continue;
                contact = cell;
                if (Math.Abs(cell.X - origin.X) <= 1 && Math.Abs(cell.Y - origin.Y) <= 1) break;
            }
            if (contact == null)
            {
                concealed = true;
                return "something";
            }

            return DistinguishNeighbor(subject, other, zone, origin, contact);
        }

        // A landing can be at the edge of a large body, and a reaction may move
        // the entrant again. Resolve the visible name at the actual contact now.
        internal static string LandingName(Entity subject, Cell contact)
        {
            if (subject == null) return null;
            if (subject.HasTag("Player")) return subject.GetDisplayName();
            if (!ThrowTrajectory.IsKnownOwner(contact, subject)) return null;
            var zone = contact.ParentZone;
            if (zone != null && subject.HasTag("Creature"))
            {
                // The traveler need not be either participant in a ground reaction.
                for (int y = contact.Y - 1; y <= contact.Y + 1; y++)
                for (int x = contact.X - 1; x <= contact.X + 1; x++)
                {
                    var cell = zone.GetCell(x, y);
                    if (cell == null) continue;
                    foreach (var viewer in cell.Objects)
                        if (viewer.HasTag("Player"))
                            return DistinguishNeighbor(subject, viewer, zone, cell, contact);
                }
            }
            return subject.GetDisplayName();
        }

        static string DistinguishNeighbor(Entity subject, Entity other, Zone zone, Cell origin, Cell contact)
        {
            string name = subject.GetDisplayName();
            int dx = contact.X - origin.X, dy = contact.Y - origin.Y;
            if (Math.Abs(dx) > 1 || Math.Abs(dy) > 1 || (dx == 0 && dy == 0)) return name;
            for (int y = origin.Y - 1; y <= origin.Y + 1; y++)
            for (int x = origin.X - 1; x <= origin.X + 1; x++)
            {
                var cell = zone.GetCell(x, y);
                if (cell == null || !cell.IsVisible || !cell.Explored) continue;
                foreach (var candidate in cell.Occupants)
                {
                    if (candidate == subject || candidate == other || !cell.ShowsOccupant(candidate)
                        || !candidate.HasTag("Creature")) continue;
                    if (string.Equals(candidate.GetDisplayName(), name, StringComparison.OrdinalIgnoreCase))
                        return name + " (" + SoundingRodPart.Bearing(dx, dy) + ")";
                }
            }
            return name;
        }

        // During an unobserved world action even legacy unconditional messages
        // and announcements must stay out of the player's saved history.
        // Keep diagnostics and simulation active, and restore scope on throws.
        [ThreadStatic] static int unobserved;
        internal static bool Observed => unobserved == 0;
        internal static IDisposable WithoutObserver() => new UnobservedScope();
        sealed class UnobservedScope : IDisposable
        {
            bool open = true;
            internal UnobservedScope() { unobserved++; }
            public void Dispose()
            {
                if (!open) return;
                open = false;
                unobserved--;
            }
        }

        private static void AddRaw(string message)
        {
            if (unobserved > 0) return;
            Messages.Add(message);
            Ticks.Add(TickProvider != null ? TickProvider() : 0);
            Serials.Add(NextSerial++);
            unchecked { Revision++; }
            OnMessage?.Invoke(message);
        }

        /// <summary>
        /// Adds a message to both the regular log and the announcement queue.
        /// Announcements are displayed as modal popups by AnnouncementUI.
        /// </summary>
        public static void AddAnnouncement(string message)=>AddAnnouncement(message,null);
        internal static void AddAnnouncement(string message,DocumentReadAudio reading)=>EnqueueAnnouncement(message,reading,null);
        /// <summary>Retains exact authored log text while attaching an optional transient reader snapshot.</summary>
        public static void AddPresentedAnnouncement(string message,AnnouncementDocument presentation)
            =>EnqueueAnnouncement(message,null,presentation);
        private static void EnqueueAnnouncement(string message,DocumentReadAudio reading,AnnouncementDocument presentation)
        {
            if (unobserved > 0) return;
            // The popup queue retains the full fallback text. For an Examine with
            // optional details, the sidebar records the action instead of repeating the reader.
            AddRaw(presentation?.HasDetails == true && presentation.Kind == "EXAMINE"
                ? $"Examined {presentation.Title}." : message);
            // Historical test/diagnostic snapshots can directly restore the
            // private string queue. Any mismatch loses audio authority safely.
            if(AnnouncementOrigins.Count!=Announcements.Count)
            {AnnouncementOrigins.Clear();foreach(var text in Announcements)AnnouncementOrigins.Enqueue(new AnnouncementOrigin(text,null));}
            Announcements.Enqueue(message);
            AnnouncementOrigins.Enqueue(new AnnouncementOrigin(message,reading,presentation));
            FlashStamp++;
        }

        public static bool HasPendingAnnouncement => Announcements.Count > 0;

        public static string ConsumeAnnouncement()=>ConsumeAnnouncement(out _);
        internal static string ConsumeAnnouncement(out DocumentReadAudio reading)
            =>ConsumeAnnouncementWithPresentation(out reading,out _);
        internal static string ConsumeAnnouncementWithPresentation(out DocumentReadAudio reading,out AnnouncementDocument presentation)
        {
            reading=null;presentation=null;int before=Announcements.Count;
            if(before==0){AnnouncementOrigins.Clear();return null;}
            string text=Announcements.Dequeue();
            if(AnnouncementOrigins.Count==before)
            {var origin=AnnouncementOrigins.Dequeue();if(ReferenceEquals(text,origin.Text)){reading=origin.Reading;presentation=origin.Presentation;}else AnnouncementOrigins.Clear();}
            else AnnouncementOrigins.Clear();
            return text;
        }

        public static string GetLast()
        {
            if (Messages.Count == 0) return null;
            return Messages[Messages.Count - 1];
        }

        public static List<string> GetRecent(int count)
        {
            int start = Math.Max(0, Messages.Count - count);
            return Messages.GetRange(start, Messages.Count - start);
        }

        /// <summary>
        /// Returns ticks parallel to GetRecent(count). Ticks[i] is the game
        /// tick at which Messages[i] was added (0 if TickProvider unwired).
        /// </summary>
        public static List<int> GetRecentTicks(int count)
        {
            int start = Math.Max(0, Ticks.Count - count);
            return Ticks.GetRange(start, Ticks.Count - start);
        }

        public static List<Entry> GetRecentEntries(int count)
        {
            int start = Math.Max(0, Messages.Count - count);
            int length = Messages.Count - start;
            var entries = new List<Entry>(length);
            for (int i = 0; i < length; i++)
            {
                int idx = start + i;
                int tick = idx < Ticks.Count ? Ticks[idx] : 0;
                int serial = idx < Serials.Count ? Serials[idx] : idx;
                entries.Add(new Entry(Messages[idx], tick, serial));
            }

            return entries;
        }

        /// <summary>
        /// Non-allocating overload: fills <paramref name="output"/> with the
        /// most recent <paramref name="count"/> entries instead of allocating
        /// a fresh list. The output list is cleared first so callers can
        /// reuse a static scratch buffer (see
        /// <c>SidebarStateBuilder._getRecentEntriesScratch</c>) — useful for
        /// per-frame paths like the sidebar log refresh.
        ///
        /// <para>Tier-B Fix #4 in PERF-COMBAT-INVESTIGATION.md. The
        /// allocating overload above is kept for tests / external
        /// consumers that capture the list reference.</para>
        /// </summary>
        public static void GetRecentEntries(int count, List<Entry> output)
        {
            if (output == null) return;
            output.Clear();

            int start = Math.Max(0, Messages.Count - count);
            int length = Messages.Count - start;
            for (int i = 0; i < length; i++)
            {
                int idx = start + i;
                int tick = idx < Ticks.Count ? Ticks[idx] : 0;
                int serial = idx < Serials.Count ? Serials[idx] : idx;
                output.Add(new Entry(Messages[idx], tick, serial));
            }
        }

        public static List<Entry> GetAllEntries()
        {
            return GetRecentEntries(Messages.Count);
        }

        public static List<string> GetPendingAnnouncementsSnapshot()
        {
            return new List<string>(Announcements);
        }

        public static void Restore(
            List<Entry> entries,
            List<string> pendingAnnouncements,
            int flashStamp,
            int nextSerial) => RestoreSession(entries, pendingAnnouncements, flashStamp, nextSerial, null);

        internal static void RestoreSession(List<Entry> entries, List<string> pendingAnnouncements,
            int flashStamp, int nextSerial, List<CombatInteraction> combat)
        {
            discovery = null;
            Messages.Clear();
            Ticks.Clear();
            Serials.Clear();
            Announcements.Clear();
            AnnouncementOrigins.Clear();

            if (entries != null)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    Messages.Add(entries[i].Text);
                    Ticks.Add(entries[i].Tick);
                    Serials.Add(entries[i].Serial);
                }
            }

            if (pendingAnnouncements != null)
            {
                for (int i = 0; i < pendingAnnouncements.Count; i++)
                    Announcements.Enqueue(pendingAnnouncements[i]);
            }

            FlashStamp = flashStamp;
            NextSerial = nextSerial;
            CombatHistory.Restore(combat);
            unchecked { Revision++; HistoryGeneration++; }
        }

        public static int NextSerialValue => NextSerial;

        public static void Clear()
        {
            CombatHistory.Restore(null);
            discovery = null;
            Messages.Clear();
            Ticks.Clear();
            Serials.Clear();
            Announcements.Clear();
            AnnouncementOrigins.Clear();
            FlashStamp = 0;
            NextSerial = 0;
            unchecked { Revision++; HistoryGeneration++; }
        }

        public static List<string> GetMessages()
        {
            return new List<string>(Messages);
        }

        public static int Count => Messages.Count;
    }
}
