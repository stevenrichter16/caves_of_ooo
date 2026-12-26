using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S59: people pass on what they have seen the world do. Each line can be reached by talking, and is true.</summary>
    public class UsefulTalkTests : BeastFixture
    {
        static ConversationData Talk(string file, string id) => JsonUtility.FromJson<ConversationFileData>(File.ReadAllText(
            Path.Combine(Application.dataPath, "Resources/Content/Conversations/" + file + ".json"))).Conversations.Single(c => c.ID == id);
        static bool Has(List<ConversationParam> gates) => gates != null && gates.Count > 0;

        [TestCase("FriendlyNPCs", "Merchant_1", "Advice", "a magpie walked it home")]
        [TestCase("FriendlyNPCs", "Farmer_1", "CropTalk", "A wet bed will stand it once")]
        [TestCase("FriendlyNPCs", "WellKeeper_1", "WaterTalk", "a soaked coat counts")]
        [TestCase("FriendlyNPCs", "Tinker_1", "AboutWork", "freeze right through")]
        [TestCase("Wardens", "Warden_1", "Creatures", "Carry a flame")]
        [TestCase("Wardens", "Warden_1", "AboutVillage", "what people saw")]
        [TestCase("Shopkeepers", "Shop_Weaponsmith", "Advice", "drinks up whatever you dip it in")]
        [TestCase("Shopkeepers", "Shop_Armorer", "Advice", "Metal lets lightning in")]
        [TestCase("Shopkeepers", "Shop_Apothecary", "Advice", "without coughing")]
        [TestCase("Shopkeepers", "Shop_Arcanist", "Advice", "takes your first blast")]
        [TestCase("Hermits", "Hermit_Herbalist", "Rumor", "Raw meat cooks")]
        [TestCase("Hermits", "Hermit_Lamplighter", "Rumor", "the ground they were given")]
        [TestCase("Morrowfast", "Morrowfast_Hesta", "Path", "an open flame")]
        [TestCase("Morrowfast", "Morrowfast_Sella", "Stock", "stop for it")]
        public void TheLine_IsReachedByAskingAndStaysShort(string file, string id, string node, string words)
        {
            var talk = Talk(file, id); var said = talk.GetNode(node); StringAssert.Contains(words, said.Text); Assert.LessOrEqual(said.Text.Length, 480);
            var open = talk.GetNode("Start").Choices.Where(c => !Has(c.Predicates)).Select(c => c.Target).ToList();
            for (int i = 0; i < open.Count; i++) if (talk.GetNode(open[i]) is { } next) open.AddRange(next.Choices.Where(c => !Has(c.Predicates) && !open.Contains(c.Target)).Select(c => c.Target).Distinct());
            CollectionAssert.Contains(open, node); Assert.IsTrue(said.Choices.Any(c => c.Target == "Start"));
        }

        [Test] public void WhatTheySayAboutCreatures_IsWhatCreaturesDo()
        {
            Assert.IsTrue(Factory.CreateEntity("CaveBear").HasTag(FireShy.Tag)); Assert.IsFalse(Factory.CreateEntity("MarlbackScrabbler").HasTag(FireShy.Tag));
            StringAssert.Contains("Meat", Factory.CreateEntity("CaveBear").GetPart<DrawnToPart>().What); Assert.IsTrue(Factory.CreateEntity("DriedMeat").HasTag("Meat"));
            Assert.IsTrue(Factory.CreateEntity("SkeletalSentry").HasPart<KeepsPostPart>()); Assert.IsTrue(Factory.CreateEntity("Rotling").HasPart<GasImmunityPart>());
            Assert.AreEqual("Shiny", Factory.CreateEntity("Magpie").GetPart<AIHoarderPart>().TargetTag); Assert.IsTrue(Factory.CreateEntity("GoldCoin").HasTag("Shiny"));
        }
        [Test] public void TheDroversNote_SaysWhatTheFireIsFor()
        {
            string note = File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Documents/CodexDocuments.json")); StringAssert.Contains("nothing on four legs will come past the stones", note);
            Assert.IsTrue(IgnitionSources.Hot(Factory.CreateEntity("Campfire")));
        }
    }
}
