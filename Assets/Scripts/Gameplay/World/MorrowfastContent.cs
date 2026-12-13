using System;
using System.Collections.Generic;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using UnityEngine;

namespace CavesOfOoo.Core
{
    /// <summary>Native authored cast. Registration is idempotent and never restocks a living owner.</summary>
    public static class MorrowfastContent
    {
        public readonly struct ResidentPlacement
        {
            public readonly string Id; public readonly int X, Y; public readonly string SpriteBlueprint;
            public ResidentPlacement(string id, int x, int y, string sprite) { Id = id; X = x; Y = y; SpriteBlueprint = sprite; }
        }
        public static readonly string[] ResidentIds = { "north-guard-west", "north-guard-east", "east-robed-resident", "western-shopkeeper", "southwest-craftsperson", "southern-food-vendor", "farra-sprig", "edden-brack" };
        public static readonly ResidentPlacement[] AdditionalResidents = {
            new ResidentPlacement("farra-sprig", 37, 14, "Villager"), new ResidentPlacement("edden-brack", 38, 22, "Villager") };
        private static readonly string[] Names = { "Nemm Hushbell", "Hesta Brack", "Vennit Rusk", "Pell Drowse", "Orrit Coilstitch", "Sella Kettle", "Farra Sprig", "Edden Brack" };
        private static readonly string[] Descriptions = {
            "The west watchkeeper has wound his bell cord in cloth. He listens between frog calls before speaking.",
            "The east watchkeeper carries a return slate with more erasures than entries. Her position leaves the archway clear.",
            "A careful clerk of the Recension. Vennit writes who said a thing beside the thing itself, leaving uncertain accounts uncertain.",
            "The keeper of the Dry Hem hangs damp boots toe-down. Neither of the two guest beds bears a reservation slate.",
            "A rope mender with weathered fingers. Orrit tests a knot, unties it, and tests it again before trusting it with anyone's weight.",
            "Sella tends the Second Bowl, keeping the common table clear beside a modest stock of provisions.",
            "A Bower-taught gardener who asks permission before moving even an empty chair. She measures a welcome in room left for someone else.",
            "An adult traveler, tired from the northern path. Edden has returned safely and wants a quiet afternoon before explaining himself." };

        public static void EnsureRegistered()
        {
            ConversationActions.EnsureInitialized(); ConversationPredicates.EnsureInitialized();
            ConversationActions.Register("MorrowfastAction", (speaker, player, command) => {
                if (!MorrowfastQuests.TryConversation(speaker, player, command)) MessageLog.Add("That conversation cannot change anything now.");
            });
            ConversationPredicates.Register("IfMorrowfastCan", MorrowfastQuests.CanConversation);
            ConversationActions.RegisterRequired("MorrowfastExpedition", (speaker, player, command) =>
                MorrowfastExpedition.TryConversation(speaker, player, command) ? null : "supply_errand_unavailable");
            ConversationPredicates.Register("IfMorrowfastExpeditionCan", MorrowfastExpedition.CanConversation);
            FactionManager.RegisterFaction("Stillcord");
            // Get initializes all shipped content before loading our additive definitions; never clear another registry.
            if (ConversationLoader.Get("Morrowfast_Hesta") == null) LoadConversations();
            if (StoryletRegistry.Get(MorrowfastQuests.ReturnQuestId) == null
                || StoryletRegistry.Get(MorrowfastExpedition.QuestId) == null) LoadQuests();
        }
        private static void LoadConversations() { var a = Resources.Load<TextAsset>("Content/Conversations/Morrowfast"); if (a != null) ConversationLoader.LoadFromJson(a.text, a.name); }
        private static void LoadQuests() { var a = Resources.Load<TextAsset>("Content/Data/Storylets/Morrowfast"); if (a != null) StoryletRegistry.LoadFromJson(a.text, a.name); }

