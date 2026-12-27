using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>A reusable, water-only vessel. Units are individual drinks.
    /// Public fields persist through the existing part save stream.</summary>
    public sealed class WaterskinPart : Part, IToolMenuState, IDescribeUse, IDescribeUseRows, IInventoryActionReceiptOwner
    {
        public override string Name => "Waterskin";
        public int Capacity = 3;
        public int Charges;
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<WaterskinPart>() == this && (StoredWaterTransfer.IsCommand(command) || AcidRinseActions.IsCommand(command) || HearthDousing.IsCommand(command)
                || CropWateringService.IsPackCommand(command) || LiquidVesselService.OwnsCoolingReceipt(ParentEntity, command));

        /// <summary>What a menu says to tell two skins apart: "2/3".</summary>
        public string ToolMenuState() => Capacity <= 0 || Charges < 0 || Charges > Capacity ? "water state unavailable" : Charges + "/" + Capacity;

        public int Order => 10;

        /// <summary>The pack menu always lists drink and fill; describing states whether each would work (a skin that is empty cannot be drunk from, a full one or one with no fresh water beside you cannot be filled).</summary>
        public void AddUseRows(Entity actor, Zone zone, InventoryActionList rows)
        {
            if (rows == null || actor == null || actor.GetPart<InventoryPart>()?.Objects.Contains(ParentEntity) != true) return;
            zone = zone ?? actor.SpatialZone;
            WaterTransferActions.AddActions(actor, ParentEntity, zone, rows); DouseWorldActions.AddActions(actor, ParentEntity, zone, rows);
            CropWateringService.AddPackActions(actor, ParentEntity, zone, rows);
            bool fromBox = StoredWaterTransfer.Offer(this, actor, zone, rows);
            bool canCatchRain = RainCollectorPart.AddPackActions(actor, ParentEntity, zone, rows);
            string name = WaterVesselService.CarrierName(ParentEntity);
            string drink = "drink water (" + Charges + "/" + Capacity + ")";
            if (Charges > 0) rows.AddAction("DrinkWater", drink, "DrinkWaterskin", 'd', 20); else rows.AddDisabled("DrinkWater", drink, "empty", $"The {name} is empty.", 'd', 20);
            if (Charges >= Capacity) rows.AddDisabled("FillWater", "fill from nearby fresh water", "full", $"The {name} is full.", 'f', 19);
            else if (WaterVesselService.FreshSourceBeside(actor, zone) != null)
                rows.AddAction("FillWater", "fill from nearby fresh water", "FillWaterskin", 'f', 19);
            else if (!fromBox) rows.AddDisabled("FillWater", "fill from nearby fresh water", "no-water",
                canCatchRain ? "Choose Catch to collect rain from the nearby frame." : "There is no fresh water beside you.", 'f', 19);
        }

        /// <summary>How to use it (the owner, 2026-11-21): drink, fill, douse. The "right now" line is built from the rows the pack menu shows for it.</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Choose Drink water from your pack to relieve parch.");
            guide.How.Add($"Press C toward fresh water to fill the {InventoryPart.GetUnitDisplayName(ParentEntity)}.");
            if (Charges > 0 && Charges <= Capacity)
                guide.How.Add("Pour onto a nearby tile from your pack or with C.");
            guide.How.Add("Choose Douse on a burning object. At your campfire, choose Put out or Cool.");
            if (Charges > 0 && Charges <= Capacity) guide.How.Add(AcidRinseActions.UseSummary);
            guide.Limits.Add(Capacity > 0 && Charges >= 0 && Charges <= Capacity ? $"Water {ToolMenuState()} drinks." : "Water level unavailable.");
            guide.Notes.Add("A well, cistern or fresh pool can refill it. One drink relieves one layer of parch. Dousing a burning object takes one water. A campfire shows how much it needs.");
            guide.Notes.Add(AcidRinseActions.UseText);
            if (context.Viewer != null && !UseGuides.CarriedBy(context.Viewer, ParentEntity)) guide.WhyNot = UseGuides.PickUpFirst;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == WorldInteractionSystem.WorldCellActionsEvent)
            {
                WaterVesselService.AddCellActions(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"), e.GetParameter<Cell>("Cell"), e.GetParameter<InventoryActionList>("Actions"));
                return true;
            }
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                if (actor?.GetPart<InventoryPart>()?.Objects.Contains(ParentEntity) != true) return true;
                var zone = e.GetParameter<Zone>("Zone") ?? actor.SpatialZone;
                var rows = e.GetParameter<InventoryActionList>("Actions");
                AddUseRows(actor, zone, rows);
                LiquidVesselService.AddPourActions(actor, ParentEntity, zone, rows, e.GetParameter<Cell>("WorldToolCell"));
                return true;
            }
            if (e.ID != "InventoryAction") return true;
            string command = e.GetStringParameter("Command");
            if (StoredWaterTransfer.IsCommand(command))
                return StoredWaterTransfer.Handle(this, e);
            if (RainCollectorPart.IsCommand(command))
            {
                if (!RainCollectorPart.TryFromPack(e, ParentEntity)) return true;
                e.Handled = true; return false;
            }
            if (CropWateringService.IsPackCommand(command))
            {
                if (!CropWateringService.TryFromPack(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    command, e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }
            if (WaterTransferActions.IsCommand(command) || DouseWorldActions.IsCommand(command))
            {
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone"); var tx = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                bool success = WaterTransferActions.IsCommand(command) ? WaterTransferActions.TryAct(actor, ParentEntity, zone, command, tx)
                    : DouseWorldActions.TryAct(actor, ParentEntity, zone, command, tx);
                if (!success) return true; e.Handled = true; return false;
            }
            if (LiquidVesselService.IsPour(command))
            {
                if (!LiquidVesselService.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    command, e.GetParameter<InventoryTransaction>("InventoryTransaction"), e.GetParameter<Cell>("WorldToolCell")))
                    return true;
                e.Handled = true;
                return false;
            }
            if (!WaterVesselService.IsWaterCommand(command)) return true;
            if (!WaterVesselService.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity,
                e.GetParameter<Zone>("Zone"), command, e.GetParameter<InventoryTransaction>("InventoryTransaction"))) return true;
            e.Handled = true;
            return false;
        }
    }
}
