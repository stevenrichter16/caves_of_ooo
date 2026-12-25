using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public sealed class CompanionGearTests
    {
        Zone zone; Entity leader, follower; Body body;
        InventoryPart Pack => follower.GetPart<InventoryPart>();
        [SetUp] public void Setup()
        {
            FactionManager.Initialize(); MessageLog.Clear(); zone=new Zone("companion-gear");
            leader=Creature("leader",10,10);leader.SetTag("Player");follower=Creature("follower",11,10);
            body=new Body();body.SetBody(AnatomyFactory.CreateHumanoid());follower.AddPart(body);
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader),leader,zone));
        }
        Entity Creature(string id,int x,int y)
        {
            var e=new Entity{ID=id,BlueprintName=id};e.SetTag("Creature");e.SetTag("Faction","Villagers");
            e.AddPart(new PhysicsPart{Solid=true});e.AddPart(new RenderPart{DisplayName=id});e.AddPart(new InventoryPart());e.AddPart(new StatusEffectsPart());e.AddPart(new BrainPart{CurrentZone=zone,Rng=new Random(4)});
            e.Statistics["Hitpoints"]=new Stat{Name="Hitpoints",BaseValue=20,Max=20};Assert.True(zone.AddEntity(e,x,y));zone.GetCell(x,y).IsVisible=zone.GetCell(x,y).Explored=true;return e;
        }
        Entity Gear(string id="sword",string slot="Hand")
        {var e=new Entity{ID=id,BlueprintName=id};e.AddPart(new PhysicsPart{Takeable=true,Weight=2});e.AddPart(new RenderPart{DisplayName=id});e.AddPart(new EquippablePart{Slot=slot});Assert.True(Pack.AddObject(e));return e;}
        string Choice(string prefix, Entity item=null) => WorldInteractionSystem.GatherActions(follower,leader).FirstOrDefault(a=>a.Command.StartsWith(prefix+"|"+(item==null?"":Uri.EscapeDataString(item.ID)+"|"),StringComparison.Ordinal))?.Command;
        bool Run(string command)=>InventorySystem.PerformAction(leader,follower,command,zone);
        // Keep the normal menu and command path. Each club looks identical on a shelf.
        Entity Club(Entity holder, string id, int count = 1)
        {
            var item = new Entity { ID = id, BlueprintName = "Club" };
            item.AddPart(new PhysicsPart { Takeable = true, Weight = 2 });
            item.AddPart(new RenderPart { DisplayName = "club" });
            item.AddPart(new EquippablePart { Slot = "Hand" });
            item.AddPart(new CommercePart { Value = 5 });
            item.AddPart(new StackerPart { StackCount = count });
            Assert.True(holder.GetPart<InventoryPart>().AddObject(item));
            return item;
        }

        void Recruit(string blueprint)
        {
            var factory = new CavesOfOoo.Data.EntityFactory();
            factory.LoadBlueprints(System.IO.File.ReadAllText(System.IO.Path.Combine(
                UnityEngine.Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
            follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            Assert.True(zone.RemoveEntity(follower));
            var trader = TraderPart.Factory;
            var loadout = LoadoutPart.Factory;
            try
            {
                TraderPart.Factory = LoadoutPart.Factory = null;
                follower = factory.CreateEntity(blueprint);
            }
            finally { TraderPart.Factory = trader; LoadoutPart.Factory = loadout; }
            Assert.True(zone.AddEntity(follower, 11, 10));
            follower.GetPart<BrainPart>().CurrentZone = zone;
            body = follower.GetPart<Body>();
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
        }

        [TestCase("Merchant"), TestCase("Villager")]
        public void JoiningDoesNotGiveAwayStockAndPaidGoodsCanBeLentAndSoldBack(string blueprint)
        {
            Recruit(blueprint);
            TradeSystem.SetDrams(leader, 500);
            var club = Club(follower, "club");
            Assert.Contains(club, TradeSystem.GetTraderStock(follower));
            Assert.True(Run(Choice("CompanionCompare", club)));
            Assert.Null(Choice("CompanionTake", club));
            Assert.Null(Choice("CompanionEquip", club));
            Assert.Null(Choice("CompanionUnequip", club));
            Assert.False(Run("CompanionTake|club|1"));
            Assert.True(TradeSystem.BuyFromTrader(leader, follower, club, out var reason), reason);
            Assert.Less(TradeSystem.GetDrams(leader), 500);
            Assert.True(Run(Choice("CompanionGive", club)));
            var take = Choice("CompanionTake", club);
            var equip = Choice("CompanionEquip", club);
            Assert.NotNull(equip);
            Assert.True(Run(take));
            Assert.True(TradeSystem.SellToTrader(leader, follower, club, out reason), reason);
            Assert.Contains(club, TradeSystem.GetTraderStock(follower));
            Assert.False(Run(take), "Old loan command after sale");
            Assert.False(Run(equip));
            Assert.Contains(club, Pack.Objects);
        }

        [TestCase("counter"), TestCase("talker"), TestCase("specials"), TestCase("earned")]
        public void OpeningShopInvalidatesEarlierFreeCommands(string kind)
        {
            var club = Club(follower, "stock");
            var take = Choice("CompanionTake", club);
            var equip = Choice("CompanionEquip", club);
            Assert.NotNull(take);
            Assert.NotNull(equip);
            if (kind == "counter") follower.Properties[TraderRestockSystem.ShopStockTableProp] = "VillagerStock";
            if (kind == "talker") follower.AddPart(new ConversationPart { ConversationID = "Villager" });
            if (kind == "specials") follower.AddPart(new MerchantStockPart());
            if (kind == "earned") follower.AddPart(new EarnedStockPart());
            Assert.False(Run(equip));
            Assert.False(Run(take));
            Assert.Null(Choice("CompanionTake", club));
            Assert.Null(Choice("CompanionEquip", club));
            Assert.AreSame(follower, club.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(true), TestCase(false)]
        public void SilentNonTraderSharesExistingGoods(bool animal)
        {
            if (animal) Recruit("Reedfrog");
            var original = Club(follower, "carried");
            Assert.True(Run(Choice("CompanionTake", original)));
            Assert.Contains(original, leader.GetPart<InventoryPart>().Objects);
            Assert.True(Run(Choice("CompanionGive", original)));
            Assert.Contains(original, Pack.Objects);
        }

        [Test]
        public void ALoanCannotDisplacePersonalEquipment()
        {
            var personal = Gear("personal");
            var hand = body.GetPartsByType("Hand")[0];
            Assert.True(InventorySystem.Equip(follower, personal, hand));
            var club = Club(follower, "loan");
            var remove = Choice("CompanionUnequip", personal);
            var replace = Choice("CompanionEquip", club);
            Assert.NotNull(remove);
            Assert.True(Run(Choice("CompanionTake", club)));
            follower.AddPart(new TraderPart());
            Assert.True(Run(Choice("CompanionGive", club)));
            Assert.Null(Choice("CompanionUnequip", personal));
            Assert.False(Run(remove));
            Assert.False(Run(replace));
            Assert.AreSame(personal, hand._Equipped);
            Assert.True(Run(Choice("CompanionEquip", club)), "The other hand remains free");
        }

        [Test]
        public void ALoanCannotBeSoldToItsLenderOrMergedIntoRestockedGoods()
        {
            follower.AddPart(new TraderPart());
            TradeSystem.SetDrams(leader, 500);
            var loan = Club(leader, "loan", 3);
            Assert.True(Run(Choice("CompanionGive", loan)));
            Assert.False(new BarterDeal(leader, follower).SetTake(loan, 1));
            Assert.False(TradeSystem.BuyFromTrader(leader, follower, loan));
            Assert.AreEqual(500, TradeSystem.GetDrams(leader));
            Assert.Zero(TradeSystem.GetDrams(follower));
            var shelf = Club(follower, "stock", 2);
            CollectionAssert.AreEqual(new[] { shelf }, TradeSystem.GetTraderStock(follower));
            Assert.AreEqual(3, loan.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, shelf.GetPart<StackerPart>().StackCount);
        }

        [TestCase(0, 0, 15)]
        [TestCase(1, 20, 35)]
        [TestCase(0, 110, 100)]
        public void SeeWhichWeaponWillSwingBeforeAndAfterEquipping(int primary, int bonus, int expected)
        {
            var hands = body.GetPartsByType("Hand");
            foreach (var hand in hands) hand.DefaultPrimary = hand.Primary = hand == hands[primary];
            follower.Statistics["MultiWeaponSkillBonus"] = new Stat { Name = "MultiWeaponSkillBonus",
                BaseValue = bonus, Min = 0, Max = 200 };
            var old = Gear("old");
            old.AddPart(new MeleeWeaponPart());
            Assert.True(InventorySystem.Equip(follower, old, hands[primary]));
            var loan = Gear("steel");
            loan.AddPart(new MeleeWeaponPart());
            loan.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Bearfrost" });
            var choices = WorldInteractionSystem.GatherActions(follower, leader);
            InventoryAction For(BodyPart h) => choices.Single(a =>
                a.Command.StartsWith("CompanionEquip|steel|1|" + h.ID + "|", StringComparison.Ordinal));
            StringAssert.Contains("main swing", For(hands[primary]).Display);
            var second = For(hands[1-primary]);
            StringAssert.Contains(expected + "% to swing", second.Display);
            Assert.True(Run(second.Command));
            Assert.True(Run(CompanionManagementActions.PackCommand));
            string report = MessageLog.ConsumeAnnouncement();
            StringAssert.Contains("steel [Bearfrost] (" + expected + "% to swing)", report);
            StringAssert.Contains("old (main swing)", report);
            Assert.AreSame(loan, hands[1-primary]._Equipped);
            Assert.AreSame(old, hands[primary]._Equipped);
        }

        [Test]
        public void ALongBladeDoesNotHideTheHandAndAnUnarmedPrimaryIsNamed()
        {
            var hands = body.GetPartsByType("Hand");
            var first = hands.Single(h => h.Primary || h.DefaultPrimary);
            var other = hands.Single(h => h != first);
            first._DefaultBehavior = NaturalWeaponFactory.Create("DefaultFist");
            first.FirstSlotForDefaultBehavior = true;
            var blade = Gear("blade");
            blade.GetPart<RenderPart>().DisplayName = "frost-quenched willow-hafted serrated steel blade";
            blade.AddPart(new MeleeWeaponPart());
            blade.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Willow" });
            var action = WorldInteractionSystem.GatherActions(follower, leader).Single(a =>
                a.Command.StartsWith("CompanionEquip|blade|1|" + other.ID + "|", StringComparison.Ordinal));
            Assert.True(Run(action.Command));
            Assert.True(Run(CompanionManagementActions.PackCommand));
            var report = MessageLog.ConsumeAnnouncement();
            StringAssert.Contains(first.GetDisplayName() + ": fist (main swing)", report);
            StringAssert.Contains("blade [Willow] (15% to swing)", report);
            // Even with the last character reserved for a truncation mark, the
            // narrowest 48-column world menu leaves 40 characters for the choice.
            StringAssert.Contains(other.GetDisplayName() + " (15% to swing)", action.Display.Substring(0, 40));
            StringAssert.Contains("blade [Willow]", action.Display);
        }

        [Test]
        public void MissingNaturalAttackDoesNotInventAnExtraSwing()
        {
            var hands = body.GetPartsByType("Hand");
            var first = hands.Single(h => h.Primary || h.DefaultPrimary);
            first._DefaultBehavior = null;
            var blade = Gear("blade");
            blade.AddPart(new MeleeWeaponPart());
            Assert.True(InventorySystem.Equip(follower, blade, hands.Single(h => h != first)));
            Assert.True(Run(CompanionManagementActions.PackCommand));
            var report = MessageLog.ConsumeAnnouncement();
            StringAssert.Contains("blade (main swing)", report);
            StringAssert.DoesNotContain("fist", report);
            StringAssert.DoesNotContain("% to swing", report);
        }

        [Test]
        public void TwoHandedWeaponGetsOneSwingAndOneSupport()
        {
            var weapon = Gear("greatsword");
            weapon.GetPart<EquippablePart>().UsesSlots = "Hand,Hand";
            weapon.AddPart(new MeleeWeaponPart());
            Assert.True(Run(Choice("CompanionEquip", weapon)));
            Assert.True(Run(CompanionManagementActions.PackCommand));
            string report = MessageLog.ConsumeAnnouncement();
            Assert.AreEqual(2, report.Split('\n').Count(s => s.Contains("greatsword")));
            Assert.AreEqual(1, report.Split('\n').Count(s => s.Contains("greatsword (main swing)")));
            StringAssert.Contains("greatsword (support)", report);
            StringAssert.DoesNotContain("% to swing", report);
        }

        [Test]
        public void HeldItemDoesNotClaimTheNaturalAttack()
        {
            var book = Gear("book");
            Assert.True(Run(Choice("CompanionEquip", book)));
            Assert.True(Run(CompanionManagementActions.PackCommand));
            string report = MessageLog.ConsumeAnnouncement();
            StringAssert.Contains("book", report);
            StringAssert.DoesNotContain("swing", report);
        }

        [Test]
        public void ChangingOffHandChanceDuringPackReadSuppressesTheOldFigures()
        {
            var hands = body.GetPartsByType("Hand");
            for (int i = 0; i < 2; i++)
            {
                var blade = Gear("sword" + i);
                blade.AddPart(new MeleeWeaponPart());
                Assert.True(InventorySystem.Equip(follower, blade, hands[i]));
            }
            leader.AddPart(new Callback { Event = "AfterInventoryAction", Change = () =>
                follower.Statistics["MultiWeaponSkillBonus"] = new Stat { BaseValue = 15, Max = 100 } });
            Assert.False(Run(CompanionManagementActions.PackCommand));
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [Test]
        public void LoanMarksTravelWithTwoOtherwiseIdenticalClubsThroughTheEquipmentReport()
        {
            follower.AddPart(new TraderPart());
            var stock = Club(follower, "shelf");
            var first = Club(leader, "first");
            first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Bearfrost" });
            var second = Club(leader, "second");
            Assert.Contains(first, leader.GetPart<InventoryPart>().Objects);
            Assert.Contains(second, leader.GetPart<InventoryPart>().Objects);
            second.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "For the road" });
            Assert.True(Run(Choice("CompanionGive", first)));
            Assert.True(Run(Choice("CompanionGive", second)));
            Assert.True(Run(Choice("CompanionEquip", first)));
            Assert.True(Run(CompanionManagementActions.PackCommand));
            string text = MessageLog.ConsumeAnnouncement();
            StringAssert.Contains("club [For the road] [1] (on loan)", text);
            StringAssert.Contains("club [1] (not transferable)", text);
            StringAssert.Contains("club [Bearfrost]", text.Substring(text.IndexOf("Equipment:", StringComparison.Ordinal)));
            Assert.Null(Choice("CompanionTake", stock));
            Assert.Null(Choice("CompanionTake", first));
            Assert.True(Run(Choice("CompanionUnequip", first)));
            Assert.True(Run(Choice("CompanionTake", first)));
            Assert.Contains(first, leader.GetPart<InventoryPart>().Objects);
            Assert.Contains(second, Pack.Objects);
            Assert.Contains(stock, Pack.Objects);
            Assert.AreEqual("Bearfrost", first.GetPart<StorageLabelPart>().Text);
        }

        [Test]
        public void LoanMarksAreCheckedAgainBeforePublishingTheEquipmentReport()
        {
            var blade = Gear();
            var mark = new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Bearfrost" };
            blade.AddPart(mark);
            leader.AddPart(new Callback { Event = "AfterInventoryAction", Change = () => mark.Text = "New name" });
            Assert.False(Run(CompanionManagementActions.PackCommand));
            Assert.False(MessageLog.HasPendingAnnouncement);
            Assert.AreEqual("New name", mark.Text);
            Assert.Contains(blade, Pack.Objects);
        }

        [Test]
        public void BothPiecesOfLoanSurviveEquipSaveAndReturnBesideIdenticalStock()
        {
            follower.AddPart(new TraderPart());
            var shelf = Club(follower, "shelf", 2);
            var loan = Club(leader, "loan", 3);
            Assert.True(shelf.GetPart<StackerPart>().CanStackWith(loan));
            Assert.True(Run(Choice("CompanionGive", loan)));
            Assert.False(shelf.GetPart<StackerPart>().CanStackWith(loan));
            Assert.True(Run(Choice("CompanionEquip", loan)));
            var splitId = body.GetPartsByType("Hand")[0]._Equipped.ID;
            Assert.AreNotEqual(loan.ID, splitId);

            follower = PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);
            leader = follower.GetEffect<RecruitedEffect>().Recruiter;
            zone = new Zone("loaded-companion-gear");
            foreach (var actor in new[] { leader, follower })
            {
                actor.GetPart<BrainPart>().CurrentZone = zone;
                int x = actor == leader ? 10 : 11;
                Assert.True(zone.AddEntity(actor, x, 10));
                zone.GetCell(x, 10).IsVisible = zone.GetCell(x, 10).Explored = true;
            }
            var split = follower.GetPart<Body>().GetPartsByType("Hand")[0]._Equipped;
            Assert.AreEqual(splitId, split.ID);
            var rest = Pack.Objects.Single(item => item.ID == "loan");
            Assert.True(Run(Choice("CompanionUnequip", split)));
            Assert.AreEqual("shelf", TradeSystem.GetTraderStock(follower).Single().ID);
            Assert.True(Run(Choice("CompanionTake", rest)));
            Assert.True(Run(Choice("CompanionTake", split)));
            CollectionAssert.AreEquivalent(new[] { rest, split }, leader.GetPart<InventoryPart>().Objects);
            Assert.AreEqual(2, rest.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, split.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, Pack.Objects.Single().GetPart<StackerPart>().StackCount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AbortedTransferRestoresTheOriginalLoanRights(bool retrieving)
        {
            follower.AddPart(new TraderPart());
            var club = Club(leader, "supply");
            if (retrieving) Assert.True(Run(Choice("CompanionGive", club)));
            string command = Choice(retrieving ? "CompanionTake" : "CompanionGive", club);
            Assert.NotNull(command);
            var abort = new Callback { Event = "AfterInventoryAction", Change = () => throw new InvalidOperationException("transfer rollback") };
            leader.AddPart(abort);
            Assert.False(Run(command));
            leader.RemovePart(abort);
            Assert.AreSame(retrieving ? follower : leader, club.GetPart<PhysicsPart>().InInventory);
            Assert.False(TradeSystem.GetTraderStock(follower).Contains(club));
            Assert.True(Run(command));
        }

        [Test]
        public void DismissalCannotTransferTheLendersClaim()
        {
            follower.AddPart(new TraderPart());
            var club = Club(leader, "loan");
            Assert.True(Run(Choice("CompanionGive", club)));
            var take = Choice("CompanionTake", club);
            var first = leader;
            follower.GetEffect<RecruitedEffect>().Dismiss(first);
            leader = Creature("other", 12, 10);
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
            Assert.False(Run(take));
            Assert.Null(Choice("CompanionTake", club));
            follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            leader = first;
            Assert.True(follower.ApplyEffect(new RecruitedEffect(leader), leader, zone));
            Assert.True(Run(Choice("CompanionTake", club)));
        }

        [Test] public void MenuDeliberatelyReplacesChosenHandAndLeavesOldGearInCompanionPack()
        {
            var old=Gear("old");var hand=body.GetPartsByType("Hand")[0];Assert.True(InventorySystem.Equip(follower,old,hand));var item=Gear();
            string command=Choice("CompanionEquip",item);Assert.NotNull(command);Assert.True(Run(command));
            Assert.AreSame(item,hand._Equipped);Assert.Contains(old,Pack.Objects);Assert.AreSame(follower,old.GetPart<PhysicsPart>().InInventory);Assert.False(Pack.Objects.Contains(item));
            Assert.False(Run(command),"Already worn item cannot be equipped again through stale choice.");
        }
        [Test] public void ComparisonUsesActualFollowerGearAndDoesNotEquip()
        {var item=Gear();string command=Choice("CompanionCompare",item);Assert.NotNull(command);Assert.True(Run(command));StringAssert.Contains("Equipment comparison",MessageLog.ConsumeAnnouncement());Assert.Contains(item,Pack.Objects);Assert.False(InventorySystem.IsEquipped(follower,item));}
        [Test] public void UnequipIsExplicitAndDoesNotRetrieveIntoPlayerPack()
        {var item=Gear();Assert.True(InventorySystem.Equip(follower,item));string command=Choice("CompanionUnequip",item);Assert.NotNull(command);Assert.True(Run(command));Assert.Contains(item,Pack.Objects);Assert.False(leader.GetPart<InventoryPart>().Objects.Contains(item));Assert.False(InventorySystem.IsEquipped(follower,item));Assert.False(Run(command));}
        [TestCase("incompatible")] [TestCase("bound")] [TestCase("foreign")] [TestCase("missing-limb")]
        public void InvalidGearOrAnatomyCannotBeEquipped(string change)
        {var item=Gear();string command=Choice("CompanionEquip",item);Assert.NotNull(command);if(change=="incompatible")item.GetPart<EquippablePart>().Slot="Tentacle";if(change=="bound")item.SetTag("NoTrade");if(change=="foreign")item.GetPart<PhysicsPart>().InInventory=leader;if(change=="missing-limb")body.SetBody(new BodyPart{Type="Body"});Assert.False(Run(command));Assert.False(InventorySystem.IsEquipped(follower,item));}
        public sealed class Callback:Part
        {public string Event;public Action Change;public Action<GameEvent> Edit;public bool Veto;public override string Name=>"GearCallback";public override bool HandleEvent(GameEvent e){if(e.ID==Event){Change?.Invoke();Edit?.Invoke(e);return !Veto;}return true;}}
        [TestCase("BeforeEquip")] [TestCase("BeforeUnequip")] public void EquipmentVetoPreservesOldAndNewOwners(string veto)
        {var old=Gear("old");Assert.True(InventorySystem.Equip(follower,old,body.GetPartsByType("Hand")[0]));var item=Gear();string command=Choice("CompanionEquip",item);Assert.NotNull(command);follower.AddPart(new Callback{Event=veto,Veto=true});Assert.False(Run(command));Assert.True(InventorySystem.IsEquipped(follower,old));Assert.Contains(item,Pack.Objects);}
        [Test] public void ChangedDisplacementAfterMenuDoesNotReplaceUnpreviewedGear()
        {var item=Gear();string command=Choice("CompanionEquip",item);Assert.NotNull(command);var other=Gear("other");var hand=body.GetPartsByType("Hand")[0];Assert.True(InventorySystem.Equip(follower,other,hand));Assert.False(Run(command));Assert.AreSame(other,hand._Equipped);Assert.Contains(item,Pack.Objects);}
        [Test] public void BeforeEquipCallbackCannotIntroduceAnUnpreviewedReplacement()
        {var item=Gear();var other=Gear("other");string command=Choice("CompanionEquip",item);Assert.NotNull(command);var hand=body.GetPartsByType("Hand")[0];bool entered=false;follower.AddPart(new Callback{Event="BeforeEquip",Change=()=>{if(entered)return;entered=true;Assert.True(InventorySystem.Equip(follower,other,hand));}});Assert.False(Run(command));Assert.AreSame(other,hand._Equipped);Assert.Contains(item,Pack.Objects);}
        [Test] public void OuterFailureRestoresEquipmentAndCarriedItem()
        {var old=Gear("old");var hand=body.GetPartsByType("Hand")[0];Assert.True(InventorySystem.Equip(follower,old,hand));var item=Gear();string command=Choice("CompanionEquip",item);Assert.NotNull(command);leader.AddPart(new Callback{Event="AfterInventoryAction",Change=()=>throw new InvalidOperationException("rollback")});Assert.False(Run(command));Assert.AreSame(old,hand._Equipped);Assert.Contains(item,Pack.Objects);Assert.False(Pack.Objects.Contains(old));}
        [TestCase(false)] [TestCase(true)] public void StackedGearEquipsOneUnitAndOuterFailureRestoresAllUnits(bool fail)
        {
            var item=Gear();item.AddPart(new StackerPart{StackCount=3});string command=Choice("CompanionEquip",item);Assert.NotNull(command);
            if(fail)leader.AddPart(new Callback{Event="AfterInventoryAction",Change=()=>throw new InvalidOperationException("stack rollback")});
            Assert.AreEqual(!fail,Run(command));Assert.AreEqual(fail?3:2,item.GetPart<StackerPart>().StackCount);Assert.Contains(item,Pack.Objects);
            var equipped=body.GetPartsByType("Hand")[0]._Equipped;
            if(fail)Assert.Null(equipped);else{Assert.NotNull(equipped);Assert.AreNotSame(item,equipped);Assert.AreEqual(1,equipped.GetPart<StackerPart>().StackCount);Assert.AreSame(follower,equipped.GetPart<PhysicsPart>().Equipped);}
        }
        [Test] public void SaveGraphRetainsChosenCompanionEquipmentAndDisplacedPackItem()
        {
            var old=Gear("old");Assert.True(InventorySystem.Equip(follower,old,body.GetPartsByType("Hand")[0]));var item=Gear();Assert.True(Run(Choice("CompanionEquip",item)));
            var loaded=PartRoundTripHelper.RoundTripEntityViaTokenGraph(follower);var loadedPack=loaded.GetPart<InventoryPart>();
            Assert.AreEqual("sword",loaded.GetPart<Body>().GetPartsByType("Hand")[0]._Equipped.ID);Assert.AreSame(loaded,loaded.GetPart<Body>().GetPartsByType("Hand")[0]._Equipped.GetPart<PhysicsPart>().Equipped);
            Assert.True(loadedPack.Objects.Any(e=>e.ID=="old"&&e.GetPart<PhysicsPart>().InInventory==loaded));Assert.AreSame(loaded.GetEffect<RecruitedEffect>().Recruiter,loaded.GetPart<BrainPart>().PartyLeader);
        }
        [TestCase("source")] [TestCase("body")] [TestCase("dismiss")]
        public void BeforeEquipInvalidationCannotStealTheChangedSourceOrUseDetachedBody(string change)
        {
            var item=Gear();string command=Choice("CompanionEquip",item);Assert.NotNull(command);
            follower.AddPart(new Callback{Event="BeforeEquip",Change=()=>{
                if(change=="source"){Assert.True(Pack.RemoveObject(item));Assert.True(leader.GetPart<InventoryPart>().AddObject(item));}
                if(change=="body"){follower.RemovePart(body);var replacement=new Body();replacement.SetBody(AnatomyFactory.CreateHumanoid());follower.AddPart(replacement);}
                if(change=="dismiss")follower.GetEffect<RecruitedEffect>().Dismiss(leader);
            }});
            Assert.False(Run(command));Assert.False(InventorySystem.IsEquipped(follower,item));
            if(change=="source"){Assert.Contains(item,leader.GetPart<InventoryPart>().Objects);Assert.AreSame(leader,item.GetPart<PhysicsPart>().InInventory);}else Assert.Contains(item,Pack.Objects);
        }
        [TestCase(false)] [TestCase(true)] public void BoundWornGearCannotBeRemovedDirectlyOrByReplacement(bool replace)
        {
            var old=Gear("old");Assert.True(InventorySystem.Equip(follower,old,body.GetPartsByType("Hand")[0]));var item=Gear();string command=Choice(replace?"CompanionEquip":"CompanionUnequip",replace?item:old);Assert.NotNull(command);old.SetTag("NoDrop");
            Assert.False(Run(command));Assert.True(InventorySystem.IsEquipped(follower,old));Assert.Contains(item,Pack.Objects);
        }
        [Test] public void AfterInventoryDismissalRollsBackEquipmentWithoutReRecruiting()
        {
            var item=Gear();string command=Choice("CompanionEquip",item);Assert.NotNull(command);leader.AddPart(new Callback{Event="AfterInventoryAction",Change=()=>follower.GetEffect<RecruitedEffect>().Dismiss(leader)});
            Assert.False(Run(command));Assert.Contains(item,Pack.Objects);Assert.False(InventorySystem.IsEquipped(follower,item));Assert.Null(follower.GetEffect<RecruitedEffect>());
        }
        [Test] public void UnequipVetoRetainsWornItem()
        {var item=Gear();Assert.True(InventorySystem.Equip(follower,item));string command=Choice("CompanionUnequip",item);Assert.NotNull(command);follower.AddPart(new Callback{Event="BeforeUnequip",Veto=true});Assert.False(Run(command));Assert.True(InventorySystem.IsEquipped(follower,item));Assert.False(Pack.Objects.Contains(item));}
        [Test] public void ComparisonChangedByOuterCallbackIsNotPublishedAsCurrent()
        {var item=Gear();string command=Choice("CompanionCompare",item);Assert.NotNull(command);leader.AddPart(new Callback{Event="AfterInventoryAction",Change=()=>Assert.True(InventorySystem.Equip(follower,item))});Assert.False(Run(command));Assert.True(InventorySystem.IsEquipped(follower,item));Assert.False(MessageLog.HasPendingAnnouncement);}
        [TestCase(false)] [TestCase(true)] public void SplitPreparedGearCannotChangeItsRequirementsOrBecomeBound(bool bind)
        {
            var old=Gear("protected");var hands=body.GetPartsByType("Hand");Assert.True(InventorySystem.Equip(follower,old,hands[1]));old.SetTag("NoDrop");
            var item=Gear();item.AddPart(new StackerPart{StackCount=3});string command=Choice("CompanionEquip",item);Assert.NotNull(command);
            var callback=new Callback{Event="BeforeEquip",Edit=e=>{var prepared=e.GetParameter<Entity>("Item");Assert.AreNotSame(item,prepared);if(bind)prepared.SetTag("NoDrop");else prepared.GetPart<EquippablePart>().UsesSlots="Hand,Hand";}};follower.AddPart(callback);
            Assert.False(Run(command));Assert.AreSame(old,hands[1]._Equipped);Assert.Null(hands[0]._Equipped);Assert.AreEqual(3,item.GetPart<StackerPart>().StackCount);
            follower.RemovePart(callback);Assert.True(Run(command));Assert.AreSame(old,hands[1]._Equipped);Assert.AreEqual(2,item.GetPart<StackerPart>().StackCount);
        }
    }
}
