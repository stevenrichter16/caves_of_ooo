using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a weapon workshop will take off a traveller's hands to quench a blade with,
    /// and what each one does to the blade it quenches. One row per material: the row is
    /// the whole of it, so a third material is a third row and nothing else -- not a line
    /// of porter movement, not a payment rule, not a combat rule. The effect is the brew's
    /// own (Resources/Content/Data/Alchemy/BrewRules.json) and the naming, the on-hit spec
    /// and the metal fatigue are all <see cref="WeaponTemperingService"/>'s, unchanged.
    ///
    /// <para><b>The order is the order the forge works them in.</b> A shelf with more than
    /// one quenches in fire first: the forge is lit for it anyway. The chill work waits for
    /// the fire to die back, and the charged work waits again, for a quench gone cold and
    /// still. The readout says which is next, so the traveller is never guessing which of
    /// several deliveries bought the sword in the case.</para>
    ///
    /// <para>Porter bookings count the unspent stock and outstanding deliveries
    /// against the workshop’s three-unit allowance. Counter sales still use the
    /// merchant’s ordinary purse and pack. Each daily blade spends one unit.</para>
    /// </summary>
    public static class WorkshopQuenchStock
    {
        public sealed class Material
        {
            internal Material(string blueprint, string name, string effect, string promise)
            { Blueprint = blueprint; Name = name; Effect = effect; Promise = promise; }

            /// <summary>The reagent blueprint the shop takes.</summary>
            public readonly string Blueprint;
            /// <summary>Its ordinary name, for the shop's own sentences.</summary>
            public readonly string Name;
            /// <summary>The single brew effect its resolved quench must carry.</summary>
            public readonly string Effect;
            /// <summary>What the quenched blade then does, in the shop's words.</summary>
            public readonly string Promise;
        }

        static readonly Material[] Table =
        {
            new Material("FireMoss", "fire-moss", "Burning", "can set its target alight"),
            new Material("FrostLichen", "frost lichen", "Frozen", "can freeze its target"),
            new Material("SparkRoot", "spark-root", "Electrified", "can stun its target with a shock that hits harder when wet"),
        };

        /// <summary>The most unspent quenching stock a workshop will commission at once.</summary>
        public const int Commission = 3;
        internal const string Purpose = "workshop.quench";
        internal const string OreCounterAdvice = "Sell choir-iron ore at the weaponsmith’s counter.";

        // The daily lot includes the smith's ration of dry knotflax chaff. Fire-moss
        // needs it (heat alone does not catch); frost lichen is indifferent to it, which
        // is why one resolution serves every row and no row carries its own mixture.
        static readonly IReadOnlyList<BrewPropertyAmount> Kindling = new[] { new BrewPropertyAmount("combustible", 1) };

        /// <summary>The quench a shop's own bench would resolve from this reagent.</summary>
        public static BrewResult Resolve(ReagentPart reagent) =>
            BrewResolver.Resolve(new[] { reagent.GetProperties(), Kindling });

        /// <summary>Whether that quench is the one this row promises, and only that one.
        /// A contaminated reagent that resolves to some other effect is refused here, so
        /// the shelf's promise and the blade's on-hit spec can never disagree.</summary>
        public static bool Quenches(BrewResult brew, Material material) =>
            material != null && brew.IsBrew && brew.Effects.Count == 1 && brew.HasEffect(material.Effect);

        /// <summary>The row a carried unit could quench with, or null: a supported
        /// blueprint whose own reagent resolves to that row's promised effect.</summary>
        public static Material MaterialOf(Entity item)
        {
            if (Find(item?.BlueprintName) is not { } material) return null;
            return item.GetPart<ReagentPart>() is { } reagent && reagent.ParentEntity == item
                && Quenches(Resolve(reagent), material) ? material : null;
        }

        /// <summary>Every supported material, in the order a workshop works them.</summary>
        public static IReadOnlyList<Material> Supported => Table;

        /// <summary>The row for a blueprint, or null when the workshops take no such thing.</summary>
        public static Material Find(string blueprint) =>
            string.IsNullOrEmpty(blueprint) ? null : Table.FirstOrDefault(m => m.Blueprint == blueprint);

        /// <summary>The accepted blueprints as one comma-separated field, for a pickup order's intake.</summary>
        public static string AcceptedRaw => string.Join(",", Table.Select(m => m.Blueprint));

        /// <summary>"fire-moss or frost lichen": the accepted materials in one phrase.</summary>
        public static string AcceptedNames => Phrase(Table.Select(m => m.Name).ToArray());

        static string Phrase(string[] names) => names.Length switch
        {
            0 => "",
            1 => names[0],
            _ => string.Join(", ", names.Take(names.Length - 1)) + " or " + names[^1],
        };

        /// <summary>Units of supported quenching stock this shop is holding and has not spent yet.
        /// The same reading the daily return has always used, now over every supported row.</summary>
        public static int Held(Entity merchant)
        {
            var pack = merchant?.GetPart<InventoryPart>();
            if (pack == null) return 0;
            long units = 0;
            foreach (var item in pack.Objects)
                if (MerchantStockService.CanUseQuenchStock(merchant, item))
                    units += BarterDeal.Units(item);
            return (int)Math.Min(int.MaxValue, units);
        }

        /// <summary>Units a porter is already carrying to this shop under a live order.</summary>
        public static int InTransit(Entity merchant)
        {
            var order = merchant?.GetPart<MerchantPickupPart>();
            return order != null && order.Active && Find(order.Cargo?.BlueprintName ?? "") != null
                ? Math.Max(0, order.Units) : 0;
        }

        /// <summary>
        /// Units of quenching stock this shop would still commission: what is left of
        /// <see cref="Commission"/> after what it holds and what is already on the road.
        /// </summary>
        internal static int LocalRoom(Entity merchant) =>
            (int)Math.Max(0L, Commission - (long)Held(merchant) - InTransit(merchant));

        // Keep the recipe's local pickup priority separate. An expected delivery
        // takes room in the commission but is never an ingredient on the bench.
        public static int Room(Entity merchant) => merchant == null ? Commission
            : Math.Max(0, LocalRoom(merchant) - CommercialNeed.Inbound(merchant, Purpose));

        /// <summary>
        /// The units a porter order may book in one go. A quenching order is held to what
        /// the shop can still use, which is the whole point of a finite commission: she is
        /// paying a fare for it. An order for anything else is none of this rule's
        /// business and is not capped by it.
        /// </summary>
        internal static bool IsCommission(MerchantPickupPart order) =>
            order?.ParentEntity?.GetPart<TraderPart>()?.StockTable == "WeaponsmithStock" && Table.Any(m => order.Accepts(m.Blueprint));

        public static int IntakeRoom(MerchantPickupPart order) => IsCommission(order) ? Room(order.ParentEntity) : int.MaxValue;

        /// <summary>
        /// The shop's own line about its quenching stock: what it wants, how much more it
        /// can use, and what the next lot's blade will do. The caller decides whether this
        /// shop keeps a quenching bench at all; this only says the words.
        /// </summary>
        public static string Explain(Entity merchant, Material next, bool workingOre = false)
        {
            const int ironBonus = ChoirIronTinkerModification.InfusionTier * EnhancementTagBonusBase.BONUS_DAMAGE_PER_TIER;
            string blade = workingOre ? $"Next long sword uses one choir-iron ore (+{ironBonus} damage against fungal targets)."
                : next == null && InTransit(merchant) > 0 ? "Quench delivery pending. Ore waits until the booked quench is used."
                : next == null ? $"Quench with {AcceptedNames}, or sell choir-iron ore for an edge."
                : $"Next long sword uses {next.Name} and {next.Promise}.";
            var order = merchant?.GetPart<MerchantPickupPart>();
            if (order?.Worker == null) return blade;
            int room = IntakeRoom(order);
            if (room == int.MaxValue) return blade;
            if (workingOre) return blade + $" Quench pickup allowance: {room}.";
            return blade + (room > 0
                ? $" Pickup allowance: {room} more {(room == 1 ? "unit" : "units")}."
                : " Pickup allowance full. You can still sell at the counter.");
        }
    }
}
