using System.IO;
using System.Linq;
using CavesOfOoo.Concerns;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// C4 (Docs/PLACE-WORK-AND-PROGRESSION.md, Consequences): a place's conditions change
    /// the place. Each authored condition (Content/Data/PlaceConditions.json) can move its
    /// traders' prices, keep a resident's goods in stock, give residents a line and
    /// neighbouring places the news, and bring someone to live there; concerns set them,
    /// teach powers and open the next concern.
    /// </summary>
    public sealed class PlaceConsequencesTests
    {
        static EntityFactory factory;
        StoryletPart storylets;
        Entity player, farmer;
        Zone sill, gantry, tine;
        int turn = 1000;
        const string SillZone = "Overworld.10.10.0", GantryZone = "Overworld.7.8.0", TineZone = "Overworld.13.7.0";

        const string Conditions = @"{""Conditions"":[{
  ""Place"":""Sill"",""Condition"":""ProbeTithe"",""Price"":1.25,
  ""Remarks"":[""The Concord's man came for the tithe again.""],
  ""HeardIn"":[""Gantry""],""Heard"":""Sill pays the Concord for its own water now."",
  ""Stock"":[{""Owner"":""Farmer"",""Blueprint"":""Waterskin"",""Count"":2}],
  ""Arrivals"":[{""Blueprint"":""ConcordFactor"",""Count"":1}]}]}";

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void Setup()
        {
            PlaceConditionCatalog.LoadFromJson(Conditions);
            StoryletRegistry.Reset(); ConcernRegistry.Reset();
            MessageLog.Clear(); Diag.ResetAll(); ConversationActions.Factory = factory;
            storylets = new StoryletPart(); StoryletPart.Current = storylets;
            NarrativeStatePart.Current = new NarrativeStatePart();
            PlayerReputation.Reset();
            new SettlementManager(() => turn, id => PlaceSiteCatalog.PlaceAt(id) is string name ? new PointOfInterest(POIType.Village, name) : null);
            sill = new Zone(SillZone); gantry = new Zone(GantryZone); tine = new Zone(TineZone);
            player = factory.CreateEntity("Player"); StoryletPart.LocalPlayer = player;
            farmer = factory.CreateEntity("Farmer");
            sill.AddEntity(player, 10, 10); sill.AddEntity(farmer, 11, 10);
        }
        [TearDown] public void Cleanup()
        {
            PlaceConditionCatalog.Reset(); StoryletRegistry.Reset(); ConcernRegistry.Reset();
            StoryletPart.Current = null; StoryletPart.LocalPlayer = null; NarrativeStatePart.Current = null;
            SettlementManager.ResetCurrent(); ConversationActions.Factory = null;
        }

        void Set(bool on = true) => SettlementManager.Current.SetCondition(SillZone, "ProbeTithe", on);
        int Carried(Entity who, string bp) => ConcernItems.CountCarried(who, bp);

        // ════════════════ setting conditions ════════════════

        [Test] public void AConcernOutcomeSetsAPlaceCondition()
        {
            Assert.IsNull(ConversationActions.ExecuteRequired("SetPlaceCondition", farmer, player, "Sill:ProbeTithe"));
            Assert.True(SettlementManager.Current.HasCondition(SillZone, "ProbeTithe"));
            Assert.AreEqual("unknown_place", ConversationActions.ExecuteRequired("SetPlaceCondition", farmer, player, "Atlantis:ProbeTithe"));
            Assert.AreEqual("invalid_argument", ConversationActions.ExecuteRequired("SetPlaceCondition", farmer, player, "Sill"));
        }

        // ════════════════ prices ════════════════

        [Test] public void AConditionMovesThePricesOfItsPlacesTradersOnly()
        {
            var item = factory.CreateEntity("Torch");
            int before = TradeSystem.GetBuyPrice(item, 1.0, farmer), sellBefore = TradeSystem.GetSellPrice(item, 1.0, farmer);
            var elsewhere = factory.CreateEntity("Farmer"); tine.AddEntity(elsewhere, 4, 4);
            int other = TradeSystem.GetBuyPrice(item, 1.0, elsewhere);
            Set();
            Assert.Greater(TradeSystem.GetBuyPrice(item, 1.0, farmer), before, "the tithe raises Sill's prices");
            Assert.LessOrEqual(TradeSystem.GetSellPrice(item, 1.0, farmer), sellBefore, "and lowers what Sill pays");
            Assert.AreEqual(other, TradeSystem.GetBuyPrice(item, 1.0, elsewhere), "counter-check: Tine is not tithed");
            Set(false);
            Assert.AreEqual(before, TradeSystem.GetBuyPrice(item, 1.0, farmer), "counter-check: lifted with the condition");
        }

        // ════════════════ stock ════════════════

        [Test] public void AConditionKeepsAResidentStockedOnArrival()
        {
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            Assert.AreEqual(0, Carried(farmer, "Waterskin"), "no condition, no stock");
            Set();
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            Assert.AreEqual(2, Carried(farmer, "Waterskin"));
            var inv = farmer.GetPart<InventoryPart>(); inv.RemoveObject(inv.Objects.First(o => o.BlueprintName == "Waterskin"));
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            Assert.AreEqual(1, Carried(farmer, "Waterskin"), "not refilled within the restock interval");
            turn += TraderRestockSystem.RestockIntervalTurns + 1;
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            Assert.AreEqual(2, Carried(farmer, "Waterskin"), "topped up again after it");
        }

        [TestCase("Sumphold.EastCutCleared", 2)]
        [TestCase("Sumphold.PestContract", 1)]
        public void ASettledCutOpensLocalPeatFuelStockOnTheOrdinaryRestockClock(string condition, int expectedStock)
        {
            const string brick = "DriedPeatBrick";
            PlaceConditionCatalog.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Data/PlaceConditions.json")));
            var sumphold = new Zone(SumpholdCompositionPlan.ZoneID);
            var cutter = factory.CreateEntity("PeatCutter");
            var distantCutter = factory.CreateEntity("PeatCutter");
            sill.RemoveEntity(player);
            sumphold.AddEntity(player, 10, 10);
            sumphold.AddEntity(cutter, 11, 10);
            tine.AddEntity(distantCutter, 11, 10);

            PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
            Assert.AreEqual(0, Carried(cutter, brick));
            Assert.False(TradeSystem.GetTraderStock(cutter).Any(item => item.BlueprintName == brick));

            Assert.IsNull(ConversationActions.ExecuteRequired("SetPlaceCondition", cutter, player, "Sumphold:" + condition));
            PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
            PlaceConsequences.OnZoneEntered(player, tine, arriving: true);
            Assert.AreEqual(expectedStock, Carried(cutter, brick));
            Assert.AreEqual(0, Carried(distantCutter, brick));
            Assert.True(ConversationManager.CanTrade(cutter));

            var offeredBrick = TradeSystem.GetTraderStock(cutter).First(item => item.BlueprintName == brick);
            TradeSystem.SetDrams(player, 200);
            var deal = new BarterDeal(player, cutter);
            Assert.True(deal.SetTake(offeredBrick, 1));
            int price = deal.TakeValue;
            Assert.Greater(price, 0);
            Assert.True(Barter.TryDeal(deal, out string failure), failure);
            Assert.AreEqual(200 - price, TradeSystem.GetDrams(player));
            Assert.AreEqual(1, Carried(player, brick));

            PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
            Assert.AreEqual(expectedStock - 1, Carried(cutter, brick), "reentry alone does not replace a sale");
            turn += TraderRestockSystem.RestockIntervalTurns;
            PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
            Assert.AreEqual(expectedStock - 1, Carried(cutter, brick), "still in the cooldown at its boundary");
            turn++;
            PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
            Assert.AreEqual(expectedStock, Carried(cutter, brick));
        }

        [TestCase("Sumphold.EastCutCleared", 2)]
        [TestCase("Sumphold.PestContract", 1)]
        public void ASettledCutPresentsItsFirstStockAtTheLocalTradeCounter(string condition, int expectedStock)
        {
            const string brick = "DriedPeatBrick";
            PlaceConditionCatalog.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Data/PlaceConditions.json")));
            var sumphold = new Zone(SumpholdCompositionPlan.ZoneID);
            var cutter = factory.CreateEntity("PeatCutter");
            var elsewhere = factory.CreateEntity("PeatCutter");
            var unrelated = factory.CreateEntity("Farmer");
            Assert.True(sill.RemoveEntity(player));
            Assert.True(sumphold.AddEntity(player, 10, 10));
            Assert.True(sumphold.AddEntity(cutter, 11, 10));
            Assert.True(sumphold.AddEntity(unrelated, 10, 11));
            Assert.True(tine.AddEntity(elsewhere, 11, 10));
            foreach (var resident in new[] { player, cutter, unrelated })
            {
                var cell = sumphold.GetEntityCell(resident);
                cell.IsVisible = cell.Explored = true;
            }

            var host = new GameObject("Peat counter test");
            var trade = host.AddComponent<TradeUI>();
            trade.PlayerEntity = player;
            trade.CurrentZone = sumphold;
            try
            {
                var inventory = cutter.GetPart<InventoryPart>();
                foreach (var goods in inventory.Objects.ToArray()) inventory.RemoveObject(goods);
                TradeSystem.SetDrams(cutter, 0);
                Assert.False(ConversationManager.CanTrade(cutter, player));
                trade.Open(cutter);
                Assert.AreEqual(0, Carried(cutter, brick), "no local work has been earned");
                trade.Close();

                Assert.IsNull(ConversationActions.ExecuteRequired("SetPlaceCondition", cutter, player, "Sumphold:" + condition));
                Assert.True(ConversationManager.CanTrade(cutter, player), "even a cutter with an empty purse offers trade");
                Assert.AreEqual(0, Carried(cutter, brick), "seeing the dialogue choice cannot issue stock");
                PlaceConsequences.OnZoneEntered(player, sumphold, arriving: false);
                Assert.AreEqual(0, Carried(cutter, brick), "a settlement update is not a counter visit");
                trade.Open(elsewhere);
                Assert.AreEqual(0, Carried(elsewhere, brick), "a cutter in another place cannot receive this lot");
                trade.Close();
                trade.Open(unrelated);
                Assert.AreEqual(0, Carried(unrelated, brick), "the lot belongs to the cutter");
                trade.Close();
                Assert.True(sumphold.MoveEntity(player, 20, 20));
                trade.Open(cutter);
                Assert.AreEqual(0, Carried(cutter, brick), "a stale remote counter cannot issue the first lot");
                trade.Close();

                Assert.True(sumphold.MoveEntity(player, 10, 10));
                trade.Open(cutter);
                Assert.AreEqual(expectedStock, Carried(cutter, brick));
                Assert.That(TradeLedgerTestReader.VisibleText(trade), Does.Contain("dried peat brick").IgnoreCase);
                Assert.AreEqual(0, Carried(player, brick));
                trade.Close();

                var stock = cutter.GetPart<InventoryPart>();
                foreach (var item in stock.Objects.Where(item => item.BlueprintName == brick).ToArray())
                    Assert.True(stock.RemoveObject(item));
                PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
                Assert.AreEqual(0, Carried(cutter, brick), "counter and arrival share the exact stocking stamp");
                turn += TraderRestockSystem.RestockIntervalTurns + 1;
                Assert.False(ConversationManager.CanTrade(cutter, player), "an empty spent counter has no new offer");
                PlaceConsequences.OnZoneEntered(player, sumphold, arriving: false);
                trade.Open(cutter);
                Assert.AreEqual(0, Carried(cutter, brick), "reopening alone never creates later stock");
                trade.Close();
                PlaceConsequences.OnZoneEntered(player, sumphold, arriving: true);
                Assert.AreEqual(expectedStock, Carried(cutter, brick), "an ordinary return can replenish the lot");
            }
            finally
            {
                trade.Close();
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void APartlyFilledFirstLotCannotBeSoldAndIssuedAgainAtTheCounter()
        {
            PlaceConditionCatalog.LoadFromJson(File.ReadAllText(Path.Combine(Application.dataPath,
                "Resources/Content/Data/PlaceConditions.json")));
            var sumphold = new Zone(SumpholdCompositionPlan.ZoneID);
            var cutter = factory.CreateEntity("PeatCutter");
            sill.RemoveEntity(player);
            sumphold.AddEntity(player, 10, 10);
            sumphold.AddEntity(cutter, 11, 10);
            sumphold.GetEntityCell(cutter).IsVisible = sumphold.GetEntityCell(cutter).Explored = true;
            Assert.IsNull(ConversationActions.ExecuteRequired("SetPlaceCondition", cutter, player, "Sumphold:Sumphold.EastCutCleared"));
            var inventory = cutter.GetPart<InventoryPart>();
            inventory.MaxWeight = inventory.GetCarriedWeight() + 1;
            var host = new GameObject("Cutter with room for one brick");
            var trade = host.AddComponent<TradeUI>();
            trade.CurrentZone = sumphold;
            trade.PlayerEntity = player;
            try
            {
                trade.Open(cutter);
                Assert.AreEqual(1, Carried(cutter, "DriedPeatBrick"));
                var brick = inventory.Objects.Single(item => item.BlueprintName == "DriedPeatBrick");
                trade.Close();
                Assert.True(inventory.RemoveObject(brick));
                trade.Open(cutter);
                Assert.AreEqual(0, Carried(cutter, "DriedPeatBrick"), "the first visit issued its available stock");
            }
            finally
            {
                trade.Close();
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void AnOrdinaryPlaceStockRuleRemainsArrivalOnlyAtTheCounter()
        {
            Set();
            var host = new GameObject("Ordinary counter stock test");
            var trade = host.AddComponent<TradeUI>();
            trade.PlayerEntity = player;
            trade.CurrentZone = sill;
            try
            {
                trade.Open(farmer);
                Assert.AreEqual(0, Carried(farmer, "Waterskin"));
                trade.Close();
                PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
                Assert.AreEqual(2, Carried(farmer, "Waterskin"));
            }
            finally
            {
                trade.Close();
                Object.DestroyImmediate(host);
            }
        }

        // ════════════════ arrivals ════════════════

        [Test] public void AConditionBringsSomeoneToLiveThereOnce()
        {
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            Assert.False(sill.GetAllEntities().Any(e => e.BlueprintName == "ConcordFactor"));
            Set();
            PlaceConsequences.OnZoneEntered(player, sill, arriving: false);
            Assert.False(sill.GetAllEntities().Any(e => e.BlueprintName == "ConcordFactor"), "only on a real arrival");
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            PlaceConsequences.OnZoneEntered(player, sill, arriving: true);
            Assert.AreEqual(1, sill.GetAllEntities().Count(e => e.BlueprintName == "ConcordFactor"), "once");
            Assert.False(gantry.GetAllEntities().Any(e => e.BlueprintName == "ConcordFactor"));
        }

        // ════════════════ lines ════════════════

        [Test] public void ResidentsSayItAndNeighboursHaveHeard()
        {
            Assert.IsNull(PlaceConsequences.LineFor(SillZone));
            Set();
            Assert.AreEqual("The Concord's man came for the tithe again.", PlaceConsequences.LineFor(SillZone));
            Assert.AreEqual("Sill pays the Concord for its own water now.", PlaceConsequences.LineFor(GantryZone), "Gantry has heard");
            Assert.IsNull(PlaceConsequences.LineFor(TineZone), "Tine has not");
        }

        [Test]
        public void RebuildingTheWellLeavesRoomForOtherWorkAndNewsInSill()
        {
            PlaceConditionCatalog.Reset();
            var towns = SettlementManager.Current;
            foreach (var condition in new[] { "RebuiltByHand.MainWell", "RebuiltByHand.VillageLantern",
                "Sill.TitheRefused", "Sill.FarmerDebtCleared" })
                towns.SetCondition(SillZone, condition, true);
            towns.SetCondition(TineZone, "RebuiltByHand.Weir", true);
            string[] Lines() => Enumerable.Range(0, 16).Select(i => PlaceConsequences.LineFor(SillZone, i)).Distinct().ToArray();
            var lines = Lines();
            Assert.AreEqual(6, lines.Length);
            foreach (var words in new[] { "sweet", "First summer", "bend in the road", "show us the bridge",
                "farmer's account", "Tine's weir" })
                Assert.True(lines.Any(line => line.Contains(words)), words);
            Assert.Contains(PlaceConsequences.LineFor(SillZone, int.MinValue), lines);
            towns.SetCondition(TineZone, "RebuiltByHand.Weir", false);
            towns.SetCondition(SillZone, "RebuiltByHand.MainWell", false);
            CollectionAssert.AreEquivalent(lines.Where(line => !line.Contains("sweet")
                && !line.Contains("summer") && !line.Contains("weir")), Lines());
        }

        [Test]
        public void LookingForNewsMustNotFoundTheTownItWouldComeFrom()
        {
            var towns = SettlementManager.Current;
            var before = towns.GetAllSettlementsSnapshot();
            Assert.False(before.ContainsKey(SillZone));
            Assert.IsNull(PlaceConsequences.LineFor(GantryZone));
            CollectionAssert.AreEquivalent(before.Keys, towns.GetAllSettlementsSnapshot().Keys);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TheRealSpeakerCanVaryTheLineWithoutSpendingAnExtraTurn(bool oneLine)
        {
            PlaceConditionCatalog.Reset();
            var condition = oneLine ? "RebuiltByHand.VillageLantern" : "RebuiltByHand.MainWell";
            SettlementManager.Current.SetCondition(SillZone, condition, true);
            var seat = sill.GetEntityCell(farmer);
            seat.IsVisible = false;
            for (int i = 0; i < 200; i++)
            {
                player.IntProperties[WorldAmbience.TurnProperty] = i;
                Assert.False(PlaceConsequences.TryRemark(player, sill));
            }
            Assert.AreEqual(0, player.GetIntProperty(WorldAmbience.HasMessageProperty));
            seat.IsVisible = true;
            int previous = -WorldAmbience.MinimumGap;
            string last = null;
            int spoken = 0;
            for (int i = 200; i < 2200 && spoken < 12; i++)
            {
                player.IntProperties[WorldAmbience.TurnProperty] = i;
                if (!PlaceConsequences.TryRemark(player, sill)) continue;
                Assert.GreaterOrEqual(i - previous, WorldAmbience.MinimumGap);
                Assert.AreEqual(i, player.GetIntProperty(WorldAmbience.LastMessageProperty));
                Assert.False(PlaceConsequences.TryRemark(player, sill));
                string said = MessageLog.GetLast();
                if (last != null) Assert.AreEqual(oneLine, last == said, said);
                last = said;
                previous = i;
                spoken++;
            }
            Assert.AreEqual(12, spoken);
        }

        [Test] public void AResidentSpeaksThePlacesLine()
        {
            Set();
            var said = PlaceConsequences.TryRemark(player, sill, force: true);
            Assert.True(said);
            Assert.True(MessageLog.GetRecent(5).Any(m => m.Contains("came for the tithe again")));
        }

        // ════════════════ taught powers and the next concern ════════════════

        [Test] public void AConcernCanTeachAPowerOnce()
        {
            var skills = player.GetPart<SkillsPart>();
            Assume.That(skills, Is.Not.Null, "precondition: the player has skills");
            SkillRegistry.EnsureInitialized();
            string skill = SkillRegistry.GetAllSkills().First(s => !skills.HasSkill(s.Class)).Class;
            Assert.IsNull(ConversationActions.ExecuteRequired("TeachSkill", farmer, player, skill));
            Assert.True(skills.HasSkill(skill));
            Assert.AreEqual("already_known", ConversationActions.ExecuteRequired("TeachSkill", farmer, player, skill));
            Assert.AreEqual("unknown_skill", ConversationActions.ExecuteRequired("TeachSkill", farmer, player, "NoSuchSkill"));
        }

        [Test] public void TheNextConcernWaitsForTheFirstToBeDone()
        {
            ConcernRegistry.LoadFromJson(@"{""Concerns"":[
 {""Id"":""p.first"",""Place"":""Sill"",""Owner"":""Farmer"",""Tier"":1,""Title"":""First"",""Pitch"":""a"",""Thanks"":""b"",
  ""Approaches"":[{""Id"":""x"",""Kind"":""Settle"",""Label"":""x"",""Objective"":""x"",""Triggers"":[{""Key"":""IfFact"",""Value"":""px:>=:1""}]},
                  {""Id"":""y"",""Kind"":""Settle"",""Label"":""y"",""Objective"":""y"",""Triggers"":[{""Key"":""IfFact"",""Value"":""py:>=:1""}]}],
  ""Refusal"":{""Text"":""n"",""Reply"":""m""},""Next"":[""p.second""]},
 {""Id"":""p.second"",""Place"":""Sill"",""Owner"":""Farmer"",""Tier"":1,""Title"":""Second"",""Pitch"":""a"",""Thanks"":""b"",
  ""Approaches"":[{""Id"":""x"",""Kind"":""Settle"",""Label"":""x"",""Objective"":""x"",""Triggers"":[{""Key"":""IfFact"",""Value"":""qx:>=:1""}]},
                  {""Id"":""y"",""Kind"":""Settle"",""Label"":""y"",""Objective"":""y"",""Triggers"":[{""Key"":""IfFact"",""Value"":""qy:>=:1""}]}],
  ""Refusal"":{""Text"":""n"",""Reply"":""m""}}]}", "probe");
            var second = ConcernRegistry.Get("p.second");
            Assert.AreEqual(ConcernConversation.State.Hidden, ConcernConversation.StateOf(second, farmer, player), "waits for the first");
            Assert.IsNull(ConcernConversation.Accept(farmer, player, "p.first"));
            NarrativeStatePart.Current.SetFact("px", 1); storylets.OnTickEnd(NarrativeStatePart.Current);
            Assert.AreEqual(ConcernConversation.State.Hidden, ConcernConversation.StateOf(second, farmer, player), "not while the first awaits its report");
            Assert.IsNull(ConcernConversation.Report(farmer, player, "p.first"));
            Assert.AreEqual(ConcernConversation.State.Offerable, ConcernConversation.StateOf(second, farmer, player));
        }

        [Test] public void ShippedConditionsLintClean()
        {
            PlaceConditionCatalog.Reset();
            var problems = PlaceConditionCatalog.Lint(factory);
            Assert.IsEmpty(problems, string.Join("\n", problems));
            PlaceConditionCatalog.LoadFromJson(Conditions.Replace("Waterskin", "NoSuchSkin").Replace("\"Gantry\"", "\"Atlantis\""));
            var lines = string.Join("|", PlaceConditionCatalog.Lint(factory));
            StringAssert.Contains("NoSuchSkin", lines); StringAssert.Contains("Atlantis", lines);
        }
    }
}
