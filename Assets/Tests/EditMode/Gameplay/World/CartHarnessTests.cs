using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Rendering;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CartHarnessTests : FiftyWorldFixture
    {
        const string Site = "Overworld.10.11.0";
        const string CartBlueprint = "OverturnedCart";
        const string Offcut = "CuredLeatherOffcut";
        const string CutLabel = "Cut one leather offcut";
        const int WorldSeed = 65, CartX = 62, CartY = 2, ApproachX = 61;

        OverworldZoneManager EnterCartSite()
        {
            var manager = OverworldZoneManager.CreateDetached(Factory, WorldSeed, true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone = manager.GetZone(Site);
            Assert.NotNull(Zone);
            manager.SetActiveZone(Zone);
            SettlementRuntime.ActiveZone = Zone;
            Assert.True(Zone.AddEntity(Actor, ApproachX, CartY));
            Zone.ForEachCell((cell, _, _) => { cell.Explored = true; cell.IsVisible = true; });
            return manager;
        }

        Entity Cart => Zone.GetCell(CartX, CartY).Objects.Single(owner => owner.BlueprintName == CartBlueprint);

        InventoryAction[] CutRows(int x = CartX, int y = CartY) => CellMenu(x, y)
            .Where(row => !row.IsDisabled && row.Display?.StartsWith(CutLabel, StringComparison.OrdinalIgnoreCase) == true)
            .ToArray();

        int PackedOffcuts => CountPacked(Actor, Offcut);

        static int CountPacked(Entity actor, string blueprint) => actor.GetPart<InventoryPart>().Objects
            .Where(item => item.BlueprintName == blueprint).Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);

        CartHarnessPart ReloadHarness(OverworldZoneManager manager, Entity cart, out Entity loadedPlayer)
        {
            var save = HotbarSaveFixture.RoundTrip(GameSessionState.Capture("cart-harness", "test", manager, Clock, Actor));
            loadedPlayer = save.Player;
            var restored = save.ZoneManager.GetZone(Site).GetCell(CartX, CartY).Objects.Single(owner => owner.ID == cart.ID);
            return restored.GetPart<CartHarnessPart>();
        }

        [Test]
        public void FreshGenerationInstallsOneHarnessOnThePhysicalFallenCart()
        {
            var manager = EnterCartSite();
            var cart = Cart;
            var harness = cart.GetPart<CartHarnessPart>();
            Assert.NotNull(harness);
            Assert.False(harness.Cut);
            Assert.False(harness.Charred);
            Assert.That(cart.Parts.OfType<CartHarnessPart>().Count(), Is.EqualTo(1));
            Assert.That(Zone.GetReadOnlyEntities().Where(owner => owner.HasPart<CartHarnessPart>()), Is.EqualTo(new[] { cart }));
            Assert.That(WorldInteractionSystem.ResolveTarget(Zone.GetCell(CartX, CartY), Actor), Is.SameAs(cart));

            Assert.That(manager.GetZone(Site), Is.SameAs(Zone));
            Assert.That(Cart.GetPart<CartHarnessPart>(), Is.SameAs(harness));
            Assert.False(Factory.CreateEntity(CartBlueprint).HasPart<CartHarnessPart>());
        }

        [Test]
        public void VisibleLooseHarnessTintsTheSameNativeCartArtUntilCut()
        {
            EnterCartSite();
            using var catalog = new FlatPixelGreyboxCatalog();
            Assert.True(catalog.TryResolvePresentation(Zone, CartX, CartY, out var loose));
            Assert.True(loose.NativeForeground);
            Assert.True(loose.PreserveRenderColorCue);
            Assert.True(loose.PreserveAuthoredNativeColor);

            Cart.GetPart<CartHarnessPart>().Cut = true;
            Assert.True(catalog.TryResolvePresentation(Zone, CartX, CartY, out var cut));
            Assert.True(cut.NativeForeground);
            Assert.False(cut.PreserveAuthoredNativeColor);
            Assert.That(cut.ForegroundTile, Is.SameAs(loose.ForegroundTile));
            Assert.That(cut.ForegroundColor, Is.Not.EqualTo(loose.ForegroundColor));
        }

        [Test]
        public void OlderSavedCartDoesNotGainHarnessStockOnLoad()
        {
            var manager = EnterCartSite();
            var cart = Cart;
            Assert.True(cart.RemovePart(cart.GetPart<CartHarnessPart>()));

            Assert.Null(ReloadHarness(manager, cart, out _));
        }

        [Test]
        public void OnlySoundFlexibleCuttingToolsOfferTheRow()
        {
            EnterCartSite();
            Assert.That(CutRows(), Is.Empty);
            Carry("Hatchet");
            Assert.That(CutRows(), Is.Empty, "A wood-stock tool cannot cut the leather.");
            var dagger = Carry("Dagger");
            Assert.True(dagger.ApplyEffect(new BrokenEffect()));
            Assert.That(CutRows(), Is.Empty);
            Assert.True(dagger.RemoveEffect<BrokenEffect>());
            Assert.That(CutRows(), Has.Length.EqualTo(1));
            Assert.That(CutRows(ApproachX, CartY), Is.Empty);
        }

        [Test]
        public void AnEquippedCutterCanSalvageTheHarnessInRegionalRain()
        {
            var manager = EnterCartSite();
            var dagger = Carry("Dagger");
            Assert.True(InventorySystem.Equip(Actor, dagger));
            int rainWindow = RegionalWeather.NextRainWindow(WorldSeed, manager.WorldMap.GetBiome(10, 11), 0);
            Assert.That(rainWindow, Is.GreaterThanOrEqualTo(0));
            Clock.AdvanceClock(rainWindow * RegionalWeather.WindowTicks);
            Assert.True(RegionalWeather.Current(Zone, Clock.TickCount, RegionalWeather.PolicyVersion).Raining);

            Assert.True(ChooseRow(CutRows().Single(), CartX, CartY));
            Assert.True(InventorySystem.IsEquipped(Actor, dagger));
            Assert.That(PackedOffcuts, Is.EqualTo(1));
        }

        [Test]
        public void FullPackLeavesTheHarnessAndSuccessfulCutPaysOneUnitAcrossSave()
        {
            var manager = EnterCartSite();
            var cart = Cart;
            var harness = cart.GetPart<CartHarnessPart>();
            var dagger = Carry("Dagger");
            var quoted = CutRows().Single();
            Assert.That(quoted.Time, Is.EqualTo(ActionTime.OneAction));
            int capacity = Pack.MaxWeight;
            Pack.MaxWeight = Pack.GetCarriedWeight();

            Assert.False(ChooseRow(quoted, CartX, CartY));
            Assert.False(harness.Cut);
            Assert.That(Count(Offcut), Is.Zero);

            Pack.MaxWeight = capacity;
            var row = CutRows().Single();
            Assert.True(ChooseRow(row, CartX, CartY));
            Assert.True(harness.Cut);
            Assert.False(harness.Charred);
            Assert.That(PackedOffcuts, Is.EqualTo(1));
            Assert.That(Count(Offcut), Is.EqualTo(1));
            Assert.That(dagger.GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(CutRows(), Is.Empty);
            Assert.False(ChooseRow(row, CartX, CartY));
            Assert.That(PackedOffcuts, Is.EqualTo(1));

            var restored = ReloadHarness(manager, cart, out var loadedPlayer);
            Assert.True(restored.Cut);
            Assert.False(restored.Charred);
            Assert.That(CountPacked(loadedPlayer, Offcut), Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AQuotedCutFailsAfterVisibilityOrReachIsLost(bool hideCart)
        {
            EnterCartSite();
            Carry("Dagger");
            var quoted = CutRows().Single();

            if (hideCart) Zone.GetCell(CartX, CartY).IsVisible = false;
            else Assert.True(Zone.MoveEntity(Actor, ApproachX - 1, CartY));

            Assert.False(ChooseRow(quoted, CartX, CartY));
            Assert.That(CutRows(), Is.Empty);
            Assert.That(Count(Offcut), Is.Zero);
            Assert.False(Cart.GetPart<CartHarnessPart>().Cut);
        }

        [Test]
        public void UnattachedFireEventDoesNotCharTheHarness()
        {
            EnterCartSite();
            var cart = Cart;
            Carry("Dagger");
            var signal = GameEvent.New("EffectApplied");
            signal.SetParameter("Target", (object)cart);
            signal.SetParameter("Effect", (object)new BurningEffect());
            signal.SetParameter("EffectType", nameof(BurningEffect));
            cart.FireEventAndRelease(signal);

            Assert.False(cart.HasEffect<BurningEffect>());
            Assert.False(cart.GetPart<CartHarnessPart>().Charred);
            Assert.That(CutRows(), Has.Length.EqualTo(1));
        }

        [Test]
        public void RealFireCharsTheHarnessAcrossDousingAndSaveWhileCookingStillWorks()
        {
            var manager = EnterCartSite();
            var cart = Cart;
            var harness = cart.GetPart<CartHarnessPart>();
            Carry("Dagger");
            var raw = Carry("LakePerch");
            var skin = Skin(1);
            var quoted = CutRows().Single();

            var burn = new BurningEffect(1f, Actor);
            Assert.True(cart.ApplyEffect(burn, Actor, Zone));
            Assert.That(cart.GetEffect<BurningEffect>(), Is.SameAs(burn));
            Assert.True(harness.Charred);
            Assert.That(CutRows(), Is.Empty);

            var cook = CellMenu(CartX, CartY).Single(row => row.Command?.StartsWith("CookAt|", StringComparison.Ordinal) == true);
            Assert.That(cook.Via, Is.SameAs(raw));
            Assert.True(ChooseRow(cook, CartX, CartY));
            Assert.That(CountPacked(Actor, "RoastedLakePerch"), Is.EqualTo(1));
            Assert.That(cart.GetEffect<BurningEffect>(), Is.SameAs(burn));

            var douse = CellMenu(CartX, CartY).Single(row => row.Command == "DouseWorld|" + Id(cart));
            Assert.That(douse.Via, Is.SameAs(skin));
            Assert.True(ChooseRow(douse, CartX, CartY));
            Assert.That(Units(skin), Is.Zero);
            Assert.False(cart.HasEffect<BurningEffect>());
            Assert.True(harness.Charred);
            Assert.False(harness.Cut);
            Assert.False(ChooseRow(quoted, CartX, CartY));
            Assert.That(CutRows(), Is.Empty);
            Assert.That(Count(Offcut), Is.Zero);

            var restored = ReloadHarness(manager, cart, out _);
            Assert.True(restored.Charred);
            Assert.False(restored.Cut);
        }

        [Test]
        public void LateFireRetractsOnlyTheAttemptedUnitAndLeavesTheHarnessCharred()
        {
            EnterCartSite();
            var cart = Cart;
            var harness = cart.GetPart<CartHarnessPart>();
            Carry("Dagger");
            var existing = Carry(Offcut);
            existing.GetPart<StackerPart>().StackCount = 2;
            var quoted = CutRows().Single();
            var burn = new BurningEffect(1f, Actor);
            int stagedUnits = 0;
            bool applied = false;
            Actor.AddPart(new LateCutObserver
            {
                Command = quoted.Command,
                Observe = () =>
                {
                    stagedUnits = PackedOffcuts;
                    applied = cart.ApplyEffect(burn, Actor, Zone);
                }
            });

            Assert.False(ChooseRow(quoted, CartX, CartY));
            Assert.That(stagedUnits, Is.EqualTo(3));
            Assert.True(applied);
            Assert.That(cart.GetEffect<BurningEffect>(), Is.SameAs(burn));
            Assert.True(harness.Charred);
            Assert.False(harness.Cut);
            Assert.That(existing.GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            Assert.That(PackedOffcuts, Is.EqualTo(2));
            Assert.That(Count(Offcut), Is.EqualTo(2));
            Assert.That(CutRows(), Is.Empty);
        }

        // Reproduce the boot-time stock tables during this actual waysite generation.
        // Restore the harness's existing registry without touching another fixture's data.
        OverworldZoneManager EnterStockedCartSite()
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var initialized = typeof(LootTableRegistry).GetField("_initialized", flags);
            var tables = (Dictionary<string, LootTableData>)typeof(LootTableRegistry).GetField("_byName", flags).GetValue(null);
            var previous = tables.ToArray();
            bool wasInitialized = LootTableRegistry.IsInitialized;
            try
            {
                var path = Path.Combine(UnityEngine.Application.dataPath, "Resources/Content/Data/Loot/LootTables.json");
                LootTableRegistry.Initialize(File.ReadAllText(path));
                return EnterCartSite();
            }
            finally
            {
                tables.Clear();
                foreach (var pair in previous) tables.Add(pair.Key, pair.Value);
                initialized.SetValue(null, wasInitialized);
            }
        }

        CartHarnessPart Wheel => Cart.GetPart<CartHarnessPart>();

        InventoryAction[] WheelRows() => CellMenu(CartX, CartY).Where(row => !row.IsDisabled &&
            row.Command?.StartsWith(CartHarnessPart.WheelPrefix, StringComparison.Ordinal) == true).ToArray();

        void CutStrap()
        {
            Carry("Dagger");
            Assert.True(ChooseRow(CutRows().Single(), CartX, CartY));
        }

        bool Take(Entity box, Entity item, Entity who) =>
            InventorySystem.ExecuteCommand(new TakeFromContainerCommand(box, item), who, Zone).Success;

        void AssertWheelCue(string wording)
        {
            var cart = Cart;
            var cell = Zone.GetEntityCell(cart);
            string quick = cart.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, cell, Actor);
            string full = ExamineDocumentBuilder.BuildWorld(cart, Zone, cell, Actor).ToPlainText();
            Assert.That(quick, Does.Contain(wording));
            Assert.That(full, Does.Contain(wording));
            Assert.That(full, Does.Not.Contain("healing tonic").IgnoreCase);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WheelPaysOneActionAfterCutOrDouseAndLeavesTheExistingLootForOrdinaryTake(bool burnFirst)
        {
            var manager = EnterStockedCartSite();
            var box = Wheel.Strongbox;
            Assert.NotNull(box, "The box must be made by the original cart placement.");
            Assert.That(Zone.GetEntityPosition(box), Is.EqualTo((CartX, CartY + 1)));
            Assert.AreSame(Cart, box.GetPart<CartWheelClaspPart>().Cart);
            var contents = box.GetPart<ContainerPart>().Contents.ToArray();
            Assert.IsNotEmpty(contents, "The freshly generated box must already have stock.");
            var stock = contents.Select(item => (item.ID, units: item.GetPart<StackerPart>()?.StackCount ?? 1)).ToArray();
            AssertWheelCue("holds a wheel above the strongbox");
            Assert.That(WheelRows(), Is.Empty);
            if (burnFirst)
            {
                var skin = Skin(1);
                Assert.True(Cart.ApplyEffect(new BurningEffect(1f, Actor), Actor, Zone));
                Assert.That(WheelRows(), Is.Empty);
                AssertWheelCue("before it burns away");
                var douse = CellMenu(CartX, CartY).Single(row => row.Command == "DouseWorld|" + Id(Cart));
                Assert.True(ChooseRow(douse, CartX, CartY));
                Assert.That(Units(skin), Is.Zero);
            }
            else CutStrap();

            AssertWheelCue("Push it off to break the clasp");
            var push = WheelRows().Single();
            Assert.That(push.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.False(Take(box, contents[0], Actor));
            Assert.True(ChooseRow(push, CartX, CartY));
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(contents));
            Assert.False(box.GetPart<LockPart>().IsLocked);
            Assert.True(Wheel.WheelReleased);
            AssertWheelCue("has dropped");
            Assert.That(Cart.GetPart<ExaminablePart>().Description, Does.Not.Contain("one wheel in the air"));
            Assert.That(box.GetPart<CartWheelClaspPart>().DescribeState(new DescribeContext { Zone = Zone }), Does.Contain("dent"));
            Assert.That(WheelRows(), Is.Empty);
            Assert.False(ChooseRow(push, CartX, CartY));
            Assert.That(PackedOffcuts, Is.EqualTo(burnFirst ? 0 : 1));

            var restored = ReloadHarness(manager, Cart, out var traveler);
            Assert.AreEqual(burnFirst, restored.Charred);
            Assert.AreEqual(!burnFirst, restored.Cut);
            Assert.True(restored.WheelReleased);
            Assert.AreEqual(box.ID, restored.Strongbox.ID);
            Assert.AreNotSame(box, restored.Strongbox);
            Assert.AreSame(restored.ParentEntity, restored.Strongbox.GetPart<CartWheelClaspPart>().Cart);
            Assert.False(restored.Strongbox.GetPart<ContainerPart>().IsLocked);
            var savedContents = restored.Strongbox.GetPart<ContainerPart>().Contents
                .Select(item => (item.ID, units: item.GetPart<StackerPart>()?.StackCount ?? 1)).ToArray();
            Assert.That(savedContents, Is.EqualTo(stock));
            Assert.That(CountPacked(traveler, Offcut), Is.EqualTo(burnFirst ? 0 : 1));
            Assert.True(Take(box, contents[0], Actor));
            Assert.False(box.GetPart<ContainerPart>().Contents.Contains(contents[0]));
        }

        [TestCase("moved original")]
        [TestCase("substitute with original ID")]
        [TestCase("duplicate box ID")]
        [TestCase("duplicate cart ID")]
        [TestCase("changed stable ID")]
        [TestCase("out of reach")]
        [TestCase("concealed box")]
        [TestCase("destroyed cart")]
        [TestCase("still hot")]
        [TestCase("inactive site")]
        public void WheelRejectsStaleAndFalseTargetsWithoutOpeningAnyBox(string change)
        {
            var manager = EnterCartSite();
            CutStrap();
            var wheel = Wheel;
            var cart = Cart;
            var box = wheel.Strongbox;
            var push = WheelRows().Single();
            Entity other = null;
            switch (change)
            {
                case "moved original": Assert.True(Zone.MoveEntity(box, CartX + 1, CartY + 1)); break;
                case "substitute with original ID":
                    Assert.True(Zone.RemoveEntity(box));
                    other = Place("StrongBox", CartX, CartY + 1);
                    other.ID = box.ID;
                    break;
                case "duplicate box ID": other = Place("StrongBox", CartX + 2, CartY + 2); other.ID = box.ID; break;
                case "duplicate cart ID": other = Place(CartBlueprint, CartX + 2, CartY + 2); other.ID = cart.ID; break;
                case "changed stable ID": box.ID += "-changed"; break;
                case "out of reach": Assert.True(Zone.MoveEntity(Actor, ApproachX - 1, CartY)); break;
                case "concealed box": Zone.GetEntityCell(box).IsVisible = false; break;
                case "destroyed cart": cart.GetPart<DestructiblePart>().HP = 0; break;
                case "still hot": cart.GetPart<ThermalPart>().Temperature += 20; break;
                case "inactive site": manager.SetActiveZone(manager.GetZone("Overworld.10.10.0")); break;
            }
            Assert.False(ChooseRow(push, CartX, CartY));
            Assert.That(WheelRows(), Is.Empty);
            Assert.False(wheel.WheelReleased);
            Assert.True(box.GetPart<LockPart>().IsLocked);
            if (other?.GetPart<LockPart>() is LockPart otherLock) Assert.True(otherLock.IsLocked);
            Assert.That(PackedOffcuts, Is.EqualTo(1));
        }

        [Test]
        public void WheelNeverExposesStockToANestedTakeBeforeAFailedRelease()
        {
            EnterStockedCartSite();
            CutStrap();
            var box = Wheel.Strongbox;
            var observer = Place("Player", ApproachX, CartY + 1);
            var stock = box.GetPart<ContainerPart>().Contents.ToArray();
            var wheel = WheelRows().Single();
            bool called = false, lockedDuring = false, nestedTook = false;
            Actor.AddPart(new LateCutObserver
            {
                Command = wheel.Command,
                Observe = () =>
                {
                    called = true;
                    lockedDuring = box.GetPart<LockPart>().IsLocked;
                    nestedTook = Take(box, stock[0], observer);
                    throw new InvalidOperationException("Abort the wheel action after another actor tried to take the stock.");
                }
            });
            Assert.False(ChooseRow(wheel, CartX, CartY));
            Assert.True(called);
            Assert.False(nestedTook, "A separate actor must not take goods before the original lock actually opens.");
            Assert.True(lockedDuring);
            Assert.False(Wheel.WheelReleased);
            Assert.True(box.GetPart<ContainerPart>().IsLocked);
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.EqualTo(stock));
            Assert.True(ChooseRow(WheelRows().Single(), CartX, CartY));
            Assert.True(Take(box, stock[0], observer));
        }

        [Test]
        public void WheelPreservesAnIndependentIronKeyAndAFormerUnlinkedCart()
        {
            var manager = EnterCartSite();
            var box = Wheel.Strongbox;
            CutStrap();
            var push = WheelRows().Single();
            var key = Carry("SpareIronKey");
            var unlock = CellMenu(CartX, CartY + 1).Single(row => row.Command == "Unlock");
            Assert.True(ChooseRow(unlock, CartX, CartY + 1));
            Assert.False(box.GetPart<LockPart>().IsLocked);
            Assert.False(ChooseRow(push, CartX, CartY));
            Assert.False(Wheel.WheelReleased);
            Assert.True(Pack.Objects.Contains(key));
            Assert.That(WheelRows(), Is.Empty);

            // Recreate the fields of a saved pre-link cart. Ordinary historical
            // stock and interactions survive loading; adjacency cannot create proof.
            Assert.True(box.RemovePart(box.GetPart<CartWheelClaspPart>()));
            Wheel.Strongbox = null;
            box.GetPart<LockPart>().IsLocked = true;
            var restored = ReloadHarness(manager, Cart, out _);
            Assert.True(restored.Cut);
            Assert.Null(restored.Strongbox);
            Assert.False(restored.WheelReleased);
            Assert.That(WheelRows(), Is.Empty);
            Assert.True(ChooseRow(CellMenu(CartX, CartY + 1).Single(row => row.Command == "Unlock"), CartX, CartY + 1));
            Assert.False(box.GetPart<LockPart>().IsLocked);
        }

        sealed class LateCutObserver : Part
        {
            internal string Command;
            internal Action Observe;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction" && e.GetStringParameter("Command") == Command)
                    Observe?.Invoke();
                return true;
            }
        }
    }
}
