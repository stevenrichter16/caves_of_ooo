using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using static CavesOfOoo.Tests.TravelPartyTests;

namespace CavesOfOoo.Tests
{
    public sealed partial class CarriedReportTests
    {
        [TestCase(false)] [TestCase(true)]
        public void ABlockedRoadOpensOneLocalQuestionAndDoesNotChooseAnAuthoredResponse(bool relay)
        {
            using var party = new Caravan();
            var player = party.Scene.Player;
            var zone = party.Away;
            var trader = Person(party, zone, 3, 2);
            if (!trader.HasPart<TraderPart>()) trader.AddPart(new TraderPart());
            var witness = relay ? Person(party, zone, 4, 2) : trader;
            var wall = party.Scene.Manager.Factory.CreateEntity("Wall");
            Assert.True(zone.AddEntity(wall, 5, 2));
            var at = new TravelPoint(zone.ZoneID, 5, 2);
            zone.GetCell(3, 2).IsVisible = zone.GetCell(3, 2).Explored = true;
            var start = new NodeData { ID = "Start", Text = "Hungry?" };
            start.Choices.Add(new ChoiceData { Text = "Leave the work to someone else.", Target = "End" });
            var data = new ConversationData { ID = "TestRoadNews", Nodes = new List<NodeData> { start } };
            ConversationLoader.Register(data);
            trader.AddPart(new ConversationPart { ConversationID = data.ID });
            TradeSystem.SetDrams(player, 17);
            player.SetIntProperty("Debt", 3);
            bool Offered() => ConversationManager.VisibleChoices.Any(c => c.Actions?.Any(a => a.Key == RoadNews.Ask) == true);
            try
            {
                Assert.True(ConversationManager.StartConversation(trader, player));
                Assert.False(Offered());
                Assert.True(WayReportsPart.TryObserve(witness, at, WayFinding.Blocked, null, out var fact));
                if (relay)
                {
                    ConversationManager.RefreshVisibleChoices();
                    Assert.False(Offered());
                    Assert.True(WayReportsPart.TryShare(witness, trader, fact.ID));
                }
                ConversationManager.RefreshVisibleChoices();
                Assert.True(Offered());
                int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == "What happened on the road?");
                Assert.True(ConversationManager.SelectChoice(index));
                Assert.AreSame(start, ConversationManager.CurrentNode);
                Assert.AreEqual(1, start.Choices.Count);
                StringAssert.Contains("The way was blocked", ConversationManager.CurrentText);
                StringAssert.Contains(relay ? "what I heard" : "saw it myself", ConversationManager.CurrentText);
                Assert.False(Offered());
                Assert.NotNull(ConversationActions.ExecuteRequired(RoadNews.Ask, trader, player, fact.ID));
                ConversationManager.EndConversation();
                Assert.True(ConversationManager.StartConversation(trader, player));
                Assert.True(Offered());
                Assert.True(zone.RemoveEntity(wall));
                Assert.True(WayReportsPart.TryObserve(witness, at, WayFinding.Open, null, out var update));
                if (relay) Assert.True(WayReportsPart.TryShare(witness, trader, update.ID));
                Assert.NotNull(ConversationActions.ExecuteRequired(RoadNews.Ask, trader, player, fact.ID));
                Assert.IsNull(ConversationActions.ExecuteRequired(RoadNews.Ask, trader, player, update.ID));
                StringAssert.Contains("open again", ConversationManager.CurrentText);
                Assert.True(zone.MoveEntity(player, 10, 2));
                StringAssert.DoesNotContain("open again", ConversationManager.CurrentText);
                Assert.AreEqual(17, TradeSystem.GetDrams(player));
                Assert.AreEqual(3, player.GetIntProperty("Debt"));
                Assert.AreEqual("Hungry?", start.Text);
            }
            finally { ConversationManager.EndConversation(); ConversationLoader.Reset(); }
        }
    }
}
