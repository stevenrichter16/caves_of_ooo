using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>A killing changes a faction's opinion only when someone who would tell that faction saw it.</summary>
    public sealed class KillWitnessTests
    {
        static EntityFactory factory;
        Zone zone; Entity player;

        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void Setup()
        {
            FactionManager.Initialize(Resources.Load<TextAsset>("Content/Data/Factions").text);
            foreach (string faction in FactionManager.GetAllFactions()) PlayerReputation.Set(faction, 0);
            MessageLog.Clear(); Diag.ResetAll(); Diag.SetChannel("faction", true);
            zone = new Zone("kill-witness"); player = Put("Player", 10, 10);
            foreach (var cell in zone.Cells) { cell.Explored = true; cell.IsVisible = true; }
        }
        [TearDown] public void TearDown() { Diag.SetChannel("faction", false); FactionManager.Reset(); }

        Entity Put(string blueprint, int x, int y)
        {
            var e = factory.CreateEntity(blueprint); Assert.NotNull(e, blueprint); Assert.True(zone.AddEntity(e, x, y));
            if (e.GetPart<BrainPart>() is BrainPart brain) brain.CurrentZone = zone;
            return e;
        }
        void Kill(Entity victim, Entity killer = null) => CombatSystem.HandleDeath(victim, killer ?? player, zone);
        static int Rep(string faction) => PlayerReputation.Get(faction);
        static string Log => string.Join("\n", MessageLog.GetRecent(30));
        static int Records(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "faction", Kind = kind, Limit = 20 }).Records.Count;

        [Test] public void AnUnseenKillingChangesNoOpinionAndSaysSo()
        {
            Kill(Put("Merchant", 11, 10));
            foreach (string faction in FactionManager.GetAllFactions()) Assert.Zero(Rep(faction), faction);
            StringAssert.DoesNotContain("reputation", Log); StringAssert.Contains("No one", Log);
            Assert.AreEqual(1, Records("KillingUnseen")); Assert.Zero(Records("KillingSeen"));
        }

        [Test] public void ANeighbourWhoSawItTellsAndIsNamed()
        {
            var farmer = Put("Farmer", 14, 10); Kill(Put("Merchant", 11, 10));
            Assert.AreEqual(-10, Rep("Villagers")); StringAssert.Contains(farmer.GetDisplayName() + " saw you", Log);
            Assert.AreEqual(1, Records("KillingSeen")); Assert.Zero(Records("KillingUnseen"));
        }

        [Test] public void AWitnessThePlayerCannotSeeIsNotNamed()
        {
            var farmer = Put("Farmer", 14, 10); zone.GetCell(14, 10).IsVisible = false; Kill(Put("Merchant", 11, 10));
            Assert.AreEqual(-10, Rep("Villagers")); StringAssert.DoesNotContain(farmer.GetDisplayName() + " saw", Log); StringAssert.Contains("Someone saw you", Log);
        }

        [Test] public void AWallOrDistanceHidesIt()
        {
            for (int y = 0; y < Zone.Height; y++) Put("StoneWall", 13, y);
            Put("Farmer", 14, 10); Put("Farmer", 1, 10).GetPart<BrainPart>().SightRadius = 8;
            Kill(Put("Merchant", 11, 10)); Assert.Zero(Rep("Villagers"));
        }

        [Test] public void SeeingTheBodyFallIsNotSeeingWhoDidIt()
        {
            // The victim dies in the open; whoever did it is behind the wall.
            for (int y = 0; y < Zone.Height; y++) Put("StoneWall", 13, y);
            Put("Farmer", 18, 10); Kill(Put("Merchant", 16, 10));
            Assert.Zero(Rep("Villagers")); Assert.AreEqual(1, Records("KillingUnseen"));
        }

        [TestCase("PetDog")] [TestCase("Magpie")] [TestCase("DomesticRabbit")] [TestCase("Tatterjay")] [TestCase("Viper")] [TestCase("Reedfrog")]
        public void AnimalsTellNoOne(string animal)
        {
            Put(animal, 12, 10); Kill(Put("Merchant", 11, 10)); Assert.Zero(Rep("Villagers"));
        }

        [TestCase("VillageChild")] [TestCase("GleanersPorter")] [TestCase("Warden")] [TestCase("ConcordFactor")] [TestCase("TentRightHost")] [TestCase("RecensionScribe")]
        public void AnyPersonOnSpeakingTermsWithTheVictimsPeopleTells(string person)
        {
            Put(person, 12, 10); Kill(Put("Merchant", 11, 10)); Assert.AreEqual(-10, Rep("Villagers"));
        }

        [Test] public void AnEnemyOfTheVictimsPeopleDoesNotTellThem()
        {
            Put("DesertBandit", 12, 10); Kill(Put("Merchant", 11, 10));
            Assert.Zero(Rep("Villagers")); Assert.AreEqual(5, Rep("OutlandRaiders"), "but their own side hears of it");
        }

        [Test] public void AGoodDeedNeedsAWitnessToo()
        {
            Kill(Put("DesertBandit", 11, 10)); Assert.Zero(Rep("Villagers")); Assert.Zero(Rep("OutlandRaiders"));
            Put("Farmer", 13, 10); Kill(Put("DesertBandit", 11, 10)); Assert.AreEqual(5, Rep("Villagers")); Assert.Zero(Rep("OutlandRaiders"));
        }

        [Test] public void AnEnemyKilledAloneIsNotCalledAMurder()
        {
            PlayerReputation.Set("OutlandRaiders", -100); Kill(Put("DesertBandit", 11, 10)); StringAssert.DoesNotContain("No one", Log);
        }

        [Test] public void BeastsLearnFromBeastsAndNobodyElse()
        {
            Put("ConcordFactor", 13, 10); Kill(Put("Viper", 11, 10)); Assert.Zero(Rep("Beasts"));
            Put("CaveBear", 13, 11); Kill(Put("Viper", 11, 10)); Assert.AreEqual(-10, Rep("Beasts"));
        }

        [Test] public void YourOwnCompanionKeepsItQuiet()
        {
            var friend = Put("Farmer", 12, 10); Assert.True(friend.GetPart<BrainPart>().SetPartyLeader(player));
            Kill(Put("Merchant", 11, 10)); Assert.Zero(Rep("Villagers"));
        }

        [Test] public void ASleeperOrADeadManSawNothing()
        {
            Put("Farmer", 12, 10).ApplyEffect(new AsleepByGasEffect()); Kill(Put("Farmer", 12, 11), killer: Put("Viper", 13, 13));
            Kill(Put("Merchant", 11, 10)); Assert.Zero(Rep("Villagers"));
        }

        [Test] public void AKillingByAnyoneElseIsNotYours()
        {
            Put("Farmer", 12, 10); Kill(Put("Merchant", 11, 10), Put("Viper", 11, 11)); Assert.Zero(Rep("Villagers"));
            StringAssert.DoesNotContain("saw you", Log); StringAssert.DoesNotContain("No one", Log);
        }

        [Test] public void ASacredBeastIsMournedOnlyIfAPersonSaw()
        {
            Kill(Put("SimaSteward", 11, 10)); Assert.Zero(Rep("CatacombFolk")); StringAssert.DoesNotContain("seed-bringer", Log);
            Put("CatacombWarden", 13, 10); Kill(Put("SimaSteward", 11, 10)); Assert.AreEqual(-10, Rep("CatacombFolk")); StringAssert.Contains("seed-bringer", Log);
        }

        [Test] public void TheVictimsOwnValueStillDecidesHowMuch()
        {
            Put("PlaqueTender", 13, 10); Kill(Put("CatacombWarden", 11, 10)); Assert.AreEqual(-150, Rep("CatacombFolk"));
        }
    }
}
