using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S54: a liquid that saves a life, throws a blow back or mends its wearer says so,
    /// the wearer's status names what it does, and the journal keeps it. No rule here is new.</summary>
    public class StrangeLiquidTests : BeastFixture
    {
        void Coat(Entity who, string liquid) => who.ApplyEffect(new LiquidCoveredEffect(liquid, 40), null, Zone);
        void Hit(Entity who, int amount, Entity by = null, string element = null)
        { var blow = new Damage(amount); if (element != null) blow.AddAttribute(element); CombatSystem.ApplyDamage(who, blow, by, Zone); }
        static int Hp(Entity who) => who.GetStatValue("Hitpoints", 0);
        static string Status(Entity who) => EffectDescriber.Describe(who.GetEffect<LiquidCoveredEffect>());
        string[] Learnt => WorldLessons.Read(Actor).ToArray();

        // ---- the outcome is told ----
        [Test] public void AKillingBlowUndoneByAMemoryBath_IsTold_AndTheBathIsSpent()
        {
            Coat(Actor, "memory-bath"); MessageLog.Clear(); Hit(Actor, 99999);
            Assert.AreEqual(5000, Hp(Actor)); StringAssert.Contains("would have killed you", Said); StringAssert.Contains("memory bath", Said);
            Assert.AreEqual(1, Log.Count(m => m.Contains("would have killed")));
        }
        [Test] public void ABlowThatWouldNotHaveKilled_SaysNothingOfTheBath()
        { Coat(Actor, "memory-bath"); MessageLog.Clear(); Hit(Actor, 10); StringAssert.DoesNotContain("memory bath", Said); Assert.IsEmpty(Learnt); }
        [Test] public void AKillingBlowOnSomeoneElse_IsToldOfThem()
        {
            var bear = Beast("CaveBear", 14); Coat(bear, "memory-bath"); MessageLog.Clear(); Hit(bear, 99999, Actor);
            Assert.Greater(Hp(bear), 0); StringAssert.Contains("would have killed " + bear.GetDisplayName(), Said);
        }
        [Test] public void NothingIsTold_OfWhatHappensOutOfSight()
        {
            var bear = Beast("CaveBear", 14); Coat(bear, "memory-bath"); Zone.GetCell(14, 10).IsVisible = false; MessageLog.Clear(); Hit(bear, 99999);
            Assert.Greater(Hp(bear), 0); StringAssert.DoesNotContain("memory bath", Said); Assert.IsEmpty(Learnt);
        }
        [Test] public void AMirroredBlow_IsTold_WithWhatItDid()
        {
            var bear = Beast("CaveBear", 11); Hale(bear); Coat(Actor, "choir-mirror-mucilage"); MessageLog.Clear(); Hit(Actor, 20, bear);
            Assert.AreEqual(490, Hp(bear)); StringAssert.Contains("throws 10 damage back at " + bear.GetDisplayName(), Said);
        }
        [Test] public void ABlowTheMirrorThrowsAtYou_SaysYou()
        {
            var bear = Beast("CaveBear", 11); Hale(bear); Coat(bear, "choir-mirror-mucilage"); int before = Hp(Actor); MessageLog.Clear(); Hit(bear, 20, Actor);
            Assert.AreEqual(before - 10, Hp(Actor)); StringAssert.Contains("throws 10 damage back at you", Said);
        }
        [TestCase("water")] [TestCase("oil")] public void AnOrdinaryLiquid_ThrowsNothingBack_AndSaysNothing(string liquid)
        { var bear = Beast("CaveBear", 11); Hale(bear); Coat(Actor, liquid); MessageLog.Clear(); Hit(Actor, 20, bear); Assert.AreEqual(500, Hp(bear)); StringAssert.DoesNotContain("back at", Said); Assert.IsEmpty(Learnt); }
        [Test] public void AMirrorAgainstNobody_SaysNothing()
        { Coat(Actor, "choir-mirror-mucilage"); MessageLog.Clear(); Hit(Actor, 20); StringAssert.DoesNotContain("throws", Said); Assert.IsEmpty(Learnt); }
        [Test] public void AShockThatDoesNothing_IsTold()
        { Coat(Actor, "veined-pulse-mycelium"); MessageLog.Clear(); Hit(Actor, 20, null, "Electric"); Assert.AreEqual(5000, Hp(Actor)); StringAssert.Contains("veined pulse mycelium", Said); }
        [Test] public void AnotherElement_IsNotStopped_NorTold()
        { Coat(Actor, "veined-pulse-mycelium"); MessageLog.Clear(); Hit(Actor, 20, null, "Cold"); Assert.Less(Hp(Actor), 5000); StringAssert.DoesNotContain("mycelium", Said); }
        [Test] public void ALacquerThatWillNotLetABlowKill_IsTold()
        { Coat(Actor, "held-breath-lacquer"); MessageLog.Clear(); Hit(Actor, 99999); Assert.AreEqual(5000, Hp(Actor)); StringAssert.Contains("would have killed you", Said); }
        [TestCase(true)] [TestCase(false)] public void BeingSentSliding_IsToldOnlyIfItHappened(bool room)
        {
            int x = room ? 10 : Zone.Width - 1; Zone.MoveEntity(Actor, x, 10); // the edge of the map stops a slide
            var bear = Beast("CaveBear", x - 1); Coat(Actor, "pebble-sundew-dew"); MessageLog.Clear(); Hit(Actor, 5, bear);
            Assert.AreEqual(room ? 11 : x, Zone.GetEntityPosition(Actor).x); Assert.AreEqual(room, Said.Contains("sliding"), Said);
        }
        [Test] public void ATurnWoundBack_IsTold_AndAQuietTurnIsNot()
        {
            Coat(Actor, "felling-counter-resin"); MessageLog.Clear(); Actor.FireEventAndRelease(GameEvent.New("EndTurn")); StringAssert.DoesNotContain("wound back", Said);
            Hit(Actor, 30); Actor.FireEventAndRelease(GameEvent.New("EndTurn")); Assert.AreEqual(5000, Hp(Actor)); StringAssert.Contains("30 HP", Said); StringAssert.Contains("wound back", Said);
        }

        // ---- and remembered ----
        [Test] public void WhatALiquidDid_IsLearntOnce_AndSurvivesASave()
        {
            Coat(Actor, "memory-bath"); Hit(Actor, 99999); Assert.AreEqual(1, Notes.Length); Assert.AreEqual(1, Learnt.Length); StringAssert.Contains("memory bath", Learnt[0].ToLowerInvariant());
            Actor.RemoveEffect<LiquidCoveredEffect>(); Coat(Actor, "memory-bath"); Hit(Actor, 99999); Assert.AreEqual(1, Notes.Length); Assert.AreEqual(1, Learnt.Length);
            Assert.AreEqual(Learnt, WorldLessons.Read(Reload(Actor)).ToArray());
        }
        [Test] public void EachLiquidIsItsOwnLesson()
        { var bear = Beast("CaveBear", 11); Hale(bear); Coat(Actor, "memory-bath"); Hit(Actor, 99999); Actor.RemoveEffect<LiquidCoveredEffect>(); Coat(Actor, "choir-mirror-mucilage"); Hit(Actor, 20, bear); Assert.AreEqual(2, Learnt.Length); }
        [Test] public void MendingInAConvalessenceSpring_IsLearnt()
        {
            Actor.GetStat("Hitpoints").BaseValue = 100; Coat(Actor, "convalessence"); MessageLog.Clear(); var turn = GameEvent.New("BeginTakeAction"); turn.SetParameter("Zone", (object)Zone); Actor.FireEventAndRelease(turn);
            Assert.AreEqual(104, Hp(Actor)); Assert.AreEqual(1, Learnt.Length); StringAssert.Contains("4 HP", Learnt[0]);
        }
        [Test] public void MendingNothing_TeachesNothing()
        { Coat(Actor, "convalessence"); var turn = GameEvent.New("BeginTakeAction"); turn.SetParameter("Zone", (object)Zone); Actor.FireEventAndRelease(turn); Assert.IsEmpty(Learnt); }

        // ---- the status names it ----
        [TestCase("memory-bath", "memory bath", "one killing blow")] [TestCase("choir-mirror-mucilage", "choir-mirror mucilage", "50% of each blow")]
        [TestCase("convalessence", "convalessence", "4 HP a turn")] [TestCase("water", "water", "40% off fire")] [TestCase("water", "water", "shocks bite deeper")]
        [TestCase("acid", "acid", "3 acid damage a turn")] [TestCase("honey", "honey", "Agility -2, DV -3")] [TestCase("oil", "oil", "Fire bites deeper")]
        [TestCase("lantern-beetle-ichor", "lantern-beetle ichor", "light")] [TestCase("held-breath-lacquer", "held-breath lacquer", "Holds its wearer still")]
        public void WearingIt_SaysWhatItDoes(string liquid, string name, string what)
        { Coat(Actor, liquid); StringAssert.Contains(name, Status(Actor)); StringAssert.Contains(what, Status(Actor)); }
        [TestCase("water", "HP")] [TestCase("water", "blow")] [TestCase("oil", "shocks")] [TestCase("memory-bath", "damage a turn")] [TestCase("acid", "light")]
        public void AndNothingItDoesNot(string liquid, string not) { Coat(Actor, liquid); StringAssert.DoesNotContain(not, Status(Actor)); }
        [Test] public void EveryShippedLiquidThatDoesSomething_SaysSo()
        {
            foreach (var file in System.IO.Directory.GetFiles(System.IO.Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/LiquidDefinitions"), "*.json"))
            {
                var def = LiquidRegistry.Get(System.IO.Path.GetFileNameWithoutExtension(file)); Assert.NotNull(def, file);
                bool strange = def.ReflectPercent > 0 || def.DeathAnchorPercent > 0 || def.PreventDeath || def.HpRewindOnTurnEnd || def.KnockbackOnHit || def.LightRadius > 0
                    || def.BlockAction || !string.IsNullOrEmpty(def.ImmuneElement) || def.PerTurnDamage?.Amount != null && def.PerTurnDamage.Amount != 0
                    || def.StatModifiers?.Any(m => m.Delta != 0) == true || def.ResistanceModifiers?.Any(m => m.Delta != 0) == true;
                string words = EffectDescriber.Describe(new LiquidCoveredEffect(def.Id, 5));
                if (strange) Assert.Greater(words.Split('.').Length, 2, def.Id + ": " + words);
                Assert.IsTrue(words.All(c => c < 127), words);
            }
        }
        [Test] public void AStrangePoolLooksLikeSomething()
        {
            foreach (string pool in new[] { "MirrorMucilagePool", "MemoryBathPool", "ConvalescencePool" })
            {
                var text = Factory.CreateEntity(pool).GetPart<ExaminablePart>().Description; Assert.IsNotEmpty(text ?? "", pool);
                foreach (string told in new[] { "HP", "%", "damage", "killing", "reflect", "heal" }) StringAssert.DoesNotContain(told, text, pool + " gives the answer away");
            }
        }
    }
}
