using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>A43: checked acquisition sources, single gold payment and exact merge rollback.</summary>
    public class GameAuditAcquisitionTests
    {
        private EntityFactory _factory;
        private Entity _actor, _trader;
        private Zone _zone;
        private InventoryPart Inv => _actor.GetPart<InventoryPart>();
        [OneTimeSetUp]
        public void Load()
        {
            _factory = new EntityFactory(); _factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp]
        public void SetUp()
        {
            FactionManager.Initialize(); PlayerReputation.Reset(); Diag.ResetAll(); Diag.SetChannel("event", true); Diag.SetChannel("trade", true);
            TraderPart.Factory = null; TraderPart.Rng = null;
            _actor = Item("Player"); Inv.MaxWeight = 150; _trader = Item("Merchant");
            TradeSystem.SetDrams(_actor, 10000); TradeSystem.SetDrams(_trader, 1000);
            _zone = new Zone("AcquisitionAudit"); _zone.AddEntity(_actor, 10, 10); MessageLog.Clear();
        }
        [TearDown]
        public void TearDown()
        { MessageLog.OnMessage = null; MessageLog.Clear(); Diag.ResetAll(); FactionManager.Reset(); PlayerReputation.Reset(); TraderPart.Factory = null; TraderPart.Rng = null; }
        private Entity Item(string bp, int count = 1)
        {
            var item = _factory.CreateEntity(bp); Assert.NotNull(item, bp);
            if (count != 1) { Assert.NotNull(item.GetPart<StackerPart>(), bp); item.GetPart<StackerPart>().StackCount = count; }
            return item;
        }
        private Entity Carry(string bp, int count = 1) { var item = Item(bp, count); Assert.IsTrue(Inv.AddObject(item)); return item; }
        private InventoryCommandResult Run(IInventoryCommand command, bool rollback = false) =>
            InventorySystem.ExecuteCommand(rollback ? new FailAfter(command) : command, _actor, _zone);

        [TestCase("GoldCoin", "adjacent")] [TestCase("GoldCoin", "detached")] [TestCase("GoldCoin", "foreign")]
        [TestCase("GoldCoin", "self")] [TestCase("GoldCoin", "other")]
        [TestCase("Starapple", "adjacent")] [TestCase("Starapple", "detached")] [TestCase("Starapple", "foreign")]
        [TestCase("Starapple", "self")] [TestCase("Starapple", "other")]
        public void PickupRequiresActualUnownedZoneSource(string bp, string source)
        {
            var item = Item(bp, 3); var foreign = new Zone("ForeignSource");
            if (source == "adjacent") _zone.AddEntity(item, 11, 10);
            if (source == "foreign") foreign.AddEntity(item, 11, 10);
            if (source == "self") Inv.AddObject(item);
            if (source == "other") _trader.GetPart<InventoryPart>().AddObject(item);
            bool allowed = source == "adjacent";
            Assert.AreEqual(allowed, InventorySystem.Pickup(_actor, item, _zone));
            Assert.AreEqual(10000 + (allowed && bp == "GoldCoin" ? 15 : 0), TradeSystem.GetDrams(_actor));
            if (!allowed)
            {
                Assert.AreEqual(3, item.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(source == "self", Inv.Objects.Contains(item));
                Assert.AreEqual(source == "other", _trader.GetPart<InventoryPart>().Objects.Contains(item));
                Assert.AreEqual(source == "foreign", foreign.GetEntityCell(item) != null);
            }
            else { Assert.IsNull(_zone.GetEntityCell(item)); Assert.AreEqual(bp != "GoldCoin", Inv.Contains(item)); }
        }
        [TestCase(-1)] [TestCase(0)] [TestCase(1)] [TestCase(3)]
        public void GoldRequiresPositiveQuantity(int count)
        {
            var item = Item("GoldCoin", count); _zone.AddEntity(item, 10, 10);
            Assert.AreEqual(count > 0, InventorySystem.Pickup(_actor, item, _zone));
            Assert.AreEqual(10000 + (count > 0 ? count * 5 : 0), TradeSystem.GetDrams(_actor));
            Assert.AreEqual(count <= 0, _zone.GetEntityCell(item) != null);
        }
        [TestCase(false)] [TestCase(true)]
        public void GoldStaleReferenceCannotPayAgainButDistinctCoinCan(bool distinct)
        {
            var first = Item("GoldCoin", 3); _zone.AddEntity(first, 10, 10);
            Assert.IsTrue(InventorySystem.Pickup(_actor, first, _zone));
            var second = distinct ? Item("GoldCoin", 3) : first;
            if (distinct) _zone.AddEntity(second, 10, 10);
            Assert.AreEqual(distinct, InventorySystem.Pickup(_actor, second, _zone));
            Assert.AreEqual(distinct ? 10030 : 10015, TradeSystem.GetDrams(_actor));
        }
        [TestCase(false)] [TestCase(true)]
        public void GoldOuterRollbackRestoresWalletAndExactGroundStack(bool rollback)
        {
            var item = Item("GoldCoin", 3); _zone.AddEntity(item, 11, 10);
            Assert.AreEqual(!rollback, Run(new PickupCommand(item), rollback).Success);
            Assert.AreEqual(rollback ? 10000 : 10015, TradeSystem.GetDrams(_actor));
            Assert.AreEqual(rollback ? (11, 10) : (-1, -1), _zone.GetEntityPosition(item));
            Assert.AreEqual(rollback ? 3 : 0, item.GetPart<StackerPart>().StackCount);
            Assert.IsFalse(Inv.Contains(item));
        }
        [TestCase(false)] [TestCase(true)]
        public void GoldPurseOverflowRefusesWhileExactLimitSucceeds(bool overflow)
        {
            int before = int.MaxValue - (overflow ? 14 : 15); TradeSystem.SetDrams(_actor, before);
            var item = Item("GoldCoin", 3); _zone.AddEntity(item, 10, 10);
            Assert.AreEqual(!overflow, InventorySystem.Pickup(_actor, item, _zone));
            Assert.AreEqual(overflow ? before : int.MaxValue, TradeSystem.GetDrams(_actor));
            Assert.AreEqual(overflow, _zone.GetEntityCell(item) != null);
        }
        [TestCase(false, 2, false)] [TestCase(false, 2, true)] [TestCase(false, 98, false)] [TestCase(false, 98, true)]
        [TestCase(true, 2, false)] [TestCase(true, 2, true)] [TestCase(true, 98, false)] [TestCase(true, 98, true)]
        public void AcquisitionMergeRollbackRestoresBothExactStacks(bool container, int existingCount, bool rollback)
        {
            var existing = Carry("Starapple", existingCount); var incoming = Item("Starapple", 3); var sack = Item("Sack");
            if (container) sack.GetPart<ContainerPart>().AddItem(incoming); else _zone.AddEntity(incoming, 11, 10);
            Assert.AreEqual(!rollback, Run(container ? new TakeFromContainerCommand(sack, incoming) : new PickupCommand(incoming), rollback).Success);
            Assert.AreSame(existing, Inv.Objects[0]);
            Assert.AreEqual(rollback ? existingCount : Math.Min(99, existingCount + 3), existing.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(rollback ? 3 : Math.Max(0, existingCount + 3 - 99), incoming.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(!rollback && existingCount == 98, Inv.Objects.Contains(incoming));
            Assert.AreEqual(container && rollback, sack.GetPart<ContainerPart>().Contents.Contains(incoming));
            Assert.AreEqual(!container && rollback, _zone.GetEntityCell(incoming) != null);
            if (rollback) Assert.AreSame(container ? sack : null, incoming.GetPart<PhysicsPart>().InInventory);
        }

        private static Type TakeOneType()
        {
            var type = typeof(PickupCommand).Assembly.GetType(typeof(PickupCommand).Namespace + ".TakeOneCommand");
            Assert.NotNull(type, "The ordinary acquisition commands need a checked one-unit transfer.");
            return type;
        }

        private static IInventoryCommand TakeOne(Entity item, Entity source)
            => (IInventoryCommand)Activator.CreateInstance(TakeOneType(), item, source);

        private bool OffersOne(Entity item, Entity source = null)
        {
            var method = TakeOneType().GetMethod("CanOffer", BindingFlags.Public | BindingFlags.Static);
            Assert.NotNull(method);
            return (bool)method.Invoke(null, new object[] { _actor, _zone, item, source });
        }

        private Entity PutAtAdjacentSource(Entity item, bool inCrate, int floorX = 11)
        {
            foreach (var cell in new[] { _zone.GetCell(10, 10), _zone.GetCell(11, 10) })
                cell.Explored = cell.IsVisible = true;
            var source = inCrate ? Item("Crate") : item;
            Assert.True(_zone.AddEntity(source, inCrate ? 11 : floorX, 10));
            if (inCrate) Assert.True(source.GetPart<ContainerPart>().AddItem(item));
            return inCrate ? source : null;
        }

        [TestCase("DriedMeat", false)]
        [TestCase("Starapple", true)]
        [TestCase("SalvagedTimber", false)]
        [TestCase("KnotflaxCord", true)]
        [TestCase("DriedPeatBrick", true)]
        public void OneUnitFitsWhereTheAuthoredFoodMaterialOrFuelStackDoesNot(string blueprint, bool inCrate)
        {
            var stack = Item(blueprint, 3);
            stack.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "For the trip" });
            var crate = PutAtAdjacentSource(stack, inCrate);
            int initialWeight = Inv.GetCarriedWeight(), unitWeight = HandlingService.GetWeight(stack);
            Assert.Greater(unitWeight, 0, blueprint);
            Inv.MaxWeight = initialWeight + unitWeight;
            IInventoryCommand whole = inCrate ? new TakeFromContainerCommand(crate, stack) : new PickupCommand(stack);
            Assert.False(Run(whole).Success);
            Assert.True(OffersOne(stack, crate));
            Assert.AreEqual(3, stack.GetPart<StackerPart>().StackCount, "preview changes no quantities");
            Assert.True(Run(TakeOne(stack, crate)).Success);

            var taken = Inv.Objects.Single(item => item.BlueprintName == blueprint);
            Assert.AreNotSame(stack, taken);
            Assert.AreNotEqual(stack.ID, taken.ID);
            Assert.AreEqual(1, taken.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, stack.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(initialWeight + unitWeight, Inv.GetCarriedWeight());
            Assert.AreSame(_actor, taken.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(crate, stack.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(inCrate ? (-1, -1) : (11, 10), _zone.GetEntityPosition(stack));
            if (inCrate) CollectionAssert.Contains(crate.GetPart<ContainerPart>().Contents, stack);
            var label = taken.GetPart<StorageLabelPart>();
            Assert.NotNull(label);
            Assert.AreNotSame(stack.GetPart<StorageLabelPart>(), label);
            Assert.AreEqual("For the trip", label.Text);
            Assert.AreEqual(2, label.ColorIndex);
            Assert.False(OffersOne(stack, crate), "no room remains even for one unit");
        }

        [TestCase(1)]
        [TestCase(3)]
        public void TakingOnePreservesDifferentPerUnitWeightFromALegacyPackStack(int carriedUnitWeight)
        {
            var resident = Carry("DriedMeat", 2);
            resident.GetPart<PhysicsPart>().Weight = carriedUnitWeight;
            resident.GetPart<HandlingPart>().Weight = carriedUnitWeight;
            var source = Item("DriedMeat", 3);
            PutAtAdjacentSource(source, inCrate: false);

            int startingWeight = Inv.GetCarriedWeight();
            int combinedWeight = startingWeight + InventoryPart.GetItemWeight(source);
            Assert.AreEqual(carriedUnitWeight, HandlingService.GetWeight(resident));
            Assert.AreEqual(2, HandlingService.GetWeight(source));
            Inv.MaxWeight = startingWeight + 2;
            Assert.True(OffersOne(source));

            var result = Run(TakeOne(source, null));
            Assert.True(result.Success, result.ErrorMessage);
            var taken = Inv.Objects.Single(item => item.BlueprintName == "DriedMeat" && item != resident);
            Assert.True(Inv.Contains(resident));
            Assert.AreEqual(2, resident.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(carriedUnitWeight, HandlingService.GetWeight(resident));
            Assert.AreEqual(1, taken.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, HandlingService.GetWeight(taken));
            Assert.AreSame(_actor, taken.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, source.GetPart<StackerPart>().StackCount);
            Assert.AreEqual((11, 10), _zone.GetEntityPosition(source));
            Assert.AreEqual(Inv.MaxWeight, Inv.GetCarriedWeight());
            Assert.AreEqual(combinedWeight, Inv.GetCarriedWeight() + InventoryPart.GetItemWeight(source));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryAuthoredOrdinaryPhysicalStackCanYieldOneUnitRegardlessOfValue(bool inCrate)
        {
            var tested = new List<string>();
            var exclusions = new Dictionary<string, int>();
            var failures = new List<string>();
            int highestValue = 0;
            int startingWeight = Inv.GetCarriedWeight();
            _actor.GetStat("Strength").BaseValue = 100;

            // The baked definitions include inherited stackers. Unnamed construction templates never become shelf rows.
            var blueprints = _factory.Blueprints.Values.Where(blueprint => blueprint.Parts.ContainsKey("Stacker")
                && blueprint.Parts.TryGetValue("Render", out var render)
                && render.TryGetValue("DisplayName", out var name) && !string.IsNullOrWhiteSpace(name))
                .OrderBy(blueprint => blueprint.Name, StringComparer.Ordinal);
            foreach (var blueprint in blueprints)
            {
                var source = _factory.CreateEntity(blueprint);
                var stack = source.GetPart<StackerPart>();
                string exclusion = AuthoredStackExclusion(source, inCrate);
                if (exclusion != null)
                {
                    exclusions.TryGetValue(exclusion, out int count);
                    exclusions[exclusion] = count + 1;
                    continue;
                }

                Assert.True(HandlingService.CanLift(_actor, source, out string liftFailure), blueprint.Name + ": " + liftFailure);
                stack.StackCount = 2;
                source.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 4, Text = "Keep" });
                string sourceID = source.ID;
                int weight = HandlingService.GetWeight(source);
                Inv.MaxWeight = startingWeight + weight;
                var crate = PutAtAdjacentSource(source, inCrate, floorX: 10);

                tested.Add(blueprint.Name);
                highestValue = Math.Max(highestValue, source.GetPart<CommercePart>()?.Value ?? 0);
                try
                {
                    if (!OffersOne(source, crate))
                    {
                        failures.Add(blueprint.Name + ": absent offer");
                        continue;
                    }

                    if (weight > 0)
                    {
                        string details = InventoryDecisionDetails.Loot(_actor, _zone, source, crate);
                        if (string.IsNullOrEmpty(details) || details.IndexOf("Take one", StringComparison.OrdinalIgnoreCase) < 0
                            || details.IndexOf("You can carry this item", StringComparison.OrdinalIgnoreCase) >= 0)
                            failures.Add(blueprint.Name + ": over-limit Info must show the available Take one action.");
                    }

                    var result = Run(TakeOne(source, crate));
                    if (!result.Success)
                    {
                        failures.Add(blueprint.Name + ": " + result.ErrorMessage);
                        continue;
                    }

                    var unit = Inv.Objects.Single(item => item.BlueprintName == blueprint.Name);
                    Assert.AreNotSame(source, unit, blueprint.Name);
                    Assert.AreNotEqual(sourceID, unit.ID, blueprint.Name);
                    Assert.AreEqual(sourceID, source.ID, blueprint.Name);
                    Assert.AreEqual((1, 1), (stack.StackCount, unit.GetPart<StackerPart>().StackCount), blueprint.Name);
                    Assert.AreEqual(startingWeight + weight, Inv.GetCarriedWeight(), blueprint.Name);
                    Assert.AreSame(_actor, unit.GetPart<PhysicsPart>().InInventory, blueprint.Name);
                    Assert.IsNull(unit.GetPart<PhysicsPart>().Equipped, blueprint.Name);
                    Assert.IsNull(_zone.GetEntityCell(unit), blueprint.Name);
                    Assert.AreSame(crate, source.GetPart<PhysicsPart>().InInventory, blueprint.Name);
                    if (inCrate) Assert.AreSame(source, crate.GetPart<ContainerPart>().Contents.Single(), blueprint.Name);
                    else Assert.AreEqual((10, 10), _zone.GetEntityPosition(source), blueprint.Name);
                    var unitLabel = unit.GetPart<StorageLabelPart>();
                    Assert.NotNull(unitLabel, blueprint.Name);
                    Assert.AreNotSame(source.GetPart<StorageLabelPart>(), unitLabel, blueprint.Name);
                    Assert.AreEqual(((int)StorageLabelMode.Text, 4, "Keep"),
                        (unitLabel.Mode, unitLabel.ColorIndex, unitLabel.Text), blueprint.Name);
                    Assert.AreEqual(source.HasTag("NoTrade"), unit.HasTag("NoTrade"), blueprint.Name);
                    Assert.AreEqual(source.GetPart<CommercePart>()?.Value, unit.GetPart<CommercePart>()?.Value, blueprint.Name);
                    Assert.True(Inv.RemoveObject(unit), blueprint.Name);
                }
                finally
                {
                    if (inCrate) crate.GetPart<ContainerPart>().RemoveItem(source);
                    _zone.RemoveEntity(crate ?? source);
                }
            }

            TestContext.WriteLine($"{tested.Count} ordinary stack blueprints from {(inCrate ? "a crate" : "the floor")}; " +
                string.Join(", ", exclusions.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key}: {entry.Value}")));
            Assert.That(tested.Count, Is.GreaterThanOrEqualTo(250));
            Assert.That(highestValue, Is.GreaterThanOrEqualTo(100), "expensive stock must exercise the common transfer");
            CollectionAssert.IsSubsetOf(new[] { "VentScale", "RimeFlake", "BrineCrust", "AcidCrust" }, tested);
            Assert.That(failures, Is.Empty, string.Join("\n", failures));
        }

        private static string AuthoredStackExclusion(Entity source, bool inCrate)
        {
            var physics = source.GetPart<PhysicsPart>();
            if (physics == null || !physics.Takeable || physics.Solid || !HandlingService.IsCarryable(source)
                || !inCrate && source.GetPart<RenderPart>()?.Visible != true)
                return "not loose and apparent";
            if (source.BlueprintName == "GoldCoin" || source.HasTag("Currency")) return "currency";
            if (source.HasTag("QuestItem") || source.HasTag("Quest") || source.HasTag("Unique") || source.HasTag("Essential")
                || source.HasTag("Owned") || source.HasTag("NoTake") || source.HasTag("Rentable") || source.HasTag("Creature")
                || source.HasTag("RegionalSituationCargo") || source.Properties.ContainsKey("QuestID")
                || source.Properties.ContainsKey("OwnerID") || source.Properties.ContainsKey("Owner")
                || source.HasPart<RegionalCargoPart>() || source.HasPart<StillleafRegisterPart>() || source.HasPart<QuestStarter>()
                || source.HasPart<CompleteObjectiveOnTaken>() || source.HasPart<ReserveYieldPart>())
                return "reserved identity or quest trigger";
            if (source.HasPart<ContainerPart>() || source.HasPart<InventoryPart>() || source.HasPart<SpatialFootprintPart>()
                || source.HasPart<PackableFixturePart>() || source.HasPart<GrimoireChargePart>() || source.HasPart<KeyPart>()
                || source.HasPart<LiquidVesselPart>() || source.HasPart<WaterskinPart>() || source.HasPart<FlintStrikerPart>()
                || source.GetPart<LightSourcePart>()?.Enabled == true || source.GetPart<StatusEffectsPart>()?.EffectCount > 0)
                return "individual contents, charges or active effect";
            var stack = source.GetPart<StackerPart>();
            return stack == null || stack.MaxStack < 2 || !stack.CanSplit() ? "not physically divisible" : null;
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void OneClayMeasureMergesWithProvenanceAndRollsBackBothExactStocks(bool inCrate, bool rollback)
        {
            var existing = Carry("FireClay");
            var source = Item("FireClay");
            string worldKey = Guid.NewGuid().ToString("N");
            Assert.True(ConnectedSpreadProgress.BindClay(source, worldKey, 0));
            var origin = source.GetPart<ConnectedClayOriginPart>();
            source.GetPart<StackerPart>().StackCount = 3;
            var crate = PutAtAdjacentSource(source, inCrate);
            Inv.MaxWeight = Inv.GetCarriedWeight() + HandlingService.GetWeight(source);

            Assert.True(OffersOne(source, crate));
            Assert.AreEqual(!rollback, Run(TakeOne(source, crate), rollback).Success);
            Assert.AreSame(existing, Inv.Objects.Single(item => item.BlueprintName == "FireClay"));
            Assert.AreEqual(rollback ? 1 : 2, existing.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(rollback ? 3 : 2, source.GetPart<StackerPart>().StackCount);
            Assert.AreSame(origin, source.GetPart<ConnectedClayOriginPart>());
            Assert.AreEqual(rollback ? 1 : 0, origin.Units);
            Assert.AreEqual(source.ID, origin.OwnerID);
            Assert.AreSame(crate, source.GetPart<PhysicsPart>().InInventory);
            if (rollback) Assert.IsNull(existing.GetPart<ConnectedClayOriginPart>());
            else
            {
                var transferred = existing.GetPart<ConnectedClayOriginPart>();
                Assert.NotNull(transferred);
                Assert.AreEqual((worldKey, existing.ID, 1), (transferred.WorldKey, transferred.OwnerID, transferred.Units));
            }
        }

        [TestCase("moved ground")]
        [TestCase("locked crate")]
        [TestCase("moved to other crate")]
        public void QuotedOneUnitCannotBeTakenAfterItsSourceChanges(string change)
        {
            var stack = Item("DriedMeat", 3);
            var crate = PutAtAdjacentSource(stack, inCrate: change != "moved ground");
            Inv.MaxWeight = Inv.GetCarriedWeight() + 2;
            Assert.True(OffersOne(stack, crate));
            var command = TakeOne(stack, crate);

            if (change == "moved ground") Assert.True(_zone.MoveEntity(stack, 15, 10));
            else if (change == "locked crate") crate.GetPart<ContainerPart>().Locked = true;
            else
            {
                var replacement = Item("Crate");
                Assert.True(_zone.AddEntity(replacement, 10, 11));
                Assert.True(crate.GetPart<ContainerPart>().RemoveItem(stack));
                Assert.True(replacement.GetPart<ContainerPart>().AddItem(stack));
            }

            Assert.False(OffersOne(stack, crate));
            Assert.False(Run(command).Success);
            Assert.AreEqual(3, stack.GetPart<StackerPart>().StackCount);
            Assert.False(Inv.Objects.Any(item => item.BlueprintName == stack.BlueprintName));
        }

        [TestCase("single")]
        [TestCase("hidden")]
        [TestCase("not takeable")]
        [TestCase("no room for one")]
        public void OneUnitIsNotAdvertisedOrTakenWhenTheSourceOrLoadDisallowsIt(string reason)
        {
            var stack = Item("DriedMeat", reason == "single" ? 1 : 3);
            PutAtAdjacentSource(stack, inCrate: false);
            Inv.MaxWeight = Inv.GetCarriedWeight() + (reason == "no room for one" ? 1 : 2);
            if (reason == "hidden") _zone.GetCell(11, 10).IsVisible = false;
            if (reason == "not takeable") stack.GetPart<PhysicsPart>().Takeable = false;

            Assert.False(OffersOne(stack));
            Assert.False(Run(TakeOne(stack, null)).Success);
            Assert.AreEqual(reason == "single" ? 1 : 3, stack.GetPart<StackerPart>().StackCount);
            Assert.AreEqual((11, 10), _zone.GetEntityPosition(stack));
            Assert.False(Inv.Objects.Any(item => item.BlueprintName == stack.BlueprintName));
        }

        [Test]
        public void InfoNeverSuggestsSplittingACarriedStackOrALoadedVessel()
        {
            var owned = Carry("DriedMeat", 2);
            var vessel = Item("FieldSatchel");
            var contents = Item("DriedMeat", 2);
            Assert.True(vessel.GetPart<ContainerPart>().AddItem(contents));
            PutAtAdjacentSource(vessel, inCrate: false, floorX: 10);
            int initialWeight = Inv.GetCarriedWeight();
            Inv.MaxWeight = initialWeight + 1;

            string carried = InventoryDecisionDetails.Handling(_actor, owned);
            string loaded = InventoryDecisionDetails.Loot(_actor, _zone, vessel, null);
            Assert.That(carried, Does.Contain("2 units").And.Not.Contain("Take one"));
            Assert.That(loaded, Does.Contain("loaded vessel").And.Contain("exceeds your carry limit").And.Not.Contain("Take one"));
            Assert.False(OffersOne(owned));
            Assert.False(OffersOne(vessel));
            Assert.AreEqual(initialWeight, Inv.GetCarriedWeight());
            Assert.AreEqual(2, owned.GetPart<StackerPart>().StackCount);
            Assert.AreSame(contents, vessel.GetPart<ContainerPart>().Contents.Single());
        }

        [TestCase(false, false)] [TestCase(false, true)] [TestCase(true, false)] [TestCase(true, true)]
        public void RefusedAcquisitionDoesNotRemergeSourceSiblings(bool buy, bool full)
        {
            Carry("Starapple", full ? 52 : 51); var first = Item("Starapple", 99); var second = Item("Starapple"); var sack = Item("Sack");
            var stock = _trader.GetPart<InventoryPart>(); var contents = sack.GetPart<ContainerPart>();
            if (buy) { stock.AddObject(first); stock.AddObject(second); } else { contents.AddItem(first); contents.AddItem(second); }
            int price = TradeSystem.GetBuyPrice(first, TradeSystem.GetTradePerformance(_actor), _trader);
            Assert.AreEqual(!full, buy ? TradeSystem.BuyFromTrader(_actor, _trader, first) : Run(new TakeFromContainerCommand(sack, first)).Success);
            var source = buy ? stock.Objects : contents.Contents;
            if (full)
            {
                Assert.AreSame(first, source[0]); Assert.AreSame(second, source[1]);
                Assert.AreEqual(99, first.GetPart<StackerPart>().StackCount); Assert.AreEqual(1, second.GetPart<StackerPart>().StackCount);
                Assert.AreSame(buy ? _trader : sack, first.GetPart<PhysicsPart>().InInventory);
            }
            else { Assert.AreEqual(1, source.Count); Assert.AreSame(second, source[0]); Assert.AreEqual(150, Inv.GetCarriedWeight()); }
            Assert.AreEqual(buy && !full ? 10000 - price : 10000, TradeSystem.GetDrams(_actor));
        }
        [TestCase(false)] [TestCase(true)]
        public void BuyScreenReportsCapacityAndRetriesOnSameScreen(bool full)
        {
            var ballast = Carry("Torch", full ? 50 : 48); var item = Item("Dagger"); _trader.GetPart<InventoryPart>().AddObject(item);
            var go = new UnityEngine.GameObject("AcquisitionTradeUI");
            try
            {
            var ui = go.AddComponent<TradeUI>(); ui.PlayerEntity = _actor; ui.Open(_trader);
            void Confirm()
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(TradeUI).GetMethod("ShowConfirmation", flags).Invoke(ui, null);
                typeof(TradeUI).GetMethod("ConfirmTrade", flags).Invoke(ui, null);
            }
            var status = typeof(TradeUI).GetField("_statusMessage", BindingFlags.Instance | BindingFlags.NonPublic);
            Confirm();
            Assert.AreEqual(full ? "You cannot carry that much weight." : null, status.GetValue(ui));
            Assert.AreEqual(!full, Inv.Objects.Contains(item));
            if (full) { Inv.RemoveObject(ballast); Confirm(); Assert.IsNull(status.GetValue(ui)); Assert.IsTrue(Inv.Objects.Contains(item)); }
            ui.Close();
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
        private sealed class FailAfter : IInventoryCommand
        {
            private readonly IInventoryCommand _inner; internal FailAfter(IInventoryCommand inner) { _inner = inner; }
            public string Name => "AcquisitionOuterFailure";
            public InventoryValidationResult Validate(InventoryContext context) => _inner.Validate(context);
            public InventoryCommandResult Execute(InventoryContext context, InventoryTransaction transaction)
            { var result = _inner.Execute(context, transaction); return result.Success ? InventoryCommandResult.Fail(InventoryCommandErrorCode.ExecutionFailed, "Injected outer failure.") : result; }
        }
    }
}
