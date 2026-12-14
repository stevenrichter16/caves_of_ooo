using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;

namespace CavesOfOoo.Concerns
{
    public static partial class ConcernConversation
    {
        private static readonly ConditionalWeakTable<NodeData, Dictionary<string, MeasuredInkQuote>> MeasuredInkQuotes = new();

        internal static bool UsesMeasuredInk(ConcernSupplyData supply) => supply is
            { Blueprint: "InkVial", MeasuredLiquid: MeasuredGrimoireInk.LiquidId, MixMeasuredWithItems: true,
                MeasuredUnitsPerItem: MeasuredGrimoireInk.BatchVolume, Count: >= 2 and <= 8 }
            && string.IsNullOrEmpty(supply.MaterialGrade);

        private static bool UsableInkVessel(Entity owner) => !owner.HasEffect<BrokenEffect>() && !owner.HasEffect<FrozenEffect>()
            && owner.GetPart<DestructiblePart>() is not { Gone: true };

        private static bool IsSealedInk(Entity owner) => owner.GetPart<InkVialPart>()?.LegacyPayload(owner) == true
            && UsableInkVessel(owner);

        private static IEnumerable<InkDebit> MeasuredInkDebits(Entity listener, ConcernSupplyData supply)
        {
            var pack = listener?.GetPart<InventoryPart>();
            if (pack == null) yield break;
            foreach (var item in pack.Objects.Where(item => item != null).OrderBy(item => item.ID, StringComparer.Ordinal))
            {
                var vessel = item.GetPart<LiquidVesselPart>();
                if (InkActionRules.CarriedVessel(listener, pack, item, vessel)
                    && UsableInkVessel(item)
                    && vessel.Volume >= supply.MeasuredUnitsPerItem && vessel.Volume <= vessel.Capacity
                    && vessel.LiquidId == supply.MeasuredLiquid)
                    yield return new InkDebit(item, vessel, supply.MeasuredUnitsPerItem);
            }
        }

        private static string DescribeMeasuredInk(Entity listener, ConcernSupplyData supply)
        {
            int sealedCount = MaterialBill(listener, supply, supply.Count, IsSealedInk).Sum(payment => payment.Units);
            int measuredCount = MeasuredInkDebits(listener, supply).Take(supply.Count).Count();
            return $" ({supply.Count} portions needed. Ready: {sealedCount} sealed, {measuredCount} measured. "
                + $"A measured portion needs {supply.MeasuredUnitsPerItem} blots in one vessel";
        }

        private sealed class InkDebit
        {
            internal readonly Entity Owner;
            private readonly LiquidVesselPart vessel;
            private readonly string id, liquid;
            private readonly int capacity, volume, count;

            internal InkDebit(Entity owner, LiquidVesselPart vessel, int count)
            {
                Owner = owner; this.vessel = vessel; this.count = count;
                id = owner.ID; liquid = vessel.LiquidId; volume = vessel.Volume; capacity = vessel.Capacity;
            }

            internal string Caption(int number)
            {
                string name = StorageLabels.TryRead(Owner, out var label) && !string.IsNullOrEmpty(label.Display)
                    ? label.Display + " " + Owner.GetDisplayName() : Owner.GetDisplayName();
                return $"{name} {number} ({volume}→{volume - count}/{capacity})";
            }

            internal bool Current(Entity actor, InventoryPart pack) => Owner.ID == id
                && InkActionRules.CarriedVessel(actor, pack, Owner, vessel)
                && UsableInkVessel(Owner)
                && vessel.Capacity == capacity && vessel.Volume == volume && vessel.LiquidId == liquid;

            internal void Stage(InventoryTransaction tx) => tx.ApplyAtCommit(() =>
            {
                vessel.Volume = volume - count;
                if (vessel.Volume == 0) vessel.LiquidId = "";
            }, () =>
            {
                vessel.Volume = volume;
                vessel.LiquidId = liquid;
            });
        }

        private sealed class MeasuredInkQuote
        {
            internal readonly Entity Speaker, Listener;
            internal readonly ConcernData Concern;
            internal readonly ConcernApproachData Approach;
            internal readonly InventoryPart Pack;
            internal readonly NarrativeStatePart Narrative;
            internal readonly string Fact;
            internal readonly InkDebit[] Debits;
            internal readonly MaterialPayment[] Sealed;
            internal readonly string Payment;
            private readonly Zone zone;
            private readonly Cell issuerCell, playerCell;
            private readonly string speakerId, listenerId;
            private readonly ConcernSupplyData supply;
            private readonly int required;

            internal MeasuredInkQuote(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener,
                InkDebit[] debits, MaterialPayment[] sealedVials)
            {
                Concern = concern; Approach = approach; Speaker = speaker; Listener = listener;
                Pack = listener.GetPart<InventoryPart>(); Narrative = NarrativeStatePart.Current;
                Fact = ConcernRegistry.DoneFact(concern.Id, approach.Id);
                supply = approach.Supply; required = supply.Count; Debits = debits; Sealed = sealedVials;
                speakerId = speaker.ID; listenerId = listener.ID;
                zone = speaker.SpatialZone; issuerCell = zone.GetEntityCell(speaker); playerCell = zone.GetEntityCell(listener);
                int sealedCount = required - debits.Length;
                string sealedText = $"{sealedCount} sealed ink {(sealedCount == 1 ? "vial" : "vials")}";
                Payment = debits.Length == 0 ? sealedText : $"{debits.Length * supply.MeasuredUnitsPerItem} blots of writing ink"
                    + (sealedCount == 0 ? "" : $" and {sealedText}");
            }

