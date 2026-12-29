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
    /// Day to day D.4 (Docs/DAY-TO-DAY.md): cooking at a fire. Beside a campfire, hearth,
    /// oven or stove, a carried stack of raw meat, starapples or mushrooms becomes its
    /// cooked form in one action, and the cooked form heals more. Without a fire in reach
    /// nothing is offered, and a forced attempt changes nothing and says why.
    /// </summary>
    public sealed class CookingTests
    {
        private EntityFactory factory; private Zone zone; private Entity player; private EntityFactory previous;

        [SetUp] public void SetUp()
        {
            factory = new EntityFactory(); factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            previous = CookablePart.Factory; CookablePart.Factory = factory;
            zone = new Zone("CookingZone"); player = factory.CreateEntity("Player"); Assert.IsTrue(zone.AddEntity(player, 10, 10)); SettlementRuntime.ActiveZone = zone;
            MessageLog.Clear(); Diag.ResetAll();
        }
        [TearDown] public void TearDown() { CookablePart.Factory = previous; SettlementRuntime.ActiveZone = null; }

        private Entity Carry(string bp, int count)
        {
            var e = factory.CreateEntity(bp); Assert.IsNotNull(e, bp); var st = e.GetPart<StackerPart>(); if (st != null) st.StackCount = count;
            Assert.IsTrue(player.GetPart<InventoryPart>().AddObject(e)); return e;
        }
        private int Held(string bp) => player.GetPart<InventoryPart>().Objects.Where(o => o.BlueprintName == bp).Sum(o => o.GetPart<StackerPart>()?.StackCount ?? 1);
        private static InventoryActionList Offered(Entity item, Entity actor) { var list = new InventoryActionList(); var ev = GameEvent.New("GetInventoryActions"); ev.SetParameter("Actions", (object)list); ev.SetParameter("Actor", (object)actor); item.FireEventAndRelease(ev); return list; }
        private static int Count(string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = kind, Limit = 20 }).Records.Count;

        [TestCase("RawMeat", "CookedMeat")] [TestCase("Starapple", "RoastedStarapple")] [TestCase("Mushroom", "RoastedMushroom")]
        public void BesideAFire_TheWholeStackIsCooked_IntoFoodThatHealsMore(string raw, string cooked)
        {
            zone.AddEntity(factory.CreateEntity("Campfire"), 11, 10);
            var stack = Carry(raw, 3);
            Assert.IsTrue(Offered(stack, player).Actions.Any(a => a.Command == CookablePart.CookCommand), "offered beside the fire");
            Assert.IsTrue(stack.GetPart<CookablePart>().Cook(player, zone));
            Assert.AreEqual(0, Held(raw)); Assert.AreEqual(3, Held(cooked));
            Assert.AreEqual(1, Count("Cooked")); StringAssert.StartsWith("You cook", MessageLog.GetLast());
            int Max(string bp) { var (n, sides, mod) = DiceRoller.Parse(factory.CreateEntity(bp).GetPart<FoodPart>().Healing); return n * sides + mod; }
            Assert.Greater(Max(cooked), Max(raw), "the cooked form heals more");
        }

        [Test]
        public void NoFireInReach_NothingIsOffered_AndAForcedCookChangesNothing()
        {
            zone.AddEntity(factory.CreateEntity("Campfire"), 12, 10); // two cells away
            var stack = Carry("RawMeat", 2);
            Assert.IsFalse(Offered(stack, player).Actions.Any(a => a.Command == CookablePart.CookCommand));
            Assert.IsFalse(stack.GetPart<CookablePart>().Cook(player, zone));
            Assert.AreEqual(2, Held("RawMeat")); Assert.AreEqual(0, Held("CookedMeat")); StringAssert.Contains("no fire here", MessageLog.GetLast());
            StringAssert.Contains("no_fire", DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "CookRejected", Limit = 5 }).Records.Last().PayloadJson);
        }

        [Test]
        public void FoodLyingOnTheGround_IsNotCooked()
        {
            zone.AddEntity(factory.CreateEntity("Campfire"), 11, 10); var meat = factory.CreateEntity("RawMeat"); zone.AddEntity(meat, 10, 10);
            Assert.IsFalse(meat.GetPart<CookablePart>().Cook(player, zone)); Assert.AreEqual(0, Held("CookedMeat"));
        }

        [Test]
        public void CookedFood_JoinsAStackAlreadyCarried()
        {
            zone.AddEntity(factory.CreateEntity("Campfire"), 11, 10); Carry("CookedMeat", 2); var raw = Carry("RawMeat", 3);
            Assert.IsTrue(raw.GetPart<CookablePart>().Cook(player, zone));
            Assert.AreEqual(5, Held("CookedMeat")); Assert.AreEqual(1, player.GetPart<InventoryPart>().Objects.Count(o => o.BlueprintName == "CookedMeat"), "one stack");
        }

        [Test]
        public void AlreadyCookedFood_OffersNoCooking()
        {
            zone.AddEntity(factory.CreateEntity("Campfire"), 11, 10);
            Assert.IsNull(factory.CreateEntity("CookedMeat").GetPart<CookablePart>()); Assert.IsNull(factory.CreateEntity("DriedMeat").GetPart<CookablePart>());
        }

        [Test]
        public void WithoutAFactory_CookingIsRefused_Gracefully()
        {
            zone.AddEntity(factory.CreateEntity("Campfire"), 11, 10); var raw = Carry("RawMeat", 1); CookablePart.Factory = null;
            Assert.IsFalse(raw.GetPart<CookablePart>().Cook(player, zone)); Assert.AreEqual(1, Held("RawMeat"));
        }

        [Test]
        public void MorrowfastsStoveAndHearths_AreFires()
        {
            var m = OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(), 64); var town = m.GetZone(MorrowfastSceneRuntime.ZoneID);
            Assert.GreaterOrEqual(town.GetAllEntities().Count(e => e.GetPart<CampfirePart>() != null), 1, "the town has somewhere to cook");
        }
    }
}
