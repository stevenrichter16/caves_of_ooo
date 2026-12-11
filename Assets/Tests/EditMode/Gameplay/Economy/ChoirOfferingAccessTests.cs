using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// What the blood offering actually gates on, pinned before
    /// Docs/FEN-CHOIR-IRON-THIRD-OPTION.md claims anything about it. The sketch had said
    /// a walker "in good standing" could give blood and receive the shelf; these tests
    /// establish that standing is not a gate at all, which changes what sparing the grove
    /// can honestly be said to protect.
    /// </summary>
    public sealed class ChoirOfferingAccessTests
    {
        private EntityFactory factory;

        [SetUp]
        public void SetUp()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            FactionManager.Initialize();
            PlayerReputation.Reset();
            MessageLog.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            PlayerReputation.Reset();
            FactionManager.Reset();
        }

        private Entity Tendril()
        {
            var tendril = factory.CreateEntity("ChoirTendril");
            Assert.AreEqual(ChoirOffering.Faction, FactionManager.GetFaction(tendril), "the tendril is Choir");
            Assert.IsTrue(tendril.GetPart<InventoryPart>().AddObject(factory.CreateEntity("ChoirIron")),
                "put the ore the Fen's jobs want on its shelf");
            return tendril;
        }

        private static void SetAttitude(PlayerReputation.Attitude wanted)
        {
            PlayerReputation.Reset();
            int step = wanted switch
            {
                PlayerReputation.Attitude.Loved => 200,
                PlayerReputation.Attitude.Liked => 60,
                PlayerReputation.Attitude.Disliked => -60,
                PlayerReputation.Attitude.Hated => -200,
                _ => 0
            };
            if (step != 0) PlayerReputation.Modify(ChoirOffering.Faction, step);
            Assert.AreEqual(wanted, PlayerReputation.GetAttitude(ChoirOffering.Faction), "fixture must reach the standing");
        }

        // ════════════════════════════════════════════════════════════════════
        // Standing is not a gate
        // ════════════════════════════════════════════════════════════════════

        [TestCase(PlayerReputation.Attitude.Loved)]
        [TestCase(PlayerReputation.Attitude.Liked)]
        [TestCase(PlayerReputation.Attitude.Neutral)]
        [TestCase(PlayerReputation.Attitude.Disliked)]
        [TestCase(PlayerReputation.Attitude.Hated)]
        public void TheOfferingIsOpenAtEveryStanding(PlayerReputation.Attitude attitude)
        {
            SetAttitude(attitude);
            var tendril = Tendril();
            var walker = factory.CreateEntity("Player");
            Assert.IsTrue(ChoirOffering.CanOffer(tendril), $"the offering must stand at {attitude}");
            Assert.IsNull(ChoirOffering.Offer(tendril, walker), $"and go through at {attitude}");
            Assert.AreEqual(1, walker.GetPart<InventoryPart>().Objects
                .Count(item => item?.BlueprintName == "ChoirIron"), "the walker receives the ore");
        }

        /// <summary>Counter: an empty shelf is the only thing that closes it.</summary>
        public void AnEmptyShelfIsTheOnlyRefusal()
        {
            var tendril = factory.CreateEntity("ChoirTendril");
            Assert.IsFalse(ChoirOffering.CanOffer(tendril), "nothing held, nothing offered");
        }

        /// <summary>
        /// Standing does not close the conversation either: every Choir speaker that has
        /// one is tagged SpeaksToHostiles, so even open hostility leaves the offering
        /// reachable. Canon's reason is in ConversationManager: the Choir does not do enmity.
        /// </summary>
        [Test]
        public void EveryChoirSpeakerWithAConversationTalksToHostiles()
        {
            var speakers = new List<string>();
            foreach (var name in factory.Blueprints.Keys)
            {
                var made = factory.CreateEntity(name);
                if (made == null || FactionManager.GetFaction(made) != ChoirOffering.Faction) continue;
                if (made.GetPart<ConversationPart>() == null) continue;
                speakers.Add(name);
                Assert.IsTrue(made.HasTag("SpeaksToHostiles"),
                    $"{name} speaks for the Choir, so hostility must not silence it");
            }
            Assert.IsNotEmpty(speakers, "there must be Choir speakers at all");
            TestContext.WriteLine($"Choir speakers that talk at any standing: {string.Join(", ", speakers)}");
        }

        // ════════════════════════════════════════════════════════════════════
        // What it costs, and what it can actually yield
        // ════════════════════════════════════════════════════════════════════

        [Test]
        public void TheOfferingCostsAFifthOfHealthAndPaysFiveRegard()
        {
            var tendril = Tendril();
            var walker = factory.CreateEntity("Player");
            var hp = walker.GetStat("Hitpoints");
            Assert.AreEqual(40, hp.Max, "the shipped player has 40 maximum health");
            Assert.AreEqual(8, ChoirOffering.Cost(walker), "a fifth of it");
            int before = PlayerReputation.Get(ChoirOffering.Faction);
            Assert.IsNull(ChoirOffering.Offer(tendril, walker));
            Assert.AreEqual(32, hp.Value, "the soil takes the eight");
            Assert.AreEqual(before + ChoirOffering.Regard, PlayerReputation.Get(ChoirOffering.Faction));
        }

        /// <summary>
        /// Counter: a walker who cannot spare the blood is refused and loses nothing. This
        /// is the offering's real gate, and it is health, not reputation.
        /// </summary>
        [Test]
        public void AWalkerTooWeakToGiveIsRefusedAndKeepsEverything()
        {
            var tendril = Tendril();
            var walker = factory.CreateEntity("Player");
            walker.GetStat("Hitpoints").BaseValue = ChoirOffering.Cost(walker);
            Assert.AreEqual("too_weak", ChoirOffering.Offer(tendril, walker));
            Assert.AreEqual(1, tendril.GetPart<InventoryPart>().Objects.Count, "the shelf keeps the ore");
            Assert.AreEqual(0, PlayerReputation.Get(ChoirOffering.Faction), "and no regard is earned");
        }

        /// <summary>
        /// The offering cannot be aimed at choir-iron, and neither can shopping. Exactly
        /// two trader tables stock the ore at all — the tendril's at 45% and an arcanist's
        /// at 30% — and the five shrine keepers hold none. Every existing legal route to
        /// the ore is therefore a chance, which is the gap a reclamation route would fill.
        /// </summary>
        [Test]
        public void TheOreIsAChanceOnTwoShelvesAndNotOnTheKeepers()
        {
            LootTableRegistry.ResetForTests();
            LootTableRegistry.InitializeFromJsonSources(Directory
                .GetFiles(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot"), "*.json")
                .OrderBy(path => path).Select(File.ReadAllText));
            try
            {
                var holding = new List<string>();
                foreach (var name in new[] { "ChoirStock", "GnomeStock", "ArcanistStock", "TinkerStock",
                    "MorrowfastProvisionerStock", "SmithStock", "GeneralStock" })
                {
                    var table = LootTableRegistry.Get(name);
                    if (table == null) continue;
                    var ore = table.Entries.FirstOrDefault(entry => entry.Blueprint == "ChoirIron");
                    TestContext.WriteLine($"{name,-28} {(ore == null ? "no choir-iron" : $"choir-iron at {ore.Chance}%")}");
                    if (ore != null) holding.Add(name);
                }
                CollectionAssert.AreEquivalent(new[] { "ChoirStock", "ArcanistStock" }, holding,
                    "only the tendril and the arcanist stock the ore, and both only sometimes");
                Assert.AreEqual(45, LootTableRegistry.Get("ChoirStock").Entries
                    .First(entry => entry.Blueprint == "ChoirIron").Chance);

                var keeper = factory.CreateEntity("Mogu");
                Assert.AreEqual(ChoirOffering.Faction, FactionManager.GetFaction(keeper), "Mogu is a Choir keeper");
                Assert.AreEqual("GnomeStock", keeper.GetPart<TraderPart>()?.StockTable,
                    "and keeps the table that holds no iron");
                Assert.AreEqual("ChoirStock", factory.CreateEntity("ChoirTendril").GetPart<TraderPart>()?.StockTable,
                    "the tendril is the one Choir shelf that can hold it");
            }
            finally { LootTableRegistry.ResetForTests(); }
        }
        // ════════════════════════════════════════════════════════════════════
        // 5C — Choir standing does not reach another counter
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// The sketch claimed that sparing the grove improves prices at neighbouring
        /// merchants. It does not: TradeSystem.GetFactionModifier reads the standing of
        /// the trader's OWN faction, and nothing propagates one faction's standing into
        /// another. Pinned against the two counters an early Fen walker actually uses.
        /// </summary>
        [Test]
        public void ChoirStandingLeavesEveryOtherCountersPricesAlone()
        {
            var ore = factory.CreateEntity("ChoirIron");
            var spike = factory.CreateEntity("IronSpikeComponent");
            var others = new List<Entity>();
            foreach (string blueprint in new[] { "Weaponsmith", "Tinker", "Villager", "Innkeeper" })
            {
                var made = factory.Blueprints.ContainsKey(blueprint) ? factory.CreateEntity(blueprint) : null;
                if (made != null && FactionManager.GetFaction(made) != ChoirOffering.Faction) others.Add(made);
            }
            Assert.IsNotEmpty(others, "at least one non-Choir counter must exist to compare");

            TestContext.WriteLine("Choir standing   trader                     faction        buy ore   sell spike");
            var quotes = new Dictionary<string, (int buy, int sell)>();
            foreach (var attitude in new[] { PlayerReputation.Attitude.Hated, PlayerReputation.Attitude.Neutral,
                PlayerReputation.Attitude.Loved })
            {
                SetAttitude(attitude);
                foreach (var trader in others)
                {
                    double performance = 0.35;
                    var pair = (TradeSystem.GetBuyPrice(ore, performance, trader),
                        TradeSystem.GetSellPrice(spike, performance, trader));
                    TestContext.WriteLine($"{attitude,-15}  {trader.GetDisplayName(),-25}  "
                        + $"{FactionManager.GetFaction(trader),-13}  {pair.Item1,7}   {pair.Item2,10}");
                    string key = trader.ID ?? trader.GetDisplayName();
                    if (quotes.TryGetValue(key, out var first))
                        Assert.AreEqual(first, pair, $"{trader.GetDisplayName()}'s prices must not move with Choir standing");
                    else quotes[key] = pair;
                }
            }
            PlayerReputation.Reset();
        }

        /// <summary>
        /// What Choir standing does change, so the sketch can say something true instead.
        /// Four dug veins reach Disliked, and a disliked Choir is hostile — but the
        /// offering keeps working, because every Choir speaker talks to hostiles.
        /// </summary>
        [Test]
        public void WhatChoirStandingActuallyChanges()
        {
            var player = factory.CreateEntity("Player");
            var tendril = Tendril();
            TestContext.WriteLine($"one dug vein costs {GroveLaw.DigRepLoss}; fire costs {GroveLaw.FireRepLoss};"
                + $" one blood offering pays +{ChoirOffering.Regard}.");
            TestContext.WriteLine("");
            TestContext.WriteLine("veins dug   standing   attitude    Choir hostile   offering open");
            PlayerReputation.Reset();
            for (int dug = 0; dug <= 11; dug++)
            {
                if (dug > 0) PlayerReputation.Modify(ChoirOffering.Faction, GroveLaw.DigRepLoss);
                int standing = PlayerReputation.Get(ChoirOffering.Faction);
                var attitude = PlayerReputation.GetAttitude(ChoirOffering.Faction);
                bool hostile = FactionManager.IsHostile(tendril, player);
                bool open = ChoirOffering.CanOffer(tendril);
                if (dug <= 1 || dug == 4 || dug == 10 || dug == 11)
                    TestContext.WriteLine($"{dug,9}   {standing,8}   {attitude,-9}   {hostile,-13}   {open}");
                Assert.IsTrue(open, "the offering stays open at every standing the law can reach");
            }
            Assert.IsTrue(tendril.HasTag("SpeaksToHostiles"), "which only works because the tendril talks to hostiles");
            PlayerReputation.Reset();
        }


        /// <summary>
        /// §9's discovery defect: the decision happens at the seam, with a pick in hand,
        /// and the vein's own reader named buying and named the Choir's law but never
        /// named the Choir's gift — the one legal route that spares the grove. It does
        /// now, and it still promises nothing, because the gift is whatever the shelf
        /// holds.
        /// </summary>
        [Test]
        public void Receipts_TheVeinNamesAllThreeRoutesAndPromisesNothing()
        {
            var vein = factory.CreateEntity("ChoirIronVein");
            Assert.IsNotNull(vein, "the vein blueprint must exist");
            string staged = RegionalSituations.VeinAdvice;
            TestContext.WriteLine($"the vein's own text: {vein.GetPart<ExaminablePart>()?.Text}");
            TestContext.WriteLine("");
            TestContext.WriteLine($"what the iron situation adds:{staged}");

            Assert.That(staged, Does.Contain("brought or bought elsewhere"), "buying is still named");
            Assert.That(staged, Does.Contain("Choir's law"), "and so is the cost of digging");
            Assert.That(staged.ToLowerInvariant(), Does.Contain("blood"),
                "and now the gift that spares the grove, which nothing told the player about");
            foreach (string promise in new[] { "will give you the ore", "guarantees", "always" })
                Assert.That(staged, Does.Not.Contain(promise),
                    "the gift is whatever the shelf holds, so the reader must not promise ore");
        }

        /// <summary>
        /// The three routes side by side, measured rather than described: what each one
        /// costs, whether it can be aimed, and what it does to the grove and to standing.
        /// </summary>
        [Test]
        public void Receipts_TheThreeRoutesToChoirIron()
        {
            var walker = factory.CreateEntity("Player");
            int health = walker.GetStat("Hitpoints")?.Value ?? 0;
            var tendril = Tendril();
            var arcanist = factory.CreateEntity("Player");   // a stand-in purse for the quote only
            TradeSystem.SetDrams(arcanist, 130);
            var ore = factory.CreateEntity("ChoirIron");
            double performance = TradeSystem.GetTradePerformance(walker);
            int buy = TradeSystem.GetBuyPrice(ore, performance, null, 1);

            TestContext.WriteLine($"a walker of {health} health, trade performance {performance:0.00},"
                + $" and one ore worth {TradeSystem.GetItemValue(ore)}; both iron jobs pay 24 drams and fire clay.");
            TestContext.WriteLine("");
            TestContext.WriteLine($"{"route",-14} {"what it costs",-26} {"can you aim it?",-16} {"grove",-10} standing");
            TestContext.WriteLine($"{"buy",-14} {buy + " drams, at a 30% shelf",-26} {"no",-16} {"untouched",-10} unchanged");
            TestContext.WriteLine($"{"mine",-14} {"one action",-26} {"yes",-16} {"cut",-10} {GroveLaw.DigRepLoss}");
            TestContext.WriteLine($"{"offer blood",-14} {ChoirOffering.Cost(walker) + " health, 45% shelf",-26} {"no",-16} {"untouched",-10} +{ChoirOffering.Regard}");

            int before = PlayerReputation.Get(ChoirOffering.Faction);
            Assert.IsTrue(ChoirOffering.CanOffer(tendril), "a Choir speaker holding something can give it");
            Assert.IsNull(ChoirOffering.Offer(tendril, walker), "the offering has to go through");
            int after = walker.GetStat("Hitpoints")?.Value ?? 0;
            TestContext.WriteLine("");
            TestContext.WriteLine($"offering measured: health {health} -> {after},"
                + $" Choir regard {before} -> {PlayerReputation.Get(ChoirOffering.Faction)},"
                + $" and the shelf it emptied held {walker.GetPart<InventoryPart>().Objects.Count} thing(s).");
            Assert.Less(after, health, "blood is the price");
            Assert.Greater(PlayerReputation.Get(ChoirOffering.Faction), before, "and it is remembered");
            Assert.Greater(buy, 24, "buying still pays more than the job it finishes");
        }
    }
}
