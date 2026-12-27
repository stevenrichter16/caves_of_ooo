using System;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // New Parts are resolved reflectively so the initial receipt is assertion RED,
    // while every completed test exercises the native inventory command boundary.
    public abstract class SecondExplorationFixture : FiftyWorldFixture
    {
        object priorFactory; FieldInfo factoryField;
        [SetUp] public void SetUpExploration()
        {
            var type = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.SecondExplorationActions");
            factoryField = type?.GetField("Factory", BindingFlags.Static | BindingFlags.Public);
            if (factoryField != null) { priorFactory = factoryField.GetValue(null); factoryField.SetValue(null, Factory); }
            TradeSystem.SetDrams(Actor, 100); RentalSystem.SetInk(Actor, 100);
        }
        [TearDown] public void TearDownExploration() { factoryField?.SetValue(null, priorFactory); }
        protected static Part Add(Entity entity, string typeName)
        {
            var type = typeof(Entity).Assembly.GetType("CavesOfOoo.Core." + typeName);
            Assert.NotNull(type, "Missing exploration behavior " + typeName);
            var existing = entity.Parts.FirstOrDefault(p => p.GetType() == type);
            if (existing != null) return existing;
            var part = (Part)Activator.CreateInstance(type); entity.AddPart(part); return part;
        }
        protected Entity Provider(string part, string blueprint = "PeatCutter")
        {
            var e = Place(blueprint); if (!e.HasPart<InventoryPart>()) e.AddPart(new InventoryPart());
            e.GetPart<InventoryPart>().MaxWeight = 500;
            var brain = e.GetPart<BrainPart>(); brain.Target = null; brain.Passive = true; brain.Staying = true;
            Add(e, part); Assert.False(FactionManager.IsHostile(e, Actor), "Willing-provider precondition"); return e;
        }
        protected static int Units(Entity e) => e.GetPart<StackerPart>()?.StackCount ?? 1;
        protected static void Set(Part part, string name, object value)
        { var field = part.GetType().GetField(name); Assert.NotNull(field, "Persisted field " + name); field.SetValue(part, value); }
        protected static object Get(Part part, string name) => part.GetType().GetField(name).GetValue(part);
        protected string Selected(Entity provider, string prefix, Entity item) => Choice(provider, prefix, a => a.Command.EndsWith("|" + Id(item), StringComparison.Ordinal));
        protected Entity Rental(Entity provider, string blueprint = "ShortSword", bool equipped = false)
        {
            var item = Carry(blueprint); item.GetPart<StackerPart>().MaxStack = 1;
            item.AddPart(new RentalPart { InkPaid = 12, LessorBlueprintName = provider.BlueprintName });
            if (equipped) Assert.True(InventorySystem.Equip(Actor, item)); return item;
        }

        protected void RevealStepAsideTiles(Entity resident)
        {
            var origin = Zone.GetEntityCell(resident);
            for (int y = origin.Y - 1; y <= origin.Y + 1; y++)
                for (int x = origin.X - 1; x <= origin.X + 1; x++)
                    if (Zone.GetCell(x, y) is { } cell) cell.IsVisible = cell.Explored = true;
        }
    }

    public sealed class SecondExplorationServicesTests : SecondExplorationFixture
    {
        [TestCase(false)] [TestCase(true)]
        public void CopyTheSelectedSecondVolumeOrRefuseWithoutItsInk(bool noInk)
        {
            var scribe = Provider("ScribeCopyServicePart", "Scribe");
            var first = Carry("WardGleamGrimoire"); var second = Carry("DryingBreezeGrimoire");
            if (!noInk) Carry("InkVial");
            int purse = TradeSystem.GetDrams(Actor), payee = TradeSystem.GetDrams(scribe);
            MessageLog.Clear();
            string row = Actions(scribe).Single(a => a.Command == "CopyVolume|" + Id(second)).Display;
            Assert.AreEqual(noInk, row.Contains("need vial"));
            bool done = Act(scribe, "CopyVolume|" + Id(second));
            Assert.That(MessageLog.GetMessages().Any(m => m.Contains("Drying Breeze") && m.Contains("5 drams")), Is.EqualTo(!noInk));
            if (noInk) Assert.True(MessageLog.GetMessages().Any(m => m.Contains("vial of ink")));
            Assert.AreEqual(!noInk, done);
            Assert.True(Pack.Objects.Contains(first)); Assert.True(Pack.Objects.Contains(second));
            var copies = Pack.Objects.Where(e => e.BlueprintName == "GrimoireCopy").ToArray();
            Assert.AreEqual(noInk ? 0 : 1, copies.Length);
            if (!noInk)
            {
                Assert.AreEqual(second.GetPart<GrimoirePart>().SkillClassName, copies[0].GetPart<GrimoirePart>().SkillClassName);
                Assert.AreEqual("copy of " + second.GetDisplayName(), copies[0].GetDisplayName());
                Assert.AreEqual(0, Count("InkVial"));
                Assert.AreEqual(20, TradeSystem.GetItemValue(copies[0]));
                Assert.True(TradeSystem.CanBeTraded(copies[0], Actor, scribe, "Sell"));
            }
            Assert.AreEqual(purse - (noInk ? 0 : 5), TradeSystem.GetDrams(Actor));
            Assert.AreEqual(payee + (noInk ? 0 : 5), TradeSystem.GetDrams(scribe));
        }
        [TestCase(false)] [TestCase(true)]
        public void ArtisanSuppliesRealMaterialsOrRefusesEmptyStock(bool emptyStock)
        {
            var smith = Provider("ArtisanRepairServicePart", "Weaponsmith"); var item = Carry("Dagger");
            var repair = item.GetPart<RepairablePart>(); Assert.NotNull(repair); Assert.True(repair.PortableEquipment);
            Assert.True(item.ApplyEffect(new BrokenEffect())); var broken = item.GetEffect<BrokenEffect>();
            var recipe = RepairRecipeRegistry.Get(repair.RecipeId); Assert.NotNull(recipe);
            var stock = smith.GetPart<InventoryPart>(); stock.Objects.Clear();
            if (!emptyStock) for (int i = 0; i < recipe.Quantity; i++) Assert.True(stock.AddObject(Factory.CreateEntity(recipe.MaterialBlueprint)));
            int purse = TradeSystem.GetDrams(Actor); bool done = Act(smith, "ArtisanRepair|" + Id(item));
            Assert.AreEqual(!emptyStock, done); Assert.AreEqual(emptyStock, item.HasEffect<BrokenEffect>());
            Assert.AreEqual(purse - (emptyStock ? 0 : 8), TradeSystem.GetDrams(Actor));
            Assert.True(Pack.Objects.Contains(item)); Assert.False(Pack.Objects.Any(e => e.BlueprintName == recipe.MaterialBlueprint));
            if (emptyStock) Assert.AreSame(broken, item.GetEffect<BrokenEffect>());
            else Assert.False(stock.Objects.Any(e => e.BlueprintName == recipe.MaterialBlueprint));
        }
        [TestCase(false)] [TestCase(true)]
        public void ReturnOneRentalKeepsOtherLoanAndItsBodyBinding(bool wrongLessor)
        {
            var desk = Provider("RentalDeskPart", "Quartermaster"); var selected = Rental(desk); var kept = Rental(desk, "Dagger", true);
            if (wrongLessor) selected.GetPart<RentalPart>().LessorBlueprintName = "SomeOtherLessor";
            int ink = RentalSystem.GetInk(Actor); var slot = Pack.FindEquippedBodyPart(kept); Assert.NotNull(slot);
            Assert.AreEqual(!wrongLessor, Act(desk, "ReturnRental|" + Id(selected)));
            Assert.AreEqual(ink + (wrongLessor ? 0 : 6), RentalSystem.GetInk(Actor));
            Assert.AreSame(slot, Pack.FindEquippedBodyPart(kept)); Assert.NotNull(kept.GetPart<RentalPart>());
            Assert.AreEqual(wrongLessor, Pack.Objects.Contains(selected));
            Assert.AreEqual(!wrongLessor, desk.GetPart<InventoryPart>().Objects.Contains(selected));
        }

        [TestCase("LoanerDagger", false)]
        [TestCase("LoanerSpear", false)]
        [TestCase("LoanerLongsword", false)]
        [TestCase("QuillholdLoanWardGleam", true)]
        [TestCase("QuillholdLoanDryingBreeze", true)]
        public void AuthoredRentalReturnsTheExactLoanForTheOriginalQuotedRefund(string blueprint, bool library)
        {
            var desk = library ? Place("QuillholdLoanShelf") : Provider("RentalDeskPart", "Quartermaster");
            var stock = desk.GetPart<InventoryPart>();
            var item = Factory.CreateEntity(blueprint);
            Assert.True(stock.AddObject(item));
            Assert.True(library ? Act(desk, "BorrowVolume|" + Id(item)) : RentalSystem.TryRent(Actor, desk, item));
            int purse = RentalSystem.GetInk(Actor), refund = item.GetPart<RentalPart>().InkPaid / 2;
            var skills = Actor.GetPart<CavesOfOoo.Skills.SkillsPart>();
            string lesson = null;
            BrokenEffect damage = null;
            if (library)
            {
                lesson = item.GetPart<GrimoirePart>().SkillClassName;
                Assert.False(skills.HasSkill(lesson));
                Assert.True(Act(item, "ReadGrimoire"));
                Assert.True(skills.HasSkill(lesson));
            }
            else if (blueprint == "LoanerDagger")
            {
                Assert.True(InventorySystem.Equip(Actor, item));
                damage = new BrokenEffect();
                Assert.True(item.ApplyEffect(damage));
            }

            var row = ReturnOffer(desk);
            Assert.That(row.Display, Does.Contain($"+{refund} Ink"));
            var actionRows = Actions(desk);
            int buy = Array.FindIndex(actionRows, action => action.Command.StartsWith("BuyRental|", StringComparison.Ordinal));
            if (buy >= 0) Assert.Less(Array.FindIndex(actionRows, action => action.Command == row.Command), buy);
            Assert.True(Act(desk, row.Command));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(purse + refund));
            Assert.False(Pack.Objects.Contains(item));
            Assert.That(stock.Objects.Count(entry => entry == item), Is.EqualTo(1));
            Assert.False(item.HasPart<RentalPart>());
            if (library) Assert.True(skills.HasSkill(lesson));
            if (damage != null) Assert.AreSame(damage, item.GetEffect<BrokenEffect>());
            Assert.False(Act(desk, row.Command));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(purse + refund));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AReturnOfferCannotSubstituteANewRefundOrAnotherPhysicalLoan(bool replaceItem)
        {
            var desk = Provider("RentalDeskPart", "Quartermaster");
            var quoted = Rental(desk);
            var oldRow = ReturnOffer(desk);
            var selected = quoted;
            if (replaceItem)
            {
                Assert.True(Pack.RemoveObject(quoted));
                selected = Rental(desk);
                selected.ID = quoted.ID;
            }
            else quoted.GetPart<RentalPart>().InkPaid = 20;

            Assert.False(Act(desk, oldRow.Command));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(100));
            Assert.True(Pack.Objects.Contains(selected));
            Assert.IsTrue(selected.HasPart<RentalPart>());
            Assert.False(desk.GetPart<InventoryPart>().Objects.Contains(selected));

            var fresh = ReturnOffer(desk);
            Assert.That(fresh.Display, Does.Contain(replaceItem ? "+6 Ink" : "+10 Ink"));
            Assert.True(Act(desk, fresh.Command));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(replaceItem ? 106 : 110));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InterruptedReturnKeepsTheRentalAndNeverExposesProvisionalInk(bool replacePack)
        {
            var desk = Provider("RentalDeskPart", "Quartermaster");
            var loaned = Rental(desk, "Dagger", equipped: true);
            Assert.True(loaned.ApplyEffect(new BrokenEffect()));
            var loan = loaned.GetPart<RentalPart>();
            var probe = new InterruptRentalReturn { Desk = desk, Item = loaned, Zone = Zone, ReplacePack = replacePack };
            Actor.AddPart(probe);
            var row = ReturnOffer(desk);
            Assert.That(row.Display, Does.Contain("+6 Ink"));

            Assert.False(Act(desk, row.Command));
            Assert.True(probe.Moved);
            Assert.That(probe.InkBeforeCommit, Is.EqualTo(100));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(100));
            Assert.AreSame(loan, loaned.GetPart<RentalPart>());
            Assert.True(loaned.HasEffect<BrokenEffect>());
            Assert.AreSame(Zone.GetCell(10, replacePack ? 10 : 11), Zone.GetEntityCell(loaned));
            Assert.False(Pack.Objects.Contains(loaned));
            Assert.False(Pack.EquippedItems.ContainsValue(loaned));
            Assert.False(desk.GetPart<InventoryPart>().Objects.Contains(loaned));
        }

        [Test]
        public void ReturnSettlesBeforeAnyPostCommitObserverCanMoveTheDesk()
        {
            var desk = Provider("RentalDeskPart", "Quartermaster");
            var deskPart = desk.GetPart<RentalDeskPart>();
            var loaned = Rental(desk);
            var probe = new MoveDeskAfterCommit { Zone = Zone };
            desk.RemovePart(deskPart);
            desk.AddPart(probe);
            desk.AddPart(deskPart);

            Assert.True(Act(desk, ReturnOffer(desk).Command));
            Assert.True(probe.Moved);
            Assert.That(probe.InkAtCommit, Is.EqualTo(106));
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(106));
            Assert.True(desk.GetPart<InventoryPart>().Objects.Contains(loaned));
            Assert.False(loaned.HasPart<RentalPart>());
        }

        [Test]
        public void HandingBackALoanDoesNotExposeItForReRentalBeforeCommit()
        {
            var desk = Provider("RentalDeskPart", "Quartermaster");
            var stock = desk.GetPart<InventoryPart>();
            var item = Factory.CreateEntity("LoanerDagger");
            Assert.True(stock.AddObject(item));
            Assert.True(RentalSystem.TryRent(Actor, desk, item));
            int expected = RentalSystem.GetInk(Actor) + item.GetPart<RentalPart>().InkPaid / 2;
            var probe = new TryRentDuringReturn { Desk = desk, Item = item };
            Actor.AddPart(probe);

            Assert.True(Act(desk, ReturnOffer(desk).Command));
            Assert.True(probe.Attempted);
            Assert.False(probe.Rented);
            Assert.That(RentalSystem.GetInk(Actor), Is.EqualTo(expected));
            Assert.True(stock.Objects.Contains(item));
            Assert.False(item.HasPart<RentalPart>());
        }

        private InventoryAction ReturnOffer(Entity desk) => Actions(desk).Single(row =>
            row.Command.StartsWith("ReturnRental|", StringComparison.Ordinal));

        private sealed class MoveDeskAfterCommit : Part
        {
            public Zone Zone;
            public bool Moved;
            public int InkAtCommit;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "InventoryAction") return true;
                var actor = e.GetParameter<Entity>("Actor");
                var transaction = e.GetParameter<InventoryTransaction>("InventoryTransaction");
                Action move = () =>
                {
                    InkAtCommit = RentalSystem.GetInk(actor);
                    Moved = Zone.MoveEntity(ParentEntity, 14, 14);
                };
                typeof(InventoryTransaction).GetMethod("AfterCommit", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(transaction, new object[] { move });
                return true;
            }
        }

        private sealed class TryRentDuringReturn : Part
        {
            public Entity Desk;
            public Entity Item;
            public bool Attempted;
            public bool Rented;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction")
                {
                    Attempted = true;
                    Rented = RentalSystem.TryRent(ParentEntity, Desk, Item);
                }
                return true;
            }
        }

        private sealed class InterruptRentalReturn : Part
        {
            public Entity Desk;
            public Entity Item;
            public Zone Zone;
            public bool ReplacePack;
            public bool Moved;
            public int InkBeforeCommit;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction") return true;
                InkBeforeCommit = RentalSystem.GetInk(ParentEntity);
                if (ReplacePack)
                {
                    Moved = ParentEntity.RemovePart(ParentEntity.GetPart<InventoryPart>());
                    ParentEntity.AddPart(new InventoryPart { MaxWeight = 200 });
                }
                else Moved = Desk.GetPart<InventoryPart>().RemoveObject(Item) && Zone.AddEntity(Item, 10, 11);
                return true;
            }
        }

        [TestCase(false)] [TestCase(true)]
        public void BuyOutExactWornLoanPreservesEquipmentAndInk(bool insufficient)
        {
            var desk = Provider("RentalDeskPart", "Quartermaster"); var selected = Rental(desk, "ShortSword", true);
            int price = TradeSystem.GetBuyPrice(selected, TradeSystem.GetTradePerformance(Actor), desk); Assert.Greater(price, 0);
            TradeSystem.SetDrams(Actor, insufficient ? price - 1 : price); int payee = TradeSystem.GetDrams(desk);
            var binding = Pack.FindEquippedBodyPart(selected); int ink = RentalSystem.GetInk(Actor);
            Assert.AreEqual(!insufficient, Act(desk, "BuyRental|" + Id(selected)));
            Assert.AreEqual(insufficient, selected.HasPart<RentalPart>()); Assert.AreSame(binding, Pack.FindEquippedBodyPart(selected));
            Assert.AreEqual(ink, RentalSystem.GetInk(Actor)); Assert.AreEqual(payee + (insufficient ? 0 : price), TradeSystem.GetDrams(desk));
        }
        [TestCase(false)] [TestCase(true)]
        public void ClaimGuestLockerOnlyWithUnexpiredCloth(bool expired)
        {
            var chest = Place("Chest"); chest.GetPart<ContainerPart>().Locked = true; Add(chest, "GuestLockerPart");
            Assert.True(Actor.ApplyEffect(new UnderTheClothEffect { ExpiryTick = WorldClock.CurrentTick + (expired ? -1 : 50) }));
            Assert.AreEqual(!expired, Act(chest, "ClaimGuestLocker")); Assert.AreEqual(expired, chest.GetPart<ContainerPart>().IsLocked);
            Assert.AreEqual(0, chest.GetPart<ContainerPart>().Contents.Count);
            if (!expired) { Actor.RemoveEffect(typeof(UnderTheClothEffect)); Assert.False(chest.GetPart<ContainerPart>().IsLocked, "Expiry cannot strand deposited possessions."); Assert.False(Act(chest, "ClaimGuestLocker")); }
        }

        [TestCase("missing", "Ask the host")]
        [TestCase("expired", "expired")]
        [TestCase("broken", "broken")]
        [TestCase("withdrawn", "withdrew")]
        public void GuestLockerExplainsRefusalWithoutOfferingAKey(string state, string explanation)
        {
            var locker = Place("WellmeetGuestLocker");
            if (state != "missing") Assert.True(Actor.ApplyEffect(new UnderTheClothEffect
            {
                ExpiryTick = WorldClock.CurrentTick + (state == "expired" ? -1 : 50),
                Broken = state == "broken", Withdrawn = state == "withdrawn"
            }));
            var actions = CellMenu(11, 10);
            Assert.False(actions.Any(row => row.Command == "Unlock"));
            var claim = actions.Single(row => row.Name == "ClaimGuestLocker");
            Assert.True(claim.IsDisabled);
            Assert.That(claim.DisabledReason, Does.Contain(explanation));
            Assert.False(Act(locker, "ClaimGuestLocker"));
            Assert.True(locker.GetPart<ContainerPart>().IsLocked);
        }

        [Test]
        public void ClaimOpensOrdinaryStorageAndExpiryLeavesTheExactStoredItemAccessible()
        {
            var locker = Place("WellmeetGuestLocker");
            Assert.True(Actor.ApplyEffect(new UnderTheClothEffect { ExpiryTick = WorldClock.CurrentTick + 50 }));
            var claim = CellMenu(11, 10).Single(row => row.Command == "ClaimGuestLocker");
            Assert.False(claim.IsDisabled);
            Assert.True(ChooseRow(claim, 11, 10));
            var item = Carry("Dagger");
            Assert.True(InventorySystem.PutInContainer(Actor, locker, item));
            Actor.RemoveEffect(typeof(UnderTheClothEffect));
            var actions = CellMenu(11, 10);
            Assert.False(actions.Any(row => row.Name == "ClaimGuestLocker"));
            Assert.True(actions.Any(row => row.Command == "OpenContainer"));
            Assert.True(InventorySystem.TakeFromContainer(Actor, locker, item));
            Assert.True(Pack.Objects.Contains(item));
        }

        [Test]
        public void ClaimRefusesWithdrawalDuringTheActionAndKeepsIndependentInjury()
        {
            var locker = Place("WellmeetGuestLocker");
            Assert.True(Actor.ApplyEffect(new UnderTheClothEffect { ExpiryTick = WorldClock.CurrentTick + 50 }));
            int health = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new WithdrawClothDuringClaim());

            Assert.False(ChooseRow(CellMenu(11, 10).Single(row => row.Command == "ClaimGuestLocker"), 11, 10));
            Assert.Null(Actor.GetEffect<UnderTheClothEffect>());
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(health - 2));
            Assert.True(locker.GetPart<ContainerPart>().IsLocked);
            Assert.Null(locker.GetPart<GuestLockerPart>().ClaimedBy);
        }

        private sealed class WithdrawClothDuringClaim : Part
        {
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == "ClaimGuestLocker")
                {
                    ParentEntity.RemoveEffect(typeof(UnderTheClothEffect));
                    ParentEntity.GetStat("Hitpoints").Penalty += 2;
                }
                return true;
            }
        }
        [TestCase(false)] [TestCase(true)]
        public void LocksmithOpensOneNearbyOrdinaryChestButNotUniqueLock(bool unique)
        {
            var worker = Provider("LocksmithServicePart", "Weaponsmith"); var chest = VisibleLocksmithTarget("Chest", 12); var other = Place("Chest", 12, 11);
            chest.AddPart(new LockPart { KeyId = "fixture", IsLocked = true }); other.AddPart(new LockPart { KeyId = "other", IsLocked = true });
            if (unique) chest.SetTag("Unique"); int purse = TradeSystem.GetDrams(Actor);
            var quote = LocksmithOffers(worker).SingleOrDefault();
            Assert.AreEqual(!unique, quote != null && Act(worker, quote.Command));
            Assert.AreEqual(unique, chest.GetPart<LockPart>().IsLocked); Assert.True(other.GetPart<LockPart>().IsLocked);
            Assert.AreEqual(purse - (unique ? 0 : 6), TradeSystem.GetDrams(Actor));
        }
        [TestCase(2, true)] [TestCase(3, false)]
        public void LocksmithHonorsItsAdvertisedTwoCellServiceRange(int distance, bool expected)
        {
            var worker = Provider("LocksmithServicePart", "Weaponsmith"); var chest = VisibleLocksmithTarget("Chest", 11 + distance);
            chest.AddPart(new LockPart { KeyId = "range-fixture", IsLocked = true }); int purse = TradeSystem.GetDrams(Actor);
            var quote = LocksmithOffers(worker).SingleOrDefault();
            Assert.AreEqual(expected, quote != null && Act(worker, quote.Command));
            Assert.AreEqual(!expected, chest.GetPart<LockPart>().IsLocked);
            Assert.AreEqual(purse - (expected ? 6 : 0), TradeSystem.GetDrams(Actor));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        public void LocksmithNeverOffersAChestThePlayerCannotSee(bool visible, bool rendered)
        {
            var worker = Provider("LocksmithServicePart", "Weaponsmith");
            var chest = Place("CounterStoreChest", 13, 10);
            var cell = Zone.GetEntityCell(chest);
            cell.Explored = true;
            cell.IsVisible = visible;
            chest.GetPart<RenderPart>().Visible = rendered;
            Assert.False(LocksmithOffers(worker).Any());
            Assert.False(Act(worker, "LocksmithOpen|" + Id(chest)));
            Assert.True(chest.GetPart<LockPart>().IsLocked);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(100));
        }

        [TestCase("chest")]
        [TestCase("lock")]
        [TestCase("key")]
        public void LocksmithRefusesAChangedTargetOnAnExistingQuote(string change)
        {
            var worker = Provider("LocksmithServicePart", "Weaponsmith");
            var chest = VisibleLocksmithTarget("CounterStoreChest");
            var quote = LocksmithOffers(worker).Single();
            var locked = chest.GetPart<LockPart>();
            if (change == "chest")
            {
                Assert.True(Zone.RemoveEntity(chest));
                var id = chest.ID;
                chest = VisibleLocksmithTarget("CounterStoreChest");
                chest.ID = id;
            }
            else if (change == "lock")
            {
                chest.RemovePart(locked);
                chest.AddPart(new LockPart { KeyId = locked.KeyId, IsLocked = true });
            }
            else locked.KeyId = "different-lock";

            Assert.False(Act(worker, quote.Command));
            Assert.True(chest.GetPart<LockPart>().IsLocked);
            Assert.True(chest.GetPart<ContainerPart>().IsLocked);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(100));
        }

        [TestCase("CounterStoreChest", "Villager")]
        [TestCase("LockedChest", "Weaponsmith")]
        [TestCase("StrongBox", "Weaponsmith")]
        [TestCase("Reliquary", "Weaponsmith")]
        public void LocksmithOpensAnAuthoredKeyedContainerForTheQuotedFee(string blueprint, string provider)
        {
            var worker = Provider("LocksmithServicePart", provider);
            var chest = VisibleLocksmithTarget(blueprint);
            var container = chest.GetPart<ContainerPart>();
            var stock = Factory.CreateEntity("HealingTonic");
            container.Contents.Add(stock);
            bool solid = chest.GetPart<PhysicsPart>().Solid;
            var locked = chest.GetPart<LockPart>();
            string key = locked.KeyId;
            TradeSystem.SetDrams(Actor, 6);
            int payee = TradeSystem.GetDrams(worker);

            var quote = LocksmithOffers(worker).Single();
            Assert.That(quote.Display, Does.Contain("6dr"));
            var cell = Zone.GetEntityCell(chest);
            bool refreshed = false;
            var prior = ZoneRenderHooks.CellDirtyCallback;
            try
            {
                ZoneRenderHooks.CellDirtyCallback = (x, y, reason) =>
                {
                    if (x == cell.X && y == cell.Y && !container.IsLocked) refreshed = true;
                };
                Assert.True(Act(worker, quote.Command));
            }
            finally { ZoneRenderHooks.CellDirtyCallback = prior; }
            Assert.True(refreshed, "The visible lock must refresh after the transaction succeeds.");
            Assert.False(locked.IsLocked);
            Assert.That(locked.KeyId, Is.EqualTo(key));
            Assert.False(container.IsLocked);
            Assert.That(chest.GetPart<PhysicsPart>().Solid, Is.EqualTo(solid));
            Assert.AreSame(stock, container.Contents.Single());
            Assert.That(TradeSystem.GetDrams(Actor), Is.Zero);
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(payee + 6));
            Assert.False(Act(worker, quote.Command));
        }

        [TestCase("none")]
        [TestCase("moved")]
        [TestCase("funds")]
        public void LocksmithKeepsStockClosedThroughCallbacksAndSettlesBeforeObservers(string interruption)
        {
            bool interrupt = interruption != "none";
            var worker = Provider("LocksmithServicePart", "Weaponsmith");
            var chest = VisibleLocksmithTarget("CounterStoreChest");
            var container = chest.GetPart<ContainerPart>();
            var stock = Factory.CreateEntity("HealingTonic");
            Assert.True(container.AddItem(stock));
            var bystander = Place("Player", 12, 10);
            int payee = TradeSystem.GetDrams(worker);
            int hp = Actor.GetStatValue("Hitpoints");
            var probe = new InspectLocksmithSettlement { Chest = chest, Stock = stock, Zone = Zone, Interruption = interruption };
            var service = worker.GetPart<LocksmithServicePart>();
            worker.RemovePart(service);
            worker.AddPart(probe);
            worker.AddPart(service);
            Actor.AddPart(probe.WatchBeforeCommit());

            Assert.That(Act(worker, LocksmithOffers(worker).Single().Command), Is.EqualTo(!interrupt));
            Assert.True(probe.InventoryCallbackRan);
            Assert.True(probe.LockedBeforeCommit);
            Assert.False(probe.TookStockBeforeCommit);
            Assert.That(probe.PayerBeforeCommit, Is.EqualTo(100));
            Assert.AreSame(stock, container.Contents.Single());
            Assert.False(Pack.Objects.Contains(stock));
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(interruption == "funds" ? 5 : interrupt ? 100 : 94));
            Assert.That(TradeSystem.GetDrams(worker), Is.EqualTo(interrupt ? payee : payee + 6));
            Assert.That(container.IsLocked, Is.EqualTo(interrupt));
            Assert.That(probe.CommitObserverRan, Is.EqualTo(!interrupt));
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(interruption == "moved" ? hp - 1 : hp));
            if (!interrupt)
            {
                Assert.False(probe.LockedAtCommit);
                Assert.That(probe.PayerAtCommit, Is.EqualTo(94));
                Assert.That(probe.PayeeAtCommit, Is.EqualTo(payee + 6));
                Assert.True(InventorySystem.TakeFromContainer(bystander, chest, stock));
                Assert.True(bystander.GetPart<InventoryPart>().Objects.Contains(stock));
            }
        }

        [TestCase("door")]
        [TestCase("QuestItem")]
        [TestCase("Owned")]
        public void LocksmithOmitsProtectedVisibleLocks(string protection)
        {
            var worker = Provider("LocksmithServicePart", "Weaponsmith");
            var chest = VisibleLocksmithTarget("CounterStoreChest");
            if (protection == "door") chest.AddPart(new DoorPart());
            else chest.SetTag(protection);
            Assert.That(LocksmithOffers(worker), Is.Empty);
            Assert.True(chest.GetPart<LockPart>().IsLocked);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(100));
        }

        [Test]
        public void LocksmithOffersAGroundedPriceWithoutOpeningWhenFundsRunShort()
        {
            var worker = Provider("LocksmithServicePart", "Weaponsmith");
            var chest = VisibleLocksmithTarget("CounterStoreChest");
            var quote = LocksmithOffers(worker).Single();
            TradeSystem.SetDrams(Actor, 5);
            Assert.False(Act(worker, quote.Command));
            var refusal = Actions(worker).Single(row => row.DisabledCode == "locksmith-funds");
            Assert.That(refusal.Display, Does.Contain("6dr"));
            Assert.That(refusal.DisabledReason, Does.Contain("6 drams"));
            Assert.True(chest.GetPart<LockPart>().IsLocked);
            Assert.That(TradeSystem.GetDrams(Actor), Is.EqualTo(5));
        }

        private Entity VisibleLocksmithTarget(string blueprint, int x = 13)
        {
            var chest = Place(blueprint, x, 10);
            var cell = Zone.GetEntityCell(chest);
            cell.IsVisible = cell.Explored = true;
            return chest;
        }

        private InventoryAction[] LocksmithOffers(Entity worker)
        {
            var cell = Zone.GetEntityCell(worker);
            cell.IsVisible = cell.Explored = true;
            return Actions(worker).Where(row => row.Command.StartsWith("LocksmithOpen|", StringComparison.Ordinal)).ToArray();
        }

        private sealed class InspectLocksmithSettlement : Part
        {
            public Entity Chest, Stock;
            public Zone Zone;
            public string Interruption;
            public bool InventoryCallbackRan, LockedBeforeCommit, TookStockBeforeCommit;
            public bool CommitObserverRan, LockedAtCommit;
            public int PayerBeforeCommit, PayerAtCommit, PayeeAtCommit;

            public Part WatchBeforeCommit() => new WatchInventoryAction { Settlement = this };

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "InventoryAction" || e.GetParameter<InventoryTransaction>("InventoryTransaction") is not { } tx)
                    return true;
                var actor = e.GetParameter<Entity>("Actor");
                Action inspect = () =>
                {
                    CommitObserverRan = true;
                    LockedAtCommit = Chest.GetPart<ContainerPart>().IsLocked;
                    PayerAtCommit = TradeSystem.GetDrams(actor);
                    PayeeAtCommit = TradeSystem.GetDrams(ParentEntity);
                };
                typeof(InventoryTransaction).GetMethod("AfterCommit", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(tx, new object[] { inspect });
                return true;
            }

            private sealed class WatchInventoryAction : Part
            {
                public InspectLocksmithSettlement Settlement;

                public override bool HandleEvent(GameEvent e)
                {
                    if (e.ID != "AfterInventoryAction" || e.GetStringParameter("Command")?.StartsWith("LocksmithOpen|", StringComparison.Ordinal) != true)
                        return true;
                    var witness = Settlement;
                    witness.InventoryCallbackRan = true;
                    witness.LockedBeforeCommit = witness.Chest.GetPart<ContainerPart>().IsLocked;
                    witness.PayerBeforeCommit = TradeSystem.GetDrams(ParentEntity);
                    // Bring the ordinary Take caller within reach of the chest for this probe.
                    var bystander = witness.Zone.GetCell(12, 10).Objects.Single(e => e.BlueprintName == "Player");
                    witness.TookStockBeforeCommit = InventorySystem.TakeFromContainer(bystander, witness.Chest, witness.Stock);
                    if (witness.Interruption == "moved")
                    {
                        witness.Zone.MoveEntity(witness.Chest, 16, 10);
                        ParentEntity.GetStat("Hitpoints").Penalty++;
                    }
                    if (witness.Interruption == "funds") TradeSystem.SetDrams(ParentEntity, 5);
                    return true;
                }
            }
        }
        [TestCase(false)] [TestCase(true)]
        public void CourteousNpcMovesOneRealStepUnlessAllDestinationsAreBlocked(bool enclosed)
        {
            var npc = Provider("CivilianCourtesyPart"); var before = Zone.GetEntityPosition(npc);
            RevealStepAsideTiles(npc);
            if (enclosed) for (int y = 9; y <= 11; y++) for (int x = 10; x <= 12; x++)
                if ((x != 11 || y != 10) && (x != 10 || y != 10)) Place("StoneWall", x, y);
            if (enclosed)
                Assert.That(Actions(npc).Single(row => row.DisabledCode == "step-aside-no-space").DisabledReason,
                    Does.Contain("No clear place"));
            Assert.AreEqual(!enclosed, Act(npc, "StepAside")); var after = Zone.GetEntityPosition(npc);
            if (enclosed) Assert.AreEqual(before, after);
            else { Assert.AreNotEqual(before, after); Assert.AreEqual(1, Math.Max(Math.Abs(before.x - after.x), Math.Abs(before.y - after.y))); }
            Assert.AreEqual((10,10), Zone.GetEntityPosition(Actor));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StepAsideWillNotUseAnUnseenTileOrAnOccupiedTile(bool creature)
        {
            var resident = Provider("CivilianCourtesyPart");
            RevealStepAsideTiles(resident);
            for (int y = 9; y <= 11; y++) for (int x = 10; x <= 12; x++)
                if (y != 10) Place("StoneWall", x, y);
            if (creature) Place("Villager", 12, 10).GetPart<PhysicsPart>().Solid = false;
            else Zone.GetCell(12, 10).IsVisible = false;

            Assert.True(Actions(resident).Any(row => row.DisabledCode == "step-aside-no-space"));
            Assert.False(Act(resident, "StepAside"));
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(resident));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StepAsideAvoidsAnArmedSnareAndAllowsAnInertOne(bool spent)
        {
            var resident = Provider("CivilianCourtesyPart");
            RevealStepAsideTiles(resident);
            for (int y = 9; y <= 11; y++) for (int x = 10; x <= 12; x++)
                if (y != 10) Place("StoneWall", x, y);
            var snare = Place("KnotflaxSnare", 12, 10);
            snare.GetPart<CordSnarePart>().Spent = spent;

            Assert.That(Actions(resident).Any(row => row.DisabledCode == "step-aside-no-space"), Is.EqualTo(!spent));
            Assert.That(Act(resident, "StepAside"), Is.EqualTo(spent));
            Assert.AreEqual((spent ? 12 : 11, 10), Zone.GetEntityPosition(resident));
            Assert.That(CordSnarePart.IsArmed(snare), Is.EqualTo(!spent));
            Assert.Null(resident.GetEffect<RootedEffect>());
        }

        [Test]
        public void CourtesyLeavesTheNextTwoStepsClearWhenThereIsAnOpening()
        {
            var resident = Provider("CivilianCourtesyPart");
            RevealStepAsideTiles(resident);
            for (int x=10; x<=12; x++)
            {
                Place("StoneWall", x, 9);
                if (x!=11) Place("StoneWall", x, 11);
            }
            Assert.True(Act(resident, "StepAside"));
            Assert.AreEqual((11,11), Zone.GetEntityPosition(resident));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
        }

        [Test]
        public void AStationaryResidentLeavesRoomForThePlayersNextStep()
        {
            var resident = Provider("CivilianCourtesyPart", "Quartermaster");
            RevealStepAsideTiles(resident);
            var brain = resident.GetPart<BrainPart>();
            brain.CurrentZone = Zone;
            brain.Stay(11, 10);
            Actor.GetStat("Speed").BaseValue = 50;
            resident.GetStat("Speed").BaseValue = 200;
            Clock.AddEntity(Actor);
            Clock.AddEntity(resident);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            Assert.True(Act(resident, "StepAside"));
            var landing = Zone.GetEntityCell(resident);
            Assert.AreNotSame(Zone.GetCell(11, 10), landing);
            int before = Clock.TickCount;
            Clock.EndTurn(Actor, Zone);
            Assert.AreSame(Actor, Clock.ProcessUntilPlayerTurn());
            Assert.That(Clock.TickCount - before, Is.GreaterThanOrEqualTo(15));
            Assert.AreSame(landing, Zone.GetEntityCell(resident));
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.AreEqual((11, 10), Zone.GetEntityPosition(Actor));
            Assert.AreEqual((11, 10), (brain.StartingCellX, brain.StartingCellY));
        }

        [TestCase("BeforeMove")]
        [TestCase("AfterInventoryAction")]
        public void StepAsidePreservesAnIndependentRelocation(string trigger)
        {
            var resident = Provider("CivilianCourtesyPart");
            RevealStepAsideTiles(resident);
            int hp = Actor.GetStatValue("Hitpoints");
            var observer = new RelocateDuringStepAside { Zone = Zone, Resident = resident, Actor = Actor, Trigger = trigger };
            (trigger == "BeforeMove" ? resident : Actor).AddPart(observer);

            Assert.False(Act(resident, "StepAside"));
            Assert.True(observer.Moved);
            Assert.AreEqual((15, 10), Zone.GetEntityPosition(resident));
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(hp - 1));
        }

        private sealed class RelocateDuringStepAside : Part
        {
            public Zone Zone;
            public Entity Resident, Actor;
            public string Trigger;
            public bool Moved;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != Trigger || Moved) return true;
                Moved = Zone.MoveEntity(Resident, 15, 10);
                Actor.GetStat("Hitpoints").Penalty++;
                return true;
            }
        }
        [TestCase(7, 0, "heal 7 HP now")]
        [TestCase(19, 0, "heal 8 to 19 HP now")]
        [TestCase(6, 3, "heal 6 HP now")]
        public void AidPreview_ThePatientsHealthLimitsTheQuote(int missingBase, int penalty, string expected)
        {
            var patient = Provider("CivilianAidPart");
            var hp = patient.GetStat("Hitpoints");
            hp.Max = 30;
            hp.BaseValue = hp.Max - missingBase;
            hp.Penalty = penalty;
            var tonic = Carry("HealingTonic");
            string command = Selected(patient, "TreatPatient|", tonic);
            var offer = Actions(patient).Single(row => row.Command == command);
            Assert.That(offer.Display, Does.Contain(expected));
            Assert.That(offer.Hint, Does.Contain("empty tonic flask").And.Contain("1 turn"));
            Assert.That(hp.Value, Is.EqualTo(30 - missingBase - penalty));
            Assert.That(Pack.Objects, Has.Member(tonic));
            Assert.False(Pack.Objects.Any(i => i.BlueprintName == "TonicFlask"));
            hp.BaseValue = hp.Max - 1;
            Assert.That(Actions(patient).Single(row => row.Command == command).Display, Does.Contain("heal 1 HP now"));
            hp.BaseValue = hp.Max;
            Assert.False(Act(patient, command));
            Assert.That(Pack.Objects, Has.Member(tonic));
        }

        [Test]
        public void AidPreview_AtFullHealthOnlyTheCureApplies()
        {
            var patient = Provider("CivilianAidPart");
            var hp = patient.GetStat("Hitpoints");
            hp.BaseValue = hp.Max;
            Assert.True(patient.ApplyEffect(new PoisonedEffect()));
            Carry("HealingTonic");
            var antidote = Carry("Antidote");
            var offer = Actions(patient).Single(a => a.Command.StartsWith("TreatPatient|"));
            Assert.That(offer.Hint, Does.Contain("poison").And.Contain("empty tonic flask"));
            Assert.That(offer.Display, Does.Not.Contain("HP now"));
            Assert.That(offer.Command, Does.EndWith("|" + Id(antidote)));
        }

        [TestCase(false)] [TestCase(true)]
        public void OwnHealingTonicTreatsOnlyInjuredWillingPatient(bool healthy)
        {
            var patient = Provider("CivilianAidPart"); var hp = patient.GetStat("Hitpoints"); hp.BaseValue = healthy ? hp.Max : hp.Max - 10;
            var medicine = Carry("HealingTonic"); int before = hp.Value, ownHp = Actor.GetStatValue("Hitpoints");
            Assert.AreEqual(!healthy, Act(patient, "TreatPatient|" + Id(medicine)));
            if (healthy) { Assert.AreEqual(before, hp.Value); Assert.True(Pack.Objects.Contains(medicine)); }
            else { Assert.Greater(hp.Value, before); Assert.False(Pack.Objects.Contains(medicine)); }
            Assert.That(Pack.Objects.Count(item => item.BlueprintName == "TonicFlask"), Is.EqualTo(healthy ? 0 : 1));
            Assert.AreEqual(ownHp, Actor.GetStatValue("Hitpoints"));
        }

        [TestCase("MendleafSprig", null, 1, "Tonic")]
        [TestCase("ConcentratedMendleaf", null, 2, "Tonic")]
        [TestCase("CleansedGrovePulp", null, 2, "Tonic")]
        [TestCase("EmberFruit", null, 1, "Food")]
        [TestCase("MendleafSprig", "FireMoss", 1, "Throwable")]
        public void NativePlainBrewCanTreatTheSamePatientAsAStandardTonic(string ingredient, string secondIngredient, int dice, string form)
        {
            var patient = Provider("CivilianAidPart");
            var hp = patient.GetStat("Hitpoints");
            hp.BaseValue = hp.Max - 10;
            var standard = Carry("HealingTonic");
            standard.GetPart<StackerPart>().StackCount = 2;
            var source = Carry(ingredient);
            var ingredients = secondIngredient == null ? new[] { source } : new[] { source, Carry(secondIngredient) };
            Assert.That(BrewingService.PreviewBrew(ingredients).Form, Is.EqualTo(form));
            if (form != "Food") Carry("ClayFlask");
            var brew = new BrewReagentsCommand(ingredients, Factory);
            Assert.That(InventorySystem.ExecuteCommand(brew, Actor, Zone).Success, Is.True);
            Assert.That(brew.BrewCount, Is.EqualTo(1));
            var dose = Pack.Objects.Single(item => item.BlueprintName == BrewingService.BrewBlueprintName);
            Assert.That(dose.GetPart<TonicPart>().Healing, Is.EqualTo(dice + "d4"));
            Assert.That(dose.HasPart<BrewItemPart>(), Is.False);
            Assert.That(dose.GetPart<TonicPart>().PreparedFood, Is.EqualTo(form == "Food"));
            int before = hp.Value, donorHealth = Actor.GetStatValue("Hitpoints");

            var quoted = Actions(patient).Single(row => row.Command == Selected(patient, "TreatPatient|", dose));
            Assert.That(quoted.Display, Does.Contain($"heal {dice} to {dice * 4} HP now"));
            Assert.That(quoted.Hint.Contains("empty clay flask"), Is.EqualTo(form != "Food"));
            Assert.That(Act(patient, Selected(patient, "TreatPatient|", dose)), Is.True);
            Assert.That(hp.Value - before, Is.InRange(dice, dice * 4));
            Assert.That(Pack.Objects, Has.No.Member(dose));
            Assert.That(Pack.Objects.Count(item => item.BlueprintName == "ClayFlask"), Is.EqualTo(form == "Food" ? 0 : 1));
            Assert.False(Pack.Objects.Any(item => item.BlueprintName == "TonicFlask"));
            Assert.That(Pack.Objects, Has.Member(standard));
            Assert.That(Units(standard), Is.EqualTo(2));
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(donorHealth));

            if (form != "Food")
            {
                var nextBrew = new BrewReagentsCommand(new[] { Carry("MendleafSprig") }, Factory);
                Assert.True(InventorySystem.ExecuteCommand(nextBrew, Actor, Zone).Success);
                var nextDose = Pack.Objects.Single(item => item.BlueprintName == BrewingService.BrewBlueprintName);
                Assert.That(nextDose.GetPart<TonicPart>().EmptyVesselBlueprint, Is.EqualTo("ClayFlask"));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WritingInkVialBrewReturnsOneEmptyShellWithoutRefillingAnyInk(bool treatPatient)
        {
            var recipient = treatPatient ? Provider("CivilianAidPart") : Actor;
            var hp = recipient.GetStat("Hitpoints");
            hp.BaseValue = hp.Max - 10;
            int before = hp.Value;
            var fullStock = Carry("WritingInkVial");
            var ink = fullStock.GetPart<LiquidVesselPart>();
            Assert.That(ink.Capacity, Is.EqualTo(25));
            Assert.That(ink.Volume, Is.EqualTo(25));
            Assert.That(ink.LiquidId, Is.EqualTo("iron-gall-ink"));
            var sprig = Carry("SeamleafSprig");
            var ingredients = new[] { sprig };
            Assert.False(InventorySystem.ExecuteCommand(new BrewReagentsCommand(ingredients, Factory), Actor, Zone).Success);
            Assert.That(Pack.Objects, Has.Member(sprig));

            var bottle = Factory.CreateEntity("WritingInkVial");
            bottle.GetPart<LiquidVesselPart>().Volume = 0;
            bottle.GetPart<LiquidVesselPart>().LiquidId = "";
            // Civilian aid deliberately excludes NoTrade stock; own use still returns that restriction.
            if (!treatPatient) bottle.SetTag("NoTrade");
            Assert.True(Pack.AddObject(bottle));
            var brew = new BrewReagentsCommand(ingredients, Factory);
            Assert.True(InventorySystem.ExecuteCommand(brew, Actor, Zone).Success);
            Assert.That(brew.BrewCount, Is.EqualTo(1));
            var dose = Pack.Objects.Single(item => item.BlueprintName == BrewingService.BrewBlueprintName);
            Assert.That(dose.GetPart<TonicPart>().EmptyVesselBlueprint, Is.EqualTo("WritingInkVial"));
            Assert.That(dose.HasTag("NoTrade"), Is.EqualTo(!treatPatient));
            Assert.That(Pack.Objects, Has.No.Member(bottle));
            var command = treatPatient ? Selected(recipient, "TreatPatient|", dose) : Choice(dose, "ApplyTonic");
            var target = treatPatient ? recipient : dose;
            if (treatPatient)
            {
                var preview = Actions(recipient).Single(row => row.Command == command);
                Assert.That(preview.Hint, Does.Contain("empty writing ink vial").And.Not.Contain("flask"));
                Assert.That(ink.Volume, Is.EqualTo(25));
            }

            Assert.True(Act(target, command));
            Assert.That(hp.Value - before, Is.InRange(2, 8));
            Assert.That(Pack.Objects, Has.No.Member(dose));
            var shells = Pack.Objects.Where(item => item.BlueprintName == "WritingInkVial").ToArray();
            Assert.That(shells, Has.Length.EqualTo(2));
            var returned = shells.Single(item => item != fullStock);
            AssertEmptyReturnedWritingVial(returned, !treatPatient);
            Assert.That(ink.Volume, Is.EqualTo(25));
            Assert.That(ink.LiquidId, Is.EqualTo("iron-gall-ink"));
            var newStock = Factory.CreateEntity("WritingInkVial").GetPart<LiquidVesselPart>();
            Assert.That(newStock.Capacity, Is.EqualTo(25));
            Assert.That(newStock.Volume, Is.EqualTo(25));
            Assert.That(newStock.LiquidId, Is.EqualTo("iron-gall-ink"));
            int healed = hp.Value;
            Assert.False(Act(target, command));
            Assert.That(hp.Value, Is.EqualTo(healed));
            Assert.That(Pack.Objects.Where(item => item.BlueprintName == "WritingInkVial"), Is.EquivalentTo(shells));
        }

        [Test]
        public void SavedDoseWithTheExistingWritingVialBlueprintStillReturnsAnEmptyShell()
        {
            var dose = Carry(BrewingService.BrewBlueprintName);
            var tonic = dose.GetPart<TonicPart>();
            tonic.Healing = "2d4";
            tonic.EmptyVesselBlueprint = "WritingInkVial";
            dose.SetTag("NoTrade");
            Actor.GetStat("Hitpoints").BaseValue = Actor.GetStat("Hitpoints").Max - 10;
            var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
            manager.SetActiveZone(Zone);
            using var bytes = new MemoryStream();
            GameSessionState.Capture("stored-ink-vial-dose", "native", manager, Clock, Actor).Save(new SaveWriter(bytes));
            bytes.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(bytes, Factory));
            Actor = loaded.Player;
            Zone = loaded.ZoneManager.ActiveZone;
            var savedDose = Pack.Objects.Single(item => item.ID == dose.ID);
            Assert.That(savedDose, Is.Not.SameAs(dose));
            Assert.That(savedDose.GetPart<TonicPart>().EmptyVesselBlueprint, Is.EqualTo("WritingInkVial"));

            Assert.True(Act(savedDose, Choice(savedDose, "ApplyTonic")));
            Assert.That(Pack.Objects, Has.No.Member(savedDose));
            AssertEmptyReturnedWritingVial(Pack.Objects.Single(item => item.BlueprintName == "WritingInkVial"), noTrade: true);
        }

        [TestCase("InkVial", null, null)]
        [TestCase("Waterskin", null, null)]
        [TestCase("WritingInkVial", "ReturnEmptyAfterBrewing", null)]
        [TestCase("WritingInkVial", "Volume", "invalid")]
        [TestCase("WritingInkVial", "Volume", "26")]
        [TestCase("WritingInkVial", "LiquidId", null)]
        public void UnsupportedReturnTemplatesDoNotHealOrSpendADose(string recordedVessel, string field, string value)
        {
            var hp = Actor.GetStat("Hitpoints");
            hp.BaseValue = hp.Max - 10;
            int before = hp.Value;
            var dose = Carry(BrewingService.BrewBlueprintName);
            dose.GetPart<TonicPart>().Healing = "2d4";
            dose.GetPart<TonicPart>().EmptyVesselBlueprint = recordedVessel;
            var stock = Factory.GetBlueprint(recordedVessel);
            const string returnTag = "ReturnEmptyAfterBrewing";
            if (field == returnTag) stock.Tags.Remove(returnTag);
            else if (field != null)
            {
                stock.Tags[returnTag] = "true";
                if (value == null) stock.Parts["LiquidVessel"].Remove(field);
                else stock.Parts["LiquidVessel"][field] = value;
            }

            Assert.True(TonicExamineService.TryDescribeDetails(dose, out var text));
            Assert.That(text, Does.Contain("cannot drink"));
            Assert.That(text, Does.Not.Contain("Drink to get"));
            Assert.False(Act(dose, "ApplyTonic"));
            Assert.That(Pack.Objects, Has.Member(dose));
            Assert.That(hp.Value, Is.EqualTo(before));
            Assert.That(Count(recordedVessel), Is.Zero);
        }

        void AssertEmptyReturnedWritingVial(Entity bottle, bool noTrade)
        {
            var contents = bottle.GetPart<LiquidVesselPart>();
            Assert.That(contents.Capacity, Is.EqualTo(25));
            Assert.That(contents.Volume, Is.Zero);
            Assert.That(contents.LiquidId, Is.Empty);
            Assert.That(Units(bottle), Is.EqualTo(1));
            Assert.That(bottle.HasTag("NoTrade"), Is.EqualTo(noTrade));
            Assert.That(bottle.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
        }

        [Test]
        public void TreatingWithADressingDoesNotUseItsOtherActions()
        {
            var patient = Provider("CivilianAidPart");
            Assert.True(patient.ApplyEffect(new BleedingEffect()));
            var dressing = Carry("SoddenFieldDressing");
            dressing.AddPart(new TonicPart { Drink = true, EmptyVesselBlueprint = "Dagger" });
            Assert.True(Act(patient, Selected(patient, "TreatPatient|", dressing)));
            Assert.False(patient.HasEffect<BleedingEffect>());
            Assert.False(Pack.Objects.Any(item => item.HasPart<LiquidVesselPart>()));
        }

        [TestCase("mixed")]
        [TestCase("status")]
        [TestCase("cure")]
        [TestCase("stat-boost")]
        [TestCase("unknown-grade")]
        [TestCase("huge-dice")]
        [TestCase("non-drink")]
        [TestCase("duplicate-tonic")]
        public void CivilianAidRejectsNoncanonicalBrewsEvenUnderTheSameName(string payload)
        {
            var patient = Provider("CivilianAidPart");
            patient.GetStat("Hitpoints").BaseValue = 1;
            var dose = Carry(BrewingService.BrewBlueprintName);
            dose.GetPart<RenderPart>().DisplayName = "mending tonic";
            var tonic = dose.GetPart<TonicPart>();
            tonic.Healing = "2d4";
            switch (payload)
            {
                case "mixed": dose.AddPart(new BrewItemPart { EffectsRaw = "Stoneskin:1", Form = "Tonic" }); break;
                case "status": tonic.Effect = "Regeneration"; tonic.Duration = 3; break;
                case "cure": dose.AddPart(new CureTonicPart { CureEffect = nameof(PoisonedEffect) }); break;
                case "stat-boost": tonic.StatBoost = "Strength:2"; break;
                case "unknown-grade": tonic.Healing = "3d4"; break;
                case "huge-dice": tonic.Healing = "999999d4"; break;
                case "non-drink": tonic.Drink = false; break;
                case "duplicate-tonic": dose.AddPart(new TonicPart { Healing = "2d4", Drink = true }); break;
            }

            string command = "TreatPatient|" + Id(dose);
            Assert.That(Actions(patient).Any(row => row.Command == command), Is.False);
            Assert.That(Act(patient, command), Is.False);
            Assert.That(patient.GetStatValue("Hitpoints"), Is.EqualTo(1));
            Assert.That(Pack.Objects, Has.Member(dose));
        }
        [TestCase(false)] [TestCase(true)]
        public void EquipmentGiftActuallyBindsTheSameItemUnlessItIsRented(bool rented)
        {
            var patient = Provider("CivilianEquipmentGiftPart"); var item = Carry("Dagger");
            if (rented) item.AddPart(new RentalPart { InkPaid = 8, LessorBlueprintName = "Quartermaster" });
            Assert.NotNull(patient.GetPart<Body>()); Assert.IsNull(Pack.FindEquippedBodyPart(item));
            Assert.AreEqual(!rented, Act(patient, "DonateEquipment|" + Id(item)));
            Assert.AreEqual(rented, Pack.Objects.Contains(item));
            var binding = patient.GetPart<InventoryPart>().FindEquippedBodyPart(item);
            if (rented) Assert.IsNull(binding); else { Assert.NotNull(binding); Assert.AreSame(patient, item.GetPart<PhysicsPart>().Equipped); }
        }
        [TestCase(false)] [TestCase(true)]
        public void BurialMovesExactCorpseIntoActualGraveyardUnlessLocked(bool locked)
        {
            var grave = Place("Graveyard"); Add(grave, "BurialPart"); grave.GetPart<ContainerPart>().Locked = locked;
            var corpse = Carry("ReedbackGrazerCorpse"); Assert.True(corpse.HasTag("Corpse")); int purse = TradeSystem.GetDrams(Actor);
            Assert.AreEqual(!locked, Act(grave, "InterCorpse|" + Id(corpse)));
            Assert.AreEqual(locked, Pack.Objects.Contains(corpse)); Assert.AreEqual(!locked, grave.GetPart<ContainerPart>().Contents.Contains(corpse));
            Assert.AreEqual(purse, TradeSystem.GetDrams(Actor));
        }
        [Test]
        public void BurialKeepsTheChosenMarkSeparateFromAnotherBodyOfTheSameKind()
        {
            var grave = Place("Graveyard");
            Add(grave, "BurialPart");
            var one = Carry("ReedbackGrazerCorpse");
            one.GetPart<RenderPart>().DisplayName = "dog corpse";
            Assert.True(StorageLabels.Begin(Actor, one).Commit(StorageLabelMode.Text, 0, 0, "Pepper of Turnbank"));
            var two = Carry("ReedbackGrazerCorpse");
            two.GetPart<RenderPart>().DisplayName = "dog corpse";
            var rows = Actions(grave).Where(a => a.Command.StartsWith("InterCorpse|")).ToArray();
            Assert.AreEqual(2, rows.Length);
            Assert.AreEqual("bury dog corpse [Pepper of Turnbank]", rows.Single(a => a.Command.EndsWith("|" + Id(one))).Display);
            Assert.AreEqual("bury dog corpse", rows.Single(a => a.Command.EndsWith("|" + Id(two))).Display);
            MessageLog.Clear();
            Assert.True(Act(grave, "InterCorpse|" + Id(one)));
            Assert.True(Pack.Objects.Contains(two));
            Assert.True(grave.GetPart<ContainerPart>().Contents.Contains(one));
            Assert.AreEqual("Pepper of Turnbank", StorageLabels.MarkText(one));
            var receipts = MessageLog.GetMessages().Where(m => m.Contains("Pepper") || m.Contains("You put")).ToArray();
            CollectionAssert.AreEqual(new[] { "You bury the dog corpse [Pepper of Turnbank] in the graveyard." }, receipts);
        }

        [Test]
        public void AnInterruptedBurialKeepsTheBodyAndDoesNotAnnounceSuccess()
        {
            var grave = Place("Graveyard");
            Add(grave, "BurialPart");
            var body = Carry("ReedbackGrazerCorpse");
            var key = Selected(grave, "InterCorpse|", body);
            MessageLog.Clear();
            FailAfter();
            Assert.False(Act(grave, key));
            Assert.True(Pack.Objects.Contains(body));
            Assert.False(grave.GetPart<ContainerPart>().Contents.Contains(body));
            Assert.False(MessageLog.GetMessages().Any(m => m.Contains("You bury") || m.Contains("You put")));
        }

        [Test]
        public void BurialDoesNotReportAnIntermentThatFailedOrWasAnOrdinaryDeposit()
        {
            var grave = Place("Graveyard");
            Add(grave, "BurialPart");
            var body = Carry("ReedbackGrazerCorpse");
            var key = Selected(grave, "InterCorpse|", body);
            MessageLog.Clear();
            grave.GetPart<ContainerPart>().Locked = true;
            Assert.False(Act(grave, key));
            Assert.True(Pack.Objects.Contains(body));
            grave.GetPart<ContainerPart>().Locked = false;
            var context = new InventoryContext(Actor, Zone);
            var store = new PutInContainerCommand(grave, body);
            var tx = new InventoryTransaction();
            Assert.True(store.Validate(context).IsValid);
            Assert.True(store.Execute(context, tx).Success);
            tx.Commit();
            Assert.False(MessageLog.GetMessages().Any(m => m.Contains("You bury")));
            Assert.True(MessageLog.GetMessages().Any(m => m.Contains("You put")));
        }

        [Test] public void SuccessfulServiceMenuNamesExactBookAndPriceWithoutMutation()
        {
            var scribe = Provider("ScribeCopyServicePart", "Scribe"); Carry("InkVial"); var book = Carry("DryingBreezeGrimoire");
            int count = Pack.Objects.Count, purse = TradeSystem.GetDrams(Actor);
            var action = Actions(scribe).Single(a => a.Command == "CopyVolume|" + Id(book));
            StringAssert.Contains("Drying Breeze", action.Display); StringAssert.Contains("5dr", action.Display); StringAssert.Contains("1 ink vial", action.Display);
            Assert.AreEqual("Grimoire of Drying Breeze", book.GetDisplayName(), "Only the menu prefix is shortened; the real original title is unchanged.");
            Assert.AreEqual(count, Pack.Objects.Count); Assert.AreEqual(purse, TradeSystem.GetDrams(Actor));
        }
        [Test] public void FailedOuterCopyRestoresExactInkPurseAndPack()
        {
            var scribe = Provider("ScribeCopyServicePart", "Scribe"); var ink = Carry("InkVial"); var book = Carry("WardGleamGrimoire");
            int purse = TradeSystem.GetDrams(Actor), payee = TradeSystem.GetDrams(scribe); FailAfter();
            MessageLog.Clear();
            Assert.False(Act(scribe, "CopyVolume|" + Id(book)));
            Assert.False(MessageLog.GetMessages().Any(m => m.Contains("Ward Gleam") && m.Contains("5 drams")));
            Assert.True(Pack.Objects.Contains(ink)); Assert.AreEqual(1, Units(ink)); Assert.AreEqual(0, Count("GrimoireCopy"));
            Assert.AreEqual(purse, TradeSystem.GetDrams(Actor)); Assert.AreEqual(payee, TradeSystem.GetDrams(scribe));
        }
    }
}
