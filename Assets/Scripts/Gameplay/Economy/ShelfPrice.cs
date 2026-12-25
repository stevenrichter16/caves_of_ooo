using System;
using System.Linq;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// What a full or bare shelf does to a price. Each unit of a stackable good is priced by its place on the shelf,
    /// so a price depends only on what is there: buying ten and selling ten back passes over the same ten prices, and
    /// splitting a sale never changes it. Between bare and plenty, where shops normally stand, nothing changes.
    /// Gear is priced piece by piece as before; salt already has its own price by distance, and is a barter purse.
    /// </summary>
    public static class ShelfPrice
    {
        /// <summary>Units of one good any counter takes in its stride; twice its usual stock when that is more.</summary>
        public const int Plenty = 8;
        public const double DropPerUnit = 0.03, Cheapest = 0.7, Dearest = 1.2;

        public static bool Applies(Entity trader, Entity item) => trader != null && item?.GetPart<StackerPart>() != null
            && !string.IsNullOrEmpty(item.BlueprintName) && !item.HasTag(RegionalValue.SaltTag) && !item.HasTag("NoTrade")
            && !item.HasPart<MeleeWeaponPart>() && !item.HasPart<ArmorPart>()
            // A one-dram good has no cheaper price to fall to, and must not become one that resells at a gain.
            && TradeSystem.GetItemValue(item, 1) > 1
            && trader.GetPart<InventoryPart>() != null
            // These counters buy, use and make their goods for real; their own needs already set what they pay.
            && !trader.HasPart<EarnedStockPart>() && !MerchantStockService.IsSpecial(trader, item);

        internal static int PlentyFor(Entity trader, string blueprint)
            => Math.Max(Plenty, 2 * MerchantStockService.RetailMinimum(trader, blueprint));

        /// <summary>Units of this good a customer would see for sale.</summary>
        internal static int Held(Entity trader, string blueprint)
        {
            long held = 0;
            foreach (var item in trader.GetPart<InventoryPart>().Objects)
                if (item?.BlueprintName == blueprint && !CompanionLoans.Borrowed(item) && !MerchantStockService.IsSpecial(trader, item))
                    held += Math.Max(0, item.GetPart<StackerPart>()?.StackCount ?? 1);
            return (int)Math.Min(int.MaxValue, held);
        }

        /// <summary>The factor on the <paramref name="place"/>th unit of a shelf that usually keeps <paramref name="usual"/>.</summary>
        internal static double At(int place, int usual, int plenty)
        {
            if (place > plenty) return Math.Max(Cheapest, 1.0 - DropPerUnit * (place - plenty));
            int low = usual / 2;
            return place >= 1 && place <= low ? 1.0 + (Dearest - 1.0) * (low - place + 1) / low : 1.0;
        }

        /// <summary>The average factor over a lot. <paramref name="earlier"/> counts units of the same good already
        /// in the deal ahead of it, on the same side.</summary>
        public static double Modifier(Entity trader, Entity item, int count, bool buying, int earlier = 0)
        {
            if (count <= 0 || !Applies(trader, item)) return 1.0;
            int usual = MerchantStockService.RetailMinimum(trader, item.BlueprintName), plenty = PlentyFor(trader, item.BlueprintName);
            int held = Held(trader, item.BlueprintName);
            // The deepest place that still costs more than the least; everything past it is one flat price.
            double sum = 0;
            for (int n = 0; n < count; n++)
            {
                int place = buying ? held - earlier - n : held + earlier + n + 1;
                double at = At(place, usual, plenty);
                if (!buying && at <= Cheapest) { sum += at * (count - n); break; }
                sum += at;
            }
            return sum / count;
        }

        /// <summary>One plain line for the trade screen, or null at the ordinary price.</summary>
        public static string Describe(Entity trader, Entity item, int count, bool buying)
        {
            double modifier = Modifier(trader, item, count, buying);
            return Math.Abs(modifier - 1.0) < 0.005 ? null
                : modifier < 1.0 ? "There is plenty of this here, so it goes for less."
                : "The shelf is running low on this, so it is worth more here.";
        }

        /// <summary>
        /// Between visits the townsfolk buy down what the shop has more than plenty of, a dozen of each good a day.
        /// So a flooded counter recovers. No drams are made: the purse has its own upkeep.
        /// </summary>
        public const int SoldPerDay = 12;
        const string LastSaleProp = "LastShelfSaleTurn";

        internal static void SellThrough(Entity trader, int turn)
        {
            if (trader?.GetPart<InventoryPart>() is not { } pack || trader.HasPart<EarnedStockPart>()) return;
            int last = trader.GetIntProperty(LastSaleProp, int.MinValue);
            if (last == int.MinValue || last > turn) { trader.SetIntProperty(LastSaleProp, turn); return; }
            int demand = (int)Math.Min(int.MaxValue, ((long)turn - last) * SoldPerDay / WorldClock.DayLengthTicks);
            if (demand < 1) return;
            trader.SetIntProperty(LastSaleProp, turn);
            foreach (string blueprint in pack.Objects.Where(item => Applies(trader, item)).Select(item => item.BlueprintName).Distinct().ToArray())
            {
                int surplus = Math.Min(demand, Held(trader, blueprint) - PlentyFor(trader, blueprint)), sold = 0;
                foreach (var item in pack.Objects)
                {
                    if (sold >= surplus) break;
                    if (item?.BlueprintName != blueprint || !Applies(trader, item) || CompanionLoans.Borrowed(item) || item.HasPart<RentalPart>()) continue;
                    // The last of a stack stays, so nothing on the shelf disappears outright.
                    var stack = item.GetPart<StackerPart>(); int take = Math.Min(surplus - sold, stack.StackCount - 1);
                    if (take < 1) continue;
                    stack.StackCount -= take; sold += take;
                }
                if (sold > 0) Diagnostics.Diag.Record("trade", "ShelfSoldThrough", actor: trader, target: trader,
                    payload: new { blueprint, sold, held = Held(trader, blueprint) });
            }
            pack.RefreshHandlingCarryPenalty();
        }
    }
}