        public static Entity CreateResident(string componentId, EntityFactory factory)
        {
            int index = Array.IndexOf(ResidentIds, componentId);
            if (factory == null || index < 0 || !factory.Blueprints.TryGetValue("Creature", out var creature)) return null;
            EnsureRegistered();
            string first = Names[index].Split(' ')[0], blueprintName = "Morrowfast" + first;
            if (!factory.Blueprints.ContainsKey(blueprintName))
            {
                // BlueprintLoader resolves inheritance inside a single file. Copy the already baked native parent explicitly.
                var bp = Clone(creature, blueprintName);
                bp.Parts["Render"]["DisplayName"] = Names[index]; bp.Parts["Render"]["RenderString"] = "@";
                bp.Parts["Render"]["ColorString"] = index < 2 ? "&y" : index == 2 ? "&C" : "&g";
                SetPart(bp, "Brain", "Wanders", "false", "WandersRandomly", "false", "Passive", "true", "Staying", "true");
                SetPart(bp, "Conversation", "ConversationID", "Morrowfast_" + first);
                SetPart(bp, "MorrowfastResidentPart", "ResidentId", componentId);
                SetPart(bp, "Examinable", "Text", Descriptions[index]);
                bp.Tags["Faction"] = "Stillcord"; bp.Tags["Tier"] = "1";
                SetStat(bp, "Hitpoints", index < 2 ? 40 : 24, index < 2 ? 40 : 24);
                SetStat(bp, "Strength", index < 2 ? 18 : 12, 999); SetStat(bp, "Agility", 14, 999);
                SetStat(bp, "Toughness", 14, 999); SetStat(bp, "Intelligence", index == 2 ? 18 : 12, 999);
                SetStat(bp, "Ego", 14, 999); SetStat(bp, "XPValue", 20, 999);
                if (index < 2) SetPart(bp, "Loadout", "Equip", "Spear;LeatherArmor");
                if (index == 4 || index == 5) SetPart(bp, "Trader", "StockTable", index == 4 ? "MorrowfastMenderStock" : "MorrowfastProvisionerStock", "Drams", index == 4 ? "300" : "200");
                if (index == 4)
                {
                    SetPart(bp, "LoadoutKeeper");
                    SetPart(bp, "Trader", "OpeningStockBlueprint", "CoarseGrit", "OpeningStockUnits", "2");
                }
                if (index == 0) SetPart(bp, "QuestBeacon", "Quest", MorrowfastQuests.BellQuestId);
                if (index == 1) SetPart(bp, "QuestBeacon", "Quest", MorrowfastQuests.ReturnQuestId);
                if (index == 6) SetPart(bp, "QuestBeacon", "Quest", "MorrowfastDryGoods");
                factory.Blueprints[blueprintName] = bp;
            }
            var actor = factory.CreateEntity(blueprintName);
            // One hatchet, because every timber source in the region refuses an ordinary
            // chop without a cutting tool and the only one he sold was a pair of daggers
            // bought as one lot for 58 drams, more than a starting purse. Kept in step
            // with MorrowfastMenderStock, which is what restocks him.
            if (index == 4) Stock(actor, factory, new[] { "Torch", "Dagger", "Spear", "LeatherArmor", "Tepuibone", "FireClay", "Hatchet", "SalvagedTimber", "KnotflaxCord", "QuarryToothTrinket", "TonguelessBellTrinket" }, new[] { 4, 2, 1, 1, 3, 4, 1, 4, 3, 1, 1 });
            if (index == 5) Stock(actor, factory, new[] { "Mushroom", "DriedMeat", "HealingTonic", "BurnSalve", "WaterTonic", "Waterskin", "LiquidFlask", "TonicFlask", "KnotflaxSeed", "HearthbulbSeed", "SeamleafSeed", "InertSludge", "FieldSatchel" }, new[] { 8, 4, 2, 2, 3, 1, 1, 2, 2, 2, 2, 2, 1 });
            return actor;
        }

        internal static void StageMendedFishTrap(Entity merchant, EntityFactory factory)
        {
            const string blueprint = "CampFishTrap";
            var inventory = merchant.GetPart<InventoryPart>();
            if (inventory == null || inventory.Objects.Exists(item => item.BlueprintName == blueprint)
                || !factory.Blueprints.ContainsKey(blueprint)) return;

            var kit = factory.CreateEntity(blueprint);
            if (kit?.GetPart<PhysicsPart>() is not { Takeable: true, InInventory: null, Weight: 14 }
                || kit.SpatialZone != null
                || kit.GetPart<PackableFixturePart>() is not { Kind: CampKinds.FishTrap, SetTick: -1, CampName: "" }
                || kit.GetPart<FishTrapPart>() is not { Held: 0, Progress: 0, LastTick: -1 }
                || kit.HasPart<InstallablePart>() || kit.HasPart<StackerPart>()
                || kit.GetPart<CommercePart>() is not { } commerce
                || kit.GetPart<RenderPart>() is not { } render
                || kit.GetPart<ExaminablePart>() is not { } description) return;

            // Price the one mended item itself so ordinary buying and resale use the same value.
            commerce.Value = 12;
            render.DisplayName = "mended fish trap";
            description.Text = "Orrit patched the split-willow funnel and re-lashed it to its frame.";
            inventory.AddObject(kit);
        }

