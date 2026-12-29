using System;
using System.Linq;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A repeatable, non-consuming reading copy. Only the stable catalog
    /// ID is saved; the full canonical text is loaded from shipped Resources.</summary>
    public sealed class ReadableDocumentPart : Part, IInventoryActionReceiptOwner
    {
        public override string Name => "ReadableDocument";
        public string DocumentId = "";

        /// <summary>The fact a successful reading sets (1), so quests can ask whether a
        /// document has been read (concern Read approaches).</summary>
        public static string ReadFact(string documentId) => "document_read." + documentId;

        public bool OwnsInventoryReceipt(string command)
            => command == "ReadDocument" && ParentEntity?.GetPart<ReadableDocumentPart>() == this;

        // Reading is independent of lift capacity. Only an open, accessible
        // vessel can supply this choice. Never withdraw the page to read it.
        public static IInventoryCommand OfferStoredRead(Entity actor, Zone zone, Entity holder, Entity item)
        {
            if (item?.GetPart<ReadableDocumentPart>() is not { } part || part.ParentEntity != item
                || holder?.GetPart<ContainerPart>() is not { } bin || bin.Contents == null
                || actor?.GetPart<InventoryPart>() is not { } pack || zone == null
                || item.GetPart<PhysicsPart>() is not { Takeable: true } physics
                || ReadableDocumentCatalog.Get(part.DocumentId)?.Blueprint != item.BlueprintName) return null;
            var cell = zone.GetEntityCell(holder);
            var origin = zone.GetEntityCell(actor);
            var contents = bin.Contents;
            string id = item.ID, holderId = holder.ID, documentId = part.DocumentId;
            bool SamePage(Entity e) => e == item || e?.ID == id;
            bool Current()
            {
                if (origin == null || zone.GetEntityCell(actor) != origin || !CarriedStorage.ActorCurrent(actor, zone)
                    || actor.GetPart<InventoryPart>() != pack || string.IsNullOrEmpty(id) || id == holderId
                    || holder.ID != holderId || holder.GetPart<ContainerPart>() != bin || bin.ParentEntity != holder
                    || bin.Contents != contents || bin.IsLocked || !bin.AllowsCleanAccess
                    || item.ID != id || item.GetPart<ReadableDocumentPart>() != part || part.ParentEntity != item
                    || part.DocumentId != documentId || item.GetPart<PhysicsPart>() != physics || !physics.Takeable
                    || physics.ParentEntity != item || physics.InInventory != holder || physics.Equipped != null
                    || item.SpatialZone != null || item.GetPart<RenderPart>()?.Visible != true
                    || LocalPorterReservationPart.Blocks(item) || !contents.Contains(item) || contents.Count(SamePage) != 1
                    || pack.Objects.Any(SamePage) || pack.EquippedItems.Values.Any(SamePage)) return false;
                if (cell == null) return CarriedStorage.TryBrowse(actor, holder, out var existing) && existing == bin;
                return bin.OffersAdjacentDeposit(actor, zone, cell) && !holder.HasPart<MerchantPickupHandoffPart>()
                    && !holder.HasPart<LocalShipmentReceiverPart>()
                    && holder.BlueprintName is not ("ConnectedKitchenEscrow" or "ConnectedKitchenPickup");
            }
            return Current() ? new PerformInventoryActionCommand(item, new StoredRead(actor, zone, holder, Current)) : null;
        }

        internal sealed class StoredRead
        {
            readonly Entity actor, holder;
            readonly Zone zone;
            internal readonly Func<bool> Current;

            internal StoredRead(Entity actor, Zone zone, Entity holder, Func<bool> current)
            { this.actor = actor; this.zone = zone; this.holder = holder; Current = current; }

            internal bool Claim(InventoryContext context, InventoryTransaction transaction)
                => context.Actor == actor && context.Zone == zone && Current()
                    && transaction.TryClaim(holder, actor, "ReadDocument");
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
                e.GetParameter<InventoryActionList>("Actions")?.AddAction("Read", "read", "ReadDocument", 'r', 20, time: ActionTime.Free);
            else if (e.ID == "InventoryAction" && e.GetStringParameter("Command") == "ReadDocument")
            {
                bool read = TryRead(e.GetParameter<Entity>("Actor"), e.GetParameter<Zone>("Zone"),
                    e.GetParameter<InventoryTransaction>("InventoryTransaction"), e.GetParameter<StoredRead>("StoredRead"));
                e.Handled = read;
                return !read;
            }
            return true;
        }

        /// <summary>Read through an actual carried/equipped reference or a nearby
        /// entity in the actor's zone. Returns false with a visible refusal when
        /// stale/inaccessible. Success queues complete text; pagination is UI-owned.
        /// Does not consume items, turns, health or RNG; the player's reading sets ReadFact.</summary>
        public bool TryRead(Entity actor, Zone zone) => TryRead(actor, zone, null, null);

        private bool TryRead(Entity actor, Zone zone, InventoryTransaction transaction, StoredRead stored)
        {
            if (actor == null || ParentEntity == null)
                return Reject(actor, "inaccessible-document", "That document is no longer within reach.");
            zone ??= actor?.SpatialZone;
            var item = ParentEntity;
            var origin = zone?.GetEntityCell(actor);
            var cell = zone?.GetEntityCell(item);
            string id = item.ID, key = DocumentId;
            var facts = NarrativeStatePart.Current;
            bool Current() => item != null && item.ID == id && item.GetPart<ReadableDocumentPart>() == this
                && ParentEntity == item && key == DocumentId && facts == NarrativeStatePart.Current
                && zone?.GetEntityCell(actor) == origin && zone?.GetEntityCell(item) == cell
                && (stored != null ? stored.Current() : CanReach(actor, zone)
                    && (cell == null || transaction == null || WorldResourceActions.DisclosedGroundOccupant(item, zone, cell)));

            if (!Current()) return Reject(actor, "inaccessible-document", "That document is no longer within reach.");
            var document = ReadableDocumentCatalog.Get(key);
            if (document == null) return Reject(actor, "missing-document", "The writing cannot be read.");
            var reading = new DocumentReadAudio(actor, zone, this, stored?.Current);
            void Publish()
            {
                reading.Arm();
                string text = document.Text;
                if (Concerns.ConcernWorld.Amendment(item) is string amendment)
                    text += "\n\n" + amendment;
                MessageLog.AddAnnouncement(document.Title + "\n\n" + text, reading);
                if (actor.HasTag("Player")) facts?.SetFact(ReadFact(key), 1);
                Diag.Record("event", "DocumentRead", actor: actor, target: item,
                    payload: new { documentId = key, source = document.Source });
            }
            if (transaction == null) Publish();
            else
            {
                if (!transaction.TryClaim(item, actor, "ReadDocument")) return false;
                transaction.BeforeCommit(Current);
                transaction.AfterCommit(Publish);
            }
            return true;
        }

        internal bool CanReach(Entity actor, Zone zone)
        {
            if (actor == null || ParentEntity == null || CombatSystem.IsDeathHandled(actor)) return false;
            if (actor.Statistics.ContainsKey("Hitpoints") && actor.GetStatValue("Hitpoints") <= 0) return false;
            if (actor.GetPart<InventoryPart>()?.Contains(ParentEntity) == true) return true;
            zone = zone ?? actor.SpatialZone;
            if (zone == null || !ReferenceEquals(actor.SpatialZone, zone)
                || !ReferenceEquals(ParentEntity.SpatialZone, zone)) return false;
            var from = zone.GetEntityCell(actor); var to = zone.GetEntityCell(ParentEntity);
            return from != null && to != null && SpatialQuery.Distance(zone, actor, ParentEntity) <= 1;
        }

        private bool Reject(Entity actor, string reason, string message)
        {
            MessageLog.Add(message);
            Diag.Record("event", "DocumentReadRejected", actor: actor, target: ParentEntity,
                payload: new { documentId = DocumentId, reason });
            return false;
        }
    }
}
