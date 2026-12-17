using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class PeatWorksStillRecoveryTests
    {
        [TestCase("bleeding", true)]
        [TestCase("poison", true)]
        [TestCase("both and gas", true)]
        [TestCase("gas", false)]
        [TestCase("expired", false)]
        [TestCase("low HP", false)]
        [TestCase("well", false)]
        [TestCase("swapped", false)]
        [TestCase("withdrawn", false)]
        [TestCase("rented", false)]
        [TestCase("reserved", false)]
        public void FieldDressingAtPickupOnlyTreatsAnActiveLocalNeed(string condition, bool uses)
        {
            var (buyer, box, dressing) = StockGuestBox("SoddenFieldDressing", 2);
            var menu = Menu(box);
            var offer = menu.SingleOrDefault(row => row.Name == "OfferPickupDressing");
            Assert.NotNull(offer, "An owner can offer one of the stored dressings.");
            StringAssert.Contains("ordinary poison", offer.Hint);
            Assert.True(InventorySystem.PerformAction(player, box, offer.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
            StringAssert.Contains("field dressing", DoorOffer(buyer).Hint);
            var order = ReachBank(buyer, true);
            var store = box.GetPart<ContainerPart>();
            var hp = buyer.GetStat("Hitpoints");
            hp.BaseValue = condition == "low HP" ? 11 : hp.Max;
            int before = hp.Value;
            bool gas = condition.Contains("gas");
            if (gas) Assert.True(buyer.ApplyEffect(new PoisonedByGasEffect { Duration = 5 }));
            if (condition == "bleeding" || condition == "both and gas") Assert.True(buyer.ApplyEffect(new BleedingEffect()));
            if (condition is not ("gas" or "well" or "low HP" or "bleeding"))
            {
                var dose = new PoisonedEffect();
                Assert.True(buyer.ApplyEffect(dose));
                if (condition == "expired") dose.Duration = 0;
            }
            if (condition == "rented") dressing.AddPart(new RentalPart());
            if (condition == "reserved") dressing.AddPart(new LocalPorterReservationPart { OrderID = "other" });
            if (condition == "swapped")
            {
                Assert.True(store.RemoveItem(dressing));
                dressing = scope.Factory.CreateEntity("SoddenFieldDressing");
                dressing.GetPart<StackerPart>().StackCount = 2;
                Assert.True(store.AddItem(dressing));
            }
            if (condition == "withdrawn")
            {
                Assert.True(works.MoveEntity(player, 58, 14));
                var cancel = Menu(box).Single(a => a.Display.Contains("withdraw the dressing"));
                Assert.True(InventorySystem.PerformAction(player, box, cancel.Command, works));
            }
            AIBoredEvent.Check(buyer);
            Assert.AreSame(works.GetCell(57, uses ? 13 : 12), works.GetEntityCell(buyer));
            Assert.AreEqual(before, hp.Value);
            Assert.AreEqual(gas, buyer.HasEffect<PoisonedByGasEffect>());
            Assert.False(buyer.HasEffect<BleedingEffect>());
            if (uses) Assert.False(buyer.HasEffect<PoisonedEffect>());
            if (condition is "withdrawn" or "reserved" or "swapped" or "rented") Assert.True(buyer.HasEffect<PoisonedEffect>());
            Assert.AreEqual(uses, box.GetProperty("PorterMealSlip")?.Contains("field dressing") == true);
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
            Assert.AreSame(dressing, store.Contents.Single());
            Assert.AreEqual(uses ? 1 : 2, dressing.GetPart<StackerPart>().StackCount);
            for (int i = 0; i < 40; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.AreEqual(16, order.Payout);
        }

        sealed class LockOnTreatment : Part
        {
            public ContainerPart Store;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EffectRemoved") Store.Locked = true;
                return true;
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void LosingAccessDuringTreatmentRestoresTheSupplyAndBothConditions(int count)
        {
            var (buyer, box, dressing) = StockGuestBox("SoddenFieldDressing", count);
            var offer = Menu(box).Single(row => row.Name == "OfferPickupDressing");
            Assert.True(InventorySystem.PerformAction(player, box, offer.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
            var order = ReachBank(buyer, true);
            var store = box.GetPart<ContainerPart>();
            var bleeding = new BleedingEffect();
            var poison = new PoisonedEffect();
            Assert.True(buyer.ApplyEffect(bleeding));
            Assert.True(buyer.ApplyEffect(poison));
            buyer.AddPart(new LockOnTreatment { Store = store });
            AsciiFxBus.Drain();
            AIBoredEvent.Check(buyer);
            Assert.True(store.Locked);
            Assert.AreSame(poison, buyer.GetEffect<PoisonedEffect>());
            Assert.AreSame(bleeding, buyer.GetEffect<BleedingEffect>());
            Assert.True(AsciiFxBus.Drain().Any(r => r.Type == AsciiFxRequestType.AuraStart));
            Assert.AreSame(dressing, store.Contents.Single());
            Assert.AreEqual(count, dressing.GetPart<StackerPart>().StackCount);
            Assert.IsNull(box.GetProperty("PorterMealSlip"));
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
            Assert.AreEqual(16, order.Payout);
            Assert.AreSame(works.GetCell(57, 12), works.GetEntityCell(buyer));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnlyOneSharedItemIsAuthorizedAtPickup(bool chooseDressing)
        {
            var (buyer, box, meal) = StockGuestBox();
            var kit = Carry("SoddenFieldDressing");
            Assert.True(InventorySystem.PutInContainer(player, box, kit));
            var initial = Menu(box);
            var food = initial.Single(a => a.Name == "OfferPickupMeal");
            var dressing = initial.Single(a => a.Name == "OfferPickupDressing");
            Assert.True(InventorySystem.PerformAction(player, box, chooseDressing ? dressing.Command : food.Command, works));
            Assert.False(InventorySystem.PerformAction(player, box, chooseDressing ? food.Command : dressing.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
            var order = ReachBank(buyer, true);
            var hp = buyer.GetStat("Hitpoints");
            hp.BaseValue = 11;
            Assert.True(buyer.ApplyEffect(new PoisonedEffect()));
            AIBoredEvent.Check(buyer);
            Assert.AreSame(chooseDressing ? meal : kit, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(!chooseDressing, buyer.HasEffect<PoisonedEffect>());
            Assert.AreEqual(!chooseDressing, hp.Value > 11);
            Assert.AreEqual(16, order.Payout);
        }
    }
}
