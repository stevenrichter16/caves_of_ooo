using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// One settlement's standing need while one of its own installations is out of order:
    /// the counter named here buys the named goods at their full local worth, because the
    /// thing that used to supply them is broken. Authored in
    /// Resources/Content/Data/PlaceDemands.json so a new demand is content, not code, and
    /// so no price rule anywhere names a particular item.
    ///
    /// The demand ends when the site is mended. It is deliberately not a quest: the
    /// settlement never deteriorates for want of supply, and nothing is taken from the
    /// player who ignores it.
    /// </summary>
    public sealed class PlaceDemandDefinition
    {
        public string Place { get; }
        public string SiteId { get; }
        /// <summary>
        /// Which counter states the need. More than one may be named, best first
        /// ("QuartermasterStock,MerchantStock"): settlements of the same kind do not all
        /// get the same counters, and a need that only a quartermaster can state is
        /// silently absent from a town that was generated without one. Exactly one
        /// counter in the settlement carries it: the best one the place actually has.
        /// </summary>
        public string StockTable { get; }
        public string[] Tables { get; }
        public string Wants { get; }
        public string WantsName { get; }
        private readonly string singularName;
        public string QuantityName(int units) => units == 1 && !string.IsNullOrEmpty(singularName) ? singularName : WantsName;
        public IReadOnlyList<string> Alternatives { get; }
        public bool Accepts(string blueprint) => !string.IsNullOrEmpty(blueprint)
            && (blueprint == Wants || Alternatives.Contains(blueprint));
        public string Reason { get; }
        public string Supplied { get; }
        /// <summary>
        /// How many units the place needs before it can do its own work with them. Zero
        /// is a standing shortage with no stated end (Tine's inn). A positive need is
        /// finite: the premium covers exactly that many units, the place then patches
        /// its own site with them, and it wants more only when that patch fails.
        /// </summary>
        public int Need { get; }
        /// <summary>Optional shelf good whose price a complete barter delivery covers.</summary>
        public string BarterGood { get; }

        /// <summary>Where a counter stands in this demand's preference, or -1 for one it never uses.</summary>
        public int Rank(string stockTable) => string.IsNullOrEmpty(stockTable) ? -1 : Array.IndexOf(Tables, stockTable);
        /// <summary>What the units are for ("to cut six stakes for the worst of the line").</summary>
        public string Use { get; }
        /// <summary>Announced when the need is met and the place does the work.</summary>
        public string Fulfilled { get; }
        /// <summary>The reader's line while the work done from deliveries is holding.</summary>
        public string Standing { get; }
        /// <summary>How long what the delivery builds holds, in turns; 0 uses the site's own patch length.</summary>
        public int Holds { get; }
        /// <summary>
        /// Optional. What the broken installation itself says about who is buying
        /// ("The quartermaster in the east hall buys..."), so the need can be found
        /// from the thing that is broken and not only from the counter.
        /// </summary>
        public string Pointer { get; }
        /// <summary>
        /// Optional. What the keeper says when you talk to them while they are short,
        /// so the need can be heard from the person and not only read off them.
        /// "{0}" is replaced with how many units are still wanted.
        /// </summary>
        public string Asks { get; }
        /// <summary>Optional finished dish to count independently of today's supply.</summary>
        public string ShelfMeal { get; }
        public string SuppliedAsk { get; }
        public bool Finite => Need > 0;
        // A booking prevents the crew from staking a patch. The inn still
        // needs fresh fish until the weir actually starts catching again.
        internal bool HasPendingContract(SettlementManager settlements, string zoneId)
            => Finite && settlements?.PendingWeirContract(zoneId, SiteId).HasValue == true;
        internal string PatchDuration => Finite && Holds > 0
            ? $" The finished patch holds for {WorldClock.DescribeDuration(Holds)}." : "";

        internal PlaceDemandDefinition(PlaceDemandRow row)
        {
            Place = row.Place; SiteId = row.SiteId; StockTable = row.StockTable;
            Tables = (row.StockTable ?? "").Split(',').Select(name => name.Trim()).Where(name => name.Length > 0).ToArray();
            Wants = row.Wants; Alternatives = row.Alternatives ?? Array.Empty<string>();
            WantsName = row.WantsName; singularName = row.SingularName; Reason = row.Reason; Supplied = row.Supplied;
            BarterGood = row.BarterGood; Need = row.Need; Holds = WorldClock.DurationTicks(row.HoldsDayPercent, row.Holds); Use = row.Use; Fulfilled = row.Fulfilled; Standing = row.Standing; Pointer = row.Pointer; Asks = row.Asks;
            ShelfMeal = row.ShelfMeal; SuppliedAsk = row.SuppliedAsk;
        }
        public bool Whole => !string.IsNullOrEmpty(Place) && !string.IsNullOrEmpty(SiteId)
            && !string.IsNullOrEmpty(StockTable) && !string.IsNullOrEmpty(Wants)
            && Alternatives.All(name => !string.IsNullOrWhiteSpace(name) && name != Wants)
            && Alternatives.Distinct(StringComparer.Ordinal).Count() == Alternatives.Count
            && !string.IsNullOrEmpty(WantsName) && !string.IsNullOrEmpty(Reason) && !string.IsNullOrEmpty(Supplied)
            // A finite need must say what it is for and what became of it, or it is not installed.
            && (string.IsNullOrEmpty(BarterGood) || Need > 0 && !Accepts(BarterGood))
            && Need >= 0 && Holds >= 0 && (Need == 0 || !string.IsNullOrEmpty(Use) && !string.IsNullOrEmpty(Fulfilled) && !string.IsNullOrEmpty(Standing));
    }

    [Serializable] internal sealed class PlaceDemandRow
    { public string Place, SiteId, StockTable, Wants, WantsName, SingularName, Reason, Supplied, Use, Fulfilled, Standing, Pointer, Asks, BarterGood, ShelfMeal, SuppliedAsk; public int Need, Holds; public double HoldsDayPercent; public string[] Alternatives; }
    [Serializable] internal sealed class PlaceDemandFile { public PlaceDemandRow[] Demands; }

    /// <summary>
    /// The authored catalogue. A malformed file installs nothing, so a content mistake
    /// cannot invent a premium: every caller fails closed to the ordinary price.
    /// </summary>
    public static class PlaceDemands
    {
        private static readonly List<PlaceDemandDefinition> All = new List<PlaceDemandDefinition>();
        private static bool loaded;

        public static int Count { get { LoadDefaults(); return All.Count; } }

        public static void LoadDefaults()
        {
            if (loaded) return;
            var asset = Resources.Load<TextAsset>("Content/Data/PlaceDemands");
            InitializeFromJson(asset == null ? null : asset.text);
        }

        public static void InitializeFromJson(string json)
        {
            All.Clear();
            loaded = true;
            if (string.IsNullOrEmpty(json)) return;
            PlaceDemandFile file = null;
            try { file = JsonUtility.FromJson<PlaceDemandFile>(json); }
            catch (Exception) { return; }
            if (file?.Demands == null) return;
            var staged = new List<PlaceDemandDefinition>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in file.Demands)
            {
                if (row == null) return;
                var definition = new PlaceDemandDefinition(row);
                if (!definition.Whole || !seen.Add(definition.Place + "|" + definition.StockTable)) return;
                staged.Add(definition);
            }
            All.AddRange(staged);
        }

        public static void ResetForTests() { All.Clear(); loaded = false; }

        /// <summary>The demand a counter in this zone carries, or null.</summary>
        public static PlaceDemandDefinition For(string zoneId, string stockTable)
        {
            LoadDefaults();
            if (string.IsNullOrEmpty(zoneId) || string.IsNullOrEmpty(stockTable)) return null;
            string place = PlaceSiteCatalog.PlaceAt(zoneId);
            if (string.IsNullOrEmpty(place)) return null;
            foreach (var definition in All)
                if (definition.Place == place && definition.Rank(stockTable) >= 0) return definition;
            return null;
        }

        /// <summary>
        /// Whether this zone has a counter that outranks the given one for this demand.
        /// The need belongs to the settlement, not to a particular keeper, so it goes to
        /// the best counter present and to no other.
        /// </summary>
        private static bool Outranked(PlaceDemandDefinition demand, Zone zone, Entity trader, int rank)
        {
            foreach (var other in zone.GetAllEntities())
            {
                if (other == null || other == trader) continue;
                string table = other.GetPart<TraderPart>()?.StockTable;
                if (string.IsNullOrEmpty(table)) continue;
                int theirs = demand.Rank(table);
                if (theirs < 0) continue;
                if (theirs < rank || (theirs == rank && string.CompareOrdinal(other.ID, trader.ID) < 0)) return true;
            }
            return false;
        }

        /// <summary>What a broken installation says about who buys for it, or "".</summary>
        public static string PointerFor(string place, string siteId, string wants = null)
        {
            LoadDefaults();
            if (string.IsNullOrEmpty(place) || string.IsNullOrEmpty(siteId)) return "";
            // A place may have more than one counter reading the same installation
            // (Tine's inn is short of fish while its weir is gapped; its quartermaster is
            // short of the timber that would stake it). The installation points at
            // whichever of them is actually buying something for it.
            foreach (var definition in All)
                if (definition.Place == place && definition.SiteId == siteId
                    && (wants == null || definition.Accepts(wants))
                    && !string.IsNullOrEmpty(definition.Pointer)) return definition.Pointer;
            return "";
        }

        /// <summary>
        /// Whether the installation behind a demand is still out of order. A site the
        /// settlement has no record of counts as working: an absent record is not a
        /// shortage, or an unvisited settlement would pay premiums for nothing.
        /// </summary>
        public static bool Unmet(PlaceDemandDefinition demand, string zoneId)
        {
            if (demand == null || string.IsNullOrEmpty(zoneId) || SettlementManager.Current == null) return false;
            if (demand.HasPendingContract(SettlementManager.Current, zoneId)) return false;
            var site = SettlementManager.Current.GetSite(zoneId, demand.SiteId);
            // A patch counts. While the weir is staked it is catching, so the inn is not
            // short of fish; when the stakes give, the shortage comes back with the relapse.
            // Anything less than a patch leaves the installation doing nothing for the place.
            return site != null && site.Stage < RepairStage.TemporarilyPurified;
        }

        /// <summary>
        /// Gives a counter in a settlement with a standing need the Part that states it,
        /// once. Called from the ordinary trader pass on zone entry, so no settlement
        /// needs its own wiring.
        /// </summary>
        public static void Ensure(Entity trader, Zone zone)
        {
            var table = trader?.GetPart<TraderPart>()?.StockTable;
            if (zone == null || string.IsNullOrEmpty(table) || trader.SpatialZone != zone) return;
            var demand = For(zone.ZoneID, table);
            if (demand != null && Outranked(demand, zone, trader, demand.Rank(table))) demand = null;
            if (demand == null)
            {
                if (trader.GetPart<PlaceDemandPart>() is { } stale) trader.RemovePart(stale);
                return;
            }
            if (trader.GetPart<PlaceDemandPart>() is { } existing)
            {
                if (existing.ParentEntity == trader && existing.SiteId == demand.SiteId) return;
                trader.RemovePart(existing);
            }
            trader.AddPart(new PlaceDemandPart { Place = demand.Place, SiteId = demand.SiteId, Wants = demand.Wants });
        }
    }
}
