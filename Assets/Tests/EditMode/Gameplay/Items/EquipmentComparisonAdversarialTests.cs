using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class EquipmentComparisonAdversarialTests
    {
        EntityFactory factory;
        Entity actor;
        InventoryPart inventory;
        Body body;
        [SetUp] public void Setup()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
            actor = factory.CreateEntity("Player"); inventory = actor.GetPart<InventoryPart>(); body = actor.GetPart<Body>();
        }
        Entity Carry(string id)
        {
            var item = factory.CreateEntity(id); Assert.That(inventory.AddObject(item), Is.True); return item;
        }
        bool Describe(Entity item, out string text)
        {
            var type = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.EquipmentComparisonService");
            Assert.That(type, Is.Not.Null);
            object[] args = { actor, item, null, null };
            bool result = (bool)type.GetMethod("TryDescribe").Invoke(null, args);
            text = (string)args[2]; return result;
        }
        string Text(Entity item) { Assert.That(Describe(item, out string text), Is.True); return text; }

        static string[] Attacks(Entity who, CavesOfOoo.Core.Inventory.Planning.EquipPlan plan, bool preview)
        {
            var method = typeof(CombatSystem).GetMethod(preview ? "PreviewHandAttacks" : "GatherMeleeWeapons",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(method);
            var list = (System.Collections.IEnumerable)method.Invoke(null,
                new object[] { who, preview ? (object)plan : who.GetPart<Body>() });
            return list.Cast<object>().Select(slot =>
            {
                var type = slot.GetType();
                var part = (BodyPart)type.GetField("BodyPart").GetValue(slot);
                var attack = (MeleeWeaponPart)type.GetField("Weapon").GetValue(slot);
                return $"{part.ID} {attack.ParentEntity.GetDisplayName()} {type.GetField("IsPrimary").GetValue(slot)}";
            }).ToArray();
        }

        [Test]
        public void AttachedNaturalStrikeOutsideAHandKeepsItsOwnContinuationRule()
        {
            var zone = new Zone("NaturalContact");
            var target = factory.CreateEntity("Player");
            zone.AddEntity(actor, 5, 5);
            zone.AddEntity(target, 6, 5);
            var head = body.GetPartsByType("Head").First();
            var natural = new Entity { BlueprintName = "NaturalContact" };
            var contact = new MeleeWeaponPart();
            natural.AddPart(contact);
            head._DefaultBehavior = natural;
            head.FirstSlotForDefaultBehavior = true;
            Assert.True(BladeDefense.CanContinueStrike(actor, target, zone, contact));
            Assert.AreEqual(2, Attacks(actor, null, true).Length);
            head.FirstSlotForDefaultBehavior = false;
            Assert.False(BladeDefense.CanContinueStrike(actor, target, zone, contact));
        }

        [Test]
        public void ArmorByLocationUsesEveryCompatibleArmorPlacement()
        {
            int items = 0, placements = 0, outside = 0;
            foreach (var pair in factory.Blueprints.Where(b => b.Value.Parts.ContainsKey("Equippable")))
            {
                var sample = factory.CreateEntity(pair.Key);
                if (sample?.GetPart<ArmorPart>() == null) continue;
                var slots = sample.GetPart<EquippablePart>().GetSlotArray();
                var candidates = body.GetParts().Where(p => slots.Contains(p.Type) && !p.Abstract).ToList();
                int checkedHere = 0;
                foreach (var at in candidates)
                {
                    var who = factory.CreateEntity("Player");
                    var parts = who.GetPart<Body>().GetParts();
                    var target = parts.Single(p => p.Type == at.Type && p.GetDisplayName() == at.GetDisplayName());
                    var item = factory.CreateEntity(pair.Key);
                    Assert.True(who.GetPart<InventoryPart>().AddObject(item), pair.Key);
                    var plan = new CavesOfOoo.Core.Inventory.Planning.EquipPlanner().Build(who, item, target);
                    if (!plan.IsValid) continue;
                    Assert.True(InventorySystem.Equip(who, item, target), pair.Key);
                    var data = InventoryScreenData.Build(who);
                    var values = parts.Where(p => !p.Abstract && p.TargetWeight > 0)
                        .Select(p => CombatSystem.GetPartAV(who, p)).ToList();
                    string expected = values.Min() == values.Max() ? values.Min().ToString() : $"{values.Min()}-{values.Max()}";
                    Assert.AreEqual(expected, data.PlayerStats.Single(s => s.Name == "AV").Value, pair.Key);
                    foreach (var slot in data.Equipment)
                    {
                        var part = parts.Single(p => p.ID == slot.BodyPartID);
                        int? av = !part.Abstract && part.TargetWeight > 0 ? CombatSystem.GetPartAV(who, part) : (int?)null;
                        Assert.AreEqual(av, slot.HitArmor, pair.Key + " " + slot.BodyPartName);
                    }
                    ++checkedHere;
                    if (target.TargetWeight == 0) ++outside;
                }
                if (checkedHere > 0) ++items;
                placements += checkedHere;
            }
            TestContext.WriteLine($"Checked {items} armor definitions across {placements} placements, {outside} outside hit locations.");
            Assert.Positive(items);
            Assert.Positive(outside);
        }

        [Test]
        public void ArmorByLocationDoesNotLoseHiddenPartsOrInventArmorForLegacyBodies()
        {
            var shield = Carry("Buckler");
            var left = body.GetPartsByType("Hand")[0];
            Assert.True(InventorySystem.Equip(actor, shield, left));
            var shared = body.GetPartByType("Handwear");
            Assert.NotNull(shared);
            foreach (var part in body.GetParts())
                if (part != left && part != shared) part.TargetWeight = 0;
            string Armor() => InventoryScreenData.Build(actor).PlayerStats.Single(s => s.Name == "AV").Value;
            Assert.AreEqual("0-1", Armor(), "An unlisted handwear location can still be hit.");
            shared.TargetWeight = 0;
            Assert.AreEqual("1", Armor());
            left.TargetWeight = 0;
            Assert.AreEqual(CombatSystem.GetAV(actor).ToString(), Armor());
            Assert.AreEqual(1, CombatSystem.GetAV(actor), "The fallback calculation must not change.");
        }

        [Test]
        public void EveryShippedHandPlacementPredictsTheActualNextAttackSet()
        {
            var planner = new CavesOfOoo.Core.Inventory.Planning.EquipPlanner();
            int items = 0, choices = 0;
            foreach (var pair in factory.Blueprints.Where(b => b.Value.Parts.ContainsKey("Equippable")))
            {
                var sample = factory.CreateEntity(pair.Key);
                if (sample?.GetPart<EquippablePart>()?.GetSlotArray().Any(s => s.Trim() == "Hand") != true) continue;
                items++;
                foreach (int index in new[] { 0, 1 })
                {
                    var who = factory.CreateEntity("Player");
                    var item = factory.CreateEntity(pair.Key);
                    Assert.True(who.GetPart<InventoryPart>().AddObject(item), pair.Key);
                    var hands = who.GetPart<Body>().GetPartsByType("Hand");
                    var plan = planner.Build(who, item, hands[index]);
                    Assert.True(plan.IsValid, pair.Key + " " + plan.FailureReason);
                    var expected = Attacks(who, plan, true);
                    Assert.True(hands.All(h => h.Equipped == null), pair.Key);
                    Assert.True(InventorySystem.Equip(who, item, hands[index]), pair.Key);
                    var actual = Attacks(who, null, false);
                    CollectionAssert.AreEqual(actual, expected, pair.Key);
                    CollectionAssert.AreEqual(actual, Attacks(who, null, true), pair.Key);
                    Assert.AreEqual(plan.ClaimedParts.Count(p => p.Type == "Hand") > 1 ? 1 : 2, actual.Length, pair.Key);
                    choices++;
                }
            }
            TestContext.WriteLine($"Checked {items} hand blueprints and {choices} placements.");
            Assert.GreaterOrEqual(items, 45);
        }

        [Test]
        public void DisplacingBothSupportsRestoresTheOtherHandsNaturalAttackInThePreview()
        {
            var hands = body.GetPartsByType("Hand");
            var old = Carry("Greatsword");
            var light = Carry("Torch");
            Assert.True(InventorySystem.Equip(actor, old, hands[1]));
            var plan = new CavesOfOoo.Core.Inventory.Planning.EquipPlanner().Build(actor, light, hands[1]);
            var preview = Attacks(actor, plan, true);
            Assert.AreEqual(2, preview.Length);
            Assert.True(preview.All(s => s.Contains("fist")));
            Assert.True(hands.All(hand => hand.Equipped == old));
            Assert.True(InventorySystem.Equip(actor, light, hands[1]));
            CollectionAssert.AreEqual(Attacks(actor, null, false), preview);
        }

        [Test]
        public void ADetachedPrimaryHandDoesNotLeaveTheRemainingSwingSecondary()
        {
            var hands = body.GetPartsByType("Hand");
            var dagger = Carry("Dagger");
            Assert.True(InventorySystem.Equip(actor, dagger, hands[1]));
            Assert.True(body.Dismember(hands[0]));
            var preview = Attacks(actor, null, true);
            CollectionAssert.AreEqual(Attacks(actor, null, false), preview);
            Assert.AreEqual(1, preview.Length);
            StringAssert.EndsWith("dagger True", preview[0]);
        }

        [Test]
        public void ShieldHandHasNaturalAttackButSupportingMultiHandSlotDoesNot()
        {
            var shield = Carry("Buckler");
            var hands = body.GetPartsByType("Hand");
            Assert.That(InventorySystem.Equip(actor, shield, hands[0]), Is.True);
            var candidate = Carry("Dagger");
            StringAssert.Contains(hands[0].GetDisplayName() + " now: " + shield.GetDisplayName() + "; natural attack:", Text(candidate));
            Assert.That(InventorySystem.UnequipItem(actor, shield), Is.True);
            var two = Carry("DissolutionMaul"); Assert.That(InventorySystem.Equip(actor, two), Is.True);
            StringAssert.DoesNotContain("natural attack:", Text(candidate));
        }

        [Test]
        public void SharedNaturalWeaponFirstFlagMatchesActualCurrentAttackAdmission()
        {
            var hands = body.GetPartsByType("Hand");
            hands[1]._DefaultBehavior = hands[0]._DefaultBehavior;
            hands[1].FirstSlotForDefaultBehavior = false;
            string text = Text(Carry("Dagger"));
            StringAssert.Contains(hands[0].GetDisplayName() + " now: empty; natural attack:", text);
            StringAssert.Contains(hands[1].GetDisplayName() + " now: empty.", text);
        }

        [TestCase(false)] [TestCase(true)]
        public void ForeignNaturalWeaponOwnerIsRejectedWithoutBorrowingItsFacts(bool equipped)
        {
            var hand = body.GetPartsByType("Hand")[0];
            var natural = factory.CreateEntity("Dagger");
            hand._DefaultBehavior = natural; hand.FirstSlotForDefaultBehavior = true;
            var foreign = factory.CreateEntity("Player");
            if (equipped) natural.GetPart<PhysicsPart>().Equipped = foreign;
            else natural.GetPart<PhysicsPart>().InInventory = foreign;
            Assert.That(Describe(Carry("ShortSword"), out _), Is.False);
        }

        [TestCase("extra-cache")]
        [TestCase("foreign-inventory")]
        [TestCase("foreign-body-part")]
        [TestCase("double-carried-equipped")]
        public void MismatchedGraphRefusesInsteadOfPresentingAnEquipGuarantee(string mutation)
        {
            var item = Carry("Dagger"); Assert.That(InventorySystem.Equip(actor, item), Is.True);
            if (mutation == "extra-cache") inventory.EquippedItems["borrowed-slot"] = item;
            if (mutation == "foreign-inventory") inventory.ParentEntity = factory.CreateEntity("Player");
            if (mutation == "foreign-body-part") body.GetPartsByType("Hand")[0].ParentBody = factory.CreateEntity("Player").GetPart<Body>();
            if (mutation == "double-carried-equipped") inventory.Objects.Add(item);
            Assert.That(Describe(item, out _), Is.False);
        }

        [Test]
        public void ReinspectionUsesNewSlotsAndRefusesTheRemovedExactInstance()
        {
            var item = Carry("Dagger"); string first = Text(item);
            var current = Carry("DissolutionMaul"); Assert.That(InventorySystem.Equip(actor, current), Is.True);
            string second = Text(item); Assert.That(second, Is.Not.EqualTo(first));
            StringAssert.Contains(current.GetDisplayName(), second);
            Assert.That(inventory.RemoveObject(item), Is.True);
            Carry("Dagger"); // same blueprint, different owner cannot satisfy the captured selection
            Assert.That(Describe(item, out _), Is.False);
        }

        [Test]
        public void RuntimeEquippableWithoutItemTagRetainsActualFacts()
        {
            var item = Carry("LeatherCap"); item.Tags.Remove("Item");
            StringAssert.Contains("Armor value (AV)", Text(item));
        }

        [Test]
        public void ExtremeSpeedAndMalformedBonusFieldsStayFactualAndDoNotChangeStats()
        {
            var item = Carry("LeatherCap"); item.GetPart<ArmorPart>().SpeedPenalty = int.MinValue;
            item.GetPart<EquippablePart>().EquipBonuses = "bad,Agility:no,Strength:2147483648,Willpower:2";
            int bonus = actor.GetStat("Willpower").Bonus;
            string text = Text(item);
            StringAssert.Contains("Speed: +2147483648", text);
            StringAssert.Contains("Willpower +2", text);
            StringAssert.DoesNotContain("Strength +2147483648", text);
            Assert.That(actor.GetStat("Willpower").Bonus, Is.EqualTo(bonus));
        }

        [TestCase(false)] [TestCase(true)]
        public void DescriptionCallbackCannotPublishAStaleOwnerSnapshot(bool currentItem)
        {
            var candidate = Carry("Dagger");
            var observed = currentItem ? Carry("DissolutionMaul") : candidate;
            if (currentItem) Assert.That(InventorySystem.Equip(actor, observed), Is.True);
            observed.AddPart(new MutatingDescription { Change = () =>
            {
                if (currentItem) InventorySystem.UnequipItem(actor, observed);
                inventory.RemoveObject(observed);
            }});
            Assert.That(Describe(candidate, out string text), Is.False);
            Assert.That(text, Is.Null);
        }
        public sealed class MutatingDescription : IItemEnhancement
        {
            public Action Change;
            public override string GetEffectDescription() { Change?.Invoke(); return "stale description"; }
        }

        [Test]
        public void DistinctSameNamedEquippedItemsAreBothRepresented()
        {
            var a = Carry("Dagger"); var b = Carry("ShortSword");
            b.GetPart<RenderPart>().DisplayName = a.GetPart<RenderPart>().DisplayName;
            var hands = body.GetPartsByType("Hand");
            Assert.That(InventorySystem.Equip(actor, a, hands[0]), Is.True);
            Assert.That(InventorySystem.Equip(actor, b, hands[1]), Is.True);
            string text = Text(Carry("DissolutionMaul"));
            StringAssert.Contains("Damage: 1d4 per penetration", text);
            StringAssert.Contains("Damage: 1d6 per penetration", text);
            StringAssert.Contains("Displaced: " + a.GetDisplayName() + " (" + hands[0].GetDisplayName() + ")", text);
            StringAssert.Contains("Displaced: " + b.GetDisplayName() + " (" + hands[1].GetDisplayName() + ")", text);
        }
    }
}
