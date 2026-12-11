using System;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// A counter that is short of something its own settlement used to supply. While the
    /// installation named by <see cref="SiteId"/> is out of order this counter pays the
    /// full local worth of <see cref="Wants"/> instead of its haggled price, and says so.
    /// Once the site is mended the premium ends by itself: the settlement supplies itself
    /// again, which is the visible consequence of having mended it.
    ///
    /// The premium is capped at the lot's own worth and at the buyer's purse, the same two
    /// ceilings a shortage delivery keeps (<see cref="MerchantKitchenPart.ShortageOffer"/>),
    /// so a shop still sells dearer than it buys and no counter can be drained.
    /// </summary>
    public sealed class PlaceDemandPart : Part, IDescribeState
    {
        public override string Name => "PlaceDemand";
        public ReaderScope Scope => ReaderScope.Both;
        public int Order => 26;

        public string Place = "", SiteId = "", Wants = "";
        /// <summary>Lots bought under the premium. Never reset: it is what the counter owes
        /// the traveller who kept it going while its own supply was down.</summary>
        public int Lots;

        private PlaceDemandDefinition Definition()
        {
            var trader = ParentEntity?.GetPart<TraderPart>();
            var demand = trader == null ? null : PlaceDemands.For(ParentEntity.SpatialZone?.ZoneID, trader.StockTable);
            return demand != null && demand.SiteId == SiteId && demand.Wants == Wants ? demand : null;
        }

        /// <summary>Whether this counter is still short.</summary>
        public bool IsShort()
        {
            var demand = Definition();
            return demand != null && PlaceDemands.Unmet(demand, ParentEntity?.SpatialZone?.ZoneID);
        }

        public string DescribeState(DescribeContext context)
        {
            var demand = Definition();
            if (demand == null || context.Zone == null || context.Zone != ParentEntity?.SpatialZone) return null;
            string bought = Lots <= 0 ? "" : $" Has taken {Lots} lot{(Lots == 1 ? "" : "s")} from travellers.";
            return (IsShort() ? demand.Reason : demand.Supplied) + bought;
        }

        /// <summary>
        /// What this counter pays for one lot: its full local worth while it is short, as
        /// far as its purse reaches, and the ordinary price otherwise. Returns
        /// <paramref name="ordinary"/> unchanged for anything it does not need, so no item
        /// is named anywhere but in the authored demand.
        /// </summary>
        public int Offer(Entity cargo, int units, int ordinary)
        {
            var buyer = ParentEntity;
            if (buyer == null || cargo == null || units <= 0 || cargo.BlueprintName != Wants || !IsShort()) return ordinary;
            int worth = (int)(TradeSystem.GetItemValue(cargo, units) * RegionalValue.Modifier(cargo, buyer));
            return Math.Max(ordinary, Math.Min(worth, TradeSystem.GetDrams(buyer)));
        }

        /// <summary>The offer a counter in this zone makes, or the ordinary price.</summary>
        public static int OfferFrom(Entity buyer, Entity cargo, int units, int ordinary)
            => Of(buyer) is { } demand ? demand.Offer(cargo, units, ordinary) : ordinary;

        /// <summary>This counter's own standing need, or null. A part re-parented by hand
        /// belongs to nobody and offers nothing.</summary>
        public static PlaceDemandPart Of(Entity buyer)
            => buyer?.GetPart<PlaceDemandPart>() is { } demand && demand.ParentEntity == buyer ? demand : null;

        /// <summary>
        /// Whether this counter would pay its premium for <paramref name="cargo"/> right
        /// now: it is the goods the authored demand names and the installation behind it is
        /// still out of order.
        /// </summary>
        public bool Wanted(Entity cargo) => cargo != null && cargo.BlueprintName == Wants && IsShort();

        /// <summary>
        /// One lot taken under the premium, counted when a sale completes. Without this the
        /// tally was dead: the reader's "Has taken N lots from travellers" could never
        /// appear, because nothing in the game ever wrote <see cref="Lots"/>.
        /// </summary>
        public static bool Credit(Entity buyer, Entity cargo)
        {
            if (Of(buyer) is not { } demand || !demand.Wanted(cargo)) return false;
            demand.Lots++;
            return true;
        }
    }
}
