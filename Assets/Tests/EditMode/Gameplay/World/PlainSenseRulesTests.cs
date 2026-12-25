using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>S30-S32 (Docs/SYSTEMIC-DEPTH.md): gas immunity works, fire cooks whatever a hearth
    /// would cook and all of it, and a creature lying in wait does not snore.</summary>
    public sealed class PlainSenseRulesTests : FiftyWorldFixture
    {
        static string Data(string folder) => Path.Combine(Application.dataPath, "Resources/Content/Data", folder);

        [SetUp] public void Rules()
        {
            GasRegistry.InitializeFromJsonSources(Directory.GetFiles(Data("GasDefinitions"), "*.json").Select(File.ReadAllText));
            MaterialReactionResolver.InitializeFromJsonSources(Directory.GetFiles(Data("MaterialReactions"), "*.json").Select(File.ReadAllText));
        }
        [TearDown] public void Clear() { GasRegistry.ResetForTests(); MaterialReactionResolver.InitializeFromJsonSources(null); }

        static bool Affected(Entity target, string gasType)
        {
            var e = GameEvent.New("CheckGasCanAffect"); e.SetParameter("GasType", (object)gasType);
            return target.FireEventAndRelease(e);
        }

        [TestCase("Rotling", "Poison")] [TestCase("SporeShambler", "FungalSpores")]
        public void ACreatureOfTheGasIsNotHurtByIt(string creature, string gas)
            => Assert.False(Affected(Factory.CreateEntity(creature), gas));

        [TestCase("Rotling", "Cryo")] [TestCase("SporeShambler", "Poison")] [TestCase("Villager", "Poison")]
        public void OtherGasesAndOtherCreaturesAreUnchanged_Counter(string creature, string gas)
            => Assert.True(Affected(Factory.CreateEntity(creature), gas));

        Entity Heated(string blueprint, int count, float temperature)
        {
            var food = Place(blueprint);
            if (count > 1) food.GetPart<StackerPart>().StackCount = count;
            var heat = food.GetPart<ThermalPart>(); Assert.NotNull(heat, blueprint + " cannot be warmed"); heat.Temperature = temperature;
            MaterialReactionResolver.EvaluateReactions(food, Zone);
            return Zone.GetCell(11, 10).Objects.Single(e => e.HasTag("Food"));
        }

        [TestCase("RawMeat", "CookedMeat")] [TestCase("Starapple", "RoastedStarapple")] [TestCase("LakePerch", "RoastedLakePerch")]
        [TestCase("CutlassPerch", "RoastedCutlassPerch")] [TestCase("Mushroom", "RoastedMushroom")]
        [TestCase("Emberwheat", "ToastedEmberwheat")] [TestCase("Hearthbulb", "RoastedHearthbulb")]
        public void HeatOnTheGroundCooksWhatAHearthCooks(string raw, string cooked)
        {
            var food = Heated(raw, 3, 200f);
            Assert.AreEqual(cooked, food.BlueprintName); Assert.AreEqual(3, food.GetPart<StackerPart>().StackCount, "all of it");
        }

        [TestCase("Mushroom")] [TestCase("RawMeat")]
        public void AWarmDayCooksNothing_Counter(string raw) => Assert.AreEqual(raw, Heated(raw, 3, 60f).BlueprintName);

        [TestCase("DuneLurker")] [TestCase("CanopyStrangler")] [TestCase("Riverwarden")] [TestCase("OldRiverwarden")]
        public void WhatLiesInWaitDoesNotSnore(string creature)
            => Assert.AreEqual(0, Factory.CreateEntity(creature).GetPart<AIAmbushPart>().SleepParticleInterval);

        [Test] public void ASleeperStillDoes_Counter()
            => Assert.Greater(Factory.CreateEntity("SleepingTroll").GetPart<AIAmbushPart>().SleepParticleInterval, 0);
    }
}
