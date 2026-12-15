using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>Offers from local quartermasters' racks and return counters. A displayed
    /// choice owns its quote only for the lifetime of the current conversation view.</summary>
    internal static class QuartermasterRentalDialogue
    {
        internal const string HasRackToolPredicate = "IfRegionalRackHasTool";

        private sealed class Quote
        {
            internal string Text, Refusal;
            internal (Entity Item, RentalPart Loan, int InkPaid)[] Terms =
                Array.Empty<(Entity, RentalPart, int)>();
            internal RentalSystem.ReturnTerm[] Returns = Array.Empty<RentalSystem.ReturnTerm>();
        }

        private static readonly Dictionary<ChoiceData, (Entity Speaker, Entity Listener, ChoiceData Source, Quote Seen)>
            offers = new Dictionary<ChoiceData, (Entity, Entity, ChoiceData, Quote)>();
        private static bool counterConversation;

        internal static void Clear() => offers.Clear();

        internal static void Begin(Entity speaker, Entity listener, string conversation)
        {
            counterConversation = IsRegionalQuartermaster(speaker, listener, conversation);
            if (counterConversation && AtCounter(speaker, listener, conversation))
                RentalDeskPart.OpenFieldRack(speaker, WorldLocationContext.For(speaker.SpatialZone)?.Factory);
        }

        internal static void End()
        {
            Clear();
            counterConversation = false;
        }

        internal static bool IsRegionalQuartermaster(Entity speaker, Entity listener, string conversation)
        {
            var zone = speaker?.SpatialZone;
            return conversation == "Quartermaster_1" && (TallyCompositionPlan.IsSupportedZone(zone?.ZoneID)
                    || zone?.ZoneID == CinderholdCompositionPlan.ZoneID || zone?.ZoneID == TineCompositionPlan.ZoneID)
                && speaker.BlueprintName == "Quartermaster" && WorldResourceActions.Ground(speaker, zone)
                && listener?.HasTag("Player") == true;
        }

        private static bool AtCounter(Entity speaker, Entity listener, string conversation)
            => IsRegionalQuartermaster(speaker, listener, conversation) && SecondExplorationActions.Live(speaker)
                && WorldResourceActions.Nearby(listener, speaker, speaker.SpatialZone);

        private static bool AtQuotedCounter(Entity speaker, Entity listener, string conversation, ChoiceData choice)
            => choice.Actions[0]?.Key == "ReturnRentals"
                ? conversation == "Quartermaster_1" && speaker?.BlueprintName == "Quartermaster"
                    && SecondExplorationActions.Live(speaker) && WorldResourceActions.Nearby(listener, speaker, speaker.SpatialZone)
                : AtCounter(speaker, listener, conversation);

        internal static bool HasRackTool(Entity speaker, Entity listener, string blueprint)
        {
            if (!AtCounter(speaker, listener, speaker?.GetPart<ConversationPart>()?.ConversationID)) return false;
            var item = RentalSystem.FindRackLoan(speaker, blueprint);
            return RentalDeskPart.IsFieldToolLoan(item) && WorldResourceActions.Carried(speaker, item);
        }

        internal static string PresentText(Entity speaker, Entity listener, string conversation, string node, string text)
        {
            if (!AtCounter(speaker, listener, conversation)) return text;
            if (node == "FieldWork" && speaker.HasTag(RentalDeskPart.FieldRack))
                return speaker.SpatialZone.ZoneID == CinderholdCompositionPlan.ZoneID
                    ? "The allotments are four map cells west. Look beside the wells for a dry clay heap. A sieve gets clay and grit out of the spoil. If you only need clay, try the exposed seam."
                    : "Sill is four map cells north. When the settling pocket clears, you can pick out the sand by hand. Take the whole gravel deposit if you want to sieve out the grit as well.";
            return node == "Wares" || node == "FieldTools" || node == "ShoreTools" || node == "Return"
                ? $"You have {RentalSystem.GetInk(listener)} Ink.\n\n{text}" : text;
        }

        internal static ChoiceData PresentChoice(Entity speaker, Entity listener, string conversation, string node, ChoiceData source)
        {
            if (string.IsNullOrWhiteSpace(source.Text)) return source;
            if (counterConversation && node == "Start" && source.Target == "ShoreTools"
                && (HasRackTool(speaker, listener, "HandSieve") || HasRackTool(speaker, listener, "Scraper")))
                return new ChoiceData { Text = source.Text + " (Other tools available.)",
                    Target = source.Target, Actions = source.Actions, Predicates = source.Predicates };
            if (source.Actions?.Count != 1) return source;
            string action = source.Actions[0]?.Key;
            bool ordinaryReturn = node == "Return" && action == "ReturnRentals" && conversation == "Quartermaster_1"
                && speaker?.BlueprintName == "Quartermaster" && speaker.SpatialZone != null;
            bool regionalRent = counterConversation && (node == "Wares" || node == "FieldTools" || node == "ShoreTools") && action == "RentItem";
            if (!ordinaryReturn && !regionalRent) return source;

            var quote = AtQuotedCounter(speaker, listener, conversation, source) ? Read(speaker, listener, source)
                : new Quote { Text = action == "RentItem" ? Label(source) + " | counter out of reach" : "Counter out of reach" };
            var choice = new ChoiceData { Text = quote.Text, Target = source.Target, Actions = source.Actions, Predicates = source.Predicates };
            offers.Add(choice, (speaker, listener, source, quote));
            return choice;
        }

        internal static bool CanSelect(ChoiceData choice, Entity speaker, Entity listener, string conversation)
        {
            if (!offers.TryGetValue(choice, out var offer)) return true;
            bool atCounter = AtQuotedCounter(speaker, listener, conversation, offer.Source);
            if (speaker == offer.Speaker && listener == offer.Listener && atCounter)
            {
                var current = Read(speaker, listener, offer.Source);
                if (current.Text == offer.Seen.Text && current.Refusal == offer.Seen.Refusal
                    && current.Terms.SequenceEqual(offer.Seen.Terms) && current.Returns.SequenceEqual(offer.Seen.Returns))
                {
                    if (current.Refusal == null) return true;
                    MessageLog.Add(current.Refusal);
                    return false;
                }
            }
            MessageLog.Add(atCounter ? "The rental terms changed. Check the new quote."
                : "Move next to the quartermaster to use the counter.");
            return false;
        }

        // A review lasts for one displayed rack row. Never resolve a different copy at payment.
        internal sealed class Review
        {
            internal int Row, Price;
            internal Entity Speaker, Listener, Item;
            internal Zone Zone;
            internal ChoiceData Offer;
            internal string Text;
            internal readonly List<ChoiceData> Choices = new List<ChoiceData>();
            internal bool CanRent;
        }

        internal static bool IsOffer(ChoiceData choice) =>
            ConversationManager.CurrentConversation?.ID == "Quartermaster_1"
            && choice?.Actions?.Count == 1 && choice.GetAction("RentItem") != null;

        internal static Review Inspect(int row)
        {
            var choices = ConversationManager.VisibleChoices;
            if (row < 0 || row >= choices.Count || !IsOffer(choices[row])) return null;
            var speaker = ConversationManager.Speaker;
            var listener = ConversationManager.Listener;
            var offer = choices[row];
            var review = new Review { Row = row, Speaker = speaker, Listener = listener,
                Zone = speaker?.SpatialZone, Offer = offer, Text = "The counter is out of reach." };
            review.Choices.Add(new ChoiceData { Text = "Back" });
            if (speaker?.BlueprintName != "Quartermaster" || !SecondExplorationActions.Live(speaker)
                || !WorldResourceActions.Nearby(listener, speaker, review.Zone)) return review;

            var source = offers.TryGetValue(offer, out var original) ? original.Source : offer;
            var quote = Read(speaker, listener, source);
            if (quote.Terms.Length == 0)
            {
                review.Text = quote.Refusal;
                return review;
            }
            var item = review.Item = quote.Terms[0].Item;
            int price = review.Price = quote.Terms[0].InkPaid;
            int wallet = RentalSystem.GetInk(listener);
            int weight = InventoryPart.GetItemWeight(item);
            var pack = listener.GetPart<InventoryPart>();
            var lines = new List<string> { $"{item.GetDisplayName()}   ·   {weight} lb" };
            if (item.HasPart<MeleeWeaponPart>())
                lines[0] += HandlingService.GetGripType(item) == GripType.TwoHand ? "   ·   Two hands" : "   ·   One hand";
            if (ItemExamineService.TryDescribeEquipmentSections(item, out var sections))
                lines.AddRange(sections.Where(x => x.Heading != "Equip slots" && x.OverviewText.Length > 0)
                    .Select(x => x.OverviewText));
            if (RentalDeskPart.IsFieldToolLoan(item))
            {
                var guide = new UseGuide();
                var context = new DescribeContext { Owner = item, Viewer = listener, Zone = review.Zone };
                foreach (var use in item.Parts.OfType<IDescribeUse>()) use.DescribeUse(context, guide);
                if (guide.How.Count > 0) lines.Add(guide.How[0]);
            }
            lines.Add($"Pay {price} Ink. Return it to a quartermaster for {RentalSystem.GetRefund(price)} Ink back.");
            lines.Add($"You have {wallet} Ink.");
            if (wallet < price) lines.Add($"You are {(long)price - wallet} Ink short.");
            if (pack != null && !CanFit(pack, item))
                lines.Add($"Free {(long)pack.GetCarriedWeight() + weight - pack.MaxWeight} lb in your pack.");
            if (item.HasEffect<BrokenEffect>()) lines.Add("This copy needs repair.");
            else if (item.HasEffect<FrozenEffect>()) lines.Add("This copy is frozen.");
            else if (RepairablePart.BlocksFunction(item) || LocalPorterReservationPart.Blocks(item))
                lines.Add("This copy is unavailable.");
            else if (quote.Refusal == null)
            {
                review.CanRent = true;
                review.Choices.Insert(0, new ChoiceData { Text = $"Rent for {price} Ink" });
            }
            review.Text = string.Join("\n", lines);
            return review;
        }

        internal static bool Pay(Review seen)
        {
            if (seen == null || !seen.CanRent) return false;
            var now = Inspect(seen.Row);
            return now != null && now.CanRent && now.Offer == seen.Offer && now.Zone == seen.Zone
                && now.Speaker == seen.Speaker && now.Listener == seen.Listener && now.Item == seen.Item
                && now.Price == seen.Price && now.Text == seen.Text
                && RentalSystem.TryRent(now.Listener, now.Speaker, now.Item);
        }

        private static Quote Read(Entity speaker, Entity listener, ChoiceData source)
        {
            int wallet = RentalSystem.GetInk(listener);
            var action = source.Actions[0];
            if (action.Key == "ReturnRentals") return ReadReturns(speaker, listener, wallet);

            string label = Label(source);
            var item = RentalSystem.FindRackLoan(speaker, action.Value);
            if (!WorldResourceActions.Carried(speaker, item) || !RentalSystem.IsRentable(item) || RentalSystem.IsRented(item))
                return new Quote { Text = label + " | out of stock", Refusal = "There are none left on the rack." };
            if (source.GetPredicate(HasRackToolPredicate) != null && !RentalDeskPart.IsFieldToolLoan(item))
                return new Quote { Text = label + " | out of stock", Refusal = "There are none left on the rack." };

            int cost = RentalSystem.GetRentalCost(item, listener, speaker);
            int refund = RentalSystem.GetRefund(cost);
            var quote = new Quote { Text = $"{label} | {cost} Ink, {refund} back", Terms = new[] { (item, (RentalPart)null, cost) } };
            if (wallet < cost)
            {
                quote.Text += $" | short {(long)cost - wallet}";
                quote.Refusal = $"You need {cost} Ink to rent that. You have {wallet}.";
            }
            else if (!CanFit(listener.GetPart<InventoryPart>(), item))
            {
                quote.Text += " | too heavy";
                quote.Refusal = "That is too heavy for your pack.";
            }
            return quote;
        }

        private static Quote ReadReturns(Entity speaker, Entity listener, int wallet)
        {
            var terms = RentalSystem.QuoteReturns(listener, speaker);
            if (terms.Length == 0)
                return new Quote { Text = "No loans to return", Refusal = "You have no rentals to return here." };

            long refund = terms.Sum(term => (long)RentalSystem.GetRefund(term.InkPaid));
            if (wallet < 0 || refund + wallet > int.MaxValue || terms.Any(term => term.InkPaid < 0))
                return new Quote { Text = "Refund unavailable", Refusal = "The ledger cannot settle that refund.", Returns = terms };

            var rack = speaker.GetPart<InventoryPart>();
            long room = rack == null ? -1 : rack.MaxWeight < 0 ? long.MaxValue : (long)rack.MaxWeight - rack.GetCarriedWeight();
            int fits = 0;
            long credit = 0;
            foreach (var term in terms)
            {
                var weight = term.Weight;
                if (weight > room) continue;
                room -= weight;
                fits++;
                credit += RentalSystem.GetRefund(term.InkPaid);
            }
            if (fits == 0)
                return new Quote { Text = "No room on the rack", Refusal = "The rack can't accept those loans right now.", Returns = terms };
            if (fits < terms.Length)
                return new Quote { Text = $"Return {fits} of {terms.Length} | est. +{credit} Ink", Returns = terms };

            string label = terms.Length == 1 ? "Return 1 loan" : $"Return {terms.Length} loans";
            bool conditional = terms.Length > 1 || InventorySystem.IsEquipped(listener, terms[0].Item);
            string creditText = conditional ? $"up to +{refund} Ink" : $"+{refund} Ink";
            return new Quote { Text = label + " | " + creditText, Returns = terms };
        }

        private static bool CanFit(InventoryPart inventory, Entity item)
            => inventory != null && (inventory.MaxWeight < 0 ||
                (long)inventory.GetCarriedWeight() + InventoryPart.GetItemWeight(item) <= inventory.MaxWeight);

        private static string Label(ChoiceData source)
        {
            string label = source.Text.StartsWith("The ", StringComparison.Ordinal)
                ? source.Text.Substring(4).TrimEnd('.') : source.Text;
            if (string.IsNullOrWhiteSpace(label)) label = source.Text;
            return char.ToUpperInvariant(label[0]) + label.Substring(1);
        }
    }
}
