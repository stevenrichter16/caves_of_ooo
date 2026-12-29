using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Day to day D.3 (Docs/DAY-TO-DAY.md): water you can carry. A waterskin holds three
    /// drinks; each pushes back one stack of the Beating's parch; it fills at a well or
    /// clean standing water underfoot or beside you; refusals change nothing and say why;
    /// skins never stack; provisioners and well keepers sell them; the Salt-Vault's Field
    /// Note says to carry water.
    /// </summary>
    public sealed class WaterskinTests
    {
        private EntityFactory factory; private Zone zone; private Entity player;

        [SetUp] public void SetUp()
        {
            factory = new EntityFactory(); factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            zone = new Zone("WaterskinZone"); player = factory.CreateEntity("Player"); Assert.IsTrue(zone.AddEntity(player, 10, 10));
            MessageLog.Clear(); Diag.ResetAll();
        }

        private WaterskinPart Part(Entity s) => s.GetPart<WaterskinPart>();
        private void Parch(int stacks) { for (int i = 0; i < stacks; i++) player.ApplyEffect(new ParchedEffect()); }
        private int Stacks() => player.GetPart<StatusEffectsPart>()?.GetEffect<ParchedEffect>()?.Stacks ?? 0;
        private static InventoryActionList Offered(Entity item) { var list = new InventoryActionList(); var ev = GameEvent.New("GetInventoryActions"); ev.SetParameter("Actions", (object)list); item.FireEventAndRelease(ev); return list; }
        private static int Count(string cat, string kind) => DiagQuery.Apply(new DiagQuery.Filter { Category = cat, Kind = kind, Limit = 20 }).Records.Count;

        [Test]
        public void ANewSkin_IsFull_AndSaysSo()
        {
            var s = factory.CreateEntity("Waterskin");
            Assert.AreEqual(3, Part(s).Charges); Assert.AreEqual(3, Part(s).MaxCharges); Assert.AreEqual("waterskin (3/3)", s.GetDisplayName());
            Assert.IsTrue(s.GetPart<PhysicsPart>().Takeable);
        }

        [Test]
        public void EachDrink_PushesBackOneStackOfParch_AndSpendsOneDrink()
        {
            var s = factory.CreateEntity("Waterskin"); Parch(3); Assert.AreEqual(3, Stacks());
            Assert.IsTrue(Part(s).Drink(player)); Assert.AreEqual(2, Stacks()); Assert.AreEqual(2, Part(s).Charges); Assert.AreEqual("waterskin (2/3)", s.GetDisplayName());
            Assert.AreEqual(1, Count("event", "WaterDrunk"));
            Assert.IsTrue(Part(s).Drink(player)); Assert.IsTrue(Part(s).Drink(player));
            Assert.IsFalse(player.HasEffect<ParchedEffect>(), "three drinks, three stacks"); Assert.AreEqual("waterskin (empty)", s.GetDisplayName());
            Parch(1); Assert.IsFalse(Part(s).Drink(player), "an empty skin gives nothing"); Assert.AreEqual(1, Stacks());
        }

        [Test]
        public void WhenNotThirsty_TheWaterKeeps()
        {
            var s = factory.CreateEntity("Waterskin");
            Assert.IsFalse(Part(s).Drink(player)); Assert.AreEqual(3, Part(s).Charges); StringAssert.Contains("not thirsty", MessageLog.GetLast());
            StringAssert.Contains("not_thirsty", DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "WaterskinRejected", Limit = 5 }).Records.Last().PayloadJson);
        }

        [TestCase("Well", 11, 10, "well")] [TestCase("WaterPuddle", 10, 10, "pool")] [TestCase("WaterPuddle", 9, 11, "pool")]
        public void ItFills_AtAWellOrStandingWater_UnderfootOrBeside(string source, int x, int y, string kind)
        {
            zone.AddEntity(factory.CreateEntity(source), x, y);
            var s = factory.CreateEntity("Waterskin"); Part(s).Charges = 1;
            Assert.AreEqual(kind, WaterskinPart.WaterWithinReach(player, zone));
            Assert.IsTrue(Part(s).Fill(player, zone)); Assert.AreEqual(3, Part(s).Charges); Assert.AreEqual("waterskin (3/3)", s.GetDisplayName());
            Assert.AreEqual(1, Count("furniture", "WaterskinFilled"));
        }

        [Test]
        public void FarFromWater_ItCannotBeFilled_AndNothingChanges()
        {
            zone.AddEntity(factory.CreateEntity("WaterPuddle"), 12, 10); // two cells away: out of reach
            var s = factory.CreateEntity("Waterskin"); Part(s).Charges = 1;
            Assert.IsNull(WaterskinPart.WaterWithinReach(player, zone));
            Assert.IsFalse(Part(s).Fill(player, zone)); Assert.AreEqual(1, Part(s).Charges); StringAssert.Contains("no water here", MessageLog.GetLast());
            Assert.AreEqual(0, Count("furniture", "WaterskinFilled"));
        }

        [Test]
        public void AFullSkinOffersNoFill_AnEmptyOneNoDrink()
        {
            var full = factory.CreateEntity("Waterskin"); var cmds = Offered(full).Actions.Select(a => a.Command).ToList();
            CollectionAssert.Contains(cmds, WaterskinPart.DrinkCommand); CollectionAssert.DoesNotContain(cmds, WaterskinPart.FillCommand);
            var empty = factory.CreateEntity("Waterskin"); Part(empty).Charges = 0; cmds = Offered(empty).Actions.Select(a => a.Command).ToList();
            CollectionAssert.Contains(cmds, WaterskinPart.FillCommand); CollectionAssert.DoesNotContain(cmds, WaterskinPart.DrinkCommand);
        }

        [Test]
        public void TheInventoryActionEvent_RunsTheDrink()
        {
            var s = factory.CreateEntity("Waterskin"); Parch(2);
            var ev = GameEvent.New("InventoryAction"); ev.SetParameter("Actor", (object)player); ev.SetParameter("Command", WaterskinPart.DrinkCommand); ev.SetParameter("Zone", (object)zone);
            bool continued = s.FireEvent(ev); bool handled = ev.Handled; ev.Release();
            Assert.IsTrue(!continued || handled); Assert.AreEqual(1, Stacks()); Assert.AreEqual(2, Part(s).Charges);
        }

        [Test]
        public void TwoSkins_NeverStack_EvenAtTheSameFill()
        {
            var a = factory.CreateEntity("Waterskin"); var b = factory.CreateEntity("Waterskin");
            Assert.AreEqual(a.GetDisplayName(), b.GetDisplayName());
            Assert.IsFalse(a.GetPart<StackerPart>().CanStackWith(b), "drinks are per skin");
            // Counter-check: two tepuibone still stack.
            var t1 = factory.CreateEntity("Tepuibone"); var t2 = factory.CreateEntity("Tepuibone"); Assert.IsTrue(t1.GetPart<StackerPart>().CanStackWith(t2));
        }

        [Test]
        public void TheFill_SurvivesARoundTrip()
        {
            var s = factory.CreateEntity("Waterskin"); Parch(2); Part(s).Drink(player); Part(s).Drink(player);
            var loaded = PartRoundTripHelper.RoundTripEntity(s);
            Assert.AreEqual(1, loaded.GetPart<WaterskinPart>().Charges); Assert.AreEqual("waterskin (1/3)", loaded.GetDisplayName());
        }

        [TestCase("ProvisionerStock")] [TestCase("WellKeeperStock")] [TestCase("MorrowfastProvisionerStock")]
        public void ProvisionersAndWellKeepers_SellThem(string table)
        {
            LootTableRegistry.ResetForTests(); LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json")));
            try { Assert.IsTrue(LootTableRegistry.Get(table).Entries.Any(e => e.Blueprint == "Waterskin" && e.Chance == 100)); }
            finally { LootTableRegistry.ResetForTests(); }
        }

        [Test]
        public void TheSaltVaultFieldNote_SaysToCarryWater()
        {
            StoryletRegistry.Reset(); StoryletRegistry.LoadAll();
            try { StringAssert.Contains("carry water", StoryletRegistry.FindQuest(StillleafArchiveContent.QuestId).Stages[0].Objectives[0].Text); }
            finally { StoryletRegistry.Reset(); }
        }
    }
}
