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
        public const string MaterialSupplyAction = "HandConcernMaterialSupply";

        private static readonly ConditionalWeakTable<NodeData, Dictionary<string, MaterialSupplyQuote>> MaterialSupplyQuotes = new();

        private static bool UsesClayGrade(ConcernSupplyData supply) => supply?.Blueprint == "FireClay"
            && supply.MaterialGrade == RepairMaterialPart.LiningClay && string.IsNullOrEmpty(supply.MeasuredLiquid);

        internal static bool UsesFoodPortions(ConcernSupplyData supply) => supply?.FoodPortions == true
            && !string.IsNullOrEmpty(supply.Blueprint) && supply.Count > 0 && string.IsNullOrEmpty(supply.MeasuredLiquid)
            && string.IsNullOrEmpty(supply.MaterialGrade) && !supply.MixMeasuredWithItems && supply.MeasuredUnitsPerItem == 0;

        private static bool CanHandMaterialSupply(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener)
            => CanHandSupplyInPerson(concern, approach, speaker, listener)
                && (UsesClayGrade(approach.Supply) || UsesFoodPortions(approach.Supply)
                    && ConversationPredicates.CheckAll(concern.Requires, speaker, listener));

        private static FoodPart ProvisionFood(Entity item)
        {
            var food = item?.GetPart<FoodPart>();
            if (food?.GetType() != typeof(FoodPart) || food.ParentEntity != item || food.Cooking != "Meal"
                || item.Parts.Count(part => part is FoodPart) != 1
                || !item.HasTag("Item") || item.HasTag("Creature") || item.HasTag("Terrain")
                || item.HasTag("QuestItem") || item.HasTag("NoTrade") || item.HasTag("RegionalSituationCargo")
                || LocalPorterReservationPart.Blocks(item)
                || item.HasPart<TonicPart>() || item.HasPart<CureTonicPart>() || item.HasPart<StatusTonicPart>()
                || item.HasPart<ReagentPart>() || item.HasPart<BrewItemPart>()
                || item.GetPart<ContainerPart>()?.Contents?.Count > 0 || item.GetPart<LiquidVesselPart>()?.Volume > 0
                || item.GetPart<DestructiblePart>() is { Gone: true } || HasFoodHazard(item)
                || !string.IsNullOrEmpty(food.Healing) && !DiceRoller.TryGetHealingRange(food.Healing, out _, out _)
                || (!string.IsNullOrEmpty(food.MealStat) || food.MealBonus != 0)
                    && !PreparedMealEffect.Valid(food.MealStat, food.MealBonus, food.MealDuration)) return null;
            return food;
        }

        private static bool HasFoodHazard(Entity item) => item.GetPart<StatusEffectsPart>()?.GetAllEffects().Any(effect =>
            effect?.Owner == item && effect.Duration != 0
            && (effect is BurningEffect or PoisonedEffect or PoisonedByGasEffect or AcidicEffect
                || effect is LiquidCoveredEffect { Amount: > 0 } coat
                && LiquidRegistry.IsInitialized && LiquidRegistry.Get(coat.LiquidId)?.PerTurnDamage?.Amount > 0)) == true;

        private static IEnumerable<MaterialPayment> MaterialBill(Entity listener, ConcernSupplyData supply, int required,
            Predicate<Entity> accepts = null)
        {
            var inventory = listener?.GetPart<InventoryPart>();
            bool compatibleClay = UsesClayGrade(supply);
            bool foodPortions = UsesFoodPortions(supply);
            if (inventory == null || required < 1 || !compatibleClay && !foodPortions && supply?.MixMeasuredWithItems != true) yield break;
            var factory = ConversationActions.Factory;
            foreach (var owner in inventory.Objects.Where(item => item != null && (!foodPortions || item.GetPart<FoodPart>()?.Cooking == "Meal"))
                .OrderBy(item => item.BlueprintName != supply.Blueprint)
                .ThenBy(item => foodPortions && !string.IsNullOrEmpty(item.GetPart<FoodPart>()?.MealStat)))
            {
                if (!inventory.CanConsumeOne(owner) || !WorldResourceActions.Carried(listener, owner, single: false)
                    || accepts?.Invoke(owner) == false) continue;
                var stack = owner.GetPart<StackerPart>();
                if (foodPortions && stack != null && stack.StackCount > stack.MaxStack) continue;
                var alternate = !compatibleClay || owner.BlueprintName == supply.Blueprint
                    ? null : RepairMaterialPart.Read(factory, owner, supply.MaterialGrade);
                var food = foodPortions ? ProvisionFood(owner) : null;
                if (foodPortions ? food == null || inventory.EquippedItems.Values.Any(other => other?.ID == owner.ID)
                    : alternate == null && owner.BlueprintName != supply.Blueprint) continue;
                int count = stack?.StackCount ?? 1;
                int units = Math.Min(count, required);
                yield return new MaterialPayment(owner, count, units, alternate, food);
                required -= units;
                if (required == 0) yield break;
            }
        }

        private static int CountSupply(Entity listener, ConcernSupplyData supply) => string.IsNullOrEmpty(supply.MaterialGrade) && !supply.FoodPortions
            ? ConcernItems.CountCarried(listener, supply.Blueprint)
            : MaterialBill(listener, supply, int.MaxValue).Sum(part => part.Units);

        private sealed class MaterialPayment
        {
            internal readonly Entity Owner;
            internal readonly string Blueprint;
            internal readonly int Units;
            private readonly string id;
            private readonly int count;
            private readonly PhysicsPart physics;
            private readonly StackerPart stack;
            private readonly MaterialProcessItemState alternate;
            private readonly ConnectedClayProvenance.Snapshot provenance;
            private readonly FoodPart food;
            private readonly (string Healing, string Stat, int Bonus, int Duration) foodPayload;

            internal MaterialPayment(Entity owner, int count, int units, MaterialProcessItemState alternate, FoodPart food)
            {
                Owner = owner; id = owner.ID; Blueprint = owner.BlueprintName;
                physics = owner.GetPart<PhysicsPart>(); stack = owner.GetPart<StackerPart>();
                this.count = count; Units = units; this.alternate = alternate;
                this.food = food;
                foodPayload = food == null ? default : FoodPayload(food);
                provenance = new ConnectedClayProvenance.Snapshot(owner);
            }

            private static (string, string, int, int) FoodPayload(FoodPart part)
                => (part.Healing, part.MealStat, part.MealBonus, part.MealDuration);

            private bool IdentityCurrent => Owner.ID == id && Owner.BlueprintName == Blueprint
                && Owner.GetPart<PhysicsPart>() == physics && Owner.GetPart<StackerPart>() == stack;

            internal bool Current(Entity listener, InventoryPart inventory, bool paid)
            {
                int spent = paid ? Units : 0;
                int left = count - spent;
                if (!IdentityCurrent || provenance.Changed(Owner, spent) || alternate?.MatchesAfterPayment(spent) == false
                    || inventory.Objects.Any(other => other != Owner && other?.ID == id)) return false;
                if (food != null && (physics?.ParentEntity != Owner || ProvisionFood(Owner) != food || FoodPayload(food) != foodPayload
                    || stack != null && (stack.ParentEntity != Owner || left > stack.MaxStack || left == 0 && stack.StackCount != 1)
                    || inventory.EquippedItems.Values.Any(other => other?.ID == id))) return false;
                return left > 0
                    ? WorldResourceActions.Carried(listener, Owner, single: false) && (stack?.StackCount ?? 1) == left
                    : Owner.SpatialZone == null && physics.InInventory == null && physics.Equipped == null && !inventory.Objects.Contains(Owner);
            }

            internal bool CanRestore(Entity listener) => IdentityCurrent && Owner.SpatialZone == null
                && (food == null || physics?.ParentEntity == Owner && (stack == null || stack.ParentEntity == Owner))
                && physics.Equipped == null && (physics.InInventory == null || physics.InInventory == listener);
        }

        private sealed class MaterialSupplyQuote
        {
            internal readonly ConcernData Concern;
            internal readonly ConcernApproachData Approach;
            internal readonly Entity Speaker, Listener;
            internal readonly InventoryPart Inventory;
            internal readonly MaterialPayment[] Bill;
            internal readonly NarrativeStatePart Narrative;
            internal readonly string Fact, Text;
            internal readonly bool FoodPortions;
            private readonly ConcernSupplyData supply;
            private readonly int count;
            private readonly Zone zone;
            private readonly Cell speakerCell, listenerCell;
            private readonly string speakerId, listenerId;
            private readonly EntityFactory factory;

            internal MaterialSupplyQuote(ConcernData concern, ConcernApproachData approach, Entity speaker, Entity listener,
                MaterialPayment[] bill)
            {
                Concern = concern; Approach = approach; Speaker = speaker; Listener = listener; Bill = bill;
                Inventory = listener.GetPart<InventoryPart>(); Narrative = NarrativeStatePart.Current;
                Fact = ConcernRegistry.DoneFact(concern.Id, approach.Id); supply = approach.Supply; count = supply.Count;
                FoodPortions = UsesFoodPortions(supply);
                zone = speaker.SpatialZone; speakerCell = zone.GetEntityCell(speaker); listenerCell = zone.GetEntityCell(listener);
                speakerId = speaker.ID; listenerId = listener.ID; factory = ConversationActions.Factory;
                Text = string.Join(" + ", bill.GroupBy(payment => (payment.Blueprint, Name: FoodPortions
                        ? InventoryPart.GetUnitDisplayName(payment.Owner) : UnitName(listener, payment.Blueprint)))
                    .Select(group => group.Sum(payment => payment.Units) + " " + group.Key.Name));
            }

            internal bool Current(bool paid) => ConversationManager.Speaker == Speaker && ConversationManager.Listener == Listener
                && CanHandMaterialSupply(Concern, Approach, Speaker, Listener) && !FactionManager.IsHostile(Speaker, Listener)
                && ReferenceEquals(ConcernRegistry.Get(Concern.Id), Concern) && Concern.Approaches.Contains(Approach)
                && Approach.Supply == supply && UsesFoodPortions(supply) == FoodPortions && supply.Count == count
                && NarrativeStatePart.Current == Narrative && Narrative.GetFact(Fact) == (paid ? 1 : 0)
                && ReceivedSupply(Concern, paid ? Approach : null) == null
                && Speaker.SpatialZone == zone && zone.GetEntityCell(Speaker) == speakerCell && zone.GetEntityCell(Listener) == listenerCell
                && (WorldLocationContext.For(zone) is not { } world || world.ActiveZone == zone)
                && Speaker.ID == speakerId && Listener.ID == listenerId && Listener.GetPart<InventoryPart>() == Inventory
                && ConversationActions.Factory == factory && Bill.All(payment => payment.Current(Listener, Inventory, paid));
        }

        private static void AddMaterialSupplyChoice(NodeData node, ConcernData concern, ConcernApproachData approach,
            Entity speaker, Entity listener)
        {
            var supply = approach.Supply;
            if (!CanHandMaterialSupply(concern, approach, speaker, listener)) return;
            var bill = MaterialBill(listener, supply, supply.Count).ToArray();
            if (bill.Sum(payment => payment.Units) != supply.Count) return;
            var quote = new MaterialSupplyQuote(concern, approach, speaker, listener, bill);
            if (!quote.Current(false)) return;
            string token = Guid.NewGuid().ToString("N");
            MaterialSupplyQuotes.GetOrCreateValue(node).Add(token, quote);
            node.Choices.Add(new ChoiceData
            {
                Text = quote.FoodPortions ? $"[Hand over {quote.Text}.]" : $"[Give {quote.Text}.]",
                Target = "",
                Actions = new List<ConversationParam> { new ConversationParam { Key = MaterialSupplyAction, Value = token } }
            });
        }

        public static string HandMaterialSupply(Entity speaker, Entity listener, string token)
        {
            var node = ConversationManager.CurrentNode;
            if (token == null || node == null || !MaterialSupplyQuotes.TryGetValue(node, out var quotes)
                || !quotes.TryGetValue(token, out var quote) || quote.Speaker != speaker || quote.Listener != listener)
                return "material_supply_changed";
            quotes.Remove(token);
            if (!quote.Current(false))
            {
                if (ConversationManager.Speaker == speaker && ConversationManager.Listener == listener
                    && CanHandSupplyInPerson(quote.Concern, quote.Approach, speaker, listener))
                {
                    MessageLog.Add(quote.FoodPortions ? "Those food portions changed. Check what you can hand over."
                        : "Those clay measures changed. Check what you can hand over.");
                    ConversationManager.CurrentNode = StatusNode(quote.Concern, speaker, listener);
                }
                return "material_supply_changed";
            }

            var tx = new InventoryTransaction();
            try
            {
                if (!tx.TryClaimAction(listener) || !tx.TryClaim(listener, listener, MaterialSupplyAction)
                    || !tx.TryClaim(speaker, listener, MaterialSupplyAction)
                    || !ReserveMaterialBill(quote.Bill, listener, tx, MaterialSupplyAction)
                    || ConversationManager.CurrentNode != node || !quote.Current(false)) return "material_supply_changed";

                if (!StageMaterialBill(quote.Bill, listener, quote.Inventory, tx, MaterialSupplyAction)) return "material_supply_changed";
                tx.Do(() => quote.Narrative.SetFact(quote.Fact, 1), () => quote.Narrative.SetFact(quote.Fact, 0));
                tx.BeforeCommit(() => ConversationManager.CurrentNode == node && quote.Current(true));
                tx.Commit();
            }
            catch (InvalidOperationException) when (!tx.IsCommitted) { return "material_supply_changed"; }
            finally { tx.Rollback(); }

            MessageLog.Add("You hand over " + quote.Text + ".");
            Record("SupplyHanded", speaker, quote.Concern, quote.Approach.Id);
            ConversationManager.CurrentNode = StatusNode(quote.Concern, speaker, listener);
            return null;
        }

        private static bool Pay(MaterialPayment payment, InventoryPart inventory, InventoryTransaction tx)
        {
            for (int i = 0; i < payment.Units; i++)
                if (!inventory.TryConsumeMaterialProcessUnit(payment.Owner, tx)) return false;
            return true;
        }

        private static bool ReserveMaterialBill(MaterialPayment[] bill, Entity listener, InventoryTransaction tx, string action)
            => bill.All(payment => tx.TryClaim(payment.Owner, listener, action) && MaterialProcessService.ReserveInput(payment.Owner, tx));

        private static bool StageMaterialBill(MaterialPayment[] bill, Entity listener, InventoryPart inventory, InventoryTransaction tx, string action)
        {
            var receipt = InventoryTransferSnapshot.Capture(inventory);
            tx.Do(null, () => receipt.RestoreExcept(bill.Where(payment => CombatSystem.IsDeathHandled(listener)
                || !payment.CanRestore(listener)).Select(payment => payment.Owner).ToHashSet()));
            return receipt.Apply(() => bill.All(payment => Pay(payment, inventory, tx))) && receipt.ClaimChanges(tx, listener, action);
        }
    }
}
