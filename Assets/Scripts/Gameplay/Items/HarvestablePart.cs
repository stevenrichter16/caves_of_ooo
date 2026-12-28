using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using Random = System.Random;

namespace CavesOfOoo.Core
{
    /// <summary>A finite corpse/mineral harvest. The actor must carry the source
    /// or stand within one cell of its physical footprint. Products and source
    /// consumption join the calling inventory transaction; overflow stays on
    /// the source cell. A failed roll still spends a valid source exactly once.</summary>
    public class HarvestablePart : Part, IDescribeQuickWorldState
    {
        public override string Name => "Harvestable";
        public static EntityFactory Factory;
        public string YieldBlueprint = "";
        /// <summary>Saved world/inventory menu label; the action still uses the
        /// existing Harvest command and defaults to the ordinary harvest verb.</summary>
        public string ActionText = "harvest";
        public int YieldMin = 1;
        public int YieldMax = 1;
        public int YieldChance = 100;
        /// <summary>Saved by normal Part serialization; retained references and
        /// restored spent sources cannot be harvested again.</summary>
        public bool Harvested;
        public const int MaximumYieldCount = 64;

        // The authored yield is saved with the source, including in older games.
        /// <summary>The one blueprint that is money, and what one of it is worth in every acquisition path.</summary>
        public const string CoinBlueprint = "GoldCoin";
        public const int DramsPerCoin = 5;
        private bool NeedsHatchet => YieldBlueprint == "SalvagedTimber";
        internal bool IsTimberChop => GetType() == typeof(HarvestablePart) && !Harvested && NeedsHatchet;
        private const string HatchetRequired = "Salvaging timber requires a sound hatchet or assembled cinderhook axe in your pack or hand.";
        private static string HatchetHint(Entity actor, Zone zone, Entity selected = null)
        {
            bool CanSplit(Entity tool) => MaterialCuttingWorkReceipt.CanSeparateWoodTool(actor, tool, zone);
            bool split = selected != null ? CanSplit(selected) : actor?.GetPart<InventoryPart>()?.Objects.Any(CanSplit) == true;
            return split ? MaterialCuttingWorkReceipt.SeparateWoodTool : HatchetRequired;
        }
        private const string ChopSalvageSeen = "ChopSalvageDefinitionSeen";
        private static bool IsLooseTimber(Entity owner) => owner?.BlueprintName is "FallenBeam" or "OverturnedCart";
        private static bool HasChopDefinition(Entity owner) => IsLooseTimber(owner)
            || owner?.BlueprintName is "Tree" or "DeadTree" or "HollowLog";
        internal string TimberWarning
        {
            get
            {
                if (ParentEntity?.BlueprintName == "FallenBeam")
                    return "Cutting uses up the whole beam. Haul it to keep it intact.";
                if (ParentEntity?.BlueprintName == "OverturnedCart")
                    return ParentEntity.GetPart<CartHarnessPart>()?.HasLooseStrap(ParentEntity.SpatialZone) == true
                        ? "Dismantling uses up the whole cart. Cut off the leather strap first to keep it."
                        : "Dismantling uses up the whole cart.";
                return ParentEntity?.HasPart<ContainerPart>() == true ? TimberSpillWarning : null;
            }
        }

        // Only the loose roof beam and wreck are stock. Working posts, freight,
        // storage and installations keep their own uses. Check temporary claims at use.
        private static bool LooseTimberShape(Entity owner) => owner?.BlueprintName switch
        {
            "FallenBeam" => owner.GetPart<HandlingPart>() is { Carryable: false, Throwable: false, BulkClass: "Massive" } handling
                && handling.ParentEntity == owner && owner.Parts.Count(p => p is HandlingPart) == 1,
            "OverturnedCart" => !owner.HasPart<HandlingPart>()
                && owner.GetPart<MaterialPart>() is { MaterialID: "Wood" } wood && wood.ParentEntity == owner
                && owner.Parts.Count(p => p is MaterialPart) == 1
                && owner.GetPart<DestructiblePart>() is { Gone: false, HP: > 0, Indestructible: false } wreck
                && wreck.ParentEntity == owner && owner.Parts.Count(p => p is DestructiblePart) == 1,
            _ => false
        };

        private static bool LooseTimberSource(Entity owner) => LooseTimberShape(owner)
            && owner.GetPart<PhysicsPart>() is { Solid: true, Takeable: false, InInventory: null, Equipped: null } body
            && body.ParentEntity == owner && owner.Parts.Count(p => p is PhysicsPart) == 1
            && !owner.HasTag("Creature") && !owner.HasTag("Wall") && !owner.HasTag("Terrain") && !owner.HasTag("Structural")
            && !owner.HasPart<ContainerPart>() && !owner.HasPart<ContainerLoadPart>() && !owner.HasPart<InventoryPart>()
            && !owner.HasPart<StackerPart>() && !owner.HasPart<GuestLockerPart>() && !owner.HasPart<SpatialFootprintPart>()
            && !owner.HasPart<MultiCellPilotPropPart>() && !owner.HasPart<PackableFixturePart>()
            && !owner.HasPart<InstallationMarkerPart>() && !owner.HasPart<RentalPart>();

        // Generation and cutting must agree about the physical source and its yield.
        // Temporary claims, reach and carried tools are checked at the time of use.
        internal static bool HasStandardLooseTimberYield(Entity owner) => LooseTimberSource(owner)
            && owner.GetPart<HarvestablePart>() is HarvestablePart stock
            && stock.ParentEntity == owner && stock.GetType() == typeof(HarvestablePart)
            && stock.NeedsHatchet && stock.YieldMin == 2 && stock.YieldMax == 2 && stock.YieldChance == 100
            && owner.Parts.Count(p => p is HarvestablePart) == 1;

        private bool ReachableTimber(Entity actor, Zone zone)
        {
            var cell = zone?.GetEntityCell(ParentEntity);
            return actor?.GetPart<InventoryPart>() != null && CellStatusReadout.IsDisclosedCell(zone, cell)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)
                && WorldResourceActions.Nearby(actor, ParentEntity, zone);
        }


        internal const string Kindling = "BrushKindling";
        private const string BrushSeen = "BrushGatheringSeen";
        private const string BrushHint = "Gather this patch for one handful of kindling. It adds 5 fuel. Light the fire separately.";
        private bool IsBrush => ParentEntity?.BlueprintName == "DryBrush" || YieldBlueprint == Kindling;

