using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class TradeFoundingTests
    {
        // Editor layouts 7 and 718 require Wellmeet's last salt counter.
        // Independently of the selected counter, preserve the actual shop.
        [TestCase(7), TestCase(718)]
        public void SaltExchangeLeavesTheWellKeeperOpenForWaterAndConversation(int seed)
        {
            Open(seed, false, 50, true);
            var salt = world.GetPart<BarterCircuitPart>();
            Assert.NotNull(salt, Report());
            var keeper = map.GetZone(TradeFounding.Wellmeet).GetEntitiesWithTag("Creature")
                .Single(e => e.BlueprintName=="WellKeeper");
            var conversation = keeper.GetPart<ConversationPart>();
            Assert.AreEqual("WellKeeper_1",conversation.ConversationID);
            Assert.AreEqual("WellKeeperStock",keeper.GetPart<TraderPart>().StockTable);
            var stock = TradeSystem.GetTraderStock(keeper).Where(e =>
                e.BlueprintName!="PaleSalt" && e.BlueprintName!="DriedMeat").ToDictionary(e=>e, BarterDeal.Units);
            var skin = stock.Keys.Single(e=>e.BlueprintName=="Waterskin").GetPart<WaterskinPart>();
            int charges=skin.Charges;
            var basement=player.SpatialZone;
            string[] AtCounter()
            {
                Meet(keeper);
                try
                {
                    Assert.True(MerchantStockService.CounterAvailable(keeper));
                    Assert.True(ConversationManager.StartConversation(keeper, player));
                    Assert.AreEqual("WellKeeper_1",ConversationManager.CurrentConversation.ID);
                    var choices = ConversationManager.VisibleChoices.Select(c=>c.Text).ToArray();
                    CollectionAssert.Contains(choices,"Farewell.");
                    CollectionAssert.Contains(choices,"[Let's trade.]");
                    var offer=new BarterDeal(player,keeper);
                    Assert.AreEqual(TenderKind.Barter,offer.Tender);
                    foreach (string name in new[] {"Waterskin","LiquidFlask","WaterTonic"})
                    {
                        var item=stock.Keys.First(e=>e.BlueprintName==name);
                        Assert.True(offer.SetTake(item,1),name);
                        Assert.True(offer.SetTake(item,0),name);
                    }
                    return choices;
                }
                finally
                {
                    ConversationManager.EndConversation();
                    player.SpatialZone.RemoveEntity(player);
                    map.SetActiveZone(basement);
                    SettlementRuntime.ActiveZone=basement;
                    Assert.True(basement.AddEntity(player,2,2));
                }
            }

            ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Conversations/FriendlyNPCs.json")));
            try
            {
                var choices=AtCounter();
                long cash=Money();
                for(int i=1; i<=50; i++)
                {
                    clock.AdvanceClock(i*2*WorldClock.DayLengthTicks-1-clock.TickCount);
                    Assert.AreEqual(i,salt.Away.GetPart<BarterDemandPart>().Consumed);
                    Assert.AreEqual(i,world.GetPart<PreservationPart>().Batches);
                    Assert.AreEqual(cash,Money());
                    Assert.AreSame(conversation,keeper.GetPart<ConversationPart>());
                    Assert.AreEqual(charges,skin.Charges);
                    var shelf=TradeSystem.GetTraderStock(keeper);
                    foreach(var entry in stock)
                    {
                        CollectionAssert.Contains(shelf,entry.Key);
                        Assert.AreEqual(entry.Value,BarterDeal.Units(entry.Key));
                    }
                }
                CollectionAssert.IsSubsetOf(choices,AtCounter());
                TestContext.WriteLine($"Seed {seed}, salt at {salt.Away.BlueprintName}, stocked {string.Join(", ",stock.Keys.Select(e=>e.BlueprintName))}. {Report()}");
            }
            finally { ConversationLoader.Reset(); }
        }
    }
}