        internal static void EnsureSecondBowl(Zone zone)
        {
            var cook = MorrowfastSceneRuntime.FindOwner(zone, "southern-food-vendor");
            var stove = MorrowfastSceneRuntime.FindOwner(zone, "inn-outdoor-stove");
            if (cook?.GetPart<TraderPart>()?.StockTable != "MorrowfastProvisionerStock"
                || stove?.GetPart<CampfirePart>() == null) return;
            // A settlement saved before the kitchen or its patrons existed gains whichever
            // it is missing; neither is ever replaced, so eaten meals and stock survive.
            if (!cook.HasPart<MerchantKitchenPart>())
                cook.AddPart(new MerchantKitchenPart
                {
                    Stove = stove, WorkX = 48, WorkY = 20,
                    Ingredient = FishTrapPart.FishBlueprint, Product = "RoastedLakePerch",
                    IngredientName = "lake perch", ProductName = "roasted lake perch"
                });
            var kitchen = cook.GetPart<MerchantKitchenPart>();
            if (kitchen.Ingredient == FishSpecies.Ordinary && kitchen.Product == "RoastedLakePerch" && kitchen.OtherRecipes == null)
            {
                kitchen.OtherRecipes = new[] { new MerchantKitchenPart.Recipe { Ingredient = FishSpecies.Cutlass, Product = "RoastedCutlassPerch" } };
                kitchen.MenuIngredients = PerchNames;
            }
            EnsureSecondBowlPatrons(zone, cook);
        }

        /// <summary>
        /// Who eats at the Second Bowl. These four can leave their own work for a meal:
        /// the clerk, the rope mender, the gardener and the traveler who has just walked
        /// in off the northern path. The two watchkeepers hold the archway and Pell has
        /// his own stove, so neither comes. Idempotent, and it never replaces a resident's
        /// existing patronage, so a saved settlement keeps whatever it has already eaten.
        /// </summary>
        public static readonly string[] SecondBowlPatrons =
            { "east-robed-resident", "southwest-craftsperson", "farra-sprig", "edden-brack" };

        public static void EnsureSecondBowlPatrons(Zone zone, Entity cook)
        {
            if (cook?.GetPart<MerchantKitchenPart>() is not { } kitchen || kitchen.ParentEntity != cook) return;
            foreach (string id in SecondBowlPatrons)
            {
                var guest = MorrowfastSceneRuntime.FindOwner(zone, id);
                if (guest == null || guest == cook || guest.HasPart<SettlementMealPatronPart>()
                    || guest.GetPart<MorrowfastResidentPart>()?.ResidentId != id) continue;
                guest.AddPart(new SettlementMealPatronPart
                {
                    Counter = cook, Meal = kitchen.Product, MealName = kitchen.ProductName
                });
            }
        }

        private const string PerchNames = "lake perch or cutlass perch";
        private const string LoadingInstructions = "Leave up to three lake perch or cutlass perch here for Mira Reed to take to the Second Bowl. Sella pays after delivery.";
        private const string SecondBowlResident = "southern-food-vendor";
        private const string SecondBowlPost = "morrowfast-west-bridge-loading-point";
        private const int BridgePostX = 26, BridgePostY = 15, BoxVergeY = BridgePostY + 2;
        private const int WestBoxX = 21, WestBoxY = 15;

        internal static bool IsSecondBowlMerchant(Entity owner) => owner?.GetPart<MorrowfastResidentPart>()?.ResidentId == SecondBowlResident;

        internal static Cell WestBridgeVergeCell(Zone zone) => zone?.ZoneID == MorrowfastSceneRuntime.ZoneID
            ? zone.GetCell(WestBoxX, WestBoxY) : null;

        internal static bool IsWestBridgeVerge(Cell cell) => cell is { X: WestBoxX, Y: WestBoxY }
            && SecondBowlBoxVerge(cell.ParentZone, westBank: true) == cell;

        private static bool OrdinaryCampBox(Entity fixture) =>
            fixture?.BlueprintName == "CampBox" && fixture.GetPart<PackableFixturePart>()?.Kind == CampKinds.Box
            && fixture.HasPart<ContainerPart>();

        internal static bool PermitsWestBridgeBox(Cell cell, Entity fixture) => OrdinaryCampBox(fixture) && IsWestBridgeVerge(cell);

