using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// EC3 (Docs/ECONOMY-SYSTEM.md §9): the Choir does not trade. A tendril keeps its renewing shelf, but
    /// nothing on it is for sale; a walker who lets it taste their blood receives what it holds. Canon:
    /// "you cannot buy anything from the Choir — you can only give yourself" (Lore/History/08_MaterialCulture.md §II).
    /// </summary>
    public sealed class ChoirOfferingTests
    {
        static EntityFactory factory;
        EntityFactory oldTrader, oldLoadout, oldConversation; System.Random oldRng;
        Zone oldZone;

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void Setup()
        {
            FactionManager.Initialize(); PlayerReputation.Reset(); MessageLog.Clear(); Diag.ResetAll();
            LootTableRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/Loot").Select(t => t.text).ToList());
            oldTrader = TraderPart.Factory; oldLoadout = LoadoutPart.Factory; oldConversation = ConversationActions.Factory; oldRng = TraderPart.Rng;
            TraderPart.Factory = factory; TraderPart.Rng = new System.Random(64); LoadoutPart.Factory = null; ConversationActions.Factory = factory;
            oldZone = SettlementRuntime.ActiveZone;
            ConversationLoader.Reset();
        }
        [TearDown] public void TearDown()
        {
            ConversationManager.EndConversation(); ConversationLoader.Reset(); SettlementRuntime.ActiveZone = oldZone;
            TraderPart.Factory = oldTrader; TraderPart.Rng = oldRng; LoadoutPart.Factory = oldLoadout; ConversationActions.Factory = oldConversation;
            FactionManager.Reset(); PlayerReputation.Reset(); MessageLog.Clear(); Diag.ResetAll();
        }

        static Entity Walker(int hp = 30)
        {
            var w = factory.CreateEntity("Player");
            var stat = w.GetStat("Hitpoints"); stat.Max = 30; stat.BaseValue = hp;
            return w;
        }
        static string[] Held(Entity e) => e.GetPart<InventoryPart>().Objects.Select(o => o.BlueprintName).OrderBy(n => n).ToArray();

        static (Entity tendril, Entity walker, Entity ink) AtTendril(int hp = 24)
        {
            var zone = new Zone("Overworld.5.4.2");
            SettlementRuntime.ActiveZone = zone;
            var tendril = factory.CreateEntity("ChoirTendril");
            var walker = Walker(hp);
            walker.GetStat("Hitpoints").Max = 40;
            Assert.True(zone.AddEntity(tendril, 10, 10));
            Assert.True(zone.AddEntity(walker, 11, 10));
            var shelf = tendril.GetPart<InventoryPart>();
            foreach (var item in shelf.Objects.ToArray()) shelf.RemoveObject(item);
            var ink = factory.CreateEntity("InkVial");
            ink.GetPart<StackerPart>().StackCount = 2;
            Assert.True(shelf.AddObject(ink));
            var book = factory.CreateEntity("Codex11");
            book.GetPart<StackerPart>().StackCount = 2;
            Assert.True(shelf.AddObject(book));
            Assert.True(shelf.AddObject(factory.CreateEntity("ChoirIron")));
            Assert.True(ConversationManager.StartConversation(tendril, walker));
            return (tendril, walker, ink);
        }

        static int OfferIndex() => ConversationManager.VisibleChoices.ToList().FindIndex(c => c.GetAction(ChoirOffering.Action) != null);
        static void PickTarget(string target)
        {
            int index = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Target == target);
            Assert.GreaterOrEqual(index, 0, target);
            Assert.True(ConversationManager.SelectChoice(index));
        }

        static (Entity amai, Entity walker) AtGrovelandsFire()
        {
            var zone = new Zone("Overworld.1.5.0");
            SettlementRuntime.ActiveZone = zone;
            var amai = factory.CreateEntity("Nam");
            var walker = Walker(29);
            walker.GetStat("Hitpoints").Max = 40;
            TradeSystem.SetDrams(walker, 42);
            Assert.True(zone.AddEntity(amai, 10, 10));
            Assert.True(zone.AddEntity(walker, 11, 10));
            Assert.AreSame(zone.GetCell(10, 10), zone.GetEntityCell(amai));
            Assert.AreSame(zone.GetCell(11, 10), zone.GetEntityCell(walker));
            Assert.True(ConversationManager.StartConversation(amai, walker));
            Assert.AreEqual("Nam_1", ConversationManager.CurrentConversation.ID);
            return (amai, walker);
        }

        static int KeeperQuestion() => ConversationManager.VisibleChoices.ToList()
            .FindIndex(c => c.Text == "What would you share, and what would it cost?");

        static void AskKeeper()
        {
            Assert.Less(OfferIndex(), 0, "hearing the terms precedes offering blood");
            int ask = KeeperQuestion();
            Assert.GreaterOrEqual(ask, 0);
            Assert.True(ConversationManager.SelectChoice(ask));
            Assert.AreEqual("ChoirOfferingTerms", ConversationManager.CurrentNode.ID);
        }

        [Test] public void AmaiQuotesHerOwnGoodsAfterTheLawAndTheWalkerCanReturnWithoutPaying()
        {
            var (amai, walker) = AtGrovelandsFire();
            var zone = SettlementRuntime.ActiveZone;
            var other = factory.CreateEntity("Grib");
            Assert.True(zone.AddEntity(other, 12, 10));
            var ore = factory.CreateEntity("ChoirIron");
            Assert.True(other.GetPart<InventoryPart>().AddObject(ore));
            var gifts = amai.GetPart<InventoryPart>().Objects.ToArray();
            Assert.That(gifts, Is.Not.Empty);
            int regard = PlayerReputation.Get(ChoirOffering.Faction);
            int keeperDrams = TradeSystem.GetDrams(amai), tick = WorldClock.CurrentTick;

            PickTarget("CutIron");
            var law = ConversationManager.CurrentNode;
            AskKeeper();
            StringAssert.Contains("8 HP", ConversationManager.CurrentText);
            foreach (var gift in gifts)
                StringAssert.Contains(gift.GetDisplayName(includeStackCount: false), ConversationManager.CurrentText);
            StringAssert.DoesNotContain(ore.GetDisplayName(includeStackCount: false), ConversationManager.CurrentText);
            var back = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text == "Back.");
            Assert.GreaterOrEqual(back, 0);
            Assert.True(ConversationManager.SelectChoice(back));
            Assert.AreSame(law, ConversationManager.CurrentNode);
            Assert.AreEqual(29, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(42, TradeSystem.GetDrams(walker));
            Assert.AreEqual(keeperDrams, TradeSystem.GetDrams(amai));
            Assert.AreEqual(regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.AreEqual(tick, WorldClock.CurrentTick);
            CollectionAssert.AreEqual(gifts, amai.GetPart<InventoryPart>().Objects);
            Assert.IsEmpty(Held(walker));

            ConversationManager.EndConversation();
            Assert.True(ConversationManager.StartConversation(other, walker));
            AskKeeper();
            StringAssert.Contains(ore.GetDisplayName(includeStackCount: false), ConversationManager.CurrentText);
        }

        [Test] public void AChangedKeeperShelfRequiresFreshConsentAndThenGivesTheExactGoodsOnce()
        {
            var (amai, walker) = AtGrovelandsFire();
            var greeting = ConversationManager.CurrentNode;
            var shelf = amai.GetPart<InventoryPart>();
            var mushroom = shelf.Objects.Single(item => item.BlueprintName == "Mushroom");
            int regard = PlayerReputation.Get(ChoirOffering.Faction), keeperDrams = TradeSystem.GetDrams(amai);
            AskKeeper();
            var replacement = factory.CreateEntity("Mushroom");
            int slot = shelf.Objects.IndexOf(mushroom);
            Assert.True(shelf.RemoveObject(mushroom));
            Assert.True(shelf.AddObject(replacement));
            shelf.Objects.Remove(replacement);
            shelf.Objects.Insert(slot, replacement);
            var gifts = shelf.Objects.ToArray();

            Assert.GreaterOrEqual(OfferIndex(), 0);
            Assert.True(ConversationManager.SelectChoice(OfferIndex()));
            Assert.AreEqual("ChoirOfferingTerms", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(29, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(regard, PlayerReputation.Get(ChoirOffering.Faction));
            CollectionAssert.AreEqual(gifts, shelf.Objects);
            Assert.IsEmpty(Held(walker));

            Assert.GreaterOrEqual(OfferIndex(), 0);
            Assert.True(ConversationManager.SelectChoice(OfferIndex()));
            Assert.AreSame(greeting, ConversationManager.CurrentNode);
            Assert.AreEqual(21, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(regard + ChoirOffering.Regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.AreEqual(42, TradeSystem.GetDrams(walker));
            Assert.AreEqual(keeperDrams, TradeSystem.GetDrams(amai));
            CollectionAssert.AreEquivalent(gifts, walker.GetPart<InventoryPart>().Objects);
            Assert.IsEmpty(shelf.Objects);
            Assert.Less(KeeperQuestion(), 0);
            Assert.Less(OfferIndex(), 0);
        }

        [TestCase(true)] [TestCase(false)]
        public void ADisplayedKeeperOfferCannotTakeBloodAfterTheWalkerMovesAwayOrBecomesTooWeak(bool moved)
        {
            var (amai, walker) = AtGrovelandsFire();
            var gifts = amai.GetPart<InventoryPart>().Objects.ToArray();
            int regard = PlayerReputation.Get(ChoirOffering.Faction);
            AskKeeper();
            int give = OfferIndex();
            Assert.GreaterOrEqual(give, 0);
            if (moved)
                Assert.True(SettlementRuntime.ActiveZone.MoveEntity(walker, 16, 10));
            else
                walker.GetStat("Hitpoints").BaseValue = 8;

            Assert.True(ConversationManager.SelectChoice(give));
            Assert.Less(OfferIndex(), 0);
            Assert.AreEqual(moved ? 29 : 8, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.IsEmpty(Held(walker));
            CollectionAssert.AreEqual(gifts, amai.GetPart<InventoryPart>().Objects);
            if (moved)
                foreach (var gift in gifts)
                    StringAssert.DoesNotContain(gift.GetDisplayName(includeStackCount: false), ConversationManager.CurrentText);
            else
                StringAssert.Contains("8 HP", ConversationManager.CurrentText);
        }

        [Test] public void HearingAboutLooseIronCanLeadToTheTermsWithoutGivingAnything()
        {
            var (tendril, walker, _) = AtTendril();
            var shelf = Held(tendril);
            PickTarget("CutIron");
            CollectionAssert.AreEqual(new[] { "Start", "End", "NoTrade" },
                ConversationManager.CurrentNode.Choices.Select(choice => choice.Target).ToArray());
            PickTarget("NoTrade");
            StringAssert.Contains("8 HP", ConversationManager.CurrentText);
            StringAssert.Contains("choir-iron ore", ConversationManager.CurrentText);
            Assert.AreEqual(24, walker.GetStat("Hitpoints").Value);
            CollectionAssert.AreEqual(shelf, Held(tendril));
        }

        [Test] public void AskingNamesOnlyThisTendrilsGoodsAndDecliningCostsNothing()
        {
            var (tendril, walker, ink) = AtTendril();
            var stock = tendril.GetPart<InventoryPart>().Objects.ToArray();
            int regard = PlayerReputation.Get(ChoirOffering.Faction), drams = TradeSystem.GetDrams(walker);
            var other = factory.CreateEntity("ChoirTendril");
            Assert.True(SettlementRuntime.ActiveZone.AddEntity(other, 12, 10));
            var secret = factory.CreateEntity("Waterskin");
            secret.GetPart<RenderPart>().DisplayName = "the stranger's waterskin";
            Assert.True(other.GetPart<InventoryPart>().AddObject(secret));

            StringAssert.DoesNotContain("vial of ink", ConversationManager.CurrentText);
            PickTarget("NoTrade");
            string terms = ConversationManager.CurrentText;
            StringAssert.Contains("8 HP", terms);
            StringAssert.Contains("vial of ink (x2)", terms);
            StringAssert.Contains("copy of The sign at the grove-edge (x2)", terms);
            StringAssert.Contains("choir-iron ore", terms);
            StringAssert.DoesNotContain(secret.GetDisplayName(), terms);
            Assert.AreEqual(terms, ConversationManager.CurrentText);
            Assert.GreaterOrEqual(OfferIndex(), 0);
            PickTarget("Start");
            StringAssert.DoesNotContain("vial of ink", ConversationManager.CurrentText);
            PickTarget("CutIron");
            StringAssert.DoesNotContain("vial of ink", ConversationManager.CurrentText);
            Assert.AreEqual(24, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.AreEqual(drams, TradeSystem.GetDrams(walker));
            CollectionAssert.AreEqual(stock, tendril.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(2, ink.GetPart<StackerPart>().StackCount);
            Assert.IsEmpty(Held(walker));
        }

        [TestCase("count")] [TestCase("same-name replacement")] [TestCase("cost")]
        public void AChangedOfferingMustBeHeardAgainBeforeItCanBeAccepted(string change)
        {
            var (tendril, walker, ink) = AtTendril();
            PickTarget("NoTrade");
            var shelf = tendril.GetPart<InventoryPart>();
            if (change == "count")
                ink.GetPart<StackerPart>().StackCount = 3;
            else if (change == "cost")
                walker.GetStat("Hitpoints").Max = 50;
            else
            {
                Assert.True(shelf.RemoveObject(ink));
                var replacement = factory.CreateEntity("InkVial");
                replacement.GetPart<StackerPart>().StackCount = 2;
                Assert.True(shelf.AddObject(replacement));
                shelf.Objects.Remove(replacement);
                shelf.Objects.Insert(0, replacement); // The visible terms are identical.
            }
            var gifts = shelf.Objects.ToArray();
            int regard = PlayerReputation.Get(ChoirOffering.Faction), drams = TradeSystem.GetDrams(walker);
            Assert.True(ConversationManager.SelectChoice(OfferIndex()));
            Assert.AreEqual("NoTrade", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(24, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.IsEmpty(Held(walker));
            CollectionAssert.AreEqual(gifts, shelf.Objects);

            int cost = change == "cost" ? 10 : 8;
            StringAssert.Contains(cost + " HP", ConversationManager.CurrentText);
            StringAssert.Contains(change == "count" ? "vial of ink (x3)" : "vial of ink (x2)", ConversationManager.CurrentText);
            Assert.True(ConversationManager.SelectChoice(OfferIndex()));
            Assert.AreEqual("Offered", ConversationManager.CurrentNode.ID);
            Assert.AreEqual(24 - cost, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(regard + ChoirOffering.Regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.AreEqual(drams, TradeSystem.GetDrams(walker));
            CollectionAssert.AreEquivalent(gifts, walker.GetPart<InventoryPart>().Objects);
            Assert.IsEmpty(shelf.Objects);
        }

        [Test] public void ThePaidOfferingStillFallsAtYourFeetWhenYourPackIsFull()
        {
            var (tendril, walker, _) = AtTendril();
            var ore = tendril.GetPart<InventoryPart>().Objects.Single(item => item.BlueprintName == "ChoirIron");
            walker.GetPart<InventoryPart>().MaxWeight = 0;
            PickTarget("NoTrade");
            Assert.True(ConversationManager.SelectChoice(OfferIndex()));
            Assert.AreEqual(16, walker.GetStatValue("Hitpoints"));
            var zone = SettlementRuntime.ActiveZone;
            Assert.AreSame(zone.GetEntityCell(walker), zone.GetEntityCell(ore));
            Assert.IsEmpty(Held(tendril));
        }

        [Test] public void WeakOrEmptyOffersAskForNoPaymentAndAnAbsentTendrilRevealsNothing()
        {
            var (tendril, walker, _) = AtTendril(8);
            PickTarget("NoTrade");
            StringAssert.Contains("8 HP", ConversationManager.CurrentText);
            StringAssert.Contains("Keep your blood", ConversationManager.CurrentText);
            Assert.AreEqual(-1, OfferIndex());

            PickTarget("Start");
            walker.GetStat("Hitpoints").BaseValue = 24;
            PickTarget("NoTrade");
            Assert.True(SettlementRuntime.ActiveZone.MoveEntity(walker, 15, 10));
            Assert.True(ConversationManager.SelectChoice(OfferIndex()));
            Assert.AreEqual("NoTrade", ConversationManager.CurrentNode.ID);
            StringAssert.DoesNotContain("vial of ink", ConversationManager.CurrentText);
            Assert.AreEqual(-1, OfferIndex());
            Assert.AreEqual(24, walker.GetStatValue("Hitpoints"));
            Assert.AreEqual(3, Held(tendril).Length);

            PickTarget("Start");
            Assert.True(SettlementRuntime.ActiveZone.MoveEntity(walker, 11, 10));
            var shelf = tendril.GetPart<InventoryPart>();
            foreach (var item in shelf.Objects.ToArray()) shelf.RemoveObject(item);
            PickTarget("NoTrade");
            StringAssert.Contains("empty", ConversationManager.CurrentText);
            Assert.AreEqual(-1, OfferIndex());
            PickTarget("Start");
        }

        [Test] public void TheChoirKeepsAShelfButSellsNothing()
        {
            var tendril = factory.CreateEntity("ChoirTendril"); var walker = Walker();
            Assert.NotNull(tendril.GetPart<TraderPart>(), "the renewing shelf stays (cathedral, restock and art rely on it)");
            Assert.IsNotEmpty(Held(tendril), "precondition: the tendril holds its stock");
            Assert.False(ConversationManager.CanTrade(tendril), "no [Let's trade.] with the Choir");
            var item = tendril.GetPart<InventoryPart>().Objects[0];
            Assert.False(TradeSystem.CanBeTraded(item, walker, tendril, "Buy"), "nothing is bought from the Choir");
            Assert.False(TradeSystem.CanBeTraded(factory.CreateEntity("Starapple"), walker, tendril, "Sell"), "nothing is sold to it");
            var merchant = factory.CreateEntity("Merchant");
            Assert.True(ConversationManager.CanTrade(merchant), "counter-check: a merchant still trades");
            Assert.True(TradeSystem.CanBeTraded(factory.CreateEntity("Starapple"), walker, merchant, "Sell"));
        }

        [Test] public void AnOfferingCostsBloodAndGivesWhatTheTendrilHolds()
        {
            var tendril = factory.CreateEntity("ChoirTendril"); var walker = Walker();
            var held = Held(tendril);
            int rep = PlayerReputation.Get(ChoirOffering.Faction);
            Assert.IsNull(ConversationActions.ExecuteRequired("OfferToChoir", tendril, walker, ""));
            Assert.AreEqual(6, ChoirOffering.Cost(walker), "a fifth of thirty");
            Assert.AreEqual(24, walker.GetStat("Hitpoints").Value);
            CollectionAssert.AreEquivalent(held, Held(walker), "what it held, it gives");
            CollectionAssert.Contains(Held(walker), "Codex11", "the Choir's codex is given, not sold");
            CollectionAssert.IsEmpty(Held(tendril));
            Assert.AreEqual(rep + ChoirOffering.Regard, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "trade", Kind = "ChoirOffering", Limit = 5 }).Records.Count);
        }

        /// <summary>An emptied tendril asks nothing: a second offering costs no blood until its shelf renews.</summary>
        [Test] public void AnEmptyTendrilAsksNothing()
        {
            var tendril = factory.CreateEntity("ChoirTendril"); var walker = Walker();
            ConversationActions.ExecuteRequired("OfferToChoir", tendril, walker, "");
            int hp = walker.GetStat("Hitpoints").Value, rep = PlayerReputation.Get(ChoirOffering.Faction);
            Assert.AreEqual("nothing_to_give", ConversationActions.ExecuteRequired("OfferToChoir", tendril, walker, ""));
            Assert.AreEqual(hp, walker.GetStat("Hitpoints").Value);
            Assert.AreEqual(rep, PlayerReputation.Get(ChoirOffering.Faction), "no regard for an empty gesture");
            tendril.GetPart<InventoryPart>().AddObject(factory.CreateEntity("InkVial"));
            Assert.IsNull(ConversationActions.ExecuteRequired("OfferToChoir", tendril, walker, ""), "counter-check: a renewed shelf gives again");
        }

        /// <summary>The offering never kills, and a walker with too little left changes nothing.</summary>
        [TestCase(6)] [TestCase(1)]
        public void AWalkerTooWeakToGiveChangesNothing(int hp)
        {
            var tendril = factory.CreateEntity("ChoirTendril"); var walker = Walker(hp);
            var held = Held(tendril); int rep = PlayerReputation.Get(ChoirOffering.Faction);
            Assert.AreEqual("too_weak", ConversationActions.ExecuteRequired("OfferToChoir", tendril, walker, ""));
            Assert.AreEqual(hp, walker.GetStat("Hitpoints").Value);
            Assert.IsEmpty(Held(walker));
            CollectionAssert.AreEqual(held, Held(tendril));
            Assert.AreEqual(rep, PlayerReputation.Get(ChoirOffering.Faction));
            Assert.IsNull(ConversationActions.ExecuteRequired("OfferToChoir", tendril, Walker(7), ""), "counter-check: one more point is enough");
        }

        [Test] public void TheConversationOffersTheOffering()
        {
            var conversation = ConversationLoader.Get("ChoirTendril_1");
            Assert.NotNull(conversation);
            var node = conversation.Nodes.Single(n => n.ID == "NoTrade");
            Assert.True(node.Choices.Any(c => c.Actions != null && c.Actions.Any(a => a.Key == "OfferToChoir")));
            Assert.True(conversation.Nodes.Single(n => n.ID == "Start").Choices.Any(c => c.Target == "NoTrade"));
        }
    }
}
