using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CarryReadoutRed : FiftyWorldFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public void WholeLoadCapacityInTheDetailAgreesWithThePickup(bool insideBox)
        {
            var food = Place("DriedMeat", 10, 10);
            food.GetPart<StackerPart>().StackCount = 2;
            var fullWeight = InventoryPart.GetItemWeight(food);
            Pack.MaxWeight = Pack.GetCarriedWeight() + fullWeight - 1;
            Entity box = null;
            if (insideBox)
            {
                box = Place("Chest");
                Assert.True(Zone.RemoveEntity(food));
                var contents = box.GetPart<ContainerPart>();
                Assert.False(contents.IsLocked);
                Assert.True(contents.AddItem(food));
                Zone.GetEntityCell(box).IsVisible = Zone.GetEntityCell(box).Explored = true;
            }
            else Zone.GetEntityCell(food).IsVisible = Zone.GetEntityCell(food).Explored = true;
            string detail = InventoryDecisionDetails.Loot(Actor, Zone, food, box);
            Assert.That(detail, Is.Not.Null);
            Assert.That(detail, Does.Contain("hard capacity"));
            Assert.That(detail, Does.Not.Contain("You can carry this item."));
        }
    }
}
