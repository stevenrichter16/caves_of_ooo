using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class WeaponMerchantConsignmentTests : FiftyWorldFixture
    {
        static readonly string[] Choices={"SplitHaftTokenTrinket","Mace","Hatchet","LongSword","Battleaxe","Warhammer","SteelBladeComponent","SerratedEdgeComponent","StunGasGrenade"};
        CavesOfOoo.Data.EntityFactory oldTrader,oldRestock;
        [SetUp] public void PrepareWeapons()
        {
            oldTrader=TraderPart.Factory;oldRestock=TraderRestockSystem.Factory;
            TraderPart.Factory=null;TraderRestockSystem.Factory=Factory;Zone.ZoneID="Overworld.14.9.0";
            Pack.MaxWeight=1000;TradeSystem.SetDrams(Actor,10000);
        }
        [TearDown] public void RestoreWeapons()
        {TraderPart.Factory=oldTrader;TraderRestockSystem.Factory=oldRestock;QuillholdFactoryProbe.CreatedCallback=null;QuillholdFactoryProbe.Callback=null;}
        Entity Smith(string bp="Weaponsmith")
        {var e=Place(bp);e.ID="general-weapon-supply";e.GetPart<InventoryPart>().MaxWeight=1000;TradeSystem.SetDrams(e,10000);return e;}
        static int Units(Entity e,string bp)=>e.GetPart<InventoryPart>().Objects.Where(x=>x.BlueprintName==bp).Sum(BarterDeal.Units);
        static string Key(Entity e,Entity item)=>(string)typeof(MerchantStockService).GetMethod("Key",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{e,item});
        Entity Saved(Entity e)
        {
            using(var stream=new MemoryStream())
            {var w=new SaveWriter(stream);w.WriteEntityReference(e);w.WriteQueuedEntityBodies();stream.Position=0;var r=new SaveReader(stream,Factory);var copy=r.ReadEntityReference();r.ReadEntityBodies();return copy;}
        }
        MerchantStockPart Start(Entity e,int tick=10)
        {Assert.True(MerchantStockService.Reconcile(e,Zone,tick));var s=e.GetPart<MerchantStockPart>();Assert.NotNull(s);return s;}
        MerchantStockPart Legacy(Entity e,int stapleTick=10)
        {
            var goods=new[]{Factory.CreateEntity("ShortSword"),Factory.CreateEntity("Spear")};
            foreach(var item in goods)Assert.True(e.GetPart<InventoryPart>().AddObject(item));
            var s=new MerchantStockPart{ProfileId="WeaponsmithStock",Generation=0,LastStapleTick=stapleTick,LastSpecialTick=10,
                Specials=goods.ToList(),SpecialKeys=goods.Select(x=>Key(e,x)).ToList(),SelectionRaw="ShortSword|Spear",BonusApplied=false};
            Assert.True(s.SpecialKeys.All(x=>!string.IsNullOrEmpty(x)));e.AddPart(s);return s;
        }
        [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.10.0")] [TestCase("Overworld.6.6.1")]
        public void GenuineWeaponMerchantsOutsideCinderholdJoinTheSavedStockPolicy(string zone)
        {Zone.ZoneID=zone;var e=Smith();var s=Start(e);Assert.AreEqual("WeaponsmithStock",s.ProfileId);Assert.AreEqual(2,s.Specials.Count);}
        [TestCase("Dagger")] [TestCase("ShortSword")] [TestCase("Spear")]
        [TestCase("OakHaftComponent")] [TestCase("LeatherBindingComponent")]
        public void WeaponStandardsRemainAvailableWithoutWaitingForASpecial(string bp)
        {var e=Smith();Start(e);Assert.AreEqual(1,Units(e,bp));Assert.False(e.GetPart<MerchantStockPart>().Specials.Any(x=>x.BlueprintName==bp));}
        [Test] public void CinderholdKeepsItsExtraSpikeFloorAlongsideNewStandardWeapons()
        {Zone.ZoneID="Overworld.6.6.0";var e=Smith();Start(e);Assert.AreEqual(2,Units(e,"IronSpikeComponent"));Assert.AreEqual(1,Units(e,"ShortSword"));Assert.AreEqual(1,Units(e,"Spear"));}

        [Test] public void SavedPreClatterDaggerCountsTowardTheRepairShelfWithoutRewritingIt()
        {
            Zone.ZoneID = "Overworld.6.6.0";
            var original = Smith();
            var resident = Factory.CreateEntity("Dagger");
            Assert.True(original.GetPart<InventoryPart>().AddObject(resident));
            string currentKey = Key(original, resident);
            Assert.IsNotEmpty(currentKey);
            resident.RemovePart(resident.GetPart<ClatteringPart>());

            var smith = Saved(original);
            Assert.True(Zone.RemoveEntity(original));
            Assert.True(Zone.AddEntity(smith, 11, 10));
            var savedDagger = smith.GetPart<InventoryPart>().Objects.Single();
            Assert.AreEqual(currentKey, Key(smith, savedDagger));
            Start(smith);

            Assert.AreEqual(1, Units(smith, "Dagger"));
            Assert.AreEqual(2, Units(smith, "IronSpikeComponent"));
            Assert.False(savedDagger.HasPart<ClatteringPart>());
            Assert.AreEqual(resident.ID, savedDagger.ID);
        }

        [TestCase("disabled")] [TestCase("duplicate")] [TestCase("foreign owner")]
        public void AlteredDaggerCannotSatisfyTheMerchantFloor(string defect)
        {
            var smith = Smith();
            var dagger = Factory.CreateEntity("Dagger");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(dagger));
            var clatter = dagger.GetPart<ClatteringPart>();
            if (defect == "disabled") clatter.Enabled = false;
            else if (defect == "duplicate") dagger.AddPart(new ClatteringPart());
            else clatter.ParentEntity = Actor;
            Assert.IsNull(Key(smith, dagger));

            Start(smith);
            Assert.AreEqual(2, Units(smith, "Dagger"));
            Assert.AreSame(smith, dagger.GetPart<PhysicsPart>().InInventory);
        }

        [Test] public void LaterFactoryCallbackCannotTurnAStagedDaggerIntoALegacyDagger()
        {
            var smith = Smith();
            Factory.RegisterPartType<QuillholdFactoryProbe>();
            foreach (string blueprint in new[] { "Dagger", "ShortSword" })
                Factory.Blueprints[blueprint].Parts[nameof(QuillholdFactoryProbe)] = new Dictionary<string, string>();
            Entity staged = null;
            bool stripped = false;
            QuillholdFactoryProbe.CreatedCallback = item =>
            {
                if (item.BlueprintName == "Dagger") staged = item;
                else stripped = staged.RemovePart(staged.GetPart<ClatteringPart>());
            };

            bool committed = MerchantStockService.Reconcile(smith, Zone, 10);
            Assert.True(stripped);
            Assert.True(ClatteringPart.Applies(staged), "The saved-item fallback can still supply the capability.");
            Assert.False(committed);
            Assert.IsNull(smith.GetPart<MerchantStockPart>());
            Assert.IsEmpty(smith.GetPart<InventoryPart>().Objects);
        }

        [Test] public void FreshDaggerMustCarryItsOwnClatterEvenIfSavedDaggersHaveAFallback()
        {
            var smith = Smith();
            Factory.RegisterPartType<QuillholdFactoryProbe>();
            Factory.Blueprints["Dagger"].Parts[nameof(QuillholdFactoryProbe)] = new Dictionary<string, string>();
            bool fired = false;
            QuillholdFactoryProbe.CreatedCallback = dagger =>
            {
                fired = true;
                dagger.RemovePart(dagger.GetPart<ClatteringPart>());
            };
            Assert.False(MerchantStockService.Reconcile(smith, Zone, 10));
            Assert.True(fired);
            Assert.IsNull(smith.GetPart<MerchantStockPart>());
            Assert.IsEmpty(smith.GetPart<InventoryPart>().Objects);
        }
        [Test] public void GeneralSmithDoesNotInventCinderholdRegionalSpikeGrant()
        {var e=Smith();Start(e);Assert.Zero(Units(e,"IronSpikeComponent"));}
        [Test] public void NineRemainingOriginalOptionalKindsCycleWithoutCoreDuplicates()
        {
            var e=Smith();var s=Start(e);var seen=new HashSet<string>();
            for(int n=0;n<Choices.Length;n++)
            {if(n>0)Assert.True(MerchantStockService.Reconcile(e,Zone,10+n*1200));Assert.AreEqual(2,s.Specials.Count);foreach(var x in s.Specials){seen.Add(x.BlueprintName);Assert.AreEqual(1,BarterDeal.Units(x));}}
            CollectionAssert.AreEquivalent(Choices,seen);Assert.AreEqual(1,Units(e,"ShortSword"));Assert.AreEqual(1,Units(e,"Spear"));
        }

        [Test]
        public void SoldFireMossSustainsOneFlameQuenchedSpecialPerRotation()
        {
            var smith = Smith();
            var other = Place("Weaponsmith", 12, 10);
            TradeSystem.SetDrams(other, 500);
            var stock = Start(smith);
            var ordinary = Start(other);
            for (int i = 0; i < 2; i++) Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            Assert.AreEqual(2, Units(smith, "FireMoss"));
            Assert.That(MerchantStockService.Describe(smith), Does.Contain("fire-moss").IgnoreCase);
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 1209));
            Assert.False(stock.Specials.Any(x => x.HasPart<WeaponTemperPart>()));
            for (int day = 1; day <= 2; day++)
            {
                Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 1200 * day));
                Assert.AreEqual(2, stock.Specials.Count);
                var sword = stock.Specials.Single(x => x.HasPart<WeaponTemperPart>());
                Assert.AreEqual("LongSword", sword.BlueprintName);
                Assert.That(sword.GetDisplayName(), Does.Contain("flame-quenched"));
                Assert.That(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Burning,"));
                Assert.AreEqual(1, sword.GetPart<WeaponTemperPart>().TemperCount);
                Assert.AreEqual(2 - day, Units(smith, "FireMoss"));
                StringAssert.Contains("Flame-quenched blade on rack", MerchantStockService.Describe(smith));
                StringAssert.Contains(day == 1 ? "Moss held" : "Accepting fire-moss", MerchantStockService.Describe(smith));
            }
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 3610));
            Assert.False(stock.Specials.Any(x => x.HasPart<WeaponTemperPart>()));
            Assert.True(MerchantStockService.Reconcile(other, Zone, 1210));
            Assert.False(ordinary.Specials.Any(x => x.HasPart<WeaponTemperPart>()));
        }

        string AskAboutQuenching(Entity smith)
        {
            try
            {
                Assert.True(ConversationManager.StartConversation(smith, Actor));
                int choice = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.Contains("make with fire-moss"));
                Assert.That(choice, Is.GreaterThanOrEqualTo(0));
                Assert.True(ConversationManager.SelectChoice(choice));
                Assert.AreEqual("WorkshopQuench", ConversationManager.CurrentNode.ID);
                return ConversationManager.CurrentText;
            }
            finally { ConversationManager.EndConversation(); }
        }

        [TestCase(true, null, true)]      // Authored destination, not generated yet.
        [TestCase(false, null, false)]    // No named Cinderhold here.
        [TestCase(true, "old-town", false)]
        [TestCase(true, "harvested", true)]
        [TestCase(true, "foreign-post", false)]
        public void AskingWhereToFindMossRespectsTheExistingTownWithoutGeneratingIt(
            bool namedTown, string cachedTown, bool mentionsYard)
        {
            var world = OverworldZoneManager.CreateDetached(Factory, 137, true);
            Zone.ZoneID = "Overworld.10.10.0";
            Zone yard = null;
            if (cachedTown != null)
            {
                yard = new Zone(CinderholdCompositionPlan.ZoneID);
                var board = Factory.CreateEntity("CinderholdNoticeBoard");
                board.Properties["SettlementId"] = cachedTown == "foreign-post" ? Zone.ZoneID : yard.ZoneID;
                // An authentic pre-revision inscription is evidence even after the last mat was taken.
                if (cachedTown != "old-town")
                    board.GetPart<ExaminablePart>().Text += "\nFire-moss grows on the warm stone at the far end of the workshop yard. The smith buys it for flame quenching.";
                Assert.True(yard.AddEntity(board, 40, 12));
                world.SetActiveZone(yard);
            }
            world.SetActiveZone(Zone);
            if (!namedTown) world.WorldMap.SetPOI(6, 6, null);
            var smith = Smith();
            var stock = Start(smith);
            int generation = stock.Generation;
            int zones = world.CachedZoneCount;

            try
            {
                Assert.True(ConversationManager.StartConversation(smith, Actor));
                int quench = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.Contains("make with fire-moss"));
                Assert.That(quench, Is.GreaterThanOrEqualTo(0));
                Assert.True(ConversationManager.SelectChoice(quench));
                int source = ConversationManager.VisibleChoices.ToList().FindIndex(c => c.Text.Contains("find a loose mat"));
                Assert.That(source, Is.GreaterThanOrEqualTo(0));
                Assert.True(ConversationManager.SelectChoice(source));
                string answer = ConversationManager.CurrentText.ToLowerInvariant();
                StringAssert.Contains("apothecar", answer);
                StringAssert.Contains("sometimes sell", answer);
                Assert.AreEqual(mentionsYard, answer.Contains("cinderhold"));
                if (mentionsYard) StringAssert.Contains("pick it clean", answer);
                Assert.AreEqual(zones, world.CachedZoneCount);
                Assert.AreEqual(cachedTown != null, world.CachedZones.TryGetValue(CinderholdCompositionPlan.ZoneID, out var after));
                Assert.AreSame(yard, after);
                Assert.AreEqual(generation, stock.Generation);
            }
            finally { ConversationManager.EndConversation(); }
        }

        [Test]
        public void CounterShowsOnlyTheSmithsActualQuenchedLotWithoutBuyingAnything()
        {
            var smith = Smith();
            var stock = Start(smith);
            StringAssert.Contains("Nothing flame-quenched", AskAboutQuenching(smith));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            StringAssert.Contains("moss for my next lot", AskAboutQuenching(smith));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 1210));
            var blade = stock.Specials.Single(item => item.HasPart<WeaponTemperPart>());
            int ask = TradeSystem.GetBuyPrice(blade, TradeSystem.GetTradePerformance(Actor), smith);
            TradeSystem.SetDrams(Actor, 1);
            int smithPurse = TradeSystem.GetDrams(smith);
            string answer = AskAboutQuenching(smith);
            StringAssert.Contains(blade.GetDisplayName(), answer);
            StringAssert.DoesNotContain("drams", answer);
            Assert.AreEqual(1, TradeSystem.GetDrams(Actor));
            Assert.AreEqual(smithPurse, TradeSystem.GetDrams(smith));
            Assert.AreSame(smith, blade.GetPart<PhysicsPart>().InInventory);
            Assert.True(MerchantStockService.IsSpecial(smith, blade));

            TradeSystem.SetDrams(Actor, ask);
            Assert.True(TradeSystem.BuyFromTrader(Actor, smith, blade));
            StringAssert.Contains("Nothing flame-quenched", AskAboutQuenching(smith));
            StringAssert.DoesNotContain("blade on rack", MerchantStockService.Describe(smith));
            CollectionAssert.Contains(Pack.Objects, blade);
        }

        [TestCase(340, "around Height tomorrow")]
        [TestCase(1300, "around Height today")]
        [TestCase(1530, "later this Height")]
        public void MossOnTheRackAndSpokenScheduleUseTheSameSavedDayWindow(int now, string when)
        {
            var smith = Smith();
            var stock = Start(smith, 339);
            Clock.RestoreSavedState(now, true, Actor, null);
            StringAssert.DoesNotContain(when, MerchantStockService.Describe(smith));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            StringAssert.Contains(when, MerchantStockService.Describe(smith));
            StringAssert.Contains(when, AskAboutQuenching(smith));
            Assert.AreEqual(339, stock.LastSpecialTick);
            Assert.AreEqual(1, Units(smith, "FireMoss"));
        }

        [Test]
        public void AskingAboutADueLotAtTheCounterWorksOneMatWithoutOpeningTrade()
        {
            var smith = Smith();
            var stock = Start(smith);
            for (int i = 0; i < 2; i++)
                Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            int due = stock.LastSpecialTick + WorldClock.DayLengthTicks;
            int oldGeneration = stock.Generation;
            Clock.RestoreSavedState(due - 1, true, Actor, null);
            StringAssert.Contains("moss for my next lot", AskAboutQuenching(smith));
            Assert.AreEqual(2, Units(smith, "FireMoss"));
            Assert.AreEqual(oldGeneration, stock.Generation);

            Clock.RestoreSavedState(due, true, Actor, null);
            using (MerchantStockService.BeginView(smith))
            {
                StringAssert.Contains("moss for my next lot", AskAboutQuenching(smith));
                Assert.AreEqual(2, Units(smith, "FireMoss"));
                Assert.AreEqual(oldGeneration, stock.Generation);
            }
            string answer = AskAboutQuenching(smith);
            var blade = stock.Specials.Single(item => item.HasPart<WeaponTemperPart>());
            StringAssert.Contains(blade.GetDisplayName(), answer);
            Assert.True(MerchantStockService.IsSpecial(smith, blade));
            Assert.AreSame(smith, blade.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(oldGeneration + 1, stock.Generation);
            Assert.AreEqual(due, stock.LastSpecialTick);

            StringAssert.Contains(blade.GetDisplayName(), AskAboutQuenching(smith));
            Assert.AreSame(blade, stock.Specials.Single(item => item.HasPart<WeaponTemperPart>()));
            Assert.AreEqual(1, Units(smith, "FireMoss"));
            Assert.AreEqual(oldGeneration + 1, stock.Generation);
        }

        [Test]
        public void TheSmithsMossAndItsNextConsignmentSurviveContinue()
        {
            var original = Smith();
            Start(original);
            Assert.True(TradeSystem.SellToTrader(Actor, original, Carry("FireMoss")));
            var smith = Saved(original);
            Assert.True(Zone.RemoveEntity(original));
            Assert.True(Zone.AddEntity(smith, 11, 10));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 1210));
            var stock = smith.GetPart<MerchantStockPart>();
            var sword = stock.Specials.SingleOrDefault(item => item.HasPart<WeaponTemperPart>());
            Assert.NotNull(sword);
            Assert.Zero(Units(smith, "FireMoss"));
            var loaded = Saved(smith);
            Assert.AreEqual(sword.ID, loaded.GetPart<MerchantStockPart>().Specials.Single(item => item.HasPart<WeaponTemperPart>()).ID);
            Assert.True(TradeSystem.BuyFromTrader(Actor, smith, sword));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 2410));
            Assert.Contains(sword, Pack.Objects);
            Assert.That(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Burning,"));
        }

        [Test]
        public void MissingBladeDefersTheLotAndKeepsTheActualMoss()
        {
            var smith = Smith();
            var stock = Start(smith);
            var original = stock.Specials.ToArray();
            var moss = Carry("FireMoss");
            Assert.True(TradeSystem.SellToTrader(Actor, smith, moss));
            var blueprint = Factory.Blueprints["LongSword"];
            Assert.True(Factory.Blueprints.Remove("LongSword"));
            try
            {
                Assert.False(MerchantStockService.Reconcile(smith, Zone, 1210));
                Assert.AreEqual(10, stock.LastSpecialTick);
                CollectionAssert.AreEqual(original, stock.Specials);
                Assert.AreSame(smith, moss.GetPart<PhysicsPart>().InInventory);
            }
            finally { Factory.Blueprints.Add("LongSword", blueprint); }
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 1210));
            Assert.Zero(Units(smith, "FireMoss"));
        }

        [Test]
        public void AFreeUntradeableReagentCannotSupplyACommercialTemper()
        {
            var smith = Smith();
            var stock = Start(smith);
            var moss = Factory.CreateEntity("FireMoss");
            moss.SetTag("NoTrade");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(moss));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 1210));
            Assert.False(stock.Specials.Any(item => item.HasPart<WeaponTemperPart>()));
            Assert.AreSame(smith, moss.GetPart<PhysicsPart>().InInventory);
        }
        [TestCase("both")] [TestCase("staples")] [TestCase("specials")]
        public void SavedPromotedSpecialsSurviveBothIndependentClockBoundaries(string clock)
        {
            var original=Smith();Legacy(original,clock=="specials"?1000:10);var e=Saved(original);
            Assert.True(Zone.RemoveEntity(original));Assert.True(Zone.AddEntity(e,11,10));var s=e.GetPart<MerchantStockPart>();var old=s.Specials.ToArray();var ids=old.Select(x=>x.ID).ToArray();
            int tick=clock=="staples"?311:1210;Assert.True(MerchantStockService.Reconcile(e,Zone,tick));
            foreach(var x in old){Assert.Contains(x,e.GetPart<InventoryPart>().Objects);Assert.AreEqual(1,Units(e,x.BlueprintName));}
            if(clock=="staples"){CollectionAssert.AreEqual(ids,s.Specials.Select(x=>x.ID));Assert.Zero(s.Generation);Assert.AreEqual(10,s.LastSpecialTick);}
            else {Assert.AreEqual(1,s.Generation);Assert.False(s.Specials.Any(old.Contains));Assert.True(s.Specials.All(x=>Choices.Contains(x.BlueprintName)));}
            var copy=Saved(e);Assert.AreEqual(s.SelectionRaw,copy.GetPart<MerchantStockPart>().SelectionRaw);Assert.AreEqual(1,Units(copy,"ShortSword"));Assert.AreEqual(1,Units(copy,"Spear"));
        }
        [TestCase(false)] [TestCase(true)]
        public void ModifiedOrEscapedPromotedGoodsStayRealAndDoNotHideCanonicalDeficits(bool escaped)
        {
            var e=Smith();var s=Legacy(e);var old=s.Specials[0];
            if(escaped){Assert.True(e.GetPart<InventoryPart>().RemoveObject(old));Assert.True(Pack.AddObject(old));}
            else old.GetPart<MeleeWeaponPart>().BaseDamage="99d9";
            Assert.True(MerchantStockService.Reconcile(e,Zone,1210));Assert.False(MerchantStockService.IsSpecial(e,old));
            Assert.AreSame(escaped?Actor:e,old.GetPart<PhysicsPart>().InInventory);Assert.AreEqual(escaped?1:2,Units(e,"ShortSword"));
            Assert.AreEqual(1,e.GetPart<InventoryPart>().Objects.Count(x=>x.BlueprintName=="ShortSword"&&x.GetPart<MeleeWeaponPart>().BaseDamage=="1d6"));
        }
        [TestCase("Tinker")] [TestCase("Quartermaster")] [TestCase("Arcanist")]
        public void NonWeaponVendorsKeepTheirExistingStockPolicy(string bp)
        {var e=Smith(bp);Assert.False(MerchantStockService.Reconcile(e,Zone,10));Assert.IsNull(e.GetPart<MerchantStockPart>());}
        [TestCase(false)] [TestCase(true)]
        public void BothAuthenticStockDeclarationsRemainRequired(bool property)
        {var e=Smith();if(property)e.Properties[TraderRestockSystem.ShopStockTableProp]="MerchantStock";else e.GetPart<TraderPart>().StockTable="MerchantStock";Assert.False(MerchantStockService.Reconcile(e,Zone,10));}
        [Test] public void ActiveViewAndPendingTradeKeepAnOldCurrentLotIntact()
        {
            var e=Smith();var s=Legacy(e);var old=s.Specials.ToArray();using(MerchantStockService.BeginView(e))Assert.False(MerchantStockService.Reconcile(e,Zone,1210));
            var deal=new BarterDeal(Actor,e);Assert.True(deal.SetTake(old[0],1));Assert.False(MerchantStockService.Reconcile(e,Zone,1210));MerchantStockService.ForgetOffer(deal);
            CollectionAssert.AreEqual(old,s.Specials);Assert.True(MerchantStockService.Reconcile(e,Zone,1210));
        }
        static IEnumerable<TestCaseData> WeaponFields()
        {foreach(string bp in new[]{"Dagger","ShortSword","Spear"})foreach(string field in new[]{"BaseDamage","PenBonus","HitBonus","MaxStrengthBonus","Stat","Attributes","OnHitEffectsRaw","EmitGasOnHitRaw"})yield return new TestCaseData(bp,field);}
        [TestCaseSource(nameof(WeaponFields))]
        public void FreshStandardWeaponsCannotBeRedefinedByFactoryCallbacks(string bp,string fieldName)
        {
            var e=Smith();Factory.RegisterPartType<QuillholdFactoryProbe>();Factory.Blueprints[bp].Parts[nameof(QuillholdFactoryProbe)]=new Dictionary<string,string>();bool fired=false;
            QuillholdFactoryProbe.CreatedCallback=item=>{fired=true;var field=typeof(MeleeWeaponPart).GetField(fieldName);field.SetValue(item.GetPart<MeleeWeaponPart>(),field.FieldType==typeof(string)?(object)"changed":99);};
            Assert.False(MerchantStockService.Reconcile(e,Zone,10));Assert.True(fired);Assert.IsNull(e.GetPart<MerchantStockPart>());Assert.IsEmpty(e.GetPart<InventoryPart>().Objects);
        }
        [TestCase("Dagger")] [TestCase("ShortSword")] [TestCase("Spear")]
        public void AStandardWeaponRequiresItsActualOwnedWeaponPart(string bp)
        {
            var e=Smith();Factory.RegisterPartType<QuillholdFactoryProbe>();Factory.Blueprints[bp].Parts[nameof(QuillholdFactoryProbe)]=new Dictionary<string,string>();bool fired=false;
            QuillholdFactoryProbe.CreatedCallback=item=>{fired=true;item.RemovePart(item.GetPart<MeleeWeaponPart>());};
            Assert.False(MerchantStockService.Reconcile(e,Zone,10));Assert.True(fired);Assert.IsNull(e.GetPart<MerchantStockPart>());Assert.IsEmpty(e.GetPart<InventoryPart>().Objects);
        }
    }
}