        internal static bool PermitsBoxOnBridgeVerge(Cell cell, Entity fixture) => OrdinaryCampBox(fixture)
            && (cell is { X: BridgePostX, Y: BoxVergeY } && SecondBowlBoxVerge(cell.ParentZone) == cell || IsWestBridgeVerge(cell));

        internal static Cell SecondBowlBoxVerge(Zone zone, Entity expectedPost = null, bool westBank = false)
        {
            if (zone?.ZoneID != MorrowfastSceneRuntime.ZoneID || MorrowfastSceneRuntime.GetState(zone)?.Revision != 1) return null;
            var cook = MorrowfastSceneRuntime.FindOwner(zone, SecondBowlResident);
            var counter = WestBankProduceOrderPart.AtCounter(zone);
            var courier = counter?.Courier;
            var order = cook?.GetPart<MerchantPickupPart>();
            var post = order?.LoadingPost;
            if (!IsSecondBowlMerchant(cook) || !LocalGatheringClaims.Alive(cook) || !cook.HasPart<MerchantKitchenPart>()
                || courier?.ID != WestBankProduceCourierPart.CourierId
                || courier.GetPart<WestBankProduceCourierPart>() is not { Field: false } role || role.Counter != counter.ParentEntity
                || !LocalGatheringClaims.Alive(courier) || !WorldResourceActions.Ground(courier, zone)
                || order == null || order.Worker != courier || order.MaterialBlueprint != FishTrapPart.FishBlueprint || order.MaxUnits != 3
                || order.LoadingX != BridgePostX || order.LoadingY != BridgePostY
                || post?.ID != SecondBowlPost || expectedPost != null && expectedPost != post
                || WorldResourceActions.ExactGround(zone, SecondBowlPost) != post
                || zone.GetEntityPosition(post) != (BridgePostX, BridgePostY)
                || post.GetPart<MerchantPickupHandoffPart>()?.Buyer != cook || !post.HasPart<InventoryPart>()
                || courier.GetPart<MerchantPickupCarrierPart>()?.Buyer != cook) return null;

            var verge = westBank ? WestBridgeVergeCell(zone) : zone.GetCell(BridgePostX, BoxVergeY);
            if (verge.IsInterior) return null;
            int foundations = 0;
            foreach (var ground in verge.Objects)
            {
                if (!ground.HasTag(MorrowfastSceneRuntime.TerrainTag)) continue;
                if (ground.ID != $"morrowfast-terrain:{verge.X}:{verge.Y}" || ground.HasPart<LiquidPoolPart>()
                    || ground.GetPart<PhysicsPart>() is not { Takeable: false, Solid: false, InInventory: null }) return null;
                foundations++;
            }
            return foundations == 1 ? verge : null;
        }

