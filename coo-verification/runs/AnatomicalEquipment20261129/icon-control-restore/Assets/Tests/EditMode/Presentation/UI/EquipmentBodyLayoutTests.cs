using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Slot = CavesOfOoo.Core.InventoryScreenData.EquipmentSlot;

namespace CavesOfOoo.Tests
{
    public sealed class EquipmentBodyLayoutTests
    {
        private static IReadOnlyList<Vector2Int> Build(IReadOnlyList<Slot> slots)
        {
            var type = typeof(InventoryUI).Assembly.GetType("CavesOfOoo.Rendering.EquipmentBodyLayout");
            Assert.That(type, Is.Not.Null, "The equipment view uses a shared body layout.");
            var method = type.GetMethod("Build", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            return (IReadOnlyList<Vector2Int>)method.Invoke(null, new object[] { slots });
        }

        private static Slot MakeSlot(int id, string type, int laterality = Laterality.NONE, string displayName = null)
            => new Slot
            {
                BodyPartID = id,
                SlotName = type,
                BodyPartName = displayName ?? type,
                BodyPartLaterality = laterality
            };

        [Test]
        public void AuthoredPlayerHandsKeepTheirActualSideAndBodyIndex()
        {
            var blueprints = Resources.Load<TextAsset>("Content/Blueprints/Objects");
            Assert.That(blueprints, Is.Not.Null);
            var factory = new EntityFactory();
            factory.LoadBlueprints(blueprints.text);
            var player = factory.CreateEntity("Player");
            var inventory = player.GetPart<InventoryPart>();
            var hands = player.GetPart<Body>().GetParts().Where(part => part.Type == "Hand").ToArray();
            var left = hands.Single(part => part.GetLaterality() == Laterality.LEFT);
            var right = hands.Single(part => part.GetLaterality() == Laterality.RIGHT);
            var sword = factory.CreateEntity("LongSword");
            var shield = factory.CreateEntity("Buckler");
            Assert.That(inventory.AddObject(sword), Is.True);
            Assert.That(inventory.AddObject(shield), Is.True);
            Assert.That(inventory.EquipToBodyPart(sword, left), Is.True);
            Assert.That(inventory.EquipToBodyPart(shield, right), Is.True);
            var slots = InventoryScreenData.BuildEquipmentList(player, inventory);
            var coordinates = Build(slots);
            int leftIndex = slots.FindIndex(slot => slot.BodyPartID == left.ID);
            int rightIndex = slots.FindIndex(slot => slot.BodyPartID == right.ID);

            Assert.That(leftIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(rightIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(leftIndex, Is.Not.EqualTo(rightIndex));
            Assert.That(slots[leftIndex].EquippedItem, Is.SameAs(sword));
            Assert.That(slots[rightIndex].EquippedItem, Is.SameAs(shield));
            Assert.That(coordinates.Count, Is.EqualTo(slots.Count));
            Assert.That(coordinates[leftIndex].x, Is.EqualTo(0));
            Assert.That(coordinates[rightIndex].x, Is.EqualTo(2));
            Assert.That(coordinates[leftIndex].y, Is.EqualTo(coordinates[rightIndex].y));
        }

        [Test]
        public void CoordinatesStayIndexedByTheSuppliedSlotsEvenWhenTheNamesAndOrderAreMisleading()
        {
            var left = MakeSlot(83, "Hand", Laterality.LEFT, "right hand label");
            var right = MakeSlot(21, "Hand", Laterality.RIGHT, "left hand label");
            var head = MakeSlot(9, "Head");
            var torso = MakeSlot(42, "Body");

            var shuffled = Build(new[] { right, torso, left, head });
            var ordered = Build(new[] { head, torso, left, right });

            Assert.That(shuffled[0], Is.EqualTo(ordered[3]));
            Assert.That(shuffled[1], Is.EqualTo(ordered[1]));
            Assert.That(shuffled[2], Is.EqualTo(ordered[2]));
            Assert.That(shuffled[3], Is.EqualTo(ordered[0]));
            Assert.That(shuffled[0].x, Is.EqualTo(2));
            Assert.That(shuffled[2].x, Is.EqualTo(0));
            Assert.That(shuffled[3].y, Is.LessThan(shuffled[1].y));
            Assert.That(shuffled[1].y, Is.LessThan(shuffled[2].y));
            Assert.That(new[] { right.BodyPartID, torso.BodyPartID, left.BodyPartID, head.BodyPartID },
                Is.EqualTo(new[] { 21, 42, 83, 9 }));
        }

        [Test]
        public void ExtraAndDuplicateLimbsStayDistinctInTheirSideAndLayer()
        {
            var slots = new[]
            {
                MakeSlot(40, "Hand", Laterality.LEFT | Laterality.HIND, "claw"),
                MakeSlot(61, "Hand", Laterality.RIGHT | Laterality.FORE, "claw"),
                MakeSlot(31, "Hand", Laterality.LEFT | Laterality.FORE, "claw"),
                MakeSlot(22, "Hand", Laterality.LEFT | Laterality.FORE, "claw"),
                MakeSlot(47, "Hand", Laterality.LEFT | Laterality.FORE | Laterality.LOWER, "claw")
            };

            var coordinates = Build(slots);

            Assert.That(coordinates, Is.EqualTo(Build(slots)));
            Assert.That(coordinates.Distinct().Count(), Is.EqualTo(slots.Length));
            Assert.That(coordinates.Select(point => point.x), Is.EqualTo(new[] { 0, 2, 0, 0, 0 }));
            Assert.That(coordinates[1].y, Is.EqualTo(coordinates[2].y));
            Assert.That(coordinates[2].y, Is.LessThan(coordinates[3].y));
            Assert.That(coordinates[3].y, Is.LessThan(coordinates[4].y));
            Assert.That(coordinates[4].y, Is.LessThan(coordinates[0].y));
            Assert.That(coordinates.Select(point => point.y).Distinct().OrderBy(row => row),
                Is.EqualTo(Enumerable.Range(0, 4)));
        }

        [Test]
        public void UnknownSlotsStayReachableAndMissingEntriesDoNotReserveCellsOrRows()
        {
            var slots = new[]
            {
                MakeSlot(15, "Mantle"),
                null,
                MakeSlot(27, "Hand", Laterality.LEFT),
                MakeSlot(35, "Uncatalogued"),
                MakeSlot(41, null),
                MakeSlot(56, "Mantle")
            };

            var coordinates = Build(slots);
            var real = coordinates.Where((_, index) => slots[index] != null).ToArray();

            Assert.That(coordinates.Count, Is.EqualTo(slots.Length));
            Assert.That(coordinates[1], Is.EqualTo(new Vector2Int(-1, -1)));
            Assert.That(coordinates[2], Is.EqualTo(new Vector2Int(0, 0)), "A missing companion hand creates no ghost slot.");
            Assert.That(real.Distinct().Count(), Is.EqualTo(5));
            Assert.That(real.Select(point => point.y).Distinct().OrderBy(row => row),
                Is.EqualTo(Enumerable.Range(0, 3)));
            Assert.That(real.Where(point => point.y == 1).Select(point => point.x), Is.EqualTo(new[] { 0, 1, 2 }),
                "The first unknown band uses all three available columns in supplied order.");
        }

        [Test]
        public void EmptyAndSparseAnatomiesDoNotInventOtherRegions()
        {
            Assert.That(Build(null), Is.Empty);
            Assert.That(Build(new Slot[0]), Is.Empty);
            Assert.That(Build(new Slot[] { null }), Is.EqualTo(new[] { new Vector2Int(-1, -1) }));

            var slots = new[]
            {
                MakeSlot(4, "Back"),
                MakeSlot(20, "Foot", Laterality.RIGHT),
                MakeSlot(12, "Foot", Laterality.LEFT)
            };
            var coordinates = Build(slots);
            Assert.That(coordinates.Count, Is.EqualTo(3));
            Assert.That(coordinates[0].y, Is.EqualTo(0));
            Assert.That(coordinates[1], Is.EqualTo(new Vector2Int(2, 1)));
            Assert.That(coordinates[2], Is.EqualTo(new Vector2Int(0, 1)));
        }
    }
}
