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
        public const string CopyDeskOilAction = "GiveCopyDeskOil";
        private static readonly ConditionalWeakTable<NodeData, CopyDeskOilOffer> CopyDeskOilOffers = new();

        private sealed class CopyDeskOilOffer
        {
            private readonly QuillholdCollation.RegisterVisit visit;
            internal readonly SettlementManager Manager;
            internal readonly SettlementState Settlement;
            private readonly (Entity Left, Entity Right) desks;
            internal int DeskCount => (desks.Left == null ? 0 : 1) + (desks.Right == null ? 0 : 1);
            internal readonly Dictionary<string, LiquidSupplyQuote> Payments = new();

            internal CopyDeskOilOffer(Entity speaker, Entity listener)
            {
                visit = new QuillholdCollation.RegisterVisit(speaker, listener);
                Manager = SettlementManager.Current;
                Settlement = Manager.ExistingSettlement(QuillholdCompositionPlan.ZoneID);
                desks = QuillholdDeskLighting.InstalledDesks(speaker.SpatialZone);
            }

            internal bool Current(LiquidSupplyQuote payment, bool itemsPaid) =>
                visit.Current(payment.Speaker, payment.Listener) && visit.Narrative.GetFact(QuillholdCollation.EntryFact) == visit.FiledEntry
                && SettlementManager.Current == Manager && Manager.ExistingSettlement(QuillholdCompositionPlan.ZoneID) == Settlement
                && QuillholdCollation.NeedsDeskOil(payment.Speaker, payment.Listener)
                && DeskCount > 0 && QuillholdDeskLighting.InstalledDesks(payment.Speaker.SpatialZone) == desks
                && (payment.Flask == null || LiquidVesselPart.HasCarriedOil(payment.Listener, payment.Flask))
                && payment.PaymentCurrent(poured: false, itemsPaid: itemsPaid);
        }

        private static NodeData OpenCopyDeskOil(ConcernData concern, Entity speaker, Entity listener)
        {
            if (ConversationManager.CurrentNode != ConversationManager.CurrentConversation?.GetStartNode()
                || concern.Id != QuillholdCollation.ConcernId || !QuillholdCollation.NeedsDeskOil(speaker, listener)) return null;
            return CopyDeskOilNode(concern, speaker, listener);
        }

        private static NodeData CopyDeskOilNode(ConcernData concern, Entity speaker, Entity listener)
        {
            var offer = new CopyDeskOilOffer(speaker, listener);
            if (offer.DeskCount == 0)
            {
                var emptyHall = Node("desk-oil|" + concern.Id, "\"There’s no desk lamp left in the copy hall to take oil. Keep yours.\"");
                emptyHall.Choices.Add(Back());
                return emptyHall;
            }

            string request = offer.DeskCount == 1
                ? "One desk lamp remains in the copy hall. Three measures of plain lamp oil will keep it burning through the evenings."
                : "Three measures of plain lamp oil will serve both desks.";
            var node = Node("desk-oil|" + concern.Id, "\"" + request
                + " Bottles and settled oil from one flask go on the same tally. You keep the flask. Ward oil is for the watch. "
                + "For bottles, ask Sill’s provisioner at the Larder. Look north from the well. "
                + "If two stone shops face each other there, take the street-level door on your right. We paid for the collation. The oil would be a gift.\"");
            var approach = concern.Approaches.Find(a => a.Id == "oil");
            if (approach?.Supply is { Blueprint: "LampOil", Count: 3, MeasuredLiquid: "oil", MixMeasuredWithItems: true } supply)
            {
                CopyDeskOilOffers.Add(node, offer);
                var bottles = MaterialBill(listener, supply, supply.Count).ToArray();
                if (bottles.Sum(bottle => bottle.Units) == supply.Count)
                    Add(new LiquidSupplyQuote(concern, approach, speaker, listener, null, null, 0, bottles),
                        "[Give 3 bottled measures of lamp oil.]");
                if (LiquidRegistry.IsInitialized && LiquidRegistry.Get(supply.MeasuredLiquid) != null)
                {
                    int number = 0;
                    foreach (var payment in FlaskPayments(concern, approach, speaker, listener))
                    {
                        if (!LiquidVesselPart.HasCarriedOil(listener, payment.Flask)) continue;
                        string measures = payment.Count == 1 ? "measure" : "measures";
                        Add(payment, $"[Pour {payment.Count} {measures} of settled oil (flask {++number}, {payment.Volume}/{payment.Capacity})"
                            + payment.ItemContribution + ". Keep flask.]");
                    }
                }

                void Add(LiquidSupplyQuote payment, string label)
                {
                    string token = Guid.NewGuid().ToString("N");
                    offer.Payments.Add(token, payment);
                    node.Choices.Add(new ChoiceData { Text = label, Target = "", Actions = new List<ConversationParam> {
                        new ConversationParam { Key = CopyDeskOilAction, Value = token } } });
                }
            }
            node.Choices.Add(Back());
            return node;
        }

        internal static string GiveCopyDeskOil(Entity speaker, Entity listener, string token)
        {
            const string changed = "desk_oil_changed";
            var node = ConversationManager.CurrentNode;
            if (node == null || token == null || !CopyDeskOilOffers.TryGetValue(node, out var offer)
                || !offer.Payments.TryGetValue(token, out var payment) || payment.Speaker != speaker || payment.Listener != listener
                || ConversationManager.Speaker != speaker || ConversationManager.Listener != listener) return changed;
            offer.Payments.Remove(token);

            if (!TryGiveCopyDeskOil(node, offer, payment))
            {
                if (ConversationManager.CurrentNode == node && ConversationManager.Speaker == speaker && ConversationManager.Listener == listener)
                {
                    ConversationManager.CurrentNode = QuillholdCollation.NeedsDeskOil(speaker, listener)
                        ? CopyDeskOilNode(payment.Concern, speaker, listener) : ConversationManager.CurrentConversation?.GetStartNode();
                    MessageLog.Add("The handover changed. Check the oil again.");
                }
                return changed;
            }

            if (ConversationManager.CurrentNode == node && ConversationManager.Speaker == speaker && ConversationManager.Listener == listener)
            {
                string evening = offer.DeskCount == 1 ? "We can work by the remaining desk lamp this evening."
                    : "That gives the copy desks their evening hours again.";
                var receipt = Node("desk-oil-received|" + payment.Concern.Id,
                    "\"Thank you. " + evening + " Your collation is in the register as you left it.\"");
                receipt.Choices.Add(Back());
                ConversationManager.CurrentNode = receipt;
            }
            MessageLog.Add(payment.Flask == null ? "You give the copyists three measures of lamp oil."
                : "You give the copyists three measures of lamp oil and keep your flask.");
            return null;
        }

        private static bool TryGiveCopyDeskOil(NodeData node, CopyDeskOilOffer offer, LiquidSupplyQuote payment)
        {
            var tx = new InventoryTransaction();
            try
            {
                bool Current(bool itemsPaid) => ConversationManager.CurrentNode == node && offer.Current(payment, itemsPaid);
                if (!Current(false) || !payment.Reserve(tx, CopyDeskOilAction) || !Current(false)) return false;
                if (payment.Items.Length != 0 && !StageMaterialBill(payment.Items, payment.Listener, payment.Inventory, tx, CopyDeskOilAction))
                    return false;

                tx.BeforeCommit(() => Current(true));
                if (payment.Flask != null) tx.ApplyAtCommit(payment.Pour, payment.RestoreFlask);
                tx.ApplyAtCommit(() => offer.Settlement.SetCondition(QuillholdDeskLighting.Condition, true),
                    () => offer.Settlement.SetCondition(QuillholdDeskLighting.Condition, false));
                tx.AfterCommit(() => QuillholdDeskLighting.InvalidateActive(offer.Manager, QuillholdCompositionPlan.ZoneID));
                tx.Commit();
                return true;
            }
            catch (InvalidOperationException) when (!tx.IsCommitted) { return false; }
            finally { tx.Rollback(); }
        }
    }
}
