using System;
using System.Collections.Generic;
using System.IO;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// An ordered, reversible walk on ordinary ground in one zone. A single
    /// visit is a post. Occurrences, including a second visit to the same
    /// square, have their own indices. Relief and exit adjoin visit zero and
    /// confer no pursuit rights. Never retains live cells across zone loads.
    /// </summary>
    public sealed class PatrolArea
    {
        public string SiteID { get; }
        public int Revision { get; }
        public string ZoneID { get; }
        public int Count => visits.Length;

        readonly int[] visits;
        readonly int relief, exit;

        PatrolArea(string siteID, int revision, string zoneID, int[] visits, int relief, int exit)
        {
            SiteID = siteID;
            Revision = revision;
            ZoneID = zoneID;
            this.visits = visits;
            this.relief = relief;
            this.exit = exit;
        }

        // Ground is a constant in this local format. Reject every other
        // level before encoding. A ground address cannot resolve upstairs.
        static int Address(Cell cell) => cell.Y * Zone.Width + cell.X;
        static bool Ground(Zone zone, Cell cell) => zone != null && cell != null
            && cell.Level == WalkLevel.Ground && zone.GetCell(cell.X, cell.Y) == cell;

        Cell Resolve(Zone zone, int address) => zone?.ZoneID == ZoneID
            ? zone.GetCell(address % Zone.Width, address / Zone.Width) : null;

        public Cell Visit(Zone zone, int occurrence) => occurrence >= 0 && occurrence < Count
            ? Resolve(zone, visits[occurrence]) : null;
        public Cell Relief(Zone zone) => Resolve(zone, relief);
        public Cell Exit(Zone zone) => Resolve(zone, exit);
        public bool Matches(string siteID, int revision) => siteID == SiteID && revision == Revision;
        internal bool IsFirst(TravelPoint point) => point.ZoneID == ZoneID && TravelGround.ValidCell(point)
            && point.Y * Zone.Width + point.X == visits[0];

        internal bool SameWalk(PatrolArea other)
        {
            if (other == this) return true;
            if (other == null || !Matches(other.SiteID, other.Revision) || ZoneID != other.ZoneID
                || relief != other.relief || exit != other.exit || Count != other.Count) return false;
            for (int i = 0; i < Count; i++) if (visits[i] != other.visits[i]) return false;
            return true;
        }

        public bool Contains(Cell cell) => cell?.ParentZone?.ZoneID == ZoneID
            && Ground(cell.ParentZone, cell) && Array.IndexOf(visits, Address(cell)) >= 0;

        // Choose the closest ordered pair of occurrences in a single pass.
        // Avoid shortcuts across bends, even if two arms almost touch.
        internal Cell NextToward(Zone zone, Cell from, Cell destination)
        {
            if (!Contains(from) || !Contains(destination) || from == destination) return null;
            int start = -1, finish = -1, best = Count, next = -1;
            for (int i = 0; i < Count; i++)
            {
                if (visits[i] == Address(from)) start = i;
                else if (visits[i] == Address(destination)) finish = i;
                else continue;
                if (start < 0 || finish < 0 || Math.Abs(start - finish) >= best) continue;
                best = Math.Abs(start - finish);
                next = start + (finish > start ? 1 : -1);
                if (best == 1) break;
            }
            return Visit(zone, next);
        }

        internal static bool Clear(Entity worker, Zone zone, Cell cell) => worker != null && Ground(zone, cell)
            && !cell.BlocksMovement(worker) && LocalPorterPart.ClearStep(worker, zone, cell);

        internal static bool Linked(Zone zone, Cell from, Cell to) => Ground(zone, from) && Ground(zone, to)
            && Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y) == 1
            && zone.StepDestination(from, to.X, to.Y) == to && zone.StepDestination(to, from.X, from.Y) == from;

        public static bool TryBind(string siteID, int revision, Zone zone, Entity worker, IReadOnlyList<Cell> walk,
            Cell relief, Cell exit, out PatrolArea area)
        {
            area = null;
            if (string.IsNullOrWhiteSpace(siteID) || revision < 1 || string.IsNullOrWhiteSpace(zone?.ZoneID)
                || walk == null || walk.Count < 1 || walk.Count > Zone.Width * Zone.Height
                || relief == exit || !Clear(worker, zone, relief) || !Clear(worker, zone, exit)
                || !Linked(zone, walk[0], relief) || !Linked(zone, walk[0], exit)) return false;

            int[] path = new int[walk.Count];
            for (int i = 0; i < walk.Count; i++)
            {
                var next = walk[i];
                if (next == relief || next == exit || !Clear(worker, zone, next)
                    || (i > 0 && !Linked(zone, walk[i - 1], next))) return false;
                path[i] = Address(next);
            }

            area = new PatrolArea(siteID, revision, zone.ZoneID, path, Address(relief), Address(exit));
            return true;
        }

        // Structural checks only. During load the zone may still be incomplete.
        // The actor checks the actual next cell again before each movement.
        internal void Save(SaveWriter writer)
        {
            writer.WriteString(SiteID);
            writer.Write(Revision);
            writer.WriteString(ZoneID);
            writer.Write(relief);
            writer.Write(exit);
            writer.Write(Count);
            foreach (var address in visits) writer.Write(address);
        }

        internal static PatrolArea Load(SaveReader reader)
        {
            string site = reader.ReadString();
            int revision = reader.ReadInt();
            string zone = reader.ReadString();
            int meeting = reader.ReadInt(), withdrawal = reader.ReadInt(), count = reader.ReadInt();
            bool Valid(int n) => n >= 0 && n < Zone.Width * Zone.Height;
            bool Neighbor(int a, int b) => Math.Abs(a / Zone.Width - b / Zone.Width)
                + Math.Abs(a % Zone.Width - b % Zone.Width) == 1;
            if (string.IsNullOrWhiteSpace(site) || string.IsNullOrWhiteSpace(zone) || revision < 1
                || !Valid(meeting) || !Valid(withdrawal) || meeting == withdrawal
                || count < 1 || count > Zone.Width * Zone.Height)
                throw new InvalidDataException("Invalid local patrol area.");
            var path = new int[count];
            for (int i = 0; i < path.Length; i++)
            {
                int cell = reader.ReadInt();
                if (!Valid(cell) || cell == meeting || cell == withdrawal
                    || (i > 0 && !Neighbor(cell, path[i - 1]))
                    || (i == 0 && (!Neighbor(cell, meeting) || !Neighbor(cell, withdrawal))))
                    throw new InvalidDataException("Invalid local patrol visit.");
                path[i] = cell;
            }
            return new PatrolArea(site, revision, zone, path, meeting, withdrawal);
        }
    }
}