            internal bool Current(bool itemsPaid) => ConversationManager.Speaker == Speaker && ConversationManager.Listener == Listener
                && CanMeasureSupply(Concern, Approach, Speaker, Listener) && !FactionManager.IsHostile(Speaker, Listener)
                && ReferenceEquals(ConcernRegistry.Get(Concern.Id), Concern) && Concern.Approaches.Contains(Approach)
                && Approach.Supply == supply && UsesMeasuredInk(supply) && supply.Count == required
                && NarrativeStatePart.Current == Narrative && Narrative.GetFact(Fact) == 0
                && ReceivedSupply(Concern) == null
                && Speaker.SpatialZone == zone && Listener.SpatialZone == zone
                && zone.GetEntityCell(Speaker) == issuerCell && zone.GetEntityCell(Listener) == playerCell
                && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone)
                && Speaker.ID == speakerId && Listener.ID == listenerId && Listener.GetPart<InventoryPart>() == Pack
                && Debits.All(debit => debit.Current(Listener, Pack))
                && Sealed.All(payment => IsSealedInk(payment.Owner) && payment.Current(Listener, Pack, itemsPaid));
        }

        private static void AddMeasuredInkChoices(NodeData node, ConcernData concern, ConcernApproachData approach,
            Entity speaker, Entity listener)
        {
            var supply = approach.Supply;
            var debits = MeasuredInkDebits(listener, supply).Take(supply.Count).ToArray();
            for (int measured = debits.Length; measured >= 0; measured--)
            {
                int sealedCount = supply.Count - measured;
                var sealedVials = MaterialBill(listener, supply, sealedCount, IsSealedInk).ToArray();
                if (sealedVials.Sum(payment => payment.Units) != sealedCount) continue;
                var quote = new MeasuredInkQuote(concern, approach, speaker, listener, debits.Take(measured).ToArray(), sealedVials);
                if (!quote.Current(false)) continue;
                string token = Guid.NewGuid().ToString("N");
                MeasuredInkQuotes.GetOrCreateValue(node).Add(token, quote);
                var sources = string.Join(", ", quote.Debits.Select((debit, index) => debit.Caption(index + 1)));
                node.Choices.Add(new ChoiceData
                {
                    Text = measured == 0 ? $"[Give {quote.Payment}.]" :
                        $"[Give {quote.Payment}. Pour from {sources}. Keep the reusable vessels.]",
                    Target = "",
                    Actions = new List<ConversationParam> { new ConversationParam { Key = LiquidSupplyAction, Value = token } }
                });
            }
        }

        private static string HandMeasuredInk(NodeData node, Dictionary<string, MeasuredInkQuote> quotes, string token,
            MeasuredInkQuote quote, Entity speaker, Entity listener)
        {
            const string changed = "measured_supply_changed";
            if (quote.Speaker != speaker || quote.Listener != listener || !quotes.Remove(token)) return changed;
            if (!TryHandMeasuredInk(node, quote))
            {
                if (ConversationManager.CurrentNode == node && ConversationManager.Speaker == speaker
                    && ConversationManager.Listener == listener && CanMeasureSupply(quote.Concern, quote.Approach, speaker, listener))
                {
                    MessageLog.Add("The available ink changed. Check the handover again.");
                    ConversationManager.CurrentNode = StatusNode(quote.Concern, speaker, listener);
                }
                return changed;
            }

            MessageLog.Add(quote.Debits.Length == 0 ? $"You give {quote.Payment}." :
                $"You give {quote.Payment} and keep the reusable vessels.");
            Record("SupplyHanded", speaker, quote.Concern, quote.Approach.Id);
            ConversationManager.CurrentNode = StatusNode(quote.Concern, speaker, listener);
            return null;
        }

        private static bool TryHandMeasuredInk(NodeData node, MeasuredInkQuote quote)
        {
            var listener = quote.Listener;
            var tx = new InventoryTransaction();
            try
            {
                if (!quote.Current(false) || !tx.TryClaimAction(listener) || !tx.TryClaim(quote.Speaker, listener, LiquidSupplyAction)
                    || !quote.Debits.All(debit => tx.TryClaim(debit.Owner, listener, LiquidSupplyAction))
                    || !ReserveMaterialBill(quote.Sealed, listener, tx, LiquidSupplyAction)
                    || ConversationManager.CurrentNode != node || !quote.Current(false)) return false;
                if (quote.Sealed.Length != 0 && !StageMaterialBill(quote.Sealed, listener, quote.Pack, tx, LiquidSupplyAction)) return false;
                tx.BeforeCommit(() => ConversationManager.CurrentNode == node && quote.Current(true));
                foreach (var debit in quote.Debits) debit.Stage(tx);
                tx.ApplyAtCommit(() => quote.Narrative.SetFact(quote.Fact, 1), () => quote.Narrative.SetFact(quote.Fact, 0));
                tx.Commit();
                return true;
            }
            catch (InvalidOperationException) when (!tx.IsCommitted) { return false; }
            finally { tx.Rollback(); }
        }
    }
}
