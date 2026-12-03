using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed partial class CivilianAidPart
    {
        internal const string InkFavor = "AcceptScribeInk";
        const string HealerKey = "SillScribe.Healer";
        const string FavorKey = "SillScribe.InkFavor";
        const int Departed = 1, Given = 2;

        static int TreatableAilments(Entity patient)
        {
            int count = patient.GetEffect<PoisonedEffect>() is { Duration: not 0 } ? 1 : 0;
            if (patient.GetEffect<PoisonedByGasEffect>() is { Duration: not 0 }) count++;
            if (patient.GetEffect<BleedingEffect>() is { Duration: not 0 }) count++;
            return count;
        }

        bool WithOwnScribe(Entity actor, Zone zone)
        {
            if (actor?.HasTag("Player") != true || string.IsNullOrEmpty(actor.ID) || actor == ParentEntity
                || ParentEntity?.BlueprintName != "Scribe" || zone?.ZoneID != SillCourtComposition.ZoneID) return false;
            var manager = WorldLocationContext.For(zone);
            return manager?.ActiveZone == zone && manager.CachedZones.TryGetValue(zone.ZoneID, out var cached) && cached == zone
                && WorldResourceActions.Ground(actor, zone) && SecondExplorationActions.Live(actor)
                && SecondExplorationActions.Live(ParentEntity) && ParentEntity.GetPart<CivilianAidPart>() == this
                && FindSillScribe(zone, manager) == ParentEntity;
        }

        bool CanRememberHealer(Entity actor, Zone zone) => WithOwnScribe(actor, zone)
            && string.IsNullOrEmpty(ParentEntity.GetProperty(HealerKey)) && ParentEntity.GetIntProperty(FavorKey) == 0;

        void RememberHealer(Entity actor)
        {
            ParentEntity.Properties[HealerKey] = actor.ID;
            MessageLog.Add($"{ParentEntity.GetDisplayName()} says, \"I'll remember your medicine. Bring a used grimoire next time you're in Sill. If I've a spare ink vial, it's yours.\"");
        }

        // A visit elsewhere begins when the donor reaches another local map.
        // Merely viewing the atlas, loading or inspecting a cached zone does not count.
        internal static void RecordSillDeparture(Zone previous, Zone next, OverworldZoneManager manager)
        {
            if (manager.ActiveZone != next || !manager.CachedZones.TryGetValue(SillCourtComposition.ZoneID, out var sill)
                || !manager.CachedZones.TryGetValue(next.ZoneID, out var at) || at != next) return;
            bool viaAtlas = WorldMap.IsWorldMapZoneID(previous.ZoneID);
            if (!viaAtlas && previous != sill) return;
            var arrivals = next.GetEntitiesWithTag("Player");
            bool FromSill(Entity traveler) => !viaAtlas
                || traveler.GetPart<WorldMapPart>() is { HasSavedSurface: true, LastZoneIDOnSurface: SillCourtComposition.ZoneID };
            if (!arrivals.Any(FromSill)) return;
            var scribe = FindSillScribe(sill, manager);
            string healer = scribe?.GetProperty(HealerKey);
            if (string.IsNullOrEmpty(healer) || scribe.GetIntProperty(FavorKey) != 0) return;
            var location = WorldMap.FromZoneID(next.ZoneID);
            if (!manager.WorldMap.InBounds(location.x, location.y) || location.z < 0
                || WorldMap.ToZoneID(location.x, location.y, location.z) == sill.ZoneID) return;
            if (arrivals.Count(e => e.ID == healer && FromSill(e) && WorldResourceActions.Ground(e, next)) == 1
                && !sill.GetEntitiesWithTag("Player").Any(e => e.ID == healer)
                && (!viaAtlas || !previous.GetEntitiesWithTag("Player").Any(e => e.ID == healer)))
                scribe.IntProperties[FavorKey] = Departed;
        }

        internal static bool RetainSillFavor(OverworldZoneManager manager, string id) =>
            id == SillCourtComposition.ZoneID && manager.CachedZones.TryGetValue(id, out var zone)
            && !string.IsNullOrEmpty(FindSillScribe(zone, manager)?.GetProperty(HealerKey));

        string DescribeSillFavor(DescribeContext context)
        {
            var zone = context?.Zone;
            if (!WithOwnScribe(context?.Viewer, zone) || context.Owner != ParentEntity
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, context.Cell)) return null;
            string healer = ParentEntity.GetProperty(HealerKey);
            if (string.IsNullOrEmpty(healer))
                return ParentEntity.GetStat("Hitpoints") is Stat hp && hp.Value < hp.Max || TreatableAilments(ParentEntity) > 0
                    ? "The scribe rests a hand on the closed ledger. The day's entries will have to wait." : null;
            if (healer != context.Viewer.ID) return null;
            return ParentEntity.GetIntProperty(FavorKey) switch
            {
                Given => "Remembers the medicine you brought and the bottle of ink you received.",
                Departed => "Remembers your medicine. Show a partly spent grimoire to ask for a spare ink vial. The scribe sells the last bottle to pay for its replacement.",
                _ => "Remembers your medicine. Bring a partly spent grimoire on your next visit to Sill for a spare ink vial."
            };
        }

        static Entity[] Stock(Entity owner)
        {
            var pack = owner.GetPart<InventoryPart>();
            return pack?.Objects.Where(item => item?.GetPart<InkVialPart>() is { } ink && ink.LegacyPayload(item)
                && !SecondExplorationActions.Special(item) && !item.HasPart<RentalPart>()
                && InkActionRules.Carried(owner, pack, item)).ToArray() ?? Array.Empty<Entity>();
        }

        static long Units(IEnumerable<Entity> stock) => stock.Sum(item => (long)SecondExplorationActions.Units(item));
        static string StockKey(IEnumerable<Entity> stock, Entity spent = null) => string.Join("|",
            stock.Select(item => (item, count: SecondExplorationActions.Units(item) - (item == spent ? 1 : 0)))
                .Where(row => row.count > 0).Select(row =>
                    Uri.EscapeDataString(row.item.ID) + ":" + row.count.ToString(CultureInfo.InvariantCulture)));

        static bool Fits(Entity actor, Entity vial)
        {
            var pack = actor.GetPart<InventoryPart>();
            return pack != null && (pack.MaxWeight < 0 || (long)pack.GetCarriedWeight() + Math.Max(0, HandlingService.GetWeight(vial)) <= pack.MaxWeight);
        }

        string BookKey(Entity actor, Entity book)
        {
            var charge = book?.GetPart<GrimoireChargePart>();
            if (GrimoireInkService.PreviewGain(actor, charge) <= 0) return null;
            return FormattableString.Invariant($"{InkFavor}|{Uri.EscapeDataString(ParentEntity.ID)}|{Uri.EscapeDataString(actor.ID)}|{Uri.EscapeDataString(book.ID)}|{charge.Charges}|{charge.MaxCharges}|{charge.ChargesPerVial}");
        }

        bool ReturningHealer(Entity actor, Zone zone) => WithOwnScribe(actor, zone)
            && ParentEntity.GetProperty(HealerKey) == actor.ID && ParentEntity.GetIntProperty(FavorKey) == Departed;

        void AddInkFavor(Entity actor, Zone zone, InventoryActionList actions)
        {
            if (actions == null || !ReturningHealer(actor, zone)) return;
            var books = actor.GetPart<InventoryPart>().Objects.Where(book => BookKey(actor, book) != null).ToArray();
            if (books.Length == 0)
            {
                actions.AddDisabled(InkFavor, "ask for ink", "needs-used-book", "Bring a charge-bearing grimoire that has spent some ink.", priority: 25);
                return;
            }
            var stock = Stock(ParentEntity);
            if (Units(stock) < 2)
            {
                string reason = stock.Length == 0 ? "I remember your medicine. I'm out of writing ink."
                    : "I can't give away my last bottle. I'll sell it to pay for its replacement.";
                actions.AddDisabled(InkFavor, "ask for a spare ink vial", "no-spare-ink", reason, priority: 25);
                return;
            }
            if (!Fits(actor, stock[0]))
            {
                actions.AddDisabled(InkFavor, "accept spare ink", "pack-full", "Make room in your pack for an ink vial.", priority: 25);
                return;
            }
            string inventory = StockKey(stock);
            foreach (var book in books)
                actions.AddActionWithHint(InkFavor, "accept spare ink for " + book.GetDisplayName(), BookKey(actor, book) + "|" + inventory,
                    "One vial from the scribe's own stock, in thanks for your medicine. Re-ink the book from your pack.", priority: 25, time: ActionTime.OneAction);
        }

        bool AcceptInk(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            if (!ReturningHealer(actor, zone)) return false;
            var scribe = ParentEntity;
            var stock = Stock(scribe);
            if (Units(stock) < 2 || !Fits(actor, stock[0])) return false;
            var pack = actor.GetPart<InventoryPart>();
            string suffix = "|" + StockKey(stock);
            var book = pack.Objects.FirstOrDefault(item => BookKey(actor, item) is string key && key + suffix == command);
            if (book == null || !tx.TryClaim(book, actor, command) || stock.Any(vial => !tx.TryClaim(vial, actor, command))) return false;
            var vial = stock[0];
            var remaining = stock.Where(item => item != vial || SecondExplorationActions.Units(vial) > 1).ToArray();
            string expectedStock = StockKey(stock, vial), bookKey = BookKey(actor, book);
            var inkLimit = book.GetPart<GrimoireChargePart>();
            var shelf = scribe.GetPart<InventoryPart>();
            var source = InventoryTransferSnapshot.Capture(shelf, vial);
            var origin = zone.GetEntityCell(actor);
            var counter = zone.GetEntityCell(scribe);
            var recipientStock = Units(Stock(actor));
            Entity moved = vial;
            tx.Do(null, source.Restore);
            if (!source.Apply(() => SecondExplorationActions.Units(vial) > 1
                ? (moved = vial.GetPart<StackerPart>().SplitStack(1)) != null : shelf.RemoveObject(vial))) return false;
            if (!tx.TryClaim(moved, actor, command) || !source.ClaimChanges(tx, actor, command)) return false;
            var destination = InventoryTransferSnapshot.Capture(pack, moved);
            tx.Do(null, destination.Restore);
            Entity received = null;
            if (!destination.Apply(() => pack.AddCraftedUnitWithinCapacity(moved, out received))
                || !destination.ClaimChanges(tx, actor, command)) return false;
            source.WatchChangedOwners(tx);
            destination.WatchChangedOwners(tx);
            tx.BeforeCommit(() => ReturningHealer(actor, zone) && Current(actor, zone)
                && zone.GetEntityCell(actor) == origin && zone.GetEntityCell(scribe) == counter
                && scribe.GetPart<InventoryPart>() == shelf && actor.GetPart<InventoryPart>() == pack
                && book.GetPart<GrimoireChargePart>() == inkLimit && BookKey(actor, book) == bookKey
                && Stock(scribe).SequenceEqual(remaining) && StockKey(remaining) == expectedStock
                && Stock(actor).Contains(received) && Units(Stock(actor)) == recipientStock + 1
                && (pack.MaxWeight < 0 || pack.GetCarriedWeight() <= pack.MaxWeight));
            tx.ApplyAtCommit(() => scribe.IntProperties[FavorKey] = Given, () => scribe.IntProperties[FavorKey] = Departed);
            tx.AfterCommit(() => MessageLog.Add($"{scribe.GetDisplayName()} gives you one ink vial for the medicine you brought. Use it to re-ink your book."));
            return true;
        }
    }
}
