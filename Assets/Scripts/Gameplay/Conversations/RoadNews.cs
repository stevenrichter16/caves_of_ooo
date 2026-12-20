using System.Collections.Generic;
using CavesOfOoo.Data;

namespace CavesOfOoo.Core
{
    /// <summary>One optional question at a counter. The answer lives only
    /// for this greeting. It cannot execute an authored conversation node,
    /// write player knowledge or claim a reward.</summary>
    internal static class RoadNews
    {
        internal const string Ask = "AskForRoadNews";

        static WayReport Incident(Entity speaker, Entity listener)
        {
            if (speaker?.GetPart<WayReportsPart>() is not { } book || !speaker.HasPart<TraderPart>()
                || listener?.HasTag("Player") != true || ConversationManager.Speaker != speaker
                || ConversationManager.Listener != listener || ConversationManager.CurrentConversation is not { } conversation
                || ConversationManager.CurrentNode != conversation.GetStartNode()
                || speaker.GetPart<ConversationPart>()?.ConversationID != conversation.ID
                || speaker.SpatialZone is not { } zone || SettlementRuntime.ActiveZone != zone
                || !RouteWorkMenu.ActorReady(listener, zone) || !RouteWorkMenu.ActorReady(speaker, zone)
                || !WorldResourceActions.Nearby(listener, speaker, zone)
                || !WorldResourceActions.DisclosedGroundOccupant(speaker, zone, zone.GetEntityCell(speaker))
                || FactionManager.IsHostile(speaker, listener) || FactionManager.IsHostile(listener, speaker)) return null;
            var records = book.Records;
            for (int i = records.Count - 1; i >= 0; i--)
            {
                var r = records[i];
                if (!r.MayRelay || !r.Fresh || r.Kind == WayFinding.Seen
                    || r.Kind == WayFinding.Open && book.Find(r.Corrects)?.Kind != WayFinding.Blocked) continue;
                bool superseded = false;
                for (int j = i + 1; j < records.Count; j++)
                    if (records[j].SameTopic(r.At, r.SubjectID)) { superseded = true; break; }
                if (!superseded) return r;
            }
            return null;
        }

        internal static void AppendChoices(List<ChoiceData> choices)
        {
            if (Incident(ConversationManager.Speaker, ConversationManager.Listener) is not { } report
                || report == ConversationManager.HeardRoadReport) return;
            choices.Add(new ChoiceData {
                Text = "What happened on the road?",
                Target = "",
                Actions = new List<ConversationParam> { new ConversationParam { Key = Ask, Value = report.ID } }
            });
        }

        internal static string TryAsk(Entity speaker, Entity listener, string id)
        {
            if (Incident(speaker, listener) is not { } report || report.ID != id
                || report == ConversationManager.HeardRoadReport) return "road_news_changed";
            ConversationManager.HeardRoadReport = report;
            return null;
        }

        internal static string Answer(string original)
        {
            var report = ConversationManager.HeardRoadReport;
            if (report == null || report != Incident(ConversationManager.Speaker, ConversationManager.Listener)) return original;
            string source = report.SourceID == ConversationManager.Speaker.ID ? "I saw it myself." : "That's what I heard.";
            string detail = report.Kind == WayFinding.Fallen ? "Someone found a body. I can't tell you what happened."
                : report.Kind == WayFinding.Blocked ? "The way was blocked. Best ask again before you set out."
                : "That stretch was open again when someone last checked.";
            return original + $"\n\nDay {WorldClock.DayIndex(report.Observed) + 1}. {detail} {source}";
        }
    }
}