        private static bool BrushSource(Entity owner) => owner?.BlueprintName == "DryBrush"
            && owner.HasTag("Vegetation") && owner.HasTag("Terrain") && !owner.HasTag("Creature")
            && !owner.HasPart<ContainerPart>() && !owner.HasPart<SpatialFootprintPart>()
            && owner.GetPart<PhysicsPart>() is { Takeable: false, Solid: false, InInventory: null, Equipped: null }
            && owner.GetPart<MaterialPart>()?.MaterialID == "DryPlant"
            && owner.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 }
            && owner.GetPart<ThermalPart>() != null;

        // Older saves serialize existing Parts rather than respawning the blueprint.
        // Only intact patches pre-dating this action need an upgrade.
        internal static void RestoreBrushGathering(Entity owner, EntityFactory factory)
        {
            if (!BrushSource(owner) || owner.IntProperties.ContainsKey(BrushSeen) || owner.HasPart<HarvestablePart>()
                || !CanCreateYield(factory, Kindling) || !factory.Blueprints.TryGetValue(owner.BlueprintName, out var blueprint)
                || !blueprint.Parts.TryGetValue("Harvestable", out var fields)
                || !fields.TryGetValue(nameof(YieldBlueprint), out var product) || product != Kindling
                || !fields.TryGetValue(nameof(YieldMin), out var min) || min != "1"
                || !fields.TryGetValue(nameof(YieldMax), out var max) || max != "1"
                || !fields.TryGetValue(nameof(YieldChance), out var chance) || chance != "100"
                || !fields.TryGetValue(nameof(ActionText), out var action) || string.IsNullOrWhiteSpace(action)) return;
            owner.AddPart(new HarvestablePart { YieldBlueprint = product, ActionText = action });
        }

        private bool PlainBrush(Entity owner) => BrushSource(owner) && ParentEntity == owner
            && GetType() == typeof(HarvestablePart) && owner.Parts.Count(p => p is HarvestablePart) == 1
            && owner.GetPart<HarvestablePart>() == this && YieldBlueprint == Kindling
            && YieldMin == 1 && YieldMax == 1 && YieldChance == 100
            && !SecondExplorationActions.Special(owner) && !LocalPorterReservationPart.Blocks(owner);

        private bool ReachableBrush(Entity actor, Zone zone, Cell cell)
            => actor?.GetPart<InventoryPart>() != null && PlainBrush(ParentEntity)
                && CellStatusReadout.IsDisclosedCell(zone, cell)
                && WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)
                && WorldResourceActions.Nearby(actor, ParentEntity, zone);

        private string BrushBlocker(Zone zone, Cell cell)
        {
            var source = ParentEntity;
            var heat = source.GetPart<ThermalPart>();
            var state = zone.TileState.Get(cell.X, cell.Y);
            if (source.HasEffect<BurningEffect>() || source.HasEffect<SmolderingEffect>() || heat.IsAflame)
                return "The brush is burning.";
            if (source.HasEffect<FrozenEffect>() || heat.Temperature <= heat.FreezeTemperature || state?.Cold > 0)
                return "Let the brush thaw first.";
            if (source.HasEffect<WetEffect>()) return "Let the brush dry first.";
            if (source.HasEffect<LiquidCoveredEffect>() || state?.Coatings.Count > 0 || state?.Residues.Count > 0)
                return "Gather clean, dry brush for kindling.";
            if (!WorldResourceActions.Finite(heat.Temperature) || state?.Heat > 0 || state?.Charge > 0)
                return "Wait for the ground to settle before gathering.";
            return null;
        }

        private Func<bool> CaptureLooseSource(Entity actor, Zone zone, Cell cell, bool looseTimber)
        {
            var source = ParentEntity;
            var id = source.ID;
            var kind = source.BlueprintName;
            var origin = zone.GetEntityCell(actor);
            var pack = actor.GetPart<InventoryPart>();
            var physics = source.GetPart<PhysicsPart>();
            var handling = looseTimber ? source.GetPart<HandlingPart>() : null;
            // Harvest has already removed the source when the transaction commits.
            return () => Harvested && source.ID == id && source.BlueprintName == kind && source.SpatialZone == null
                && source.GetPart<PhysicsPart>() == physics && physics.ParentEntity == source
                && zone.GetEntityCell(actor) == origin && actor.GetPart<InventoryPart>() == pack
                && WorldResourceActions.ActorCurrent(actor, zone) && CellStatusReadout.IsDisclosedCell(zone, cell)
                && (looseTimber ? IsLooseTimber(ParentEntity) && source.GetPart<HandlingPart>() == handling && TimberBlocker() == null
                         : PlainBrush(source) && BrushBlocker(zone, cell) == null);
        }

        public override void Initialize()
        {
            if (ParentEntity?.BlueprintName == "DryBrush") ParentEntity.IntProperties[BrushSeen] = 1;
            if (HasChopDefinition(ParentEntity)) ParentEntity.IntProperties[ChopSalvageSeen] = 1;
        }

        internal static void RestoreChopSalvage(Entity owner, EntityFactory factory)
        {
            if (!HasChopDefinition(owner) || owner.IntProperties.ContainsKey(ChopSalvageSeen)
                || owner.HasPart<HarvestablePart>()
                || owner.GetPart<PhysicsPart>() is not { Solid: true, Takeable: false, InInventory: null, Equipped: null }
                || (IsLooseTimber(owner) ? !LooseTimberSource(owner) : !IntactWoodSource(owner))
                || factory?.Blueprints.TryGetValue(owner.BlueprintName, out var blueprint) != true
                || !blueprint.Parts.TryGetValue("Harvestable", out var fields)
                || !fields.TryGetValue(nameof(YieldBlueprint), out string product) || product != "SalvagedTimber"
                || !fields.TryGetValue(nameof(YieldMin), out string minimum) || !int.TryParse(minimum, out int count)
                || (IsLooseTimber(owner) && (count != 2 || !CanCreateYield(factory, product)))
                || count < 1 || count > MaximumYieldCount || !fields.TryGetValue(nameof(YieldMax), out string maximum) || maximum != minimum
                || !fields.TryGetValue(nameof(YieldChance), out string chance) || chance != "100"
                || !fields.TryGetValue(nameof(ActionText), out string action) || string.IsNullOrWhiteSpace(action)) return;

            owner.AddPart(new HarvestablePart { YieldBlueprint = product, YieldMin = count, YieldMax = count, ActionText = action });
        }

        private static bool IntactWoodSource(Entity owner) => owner.GetPart<MaterialPart>()?.MaterialID == "Wood"
            && (owner.BlueprintName != "DeadTree" || owner.HasTag("Terrain"))
            && (owner.BlueprintName == "HollowLog" ? owner.HasPart<ContainerPart>()
                : owner.HasTag("Vegetation") && owner.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false, HP: > 0 });

        private string TimberBlocker()
        {
            if (IsLooseTimber(ParentEntity))
            {
                var source = ParentEntity;
                string noun = source.BlueprintName == "FallenBeam" ? "beam" : "cart";
                if (source.GetPart<HarvestablePart>() != this || !HasStandardLooseTimberYield(source))
                    return $"This {noun} cannot be cut up.";
                if (LocalPorterReservationPart.Blocks(source)) return $"This {noun} is reserved for a delivery.";
                if (SecondExplorationActions.Special(source)) return $"This {noun} is set aside and cannot be cut up.";
                if (source.HasPart<DraggedPart>() || source.HasPart<DragPart>()) return $"Let go of the {noun} before cutting it.";
                if (source.HasPart<SledLoadPart>()) return $"Recover the cargo sled before cutting the {noun}.";
            }
            if (!NeedsHatchet) return null;
            if (ParentEntity?.GetPart<DestructiblePart>() is { } structure && (structure.Gone || structure.HP <= 0 || structure.Indestructible))
                return "This source cannot be cut for timber.";
            if (ParentEntity?.HasEffect<BurningEffect>() == true || ParentEntity?.GetPart<ThermalPart>()?.IsAflame == true)
                return "The wood is burning.";
            return null;
        }
        ReaderScope IDescribeState.Scope => ReaderScope.Both;
        int IDescribeState.Order => 38;
        string IDescribeState.DescribeState(DescribeContext context)
        {
            if (Harvested) return null;
            if (IsLooseTimber(ParentEntity)) return TimberBlocker() ?? "A sound cinderhook axe or hatchet yields 2 salvaged timber. " + TimberWarning;
            if (NeedsHatchet) return ParentEntity?.HasPart<ContainerPart>() == true
                ? HatchetRequired + " " + TimberSpillWarning : HatchetRequired;
            if (context == null || context.Owner != ParentEntity) return null;
            if (IsBrush) return ReachableBrush(context.Viewer, context.Zone, context.Cell)
                ? BrushBlocker(context.Zone, context.Cell) ?? BrushHint : null;
            if (ParentEntity?.HasTag("MineralVein") == true)
                return GroveLaw.DigWarning(context.Viewer, context.Zone, ParentEntity, context.Cell);
            string hint = RemainsHint(context.Viewer, context.Zone, context.Cell)
                ?? ForageHint(context.Viewer, context.Zone, context.Cell);
            return hint != null && context.Full && YieldChance > 0
                ? hint + " Anything too heavy to carry falls to the ground." : hint;
        }

        /// <summary>Tag on a creature, copied to a property of its remains: "Blueprint*count", taken with the ordinary yield.</summary>
        internal const string AlsoYields = "AlsoYields";
        const int MostAlso = 8;

        private (string Blueprint, int Count) Also
        {
            get
            {
                if (ParentEntity?.HasTag("Corpse") != true || !ParentEntity.Properties.TryGetValue(AlsoYields, out string terms)) return default;
                string[] pair = (terms ?? "").Split('*');
                return pair.Length == 2 && int.TryParse(pair[1], System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out int count) && count >= 1 && count <= MostAlso
                    && pair[0] != YieldBlueprint && pair[0] != CoinBlueprint && YieldBlueprint != CoinBlueprint && CanCreateYield(Factory, pair[0])
                    ? (pair[0], count) : default;
            }
        }

        // Public harvest information comes from the authored source, including
        // for old saves. A changed or hidden product is never a discovery hint.
        // Only warn about a visible alternative. A hidden search, depleted
        // source or unknown product must not become discoverable through Break.
        internal (string Hint, string Result) BreakFeedback(Entity viewer)
        {
            var zone = viewer?.SpatialZone;
            var cell = zone?.GetEntityCell(ParentEntity);
            if (Harvested || YieldChance <= 0 || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, cell)) return default;
            if (IsTimberChop && TimberBlocker() == null)
                return ("Strike once per turn. Breaking it gives no timber.",
                    ParentEntity.BlueprintName == "OverturnedCart"
                        ? "No usable timber. Dismantle carts with a hatchet to save the boards."
                        : "No usable timber. Chop trees with a hatchet to save the wood.");
            if (IsBrush ? ReachableBrush(viewer, zone, cell) : VisibleForageNoun(viewer, zone, cell) != null)
                return ("Strike once per turn. Breaking it ruins the harvest.",
                    IsBrush ? "The brush scatters. Gather dry brush for kindling."
                        : "The blow crushes the crop. Use Harvest on an intact plant.");
            return default;
        }

        private string ForageHint(Entity viewer, Zone zone, Cell cell)
            => VisibleForageNoun(viewer, zone, cell) is string noun
                ? YieldHint($"Harvesting removes the {noun}") : null;

        private string VisibleForageNoun(Entity viewer, Zone zone, Cell cell)
        {
            var owner = ParentEntity;
            if (string.IsNullOrEmpty(owner?.BlueprintName) || viewer == null || viewer.SpatialZone != zone
                || GetType() != typeof(HarvestablePart) || Harvested || RetainsFixedSource || NeedsHatchet
                || owner.HasTag("Creature") || owner.HasTag("Corpse") || owner.HasTag("MineralVein")
                || owner.HasPart<ContainerPart>() || owner.GetPart<HarvestablePart>() != this
                || Factory?.Blueprints.TryGetValue(owner.BlueprintName, out var source) != true
                || !source.Tags.TryGetValue("VisibleForage", out var noun) || string.IsNullOrWhiteSpace(noun)
                || !source.Parts.TryGetValue("Harvestable", out var fields)
                || !fields.TryGetValue(nameof(YieldBlueprint), out var product) || product != YieldBlueprint
                || product == CoinBlueprint || YieldMin < 1 || YieldMax < YieldMin || YieldMax > MaximumYieldCount
                || YieldChance is < 0 or > 100 || owner.Parts.Count(p => p is HarvestablePart) != 1
                || !CellStatusReadout.IsDisclosedCell(zone, cell)
                || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell)
                || !CanCreateYield(Factory, product)) return null;

            return noun;
        }

        // Read the terms saved on these remains. Never recreate the creature,
        // inspect its other drops, or roll an outcome while building a menu.
        private string RemainsHint(Entity viewer, Zone zone, Cell cell)
        {
            var owner = ParentEntity;
            if (owner?.HasTag("Corpse") != true || owner.HasTag("Creature") || viewer == null
                || GetType() != typeof(HarvestablePart) || Harvested || owner.GetPart<HarvestablePart>() != this
                || owner.Parts.Count(p => p is HarvestablePart) != 1 || owner.HasPart<ContainerPart>()
                || YieldBlueprint == CoinBlueprint || YieldMin < 1 || YieldMax < YieldMin
                || YieldMax > MaximumYieldCount || YieldChance is < 0 or > 100) return null;
            if (!WorldResourceActions.Carried(viewer, owner)
                && (viewer.SpatialZone != zone || !CellStatusReadout.IsDisclosedCell(zone, cell)
                    || !WorldResourceActions.DisclosedGroundOccupant(owner, zone, cell))) return null;
            if (!CanCreateYield(Factory, YieldBlueprint)) return null;
            return YieldHint(YieldChance == 0 ? "Harvesting still uses up the remains" : "Uses up the remains");
        }

        private string YieldHint(string cost)
        {
            string name = Factory.GetBlueprintDisplayName(YieldBlueprint);
            if (string.IsNullOrWhiteSpace(name)) return null;
            var also = Also;
            string sure = also.Count > 0 ? $"{Factory.GetBlueprintDisplayName(also.Blueprint)} ×{also.Count}" : null;
            if (YieldChance == 0) return sure != null ? $"{sure}. {cost}." : $"You will recover nothing. {cost}.";
            string amount = YieldMin == YieldMax ? YieldMin.ToString() : $"{YieldMin}–{YieldMax}";
            return YieldChance == 100
                ? $"{name} ×{amount}{(sure == null ? "" : " and " + sure)}. {cost}."
                : sure != null ? $"{sure}, and a {YieldChance}% chance of {name} ×{amount}. {cost} either way."
                : $"{YieldChance}% chance of {name} ×{amount}. {cost} either way.";
        }

        internal static bool CanCreateYield(EntityFactory factory, string blueprint)
            => factory != null && !string.IsNullOrEmpty(blueprint) && factory.Blueprints.TryGetValue(blueprint, out var product)
                && !product.Tags.ContainsKey("Creature") && product.Parts.TryGetValue("Physics", out var physics)
                && physics.TryGetValue("Takeable", out var text) && bool.TryParse(text, out bool takeable) && takeable
                && (!product.Parts.TryGetValue("Stacker", out var stacker) || !stacker.TryGetValue("StackCount", out var count)
                    || int.TryParse(count, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture,
                        out int units) && units == 1);

        internal bool SeasonalAccess(Zone zone) => this is not SeasonalHarvestPart seasonal || seasonal.Ready(zone);
        internal virtual bool RetainsFixedSource => false;
        internal virtual string CollectionMessage(int packed, int dropped, string yieldName) => null;
        internal virtual bool CanGatherFixedSource(Entity actor, Zone zone) => true;
        internal virtual Func<bool> CaptureFixedGathering(Entity actor, Zone zone, Cell cell) => null;
        internal virtual string AlternateFixedYield(string choice) => null;

        internal const string TimberSpillWarning = "Chopping destroys the container and spills its contents onto the ground.";

        // Saved default verbs follow the same rule as newly generated sources.
        // Search describes the visible place, never the hidden roll or its value.
        private string SearchAction => ActionText == "harvest" && YieldBlueprint == CoinBlueprint
            ? ParentEntity?.BlueprintName switch
            {
                "CompostCache" => "search the pockets",
                "HollowStump" => "search the hollow stump",
                _ => null
            } : null;

        internal bool IsRowFind(Entity actor, Zone zone, Cell cell)
            => !Harvested && !RetainsFixedSource && GetType() == typeof(HarvestablePart)
                && ParentEntity?.GetPart<HarvestablePart>() == this && !ParentEntity.HasPart<ContainerPart>()
                && ParentEntity.Parts.Count(p => p is HarvestablePart) == 1
                && (SearchAction != null || ForageHint(actor, zone, cell) != null);

        // Harvest marks the source cell, including any overflow. The renderer
        // resolves its eight neighbors too, so a single summer bough fits.
        internal bool MarksPlantRemoval(Zone zone)
        {
            var plant=ParentEntity;
            if(zone!=null && plant?.SpatialZone==zone && plant.GetPart<FruitingBoughPart>() is { } tree)
                return IsTimberChop && !RetainsFixedSource && tree.Shelters(zone,true)
                    && !zone.GetEntityCell(plant).IsWall()
                    && !plant.HasPart<SpatialFootprintPart>() && !plant.HasPart<ContainerPart>()
                    && !plant.HasPart<DraggedPart>() && !plant.HasPart<TorchLightPart>()
                    && !plant.HasPart<LightSourcePart>() && !plant.HasPart<PlaceConditionLightPart>();
            return zone!=null && plant?.SpatialZone==zone && plant.GetPart<RainShootPart>() is { } root
                && root.Basin==zone.ZoneID && zone.GetEntityCell(plant)==zone.GetCell(root.RootX,root.RootY)
                && plant.GetPart<PhysicsPart>() is {Solid:false} && !plant.HasPart<SpatialFootprintPart>()
                && !plant.HasPart<TorchLightPart>() && !plant.HasPart<ContainerPart>() && !RetainsFixedSource;
        }

        string ActionLabel()
        {
            if (SearchAction is string search) return search;
            if (ActionText=="harvest" && ParentEntity?.HasPart<RainShootPart>()==true && YieldBlueprint=="SaltbriarSprig")
                return "harvest whole saltbriar";
            if (!NeedsHatchet || ActionText != "harvest") return ActionText;
            return YieldMin == YieldMax && YieldChance == 100 && YieldMin is > 0 and <= MaximumYieldCount
                ? $"dismantle for timber ({YieldMin})" : "dismantle for timber";
        }

        // A carried tool can point at this same world action. Reading it must
        // not run the target's other menu providers, roll a yield or claim stock.
        internal string TimberActionFor(Entity actor, Zone zone)
        {
            if (!NeedsHatchet || Harvested || YieldMin < 1 || YieldMax < YieldMin || YieldMax > MaximumYieldCount
                || YieldChance is <= 0 or > 100 || !CanCreateYield(Factory, YieldBlueprint)
                || ParentEntity?.GetPart<HarvestablePart>() != this || ParentEntity.Parts.Count(p => p is HarvestablePart) != 1
                || Validate(actor, zone, null, out bool carried, out _, out _) != null || carried) return null;
            return ActionLabel();
        }

        // A whole, known packet has a predictable weight. Read the selected
        // alternative (e.g. bank gravel), without rolling or creating stock.
        internal string PacketLoadHint(Entity actor, Zone zone, string choice = null, bool weightInLabel = false)
        {
            if (Harvested || YieldMin != 1 || YieldMax != 1 || YieldChance != 100
                || (GetType() != typeof(HarvestablePart) && !RetainsFixedSource)
                || ParentEntity == null || ParentEntity.HasTag("Corpse") || ParentEntity.HasTag("Creature")
                || actor?.GetPart<InventoryPart>() is not InventoryPart pack || pack.ParentEntity != actor)
                return null;
            string product = choice == null ? YieldBlueprint : AlternateFixedYield(choice);
            if (string.IsNullOrEmpty(product) || product == CoinBlueprint
                || Factory?.Blueprints.TryGetValue(product, out var packet) != true
                || packet?.Parts?.ContainsKey("SiftableStock") != true
                || !CanCreateYield(Factory, product)
                || ParentEntity.GetPart<HarvestablePart>() != this || ParentEntity.Parts.Count(p => p is HarvestablePart) != 1
                || Validate(actor, zone, null, out bool carried, out var source, out var landing) != null || carried
                || !CellStatusReadout.IsDisclosedCell(zone, source)
                || !WorldResourceActions.DisclosedGroundOccupant(ParentEntity, zone, source)
                || MaterialProcessTemplate.CaptureFixedHarvest(Factory, product) == null)
                return null;

            int weight = SiftableStockPart.Weight(Factory, product);
            if (weight <= 0) return null;
            string load = this is RainSeamHarvestPart { PreparesWetClay: true }
                ? $"One wet packet, {weight} lb. " : weightInLabel ? "" : $"One packet, {weight} lb. ";
            long shortfall = pack.MaxWeight < 0 ? 0 : (long)pack.GetCarriedWeight() + weight - pack.MaxWeight;
            if (shortfall <= 0) return load + "Fits in your pack.";
            var here = zone.GetEntityCell(actor);
            string where = landing == here ? "at your feet"
                : "on the ground to the " + SoundingRodPart.Bearing(landing.X - here.X, landing.Y - here.Y);
            return $"{load}Free {shortfall} lb or leave it {where}.";
        }

        public override bool HandleEvent(GameEvent e)
        {
            if (e.ID == "GetInventoryActions")
            {
                var actor = e.GetParameter<Entity>("Actor");
                var zone = e.GetParameter<Zone>("Zone") ?? actor?.SpatialZone ?? ParentEntity?.SpatialZone;
                bool canGather = CanGatherFixedSource(actor, zone) && SeasonalAccess(zone)
                    && (this is not SeasonalHarvestPart || SeasonalHarvestPart.ActorCanGather(actor, zone));
                if (!Harvested && canGather)
                {
                    var actions = e.GetParameter<InventoryActionList>("Actions");
                    if (IsLooseTimber(ParentEntity) && !ReachableTimber(actor, zone)) return true;
                    string label = ActionLabel();
                    string blocker = TimberBlocker();
                    if (IsBrush)
                    {
                        var cell = zone?.GetEntityCell(ParentEntity);
                        if (!ReachableBrush(actor, zone, cell)) return true;
                        if (BrushBlocker(zone, cell) is string why)
                            actions?.AddDisabled("Harvest", label, "brush-unavailable", why, 'h', 20);
                        else actions?.AddActionWithHint("Harvest", label, "Harvest", BrushHint, 'h', 20, time: ActionTime.OneAction);
                    }
                    else if (blocker != null) actions?.AddDisabled("Harvest", label, "timber-unavailable", blocker, 'h', 20);
                    else if (actions != null && NeedsHatchet && MaterialCuttingWorkReceipt.Resolve(actor, ParentEntity, zone, woodStock: true) == null)
                        actions.AddDisabled("Harvest", label, "missing-hatchet", HatchetHint(actor, zone), 'h', 20);
                    else if (NeedsHatchet && TimberWarning is string warning)
                        actions?.AddActionWithHint("Harvest", label, "Harvest", warning, 'h', 20, time: ActionTime.OneAction);
                    else if (SearchAction != null)
                        actions?.AddActionWithHint("Harvest", label, "Harvest", YieldChance < 100
                            ? "Search once. You may find nothing." : "You can search here once.", 'h', 20, time: ActionTime.OneAction);
                    else if (ParentEntity?.HasTag("MineralVein") == true)
                        actions?.AddActionWithHint("Harvest", label, "Harvest",
                            GroveLaw.DigWarning(actor, zone, ParentEntity, zone?.GetEntityCell(ParentEntity)), 'h', 20);
                    else if (ParentEntity?.HasTag("Corpse") == true && !NeedsHatchet)
                        actions?.AddActionWithHint("Harvest", label, "Harvest",
                            RemainsHint(actor, zone, zone?.GetEntityCell(ParentEntity)), 'h', 20);
                    else if (actions != null && PacketLoadHint(actor, zone) is string load)
                        actions.AddActionWithHint("Harvest", label, "Harvest", load, 'h', 20);
                    else if (actions != null && ForageHint(actor, zone, zone?.GetEntityCell(ParentEntity)) is string forage)
                        actions.AddActionWithHint("Harvest", label, "Harvest", forage, 'h', 20);
                    else actions?.AddAction("Harvest", label, "Harvest", 'h', 20);
                }
                return true;
            }
            if (e.ID != "InventoryAction" || e.GetStringParameter("Command") != "Harvest") return true;
            var harvester = e.GetParameter<Entity>("Actor");
            if (!DoHarvest(harvester, e.GetParameter<Zone>("Zone") ?? harvester?.SpatialZone,
                e.GetParameter<InventoryTransaction>("InventoryTransaction"), e.GetParameter<Random>("Random"))) return true;
            e.Handled = true;
            return false;
        }

        private string Validate(Entity actor, Zone zone, int? selectedSeason, out bool carried, out Cell sourceCell, out Cell dropCell)
        {
            carried = false; sourceCell = dropCell = null;
            if (FieldWorkRigRules.IsRig(ParentEntity) && !FieldWorkRigRules.Available(actor, ParentEntity, zone, true)) return "rig-unavailable";
            if (actor == null || ParentEntity == null) return "missing-context";
            if (TimberBlocker() != null || IsLooseTimber(ParentEntity) && !ReachableTimber(actor, zone)) return "timber-unavailable";
            if (IsBrush)
            {
                var patch = zone?.GetEntityCell(ParentEntity);
                if (!ReachableBrush(actor, zone, patch) || BrushBlocker(zone, patch) != null) return "brush-unavailable";
            }
            if (this is SeasonalHarvestPart seasonal)
            {
                if (!seasonal.Ready(zone, selectedSeason)) return "seasonal-source-unavailable";
                if (!SeasonalHarvestPart.ActorCanGather(actor, zone)) return "seasonal-actor-unavailable";
            }
            if (!CanGatherFixedSource(actor, zone)) return "fixed-source-unavailable";
            if (CombatSystem.IsDeathHandled(actor) || (actor.GetStat("Hitpoints") is Stat hp && hp.Value <= 0)) return "actor-dead";
            var inventory = actor.GetPart<InventoryPart>();
            carried = inventory?.CanConsumeOne(ParentEntity) == true;
            var physics = ParentEntity.GetPart<PhysicsPart>();
            if (carried)
            {
                if (ParentEntity.SpatialZone != null || physics?.Equipped != null
                    || (physics != null && physics.InInventory != actor)) return "inconsistent-owner";
                if (zone != null && zone.GetEntityCell(actor) == null) return "actor-not-in-zone";
                dropCell = zone?.GetEntityCell(actor);
                return null;
            }
            if (physics?.InInventory != null || physics?.Equipped != null) return "not-owned";
            if (zone == null || zone.GetEntityCell(actor) == null || (sourceCell = zone.GetEntityCell(ParentEntity)) == null) return "detached-source-or-actor";
            if (SpatialQuery.Distance(zone, actor, ParentEntity) > 1) return "out-of-reach";
            dropCell = RetainsFixedSource && physics?.Solid == true ? zone.GetEntityCell(actor) : sourceCell;
            return null;
        }

        internal bool DoHarvest(Entity actor, Zone zone, InventoryTransaction transaction, Random suppliedRandom = null,
            (string Product, int Season)? seasonalYield = null, string fixedChoice = null, Entity selectedTool = null)
        {
            // Retain this physical source even if a later callback detaches its Part.
            var source = ParentEntity;
            if (Harvested) return Reject(actor, "spent");
            if (seasonalYield.HasValue && this is not SeasonalHarvestPart) return Reject(actor, "invalid-seasonal-yield");
            string fixedProduct = fixedChoice == null ? null : AlternateFixedYield(fixedChoice);
            if (fixedChoice != null && (!RetainsFixedSource || seasonalYield.HasValue || fixedProduct == null))
                return Reject(actor, "invalid-fixed-yield");
            string reason = Validate(actor, zone, seasonalYield?.Season, out bool carried, out var sourceCell, out var dropCell);
            if (reason != null) return Reject(actor, reason);
            bool needsHatchet = NeedsHatchet;
            // A choice made on the tool must not silently borrow a spare.
            if (selectedTool != null && !needsHatchet) return Reject(actor, "source-changed");
            var hatchet = !needsHatchet ? null : selectedTool != null
                ? MaterialCuttingWorkReceipt.ForTool(actor, source, selectedTool, zone, woodStock: true)
                : MaterialCuttingWorkReceipt.Resolve(actor, source, zone, woodStock: true);
            if (needsHatchet && hatchet == null)
            {
                MessageLog.Add(HatchetHint(actor, zone, selectedTool));
                return Reject(actor, "missing-hatchet");
            }
            var seasonalProof = (this as SeasonalHarvestPart)?.CaptureSeason(zone, sourceCell, seasonalYield?.Season);
            var rainSeam = this is RainSeamHarvestPart { PreparesWetClay: true } clay ? clay : null;
            bool brush = IsBrush;
            bool looseTimber = IsLooseTimber(ParentEntity);
            var fixedProof = brush || looseTimber ? CaptureLooseSource(actor, zone, sourceCell, looseTimber) : CaptureFixedGathering(actor, zone, sourceCell);
            if (RetainsFixedSource && fixedProof == null) return Reject(actor, "fixed-source-unavailable");
            string declaredProduct = YieldBlueprint;
            var also = Also;
            int declaredMin = YieldMin, declaredMax = YieldMax, declaredChance = YieldChance;
            string product = seasonalYield?.Product ?? fixedProduct ?? declaredProduct;
            int min = seasonalYield.HasValue ? 1 : declaredMin;
            int max = seasonalYield.HasValue ? 1 : declaredMax;
            int chance = seasonalYield.HasValue ? 100 : declaredChance;
            if (min < 1 || max < min || max > MaximumYieldCount || chance < 0 || chance > 100)
                return Reject(actor, "invalid-yield-range");
            var factory = Factory;
            if (factory == null || string.IsNullOrEmpty(product) || !factory.Blueprints.ContainsKey(product))
                return Reject(actor, "missing-yield");
            bool exactYield = brush || looseTimber || seasonalYield.HasValue || RetainsFixedSource && rainSeam == null;
            bool fixedStock = fixedProduct != null || RetainsFixedSource && exactYield && !seasonalYield.HasValue
                && factory.Blueprints[product].Parts.ContainsKey("SiftableStock");
            var outputTemplate = looseTimber ? MaterialProcessTemplate.CaptureTimberFuel(factory)
                : fixedStock ? MaterialProcessTemplate.CaptureFixedHarvest(factory, product)
                : exactYield ? MaterialProcessTemplate.Capture(factory, product, true) : null;
            if (!CanCreateYield(factory, product) || exactYield && outputTemplate == null)
                return Reject(actor, "invalid-product");

            var container = needsHatchet && !RetainsFixedSource ? source.GetPart<ContainerPart>() : null;
            var contents = container?.Contents.ToArray() ?? Array.Empty<Entity>();
            if (container != null && (sourceCell == null || contents.Any(item =>
                item?.GetPart<PhysicsPart>() is not { Equipped: null } physics
                || physics.InInventory != source || item.SpatialZone != null)
                || contents.Select(item => item.ID).Distinct().Count() != contents.Length))
                return Reject(actor, "invalid-container-contents");

            bool ownTransaction = transaction == null;
            transaction ??= new InventoryTransaction();
            var inventory = actor.GetPart<InventoryPart>();
            InventoryTransferSnapshot receipt = null;
            var droppedItems = new List<Entity>();
            int detached = 0;
            bool removedFromZone = false, restored = false;
            Entity hauler = null;
            DragPart grip = null;
            DraggedPart held = null;
            int appliedHaulPenalty = 0;
            Action restore = () =>
            {
                if (restored) return;
                restored = true;
                foreach (var item in droppedItems) zone?.RemoveEntity(item);
                receipt?.Restore();
                if (removedFromZone && source.SpatialZone == null && source.GetPart<DestructiblePart>()?.Gone != true
                    && (!(brush || looseTimber) || source.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null }))
                    zone.RestoreHarvestSource(source, sourceCell);
                for (int i = detached - 1; i >= 0; i--)
                {
                    var item = contents[i];
                    if (item.GetPart<PhysicsPart>() is not { InInventory: null, Equipped: null } physics) continue;
                    if (zone.GetEntityCell(item) == sourceCell) zone.RemoveEntity(item);
                    if (item.SpatialZone != null) continue;
                    container.Contents.Insert(0, item);
                    physics.InInventory = source;
                }
                // Zone removal releases hauling immediately. If this transfer
                // rolls back, restore its exact grip and only the penalty that
                // removal refunded; never take over a later replacement grip.
                if (removedFromZone && grip != null && held != null
                    && zone.GetEntityCell(source) == sourceCell && zone.GetEntityCell(hauler) != null
                    && SpatialQuery.Distance(zone, hauler, source) <= DragSystem.GrabReach
                    && !CombatSystem.IsDeathHandled(hauler)
                    && !(hauler.GetStat("Hitpoints") is Stat hp && hp.Value <= 0)
                    && source.GetPart<DestructiblePart>()?.Gone != true
                    && hauler.GetPart<DragPart>() == null && source.GetPart<DraggedPart>() == null
                    && grip.ParentEntity == null && held.ParentEntity == null)
                {
                    hauler.AddPart(grip); source.AddPart(held);
                    grip.AppliedPenalty = appliedHaulPenalty;
                    if (hauler.GetStat("Speed") is Stat speed) speed.Penalty += appliedHaulPenalty;
                }
                Harvested = false;
            };
            bool Fail(string failure) { restore(); return Reject(actor, failure); }
            try
            {
                if (!transaction.TryClaim(actor, actor, "Harvest") || !transaction.TryClaim(source, actor, "Harvest"))
                    return Reject(actor, "in-progress");
                foreach (var item in contents)
                    if (!transaction.TryClaim(item, actor, "Harvest")) return Reject(actor, "contents-in-progress");
                if (hatchet != null && !hatchet.Begin(transaction, "Harvest"))
                    return Reject(actor, "hatchet-unavailable");
                if (hatchet != null) transaction.BeforeCommit(() => ParentEntity == source && TimberBlocker() == null);
                if (FieldWorkRigRules.IsRig(source) && !FieldWorkRigRules.BeginChange(actor, source, zone, transaction, true)) return Reject(actor, "rig-unavailable");
                var audio=WorldAudioWork.Harvest(actor,this,zone);
                // Claim before factory/weight callbacks. Rollback restores this flag;
                // success leaves it durable even if an old source reference survives.
                transaction.Do(() => Harvested = true, restore);
                var rng = suppliedRandom ?? new Random();
                bool rollPassed = chance >= 100 || rng.Next(100) < chance;
                int count = rollPassed ? (max > min ? rng.Next(min, max + 1) : min) : 0;
                string sourceName = source.GetDisplayName();
                string search = SearchAction;
                // A coin is currency on every path that acquires one: ground pickup and
                // container take both credit the purse and never pack it, because a coin
                // is NoTrade and a packed one is dead weight. A harvested coin is credited
                // the same way, through this transaction, so it lands once or not at all.
                bool currency = product == CoinBlueprint && fixedProduct == null && !seasonalYield.HasValue;
                long credit = currency ? (long)count * DramsPerCoin : 0;
                if (currency && (long)TradeSystem.GetDrams(actor) + credit > int.MaxValue)
                {
                    MessageLog.Add("You cannot carry that much currency.");
                    return Fail("currency-overflow");
                }
                var products = new Entity[count + also.Count];
                Func<bool> moistYield = null;
                for (int i = 0; i < products.Length; i++)
                {
                    products[i] = factory.CreateEntity(i < count ? product : also.Blueprint);
                    var item = products[i];
                    if (item == null || item.HasTag("Creature") || item.GetPart<PhysicsPart>()?.Takeable != true
                        || item.SpatialZone != null || item.GetPart<PhysicsPart>()?.InInventory != null
                        || item.GetPart<PhysicsPart>()?.Equipped != null || (item.GetPart<StackerPart>()?.StackCount ?? 1) != 1)
                        return Fail("invalid-product");
                    if (outputTemplate != null && (!outputTemplate.Matches(item) || !PreparationActions.Fresh(item, product)
                        || item.ID == actor.ID || item.ID == source.ID
                        || inventory.Objects.Any(owner => owner?.ID == item.ID)
                        || inventory.EquippedItems.Values.Any(owner => owner?.ID == item.ID)
                        || zone.GetReadOnlyEntities().Any(owner => owner.ID == item.ID)
                        || !transaction.TryClaim(item, actor, "Harvest")))
                        return Fail("invalid-selected-product");
                    if (rainSeam != null)
                    {
                        moistYield = rainSeam.PrepareYield(item, actor, sourceCell, transaction, factory);
                        if (moistYield == null) return Fail("invalid-rain-seam-product");
                    }
                }
                reason = Validate(actor, zone, seasonalYield?.Season, out bool stillCarried, out var stillSource, out var stillDrop);
                if (reason != null || stillCarried != carried || !ReferenceEquals(sourceCell, stillSource) || !ReferenceEquals(dropCell, stillDrop)
                    || actor.GetPart<InventoryPart>() != inventory || hatchet?.Current() == false
                    || YieldBlueprint != declaredProduct || YieldMin != declaredMin
                    || YieldMax != declaredMax || YieldChance != declaredChance || Also != also || fixedChoice != null && AlternateFixedYield(fixedChoice) != fixedProduct)
                    return Fail("source-changed");

                receipt = inventory == null ? null : InventoryTransferSnapshot.Capture(inventory, products);
                var fixedRecipients = fixedStock || brush || looseTimber ? new List<Entity>(products.Length) : null;
                int packed = 0, packedAlso = 0;
                bool Transfer()
                {
                    if (container != null && (container.ParentEntity != source || !container.Contents.SequenceEqual(contents)))
                        return false;
                    if (carried)
                    { if (!inventory.RemoveObject(source)) return false; }
                    else if (!RetainsFixedSource)
                    {
                        var currentHeld = source.GetPart<DraggedPart>();
                        var currentHauler = currentHeld?.Dragger;
                        var currentGrip = currentHauler?.GetPart<DragPart>();
                        if (currentHeld?.ParentEntity == source && currentGrip?.Dragged == source
                            && currentGrip.ParentEntity == currentHauler)
                        {
                            held = currentHeld; hauler = currentHauler; grip = currentGrip;
                            appliedHaulPenalty = grip.AppliedPenalty;
                        }
                        if (!zone.RemoveEntity(source)) return false;
                        removedFromZone = true;
                    }
                    foreach (var item in contents)
                    {
                        if (item.GetPart<PhysicsPart>()?.InInventory != source || item.SpatialZone != null
                            || !container.RemoveItem(item)) return false;
                        detached++;
                        if (!zone.AddEntity(item, sourceCell.X, sourceCell.Y, sourceCell.Level)) return false;
                    }
                    foreach (var item in products)
                    {
                        if (currency) continue;
                        bool accepted = false;
                        Entity recipient = null;
                        if (inventory != null)
                        {
                            var unit = InventoryTransferSnapshot.Capture(inventory, item);
                            accepted = unit.Apply(() => inventory.AddCraftedUnitWithinCapacity(item, out recipient));
                            if (!accepted) unit.Restore();
                        }
                        if (accepted)
                        {
                            fixedRecipients?.Add(recipient);
                            packed++;
                            if (also.Count > 0 && item.BlueprintName == also.Blueprint) packedAlso++;
                            continue;
                        }
                        if (dropCell == null || !zone.AddEntity(item, dropCell.X, dropCell.Y, dropCell.Level)) return false;
                        droppedItems.Add(item);
                    }
                    return true;
                }
                bool applied = receipt == null ? Transfer() : receipt.Apply(Transfer);
                if (!applied || (receipt != null && !receipt.ClaimChanges(transaction, actor, "Harvest"))) return Fail("transfer-refused");
                if (credit > 0) transaction.DeferCurrencyCredit(actor, (int)credit);
                if (container != null)
                    transaction.BeforeCommit(() => container.ParentEntity == source && container.Contents.Count == 0
                        && source.SpatialZone == null && contents.All(item => zone.GetEntityCell(item) == sourceCell
                            && item.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null }));
                if (seasonalProof != null) transaction.BeforeCommit(seasonalProof);
                if (fixedProof != null)
                {
                    if (exactYield) receipt?.WatchChangedOwners(transaction);
                    transaction.BeforeCommit(() => fixedProof() && outputTemplate?.Current() != false
                        && (fixedChoice == null || AlternateFixedYield(fixedChoice) == fixedProduct)
                        && (fixedRecipients == null || fixedRecipients.All(item => outputTemplate.Matches(item)))
                        && (rainSeam == null || moistYield?.Invoke() == true)
                        && droppedItems.All(item => zone.GetEntityCell(item) == dropCell
                            && item.GetPart<PhysicsPart>() is { InInventory: null, Equipped: null }
                            && (outputTemplate == null || outputTemplate.Matches(item))));
                }
                int dropped = droppedItems.Count;
                // The yield is named as the player will see it in the pack ("salvaged timber"), not by its blueprint ("SalvagedTimber").
                string alsoName = also.Count > 0 ? products[count].GetDisplayName(includeStackCount: false) : null;
                string yieldName = count > 0 && products.Length > 0 && products[0] != null ? products[0].GetDisplayName(includeStackCount: false) : product;
                if (hatchet != null && count > 0 && !carried)
                    transaction.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, sourceCell, ToolGesture.Chop));
                transaction.AfterCommit(()=>audio?.Publish());
                transaction.AfterCommit(() =>
                {
                    if (dropCell != null) ZoneRenderHooks.MarkCellDirty(dropCell.X, dropCell.Y, "Harvested");
                    GroveLaw.OnDig(actor, zone, source);
                    if (Diag.IsChannelEnabled("loot")) Diag.Record("loot", "Harvested", actor, source,
                        new { source = source.BlueprintName, yield = product, count = currency ? count : packed - packedAlso, also = also.Blueprint, alsoCount = packedAlso, dropped, rollPassed, credited = credit });
                    MessageLog.Add(CollectionMessage(packed, dropped, yieldName) ?? (search != null
                        ? (credit > 0 ? $"You {search}: {count} gold ({credit} drams)." : $"You {search} and find nothing.")
                        : credit > 0 ? $"You harvest {sourceName}: {count} gold ({credit} drams)."
                        : alsoName != null ? $"You harvest {sourceName}: " + (count > 0 ? $"{count} x {yieldName}, " : "") + $"{also.Count} x {alsoName}."
                            + (dropped > 0 ? $" {dropped} left on the ground." : "")
                        : dropped > 0
                        ? $"You harvest {sourceName}: {packed} x {yieldName} packed, {dropped} left on the ground."
                        : packed > 0 ? $"You harvest {sourceName}: {packed} x {yieldName}."
                        : $"You harvest {sourceName}, but find nothing worth keeping."));
                    if (contents.Length > 0) MessageLog.Add("Its contents spill onto the ground.");
                });
                if (ownTransaction) transaction.Commit();
                return true;
            }
            finally { if (ownTransaction) transaction.Rollback(); }
        }

        private bool Reject(Entity actor, string reason)
        {
            if (Diag.IsChannelEnabled("loot")) Diag.Record("loot", "HarvestRejected", actor, ParentEntity, new { reason });
            return false;
        }
    }
}
