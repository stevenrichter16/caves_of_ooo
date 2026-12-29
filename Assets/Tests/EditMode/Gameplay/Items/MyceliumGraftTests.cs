using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MyceliumGraftTests
    {
        EntityFactory factory;

        [SetUp]
        public void SetUp()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
        }

        [TestCase("ShortSword", MyceliumKind.None)]
        [TestCase("LongSword", MyceliumKind.None)]
        [TestCase("TemperedLongSword", MyceliumKind.None)]
        [TestCase("Greatsword", MyceliumKind.None)]
        [TestCase("Sporeblade", MyceliumKind.Sporefan)]
        public void PatternsAreReversibleAndDoNotChangeCombatOrOtherBlades(string id, MyceliumKind native)
        {
            var blade = factory.CreateEntity(id);
            var other = factory.CreateEntity(id);
            var weapon = blade.GetPart<MeleeWeaponPart>();
            var parts = blade.Parts.ToArray();
            var stats = (weapon.Attributes, weapon.BaseDamage, weapon.PenBonus, weapon.HitBonus,
                weapon.OnHitEffectsRaw, weapon.EmitGasOnHitRaw);
            Assert.AreEqual(native, MyceliumGraft.Read(blade));
            foreach (var kind in new[] { MyceliumKind.Sporefan, MyceliumKind.Bloodroot,
                MyceliumKind.ChoirCrown, MyceliumKind.FairyRing })
            {
                Assert.True(MyceliumGraft.TryApply(blade,kind));
                Assert.AreEqual(kind, MyceliumGraft.Read(blade));
                Assert.AreEqual(native, MyceliumGraft.Read(other));
                Assert.AreEqual(stats, (weapon.Attributes, weapon.BaseDamage, weapon.PenBonus, weapon.HitBonus,
                    weapon.OnHitEffectsRaw, weapon.EmitGasOnHitRaw));
                CollectionAssert.AreEqual(parts, blade.Parts);
            }
            Assert.True(ItemExamineService.TryDescribeDetails(blade,out var text));
            StringAssert.Contains("Fairy Ring",text);
            Assert.False(blade.GetPart<StackerPart>().CanStackWith(other));
            Assert.True(MyceliumGraft.TryApply(blade,MyceliumKind.None));
            Assert.AreEqual(native, MyceliumGraft.Read(blade));
            Assert.False(blade.IntProperties.ContainsKey(MyceliumGraft.Property));
            Assert.True(blade.GetPart<StackerPart>().CanStackWith(other));
        }

        [Test]
        public void RejectsUnrelatedItemsAndMalformedChoices()
        {
            foreach (var id in new[] { "FlamingSword", "IceSword", "LoanerLongsword", "Claymore",
                "PalimpsestBlade", "ChoirSpine", "Dagger", "Hatchet" })
            {
                var item = factory.CreateEntity(id);
                Assert.False(MyceliumGraft.TryApply(item,MyceliumKind.Sporefan),id);
                Assert.AreEqual(MyceliumKind.None,MyceliumGraft.Read(item),id);
            }
            var sword = factory.CreateEntity("LongSword");
            Assert.False(MyceliumGraft.TryApply(sword,(MyceliumKind)55));
            sword.AddPart(new EnhancementChoirIron());
            Assert.False(MyceliumGraft.TryApply(sword,MyceliumKind.FairyRing));
            Assert.AreEqual(MyceliumKind.None,MyceliumGraft.Read(null));
        }

        [Test]
        public void TendrilGraftsOnlyTheEquippedSwordAndRechecksTheHand()
        {
            ConversationLoader.Reset();
            try
            {
                ConversationLoader.LoadFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                    "Resources/Content/Conversations/RotChoir.json")));
                var teacher = factory.CreateEntity("ChoirTendril");
                var actor = factory.CreateEntity("Player");
                var blade = factory.CreateEntity("LongSword");
                var nodes = ConversationLoader.Get("ChoirTendril_1").Nodes;
                Assert.True(nodes.Single(n=>n.ID=="AboutChoir").Choices.Any(c=>c.Target=="MyceliumGraft"));
                var choices = nodes.Single(n=>n.ID=="MyceliumGraft").Choices;
                var patterns = choices.Where(c=>c.Target=="Grafted").ToArray();
                var remove = choices.Single(c=>c.Actions?.Any(a=>a.Value=="None")==true);
                Assert.AreEqual(4,patterns.Length);
                Assert.True(actor.GetPart<InventoryPart>().AddObject(blade));
                Assert.False(ConversationPredicates.CheckAll(patterns[0].Predicates,teacher,actor));
                Assert.True(InventorySystem.Equip(actor,blade));
                Assert.False(ConversationPredicates.CheckAll(remove.Predicates,teacher,actor));
                foreach (var p in patterns)
                {
                    Assert.True(ConversationPredicates.CheckAll(p.Predicates,teacher,actor));
                    Assert.True(ConversationActions.TryExecuteAll(p.Actions,teacher,actor));
                    Assert.AreEqual(p.Actions.Single().Value,MyceliumGraft.Read(blade).ToString());
                    Assert.False(ConversationPredicates.CheckAll(p.Predicates,teacher,actor));
                }
                Assert.False(ConversationActions.TryExecute("GraftMycelium",teacher,actor,"unknown"));
                Assert.True(ConversationPredicates.CheckAll(remove.Predicates,teacher,actor));
                Assert.True(ConversationActions.TryExecuteAll(remove.Actions,teacher,actor));
                Assert.True(InventorySystem.UnequipItem(actor,blade));
                Assert.False(ConversationActions.TryExecuteAll(patterns[0].Actions,teacher,actor));
                Assert.AreEqual(MyceliumKind.None,MyceliumGraft.Read(blade));
            }
            finally { ConversationLoader.Reset(); }
        }

        [Test]
        public void PatternStaysOnTheIndividualWeaponAcrossSaveAndLoad()
        {
            using var scope = new HotbarSaveFixture(false,false);
            var state = HotbarSaveFixture.MakeState(0);
            var blade = factory.CreateEntity("Greatsword");
            Assert.True(MyceliumGraft.TryApply(blade,MyceliumKind.ChoirCrown));
            Assert.True(state.ZoneManager.ActiveZone.AddEntity(blade,4,4));
            var loaded = HotbarSaveFixture.RoundTrip(state);
            var restored = loaded.ZoneManager.ActiveZone.GetCell(4,4).Objects.Single(e=>e.ID==blade.ID);
            Assert.AreEqual(MyceliumKind.ChoirCrown,MyceliumGraft.Read(restored));
        }
    }
}
