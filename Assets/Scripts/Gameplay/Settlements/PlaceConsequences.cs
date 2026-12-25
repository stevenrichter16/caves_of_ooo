using System;
using System.Collections.Generic;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// C4: applies <see cref="PlaceConditionCatalog"/> while a condition holds in its place.
    /// <list type="bullet">
    /// <item>Prices: <see cref="PriceModifier"/> is multiplied into trade prices for traders
    /// standing in the place (TradeSystem).</item>
    /// <item>Stock: on arrival, each listed resident is topped up to its count, at most once
    /// per <see cref="TraderRestockSystem.RestockIntervalTurns"/> (int-property stamp).</item>
    /// <item>Arrivals: placed once on a real arrival, with stable ids.</item>
    /// <item>Lines: residents say <see cref="LineFor"/> as an ambient remark; neighbouring
    /// places listed in HeardIn say the news.</item>
    /// </list>
    /// Diag: concern/PlaceStocked, concern/PlaceArrival, event/PlaceRemark.
    /// </summary>
    public static class PlaceConsequences
    {
        public const int ChancePercent = 4;
        public const int Radius = 6;
        const string StockStamp = "PlaceStock:";

        static bool Holds(string zoneId, string condition)
            => SettlementManager.Current != null && SettlementManager.Current.HasCondition(zoneId, condition);

        static bool StockAvailable(Entity player, Zone zone, PlaceStockData stock, bool conditionHolds)
        {
            if (stock == null) return false;
            if (string.IsNullOrEmpty(stock.StableSite)) return conditionHolds;
            var world = WorldLocationContext.For(zone);
            return world != null && world.ActiveZone == zone && world.SettlementManager == SettlementManager.Current
                && WorldAmbience.IsPresentPlayer(player, zone)
                && world.SettlementManager.TryGetExistingSite(zone.ZoneID, stock.StableSite, out var site)
                && (site.Stage == RepairStage.StableRepair || site.Stage == RepairStage.ImprovedWithCaretaker);
        }

        static string ZoneOf(string place)
        {
            foreach (var p in WorldMapAuthoring.Places) if (p.Name == place) return WorldMap.ToZoneID(p.X, p.Y, 0);
            return null;
        }

        /// <summary>Trade rates from saved local conditions and explicitly linked working sites.</summary>
        public static double PriceModifier(Entity trader)
        {
            var zone = trader?.SpatialZone;
            string place = PlaceSiteCatalog.PlaceAt(zone?.ZoneID);
            var settlements = SettlementManager.Current;
            if (place == null || settlements == null) return 1.0;
            double m = 1.0;
            foreach (var c in PlaceConditionCatalog.All)
            {
                if (c.Place != place) continue;
                if (c.Price > 0 && c.Price != 1.0
                    && (settlements.HasExistingCondition(zone.ZoneID, c.Condition) || WorkingPriceSite(zone, c) != null))
                    m *= c.Price;
            }
            return m;
        }

        static RepairableSiteState WorkingPriceSite(Zone zone, PlaceConditionData row)
        {
            if (!row.HasWorkingPrice) return null;
            var world = WorldLocationContext.For(zone);
            if (world == null || world.ActiveZone != zone || world.SettlementManager != SettlementManager.Current
                || !world.CachedZones.TryGetValue(zone.ZoneID, out var active) || active != zone
                || !world.SettlementManager.TryGetExistingSite(zone.ZoneID, row.WorkingPriceSite, out var site))
                return null;
            int now = world.SettlementManager.GetCurrentTurn();
            bool patched = site.Stage == RepairStage.TemporarilyPurified && site.OutcomeTier == RepairOutcomeTier.Temporary
                && site.ResolvedByMethod == RepairMethodId.PatchedRepair && site.RelapseAtTurn is int expires && now < expires;
            bool mended = site.Stage == RepairStage.StableRepair && site.OutcomeTier == RepairOutcomeTier.Stable
                && site.ResolvedByMethod == RepairMethodId.ManualRepair;
            if ((!patched && !mended) || site.ResolvedAtTurn < 0 || now < site.ResolvedAtTurn) return null;

            return InstalledSite(zone, row.Place, row.WorkingPriceSite) != null ? site : null;
        }

        // A working price and a direction to the job both require exactly one
        // original, intact local structure. Missing, moved or duplicate means neither.
        internal static Entity InstalledSite(Zone zone, string place, string siteId)
        {
            var installation = InstallationRegistry.SiteBody(place, siteId);
            if (zone == null || installation == null || zone.ZoneID != ZoneOf(place)) return null;
            Entity found = null;
            foreach (var owner in zone.GetReadOnlyEntitiesWithPart<PlaceSiteObjectPart>())
            {
                var marker = owner.GetPart<InstallationMarkerPart>();
                if (marker?.InstallationId != installation.Id) continue;
                var linked = owner.GetPart<PlaceSiteObjectPart>();
                if (found != null || marker.ParentEntity != owner || marker.Origin != "Generated"
                    || linked?.ParentEntity != owner || linked.Place != place || linked.SiteId != siteId
                    || owner.BlueprintName != installation.Blueprint || !WorldResourceActions.Ground(owner, zone)
                    || owner.GetPart<DestructiblePart>()?.Gone == true) return null;
                found = owner;
            }
            return found;
        }

        internal static string WorkingPriceNote(Entity trader)
        {
            var zone = trader?.SpatialZone;
            string place = PlaceSiteCatalog.PlaceAt(zone?.ZoneID);
            if (place == null) return "";
            foreach (var row in PlaceConditionCatalog.All)
                if (row.Place == place && WorkingPriceSite(zone, row) != null)
                    return "Local rates use the working " + (PlaceSiteCatalog.Get(place, row.WorkingPriceSite)?.Name ?? row.WorkingPriceSite) + ".";
            return "";
        }

        static string StockKey(PlaceConditionData rule, PlaceStockData stock)
            => StockStamp + rule.Condition + ":" + stock.Blueprint;

        // Entry and counter grants fill a local shelf to a target. Protect that
        // quantity once even if several benefits supply the same retail goods.
        internal static int LocalMinimum(Entity owner, string blueprint)
        {
            var zone = owner?.SpatialZone;
            if (zone == null) return 0;
            string place = PlaceSiteCatalog.PlaceAt(zone.ZoneID);
            if (place == null) return 0;
            int count = 0;
            foreach (var rule in PlaceConditionCatalog.All)
            {
                if (rule.Place != place || rule.Stock == null) continue;
                foreach (var stock in rule.Stock)
                {
                    if (stock?.Owner != owner.BlueprintName || stock.Blueprint != blueprint) continue;
                    var settlements = WorldLocationContext.For(zone)?.SettlementManager ?? SettlementManager.Current;
                    bool eligible = string.IsNullOrEmpty(stock.StableSite)
                        ? settlements?.HasExistingCondition(zone.ZoneID, rule.Condition) == true
                        : settlements != null && settlements.TryGetExistingSite(zone.ZoneID, stock.StableSite, out var site)
                            && (site.Stage == RepairStage.StableRepair || site.Stage == RepairStage.ImprovedWithCaretaker);
                    if (eligible || owner.GetIntProperty(StockKey(rule, stock), int.MinValue) != int.MinValue)
                        count = Math.Max(count, stock.Count);
                }
            }
            return count;
        }

        static int TopUp(Entity owner, PlaceConditionData rule, PlaceStockData stock, int turn, bool firstCounterVisit = false)
        {
            string key = StockKey(rule, stock);
            int last = owner.GetIntProperty(key, int.MinValue);
            if (last != int.MinValue && (long)turn - last <= TraderRestockSystem.RestockIntervalTurns) return 0;

            var inventory = owner.GetPart<InventoryPart>();
            int have = CavesOfOoo.Concerns.ConcernItems.CountCarried(owner, stock.Blueprint);
            int added = 0;
            for (int i = have; i < stock.Count; i++)
            {
                var item = ConversationActions.Factory.CreateEntity(stock.Blueprint);
                if (item != null && inventory.AddObject(item)) added++;
            }
            // A partial lot is still issued. Selling it must never open another first lot.
            if (!firstCounterVisit || have > 0 || added > 0)
            {
                owner.SetIntProperty(key, turn);
                Record("PlaceStocked", rule, owner.BlueprintName + ":" + stock.Blueprint);
            }
            return added;
        }

        static IEnumerable<(PlaceConditionData rule, PlaceStockData stock)> FirstCounterLots(Entity player, Entity trader, Zone zone)
        {
            var settlements = SettlementManager.Current;
            if (settlements == null || ConversationActions.Factory == null || trader == null
                || !WorldAmbience.IsPresentPlayer(player, zone) || !WorldResourceActions.Nearby(player, trader, zone)
                || !WorldResourceActions.DisclosedGroundOccupant(trader, zone, zone.GetEntityCell(trader))
                || trader.GetPart<InventoryPart>() == null || trader.GetStatValue("Hitpoints") <= 0
                || CombatSystem.IsDeathHandled(trader) || FactionManager.IsHostile(trader, player)) yield break;
            string place = PlaceSiteCatalog.PlaceAt(zone.ZoneID);
            foreach (var rule in PlaceConditionCatalog.All)
            {
                if (rule.Place != place || rule.Stock == null) continue;
                foreach (var stock in rule.Stock)
                    if (stock?.FirstLotAtCounter == true && stock.Owner == trader.BlueprintName
                        && trader.GetIntProperty(StockKey(rule, stock), int.MinValue) == int.MinValue
                        && StockAvailable(player, zone, stock, settlements.HasExistingCondition(zone.ZoneID, rule.Condition)))
                        yield return (rule, stock);
            }
        }

        internal static bool HasFirstCounterLot(Entity player, Entity trader)
        {
            foreach (var lot in FirstCounterLots(player, trader, trader?.SpatialZone)) return true;
            return false;
        }

        internal static void OpenCounter(Entity player, Entity trader, Zone zone)
        {
            foreach (var lot in FirstCounterLots(player, trader, zone))
                TopUp(trader, lot.rule, lot.stock, SettlementManager.Current.GetCurrentTurn(), firstCounterVisit: true);
        }

        /// <summary>Stock top-ups and, on a real arrival, new residents. Returns how many
        /// things were added.</summary>
        public static int OnZoneEntered(Entity player, Zone zone, bool arriving)
        {
            string place = PlaceSiteCatalog.PlaceAt(zone?.ZoneID);
            if (player == null || place == null || SettlementManager.Current == null) return 0;
            int added = 0, turn = SettlementManager.Current.GetCurrentTurn();
            var factory = ConversationActions.Factory;
            foreach (var c in PlaceConditionCatalog.All)
            {
                if (c.Place != place) continue;
                bool conditionHolds = Holds(zone.ZoneID, c.Condition);
                if (c.Stock != null && factory != null)
                    foreach (var s in c.Stock)
                    {
                        if (!StockAvailable(player, zone, s, conditionHolds) || (s.FirstLotAtCounter && !arriving)) continue;
                        foreach (var owner in zone.GetAllEntities())
                        {
                            if (owner.BlueprintName != s.Owner || owner.GetPart<InventoryPart>() == null) continue;
                            added += TopUp(owner, c, s, turn);
                        }
                    }
                if (conditionHolds && arriving && c.Arrivals != null && factory != null)
                    for (int a = 0; a < c.Arrivals.Count; a++)
                        for (int i = 0; i < c.Arrivals[a].Count; i++)
                        {
                            string id = ArrivalId(c, a, i);
                            if (Contains(zone, id)) continue;
                            var who = factory.CreateEntity(c.Arrivals[a].Blueprint);
                            if (who == null || !FindCell(zone, out int x, out int y)) continue;
                            who.ID = id;
                            if (zone.AddEntity(who, x, y)) { added++; Record("PlaceArrival", c, who.BlueprintName); }
                        }
            }
            RefreshArrivalIdentities(zone);
            return added;
        }

        static string ArrivalId(PlaceConditionData rule, int group, int unit) => $"place:{rule.Condition}:{group}:{unit}";

        /// <summary>Applies authored identity to already placed arrivals, including older saved residents.</summary>
        public static void RefreshArrivalIdentities(Zone zone)
        {
            string place = PlaceSiteCatalog.PlaceAt(zone?.ZoneID);
            if (place == null) return;
            var world = WorldLocationContext.For(zone);
            if (world != null && (world.ActiveZone != zone
                || !world.CachedZones.TryGetValue(zone.ZoneID, out var current) || current != zone)) return;
            var factory = world?.Factory ?? ConversationActions.Factory;
            var settlements = world?.SettlementManager ?? SettlementManager.Current;
            if (factory == null || settlements == null) return;

            foreach (var rule in PlaceConditionCatalog.All)
            {
                if (rule.Place != place || rule.Arrivals == null || !settlements.HasExistingCondition(zone.ZoneID, rule.Condition)) continue;
                for (int group = 0; group < rule.Arrivals.Count; group++)
                {
                    var arrival = rule.Arrivals[group];
                    if (arrival?.HasIdentity != true || string.IsNullOrEmpty(arrival.Blueprint)
                        || !factory.Blueprints.TryGetValue(arrival.Blueprint, out var blueprint) || blueprint?.Parts == null) continue;
                    for (int unit = 0; unit < arrival.Count; unit++)
                    {
                        var resident = FindArrival(zone, ArrivalId(rule, group, unit));
                        if (resident?.BlueprintName != arrival.Blueprint || !resident.HasTag("Creature") || resident.HasTag("Player")
                            || resident.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(resident)
                            || !WorldResourceActions.Ground(resident, zone)) continue;

                        if (!string.IsNullOrWhiteSpace(arrival.DisplayName) && resident.GetPart<RenderPart>() is { } render
                            && render.ParentEntity == resident && blueprint.Parts.TryGetValue("Render", out var authoredRender)
                            && authoredRender.TryGetValue(nameof(RenderPart.DisplayName), out var defaultName) && render.DisplayName == defaultName)
                            render.DisplayName = arrival.DisplayName;

                        if (!string.IsNullOrWhiteSpace(arrival.DialogueMarker))
                            resident.Properties.TryAdd(arrival.DialogueMarker, "");
                    }
                }
            }
        }

        static Entity FindArrival(Zone zone, string id)
        {
            Entity found = null;
            foreach (var resident in zone.GetReadOnlyEntities())
            {
                if (resident.ID != id) continue;
                if (found != null) return null;
                found = resident;
            }
            return found;
        }

        const string LastRemark = "AmbientLastPlaceRemark";

        /// <summary>Locally earned remarks first, then news explicitly sent here.
        /// Each distinct line can be picked while its condition holds.</summary>
        public static string LineFor(string zoneId, int pick = 0) => ChooseLine(zoneId, pick, null);

        static string ChooseLine(string zoneId, int pick, string previous)
        {
            string place = PlaceSiteCatalog.PlaceAt(zoneId);
            var towns = SettlementManager.Current;
            if (place == null || towns == null) return null;
            List<string> lines = null;
            void Offer(string line)
            {
                if (string.IsNullOrWhiteSpace(line)) return;
                lines ??= new List<string>();
                if (!lines.Contains(line)) lines.Add(line);
            }

            // Reading a rumour must not create or upgrade a settlement.
            foreach (var c in PlaceConditionCatalog.All)
                if (c.Place == place && c.Remarks != null && towns.HasExistingCondition(zoneId, c.Condition))
                    foreach (var line in c.Remarks) Offer(line);
            foreach (var c in PlaceConditionCatalog.All)
                if (c.HeardIn != null && c.HeardIn.Contains(place)
                    && towns.HasExistingCondition(ZoneOf(c.Place), c.Condition))
                    Offer(c.Heard);

            if (lines == null) return null;
            if (lines.Count > 1 && previous != null) lines.Remove(previous);
            return lines[(int)(Math.Abs((long)pick) % lines.Count)];
        }

        /// <summary>An ambient remark by a resident near the player (called after
        /// WorldRemarks declines the turn's budget). <paramref name="force"/> skips the chance.</summary>
        public static bool TryRemark(Entity player, Zone zone, bool force = false)
        {
            if (player == null || zone == null) return false;
            int turn = player.GetIntProperty(WorldAmbience.TurnProperty);
            if (!force && (!WorldAmbience.IsPresentPlayer(player, zone) || !WorldAmbience.MayEmit(player)
                || turn < 0 || Hash(zone.ZoneID + ":place:" + turn) % 100 >= ChancePercent)) return false;
            string line = ChooseLine(zone.ZoneID, (int)(Hash(zone.ZoneID + ":line:" + turn) & 0x7fff),
                player.GetProperty(LastRemark));
            if (line == null) return false;
            Entity speaker = null; int best = int.MaxValue;
            foreach (var e in zone.GetAllEntities())
            {
                if (ReferenceEquals(e, player) || e.GetPart<ConversationPart>() == null || !e.HasTag("Creature")
                    || e.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(e)
                    || FactionManager.IsHostile(e, player) || string.IsNullOrEmpty(e.GetPart<RenderPart>()?.DisplayName)) continue;
                if (!force && zone.GetEntityCell(e)?.IsVisible != true) continue; // seen, not through walls
                int d = SpatialQuery.Distance(zone, player, e);
                if (d <= Radius && d < best) { best = d; speaker = e; }
            }
            if (speaker == null) return false;
            if (!force)
            {
                WorldAmbience.MarkEmission(player);
                player.Properties[LastRemark] = line;
            }
            Diag.Record("event", "PlaceRemark", actor: speaker, target: player, payload: new { zone = zone.ZoneID, line });
            MessageLog.Add(speaker.GetDisplayName() + " says, \"" + line + "\"");
            return true;
        }

        static bool Contains(Zone zone, string id)
        {
            foreach (var e in zone.GetReadOnlyEntities()) if (e.ID == id) return true;
            return false;
        }

        static bool FindCell(Zone zone, out int x, out int y)
        {
            int cx = Zone.Width / 2, cy = Zone.Height / 2;
            for (int r = 1; r <= Zone.Width / 2; r++)
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    x = cx + dx; y = cy + dy;
                    if (x < 2 || y < 2 || x >= Zone.Width - 2 || y >= Zone.Height - 2) continue;
                    var cell = zone.GetCell(x, y);
                    if (cell == null || cell.BlocksMovement() || cell.IsInterior || zone.TileState.Has(x, y)) continue;
                    bool clear = true;
                    foreach (var o in cell.Occupants) if (!o.HasTag("Terrain")) { clear = false; break; }
                    if (clear) return true;
                }
            x = y = -1; return false;
        }

        static uint Hash(string s)
        {
            unchecked { uint h = 2166136261; foreach (char ch in s) { h ^= ch; h *= 16777619; } return h; }
        }

        static void Record(string kind, PlaceConditionData c, string detail)
        {
            if (!Diag.IsChannelEnabled("concern")) return;
            Diag.Record(category: "concern", kind: kind, payload: new { place = c.Place, condition = c.Condition, detail });
        }
    }
}
