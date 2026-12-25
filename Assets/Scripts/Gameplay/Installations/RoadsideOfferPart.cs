using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Storylets;

namespace CavesOfOoo.Core
{
    // The household grants one use of a single service. There is no
    // permission to enter the building or browse the rest of the inventory.
    public sealed class RoadsideOfferPart : Part
    {
        public Entity Host, Facility;
        public string Service, BoxID, StockID, ZoneID, GrantID, SecondaryID;
        public int X, Y, Placement, Revision, Fee, Units, Until;
        public string NameOfService, Refusal;
        public int Issued, FacilityPlacement, FacilityRevision, GuardAssignment;

        internal Entity Stock => string.IsNullOrEmpty(StockID) ? null :
            ParentEntity?.GetPart<ContainerPart>()?.Contents.Find(e => e?.ID == StockID);

        internal bool Current(Entity worker, Zone zone)
        {
            var box = ParentEntity;
            if (Host?.HasTag("Player") != true || string.IsNullOrEmpty(BoxID) || box?.ID != BoxID
                || worker == Host || zone?.ZoneID != ZoneID || Fee < 0 || Units < 1
                || WorldClock.CurrentTick < Issued || WorldClock.CurrentTick >= Until
                || !FieldSitePart.PlacedBox(box, zone) || !box.Parts.Contains(this)
                || box.GetPart<PackableFixturePart>()?.PlacementSerial != Placement
                || box.GetPart<InstallationMarkerPart>()?.Revision != Revision
                || box.GetPart<ContainerPart>() is not { IsLocked: false, AllowsCleanAccess: true }
                || zone.GetEntityCell(box) != zone.GetCell(X, Y)
                || LocalPorterReservationPart.Blocks(box) || CombatSystem.IsDeathHandled(Host)
                || !WorldResourceActions.ActorCurrent(worker, zone) || !CommercialExchange.Beside(worker, box)
                || FactionManager.IsHostile(Host, worker) || FactionManager.IsHostile(worker, Host)) return false;
            if (Facility != null && (Facility.GetPart<PackableFixturePart>()?.PlacementSerial != FacilityPlacement
                || Facility.GetPart<InstallationMarkerPart>()?.Revision != FacilityRevision
                || (Facility.GetPart<FieldSiteDefensePart>()?.AssignmentSerial ?? 0) != GuardAssignment)) return false;
            var here = zone.GetEntityCell(worker);
            // Never trade through the corner of a locked wall.
            if (here.X != X && here.Y != Y && !Reach(zone.GetCell(here.X, Y), worker)
                && !Reach(zone.GetCell(X, here.Y), worker)) return false;
            return true;
        }

        static bool Reach(Cell cell, Entity worker) => cell != null && !cell.BlocksMovement(worker)
            && !cell.Objects.Any(e => e.GetPart<DoorPart>()?.IsClosed == true);
    }

