using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>A reusable single-liquid vessel. Volume uses the same units as
    /// LiquidPoolPart; its identity and capacity persist through the normal save
    /// stream. Fresh water may also be drunk directly.</summary>
    public sealed class LiquidVesselPart : Part, IToolMenuState, IDescribeUse, IInventoryActionReceiptOwner
    {
        public override string Name => "LiquidVessel";
        internal const int DefaultCapacity = 12;
        public int Capacity = DefaultCapacity;
        public int Volume;
        public string LiquidId = "";
        public bool OwnsInventoryReceipt(string command) => ParentEntity?.GetPart<LiquidVesselPart>() == this
            && (StoredWaterTransfer.IsCommand(command) || command == WaterVesselService.DrinkFlaskCommand || AcidRinseActions.IsCommand(command) || HearthDousing.IsCommand(command)
                || CropWateringService.IsPackCommand(command) || CarriedFireFuel.IsCommand(command));

        internal static bool HasCarriedOil(Entity actor, Entity flask, bool allowEmpty = false)
            => PreparationActions.Carried(actor, flask) && WorldResourceActions.Carried(actor, flask)
                && HasOilContents(flask, allowEmpty);

        internal static bool HasOilContents(Entity flask, bool allowEmpty)
        {
            var liquid = flask?.GetPart<LiquidVesselPart>();
            return liquid != null && liquid.ParentEntity == flask && flask.Parts.Count(part => part is LiquidVesselPart) == 1
                && flask.Parts.Count(part => part is PhysicsPart) == 1 && flask.Parts.Count(part => part is StackerPart) <= 1
                && !flask.HasPart<WaterskinPart>() && liquid.Capacity > 0
                && liquid.Volume >= (allowEmpty ? 0 : 1) && liquid.Volume <= liquid.Capacity
                && liquid.LiquidId == (liquid.Volume == 0 ? "" : "oil")
                && LiquidRegistry.IsInitialized && LiquidRegistry.Get("oil") != null;
        }

        /// <summary>What a menu says to tell two flasks apart: "empty" or "11/12 water".</summary>
        public string ToolMenuState()
        {
            if (Capacity <= 0 || Volume < 0 || Volume > Capacity) return "contents unavailable";
            if (Volume == 0) return string.IsNullOrEmpty(LiquidId) ? "empty" : "contents unavailable";
            var liquid = LiquidRegistry.IsInitialized ? LiquidRegistry.Get(LiquidId) : null;
            return liquid == null || string.IsNullOrWhiteSpace(liquid.DisplayName) ? "contents unavailable"
                : Volume + "/" + Capacity + " " + liquid.DisplayName;
        }

        public int Order => 10;

        /// <summary>How to use a flask (the owner, 2026-11-21). The "right now" line is built from the rows the pack menu shows for it (fill, pour, douse, coat).</summary>
        public void DescribeUse(DescribeContext context, UseGuide guide)
        {
            guide.How.Add("Press C, then point toward a nearby pool and choose Fill. At a well, choose Draw water into flask.");
            if (LiquidId == "water" && Volume > 0 && Volume <= Capacity)
                guide.How.Add("Choose Drink water in your pack. If the flasks are stacked, choose Separate one first.");
            if (Volume > 0 && FireDouse.Douses(LiquidId))
                guide.How.Add("At your campfire, choose Put out to save the unused liquid.");
            guide.How.Add("Choose Pour, then aim at the ground under you or beside you. Pour one unit or switch to all.");
            if (HasOilContents(ParentEntity, allowEmpty: false))
                guide.How.Add("Use the flask to refuel an unlit torch in your pack. At a hearth, choose Feed coals.");
            if (LiquidId == "water" && Volume > 0 && Volume <= Capacity)
                guide.How.Add(AcidRinseActions.UseSummary);
            string contents = ToolMenuState();
            guide.Limits.Add(contents == "empty" ? $"Empty. Holds {Capacity} units of one liquid." : $"Contents {contents}.");
            guide.Notes.Add("Fill from the pack or from the source's menu. An empty flask takes one kind of liquid. A partly filled flask takes more of that same liquid.");
            guide.Notes.Add("An empty flask can bottle one dose of a liquid brew.");
            guide.Notes.Add("One drink uses one unit of fresh water and relieves one layer of parch.");
            guide.Notes.Add("Poured oil burns and makes the ground slick. Water conducts electricity and damps fire.");
            guide.Notes.Add(AcidRinseActions.UseText);
            guide.Notes.Add("Oil from the flask can refuel an unlit torch or feed hearth coals. You can use a lamp-oil measure for the torch too. Adding fuel leaves a cold hearth cold.");
            if (context.Viewer != null && !UseGuides.CarriedBy(context.Viewer, ParentEntity)) guide.WhyNot = UseGuides.PickUpFirst;
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (LiquidId == "oil" && CarriedFireFuel.Handle(this, e)) return false;
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                RainCollectorPart.AddPackActions(actor, ParentEntity, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone,
                    e.GetParameter<InventoryActionList>("Actions"));
                CropWateringService.AddPackActions(actor, ParentEntity, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone,
                    e.GetParameter<InventoryActionList>("Actions"));
                WaterVesselService.AddFlaskDrink(actor, ParentEntity, e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone,
                    e.GetParameter<InventoryActionList>("Actions"));
                VesselTorchRefueling.AddActions(actor, ParentEntity, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                StoredWaterTransfer.Offer(this, actor, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                WaterTransferActions.AddActions(actor, ParentEntity, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                LiquidTransferActions.AddActions(actor, ParentEntity, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                DouseWorldActions.AddActions(actor, ParentEntity, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                ProofingCoatActions.AddActions(actor, ParentEntity, actor?.SpatialZone, e.GetParameter<InventoryActionList>("Actions"));
                LiquidVesselService.AddActions(actor, ParentEntity, actor?.SpatialZone,
                    e.GetParameter<InventoryActionList>("Actions"), e.GetParameter<Cell>("WorldToolCell"));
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
            if (command == WaterVesselService.DrinkFlaskCommand)
            {
                if (!WaterVesselService.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    command, e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }
            if (VesselTorchRefueling.IsCommand(command))
            {
                if (!VesselTorchRefueling.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    command, e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }
            if (LiquidTransferActions.IsCommand(command))
            {
                if (!LiquidTransferActions.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"),
                    command, e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }
            if (WaterTransferActions.IsCommand(command) || DouseWorldActions.IsCommand(command))
            {
                var actor = e.GetParameter<Entity>("Actor"); var zone = e.GetParameter<Zone>("Zone"); var tx = e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction");
                bool success = WaterTransferActions.IsCommand(command) ? WaterTransferActions.TryAct(actor, ParentEntity, zone, command, tx)
                    : DouseWorldActions.TryAct(actor, ParentEntity, zone, command, tx);
                if (!success) return true; e.Handled = true; return false;
            }
            if (ProofingCoatActions.IsCommand(command))
            {
                if (!ProofingCoatActions.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity, e.GetParameter<Zone>("Zone"), command,
                    e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"))) return true;
                e.Handled = true; return false;
            }
            if (!LiquidVesselService.IsLiquidCommand(command)) return true;
            if (!LiquidVesselService.TryAct(e.GetParameter<Entity>("Actor"), ParentEntity,
                e.GetParameter<Zone>("Zone"), command,
                e.GetParameter<CavesOfOoo.Core.Inventory.InventoryTransaction>("InventoryTransaction"),
                e.GetParameter<Cell>("WorldToolCell"))) return true;
            e.Handled = true;
            return false;
        }
    }
}
