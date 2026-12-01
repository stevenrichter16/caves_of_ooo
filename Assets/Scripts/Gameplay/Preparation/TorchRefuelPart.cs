using System;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    public sealed class TorchRefuelPart : Part, IInventoryActionReceiptOwner
    {
        private const string Prefix = "RefuelTorch|";
        public override string Name => "TorchRefuel";
        internal const int FuelPerMeasure = 25;

        public bool OwnsInventoryReceipt(string command) => command?.StartsWith(Prefix, StringComparison.Ordinal) == true;

        public override bool HandleEvent(GameEvent e)
        {
            var actor = e.GetParameter<Entity>("Actor");
            var zone = PreparationActions.ZoneFor(e, actor);
            if (e.ID == "GetInventoryActions")
            {
                AddOffers(actor, zone, e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }
            string command = e.GetStringParameter("Command");
            if (e.ID != "InventoryAction" || !OwnsInventoryReceipt(command) || e.GetParameter<bool>("PreparationAttempted")) return true;
            e.SetParameter("PreparationAttempted", true);
            if (!Refill(actor, zone, command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
            e.Handled = true;
            return false;
        }

        private static bool ActorReady(Entity actor, Zone zone) => PreparationActions.CurrentActor(actor, zone)
            && actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() != true;

        private bool SourcePayload(Entity oil) => oil != null && ParentEntity == oil && oil.GetPart<TorchRefuelPart>() == this
            && oil.Parts.Count(part => part is TorchRefuelPart) == 1 && !oil.HasPart<LiquidVesselPart>();

        private bool CarriedOil(Entity actor, Entity oil) => SourcePayload(oil) && PreparationActions.Carried(actor, oil)
            && oil.Parts.Count(part => part is PhysicsPart) == 1 && oil.Parts.Count(part => part is StackerPart) <= 1
            && !LocalPorterReservationPart.Blocks(oil);

        private static bool CarriedLight(Entity actor, Entity torch, bool allowFull = false)
            => VesselTorchRefueling.Torch(actor, torch, allowFull) && !LocalPorterReservationPart.Blocks(torch);

        private static int Count(Entity oil) => oil.GetPart<StackerPart>()?.StackCount ?? 1;

        private static string Quote(Entity oil, Entity torch, FuelPart fuel)
            => Prefix + PreparationActions.Escaped(torch) + "|" + PreparationActions.Escaped(oil) + "|" + Count(oil)
                + "|" + VesselTorchRefueling.Number(fuel.FuelMass) + "|" + VesselTorchRefueling.Number(fuel.MaxFuel);

        private void AddOffers(Entity actor, Zone zone, InventoryActionList actions)
        {
            var oil = ParentEntity;
            if (actions == null || !ActorReady(actor, zone) || !CarriedOil(actor, oil) || MaterialProcessService.IsProtected(oil)) return;
            foreach (var torch in actor.GetPart<InventoryPart>().Objects)
            {
                if (torch == oil || !CarriedLight(actor, torch)) continue;
                var fuel = torch.GetPart<FuelPart>();
                float result = VesselTorchRefueling.Refueled(fuel);
                if (result <= fuel.FuelMass) continue;
                string range = VesselTorchRefueling.FuelRange(fuel.FuelMass, result, fuel.MaxFuel);
                actions.AddActionWithHint("RefuelTorch" + torch.ID, $"refill {VesselTorchRefueling.ItemName(torch)} (1 lamp oil, {range})",
                    Quote(oil, torch, fuel), "Spends one lamp-oil measure. The light stays unlit. Fuel above its capacity is lost.",
                    '\0', 30, false, ActionTime.OneAction);
            }
        }

        private bool Refill(Entity actor, Zone zone, string command, InventoryTransaction tx)
        {
            var oil = ParentEntity;
            var fields = command.Split('|');
            if (fields.Length != 2 && fields.Length != 6) return false;
            var torch = WorldResourceActions.ExactCarried(actor, fields[1]);
            if (tx == null || torch == oil || !ActorReady(actor, zone) || !CarriedOil(actor, oil) || !CarriedLight(actor, torch))
                return PreparationActions.Reject(actor, oil, command, "unlit_light_required");
            var fuel = torch.GetPart<FuelPart>();
            float before = fuel.FuelMass, maximum = fuel.MaxFuel, result = VesselTorchRefueling.Refueled(fuel);
            if (result <= before || fields.Length == 6 && Quote(oil, torch, fuel) != command)
                return PreparationActions.Reject(actor, oil, command, "refill_quote_changed");
            if (!PreparationActions.Begin(actor, oil, zone, tx, command) || !tx.TryClaim(torch, actor, command)
                || !MaterialProcessService.ReserveInput(oil, tx)) return false;

            var pack = actor.GetPart<InventoryPart>();
            var cell = zone.GetEntityCell(actor);
            var stack = oil.GetPart<StackerPart>();
            var sourcePhysics = oil.GetPart<PhysicsPart>();
            var light = torch.GetPart<LightSourcePart>();
            var heat = torch.GetPart<ThermalPart>();
            var flame = torch.GetPart<TorchLightPart>();
            var torchPhysics = torch.GetPart<PhysicsPart>();
            string oilID = oil.ID, torchID = torch.ID, blueprint = oil.BlueprintName;
            int quantity = Count(oil);
            bool SourceUnchanged() => SourcePayload(oil) && oil.ID == oilID && oil.BlueprintName == blueprint
                && oil.GetPart<StackerPart>() == stack && oil.GetPart<PhysicsPart>() == sourcePhysics;
            bool Paid() => SourceUnchanged() && !LocalPorterReservationPart.Blocks(oil)
                && (quantity > 1 ? CarriedOil(actor, oil) && Count(oil) == quantity - 1
                    : oil.SpatialZone == null && sourcePhysics.InInventory == null && sourcePhysics.Equipped == null
                        && !pack.Objects.Any(item => item?.ID == oilID));

            bool retracted = true;
            if (!MaterialProcessPayment.Spend(actor, oil, actor, zone, tx, SourceUnchanged, refundAllowed: () => retracted)) return false;
            tx.Do(() => fuel.FuelMass = result,
                () => retracted = VesselTorchRefueling.TryRetractFuel(actor, torch, torchID, fuel, before, result));
            tx.BeforeCommit(() => ActorReady(actor, zone) && zone.GetEntityCell(actor) == cell && actor.GetPart<InventoryPart>() == pack
                && Paid() && torch.ID == torchID && CarriedLight(actor, torch, allowFull: true)
                && torch.GetPart<PhysicsPart>() == torchPhysics && torch.GetPart<FuelPart>() == fuel
                && torch.GetPart<LightSourcePart>() == light && torch.GetPart<ThermalPart>() == heat && torch.GetPart<TorchLightPart>() == flame
                && fuel.FuelMass == result && fuel.MaxFuel == maximum);
            PreparationActions.Complete(tx, actor, torch, command,
                $"You refill the {InventoryPart.GetUnitDisplayName(torch)}. {VesselTorchRefueling.FuelRange(before, result, maximum)}.");
            return true;
        }
    }
}
