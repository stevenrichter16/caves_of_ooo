using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CavesOfOoo.Core
{
    public enum RoadSign { None, Waymark, Meal, Repair, Memorial }

    /// <summary>Optional, sparse ground history. The same cell accumulates
    /// traffic from any enrolled walker. No zone, actor or renderer references
    /// are retained. Reading an old mark never refreshes its age.</summary>
    public sealed class RoadWearPart : Part, ISaveSerializable
    {
        public override string Name => "RoadWear";
        internal const int Season = RegionalWeather.WindowTicks * RegionalWeather.WindowsPerSeason;
        internal const int Limit = 8192;
        const int Scale = 12, WalkerLimit = 2048, SignsLimit = 512;

        struct Trace
        {
            public int Tick, Strength;
            public int Remaining(int now) => now < Tick ? 0 : Math.Max(0, Strength - (now-Tick)/Season);
        }

        struct LastStep
        {
            public string Job;
            public long Sequence;
            public int Tick;
        }

        struct Evidence
        {
            public RoadSign Kind;
            public string Cause, Origin;
            public int Tick;
            public bool Present(int tick) => tick >= Tick && tick-Tick < Season*(Kind == RoadSign.Meal ? 1 : 4);
        }

        readonly Dictionary<TravelPoint,Trace> ground = new Dictionary<TravelPoint,Trace>();
        readonly Dictionary<string,LastStep> walkers = new Dictionary<string,LastStep>();
        readonly Dictionary<TravelPoint,Evidence> signs = new Dictionary<TravelPoint,Evidence>();
        // Flattened grass never accumulates lasting wear or competes for a
        // road/sign slot. Even an offscreen journey can leave a visible trace
        // for someone who reaches the same patch later that day.
        readonly Dictionary<TravelPoint,int> grass = new Dictionary<TravelPoint,int>();
        int nextCleanup, nextGrassCleanup;
        internal enum Scuff { None, Fresh, Faint }
        public bool Disabled;
        public int Count => ground.Count;
        public int Wear(TravelPoint p, int tick) =>
            !Disabled && ground.TryGetValue(p,out var trace) ? trace.Remaining(tick) : 0;
        internal RoadSign Sign(TravelPoint p, int tick) =>
            !Disabled && signs.TryGetValue(p,out var mark) && mark.Present(tick) ? mark.Kind : RoadSign.None;

        static TravelPoint Address(Cell c) => new TravelPoint(c.ParentZone.ZoneID, c.X, c.Y, c.Level);

        // Conservative placement. An authored floor can receive a surface
        // impression. A farm, loose item, structure or existing player mark
        // occupies that space first. No terrain tag or physics is changed.
        enum Surface { None, Floor, Grass }
        static Surface Exposed(Zone zone, Cell cell)
        {
            if (zone == null || cell?.ParentZone != zone || cell.Level != WalkLevel.Ground
                || cell.IsFoundation || !TravelGround.ValidZone(zone.ZoneID)
                || zone.TileState.Get(cell.X, cell.Y) is { IsEmpty: false }) return Surface.None;
            var surface = Surface.None;
            foreach (var e in cell.Occupants)
            {
                if (e.HasTag("Creature")) continue;
                if (!e.HasTag("Terrain") || e.HasTag("Owned") || e.HasTag("Protected") || e.HasTag("ExcludeZoneArrival")
                    || e.HasPart<CultivatedSoilPart>() || e.HasPart<TrailMarkPart>()
                    || e.Properties.ContainsKey("OwnerID") || e.Properties.ContainsKey("Owner")
                    || e.GetPart<RenderPart>()?.Visible != true
                    || e.GetPart<PhysicsPart>() is not { Solid: false, Takeable: false }) return Surface.None;
                if (e.BlueprintName == "Grass")
                {
                    if (surface != Surface.None || cell.IsInterior || zone.GetCell(cell.X,cell.Y,WalkLevel.Upper) != null
                        || !e.HasTag("Vegetation") || !e.HasTag("Plantable") || e.HasTag("Barren")
                        || e.HasPart<CropPart>() || e.HasPart<LiquidPoolPart>() || SecondExplorationActions.Special(e))
                        return Surface.None;
                    surface = Surface.Grass;
                    continue;
                }
                if (surface == Surface.Grass || e.BlueprintName is not ("Floor" or "RoadStone" or "StoneFloor"
                    or "SandstoneFloor" or "LimestoneFloor" or "Sand") || e.HasTag("Plantable")) return Surface.None;
                surface = Surface.Floor;
            }
            return surface;
        }

        void Flatten(TravelPoint at, int tick)
        {
            if (grass.Count >= Limit && !grass.ContainsKey(at))
            {
                if (tick < nextGrassCleanup) return;
                foreach (var old in grass.Where(x => tick-x.Value >= WorldClock.DayLengthTicks).Select(x => x.Key).ToList())
                    grass.Remove(old);
                if (grass.Count >= Limit)
                {
                    nextGrassCleanup = (int)Math.Min(int.MaxValue, (long)grass.Values.Min()+WorldClock.DayLengthTicks);
                    return;
                }
            }
            grass[at] = tick;
        }

        // Replacing turf, tilling it or covering it with liquid erases the
        // impression. Zone construction and detached copies must not do so.
        internal static void EraseGrass(Cell cell)
        {
            if (cell?.Level != WalkLevel.Ground || TurnManager.World?.GetPart<RoadWearPart>() is not { } book
                || book.grass.Count == 0 || WorldLocationContext.For(cell.ParentZone) is not { } manager
                || !manager.CachedZones.TryGetValue(cell.ParentZone.ZoneID, out var current) || current != cell.ParentZone) return;
            book.grass.Remove(Address(cell));
        }

        internal static Scuff VisibleGrass(Zone zone, Cell cell)
        {
            if (zone == null || cell?.ParentZone != zone || TurnManager.World?.GetPart<RoadWearPart>() is not { Disabled:false } book
                || !book.grass.TryGetValue(Address(cell),out int stamp) || !CellStatusReadout.IsDisclosedCell(zone,cell))
                return Scuff.None;
            int age = WorldClock.CurrentTick - stamp;
            if (age < 0 || age >= WorldClock.DayLengthTicks || Exposed(zone,cell) != Surface.Grass) return Scuff.None;
            return age < WorldClock.DayLengthTicks/2 ? Scuff.Fresh : Scuff.Faint;
        }

        internal void Passage(JourneyPart trip, int tick)
        {
            if (Disabled || ParentEntity != TurnManager.World || trip == null || !trip.Enrolled
                || tick != WorldClock.CurrentTick || trip.LastStep.Tick != tick || !trip.LastStep.Relocated
                || trip.LastStep.Actual is not { } actual || !actual.Equals(trip.Current) || trip.Cursor <= 0
                || trip.ParentEntity.HasTag("Flying") || trip.ParentEntity.HasTag("Player")) return;
            string worker = trip.WorkerID;
            if (walkers.TryGetValue(worker,out var prior))
            {
                if (prior.Tick > tick || prior.Job == trip.WorkID && prior.Sequence >= trip.LastStep.Sequence) return;
            }
            else if (walkers.Count >= WalkerLimit)
            {
                foreach (var key in walkers.Where(x => x.Value.Tick < tick - Season*Scale).Select(x => x.Key).ToList())
                    walkers.Remove(key);
                if (walkers.Count >= WalkerLimit) return;
            }
            walkers[worker] = new LastStep { Job = trip.WorkID, Sequence = trip.LastStep.Sequence, Tick = tick };
            var zone = trip.ParentEntity.SpatialZone;
            var cell = zone?.GetEntityCell(trip.ParentEntity);
            if (cell == null || !Address(cell).Equals(trip.Current)) return;
            switch (Exposed(zone,cell))
            {
                case Surface.None: return;
                case Surface.Grass: Flatten(trip.Current,tick); return;
            }
            var p = trip.Current;
            int before = Wear(p,tick);
            if (!ground.ContainsKey(p) && ground.Count >= Limit)
            {
                if (tick < nextCleanup) return;
                // Expire a bounded batch. Preserve active roads ahead of new
                // cosmetic evidence if every record is still recent.
                foreach (var old in ground.Where(x => x.Value.Remaining(tick) == 0).Take(512).Select(x => x.Key).ToList())
                    ground.Remove(old);
                if (ground.Count >= Limit)
                {
                    nextCleanup = tick < int.MaxValue-Season ? tick+Season : int.MaxValue;
                    return;
                }
            }
            ground[p] = new Trace { Strength = Math.Min(Scale,before+3), Tick = tick };
            if (before >= 3 && trip.Steps[trip.Cursor-1].ZoneID != p.ZoneID)
                Leave(cell, RoadSign.Waymark, worker, trip.WorkID, tick);
        }

        // Only local receipts and public firsthand reports may leave a mark.
        // Keep cause and source private. Replays do not extend the lifetime.
        internal static void Meal(Entity worker, string duty)
        {
            if (worker?.GetPart<TravelCarePart>() is { } care && care.LastDuty == duty && care.Meals > 0)
                Nearby(worker, RoadSign.Meal, duty + "/" + care.Meals);
        }
        internal static void Repair(Entity maker, Entity target)
        {
            var fault = target?.GetPart<RepairablePart>();
            if (fault?.Repaired == true && fault.RepairedBy == maker && fault.RepairedZoneID == maker?.SpatialZone?.ZoneID
                && !string.IsNullOrEmpty(fault.RepairCauseID))
                Nearby(maker, RoadSign.Repair, fault.RepairCauseID);
        }
        internal static void Memorial(Entity witness, WayReport sight)
        {
            if (sight?.Kind == WayFinding.Fallen && sight.MayRelay && sight.SourceID == witness?.ID
                && sight.Observed == WorldClock.CurrentTick && witness?.SpatialZone?.ZoneID == sight.At.ZoneID
                && witness.GetPart<WayReportsPart>()?.Find(sight.ID) == sight)
                Nearby(witness, RoadSign.Memorial, sight.SubjectID);
        }

        static void Nearby(Entity actor, RoadSign kind, string cause)
        {
            if (TurnManager.World?.GetPart<RoadWearPart>() is not { Disabled: false } book
                || actor?.SpatialZone is not { } zone || zone.GetEntityCell(actor) is not { Level: WalkLevel.Ground } here
                || !LocalGatheringClaims.Alive(actor) || actor.HasTag("Player")) return;
            int tick = WorldClock.CurrentTick;
            foreach (var d in TravelGround.Directions)
            {
                var c = zone.GetCell(here.X+d.x, here.Y+d.y);
                if (Exposed(zone,c) == Surface.Floor && book.Leave(c, kind, actor.ID, cause, tick)) return;
            }
        }

        bool Leave(Cell cell, RoadSign kind, string source, string cause, int tick)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(cause)) return false;
            var p = Address(cell);
            if (signs.Values.Any(m => m.Kind == kind && m.Origin == source && m.Cause == cause)) return true;
            if (signs.TryGetValue(p,out var old) && old.Present(tick)) return false;
            if (signs.Count >= SignsLimit)
            {
                foreach (var key in signs.Where(x => !x.Value.Present(tick)).Select(x => x.Key).ToList())
                    signs.Remove(key);
                if (signs.Count >= SignsLimit) return false;
            }
            signs[p] = new Evidence { Tick = tick, Kind = kind, Origin = source, Cause = cause };
            return true;
        }

        internal static string Disclosed(Zone zone, Cell cell)
        {
            if (TurnManager.World?.GetPart<RoadWearPart>() is not { Disabled: false } wear
                || !CellStatusReadout.IsDisclosedCell(zone,cell)) return null;
            switch (VisibleGrass(zone,cell))
            {
                case Scuff.Fresh: return "grass pressed flat in the shape of a boot";
                case Scuff.Faint: return "a faint boot print in the bent grass";
            }
            if (Exposed(zone,cell) != Surface.Floor) return null;
            var p = Address(cell);
            int now = WorldClock.CurrentTick;
            string path = wear.Wear(p,now) switch
            {
                >= 8 => "a well-worn path",
                >= 5 => "overlapping boot prints",
                > 0 => "faint boot prints",
                _ => null
            };
            string sign = wear.Sign(p,now) switch
            {
                RoadSign.Waymark => "a stone waymark at the crossing",
                RoadSign.Meal => "crumbs from a traveler's meal",
                RoadSign.Repair => "metal filings from a repaired catch",
                RoadSign.Memorial => "a small memorial cairn",
                _ => null
            };
            return path == null ? sign : sign == null ? path : path + ", " + sign;
        }

        internal static void WritePoint(SaveWriter writer, TravelPoint at)
        {
            var p = WorldMap.FromZoneID(at.ZoneID);
            writer.Write(((p.y*WorldMap.Width + p.x)*Zone.Height + at.Y)*Zone.Width + at.X);
        }

        internal static TravelPoint ReadPoint(SaveReader reader)
        {
            int id = reader.ReadInt();
            if (id < 0 || id >= WorldMap.Width * WorldMap.Height * Zone.Width * Zone.Height)
                throw new InvalidDataException("Invalid surface address.");
            int zone = id / (Zone.Width*Zone.Height);
            return new TravelPoint(WorldMap.ToZoneID(zone % WorldMap.Width, zone / WorldMap.Width),
                id % Zone.Width, (id / Zone.Width) % Zone.Height);
        }

        public void Save(SaveWriter writer)
        {
            writer.Write(3); writer.Write(Disabled); writer.Write(nextCleanup);
            writer.Write(ground.Count);
            foreach (var entry in ground)
            {
                WritePoint(writer, entry.Key);
                writer.Write(entry.Value.Tick); writer.Write(entry.Value.Strength);
            }
            writer.Write(walkers.Count);
            foreach (var entry in walkers)
            {
                writer.WriteString(entry.Key); writer.WriteString(entry.Value.Job);
                writer.Write(entry.Value.Tick); writer.Write(entry.Value.Sequence);
            }
            writer.Write(signs.Count);
            foreach (var entry in signs)
            {
                WritePoint(writer, entry.Key); writer.Write((int)entry.Value.Kind);
                writer.WriteString(entry.Value.Origin); writer.WriteString(entry.Value.Cause); writer.Write(entry.Value.Tick);
            }
            writer.Write(nextGrassCleanup);
            writer.Write(grass.Count);
            foreach (var entry in grass)
            {
                WritePoint(writer,entry.Key);
                writer.Write(entry.Value);
            }
        }

        public void Load(SaveReader reader)
        {
            int version = reader.ReadInt();
            if (version is not (1 or 2 or 3)) throw new InvalidDataException("Invalid road wear version.");
            Disabled = reader.ReadBool();
            nextCleanup = version == 1 ? 0 : reader.ReadInt();
            if (nextCleanup < 0) throw new InvalidDataException("Invalid cleanup tick.");
            ground.Clear(); walkers.Clear(); signs.Clear(); grass.Clear();
            int CountOf(int limit)
            {
                int n = reader.ReadInt();
                if (n < 0 || n > limit) throw new InvalidDataException("Invalid road history count.");
                return n;
            }
            int count = CountOf(Limit);
            for (int i = 0; i<count; i++)
            {
                var at = ReadPoint(reader);
                var trace = new Trace { Tick=reader.ReadInt(), Strength=reader.ReadInt() };
                if (trace.Tick < 0 || trace.Strength < 1 || trace.Strength > Scale || ground.ContainsKey(at))
                    throw new InvalidDataException("Invalid wear.");
                ground.Add(at,trace);
            }
            count = CountOf(WalkerLimit);
            for (int i=0; i<count; i++)
            {
                string id = reader.ReadString();
                var last = new LastStep { Job=reader.ReadString(), Tick=reader.ReadInt(), Sequence=reader.ReadLong() };
                if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(last.Job) || walkers.ContainsKey(id)
                    || last.Tick < 0 || last.Sequence < 1) throw new InvalidDataException("Invalid passage.");
                walkers.Add(id,last);
            }
            count = CountOf(SignsLimit);
            for (int i=0; i<count; i++)
            {
                var at = ReadPoint(reader);
                var mark = new Evidence { Kind=(RoadSign)reader.ReadInt(), Origin=reader.ReadString(),
                    Cause=reader.ReadString(), Tick=reader.ReadInt() };
                if (mark.Kind <= RoadSign.None || mark.Kind > RoadSign.Memorial || mark.Tick < 0
                    || string.IsNullOrEmpty(mark.Cause) || string.IsNullOrEmpty(mark.Origin) || signs.ContainsKey(at))
                    throw new InvalidDataException("Invalid road evidence.");
                signs.Add(at,mark);
            }
            nextGrassCleanup = version < 3 ? 0 : reader.ReadInt();
            if (nextGrassCleanup < 0) throw new InvalidDataException("Invalid grass cleanup tick.");
            count = version < 3 ? 0 : CountOf(Limit);
            for (int i=0; i<count; i++)
            {
                var at = ReadPoint(reader);
                int stamp = reader.ReadInt();
                if (stamp < 0 || !grass.TryAdd(at,stamp)) throw new InvalidDataException("Invalid grass impression.");
            }
        }
    }
}