        internal static void EnsureSecondBowlHandoff(Zone zone, EntityFactory factory)
        {
            const string id = SecondBowlPost;
            const int x = BridgePostX, y = BridgePostY;
            var cook = MorrowfastSceneRuntime.FindOwner(zone, SecondBowlResident);
            var courier = WestBankProduceOrderPart.AtCounter(zone)?.Courier;
            if (cook?.GetPart<MerchantPickupPart>() is { } saved && saved.MaterialBlueprint == FishSpecies.Ordinary
                && saved.Worker == courier && saved.LoadingPost?.ID == id && saved.LoadingPost.SpatialZone == zone
                && saved.LoadingPost.GetPart<MerchantPickupHandoffPart>()?.Buyer == cook && string.IsNullOrEmpty(saved.MaterialBlueprintsRaw))
            {
                saved.MaterialBlueprintsRaw = FishSpecies.Ordinary + "," + FishSpecies.Cutlass;
                saved.MaterialName = PerchNames;
                if (saved.LoadingPost.GetPart<ExaminablePart>() is { } sign) sign.Text = LoadingInstructions;
            }
            if (cook?.HasPart<MerchantKitchenPart>() != true || cook.HasPart<MerchantPickupPart>()
                || courier?.GetPart<WestBankProduceCourierPart>() is not { Field: false }
                || courier.HasPart<MerchantPickupCarrierPart>() || !LocalGatheringClaims.Alive(courier)
                || !WorldResourceActions.Ground(cook, zone) || !WorldResourceActions.Ground(courier, zone)
                || factory?.Blueprints.ContainsKey("Signpost") != true) return;
            foreach (var entity in zone.GetReadOnlyEntities())
                if (entity.ID == id) return;
            var cell = zone.GetCell(x, y);
            bool dryGround = false;
            foreach (var entity in cell.Occupants)
            {
                if (entity.HasPart<LiquidPoolPart>() || entity.GetPart<PhysicsPart>() is { Solid: true }
                    && !entity.HasTag("Creature") && !entity.HasTag("Player")) return;
                if (entity.HasTag(MorrowfastSceneRuntime.TerrainTag)) dryGround = true;
            }
            if (!dryGround) return;
            var post = factory.CreateEntity("Signpost");
            if (post?.GetPart<PhysicsPart>() is not { Takeable: false } physics
                || post.GetPart<RenderPart>() is not { } render || post.GetPart<ExaminablePart>() is not { } examine) return;
            if (post.GetPart<RegionalSignpostPart>() is { } directionSign) post.RemovePart(directionSign);
            post.ID = id;
            physics.Solid = false;
            render.DisplayName = "west bridge loading point";
            render.RenderLayer = 7;
            examine.Text = LoadingInstructions;
            post.AddPart(new InventoryPart());
            post.AddPart(new MerchantPickupHandoffPart { Buyer = cook });
            if (!zone.AddEntity(post, x, y)) return;
            cook.AddPart(new MerchantPickupPart {
                Worker = courier, LoadingPost = post, LoadingX = x, LoadingY = y,
                MaterialBlueprint = FishSpecies.Ordinary, MaterialBlueprintsRaw = FishSpecies.Ordinary + "," + FishSpecies.Cutlass,
                MaterialName = PerchNames, MaxUnits = 3
            });
            courier.AddPart(new MerchantPickupCarrierPart { Buyer = cook });
            ZoneRenderHooks.MarkCellDirty(cell, "WestBridgeLoadingPointPlaced");
        }

        internal static void StageHandSieve(Entity merchant, EntityFactory factory)
        {
            const string blueprint = "HandSieve";
            var inventory = merchant.GetPart<InventoryPart>();
            if (inventory == null || inventory.Objects.Exists(item => item.BlueprintName == blueprint)
                || !factory.Blueprints.ContainsKey(blueprint)) return;

            var sieve = factory.CreateEntity(blueprint);
            if (!PreparationActions.Fresh(sieve, blueprint) || sieve.GetPart<PhysicsPart>().Weight != 4
                || !MaterialScreeningWorkReceipt.IsSoundTool(sieve) || !MaterialScreeningWorkReceipt.HasScreeningCapability(sieve)
                || sieve.GetPart<CommercePart>() is not { Value: > 0 })
                return;

            inventory.AddObject(sieve);
        }

        private static void Stock(Entity actor, EntityFactory factory, string[] items, int[] counts)
        {
            var inventory = actor.GetPart<InventoryPart>();
            // TraderPart owns the normal opening roll. Keep the original
            // factory-less construction fallback without doubling a live shelf.
            if (inventory.Objects.Count > 0) return;
            for (int i = 0; i < items.Length; i++) for (int j = 0; j < counts[i]; j++) inventory.AddObject(factory.CreateEntity(items[i]));
        }
        private static Blueprint Clone(Blueprint source, string name)
        {
            var bp = new Blueprint { Name = name, Inherits = source.Name, Parent = source, Baked = true };
            foreach (var kv in source.Parts) bp.Parts[kv.Key] = new Dictionary<string, string>(kv.Value);
            foreach (var kv in source.Stats) { var s = kv.Value; bp.Stats[kv.Key] = new StatBlueprint { Name = s.Name, Value = s.Value, Min = s.Min, Max = s.Max, Boost = s.Boost, sValue = s.sValue }; }
            foreach (var kv in source.Tags) bp.Tags[kv.Key] = kv.Value;
            foreach (var kv in source.Props) bp.Props[kv.Key] = kv.Value;
            foreach (var kv in source.IntProps) bp.IntProps[kv.Key] = kv.Value;
            return bp;
        }
        private static void SetPart(Blueprint bp, string name, params string[] pairs)
        { if (!bp.Parts.TryGetValue(name, out var p)) bp.Parts[name] = p = new Dictionary<string, string>(); for (int i = 0; i < pairs.Length; i += 2) p[pairs[i]] = pairs[i + 1]; }
        private static void SetStat(Blueprint bp, string name, int value, int max)
        { bp.Stats[name] = new StatBlueprint { Name = name, Value = value, Min = 0, Max = max }; }
    }
}