    internal interface IRoadsideOffer
    {
        string Key { get; }
        string Label { get; }
        int Units { get; }
        int Price { get; }
        bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility);
    }

    internal interface IRoadsideService : IRoadsideOffer
    {
        bool Requested(Entity worker, RoadsideOfferPart offer);
        bool Stage(Entity worker, RoadsideOfferPart offer, Func<bool> current, InventoryTransaction tx);
    }

    internal static partial class RoadsideActions
    {
        const string Prefix = "Roadside|";
        const string Last = "RoadsideReceipt";
        static readonly IRoadsideOffer[] Services = { new RoadMeal(), new RoadWater(), new RoadBed(), new RoadDressing(),
            new RoadPickup(), new RoadPickup(returning: true), new RoadsideWorkshop() };
        internal static bool IsCommand(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;
        internal static IRoadsideService Find(string key) => Array.Find(Services, s => s.Key == key) as IRoadsideService;

        static bool Manage(Entity owner, Entity box, Zone zone) => owner?.HasTag("Player") == true
            && RouteWorkMenu.ActorReady(owner, zone) && FieldSitePart.StandingBox(box, zone)
            && WorldResourceActions.Nearby(owner, box, zone) && !LocalPorterReservationPart.Blocks(box)
            && WorldResourceActions.DisclosedGroundOccupant(box, zone, zone.GetEntityCell(box));

        static string Status(RoadsideOfferPart offer, Entity box)
        {
            if (WorldClock.CurrentTick >= offer.Until) return "expired";
            var zone = box.SpatialZone;
            if (zone?.ZoneID != offer.ZoneID || zone.GetEntityCell(box) != zone.GetCell(offer.X, offer.Y)
                || box.GetPart<PackableFixturePart>()?.PlacementSerial != offer.Placement
                || box.GetPart<InstallationMarkerPart>()?.Revision != offer.Revision) return "box moved";
            if (box.GetPart<ContainerPart>() is not { IsLocked: false, AllowsCleanAccess: true }
                || LocalPorterReservationPart.Blocks(box)) return "access closed";
            if (!string.IsNullOrEmpty(offer.StockID) && offer.Stock == null) return "stock removed";
            if (offer.Facility is { } fixture)
            {
                if (fixture.GetPart<PackableFixturePart>()?.PlacementSerial != offer.FacilityPlacement
                    || fixture.GetPart<InstallationMarkerPart>()?.Revision != offer.FacilityRevision
                    || fixture.SpatialZone != zone) return "fixture moved";
                if (offer.Service == "Bed" && (fixture.GetPart<BedPart>() is not { Occupied: false } bed
                    || bed.Owner != offer.Host?.ID)) return "bed unavailable";
                if (offer.Service == "Return" && (fixture.GetPart<FieldSiteDefensePart>()?.AssignmentSerial != offer.GuardAssignment
                    || FieldSiteAssignments.PlayerAssignment(box.GetPart<FieldSitePart>())?.Ready(zone) != true))
                    return "guard unavailable";
                if (fixture.GetPart<PackableFixturePart>()?.Kind == CampKinds.Bench
                    && (!Standing(fixture, box, zone, CampKinds.Bench) || !ForgeWorkReceipt.Ready(fixture, zone)))
                    return "bench unavailable";
            }
            if (offer.Service == "Meal" && !PorterMealCache.PublicMeal(offer.Stock, box)) return "serving unavailable";
            if (offer.Service == "Water" && !RoadWater.Clean(offer.Stock, box)) return "water unavailable";
            return offer.Refusal;
        }

        internal static void Describe(Entity box, List<string> rows)
        {
            // The short menu can run out of rows before the end of the list.
            if (box.GetProperty(Last) is string receipt && !string.IsNullOrEmpty(receipt))
                rows.Add("Last roadside visit · " + receipt);
            foreach (var p in box.Parts)
                if (p is RoadsideOfferPart offer)
                {
                    string status = Status(offer, box);
                    rows.Add($"Roadside {offer.NameOfService} · {Price(offer.Fee)}"
                        + (string.IsNullOrEmpty(status) ? "" : " · " + status));
                }
        }

        static string NamedSupply(Entity item) => StorageLabels.WithMark(item, InventoryPart.GetUnitDisplayName(item));

        static string Price(int fee) => fee == 0 ? "free" : fee == 1 ? "1 dram" : fee + " drams";

        // The owner can choose between food or vessel types. Each service
        // still occupies one public slot with a single withdrawal action.
        static IEnumerable<IRoadsideOffer> MenuServices(Entity box)
        {
            foreach (var service in Services)
            {
                yield return service;
                if (service is not (RoadMeal or RoadWater)
                    || box.Parts.OfType<RoadsideOfferPart>().Any(offer => offer.Service == service.Key)) continue;
                if (service is RoadMeal) yield return RoadMeal.Parcel;
                else yield return RoadWater.Flask;
            }
        }

        // WorldMenuOptions keeps every price's original command, stock and
        // revalidation. The flat inventory list remains available for dispatch.
        internal static void GroupPrices(List<InventoryAction> rows)
        {
            var offers = rows.Where(a => IsCommand(a.Command) && !string.IsNullOrEmpty(a.WorldMenuChoice))
                .GroupBy(a => a.Group).ToList();
            foreach (var group in offers)
            {
                var options = group.OrderByDescending(a => a.WorldMenuChoice == Price(0))
                    .Select(a => (Label: a.WorldMenuChoice, Action: a)).ToList();
                // If two supplies ever have the same printed name, keep their
                // separate rows instead of collapsing distinct offers.
                if (options.Count < 2 || options.Select(o => o.Label).Distinct().Count() != options.Count) continue;
                int first = rows.IndexOf(group.First());
                var row = options[0].Action.WithWorldMenuOptions(group.Key, options);
                row.FocusOptionsOnShortcut = true;
                rows[first] = row;
                foreach (var other in group.Skip(1)) rows.Remove(other);
            }
        }

        internal static IEnumerable<RouteWorkMenu.Entry> Choices(Entity host, Entity box, Zone zone)
        {
            if (!Manage(host, box, zone)) yield break;
            var at = zone.GetEntityCell(box);
            int placement = box.GetPart<PackableFixturePart>().PlacementSerial;
            int revision = box.GetPart<InstallationMarkerPart>().Revision;
            bool Ready() => Manage(host, box, zone) && zone.GetEntityCell(box) == at
                && box.GetPart<PackableFixturePart>()?.PlacementSerial == placement
                && box.GetPart<InstallationMarkerPart>()?.Revision == revision;
            foreach (var service in MenuServices(box))
            {
                var existing = box.Parts.OfType<RoadsideOfferPart>().FirstOrDefault(p => p.Service == service.Key);
                string key = Prefix + box.ID + "|" + service.Key + "|";
                if (existing != null)
                {
                    if (existing.Host != host) continue;
                    bool Active() => Ready() && existing.ParentEntity == box && box.Parts.Contains(existing)
                        && existing.Host == host;
                    yield return new RouteWorkMenu.Entry
                    {
                        Actor = host, Zone = zone, Cell = at, Label = "withdraw roadside " + existing.NameOfService,
                        Key = key + "cancel", Time = ActionTime.Free,
                        Hint = "Stop future use. Existing payments stand.", Before = Active, After = Active,
                        Apply = tx =>
                        {
                            tx.ApplyAtCommit(() => box.RemovePart(existing), () => box.AddPart(existing));
                            return true;
                        }
                    };
                    continue;
                }
                if (box.GetPart<ContainerPart>() is not { IsLocked: false, AllowsCleanAccess: true }
                    || !service.Offer(host, box, zone, out var stock, out var facility)) continue;
                int serial = facility?.GetPart<PackableFixturePart>()?.PlacementSerial ?? 0;
                int record = facility?.GetPart<InstallationMarkerPart>()?.Revision ?? 0;
                int guard = facility?.GetPart<FieldSiteDefensePart>()?.AssignmentSerial ?? 0;
                var secondary = service is RoadsideWorkshop ? RoadsideWorkshop.Supply(box, "KnotflaxCord") : null;
                string label = service.Label;
                bool parcel = service is RoadMeal { Wrapped: true };
                string name = parcel || service is RoadWater ? NamedSupply(stock) : null;
                // The selected hint still explains the injury. Leave room for a full mark and the price.
                if (parcel) label = name;
                else if (service is RoadWater) label += " (" + name + ")";
                else if (stock != null && service is RoadMeal) label += " (" + InventoryPart.GetUnitDisplayName(stock) + ")";
                foreach (int fee in new[] { 0, service.Price, service.Price + 3 })
                {
                    bool Available() => Ready() && box.GetPart<ContainerPart>() is { IsLocked: false, AllowsCleanAccess: true }
                        && !box.Parts.Any(p => p is RoadsideOfferPart prior && prior.Service == service.Key)
                        && service.Offer(host, box, zone, out var item, out var place) && item == stock && place == facility
                        && (name == null || name == NamedSupply(stock))
                        && (secondary == null || RoadsideWorkshop.Supply(box, "KnotflaxCord") == secondary)
                        && (facility?.GetPart<PackableFixturePart>()?.PlacementSerial ?? 0) == serial
                        && (facility?.GetPart<InstallationMarkerPart>()?.Revision ?? 0) == record
                        && (facility?.GetPart<FieldSiteDefensePart>()?.AssignmentSerial ?? 0) == guard
                        && WorldClock.CurrentTick <= int.MaxValue - WorldClock.DayLengthTicks * 2;
                    yield return new RouteWorkMenu.Entry
                    {
                        Actor = host, Zone = zone, Cell = at, Label = "offer roadside (" + Price(fee) + ") " + label,
                        Group = "offer roadside " + label, WorldChoice = Price(fee),
                        Key = key + "offer|" + fee, Time = ActionTime.Free, Before = Available, After = Available,
                        Claims = new[] { stock, facility, secondary }.Where(e => e != null).ToArray(),
                        Hint = parcel
                            ? "One injured worker passing beside this box within two days can heal 3d4 HP and stop one ordinary bleed. Their route stays the same."
                            : service is RoadMeal
                            ? "One meal within two days. An injured worker must pass beside this box. The offer won't change their route."
                            : service is RoadWater
                            ? "A parched worker passing beside this box within two days may drink one measure of fresh water. The vessel stays here."
                            : "One use by a passing worker within two days. Only the named service is offered.",
                        Apply = tx =>
                        {
                            var grant = new RoadsideOfferPart
                            {
                                GrantID = Guid.NewGuid().ToString("N"), SecondaryID = secondary?.ID,
                                FacilityPlacement = serial, FacilityRevision = record, GuardAssignment = guard,
                                Host = host, Facility = facility, NameOfService = label, Service = service.Key,
                                BoxID = box.ID, StockID = stock?.ID, ZoneID = zone.ZoneID, X = at.X, Y = at.Y,
                                Placement = placement, Revision = revision, Fee = fee, Units = service.Units,
                                Issued = WorldClock.CurrentTick, Until = WorldClock.CurrentTick + WorldClock.DayLengthTicks * 2
                            };
                            tx.ApplyAtCommit(() => box.AddPart(grant), () => box.RemovePart(grant));
                            // A promise to offer supper ends with a real posting. Only a
                            // later visitor transaction can record a meal actually eaten.
                            if (service is RoadMeal && fee == 0)
                                tx.AfterCommit(() =>
                                {
                                    const string quest = "SillRoadSupper";
                                    if (grant.ParentEntity == box && host == StoryletPart.LocalPlayer
                                        && StoryletPart.Current?.IsQuestActive(quest) == true)
                                        StoryletPart.Current.FinishObjective(quest, "offer", host);
                                });
                            return true;
                        }
                    };
                }
            }
        }

        internal static void Credit(Entity worker, RoadsideOfferPart grant, InventoryTransaction tx)
        {
            var box = grant.ParentEntity;
            var prior = box.GetProperty(Last);
            string line = $"Day {WorldClock.DayIndex(WorldClock.CurrentTick) + 1} · {worker.GetDisplayName()} · "
                + grant.NameOfService + " · " + Price(grant.Fee);
            tx.ApplyAtCommit(() => { box.RemovePart(grant); box.Properties[Last] = line; },
                () => { box.AddPart(grant); if (prior == null) box.Properties.Remove(Last); else box.Properties[Last] = prior; });
        }
    }

    internal sealed class RoadMeal : IRoadsideService
    {
        internal static readonly RoadMeal Parcel = new RoadMeal(wrapped: true);
        internal bool Wrapped { get; }
        internal RoadMeal(bool wrapped = false) => Wrapped = wrapped;
        public string Key => "Meal";
        public string Label => "meal for a hurt worker";
        public int Units => 1;
        public int Price => 1;

        public bool Offer(Entity host, Entity box, Zone zone, out Entity stock, out Entity facility)
        {
            facility = null;
            stock = box.GetPart<ContainerPart>().Contents.FirstOrDefault(item =>
                (item?.BlueprintName == "FieldMeal") == Wrapped && PorterMealCache.PublicMeal(item, box));
            return stock != null;
        }

        public bool Requested(Entity worker, RoadsideOfferPart offer) =>
            worker.GetStat("Hitpoints") is { } hp && hp.Value > 0 && hp.Value < hp.Max && hp.BaseValue < hp.Max
            && worker.GetPart<TravelCarePart>()?.LastDuty != worker.GetPart<JourneyPart>()?.WorkID
            && PorterMealCache.PublicMeal(offer.Stock, offer.ParentEntity);

        public bool Stage(Entity worker, RoadsideOfferPart offer, Func<bool> current, InventoryTransaction tx)
            => PorterMealCache.StagePublicMeal(worker, offer, current, tx);
    }

    internal static partial class PorterMealCache
    {
        // The named-guest grant takes precedence. Public use must never clear it.
        internal static bool PublicMeal(Entity item, Entity box) =>
            Read(box) == null && !box.HasPart<TravelMealGrantPart>() && StoredSupply(item, box)
            && (CompanionCareActions.WorkerMealHealing(item) != null || CompanionCareActions.RoadsideParcelHealing(item) != null);

        internal static bool StagePublicMeal(Entity worker, RoadsideOfferPart offer, Func<bool> current, InventoryTransaction tx)
        {
            var box = offer.ParentEntity;
            var item = offer.Stock;
            var zone = worker.SpatialZone;
            if (!PublicMeal(item, box) || Injured(worker) is not { } hp) return false;
            var permit = ForBox(offer.Host, box, item, zone);
            permit.Worker = worker.ID;
            permit.WorkerName = worker.GetDisplayName();
            permit.Duty = worker.GetPart<JourneyPart>().WorkID;
            permit.Fee = offer.Fee;
            bool parcel = item.BlueprintName == "FieldMeal";
            if (parcel) permit.ItemName = Named(item);
            if (!StageSupply(worker, offer.Host, zone, box, item, permit, hp, current, tx, roadsideParcel: parcel)) return false;
            tx.AfterCommit(() => RoadWearPart.Meal(worker, permit.Duty));
            return true;
        }
    }
}
