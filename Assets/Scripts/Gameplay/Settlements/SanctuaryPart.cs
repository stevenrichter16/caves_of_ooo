using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Marker part: the wearer is a sanctuary (shrine, altar, holy site).
    /// Wounded Passive NPCs carrying <see cref="AIFleeToShrinePart"/> scan
    /// the zone for entities with this part and treat the nearest one as
    /// their flee waypoint.
    ///
    /// Also exposes a donation action: five drams grant the donating
    /// actor a temporary minor Stoneskin blessing. The shrine itself has
    /// no charged, depleted or paid state. It does not heal on arrival.
    ///
    /// Blueprint attachment:
    ///   { "Name": "Sanctuary", "Params": [] }
    ///
    /// Intended wearers: Shrine blueprint (M3.3), plus future altar /
    /// hearth blueprints as settlement content grows.
    /// </summary>
    public class SanctuaryPart : Part, IDescribeQuickWorldState, IInventoryActionReceiptOwner
    {
        public override string Name => "Sanctuary";

        /// <summary>BIOME-OVERHAUL A4 — donation cost in drams.</summary>
        public const int DonationCost = 5;

        /// <summary>Blessing: minor stoneskin (damage −1 per hit).</summary>
        public const int BlessingReduction = 1;
        public const int BlessingDuration = 150;

        private const string Command = "DonateAtShrine";
        private static string Price => $"donate {DonationCost} drams";
        private static string Benefit => $"Stoneskin reduces damage by {BlessingReduction} per hit for {BlessingDuration} turns.";

        bool IInventoryActionReceiptOwner.OwnsInventoryReceipt(string command) => command == Command;
        ReaderScope IDescribeState.Scope => ReaderScope.Both;
        int IDescribeState.Order => 40;
        string IDescribeState.DescribeState(DescribeContext context)
            => context != null && context.Owner == ParentEntity
                && Disclosed(context.Zone,context.Cell)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, context.Zone, context.Cell)
                ? $"An offering costs {DonationCost} drams. {Benefit}" : null;

        // Use the shared fog footprint for visibility, then check the
        // physical owner and the actor on their real floor.
        static bool Disclosed(Zone zone,Cell cell) => cell!=null && zone!=null
            && zone.GetCell(cell.X,cell.Y,cell.Level)==cell
            && CellStatusReadout.IsDisclosedCell(zone,zone.GetCell(cell.X,cell.Y));

        private static string Shortfall(Entity actor)
        {
            int missing = DonationCost - System.Math.Max(0, TradeSystem.GetDrams(actor));
            return $"You need {missing} more " + (missing == 1 ? "dram." : "drams.");
        }

        private bool InReach(Entity actor, Zone zone) => ParentEntity?.GetPart<SanctuaryPart>() == this
            && WorldResourceActions.Nearby(actor, ParentEntity, zone);

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actions = e.GetParameter<InventoryActionList>("Actions");
                var viewer = e.GetParameter<Entity>("Actor");
                var zone = viewer?.SpatialZone;
                var cell = zone?.GetEntityCell(ParentEntity);
                bool local = InReach(viewer, zone) && Disclosed(zone,cell)
                    && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell);
                if (local && TradeSystem.GetDrams(viewer) < DonationCost)
                    actions?.AddDisabled("Donate", Price, "offering-cost", Shortfall(viewer) + " " + Benefit, 'o', 20);
                else
                    actions?.AddActionWithHint("Donate", Price, Command,
                        local && viewer.HasEffect<StoneskinEffect>() ? "Add another layer. " + Benefit : Benefit,
                        'o', 20, time: ActionTime.Free);
                return true;
            }
            if (e.ID != "InventoryAction" || e.GetStringParameter("Command") != Command) return true;

            var actor = e.GetParameter<Entity>("Actor");
            if (actor == null) return true;
            var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
            bool paid = Offer(actor, e.GetParameter<Zone>("Zone") ?? actor.SpatialZone, transaction);
            // Direct event callers expect a handled refusal. A command must
            // instead fail so its enclosing inventory transaction rolls back.
            e.Handled = paid || transaction == null;
            return !e.Handled;
        }

        private bool Offer(Entity actor, Zone zone, InventoryTransaction transaction)
        {
            if (!InReach(actor, zone))
            {
                MessageLog.Add("Stand beside the shrine to make an offering.");
                return false;
            }
            if (TradeSystem.GetDrams(actor) < DonationCost)
            {
                MessageLog.Add(Shortfall(actor));
                return false;
            }
            bool own = transaction == null;
            transaction ??= new InventoryTransaction();
            try
            {
                if (!transaction.TryClaim(ParentEntity, actor, Command)) return false;
                var blessing = new StoneskinEffect(BlessingReduction, BlessingDuration);
                // Each donation adds a separate layer. Roll back only this one.
                transaction.Do(null, () => actor.GetPart<StatusEffectsPart>()?.RemoveEffect(blessing));
                if (!actor.ForceApplyEffect(blessing))
                {
                    MessageLog.Add("The blessing failed. You keep your drams.");
                    return false;
                }
                if (!Ledger.StageDebit(actor, DonationCost, "shrine-offering", transaction)) return false;
                transaction.BeforeCommit(() => InReach(actor, zone)
                    && actor.GetPart<StatusEffectsPart>()?.GetAllEffects().Contains(blessing) == true);
                transaction.AfterCommit(() =>
                {
                    MessageLog.Add($"You offer {DonationCost} drams. {Benefit}");
                    if (CavesOfOoo.Diagnostics.Diag.IsChannelEnabled("furniture"))
                    {
                        CavesOfOoo.Diagnostics.Diag.Record(
                            category: "furniture", kind: "Blessed",
                            actor: actor,
                            payload: new { cost = DonationCost, duration = BlessingDuration });
                    }
                });
                if (own) transaction.Commit();
                return true;
            }
            finally
            {
                if (own) transaction.Rollback();
            }
        }
    }
}
