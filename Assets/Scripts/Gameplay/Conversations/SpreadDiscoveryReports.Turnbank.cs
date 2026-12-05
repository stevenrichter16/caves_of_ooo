using System;
using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    public static partial class SpreadDiscoveryReports
    {
        internal const string ShareNewsAction = "ShareTurnbankNews";
        private enum News { Sign, SignAndKey, AddKey, RecallSign, RecallSignAndKey }
        private sealed class NewsOffer
        {
            public Context Source;
            public string Token, Destination;
            public News Kind;
        }
        private static NewsOffer offeredNews;

        // This is the recipient's memory of this traveler, independent of which
        // informant a later entry in the traveler's field notes happens to name.
        private static string ReceiptKey(Context context)
            => "TurnbankWord.v1:" + context.WorldKey + ":" + context.Zone.ZoneID + ":" + context.PlayerID;

        private static bool ReadTurnbankWord(Context context, out string destination, out bool toldKey)
        {
            destination = null;
            toldKey = false;
            string receipt = context.Speaker.GetProperty(ReceiptKey(context));
            if (string.IsNullOrEmpty(receipt) || receipt.Length > 180) return false;
            string[] parts = receipt.Split(new[] { '|' }, 3);
            if (parts.Length != 3 || parts[2] != context.SpeakerID || (parts[1] != "sign" && parts[1] != "key")
                || !TurnbankVisit.HasWitnessed(context.Player, context.WorldKey, parts[0])) return false;
            destination = parts[0];
            toldKey = parts[1] == "key";
            return true;
        }

        private static string WhatITellTravelers(bool withKey)
            => "I tell travelers you found the wayhouse notice and read it yourself."
            + (withKey ? " You said you put the key back in the outside sack when you were there." : "");

        private static bool FindTurnbankNews(Context context, out string destination, out News kind)
        {
            destination = null;
            kind = News.Sign;
            if (context.NodeID != "Start" || !SpreadDiscoveryNotes.ValidWorldKey(context.WorldKey)
                || !WorldResourceActions.Nearby(context.Player, context.Speaker, context.Zone)) return false;

            if (context.Speaker.Properties.ContainsKey(ReceiptKey(context)))
            {
                if (!ReadTurnbankWord(context, out destination, out bool toldKey)) return false;
                if (toldKey) kind = News.RecallSignAndKey;
                else kind = TurnbankKeyMemory.LastLeftInSack(context.Player, context.WorldKey, destination)
                    ? News.AddKey : News.RecallSign;
                return true;
            }

            foreach (var report in SpreadDiscoveryNotes.ExpeditionRecords(context.Player, context.WorldKey))
            {
                if (report.Family != SpreadDiscoveryNotes.Wayhouse || report.InformantID != context.SpeakerID
                    || report.OriginZoneID != context.Zone.ZoneID
                    || !TurnbankVisit.HasWitnessed(context.Player, context.WorldKey, report.DestinationZoneID)) continue;
                destination = report.DestinationZoneID;
                break;
            }
            destination ??= SpreadDiscoveryNotes.EarlierWitnessedTurnbank(context.Player, context.WorldKey, context.Zone.ZoneID, context.SpeakerID);
            if (destination == null) return false;
            kind = TurnbankKeyMemory.LastLeftInSack(context.Player, context.WorldKey, destination) ? News.SignAndKey : News.Sign;
            return true;
        }

        private static void AppendTurnbankNews(List<ChoiceData> choices, Context context)
        {
            if (!FindTurnbankNews(context, out string destination, out var kind)) return;
            string token = "turnbank-news|" + revision;
            offeredNews = new NewsOffer { Source = context, Token = token, Destination = destination, Kind = kind };
            string text = kind switch
            {
                News.Sign => "I found Turnbank. I read the old notice there.",
                News.SignAndKey => "I read Turnbank's notice and put the key back in the outside sack.",
                News.AddKey => "I put Turnbank's key back in the outside sack.",
                _ => "What do you tell travelers about Turnbank now?"
            };
            choices.Insert(Math.Min(1, choices.Count), new ChoiceData
            {
                Text = text,
                Actions = new List<ConversationParam> { new ConversationParam { Key = ShareNewsAction, Value = token } }
            });
        }

        internal static string ShareTurnbankNews(Entity speaker, Entity player, string token)
        {
            var offer = offeredNews;
            if (offer == null || offer.Token != token || offer.Source.Player != player || offer.Source.Speaker != speaker
                || !TryContext(out var context) || !SameContext(offer.Source, context)
                || !FindTurnbankNews(context, out string destination, out var kind)
                || destination != offer.Destination || kind != offer.Kind)
                return Refuse("discovery_offer_stale");

            bool withKey = kind == News.SignAndKey || kind == News.AddKey || kind == News.RecallSignAndKey;
            bool recall = kind == News.RecallSign || kind == News.RecallSignAndKey;
            if (!recall)
                speaker.Properties[ReceiptKey(context)] = destination + (withKey ? "|key|" : "|sign|") + speaker.ID;
            string reply = recall ? WhatITellTravelers(withKey)
                : kind == News.AddKey ? "I'll add that to what you told me about the wayhouse."
                : "You walked all that way and came back to tell me? Thank you. I'll tell the next traveler you found the notice and read it yourself.";
            if (withKey && !recall) reply += " I'll tell them where you left the key, too. They can try the outside sack.";
            ConversationManager.CurrentNode = new NodeData
            {
                ID = "TurnbankWord",
                Text = reply,
                Choices =
                {
                    new ChoiceData { Text = "Good travels.", Target = "End" },
                    new ChoiceData { Text = "I have another question.", Target = "Start" }
                }
            };
            return null;
        }
    }
}
