using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// The smith's second quenching material, and the finite commission both routes fill.
    /// The fire-moss trip that is already played and recorded
    /// (Docs/Verification/MachineSystems/BrinnaDailyPickup20261130) stays the regression
    /// case in WeaponMerchantConsignmentTests; this file is the second material and the
    /// arithmetic that must hold with two of them on one shelf.
    /// </summary>
    public sealed class WorkshopQuenchMaterialTests : FiftyWorldFixture
    {
        CavesOfOoo.Data.EntityFactory oldTrader, oldRestock;

        [SetUp] public void PrepareWorkshop()
        {
            oldTrader = TraderPart.Factory; oldRestock = TraderRestockSystem.Factory;
            TraderPart.Factory = null; TraderRestockSystem.Factory = Factory; Zone.ZoneID = "Overworld.14.9.0";
            Pack.MaxWeight = 1000; TradeSystem.SetDrams(Actor, 10000);
        }
        [TearDown] public void RestoreWorkshop()
        { TraderPart.Factory = oldTrader; TraderRestockSystem.Factory = oldRestock; }

        Entity Smith()
        {
            var e = Place("Weaponsmith"); e.ID = "general-weapon-supply";
            e.GetPart<InventoryPart>().MaxWeight = 1000; TradeSystem.SetDrams(e, 10000);
            return e;
        }
        /// <summary>A smith who also runs a porter order, so the commission applies.</summary>
        Entity Commissioner()
        {
            var e = Smith();
            var worker = Place("CinderholdWorkshopPorter", 12, 10);
            e.AddPart(new MerchantPickupPart
            {
                Worker = worker, MaterialBlueprint = "FireMoss",
                MaterialBlueprintsRaw = WorkshopQuenchStock.AcceptedRaw,
                MaterialName = WorkshopQuenchStock.AcceptedNames, MaxUnits = WorkshopQuenchStock.Commission,
            });
            return e;
        }
        static int Units(Entity e, string bp) =>
            e.GetPart<InventoryPart>().Objects.Where(x => x.BlueprintName == bp).Sum(BarterDeal.Units);
        MerchantStockPart Start(Entity e, int tick = 10)
        { Assert.True(MerchantStockService.Reconcile(e, Zone, tick)); var s = e.GetPart<MerchantStockPart>(); Assert.NotNull(s); return s; }
        static Entity Tempered(MerchantStockPart stock) => stock.Specials.SingleOrDefault(x => x.HasPart<WeaponTemperPart>());
        Entity Saved(Entity e)
        {
            using var stream = new MemoryStream();
            var w = new SaveWriter(stream); w.WriteEntityReference(e); w.WriteQueuedEntityBodies();
            stream.Position = 0; var r = new SaveReader(stream, Factory);
            var copy = r.ReadEntityReference(); r.ReadEntityBodies(); return copy;
        }

        // ══════════════════ the second material ══════════════════

        [Test]
        public void LoadedSmithFinishesDueQuenchBeforeTradeAndLeavesOreForTheNextDay()
        {
            var smith = Smith();
            Place("TinkersForge", 13, 10);
            var stock = Start(smith);
            Assert.IsNull(smith.GetPart<MerchantPickupPart>());
            var ore = Carry("ChoirIron");
            var quench = Carry("FrostLichen");
            Assert.True(TradeSystem.SellToTrader(Actor, smith, ore));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, quench));
            Assert.AreSame(smith, ore.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(smith, quench.GetPart<PhysicsPart>().InInventory);
            int due = stock.LastSpecialTick + WorldClock.DayLengthTicks;
            int previousGeneration = stock.Generation;

            smith.GetPart<BrainPart>().CurrentZone = Zone;
            Clock.AdvanceClock(due - 1);
            Assert.True(AIBoredEvent.Check(smith), "Work that is not yet due leaves the idle event available.");
            Assert.AreEqual(previousGeneration, stock.Generation);
            Assert.IsNull(Tempered(stock));
            Assert.AreEqual(1, Units(smith, "FrostLichen"));

            Clock.AdvanceClock(1);
            Assert.False(AIBoredEvent.Check(smith), "Finishing the due quench takes this idle opportunity.");
            var blade = Tempered(stock);
            Assert.NotNull(blade, "The loaded smith did not finish a due consignment on her own turn before any trade opened.");
            Assert.That(blade.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Frozen,"));
            Assert.AreSame(smith, blade.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(due, stock.LastSpecialTick);
            Assert.AreEqual(previousGeneration + 1, stock.Generation);
            Assert.AreEqual(0, Units(smith, "FrostLichen"));
            Assert.AreSame(smith, ore.GetPart<PhysicsPart>().InInventory);
            Assert.False(stock.Specials.Any(i => i.HasPart<EnhancementChoirIron>()));

            Assert.True(AIBoredEvent.Check(smith), "The paid lot cannot consume another idle opportunity at the same tick.");
            for (int opened = 0; opened < 2; opened++)
            {
                Assert.False(MerchantStockService.Reconcile(smith, Zone, Clock.TickCount));
                using (MerchantStockService.BeginView(smith))
                    Assert.AreSame(blade, Tempered(stock));
            }
            Assert.AreEqual(previousGeneration + 1, stock.Generation);
            Assert.AreEqual(1, Units(smith, "ChoirIron"));

            Clock.AdvanceClock(WorldClock.DayLengthTicks);
            Assert.False(AIBoredEvent.Check(smith));
            Assert.AreEqual(previousGeneration + 2, stock.Generation);
            Assert.AreEqual(0, Units(smith, "ChoirIron"));
            Assert.That(stock.Specials.Count(i => i.HasPart<EnhancementChoirIron>()), Is.EqualTo(1));
            Assert.IsNull(Tempered(stock));
        }

        [Test]
        public void FrozenAndLastStunTurnHoldDueInputUntilAWorkingIdleAction()
        {
            var smith = Smith();
            Place("TinkersForge", 13, 10);
            var stock = Start(smith);
            var quench = Carry("FrostLichen");
            Assert.True(TradeSystem.SellToTrader(Actor, smith, quench));
            int previousGeneration = stock.Generation;
            int due = stock.LastSpecialTick + WorldClock.DayLengthTicks;
            smith.GetPart<BrainPart>().CurrentZone = Zone;
            Clock.AdvanceClock(due);

            Assert.True(smith.ForceApplyEffect(new FrozenEffect(), zone: Zone));
            Assert.True(AIBoredEvent.Check(smith));
            Assert.True(smith.HasEffect<FrozenEffect>());
            Assert.AreSame(smith, quench.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, Units(smith, "FrostLichen"));
            Assert.AreEqual(previousGeneration, stock.Generation);
            Assert.IsNull(Tempered(stock));

            Assert.True(smith.RemoveEffect<FrozenEffect>());
            Assert.True(smith.ForceApplyEffect(new StunnedEffect(duration: 1), zone: Zone));
            var begin = GameEvent.New("BeginTakeAction");
            begin.SetParameter("Zone", (object)Zone);
            Assert.False(smith.FireEventAndRelease(begin), "The last tick of stun still vetoes the action.");
            Clock.EndTurn(smith, Zone);
            Assert.False(smith.HasEffect<StunnedEffect>());
            Assert.AreEqual(previousGeneration, stock.Generation, "The end of the blocked turn must never count as idle work.");
            Assert.AreSame(smith, quench.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(Tempered(stock));

            Clock.AdvanceClock(TurnManager.ActionThreshold / TurnManager.DefaultSpeed);
            Assert.False(AIBoredEvent.Check(smith));
            Assert.NotNull(Tempered(stock), "The next genuine idle opportunity can finish the same due work.");
            Assert.AreEqual(Clock.TickCount, stock.LastSpecialTick);
            Assert.AreEqual(previousGeneration + 1, stock.Generation);
            Assert.AreEqual(0, Units(smith, "FrostLichen"));
        }

        [TestCase("missing")]
        [TestCase("distant")]
        [TestCase("occluded")]
        [TestCase("seated")]
        public void NoAccessibleWorkingForgeLeavesDueStockForAnOrdinaryCounterVisit(string situation)
        {
            var smith = Smith();
            var stock = Start(smith);
            var ore = Carry("ChoirIron");
            Assert.True(TradeSystem.SellToTrader(Actor, smith, ore));
            if (situation != "missing")
                Place("TinkersForge", situation == "distant" ? 14 : 13, 10);
            if (situation == "occluded")
            {
                Place("Wall", 12, 10);
                Assert.False(AIHelpers.HasLineOfSight(Zone, 11, 10, 13, 10));
            }
            if (situation == "seated")
            {
                var bed = Place("Bed", 11, 10);
                Assert.True(smith.ForceApplyEffect(new SittingEffect(bed), zone: Zone));
                Assert.AreSame(bed, smith.GetEffect<SittingEffect>()?.Furniture);
            }
            int generation = stock.Generation;
            int due = stock.LastSpecialTick + WorldClock.DayLengthTicks;
            smith.GetPart<BrainPart>().CurrentZone = Zone;
            Clock.AdvanceClock(due);

            Assert.True(AIBoredEvent.Check(smith), "Work away from a usable forge leaves idle behavior available.");
            Assert.AreEqual(generation, stock.Generation);
            Assert.AreSame(smith, ore.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, Units(smith, "ChoirIron"));
            Assert.False(stock.Specials.Any(item => item.HasPart<EnhancementChoirIron>()));

            Assert.True(MerchantStockService.Reconcile(smith, Zone, due), "Opening trade keeps the normal consignment fallback.");
            using (MerchantStockService.BeginView(smith))
            {
                Assert.AreEqual(0, Units(smith, "ChoirIron"));
                Assert.AreEqual(1, stock.Specials.Count(item => item.HasPart<EnhancementChoirIron>()));
            }
        }

        [Test]
        public void ADeliveredOreMakesOneOrdinarilyPricedChoirIronBlade()
        {
            var smith = Commissioner();
            var stock = Start(smith);
            var ore = Carry("ChoirIron");
            Assert.True(TradeSystem.SellToTrader(Actor, smith, ore));
            Assert.That(MerchantStockService.Describe(smith), Does.Contain("choir-iron ore").And.Contain("+6 damage against fungal"));
            Assert.AreEqual(3, WorkshopQuenchStock.Room(smith));
            Assert.That(smith.GetPart<MerchantPickupPart>().MaterialBlueprintsRaw.Split(','), Does.Not.Contain("ChoirIron"));

            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            var blade = stock.Specials.Single(item => item.HasPart<EnhancementChoirIron>());
            Assert.AreEqual("LongSword", blade.BlueprintName);
            Assert.That(blade.GetDisplayName(), Does.Contain("choir-iron-edged"));
            Assert.AreEqual(6, blade.GetPart<EnhancementChoirIron>().BonusDamage);
            Assert.AreEqual("Fungal", blade.GetPart<EnhancementChoirIron>().TargetMaterialTag);
            Assert.AreEqual(Factory.CreateEntity("LongSword").GetPart<CommercePart>().Value, blade.GetPart<CommercePart>().Value);
            Assert.False(blade.HasPart<WeaponTemperPart>());
            Assert.AreEqual(2, stock.Specials.Count);
            Assert.AreEqual(0, Units(smith, "ChoirIron"));
            Assert.IsNull(ore.GetPart<PhysicsPart>().InInventory);
            Assert.False(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            var restored = Saved(smith);
            Assert.AreEqual(blade.ID, restored.GetPart<MerchantStockPart>().Specials.Single(s => s.HasPart<EnhancementChoirIron>()).ID);
            Assert.AreEqual(0, Units(restored, "ChoirIron"));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.False(stock.Specials.Any(item => item.HasPart<EnhancementChoirIron>()));
        }

        [TestCase("FireMoss", "fire-moss", "FrostLichen")]
        [TestCase("FrostLichen", "frost lichen", "SparkRoot")]
        [TestCase("SparkRoot", "spark-root", "FireMoss")]
        public void OnlyAnUnchangedShopSpecialNamesItsOwnQuench(string material, string label, string next)
        {
            var smith = Smith();
            var rack = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry(material)));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            var blade = Tempered(rack);
            Assert.NotNull(blade);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry(next)));
            string Preview() => CavesOfOoo.Rendering.InventoryDecisionDetails.Trade(Actor, smith, blade, true, markedCount: 1);
            Assert.That(Preview(), Does.Contain("Quenched with " + label).And.Not.Contain(WorkshopQuenchStock.Find(next).Name));

            int slot = rack.Specials.IndexOf(blade);
            string key = rack.SpecialKeys[slot];
            rack.SpecialKeys[slot] = null;
            Assert.That(Preview(), Does.Not.Contain("Quenched with"));
            rack.SpecialKeys[slot] = key;
            var melee = blade.GetPart<MeleeWeaponPart>();
            string effects = melee.OnHitEffectsRaw;
            melee.OnHitEffectsRaw = "";
            Assert.That(Preview(), Does.Not.Contain("Quenched with"));
            melee.OnHitEffectsRaw = effects;
            Assert.That(Preview(), Does.Contain("Quenched with " + label));
            Assert.True(TradeSystem.BuyFromTrader(Actor, smith, blade));
            Assert.That(CavesOfOoo.Rendering.InventoryDecisionDetails.Trade(Actor, smith, blade, false), Does.Not.Contain("Quenched with"));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, blade));
            Assert.That(Preview(), Does.Not.Contain("Quenched with"));
        }

        [Test]
        public void ShelvedQuenchGoesBeforeOreAndBothProduceOnlyTheirOwnEffect()
        {
            var smith = Smith();
            var stock = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("ChoirIron")));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.NotNull(Tempered(stock));
            Assert.AreEqual(1, Units(smith, "ChoirIron"));
            Assert.False(stock.Specials.Any(i => i.HasPart<EnhancementChoirIron>()));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.AreEqual(0, Units(smith, "ChoirIron"));
            Assert.IsNull(Tempered(stock));
            Assert.True(stock.Specials.Any(i => i.HasPart<EnhancementChoirIron>()));
        }

        [Test]
        public void ASecondOreStaysOnTheShelfUntilAnotherDay()
        {
            var smith = Smith();
            var stock = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("ChoirIron")));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("ChoirIron")));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            var first = stock.Specials.Single(i => i.HasPart<EnhancementChoirIron>());
            Assert.AreEqual(1, Units(smith, "ChoirIron"));
            Assert.False(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.AreNotEqual(first.ID, stock.Specials.Single(i => i.HasPart<EnhancementChoirIron>()).ID);
            Assert.AreEqual(0, Units(smith, "ChoirIron"));
        }

        [TestCase("PaleSalt")]
        [TestCase("ChoirIron")]
        public void TheSmithKeepsUnusableMineralStock(string blueprint)
        {
            var smith = Smith();
            var stock = Start(smith);
            var item = Carry(blueprint);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, item));
            if (blueprint == "ChoirIron") item.RemovePart(item.GetPart<MineralPreparationPart>());
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.AreEqual(1, Units(smith, blueprint));
            Assert.False(stock.Specials.Any(i => i.HasPart<EnhancementChoirIron>()));
        }

        [Test]
        public void BookedQuenchCargoDoesNotGetDisplacedByAnOreSale()
        {
            var smith = Commissioner();
            var stock = Start(smith);
            var order = smith.GetPart<MerchantPickupPart>();
            var cargo = Factory.CreateEntity("FireMoss");
            Assert.True(order.Worker.GetPart<InventoryPart>().AddObject(cargo));
            order.Phase = MerchantPickupPhase.Carrying;
            order.Cargo = cargo;
            order.Units = 1;
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("ChoirIron")));
            Assert.That(MerchantStockService.Describe(smith), Does.Contain("Quench delivery pending"));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.False(stock.Specials.Any(i => i.HasPart<EnhancementChoirIron>()));
            Assert.AreEqual(1, Units(smith, "ChoirIron"));
            Assert.AreSame(order.Worker, cargo.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(MerchantPickupPhase.Carrying, order.Phase);
        }

        [Test]
        public void QuenchStockArrivingDuringBladeCreationPreservesTheOreAndPreviousLot()
        {
            var smith = Smith();
            var stock = Start(smith);
            var previous = stock.Specials.ToArray();
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("ChoirIron")));
            var moss = Factory.CreateEntity("FireMoss");
            Factory.RegisterPartType<QuillholdFactoryProbe>();
            var parts = Factory.Blueprints["LongSword"].Parts;
            parts.Add(nameof(QuillholdFactoryProbe), new System.Collections.Generic.Dictionary<string,string>());
            try
            {
                QuillholdFactoryProbe.CreatedCallback = _ => smith.GetPart<InventoryPart>().AddObject(moss);
                Assert.False(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
                CollectionAssert.AreEqual(previous, stock.Specials);
                Assert.AreEqual(10, stock.LastSpecialTick);
                Assert.AreEqual(1, Units(smith, "ChoirIron"));
                Assert.AreEqual(1, Units(smith, "FireMoss"));
            }
            finally
            {
                parts.Remove(nameof(QuillholdFactoryProbe));
                QuillholdFactoryProbe.CreatedCallback = null;
            }
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.NotNull(Tempered(stock));
            Assert.AreEqual(1, Units(smith, "ChoirIron"));
        }

        [Test]
        public void SoldFrostLichenSustainsOneFrostQuenchedSpecialPerRotation()
        {
            var smith = Smith();
            var stock = Start(smith);
            for (int i = 0; i < 2; i++) Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            Assert.AreEqual(2, Units(smith, "FrostLichen"));
            for (int day = 1; day <= 2; day++)
            {
                Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks * day));
                var sword = Tempered(stock);
                Assert.NotNull(sword, "day " + day + " produced no quenched blade");
                Assert.AreEqual("LongSword", sword.BlueprintName);
                Assert.That(sword.GetDisplayName(), Does.Contain("frost-quenched"));
                Assert.That(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Frozen,"));
                Assert.AreEqual(1, sword.GetPart<WeaponTemperPart>().TemperCount);
                Assert.AreEqual(2 - day, Units(smith, "FrostLichen"));
            }
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 3 * WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock), "a later rotation after the supply ran out still quenched something");
        }

        [Test]
        public void TheForgeWorksFireFirstAndTheShelfSaysWhichIsNext()
        {
            var smith = Commissioner();
            var stock = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            Assert.That(MerchantStockService.Describe(smith), Does.Contain("fire-moss").IgnoreCase,
                "with both on the shelf the readout did not name the one she will use next");

            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.That(Tempered(stock).GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Burning,"));
            Assert.Zero(Units(smith, "FireMoss"));
            Assert.AreEqual(1, Units(smith, "FrostLichen"));

            Assert.That(MerchantStockService.Describe(smith), Does.Contain("frost lichen").IgnoreCase);
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.That(Tempered(stock).GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Frozen,"));
        }

        [Test]
        public void TheTwoQuenchesPutDifferentThingsOnTheBlade()
        {
            var burner = Smith();
            var chiller = Place("Weaponsmith", 13, 10);
            chiller.ID = "second-weapon-supply";
            chiller.GetPart<InventoryPart>().MaxWeight = 1000; TradeSystem.SetDrams(chiller, 10000);
            var hot = Start(burner); var cold = Start(chiller);
            Assert.True(TradeSystem.SellToTrader(Actor, burner, Carry("FireMoss")));
            Assert.True(TradeSystem.SellToTrader(Actor, chiller, Carry("FrostLichen")));
            Assert.True(MerchantStockService.Reconcile(burner, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.True(MerchantStockService.Reconcile(chiller, Zone, 10 + WorldClock.DayLengthTicks));
            string burning = Tempered(hot).GetPart<MeleeWeaponPart>().OnHitEffectsRaw;
            string frozen = Tempered(cold).GetPart<MeleeWeaponPart>().OnHitEffectsRaw;
            Assert.AreNotEqual(burning, frozen);
            Assert.That(burning, Does.Contain("Burning").And.Not.Contain("Frozen"));
            Assert.That(frozen, Does.Contain("Frozen").And.Not.Contain("Burning"));
        }

        [Test]
        public void TheFrostBladeSurvivesContinueAndStillCarriesItsCold()
        {
            var original = Smith();
            Start(original);
            Assert.True(TradeSystem.SellToTrader(Actor, original, Carry("FrostLichen")));
            var smith = Saved(original);
            Assert.True(Zone.RemoveEntity(original));
            Assert.True(Zone.AddEntity(smith, 11, 10));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            var sword = Tempered(smith.GetPart<MerchantStockPart>());
            Assert.NotNull(sword);
            Assert.Zero(Units(smith, "FrostLichen"));
            var loaded = Saved(smith);
            var carried = Tempered(loaded.GetPart<MerchantStockPart>());
            Assert.AreEqual(sword.ID, carried.ID);
            Assert.That(carried.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Frozen,"));
            Assert.True(TradeSystem.BuyFromTrader(Actor, smith, sword));
            Assert.Contains(sword, Pack.Objects);
            Assert.That(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Frozen,"));
        }

        // ══════════════════ what she says ══════════════════

        [Test]
        public void SheSaysWhatSheWantsHowManyAndWhatItWillDo()
        {
            var smith = Commissioner();
            Start(smith);
            string empty = MerchantStockService.Describe(smith);
            Assert.That(empty, Does.Contain("fire-moss").And.Contain("frost lichen"));
            Assert.That(empty, Does.Contain("3"), "she did not say how many she can use");

            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            string one = MerchantStockService.Describe(smith);
            Assert.That(one, Does.Contain("frost lichen"));
            Assert.That(one, Does.Contain("can freeze"), "the preview should describe the possible effect on a hit");
            Assert.That(one, Does.Contain("2 more"));

            for (int i = 0; i < 2; i++) Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            Assert.Zero(WorkshopQuenchStock.Room(smith));
            Assert.That(MerchantStockService.Describe(smith), Does.Contain("Pickup allowance full").And.Contain("sell at the counter"));
        }

        [Test]
        public void AnOrdinarySmithWithNoPorterTakesTheSameStockByHand()
        {
            // Fire-moss has always been a face-to-face sale at any weapon workshop. The
            // porter and its fare are Cinderhold's; the bench is every smith's.
            var smith = Smith();
            var stock = Start(smith);
            Assert.AreEqual(3, WorkshopQuenchStock.Room(smith));
            Assert.That(MerchantStockService.Describe(smith), Does.Contain("frost lichen").IgnoreCase.And.Not.Contain("Pickup"));
            Assert.AreEqual(2, stock.Specials.Count);
            Assert.AreEqual(1, Units(smith, "ShortSword"));
        }

        [Test]
        public void AShopThatIsNoWorkshopIsNotAskedForQuenchingStock()
        {
            var farmer = Place("Farmer");
            farmer.ID = "village-farmer";
            farmer.GetPart<InventoryPart>().MaxWeight = 1000; TradeSystem.SetDrams(farmer, 1000);
            Assert.True(MerchantStockService.Reconcile(farmer, Zone, 10));
            Assert.That(MerchantStockService.Describe(farmer), Does.Not.Contain("quench"));
            Assert.That(MerchantStockService.Describe(farmer), Does.Not.Contain("lichen"));
        }

        // ══════════════════ the finite commission ══════════════════

        [Test]
        public void TheCommissionCountsUnitsOfEitherMaterialOnTheOneShelf()
        {
            var smith = Commissioner();
            Start(smith);
            Assert.AreEqual(3, WorkshopQuenchStock.Room(smith));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            Assert.AreEqual(2, WorkshopQuenchStock.Room(smith));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            Assert.AreEqual(1, WorkshopQuenchStock.Room(smith));
            Assert.AreEqual(2, WorkshopQuenchStock.Held(smith));

            // A lot spends one unit, which makes room for one more: the order is finite
            // at any moment without ever becoming a dead end.
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.AreEqual(2, WorkshopQuenchStock.Room(smith));
        }

        [Test]
        public void AStackCountsItsUnitsNotItsStacks()
        {
            var smith = Commissioner();
            Start(smith);
            var lot = Carry("FrostLichen");
            lot.GetPart<StackerPart>().StackCount = 3;
            Assert.True(TradeSystem.SellToTrader(Actor, smith, lot));
            Assert.AreEqual(3, WorkshopQuenchStock.Held(smith));
            Assert.Zero(WorkshopQuenchStock.Room(smith));
        }

        [Test]
        public void AUnitFundsOneSpecialAndNoMore()
        {
            var smith = Smith();
            var stock = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.NotNull(Tempered(stock));
            Assert.Zero(Units(smith, "FrostLichen"));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock), "the same unit funded a second blade");
        }

        // ══════════════════ the row is the whole of it ══════════════════

        [Test]
        public void EverySupportedMaterialResolvesToTheEffectItsRowPromises()
        {
            Assert.That(WorkshopQuenchStock.Supported.Count, Is.GreaterThanOrEqualTo(2));
            foreach (var material in WorkshopQuenchStock.Supported)
            {
                var item = Factory.CreateEntity(material.Blueprint);
                Assert.NotNull(item, material.Blueprint + " is not an authored good");
                var reagent = item.GetPart<ReagentPart>();
                Assert.NotNull(reagent, material.Blueprint + " is not a reagent");
                var brew = WorkshopQuenchStock.Resolve(reagent);
                Assert.True(WorkshopQuenchStock.Quenches(brew, material),
                    material.Blueprint + " does not resolve to " + material.Effect);
                Assert.AreSame(material, WorkshopQuenchStock.MaterialOf(item));
            }
        }

        [Test]
        public void TheAcceptedFieldAndTheTableAreTheSameList()
        {
            CollectionAssert.AreEqual(WorkshopQuenchStock.Supported.Select(m => m.Blueprint).ToArray(),
                WorkshopQuenchStock.AcceptedRaw.Split(','));
            foreach (var material in WorkshopQuenchStock.Supported)
                Assert.That(WorkshopQuenchStock.AcceptedNames, Does.Contain(material.Name));
        }

        // ══════════════════ the third material ══════════════════

        [Test]
        public void SoldSparkRootSustainsOneStormQuenchedSpecialPerRotation()
        {
            var smith = Smith();
            var stock = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("SparkRoot")));
            Assert.AreEqual(1, Units(smith, "SparkRoot"));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            var sword = Tempered(stock);
            Assert.NotNull(sword, "the charged lot produced no quenched blade");
            Assert.AreEqual("LongSword", sword.BlueprintName);
            Assert.That(sword.GetDisplayName(), Does.Contain("storm-quenched"),
                "the bench already names this quench; the shelf did not use the name");
            Assert.That(sword.GetPart<MeleeWeaponPart>().OnHitEffectsRaw, Does.StartWith("Electrified,"));
            Assert.AreEqual(1, sword.GetPart<WeaponTemperPart>().TemperCount);
            Assert.Zero(Units(smith, "SparkRoot"));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 2 * WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock), "the same root funded a second blade");
        }

        [Test]
        public void TheThreeQuenchesPutThreeDifferentThingsOnTheBlade()
        {
            string Raw(string reagent, int x)
            {
                var shop = Place("Weaponsmith", x, 10);
                shop.ID = "supply-" + reagent;
                shop.GetPart<InventoryPart>().MaxWeight = 1000; TradeSystem.SetDrams(shop, 10000);
                var stock = Start(shop);
                Assert.True(TradeSystem.SellToTrader(Actor, shop, Carry(reagent)));
                Assert.True(MerchantStockService.Reconcile(shop, Zone, 10 + WorldClock.DayLengthTicks));
                return Tempered(stock).GetPart<MeleeWeaponPart>().OnHitEffectsRaw;
            }
            string burning = Raw("FireMoss", 11), frozen = Raw("FrostLichen", 13), charged = Raw("SparkRoot", 15);
            CollectionAssert.AllItemsAreUnique(new[] { burning, frozen, charged });
            Assert.That(charged, Does.Contain("Electrified").And.Not.Contain("Burning").And.Not.Contain("Frozen"));
        }

        [Test]
        public void TheForgeWorksFireThenChillThenCharge()
        {
            // One shelf, all three, one lot a day: the table's order is the forge's order,
            // and the readout names the one coming next before each lot is struck.
            var smith = Commissioner();
            var stock = Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("SparkRoot")));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FrostLichen")));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("FireMoss")));
            Assert.Zero(WorkshopQuenchStock.Room(smith), "three units did not fill a commission of three");

            string[] wanted = { "Burning,", "Frozen,", "Electrified," };
            string[] named = { "fire-moss", "frost lichen", "spark-root" };
            for (int lot = 0; lot < 3; lot++)
            {
                Assert.That(MerchantStockService.Describe(smith), Does.Contain(named[lot]).IgnoreCase,
                    "before lot " + (lot + 1) + " she did not name the material she works next");
                Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks + WorldClock.DayLengthTicks * lot));
                Assert.That(Tempered(stock).GetPart<MeleeWeaponPart>().OnHitEffectsRaw,
                    Does.StartWith(wanted[lot]), "lot " + (lot + 1) + " was worked out of order");
            }
            Assert.AreEqual(3, WorkshopQuenchStock.Room(smith), "three lots did not free the whole commission");
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + 4 * WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock), "a rotation after the shelf ran dry still quenched something");
        }

        [Test]
        public void TheChargedBladeIsWorthCarryingForADifferentReasonThanTheOtherTwo()
        {
            var smith = Commissioner();
            Start(smith);
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("SparkRoot")));
            string said = MerchantStockService.Describe(smith);
            Assert.That(said, Does.Contain("spark-root"));
            Assert.That(said, Does.Contain("stun").IgnoreCase,
                "she did not say what the charged quench will do to the next special");
            Assert.That(said, Does.Not.Contain("alight").And.Not.Contain("freezes"),
                "the charged lot promised another material's effect");
        }

        // ══════════════════ counter-checks ══════════════════

        [Test]
        public void AContaminatedLichenThatResolvesToFireIsNotAFrostQuench()
        {
            var smith = Smith();
            var stock = Start(smith);
            var lichen = Factory.CreateEntity("FrostLichen");
            lichen.GetPart<ReagentPart>().PropertiesRaw = "cold:2, heat:2";
            Assert.IsNull(WorkshopQuenchStock.MaterialOf(lichen),
                "a reagent that no longer brews what its row promises was still accepted");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(lichen));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock));
            Assert.AreSame(smith, lichen.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void AFreeUntradeableLichenCannotSupplyACommercialTemper()
        {
            var smith = Smith();
            var stock = Start(smith);
            var lichen = Factory.CreateEntity("FrostLichen");
            lichen.SetTag("NoTrade");
            Assert.True(smith.GetPart<InventoryPart>().AddObject(lichen));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock));
            Assert.AreSame(smith, lichen.GetPart<PhysicsPart>().InInventory);
        }

        [Test]
        public void AReagentThatBrewsTwoThingsAtOnceQuenchesNothing()
        {
            // Glacier salt is cold enough to freeze a blade, and a shop will happily buy
            // it. It is still no quench: cold:3 with binding:1 is also a mortar, so it
            // resolves to Frozen AND Stoneskin, and a quench has to promise exactly one
            // thing or the shelf's word and the blade's on-hit spec can disagree. This is
            // the reason a material is refused, not the fact that a list omits it --
            // spark-root used to stand here and is now a row of its own.
            var smith = Smith();
            var stock = Start(smith);
            var salt = Factory.CreateEntity("GlacierSalt");
            Assert.AreEqual(2, WorkshopQuenchStock.Resolve(salt.GetPart<ReagentPart>()).Effects.Count,
                "glacier salt stopped resolving to two effects; this counter-check needs a new example");
            Assert.IsNull(WorkshopQuenchStock.Find("GlacierSalt"));
            Assert.IsNull(WorkshopQuenchStock.MaterialOf(salt));
            Assert.True(TradeSystem.SellToTrader(Actor, smith, Carry("GlacierSalt")));
            Assert.True(MerchantStockService.Reconcile(smith, Zone, 10 + WorldClock.DayLengthTicks));
            Assert.IsNull(Tempered(stock));
            Assert.Zero(WorkshopQuenchStock.Held(smith));
        }
    }
}
