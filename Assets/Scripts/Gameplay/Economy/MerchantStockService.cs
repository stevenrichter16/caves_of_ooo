using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>Opt-in catalogues composed from existing goods. This is abstract
    /// merchant supply, not unloaded NPC production. All updates use game ticks.</summary>
    public static class MerchantStockService
    {
        sealed class Profile
        {
            internal readonly string Id, Place;
            internal readonly string[] Staples, Choices;
            internal readonly int[] Floors;
            internal readonly ProjectSupply Project;
            internal Profile(string id, string[] staples, int[] floors, string[] choices, string place = null, ProjectSupply project = null)
            { Id = id; Staples = staples; Floors = floors; Choices = choices; Place = place; Project = project; }
        }
        sealed class ProjectSupply
        {
            internal readonly string Item, Site, Condition, Unmet, Ready, Included;
            internal readonly bool WorksWhilePatched;
            internal ProjectSupply(string item, string unmet, string ready, string included, string site = null, string condition = null, bool worksWhilePatched = false)
            { WorksWhilePatched = worksWhilePatched; Item = item; Unmet = unmet; Ready = ready; Included = included; Site = site; Condition = condition; }
        }
        static readonly Profile Farmer = new Profile("FarmerStock",
            new[] { "CandyCarrotSeed", "EmberwheatSeed" }, new[] { 3, 2 },
            new[] { "KnotflaxSeed", "HearthbulbSeed", "SeamleafSeed", "PitchpodSeed" }, project: new ProjectSupply("RoastedHearthbulb",
                "Repair the local oven to add baking to future consignments.",
                "Oven repaired: baking joins the next consignment.",
                "Oven baking included: an extra meal in each new consignment.", site: SettlementSiteDefinitions.VillageOvenSiteId));
        static readonly Profile Armorer = new Profile("ArmorerStock",
            new[] { "LeatherArmor", "LeatherCap", "LeatherBoots" }, new[] { 1, 1, 1 },
            new[] { "FilterHood", "ColdwardCloak", "KilnfeltApron", "AcidworkerApron", "GroundwireScreen" });
        static readonly Profile Scribe = new Profile("ScribeStock",
            new[] { "InkVial", "GrimoireCopy", "Codex04" }, new[] { 1, 1, 1 },
            new[] { "WardGleamGrimoire", "WateringGrimoire", "PurifyWaterGrimoire", "MendingRiteGrimoire" }, "Quillhold",
            new ProjectSupply("DryingBreezeGrimoire",
                "Without oil for the copy lamps, no drying books in the next consignment.",
                "Copy-room lamps supplied: drying joins the next consignment.",
                "Copy-room supply included: an extra drying book in each new consignment.", condition: "Quillhold.DesksLit"));
        // Heaviest rotating pair is a hearth and a grenade. The inventory
        // test measures every adjacent pair from the real catalogue.
        const int ProvisionerSpecialPounds = 16;
        const int CampBenchPounds = 22;
        static readonly Profile Provisioner = new Profile("ProvisionerStock",
            new[] { "LiquidFlask", "TonicFlask", "Waterskin", "DriedMeat", "Starapple", "Torch", "CandyCarrotSeed", "LampOil", "FieldSatchel", "TrailHutPlan", "WorkroomPlan",
                "HingedTimberDoor", "CampAwning", "CampBox" },
            // One tonic flask, not two: a liquid vessel does not stack, and a staple line is
            // filled as a single stack, so a floor of two threw and voided the whole shelf.
            new[] { 1, 1, 1, 2, 1, 1, 1, 3, 1, 1, 1, 1, 1, 1 },
            new[] { "Mushroom", "RawMeat", "EmberwheatSeed", "WaterTonic", "CampHearth", "PoisonGasGrenade" });
        static readonly string[] WeaponChoices = { "SplitHaftTokenTrinket", "Mace", "Hatchet", "LongSword", "Battleaxe", "Warhammer",
            "SteelBladeComponent", "SerratedEdgeComponent", "StunGasGrenade" };
        static readonly Profile Weaponsmith = new Profile("WeaponsmithStock",
            new[] { "Dagger", "ShortSword", "Spear", "OakHaftComponent", "LeatherBindingComponent" }, new[] { 1, 1, 1, 1, 1 }, WeaponChoices);
        static readonly Profile CinderholdSmith = new Profile("WeaponsmithStock",
            new[] { "Dagger", "ShortSword", "Spear", "IronSpikeComponent", "OakHaftComponent", "LeatherBindingComponent" }, new[] { 1, 1, 1, 2, 1, 1 },
            WeaponChoices, "Cinderhold", new ProjectSupply("SoundingRod",
                "Repair the pump or seal the seep to add rods to future consignments.",
                "Mine repairs add a sounding rod to the next lot.",
                "Mine repairs added a sounding rod.",
                site: "Pump", condition: "Cinderhold.Sealed"));
        /// <summary>
        /// Tine's inn, and nowhere else's. The gapped weir is why the inn buys fish from
        /// travellers at all (Resources/Content/Data/PlaceDemands.json); mending it ends
        /// that premium, so without this, helping the settlement only cost the player
        /// money. Mended, the inn has its own perch again and a roast one joins each new
        /// consignment — a lasting benefit in kind, not a refund of the repair. No staple
        /// lines and no choices: the inn's ordinary shelf is still its own loot table's
        /// business, and only this one addition is scheduled.
        /// </summary>
        static readonly Profile TineInn = new Profile("InnkeeperStock",
            Array.Empty<string>(), Array.Empty<int>(), Array.Empty<string>(), "Tine",
            new ProjectSupply("RoastedLakePerch",
                "The fishing weir is gapped. Patch or mend it to supply the inn with perch.",
                "The weir is catching. The inn roasts a perch with each new lot while it holds.",
                "The last lot included a roast perch. The inn gets another each day while the weir holds.", site: "Weir", worksWhilePatched: true));

        // The exchange keeps its ordinary catalogue. Only the caravan import
        // participates in the saved consignment schedule.
        static readonly RegionalSituationDefinition GantryExchange = RegionalSituations.Find("gantry-grain");
        static readonly Profile GantryCaravan = new Profile("GantryCaravanStock",
            Array.Empty<string>(), Array.Empty<int>(), Array.Empty<string>(), "Gantry",
            new ProjectSupply("PaleSalt", "",
                "Wellmeet route reopened. Pale-salt joins the next consignment.",
                "Wellmeet supply: one pale-salt in each new consignment.",
                condition: "Gantry.ManifestEntered"));

        sealed class Activity
        {
            internal int Trades, Views;
            internal bool StockBusy;
            internal long NextWorkshopAttempt;
            internal readonly List<WeakReference<BarterDeal>> Offers = new List<WeakReference<BarterDeal>>();
        }
        sealed class Lease : IDisposable
        {
            Action release;
            internal Lease(Action release) { this.release = release; }
            public void Dispose() { var action = release; release = null; action?.Invoke(); }
        }
        static readonly ConditionalWeakTable<Entity, Activity> Activities = new ConditionalWeakTable<Entity, Activity>();
        static Activity For(Entity merchant) => Activities.GetValue(merchant, _ => new Activity());

        static Profile ProfileFor(Entity merchant)
        {
            var trader = merchant?.GetPart<TraderPart>();
            if (merchant == null || trader?.ParentEntity != merchant || merchant.Parts.Count(p => p is TraderPart) != 1
                || merchant.GetProperty(TraderRestockSystem.ShopStockTableProp) != trader.StockTable) return null;
            var zone = merchant.SpatialZone;
            if (trader.StockTable == "MerchantStock" && zone?.ZoneID == GantryCompositionPlan.ZoneID
                && ReferenceEquals(RegionalSituations.Recipient(zone, GantryExchange), merchant))
                return GantryCaravan;

            var profile = trader.StockTable == Farmer.Id ? Farmer : trader.StockTable == Armorer.Id ? Armorer
                : trader.StockTable == Scribe.Id ? Scribe : trader.StockTable == Provisioner.Id ? Provisioner
                : trader.StockTable == Weaponsmith.Id ? (PlaceSiteCatalog.PlaceAt(merchant.SpatialZone?.ZoneID) == "Cinderhold" ? CinderholdSmith : Weaponsmith)
                : trader.StockTable == TineInn.Id ? TineInn : null;
            return profile != null && (profile.Place == null || PlaceSiteCatalog.PlaceAt(merchant.SpatialZone?.ZoneID) == profile.Place)
                ? profile : null;
        }
        internal static bool ManagesStaples(Entity merchant) => ProfileFor(merchant)?.Staples.Length > 0;

        internal static bool HasCounter(Entity merchant)
        {
            if (merchant == null || TradeSystem.TraderUnableToTrade(merchant, out _)
                || merchant.SpatialZone is not { } zone || !zone.GetReadOnlyEntities().Contains(merchant)
                || merchant.GetPart<TraderPart>()?.ParentEntity != merchant
                || merchant.GetPart<InventoryPart>()?.ParentEntity != merchant
                || ChoirOffering.KeepsNoShop(merchant)) return false;
            var state = merchant.GetPart<MerchantStockPart>();
            return state == null || ProfileFor(merchant) is { } profile && ValidState(state, merchant, profile);
        }

        // A preview must neither create an activity nor prune pending player offers.
        internal static bool CounterAvailable(Entity merchant)
        {
            return HasCounter(merchant) && (!Activities.TryGetValue(merchant, out var a)
                || (!a.StockBusy && a.Trades == 0 && a.Views == 0
                    && !a.Offers.Any(w => w.TryGetTarget(out var deal) && !deal.IsEmpty)));
        }

        internal static int RetailMinimum(Entity merchant, string blueprint)
        {
            var profile = ProfileFor(merchant);
            int line = profile == null ? -1 : Array.IndexOf(profile.Staples, blueprint);
            return Math.Max(line < 0 ? 0 : profile.Floors[line], PlaceConsequences.LocalMinimum(merchant, blueprint));
        }

        /// <summary>
        /// Every authored staple line, as (stock table, blueprint, floor). Public so a
        /// test can hold the authored content to what the consignment can actually build:
        /// a line is filled as one stack, so a floor above one needs a stackable good.
        /// Asking for two of something unstackable voided the whole shelf silently.
        /// </summary>
        public static IEnumerable<(string Profile, string Blueprint, int Floor)> AuthoredStapleLines()
        {
            foreach (var profile in new[] { Farmer, Armorer, Scribe, Provisioner, Weaponsmith, CinderholdSmith, GantryCaravan, TineInn })
                for (int n = 0; n < profile.Staples.Length; n++)
                    yield return (profile.Id, profile.Staples[n], profile.Floors[n]);
        }
        static bool Valid(Entity merchant, Zone zone, Profile profile)
        {
            var pack = merchant?.GetPart<InventoryPart>();
            return profile != null && ProfileFor(merchant) == profile && zone != null && merchant.SpatialZone == zone
                && zone.GetReadOnlyEntities().Contains(merchant) && merchant.HasTag("Creature")
                && pack?.ParentEntity == merchant && merchant.Parts.Count(p => p is InventoryPart) == 1
                && !string.IsNullOrEmpty(merchant.ID) && merchant.GetIntProperty(TradeSystem.CURRENCY_PROP, -1) >= 0
                && !TradeSystem.TraderUnableToTrade(merchant, out _);
        }
        static bool ValidState(MerchantStockPart state, Entity merchant, Profile profile) => state == null
            || state.ParentEntity == merchant && state.ProfileId == profile.Id && state.Generation >= 0
            && state.LastSpecialTick >= 0 && state.LastStapleTick >= 0 && state.Specials != null && state.SpecialKeys != null
            && state.Specials.Count <= 3 && state.Specials.Count == state.SpecialKeys.Count
            && state.Specials.All(e => e != null) && state.Specials.Distinct().Count() == state.Specials.Count
            && state.SpecialKeys.All(k => k == null || k.Length <= 16384);

        // A projection fingerprint grants only consignment withdrawal permission.
        // It never grants stacking, crafting or generic item serialization permission.
        internal static string Key(Entity owner, Entity item) => LotKey(owner, item, null);
        internal static string LotKey(Entity owner, Entity item, CommercialLotPart reservation)
        {
            if (item == null || CompanionLoans.Borrowed(item) || item.HasTag("NoTrade") || item.GetPart<CommercePart>()?.Value <= 0
                || item.GetPart<CommercePart>() == null || item.GetStatValue("Hitpoints", 1) <= 0) return null;
            return InventoryItemGroups.CaptureMerchantIdentity(owner, new InventoryScreenData.ItemDisplay
            { Item = item, Name = item.GetDisplayName(), Category = "", State = "", StackCount = BarterDeal.Units(item) }, reservation);
        }
        public static bool IsSpecial(Entity merchant, Entity item)
        {
            var state = merchant?.GetPart<MerchantStockPart>();
            return item != null && state?.Specials != null && state.Specials.Count <= 3
                && state.Specials.Contains(item) && merchant.GetPart<InventoryPart>()?.Objects.Contains(item) == true
                && item.GetPart<PhysicsPart>()?.InInventory == merchant;
        }

        // A special can outlive its trip to the shop. Only describe an intact
        // member of this lot. Today's stock for the next blade can be different,
        // and the finished item has no record of who supplied the ingredients.
        internal static string WorkshopNote(Entity merchant, Entity item)
        {
            if (item?.BlueprintName is not ("LongSword" or "SoundingRod") || !IsSpecial(merchant, item)) return null;
            var profile = ProfileFor(merchant);
            var rack = merchant.GetPart<MerchantStockPart>();
            if (!HasWeaponWorkshop(profile) || !ValidState(rack, merchant, profile)) return null;
            if (!IntactSpecial(merchant, rack, item)) return null;
            if (item.BlueprintName == "SoundingRod")
                return profile == CinderholdSmith && rack.BonusApplied ? "Extra stock from mine repairs" : null;
            return FinishedQuench(item) is { } material ? "Quenched with " + material.Name : null;
        }

        static bool IntactSpecial(Entity merchant, MerchantStockPart rack, Entity item)
        {
            string key = rack.SpecialKeys[rack.Specials.IndexOf(item)];
            return !string.IsNullOrEmpty(key) && Key(merchant, item) == key;
        }

        static WorkshopQuenchStock.Material FinishedQuench(Entity item)
        {
            if (item.GetPart<WeaponTemperPart>() is not { TemperCount: 1, AppliedSpecsRaw: { Length: > 0 } spec }
                || spec.Contains(';') || item.GetPart<MeleeWeaponPart>()?.OnHitEffectsRaw != spec) return null;
            foreach (var ingredient in WorkshopQuenchStock.Supported)
                if (spec.StartsWith(ingredient.Effect + ",", StringComparison.Ordinal))
                    return ingredient;
            return null;
        }

        // Both the opening conversation and the counter must follow the actual
        // goods. The next input on the bench may be a different material.
        static (WorkshopQuenchStock.Material blade, string rod) OnRack(Entity smith)
        {
            var rack = smith.GetPart<MerchantStockPart>();
            if (rack == null || !ValidState(rack, smith, CinderholdSmith)) return default;
            WorkshopQuenchStock.Material blade = null;
            string rod = null;
            foreach (var item in rack.Specials)
            {
                if (item.BlueprintName is not ("LongSword" or "SoundingRod") || !IsSpecial(smith, item)
                    || !TradeSystem.AllowsTraderItem(smith, item, fromTrader: true) || EarnedStockPart.Committed(smith, item)
                    || !IntactSpecial(smith, rack, item)) continue;
                if (item.BlueprintName == "LongSword") blade = FinishedQuench(item);
                else if (rack.BonusApplied)
                {
                    var receipt = smith.GetProperty(MineReceipt);
                    rod = receipt == "pump/" + item.ID ? "Pump repairs brought in a sounding rod."
                        : receipt == "seep/" + item.ID ? "Sealing the seep brought in a sounding rod."
                        : receipt == "both/" + item.ID ? "Pump and seep work brought in a sounding rod."
                        : CinderholdSmith.Project.Included;
                }
            }
            return (blade, rod);
        }

        internal static bool ProtectsMerge(Entity owner, Entity first, Entity second) =>
            IsSpecial(owner, first) || IsSpecial(owner, second)
            || EarnedStockPart.Committed(owner, first) || EarnedStockPart.Committed(owner, second);
        public static IDisposable BeginView(Entity merchant)
        {
            if (merchant == null) return new Lease(null);
            var activity = For(merchant); activity.Views++; return new Lease(() => activity.Views--);
        }
        internal static void TrackOffer(BarterDeal deal)
        {
            ForgetOffer(deal);
            if (deal?.Trader != null && !deal.IsEmpty) For(deal.Trader).Offers.Add(new WeakReference<BarterDeal>(deal));
        }
        public static void ForgetOffer(BarterDeal deal)
        {
            if (deal?.Trader == null || !Activities.TryGetValue(deal.Trader, out var activity)) return;
            activity.Offers.RemoveAll(w => !w.TryGetTarget(out var current) || ReferenceEquals(current, deal));
        }
        static bool HasOffer(Activity activity)
        {
            activity.Offers.RemoveAll(w => !w.TryGetTarget(out var deal) || deal.IsEmpty);
            return activity.Offers.Count != 0;
        }
        internal static bool EnterTrade(Entity merchant, InventoryTransaction transaction)
        {
            var activity = For(merchant); if (activity.StockBusy) return false;
            activity.Trades++;
            var lease = new Lease(() => activity.Trades--);
            transaction.Do(null, lease.Dispose); transaction.AfterCommit(lease.Dispose); return true;
        }
        internal static void ReleaseForTransfer(Entity merchant, Entity item, InventoryTransaction transaction)
        {
            var state = merchant?.GetPart<MerchantStockPart>();
            var members = state?.Specials; var keys = state?.SpecialKeys;
            if (members == null || keys == null || members.Count != keys.Count || members.Count > 3) return;
            int index = members.IndexOf(item); if (index < 0) return;
            string key = keys[index];
            transaction.Do(() => { members.RemoveAt(index); keys.RemoveAt(index); }, () =>
            {
                // Restore only this transfer's membership, preserving independent trades.
                if (state.Specials != members || state.SpecialKeys != keys || members.Contains(item)) return;
                int at = Math.Min(index, members.Count); members.Insert(at, item); keys.Insert(at, key);
            });
        }
        static bool ProjectBonus(Profile profile, Zone zone, int tick)
        {
            var (condition, site) = ProjectSources(profile, zone, tick);
            return condition || site;
        }

        static (bool condition, bool site) ProjectSources(Profile profile, Zone zone, int tick)
        {
            var project = profile.Project;
            // Copies of the same town can belong to different worlds. Never
            // credit a detached smith with repairs in the active save.
            var world = WorldLocationContext.For(zone);
            var manager = profile == GantryCaravan || profile == CinderholdSmith && world != null
                ? world?.SettlementManager : SettlementManager.Current;
            if (project == null || zone == null || manager == null) return default;
            bool condition = project.Condition != null && manager.HasExistingCondition(zone.ZoneID, project.Condition);
            bool working = project.Site != null && manager.TryGetExistingSite(zone.ZoneID, project.Site, out var site)
                && (site.Stage == RepairStage.StableRepair || site.Stage == RepairStage.ImprovedWithCaretaker
                    || project.WorksWhilePatched && site.Stage == RepairStage.TemporarilyPurified && site.RelapseAtTurn > tick);
            return (condition, working);
        }

        // A sealed seep and a repaired pump each suffice. Capture the cause
        // after factory callbacks, in the same transaction as the new rack.
        // Older lots have only BonusApplied and get no inferred history.
        const string MineReceipt = "Cinderhold.RodSupply";
        static void StageMineReceipt(InventoryTransaction tx, Entity merchant, Zone zone, int tick, Entity rod)
        {
            bool had = merchant.Properties.TryGetValue(MineReceipt, out var previous);
            tx.ApplyAtCommit(() =>
            {
                if (rod == null) { merchant.Properties.Remove(MineReceipt); return; }
                var (seep, pump) = ProjectSources(CinderholdSmith, zone, tick);
                if (seep || pump)
                    merchant.Properties[MineReceipt] = (seep && pump ? "both/" : seep ? "seep/" : "pump/") + rod.ID;
                else merchant.Properties.Remove(MineReceipt);
            }, () =>
            {
                if (had) merchant.Properties[MineReceipt] = previous;
                else merchant.Properties.Remove(MineReceipt);
            });
        }

        internal static uint StableHash(string value)
        { uint h = 2166136261; foreach (char c in value) { h = unchecked((h ^ c) * 16777619); } return h; }
        static string[] Selection(Profile profile, Entity merchant, int generation, bool bonus)
        {
            var result = new List<string>(3);
            if (profile.Choices.Length > 0)
            {
                var origin = merchant.GetProperty(TraderRestockSystem.StockOrigin);
                var key = (origin == null ? merchant.ID : origin + ":rotation") + ":" + profile.Id;
                int start = (int)((StableHash(key) + (ulong)generation) % (ulong)profile.Choices.Length);
                result.Add(profile.Choices[start]);
                result.Add(profile.Choices[(start + 1) % profile.Choices.Length]);
            }
            if (bonus) result.Add(profile.Project.Item);
            return result.ToArray();
        }
        static bool HasWeaponWorkshop(Profile profile) => profile == Weaponsmith || profile == CinderholdSmith;

        /// <summary>
        /// The unit of quenching stock this workshop would put into its next lot, or null.
        /// <see cref="WorkshopQuenchStock.Supported"/> is walked in its own order, so a
        /// shelf holding both materials spends the fire first and the readout can say so
        /// before the traveller pays for the sword in the case.
        /// </summary>
        static Entity WorkshopQuench(Entity merchant, bool physicalForge = false)
        {
            var pack = merchant.GetPart<InventoryPart>();
            if (pack == null) return null;
            foreach (var material in WorkshopQuenchStock.Supported)
                foreach (var item in pack.Objects)
                    if (item?.BlueprintName == material.Blueprint && CanUseQuenchStock(merchant, item)
                        && (physicalForge || !CommercialOrderPart.RequiresForge(item)))
                        return item;
            return null;
        }

        internal static bool CanUseQuenchStock(Entity merchant, Entity item) =>
            WorkshopQuenchStock.MaterialOf(item) != null && (CanSpendWorkshopUnit(merchant, item)
                || CommercialOrderPart.RequiresForge(item) && Key(merchant, item) != null
                    && !item.HasPart<LocalPorterReservationPart>() && !item.HasPart<CommercialLotPart>());

        static bool CanSpendWorkshopUnit(Entity merchant, Entity item) => !LocalPorterReservationPart.Blocks(item)
            && merchant?.GetPart<InventoryPart>()?.CanConsumeOne(item) == true && Key(merchant, item) != null;

        // The carrier's contract is for quench reagents. A counter sale or a local
        // supply request can put ore on the same shelf without changing that contract.
        static Entity NextWorkshopInput(Entity merchant, bool physicalForge = false)
        {
            var quench = WorkshopQuench(merchant, physicalForge);
            if (quench != null || WorkshopQuenchStock.InTransit(merchant) > 0) return quench;
            return merchant.GetPart<InventoryPart>()?.Objects.FirstOrDefault(item =>
                item?.BlueprintName == "ChoirIron" && item.GetPart<MineralPreparationPart>()?.ParentEntity == item
                && CanSpendWorkshopUnit(merchant, item));
        }

        static bool WorkSpecialBlade(Entity blade, Entity stock)
        {
            var melee = blade.GetPart<MeleeWeaponPart>();
            if (melee?.GetType() != typeof(MeleeWeaponPart) || melee.BaseDamage != "1d8" || melee.PenBonus != 2
                || melee.HitBonus != 0 || melee.Stat != "Strength" || melee.Attributes != "Cutting LongBlades"
                || melee.OnHitEffectsRaw != "" || melee.EmitGasOnHitRaw != "") return false;
            if (stock.BlueprintName == "ChoirIron")
                return !blade.HasPart<WeaponTemperPart>() && ItemEnhancing.CountEnhancements(blade) == 0
                    && new ChoirIronTinkerModification().ApplyToUnequipped(blade);
            if (WorkshopQuenchStock.MaterialOf(stock) is not { } material) return false;
            var brew = WorkshopQuenchStock.Resolve(stock.GetPart<ReagentPart>());
            return WorkshopQuenchStock.Quenches(brew, material) && WeaponTemperingService.TryTemperPreparedBlade(blade, brew);
        }
        static long UsableUnits(Entity merchant, string blueprint, string key)
        {
            long count = 0;
            foreach (var item in merchant.GetPart<InventoryPart>().Objects)
                if (item?.BlueprintName == blueprint && key != null && Key(merchant, item) == key) count += BarterDeal.Units(item);
            return count;
        }
        static IEnumerable<Entity> RetiringSpecials(Entity merchant, Profile profile, MerchantStockPart state)
        {
            if (state == null) yield break;
            for (int n = 0; n < state.Specials.Count; n++)
            {
                var item = state.Specials[n];
                // A promoted staple must stay on the shelf. Removing it would
                // erase the very floor counted during replenishment.
                if (!profile.Staples.Contains(item.BlueprintName) && !string.IsNullOrEmpty(state.SpecialKeys[n])
                    && BarterDeal.Units(item) == 1 && Key(merchant, item) == state.SpecialKeys[n])
                    yield return item;
            }
        }

        static bool FreshFixture(Entity item, string kind, int pounds, int value)
            => item.GetPart<PackableFixturePart>() is { SetTick: -1, PlacementSerial: 0, CampName: "" } kit
                && kit.Kind == kind && item.HasTag("Item") && item.HasPart<ExaminablePart>()
                && item.GetPart<PhysicsPart>() is { Takeable: true, Solid: false } body && body.Weight == pounds
                && item.GetPart<CommercePart>()?.Value == value && !item.HasPart<StackerPart>()
                && !item.HasPart<StorageLabelPart>() && !item.HasPart<InstallablePart>() && !item.HasPart<InstallationMarkerPart>();

        static bool SoundWood(Entity item, int hp, int hardness)
            => item.GetPart<DestructiblePart>() is { Gone: false, Indestructible: false } wood
                && wood.MaxHP == hp && wood.HP == hp && wood.Hardness == hardness
                && item.GetPart<MaterialPart>()?.MaterialID == "Wood" && item.GetPart<ThermalPart>()?.Temperature == 25;

        // Only standardized new pieces can share a counter row. A used wall
        // has a history even when it would work just as well for building.
        internal static string PanelKey(Entity owner, Entity item)
            => item?.BlueprintName == "TimberWallPanel" && !string.IsNullOrEmpty(item.ID)
                && ValidFreshPayload(item) && LooseStock.IsFree(item) && !IsSpecial(owner, item)
                ? Key(owner, item) : null;

        // The drawing may select only new, individually tradable fixtures.
        // A box needs separate shell and custody checks. Ordinary loose
        // stock excludes containers altogether.
        internal static string OrderPieceKey(Entity owner, Entity item)
        {
            if (item?.BlueprintName == "TimberWallPanel") return PanelKey(owner, item);
            if (item?.BlueprintName is not ("HingedTimberDoor" or "CampBox" or "CampAwning" or "CampBench")
                || string.IsNullOrEmpty(item.ID) || !ValidFreshPayload(item) || IsSpecial(owner, item)
                || (item.BlueprintName == "CampBox" ? !LooseStock.IsUnclaimed(item) : !LooseStock.IsFree(item))
                || item.BlueprintName == "CampAwning" && !item.GetPart<ShadePart>().IntactCanopy())
                return null;
            return Key(owner, item);
        }

        // Fresh supply must retain the catalogue's intended use/content. A
        // post-creation callback must not redefine the baseline sample itself.
        // Resident altered goods remain intact and are compared by their key.
        internal static bool ValidFreshPayload(Entity item)
        {
            if (item.BlueprintName == "PaleSalt")
                return item.GetPart<MineralPreparationPart>() != null
                    && item.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 1 }
                    && item.GetPart<CommercePart>()?.Value == 12
                    && item.HasTag("Mineral") && item.HasTag("TradeSalt");
            if (item.BlueprintName is "TrailHutPlan" or "WorkroomPlan")
                return item.GetPart<ShelterPlanPart>() is {} drawing && string.IsNullOrEmpty(drawing.Sketch)
                    && item.HasTag("Item") && item.HasPart<ExaminablePart>()
                    && !item.HasPart<StackerPart>() && item.GetPart<CommercePart>()?.Value == 2
                    && item.GetPart<PhysicsPart>() is { Takeable: true, Solid: false, Weight: 0 };
            if (item.BlueprintName == "TimberWallPanel")
                return FreshFixture(item, CampKinds.Wall, 1, 3) && SoundWood(item, 12, 0);
            if (item.BlueprintName == "HingedTimberDoor")
                return FreshFixture(item, CampKinds.Door, 2, 9) && SoundWood(item, 12, 0);
            if (item.BlueprintName == "CampBench")
                return FreshFixture(item, CampKinds.Bench, CampBenchPounds, 120) && item.GetPart<ForgePart>()?.GetType() == typeof(ForgePart)
                    && !item.HasEffect<BrokenEffect>();
            if (item.BlueprintName == "CampAwning")
                return FreshFixture(item, CampKinds.Awning, 16, 70) && item.GetPart<ShadePart>()?.Radius == 1;
            if (item.BlueprintName == "CampBox")
                return FreshFixture(item, CampKinds.Box, 12, 40) && SoundWood(item, 14, 1)
                    && InventoryItemGroups.IsEmptyMerchantStorage(item);
            if (item.BlueprintName == "FieldSatchel")
                return InventoryItemGroups.IsEmptyMerchantStorage(item)
                    && item.GetPart<PhysicsPart>()?.GetType() == typeof(PhysicsPart) && item.GetPart<PhysicsPart>().Weight == 1
                    && item.GetPart<CommercePart>()?.GetType() == typeof(CommercePart) && item.GetPart<CommercePart>().Value == 8
                    && item.GetPart<StorageLabelPart>() == null;
            if (item.BlueprintName == "SoundingRod")
            {
                var rod = item.GetPart<SoundingRodPart>();
                return rod?.GetType() == typeof(SoundingRodPart) && rod.LastReading == ""
                    && rod.LastTick == -1 && rod.Log != null && rod.Log.Count == 0;
            }
            if (item.BlueprintName == "Dagger" || item.BlueprintName == "ShortSword" || item.BlueprintName == "Spear")
            {
                var weapon = item.GetPart<MeleeWeaponPart>();
                bool dagger = item.BlueprintName == "Dagger", spear = item.BlueprintName == "Spear";
                return weapon?.GetType() == typeof(MeleeWeaponPart)
                    && weapon.BaseDamage == (dagger ? "1d4" : spear ? "1d6+1" : "1d6")
                    && weapon.PenBonus == (spear ? 2 : 1) && weapon.HitBonus == 0
                    && weapon.MaxStrengthBonus == (dagger ? 3 : -1) && weapon.Stat == "Strength"
                    && weapon.Attributes == (spear || dagger ? "Piercing" : "Cutting LongBlades")
                    && weapon.OnHitEffectsRaw == "" && weapon.EmitGasOnHitRaw == "";
            }
            if (item.BlueprintName == "IronSpikeComponent" || item.BlueprintName == "OakHaftComponent" || item.BlueprintName == "LeatherBindingComponent")
            {
                // These promised repair inputs also remain real forging parts.
                // A factory callback cannot redefine their canonical baseline.
                var part = item.GetPart<WeaponComponentPart>();
                bool spike = item.BlueprintName == "IronSpikeComponent", haft = item.BlueprintName == "OakHaftComponent";
                return part?.GetType() == typeof(WeaponComponentPart)
                    && part.Slot == (spike ? "Blade" : haft ? "Haft" : "Binding")
                    && part.BaseDamage == (spike ? "1d4" : "") && part.PenBonus == (spike ? 1 : 0)
                    && part.HitBonus == (!spike && !haft ? 1 : 0) && part.MaxStrengthBonus == (haft ? 3 : -1)
                    && part.Attributes == (spike ? "Piercing" : "") && part.OnHitEffectSpec == ""
                    && part.NameFragment == (spike ? "iron spike" : haft ? "oak-hafted" : "leather-bound");
            }
            if (item.BlueprintName == "InkVial")
            {
                var ink = item.GetPart<InkVialPart>();
                return ink?.GetType() == typeof(InkVialPart) && ink.InkAmount == 25;
            }
            if (item.BlueprintName == "Codex04")
            {
                var document = item.GetPart<ReadableDocumentPart>();
                return document?.GetType() == typeof(ReadableDocumentPart) && document.DocumentId == "codex-04";
            }
            if (item.BlueprintName == "LampOil")
            {
                var reagent = item.GetPart<ReagentPart>();
                return reagent?.GetType() == typeof(ReagentPart) && reagent.PropertiesRaw == "combustible:3, viscous:1"
                    && reagent.FlavorText == "Slow, greasy, eager to burn. (combustible, viscous)";
            }
            if (item.BlueprintName == "CampHearth")
            {
                var kit = item.GetPart<PackableFixturePart>(); var fuel = item.GetPart<FuelPart>();
                var heat = item.GetPart<ThermalPart>(); var light = item.GetPart<LightSourcePart>();
                var fire = item.GetPart<CampfirePart>();
                return kit?.Kind == CampKinds.Hearth && kit.SetTick == -1 && kit.CampName == ""
                    && !item.HasPart<InstallablePart>() && fuel?.FuelMass == 0 && fuel.MaxFuel == 30
                    && fuel.BurnRate == 0.25f && item.HasPart<HearthGlowPart>() && item.HasPart<HearthRestPart>()
                    && heat?.Temperature == 25 && light != null && !light.Enabled
                    && fire != null && fire.FiniteCooking && !fire.AllowRest;
            }
            if (item.BlueprintName == "PoisonGasGrenade" || item.BlueprintName == "StunGasGrenade")
            {
                var gas = item.GetPart<GasGrenadePart>();
                return gas?.GetType() == typeof(GasGrenadePart)
                    && gas.GasId == (item.BlueprintName == "PoisonGasGrenade" ? "poison-vapor" : "stun-vapor") && gas.Density == 20
                    && gas.Level == 1 && gas.SightCloud == "" && gas.SightCloudTurns == 0;
            }
            return true;
        }
        static bool AddStaple(InventoryPart pack, Entity item, string key)
        {
            // Use ordinary stacking only where every potential recipient has the
            // same audited base payload. Modified/unknown sold goods stay separate.
            foreach (var existing in pack.Objects)
                if (existing?.GetPart<StackerPart>()?.CanStackWith(item) == true && Key(pack.ParentEntity, existing) != key)
                    return pack.AddRetrievedObject(item);
            return pack.AddObject(item);
        }

        // The Cinderhold work counter is two squares from its forge. Only a fixed,
        // ready forge in the same unobstructed work area supports local production.
        static Entity CounterForge(Entity smith, Zone zone)
        {
            var at = zone?.GetEntityCell(smith);
            if (at == null || smith.HasEffect<SittingEffect>()) return null;
            for (int x = at.X - 2; x <= at.X + 2; x++)
            for (int y = at.Y - 2; y <= at.Y + 2; y++)
            {
                var cell = zone.GetCell(x, y);
                if (cell == null) continue;
                foreach (var station in cell.Objects)
                    if (station.HasPart<ForgePart>() && !FieldWorkRigRules.IsRig(station)
                        && station.GetPart<PhysicsPart>() is { Takeable: false }
                        && StationReadiness.Evaluate(station, zone, "forge", out _)
                        && AIHelpers.HasLineOfSight(zone, at.X, at.Y, x, y)) return station;
            }
            return null;
        }

        // A local shift and an existing standing order use the same saved lot.
        // The order only calls for spending quench stock to make room for a pickup.
        internal static bool WorkDueLot(Entity smith, Zone zone, int tick, bool atCounter)
        {
            if (smith == null || zone == null) return false;
            var state = smith.GetPart<MerchantStockPart>();
            if (state != null && (long)tick - state.LastSpecialTick < WorldClock.DayLengthTicks) return false;
            if (atCounter && smith.HasEffect<SittingEffect>() || !HasWeaponWorkshop(ProfileFor(smith))) return false;
            var activity = For(smith);
            if (activity.StockBusy || activity.Trades > 0 || activity.Views > 0 || HasOffer(activity)
                || atCounter && tick < activity.NextWorkshopAttempt) return false;
            var workCell = zone.GetEntityCell(smith);
            var forge = atCounter ? CounterForge(smith, zone) : null;
            if (atCounter && forge == null || (atCounter ? NextWorkshopInput(smith, true) : WorkshopQuench(smith)) == null) return false;
            bool CanWork()
            {
                var world = WorldLocationContext.For(zone);
                return (world == null || world.ActiveZone == zone && world.Factory == TraderRestockSystem.Factory)
                    && (!atCounter || zone.GetEntityCell(smith) == workCell && CounterForge(smith, zone) == forge)
                    && LocalPorterPart.CanDoLocalWork(smith, zone);
            }
            if (!CanWork()) return false;
            if (!Reconcile(smith, zone, tick, CanWork, atCounter))
            {
                // A full or otherwise unavailable shelf can be tried again shortly.
                if (atCounter) activity.NextWorkshopAttempt = (long)tick + 50;
                return false;
            }
            if (smith.GetPart<RenderPart>()?.Visible == true && CellStatusReadout.IsDisclosedCell(zone, zone.GetEntityCell(smith))
                && (atCounter || CounterForge(smith, zone) != null))
            {
                var blade = smith.GetPart<MerchantStockPart>().Specials.FirstOrDefault(item =>
                    item.HasPart<WeaponTemperPart>() || item.HasPart<EnhancementChoirIron>());
                if (blade != null) MessageLog.Add($"{smith.GetDisplayName()} finishes a {blade.GetDisplayName()} for the shop.");
            }
            return true;
        }

        /// <summary>One missed window creates at most one lot, whether checked
        /// by arrival, opening trade, or the working shop's scheduled pickup.</summary>
        public static bool Reconcile(Entity merchant, Zone zone, int tick) => Reconcile(merchant, zone, tick, null);

        static bool Reconcile(Entity merchant, Zone zone, int tick, Func<bool> canWork, bool physicalForge = false)
        {
            var profile = ProfileFor(merchant); var factory = TraderRestockSystem.Factory;
            if (tick < 0 || factory == null || !Valid(merchant, zone, profile)) return false;
            var activity = For(merchant);
            if (activity.StockBusy || activity.Trades > 0 || activity.Views > 0 || HasOffer(activity)) return false;
            var state = merchant.GetPart<MerchantStockPart>();
            if (merchant.Parts.Count(p => p is MerchantStockPart) > 1 || !ValidState(state, merchant, profile)) return false;
            bool staplesDue = state == null || profile.Staples.Length > 0
                && (long)tick - state.LastStapleTick > TraderRestockSystem.RestockIntervalTurns;
            bool specialDue = state == null || (long)tick - state.LastSpecialTick >= WorldClock.DayLengthTicks;
            if (specialDue && !physicalForge && HasWeaponWorkshop(profile) && NextWorkshopInput(merchant) == null
                && WorkshopQuench(merchant, true) != null) specialDue = false;
            if (!staplesDue && !specialDue || specialDue && state?.Generation == int.MaxValue) return false;
            var pack = merchant.GetPart<InventoryPart>();
            var transaction = new InventoryTransaction();
            activity.StockBusy = true;
            try
            {
                if (!transaction.TryClaim(merchant, merchant, "MerchantConsignment")) return false;
                var workshopInput = specialDue && HasWeaponWorkshop(profile) ? NextWorkshopInput(merchant, physicalForge) : null;
                string inputId = workshopInput?.ID;
                string inputKey = workshopInput == null ? null : Key(merchant, workshopInput);
                int inputUnits = workshopInput == null ? 0 : BarterDeal.Units(workshopInput);
                var expected = state == null ? null : new StateReceipt(state);
                var products = new List<Entity>(); var newSpecials = new List<Entity>(); var newKeys = new List<string>();
                var productKeys = new Dictionary<Entity, string>(); var productCounts = new Dictionary<Entity, int>();
                var productIds = new Dictionary<Entity, string>();
                var stapleKeys = new string[profile.Staples.Length]; var heldUnits = new long[profile.Staples.Length];
                var suppliedUnits = new int[profile.Staples.Length];
                // A private staging owner makes the existing audited inventory key usable
                // before any real shelf mutation. It is never registered in a world/save.
                var staging = new Entity(); var stagedPack = new InventoryPart { MaxWeight = -1 }; staging.AddPart(stagedPack);
                Func<string, Entity> create = bp =>
                {
                    if (!factory.Blueprints.ContainsKey(bp)) throw new InvalidOperationException("Missing consignment good.");
                    var item = factory.CreateEntity(bp);
                    var physics = item?.GetPart<PhysicsPart>();
                    if (item == null || item.BlueprintName != bp || !ValidFreshPayload(item) || string.IsNullOrEmpty(item.ID)
                        || item.ID == merchant.ID || pack.Objects.Concat(stagedPack.Objects).Any(i => i?.ID == item.ID)
                        || zone.GetReadOnlyEntities().Any(i => i?.ID == item.ID)
                        || BarterDeal.Units(item) != 1 || item.SpatialZone != null || physics?.ParentEntity != item
                        || item.Parts.Any(p => p?.ParentEntity != item) || physics.InInventory != null || physics.Equipped != null
                        || !stagedPack.AddRetrievedObject(item) || Key(staging, item) == null)
                        throw new InvalidOperationException("Unsupported consignment payload.");
                    return item;
                };
                if (staplesDue)
                    for (int n = 0; n < profile.Staples.Length; n++)
                    {
                        var sample = create(profile.Staples[n]); string sampleKey = Key(staging, sample);
                        long held = UsableUnits(merchant, profile.Staples[n], sampleKey);
                        stapleKeys[n] = sampleKey; heldUnits[n] = held;
                        int missing = (int)Math.Max(0, profile.Floors[n] - held);
                        if (missing == 0 || EarnedStockPart.Supplies(merchant,profile.Staples[n])) continue;
                        var stack = sample.GetPart<StackerPart>();
                        if (missing > 1 && (stack == null || stack.MaxStack < missing)) throw new InvalidOperationException("Invalid staple stack.");
                        if (stack != null) stack.StackCount = missing;
                        products.Add(sample); productKeys.Add(sample, Key(staging, sample)); productCounts.Add(sample, missing);
                        productIds.Add(sample, sample.ID); suppliedUnits[n] = missing;
                    }
                int generation = state == null ? 0 : state.Generation + (specialDue ? 1 : 0);
                bool bonus = specialDue && ProjectBonus(profile, zone, tick);
                string[] selected = specialDue ? Selection(profile, merchant, generation, bonus) : null;
                int workedSlot = -1;
                if (workshopInput != null)
                {
                    workedSlot = Array.IndexOf(selected, "LongSword");
                    if (workedSlot < 0) { workedSlot = 1; selected[workedSlot] = "LongSword"; }
                }
                if (specialDue)
                    for (int n = 0; n < selected.Length; n++)
                    {
                        var item = create(selected[n]);
                        if (n == workedSlot && !WorkSpecialBlade(item, workshopInput)) return false;
                        string key = Key(staging, item);
                        if (key == null) return false;
                        products.Add(item); newSpecials.Add(item); newKeys.Add(key);
                        productKeys.Add(item, key); productCounts.Add(item, 1); productIds.Add(item, item.ID);
                    }
                // A wall is never a stack. Fill spare space after ordinary goods,
                // with at most one hut's worth of distinct new pieces on hand.
                var panels = new List<Entity>();
                string panelKey = null;
                Entity suppliedBench = null;
                string benchKey = null;
                int heldPanels = 0, heldBenches = 0;
                int CountBenches() => pack.Objects.Count(i => i.BlueprintName == "CampBench" && OrderPieceKey(merchant, i) == benchKey);
                int CountPanels() => pack.Objects.Count(i => PanelKey(merchant, i) == panelKey);
                if (staplesDue && profile == Provisioner)
                {
                    int target = ShelterPlanPart.WallCount;
                    long room = pack.MaxWeight < 0 ? long.MaxValue : (long)pack.MaxWeight - pack.GetCarriedWeight()
                        + RetiringSpecials(merchant, profile, state).Sum(i => (long)InventoryPart.GetItemWeight(i))
                        - products.Take(products.Count - newSpecials.Count).Sum(i => (long)InventoryPart.GetItemWeight(i))
                        - ProvisionerSpecialPounds;
                    if (room > 0)
                    {
                        var example = create("TimberWallPanel");
                        panelKey = PanelKey(staging, example);
                        if (panelKey == null) return false;
                        heldPanels = CountPanels();
                        int requested = (int)Math.Min(target - heldPanels, room);
                        for (int n = 0; n < requested; n++)
                        {
                            var piece = n == 0 ? example : create(example.BlueprintName);
                            if (PanelKey(staging, piece) != panelKey) return false;
                            panels.Add(piece);
                            productKeys.Add(piece, panelKey); productCounts.Add(piece, 1); productIds.Add(piece, piece.ID);
                        }
                        products.InsertRange(products.Count - newSpecials.Count, panels);

                        // A workshop is optional. Never displace hut panels, staples or
                        // the heaviest rotating pair to make space for a bench.
                        if (room - panels.Count >= CampBenchPounds)
                        {
                            var bench = create("CampBench");
                            benchKey = OrderPieceKey(staging, bench);
                            if (benchKey == null) return false;
                            heldBenches = CountBenches();
                            if (heldBenches == 0)
                            {
                                suppliedBench = bench;
                                products.Insert(products.Count - newSpecials.Count, bench);
                                productKeys.Add(bench, benchKey); productCounts.Add(bench, 1); productIds.Add(bench, bench.ID);
                            }
                        }
                    }
                }
                // Factory callbacks may have changed independent state. Preserve that
                // work and refuse this update before touching any shelf or timestamp.
                if (!Valid(merchant, zone, profile) || TraderRestockSystem.Factory != factory
                    || merchant.GetPart<InventoryPart>() != pack || merchant.GetPart<MerchantStockPart>() != state
                    || activity.Views > 0 || activity.Trades > 0 || HasOffer(activity)
                    || specialDue && HasWeaponWorkshop(profile) && NextWorkshopInput(merchant, physicalForge) != workshopInput
                    || workshopInput != null && (workshopInput.ID != inputId || Key(merchant, workshopInput) != inputKey || BarterDeal.Units(workshopInput) != inputUnits)
                    || specialDue && ProjectBonus(profile, zone, tick) != bonus
                    || staplesDue && Enumerable.Range(0, profile.Staples.Length).Any(n => UsableUnits(merchant, profile.Staples[n], stapleKeys[n]) != heldUnits[n])
                    || panelKey != null && CountPanels() != heldPanels
                    || benchKey != null && CountBenches() != heldBenches
                    || products.Any(i => i.ID != productIds[i] || BarterDeal.Units(i) != productCounts[i] || Key(staging, i) != productKeys[i])
                    || expected != null && !expected.Matches(state)) return false;
                var retire = specialDue ? RetiringSpecials(merchant, profile, state).ToList() : new List<Entity>();
                foreach (var item in retire.Concat(products))
                    if (!transaction.TryClaim(item, merchant, "MerchantConsignment")) return false;
                if (workshopInput != null && !transaction.TryClaim(workshopInput, merchant, "MerchantConsignment")) return false;
                var delivered = CommercialOrderPart.Unspent(merchant, workshopInput);
                if (delivered != null && !delivered.TryStageUse(tick,
                    physicalForge ? "forge" : canWork != null ? "pickup" : "counter", transaction)) return false;
                var receipt = InventoryTransferSnapshot.Capture(pack, products.ToArray());
                transaction.Do(null, receipt.Restore);
                if (!receipt.Apply(() =>
                {
                    foreach (var item in retire) if (!pack.RemoveObject(item)) return false;
                    if (workshopInput != null && !pack.TryStageConsumeOne(workshopInput, transaction)) return false;
                    foreach (var item in products)
                    {
                        if (!stagedPack.RemoveObject(item)) return false;
                        if (newSpecials.Contains(item) ? !pack.AddRetrievedObject(item) : !AddStaple(pack, item, productKeys[item])) return false;
                    }
                    return true;
                }) || !receipt.ClaimChanges(transaction, merchant, "MerchantConsignment")) return false;
                var installed = state ?? new MerchantStockPart { ProfileId = profile.Id };
                var metadata = state == null ? null : new StateReceipt(state);
                transaction.Do(() =>
                {
                    if (state == null) merchant.AddPart(installed);
                    if (staplesDue) installed.LastStapleTick = tick;
                    if (specialDue)
                    {
                        installed.Generation = generation; installed.LastSpecialTick = tick;
                        installed.Specials = newSpecials; installed.SpecialKeys = newKeys;
                        installed.SelectionRaw = string.Join("|", selected); installed.BonusApplied = bonus;
                    }
                }, () => { if (state == null) merchant.RemovePart(installed); else metadata.Restore(installed); });
                if (specialDue && profile == CinderholdSmith)
                    StageMineReceipt(transaction, merchant, zone, tick, newSpecials.FirstOrDefault(i => i.BlueprintName == profile.Project.Item));
                transaction.BeforeCommit(() => (canWork == null || canWork()) && Valid(merchant, zone, profile) && TraderRestockSystem.Factory == factory
                    && merchant.GetPart<InventoryPart>() == pack && merchant.GetPart<MerchantStockPart>() == installed
                    && activity.Views == 0 && activity.Trades == 0 && !HasOffer(activity)
                    && (workshopInput == null || (inputUnits == 1
                        ? !pack.Objects.Contains(workshopInput) && workshopInput.GetPart<PhysicsPart>()?.InInventory == null
                        : Key(merchant, workshopInput) == inputKey && BarterDeal.Units(workshopInput) == inputUnits - 1))
                    && (!specialDue || ProjectBonus(profile, zone, tick) == bonus)
                    && (benchKey == null || CountBenches() == heldBenches + (suppliedBench == null ? 0 : 1))
                    && (suppliedBench == null || suppliedBench.ID == productIds[suppliedBench]
                        && OrderPieceKey(merchant, suppliedBench) == benchKey)
                    && (panelKey == null || CountPanels() == heldPanels + panels.Count
                        && panels.All(i => i.ID == productIds[i] && PanelKey(merchant, i) == panelKey))
                    && newSpecials.All(i => pack.Objects.Contains(i) && i.ID == productIds[i] && BarterDeal.Units(i) == productCounts[i]
                        && productKeys[i] != null && Key(merchant, i) == productKeys[i])
                    && (!staplesDue || Enumerable.Range(0, profile.Staples.Length).All(n =>
                        UsableUnits(merchant, profile.Staples[n], stapleKeys[n]) == heldUnits[n] + suppliedUnits[n]))
                    && (!specialDue || newSpecials.Select((i, n) => BarterDeal.Units(i) == 1 && Key(merchant, i) == newKeys[n]).All(v => v)));
                transaction.Commit(); return true;
            }
            catch (Exception error)
            {
                // The reason is authored text from this file, never player or save data,
                // and without it a deferral says nothing a debugger can act on.
                CavesOfOoo.Diagnostics.Diag.Record("trade", "ConsignmentDeferred", actor: merchant,
                    payload: new { reason = error.GetType().Name, detail = error.Message, profile = profile.Id });
                return false;
            }
            finally { if (!transaction.IsCommitted) transaction.Rollback(); activity.StockBusy = false; }
        }
        sealed class StateReceipt
        {
            readonly string profile, selection; readonly int generation, specialTick, stapleTick; readonly bool bonus;
            readonly List<Entity> members; readonly List<string> keys;
            readonly Entity[] items; readonly string[] payloads;
            internal StateReceipt(MerchantStockPart s)
            {
                profile = s.ProfileId; selection = s.SelectionRaw; generation = s.Generation; specialTick = s.LastSpecialTick;
                stapleTick = s.LastStapleTick; bonus = s.BonusApplied; members = s.Specials; keys = s.SpecialKeys;
                items = members.ToArray(); payloads = keys.ToArray();
            }
            internal bool Matches(MerchantStockPart s) => s != null && s.ProfileId == profile && s.Generation == generation
                && s.LastSpecialTick == specialTick && s.LastStapleTick == stapleTick && s.SelectionRaw == selection
                && s.BonusApplied == bonus && s.Specials == members && s.SpecialKeys == keys
                && members.SequenceEqual(items) && keys.SequenceEqual(payloads);
            internal void Restore(MerchantStockPart s)
            {
                s.ProfileId = profile; s.SelectionRaw = selection; s.Generation = generation; s.LastSpecialTick = specialTick;
                s.LastStapleTick = stapleTick; s.BonusApplied = bonus; s.Specials = members; s.SpecialKeys = keys;
            }
        }
        // Asking a keeper reads the existing shelf. It never advances a consignment.
        internal static string ShopReply(Entity merchant, Entity actor, Zone zone, string conversation, string node)
        {
            var manager = WorldLocationContext.For(zone);
            if (manager?.ActiveZone != zone || !SillCourtComposition.MatchesSite(manager, zone.ZoneID)
                    && !(zone.ZoneID == CinderholdCompositionPlan.ZoneID && merchant.GetProperty("SettlementId") == zone.ZoneID)
                || !CommercialExchange.Beside(actor, merchant)
                || !WorldResourceActions.DisclosedGroundOccupant(merchant, zone, zone.GetEntityCell(merchant))
                || string.IsNullOrEmpty(merchant.GetProperty(TraderRestockSystem.StockOrigin))) return null;
            var profile = ProfileFor(merchant);
            if (conversation == "Shop_Provisioner" && merchant.BlueprintName == "Provisioner"
                && zone.ZoneID == TradeFounding.Sill && profile == Provisioner)
            {
                var stock = CommercialStock.Read(merchant, node == "LampOil" ? "LampOil" : "DriedMeat");
                if (stock.Owner != merchant) return null;
                if (node == "LampOil") return OilReply(merchant, stock);
                var board = merchant.GetPart<MarketRequestPart>();
                if (node == "Advice")
                    return board?.ParentEntity == merchant && board.UsesRabbitPen()
                        ? "Dried meat, then torches. Folk going down take two lights and come back for seeds. Every strip you sell me counts toward supper. If the shelf runs short, the curer may head for the rabbit pen."
                        : null;
                if (board?.ParentEntity == merchant && board.DriedMeatGreeting(actor, zone) is string line) return line;
                int count = stock.Uncommitted;
                if (board?.ParentEntity == merchant && board.EveningCount(count) is string countLine) return countLine;
                bool lost = board?.ParentEntity == merchant && board.CurerLost();
                if (count == 0) return lost ? "We lost the curer, and the dried meat went with them. Have you any to sell?"
                    : "No dried meat to spare today. Have you any to sell?";
                string servings = count == 1 ? "one serving" : count + " servings";
                if (lost) return $"We lost the curer. I’ve got {servings} of dried meat unclaimed, and nobody here to hang more.";
                return $"I count by suppers. I’ve got {servings} of dried meat unclaimed. How far are you going?";
            }
            if (conversation != "Shop_Weaponsmith" || merchant.BlueprintName != "Weaponsmith"
                || !HasWeaponWorkshop(profile) || !CounterAvailable(merchant)) return null;
            var input = NextWorkshopInput(merchant);
            var material = WorkshopQuenchStock.MaterialOf(input);
            string blade = material != null ? $"I’ve set out {material.Name} for my next long sword. A blade quenched in it {material.Promise}."
                : input?.BlueprintName == "ChoirIron" ? "Choir-iron for the next long sword. That edge bites deeper into fungus."
                : WorkshopQuenchStock.InTransit(merchant) > 0 ? "I’m waiting on a delivery for the quench. Have a look at the rack."
                : $"Mind the sparks. I quench long swords with {WorkshopQuenchStock.AcceptedNames}. Got any to sell?";
            if (profile == CinderholdSmith)
            {
                var finished = OnRack(merchant);
                if (finished.blade != null)
                    blade = $"I quenched that long sword in {finished.blade.Name}. It {finished.blade.Promise}.";
                if (finished.rod != null) blade = finished.rod + " " + blade;
            }
            var order = merchant.GetPart<MerchantPickupPart>();
            return order?.ParentEntity == merchant ? blade + order.QuenchPickupGreeting(zone) : blade;
        }

        static string OilReply(Entity merchant, CommercialStock stock)
        {
            // The export floor is for carriers. A walk-in buyer can take the last free bottle.
            int count = stock.Uncommitted;
            string bottles = count == 1 ? "one bottle" : count + " bottles";
            string shelf = count == 0 ? "Lamp oil? None to spare." : $"I can spare {bottles} of lamp oil.";
            if (stock.Ordinary > count || merchant.GetPart<InventoryPart>().Objects.Any(i =>
                i?.BlueprintName == "LampOil" && CommercialLotPart.Held(i)))
                shelf += " I keep the freight apart.";
            var press = merchant.GetPart<LocalSupplyPart>();
            string source = press is { Goods: "LampOil", Worker: { } strainer } && !LocalGatheringClaims.Alive(strainer)
                ? "We lost our strainer. Nobody’s left to work the press."
                : press?.ReedfrogShift() != null
                ? "At Dusk, watch for our strainer walking to the reedfrog pen. If we’re short, we may press at the end of Dark."
                : "Bottles change hands. I can’t swear who pressed each one.";
            return shelf + "\n" + source + "\nOn the map, Quillhold lies four stretches east and one north of Sill. Ask the scribe if the copy lamps need three measures.";
        }

        public static string Describe(Entity merchant)
        {
            var state = merchant?.GetPart<MerchantStockPart>(); if (state == null) return "";
            if (state.ProfileId == GantryCaravan.Id)
                return state.BonusApplied && ProfileFor(merchant) == GantryCaravan
                    ? "* Wellmeet imports restock after a game day." : "";
            if (HasWeaponWorkshop(ProfileFor(merchant)))
            {
                var input = NextWorkshopInput(merchant);
                return "* Daily specials. " + WorkshopQuenchStock.Explain(merchant, WorkshopQuenchStock.MaterialOf(input), input?.BlueprintName == "ChoirIron");
            }
            return "* Specials change after a game day. Staples return periodically.";
        }
        public static string ProjectBenefit(Entity merchant)
        {
            var state = merchant?.GetPart<MerchantStockPart>();
            var profile = ProfileFor(merchant); var project = profile?.Project;
            if (state?.ProfileId != profile?.Id || project == null) return "";
            bool supplied = ProjectBonus(profile, merchant.SpatialZone, WorldClock.CurrentTick);
            if (profile == CinderholdSmith)
            {
                var finished = OnRack(merchant);
                string mine = finished.rod ?? (supplied ? "A sounding rod joins the next lot."
                    : "Mend the pump or seal the seep for rods.");
                return finished.blade == null ? finished.rod ?? (supplied ? project.Ready : project.Unmet)
                    : $"Sword quenched in {finished.blade.Name}. {mine}";
            }
            if (state.BonusApplied && project.WorksWhilePatched && !supplied)
                return "The last lot was supplied before the repair failed. " + project.Unmet;
            if (state.BonusApplied) return project.Included;
            if (!supplied && profile == Scribe && merchant.SpatialZone is { } town
                && SettlementManager.Current?.HasExistingCondition(town.ZoneID, "Quillhold.ReportCollated") == true)
                return "First Account report collated. The copy lamps remain dark.";
            return supplied ? project.Ready : project.Unmet;
        }
    }
}
