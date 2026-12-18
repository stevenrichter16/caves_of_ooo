using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class PeatWorksStillRecoveryTests
    {
        (Entity buyer, Entity box, Entity food) StockGuestBox(string blueprint = "DriedMeat", int count = 1)
        {
            var (buyer, _, box, _) = AtBank();
            Assert.True(works.MoveEntity(player, 57, 13));
            var food = Carry(blueprint);
            if (count > 1) food.GetPart<StackerPart>().StackCount = count;
            Assert.True(InventorySystem.PutInContainer(player, box, food));
            return (buyer, box, food);
        }

        void OfferServing(Entity box)
        {
            var offer = Menu(box).SingleOrDefault(a => a.Name == "OfferPickupMeal");
            Assert.NotNull(offer, "Can I set aside one serving for the next clay pickup?");
            StringAssert.Contains("clay pickup", offer.Display);
            StringAssert.Contains("one", offer.Hint);
            Assert.False(offer.Display.Contains("Ressa"), "Don't identify a distant visitor at this box.");
            Assert.True(InventorySystem.PerformAction(player, box, offer.Command, works));
            Assert.False(InventorySystem.PerformAction(player, box, offer.Command, works));
            Assert.True(works.MoveEntity(player, 55, 4));
        }

        [Test]
        public void OneFreshlyPickedCapFeedsTheClayBuyerAndTheOtherStaysOnTheBank()
        {
            var previous = TurnManager.Active;
            try
            {
                var (buyer, _, box, _) = AtBank();
                var clock = new TurnManager();
                int season = RegionalWeather.WindowsPerSeason * RegionalWeather.WindowTicks;
                clock.AdvanceClock(3 * season - 1);
                var face = works.GetCell(45, 17);
                face.Explored = face.IsVisible = true;
                var bank = face.Objects.Single(e => e.BlueprintName == "PeatBank");
                Assert.True(works.MoveEntity(player, 45, 16));
                InventoryAction Pick() => Menu(bank).Single(a => a.Name == "PickMushroom");
                StringAssert.Contains("2 here", Pick().Display);
                Assert.True(InventorySystem.PerformAction(player, bank, Pick().Command, works));
                var food = Pack.Objects.Single(e => e.BlueprintName == "Mushroom");
                Assert.True(works.MoveEntity(player, 57, 13));
                Assert.True(InventorySystem.PutInContainer(player, box, food));
                OfferServing(box);
                var hp = buyer.GetStat("Hitpoints");
                hp.BaseValue = hp.Max - 1;
                var order = ReachBank(buyer, true);
                Assert.AreSame(food, box.GetPart<ContainerPart>().Contents.Single());
                AIBoredEvent.Check(buyer);
                Assert.AreEqual(hp.Max, hp.Value);
                Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
                Assert.AreEqual(16, order.Payout);
                Assert.True(works.MoveEntity(player, 45, 16));
                Assert.AreEqual("pick one mushroom", Pick().Display);
            }
            finally
            {
                typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null, previous);
            }
        }

        [TestCase("Starapple")]
        [TestCase("CandyCarrot")]
        [TestCase("Emberwheat")]
        [TestCase("Mushroom")]
        [TestCase("DriedMeat")]
        [TestCase("LakePerch")]
        [TestCase("RoastedLakePerch")]
        [TestCase("CutlassPerch")]
        [TestCase("RoastedCutlassPerch")]
        [TestCase("SaltCuredPerch")]
        [TestCase("WildBerries")]
        [TestCase("Honeycomb")]
        [TestCase("SaltbriarSprig")]
        [TestCase("Hearthbulb")]
        public void GuestUsesOneOfferedHealingFoodAfterThePaidLoad(string blueprint)
        {
            var (buyer, box, food) = StockGuestBox(blueprint);
            OfferServing(box);
            var hp = buyer.GetStat("Hitpoints");
            hp.BaseValue = hp.Max - 1;
            var order = ReachBank(buyer, true);
            var contents = box.GetPart<ContainerPart>().Contents;
            Assert.AreSame(food, contents.Single());
            Assert.AreEqual(16, order.Payout);
            AIBoredEvent.Check(buyer);
            Assert.AreSame(works.GetCell(57, 13), works.GetEntityCell(buyer));
            Assert.AreEqual(hp.Max, hp.Value);
            Assert.IsEmpty(contents);
            StringAssert.Contains("Ressa", box.GetProperty("PorterMealSlip"));
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
            AIBoredEvent.Check(buyer);
            Assert.AreSame(works.GetCell(57, 12), works.GetEntityCell(buyer));
            for (int i = 0; i < 32; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.AreEqual(16, order.Payout);
        }

        [TestCase("CookedMeat")]
        [TestCase("RoastedStarapple")]
        [TestCase("RoastedMushroom")]
        [TestCase("RoastedHearthbulb")]
        [TestCase("ToastedEmberwheat")]
        [TestCase("FieldMeal")]
        [TestCase("HealingTonic")]
        [TestCase("IronSpikeComponent")]
        public void NoTreatmentsOrMealsWithOtherEffectsInAnOrdinaryServing(string blueprint)
        {
            var (_, box, _) = StockGuestBox(blueprint);
            Assert.False(Menu(box).Any(a => a.Name == "OfferPickupMeal"));
        }

        [Test]
        public void ASevereWoundStillTakesPriorityOverAnOfferedMeal()
        {
            var (buyer, box, food) = StockGuestBox();
            OfferServing(box);
            buyer.GetStat("Hitpoints").BaseValue = 5;
            Assert.True(InventorySystem.PerformAction(player, buyer, DoorOffer(buyer).Command, works));
            AIBoredEvent.Check(buyer);
            Assert.True(buyer.GetPart<BrainPart>().HasGoal("RetreatGoal"));
            Assert.AreSame(works.GetCell(55, 5), works.GetEntityCell(buyer));
            Assert.Contains(food, box.GetPart<ContainerPart>().Contents);
            Assert.IsNull(box.GetProperty("PorterMealSlip"));
            Assert.AreEqual(5, buyer.GetStatValue("Hitpoints"));
        }

        [TestCase("reserved")]
        [TestCase("rented")]
        [TestCase("quest")]
        [TestCase("owned")]
        public void ProtectedStockIsNotOnOfferEvenWithAnOldChoice(string reason)
        {
            var (buyer, box, food) = StockGuestBox();
            var offer = Menu(box).Single(a => a.Name == "OfferPickupMeal");
            if (reason == "reserved") food.AddPart(new LocalPorterReservationPart { OrderID = "elsewhere" });
            if (reason == "rented") food.AddPart(new RentalPart());
            if (reason == "quest") food.SetTag("Quest");
            if (reason == "owned") food.Properties["OwnerID"] = buyer.ID;
            Assert.False(Menu(box).Any(a => a.Name == "OfferPickupMeal"));
            Assert.False(InventorySystem.PerformAction(player, box, offer.Command, works));
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
        }

        [Test]
        public void WithdrawingWhileBookedOnlyTakesTheServingOffTheTable()
        {
            var (buyer, box, food) = StockGuestBox();
            OfferServing(box);
            buyer.GetStat("Hitpoints").BaseValue = 11;
            Assert.True(InventorySystem.PerformAction(player, buyer, DoorOffer(buyer).Command, works));
            var order = works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            Assert.True(works.MoveEntity(player, 58, 14));
            var choice = Menu(box).Single(a => a.Name == "Cancel porter meal");
            Assert.True(InventorySystem.PerformAction(player, box, choice.Command, works));
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
            Assert.True(box.HasPart<LocalPorterReservationPart>());
            Assert.False(Menu(box).Any(a => a.Name == "OfferPickupMeal"));
            Assert.True(works.MoveEntity(player, 55, 4));
            for (int i = 0; i < 50; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.AreEqual(16, order.Payout);
            Assert.AreSame(food, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(11, buyer.GetStatValue("Hitpoints"));
        }

        [Test]
        public void SameBoxAndStillRememberAnOfferWhenTheGuardChangesOrTheStillLeavesSight()
        {
            var (buyer, box, food) = StockGuestBox();
            OfferServing(box);
            var still = works.GetReadOnlyEntitiesWithPart<FieldPickupPlanPart>().Single(e => e.GetPart<FieldPickupPlanPart>().Storage == box);
            var plan = still.GetPart<FieldPickupPlanPart>();
            var context = new DescribeContext { Zone = works, Viewer = player, Owner = box };
            Assert.True(works.MoveEntity(player, 58, 14));
            works.GetEntityCell(still).IsVisible = false;
            StringAssert.Contains("One dried meat", box.GetPart<PackableFixturePart>().DescribeState(context));
            works.GetEntityCell(still).IsVisible = true;
            plan.RequireLoadingGuard = !plan.RequireLoadingGuard;
            plan.Revision++;
            StringAssert.Contains("One dried meat", box.GetPart<PackableFixturePart>().DescribeState(context));
            plan.RequireLoadingGuard = !plan.RequireLoadingGuard;
            plan.Revision++;
            Assert.True(works.MoveEntity(player, 55, 4));
            StringAssert.Contains("dried meat", DoorOffer(buyer).Hint);
        }

        [TestCase("no permission")]
        [TestCase("healthy")]
        [TestCase("reserved")]
        [TestCase("locked")]
        [TestCase("now rented")]
        [TestCase("now protected")]
        [TestCase("now owned")]
        [TestCase("different item")]
        [TestCase("moved box")]
        [TestCase("revoke after loading")]
        public void UnavailableMealNeverCostsAnExtraStepOrCancelsTheSale(string reason)
        {
            var (buyer, box, food) = StockGuestBox();
            if (reason == "no permission") Assert.True(works.MoveEntity(player, 55, 4));
            else OfferServing(box);
            var hp = buyer.GetStat("Hitpoints");
            hp.BaseValue = reason == "healthy" ? hp.Max : 11;
            int before = hp.Value;
            var order = ReachBank(buyer, true);
            var store = box.GetPart<ContainerPart>();
            if (reason == "different item")
            {
                Assert.True(store.RemoveItem(food));
                food = scope.Factory.CreateEntity("DriedMeat");
                Assert.True(store.AddItem(food));
            }
            if (reason == "reserved") food.AddPart(new LocalPorterReservationPart { OrderID = "elsewhere" });
            if (reason == "now rented") food.AddPart(new RentalPart());
            if (reason == "now protected") food.SetTag("Quest");
            if (reason == "now owned") food.Properties["OwnerID"] = buyer.ID;
            if (reason == "locked") store.Locked = true;
            if (reason == "moved box") box.GetPart<PackableFixturePart>().PlacementSerial++;
            if (reason == "revoke after loading")
            {
                Assert.True(works.MoveEntity(player, 58, 14));
                var withdraw = Menu(box).Single(a => a.Name == "Cancel porter meal");
                Assert.True(InventorySystem.PerformAction(player, box, withdraw.Command, works));
            }
            AIBoredEvent.Check(buyer);
            Assert.AreSame(works.GetCell(57, 12), works.GetEntityCell(buyer));
            Assert.AreEqual(before, hp.Value);
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
            Assert.IsNull(box.GetProperty("PorterMealSlip"));
            Assert.AreSame(food, store.Contents.Single());
            Assert.AreEqual(16, order.Payout);
            for (int i = 0; i < 32; i++) AIBoredEvent.Check(buyer);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
        }

        [Test]
        public void CancelledPickupReleasesTheOfferAndStaleQuotesCannotCommit()
        {
            var (buyer, box, food) = StockGuestBox();
            Assert.True(works.MoveEntity(player, 55, 4));
            var before = DoorOffer(buyer);
            Assert.True(works.MoveEntity(player, 57, 13));
            OfferServing(box);
            Assert.False(InventorySystem.PerformAction(player, buyer, before.Command, works));
            var quote = DoorOffer(buyer);
            StringAssert.Contains("dried meat", quote.Hint);
            Assert.True(InventorySystem.PerformAction(player, buyer, quote.Command, works));
            var cancel = Menu(buyer).Single(row => row.Name == "CancelPeatClay");
            Assert.True(InventorySystem.PerformAction(player, buyer, cancel.Command, works));
            Assert.IsNull(box.GetProperty("PorterMealPermit"));
            Assert.Contains(food, box.GetPart<ContainerPart>().Contents);
            var next = DoorOffer(buyer);
            Assert.False(next.Hint.Contains("dried meat"));
            Assert.False(InventorySystem.PerformAction(player, buyer, quote.Command, works));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ContinueBetweenLoadingAndEatingKeepsOnePermissionAndTheExactStack(bool replace)
        {
            var (buyer, box, food) = StockGuestBox(count: 3);
            OfferServing(box);
            buyer.GetStat("Hitpoints").BaseValue = 11;
            ReachBank(buyer, true);
            PeatWorksClayOrderPart Restore()
            {
                using var archive = new MemoryStream();
                GameSessionState.Capture("visiting-buyer", "traveler", manager, null, player).Save(new SaveWriter(archive));
                archive.Position = 0;
                var resumed = GameSessionState.Load(new SaveReader(archive, scope.Factory));
                manager = resumed.ZoneManager;
                works = manager.ActiveZone;
                SettlementRuntime.ActiveZone = works;
                player = resumed.Player;
                return works.GetReadOnlyEntitiesWithPart<PeatWorksClayOrderPart>().Single().GetPart<PeatWorksClayOrderPart>();
            }
            var order = Restore();
            var store = order.Box.GetPart<ContainerPart>();
            Assert.AreEqual(food.ID, store.Contents.Single().ID);
            if (replace)
            {
                Assert.True(store.RemoveItem(store.Contents.Single()));
                var next = scope.Factory.CreateEntity("DriedMeat");
                next.GetPart<StackerPart>().StackCount = 3;
                Assert.True(store.AddItem(next));
            }
            AIBoredEvent.Check(order.Buyer);
            int after = order.Buyer.GetStatValue("Hitpoints");
            Assert.AreEqual(!replace, after > 11);
            order = Restore();
            for (int i = 0; i < 30; i++) AIBoredEvent.Check(order.Buyer);
            Assert.AreEqual(after, order.Buyer.GetStatValue("Hitpoints"));
            Assert.AreEqual(replace ? 3 : 2, order.Box.GetPart<ContainerPart>().Contents.Single().GetPart<StackerPart>().StackCount);
            Assert.AreEqual(PeatClayOrderPhase.Delivered, order.Phase);
            Assert.AreEqual(16, order.Payout);
        }
    }
}
