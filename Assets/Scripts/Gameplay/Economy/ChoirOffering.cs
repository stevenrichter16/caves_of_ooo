using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// EC3 (Docs/ECONOMY-SYSTEM.md §9): the Choir does not trade. Canon (Lore/History/08_MaterialCulture.md
    /// §II): "you cannot buy anything from the Choir — you can only give yourself". A tendril keeps its
    /// renewing shelf (the cathedral and restock systems rely on it), but nothing on it is for sale: no trade
    /// window opens and <see cref="TradeSystem.CanBeTraded"/> vetoes any trade with it. A walker who lets the
    /// tendril taste their blood (a fifth of their health, never the last of it) receives what it holds.
    ///
    /// <para>All-or-nothing: a missing party, a tendril holding nothing, or a walker too weak to give refuses
    /// and changes nothing. Diag: trade/ChoirOffering or trade/ChoirOfferingRefused.</para>
    /// </summary>
    public static class ChoirOffering
    {
        public const string Faction = "RotChoir";
        /// <summary>Percent of maximum health the soil tastes.</summary>
        public const int BloodPercent = 20;
        public const int Regard = 5;

        public const string Action = "OfferToChoir";
        public const string ChoiceText = "[Offer] Let the soil taste you.";

        /// <summary>A speaker of the Choir itself: it gives, it never sells.</summary>
        public static bool KeepsNoShop(Entity speaker) => speaker != null && FactionManager.GetFaction(speaker) == Faction;

        /// <summary>F1 (Docs/ECONOMY-SYSTEM.md §12.1): any Choir speaker holding something can give it, not only
        /// the tendril (the shrine keepers kept their shelves when EC3 closed their shops). The choice never lies:
        /// an empty shelf offers nothing.</summary>
        public static bool CanOffer(Entity speaker) => KeepsNoShop(speaker) && speaker.GetPart<InventoryPart>()?.Objects.Count > 0;

        /// <summary>The health an offering costs <paramref name="walker"/>, or 0 without a health stat.</summary>
        public static int Cost(Entity walker)
        {
            var hp = walker?.GetStat("Hitpoints");
            return hp == null ? 0 : System.Math.Max(1, hp.Max * BloodPercent / 100);
        }

        /// <summary>The terms heard when asking this tendril what it holds.</summary>
        internal sealed class Quote : ChoiceData
        {
            private readonly Entity tendril, walker;
            private readonly int cost;
            private readonly (Entity Item, string Name, int Count)[] gifts;
            internal readonly string Speech;
            internal readonly bool CanGive;

            internal static Quote ForChoice(Entity speaker, Entity listener, string conversation, string node, ChoiceData choice)
                => conversation == "ChoirTendril_1" && node == "NoTrade" && choice.GetAction(Action) != null
                    ? new Quote(speaker, listener, choice) : null;

            private Quote(Entity tendril, Entity walker, ChoiceData choice)
            {
                this.tendril = tendril;
                this.walker = walker;
                Text = choice.Text;
                Actions = choice.Actions;
                Target = choice.Target;
                Predicates = choice.Predicates;

                if (tendril?.BlueprintName != "ChoirTendril" || !KeepsNoShop(tendril)
                    || !SecondExplorationActions.Live(tendril) || walker?.HasTag("Player") != true
                    || !WorldResourceActions.Nearby(walker, tendril, tendril.SpatialZone))
                {
                    Speech = "The tendril is out of reach.";
                    return;
                }

                var shelf = tendril.GetPart<InventoryPart>();
                if (shelf == null || shelf.Objects.Count == 0)
                {
                    Speech = "Our hands are empty. Keep your blood, walker.";
                    return;
                }

                gifts = shelf.Objects.Select(item => (item, item.GetDisplayName(includeStackCount: false), BarterDeal.Units(item))).ToArray();
                var names = gifts.GroupBy(gift => gift.Name).Select(group =>
                {
                    long units = group.Sum(gift => (long)gift.Count);
                    return units == 1 ? group.Key : $"{group.Key} (x{units})";
                });
                cost = Cost(walker);
                CanGive = cost > 0 && walker.GetStatValue("Hitpoints") > cost && walker.GetPart<InventoryPart>() != null;
                string taste = CanGive ? $"A taste of your blood ({cost} HP) and all of this is yours."
                    : cost > 0 ? $"A taste would cost {cost} HP. Keep your blood, walker."
                    : "Keep your blood, walker.";
                Speech = taste + "\nWe hold " + string.Join(", ", names) + ".";
            }

            internal bool StillOffered(Entity speaker, Entity listener, string conversation, string node)
            {
                if (speaker == tendril && listener == walker)
                {
                    var current = ForChoice(speaker, listener, conversation, node, this);
                    if (current?.CanGive == true && current.cost == cost && gifts.SequenceEqual(current.gifts))
                        return true;
                }
                MessageLog.Add("The offering has changed. Hear the tendril again.");
                return false;
            }
        }

        /// <summary>Null on success, else the refusal (and nothing changed).</summary>
        public static string Offer(Entity tendril, Entity walker)
        {
            if (tendril == null || walker == null) return Refuse(tendril, walker, "missing_participant");
            if (walker.GetPart<InventoryPart>() == null) return Refuse(tendril, walker, "missing_inventory");
            var held = tendril.GetPart<InventoryPart>();
            if (held == null || held.Objects.Count == 0)
            { MessageLog.Add("The tendril holds nothing now. It asks nothing of you."); return Refuse(tendril, walker, "nothing_to_give"); }
            var hp = walker.GetStat("Hitpoints");
            int cost = Cost(walker);
            if (hp == null || hp.Value <= cost)
            { MessageLog.Add("You have too little left to give."); return Refuse(tendril, walker, "too_weak"); }

            hp.BaseValue -= cost;
            PlayerReputation.Modify(Faction, Regard);
            var names = new List<string>();
            foreach (var gift in held.Objects.ToArray())
            {
                if (!held.RemoveObject(gift)) continue;
                names.Add(gift.BlueprintName);
                if (ConversationActions.DeliverItem(walker, gift) != null) held.AddObject(gift);
            }
            MessageLog.Add("The soil tastes you through " + tendril.GetDisplayName() + ", unhurried. What it held, it gives: what is ours is all of ours.");
            if (Diag.IsChannelEnabled("trade"))
                Diag.Record("trade", "ChoirOffering", actor: walker, target: tendril, payload: new { cost, gifts = string.Join(",", names), regard = Regard });
            return null;
        }

        static string Refuse(Entity tendril, Entity walker, string reason)
        {
            if (Diag.IsChannelEnabled("trade"))
                Diag.Record("trade", "ChoirOfferingRefused", actor: walker, target: tendril, payload: new { reason });
            return reason;
        }
    }
}
