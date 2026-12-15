using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class ReagentFuelTests : FiftyWorldFixture
    {
        const string Prefix = "FeedReagentFuel|";
        Entity Fire(float fuel = 0, string blueprint = "CampHearth")
        {
            var fire = Place(blueprint); fire.GetPart<PhysicsPart>().Takeable = false;
            fire.GetPart<CampfirePart>().FiniteCooking = true;
            if (!fire.HasPart<FuelPart>()) fire.AddPart(new FuelPart());
            var f = fire.GetPart<FuelPart>(); f.FuelMass = fuel; f.MaxFuel = 30; f.BurnRate = .25f;
            fire.GetPart<ThermalPart>().Temperature = 25; return fire;
        }
        Entity Resin(int count = 3) { var r = Carry("PitchpodResin"); r.GetPart<StackerPart>().StackCount = count; return r; }
        InventoryAction[] Rows(Entity fire) => Actions(fire).Where(a => a.Command.StartsWith(Prefix, StringComparison.Ordinal)).ToArray();
        string Quote(Entity fire) { var rows = Rows(fire); Assert.AreEqual(1, rows.Length); return rows[0].Command; }

        Entity Brush(int x = 11, int y = 9)
        {
            foreach (var cell in new[] { Zone.GetCell(10, 10), Zone.GetCell(11, 10), Zone.GetCell(x, y) })
                cell.IsVisible = cell.Explored = true;
            return Place("DryBrush", x, y);
        }

        [TestCase("FieldCampfire")] [TestCase("CampHearth")] [TestCase("Campfire")]
        public void EmptyFireSuggestsGatheringKindlingWithoutClaimingAPatchIsPresent(string hearth)
        {
            var fire = Fire(0, hearth);
            var relight = Actions(fire).Single(a => a.Name == "RelightCookingFire");
            Assert.AreEqual("no_fuel", relight.DisabledCode);
            StringAssert.Contains("kindling", relight.DisabledReason);
            StringAssert.Contains("dry brush", relight.DisabledReason);
            Assert.Zero(Count("BrushKindling"));
            Assert.Zero(fire.GetPart<FuelPart>().FuelMass);
        }

        [TestCase(true)] [TestCase(false)]
        public void OnePatchFeedsAnUnlitCampOnceFromEitherMenu(bool fromPack)
        {
            var brush = Brush();
            var hearth = Place("FieldCampfire");
            var fuel = hearth.GetPart<FuelPart>();
            float before = fuel.FuelMass;
            var row = CellMenu(11, 9).Single(a => a.Command == "Harvest");
            StringAssert.Contains("gather kindling", row.Display);
            StringAssert.Contains("5 fuel", row.Hint);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(ChooseRow(row, 11, 9));
            Assert.IsNull(Zone.GetEntityCell(brush));
            Assert.False(Act(brush, "Harvest"));
            Assert.AreEqual(1, Count("BrushKindling"));
            var item = Pack.Objects.Single(o => o.BlueprintName == "BrushKindling");
            Assert.AreEqual(before, fuel.FuelMass);
            if (fromPack)
                Assert.True(Act(item, Choice(item, "FuelFromPack|")));
            else
                Assert.True(ChooseRow(CellMenu(11, 10).Single(a => a.Command.StartsWith(Prefix)), 11, 10));
            Assert.AreEqual(before + 5, fuel.FuelMass);
            Assert.False(hearth.GetPart<ThermalPart>().IsAflame);
            Assert.AreEqual(0, Count("BrushKindling"));
        }

        [Test] public void GatheringAtYourFeetStacksAndOverflowStaysAtThePatch()
        {
            var first = Brush(10, 10);
            Assert.True(Act(first, "Harvest"));
            Assert.True(Act(Brush(), "Harvest"));
            var stack = Pack.Objects.Single(o => o.BlueprintName == "BrushKindling");
            Assert.AreEqual(2, stack.GetPart<StackerPart>().StackCount);
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.True(Act(Brush(9, 10), "Harvest"));
            Assert.AreEqual(2, stack.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, Zone.GetCell(9, 10).Objects.Count(o => o.BlueprintName == "BrushKindling"));
        }

        static bool NativeBrush(Entity owner)
        {
            var eligible = typeof(CavesOfOoo.Rendering.FlatPixelBeatingMaterialsCatalog)
                .GetMethod("IsEligibleDryBrush", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(eligible);
            return (bool)eligible.Invoke(null, new object[] { owner });
        }

        [Test] public void AnOlderPatchGainsOneActionAndKeepsItsSpriteThroughTwoLoads()
        {
            var brush = Factory.CreateEntity("DryBrush");
            Assert.True(NativeBrush(brush));
            brush.RemovePart(brush.GetPart<HarvestablePart>());
            brush.IntProperties.Remove("BrushGatheringSeen");
            var restored = PartRoundTripHelper.RoundTripEntityWithFactory(brush, Factory);
            Assert.True(NativeBrush(restored));
            Assert.AreEqual(1, restored.Parts.OfType<HarvestablePart>().Count());
            var copy = PartRoundTripHelper.RoundTripEntityWithFactory(restored, Factory);
            Assert.True(NativeBrush(copy));
            Assert.AreEqual(1, copy.Parts.OfType<HarvestablePart>().Count());
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            Assert.True(Zone.AddEntity(copy, 11, 10));
            Assert.True(Act(copy, "Harvest"));
            var saved = PartRoundTripHelper.RoundTripEntityWithFactory(Pack.Objects.Single(o => o.BlueprintName == "BrushKindling"), Factory);
            Assert.AreEqual(1, saved.GetPart<StackerPart>().StackCount);
            Assert.AreEqual("combustible:1", saved.GetPart<ReagentPart>().PropertiesRaw);
        }

        [TestCase("spent")] [TestCase("changed")] [TestCase("removed")]
        public void LoadingNeverRefreshesAChangedOrRemovedGatheringPart(string state)
        {
            var brush = Factory.CreateEntity("DryBrush");
            var part = brush.GetPart<HarvestablePart>();
            if (state == "spent") part.Harvested = true;
            if (state == "changed") part.YieldMin = 0;
            if (state == "removed") brush.RemovePart(part);
            var saved = PartRoundTripHelper.RoundTripEntityWithFactory(brush, Factory);
            if (state == "removed") Assert.IsNull(saved.GetPart<HarvestablePart>());
            else
            {
                Assert.False(NativeBrush(saved));
                Assert.AreEqual(part.Harvested, saved.GetPart<HarvestablePart>().Harvested);
                Assert.AreEqual(part.YieldMin, saved.GetPart<HarvestablePart>().YieldMin);
            }
            Assert.True(Zone.AddEntity(saved, 11, 10));
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            Assert.False(Act(saved, "Harvest"));
            Assert.Zero(Count("BrushKindling"));
        }

        [Test] public void KindlingSupportsAnOrdinaryMealOnlyAfterLighting()
        {
            var brush = Brush();
            var camp = Place("FieldCampfire");
            var meat = Carry("RawMeat");
            Assert.True(Act(brush, "Harvest"));
            Assert.True(Act(camp, Quote(camp)));
            Assert.False(CookingService.TryCook(Actor, meat, Zone, Factory));
            camp.GetPart<ThermalPart>().Temperature = 450;
            Assert.True(CookingService.TryCook(Actor, meat, Zone, Factory));
            Assert.Zero(Count("RawMeat"));
            Assert.AreEqual(1, Count("CookedMeat"));
        }

        [TestCase("wet")] [TestCase("frozen")] [TestCase("coated")] [TestCase("hot")]
        [TestCase("ground")] [TestCase("owned")] [TestCase("reserved")]
        [TestCase("hidden")] [TestCase("altered")] [TestCase("protected")]
        public void ChangedPatchCannotYieldDryFuelFromAnEarlierOffer(string change)
        {
            var brush = Brush();
            var row = Actions(brush).Single(a => a.Command == "Harvest");
            switch (change)
            {
                case "wet": Assert.True(brush.ApplyEffect(new WetEffect())); break;
                case "frozen": brush.GetPart<ThermalPart>().Temperature = -10; break;
                case "ground": Zone.TileState.WriteCoating(11, 9, "water", 5); break;
                case "owned": brush.SetTag("Owned"); break;
                case "reserved": brush.AddPart(new LocalPorterReservationPart()); break;
                case "coated": Assert.True(brush.ApplyEffect(new LiquidCoveredEffect("water", 1))); break;
                case "hot": brush.GetPart<ThermalPart>().Temperature = 400; break;
                case "hidden": Zone.GetCell(11, 9).IsVisible = false; break;
                case "altered": brush.GetPart<HarvestablePart>().YieldMax = 2; break;
                case "protected": brush.GetPart<DestructiblePart>().Indestructible = true; break;
            }
            Assert.False(Actions(brush).Any(a => a.Command == "Harvest" && !a.IsDisabled));
            Assert.False(Act(brush, row.Command));
            Assert.AreSame(Zone.GetCell(11, 9), Zone.GetEntityCell(brush));
            Assert.Zero(Count("BrushKindling"));
        }

        [TestCase(false)] [TestCase(true)]
        public void InvalidatingBrushDuringTransferRefundsOnlyTheGather(bool moved)
        {
            var brush = Brush();
            bool ran = false;
            Actor.AddPart(new RouteWorkAfterProbe { Run = () => {
                ran = true;
                if (moved) Assert.True(Zone.AddEntity(brush, 12, 10));
                else brush.GetPart<ThermalPart>().Temperature = 400;
            }});
            Assert.False(Act(brush, "Harvest"));
            Assert.True(ran);
            Assert.Zero(Count("BrushKindling"));
            Assert.False(brush.GetPart<HarvestablePart>().Harvested);
            Assert.AreSame(moved ? Zone.GetCell(12, 10) : Zone.GetCell(11, 9), Zone.GetEntityCell(brush));
        }

        [Test] public void TheKindlingOfferDoesNotFollowOtherVegetationOrDistantBrush()
        {
            var far = Brush(12, 10);
            Assert.False(Actions(far).Any(a => a.Command == "Harvest"));
            Assert.False(Act(far, "Harvest"));
            foreach (var blueprint in new[] { "Tree", "DeadTree", "Saltbriar", "Grass" })
                Assert.AreNotEqual("BrushKindling", Factory.CreateEntity(blueprint).GetPart<HarvestablePart>()?.YieldBlueprint);
            Assert.Zero(Count("BrushKindling"));
        }

        [TestCase("LampOil", 15)]
        [TestCase("PitchpodResin", 5)]
        [TestCase("DryKnotflaxChaff", 5)]
        [TestCase("BrushKindling", 5)]
        [TestCase("DriedPeatBrick", 10)]
        [TestCase("BlastcapSpore", 0)]
        public void FireTimePreviewOfEachCombustibleRespectsItsOtherUses(string blueprint, int expected)
        {
            var h = Fire(1, "FieldCampfire");
            h.GetPart<ThermalPart>().Temperature = 450;
            var item = Carry(blueprint);
            if (expected == 0)
            {
                Assert.IsEmpty(Rows(h));
                Assert.AreEqual(1f, h.GetPart<FuelPart>().FuelMass);
                Assert.Contains(item, Pack.Objects.ToList());
                return;
            }
            var row = Rows(h).Single();
            StringAssert.Contains("+" + expected + " fuel", row.Display);
            StringAssert.Contains("extra turn", row.Hint);
            Assert.True(Act(h, row.Command));
            Assert.AreEqual(1f + expected, h.GetPart<FuelPart>().FuelMass);
        }

        [Test] public void FireTimePreviewKeepsRecipePermissionSeparateFromContent()
        {
            var h = Fire(1);
            var item = Resin();
            item.AddPart(new MaterialProcessInputPart { ProcessIds = "unrelated" });
            var row = Rows(h).Single();
            item.AddPart(new LiquidVesselPart { LiquidId = "water", Volume = 1, Capacity = 3 });
            Assert.False(Act(h, row.Command));
            Assert.IsEmpty(Rows(h));
            Assert.AreEqual(3, Count("PitchpodResin"));
            Assert.AreEqual(1f, h.GetPart<FuelPart>().FuelMass);
        }

        [TestCase(1)] [TestCase(3)] public void ResinSpendsOneUnitForFiveFuelWithoutIgniting(int count)
        {
            var f = Fire(); Resin(count); var q = Quote(f); Assert.True(Act(f, q));
            Assert.AreEqual(count - 1, Count("PitchpodResin")); Assert.AreEqual(5, f.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(25, f.GetPart<ThermalPart>().Temperature); Assert.False(f.GetPart<LightSourcePart>().Enabled);
        }
        [Test] public void LampOilHasFifteenFuelAndDoesNotSpendOtherInputs()
        {
            var f = Fire(); Carry("LampOil"); Carry("SalvagedTimber"); Assert.True(Act(f, Quote(f)));
            Assert.AreEqual(15, f.GetPart<FuelPart>().FuelMass); Assert.AreEqual(0, Count("LampOil")); Assert.AreEqual(1, Count("SalvagedTimber"));
        }
        [Test] public void PermissionComesFromTheStableCombustiblePropertyNotAnItemNameList()
        {
            var f = Fire(); var m = Carry("FireMoss"); m.GetPart<ReagentPart>().PropertiesRaw = "combustible:2";
            Assert.True(Act(f, Quote(f))); Assert.AreEqual(10, f.GetPart<FuelPart>().FuelMass);
        }
        [TestCase("CampHearth")] [TestCase("Campfire")] public void TheActualWorldCellMenuDispatchesTheSameFiniteFireRule(string blueprint)
        {
            var f = Fire(0, blueprint); Resin(); var row = CellMenu(11, 10).Single(a => a.Command.StartsWith(Prefix));
            Assert.AreEqual(ActionTime.OneAction, row.Time); Assert.True(ChooseRow(row, 11, 10)); Assert.AreEqual(5, f.GetPart<FuelPart>().FuelMass);
        }
        [Test] public void OneDryPeatBrickAddsTenFuelWithoutLightingAnOrdinaryCampfire()
        {
            var fire = Fire(0, "Campfire");
            var brick = Carry("DriedPeatBrick");
            Assert.AreEqual("combustible:2", brick.GetPart<ReagentPart>().PropertiesRaw);
            Assert.False(brick.HasEffect<WetEffect>());
            brick.GetPart<StackerPart>().StackCount = 2;

            var row = CellMenu(11, 10).Single(action => action.Command.StartsWith(Prefix));
            StringAssert.Contains("1 dried peat brick", row.Display.ToLowerInvariant());
            StringAssert.Contains("+10 fuel", row.Display);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.True(Pack.Objects.Contains(brick));
            Assert.AreEqual(1, Count("DriedPeatBrick"));
            Assert.AreEqual(10, fire.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(25, fire.GetPart<ThermalPart>().Temperature);
        }
        [Test] public void PreviewShowsActualClampedGainAndLostSurplusAndIsFree()
        {
            var f = Fire(29); Resin(); int tick = Clock.TickCount; var row = Rows(f).Single();
            StringAssert.Contains("1 pitchpod resin", row.Display); StringAssert.Contains("+1 fuel", row.Display); StringAssert.Contains("4", row.Hint);
            Assert.AreEqual(tick, Clock.TickCount); Assert.AreEqual(3, Count("PitchpodResin"));
            Assert.True(Act(f, row.Command)); Assert.AreEqual(30, f.GetPart<FuelPart>().FuelMass);
        }
        [TestCase("full")] [TestCase("free")] [TestCase("carried")] public void UnsupportedFireStatesOfferNoFeed(string state)
        {
            var f = Fire(state == "full" ? 30 : 0); Resin();
            if (state == "free") f.GetPart<CampfirePart>().FiniteCooking = false;
            if (state == "carried") { Zone.RemoveEntity(f); f.GetPart<PhysicsPart>().Takeable = true; Pack.AddObject(f); }
            Assert.IsEmpty(Rows(f));
        }
        [TestCase("heat:1")] [TestCase("combustible:1,volatile:2")] [TestCase("combustible:1,volatile:bad")]
        [TestCase("combustible:1,volatile:0")] [TestCase("combustible:1,,heat:1")] [TestCase("combustible:4")]
        [TestCase("combustible:1:2")] [TestCase("combustible:1,combustible:2")]
        public void CompleteInvalidOrUnstablePropertiesNeverBecomeFuel(string raw)
        {
            var f = Fire(); var r = Resin(); r.GetPart<ReagentPart>().PropertiesRaw = raw; Assert.IsEmpty(Rows(f));
        }
        [TestCase("wet")] [TestCase("frozen")] [TestCase("private")] [TestCase("foreign")] [TestCase("alias")]
        public void UnavailableOrPrivateInputsNeverGetAQuote(string state)
        {
            var f = Fire(); var r = Resin();
            if (state == "wet") r.ApplyEffect(new WetEffect(.5f));
            if (state == "frozen") { r.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" }); Assert.True(r.ApplyEffect(new FrozenEffect(1))); }
            if (state == "private") r.AddPart(new LiquidVesselPart { Capacity = 12, Volume = 2, LiquidId = "oil" });
            if (state == "foreign") r.GetPart<PhysicsPart>().InInventory = Factory.CreateEntity("Player");
            if (state == "alias") Pack.Objects.Add(r);
            Assert.IsEmpty(Rows(f));
        }
        [TestCase("count")] [TestCase("payload")] [TestCase("fuel")] [TestCase("capacity")] [TestCase("move")]
        public void StaleQuotesRefuseWithoutSubstitution(string change)
        {
            var f = Fire(); var r = Resin(); string q = Quote(f);
            if (change == "count") r.GetPart<StackerPart>().StackCount++;
            if (change == "payload") r.GetPart<ReagentPart>().PropertiesRaw = "combustible:2";
            if (change == "fuel") f.GetPart<FuelPart>().FuelMass = 1;
            if (change == "capacity") f.GetPart<FuelPart>().MaxFuel = 31;
            if (change == "move") { Zone.RemoveEntity(Actor); Zone.AddEntity(Actor, 10, 11); }
            Assert.False(Act(f, q)); Assert.AreEqual(change == "count" ? 4 : 3, Count("PitchpodResin"));
            Assert.AreEqual(change == "fuel" ? 1 : 0, f.GetPart<FuelPart>().FuelMass);
        }
        [TestCase(1)] [TestCase(3)] public void OuterFailureRestoresExactlyItsOneUnitAndFuel(int count)
        {
            var f = Fire(7); Resin(count); string q = Quote(f); FailAfter(); Assert.False(Act(f, q));
            Assert.AreEqual(count, Count("PitchpodResin")); Assert.AreEqual(7, f.GetPart<FuelPart>().FuelMass);
        }
        [Test] public void LateFailurePreservesIndependentInjuryAndFuelAddition()
        {
            var f = Fire(7); Resin(); string q = Quote(f); int hp = Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () => { Actor.GetStat("Hitpoints").Penalty += 2; f.GetPart<FuelPart>().FuelMass += 2; } });
            Assert.False(Act(f, q)); Assert.AreEqual(hp - 2, Actor.GetStatValue("Hitpoints")); Assert.AreEqual(9, f.GetPart<FuelPart>().FuelMass); Assert.AreEqual(3, Count("PitchpodResin"));
        }
        [TestCase("add")] [TestCase("drop")] public void LateFailureRefundsOneUnitWithoutRewindingOtherStockOrCustody(string change)
        {
            var f = Fire(); var r = Resin(); string q = Quote(f);
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () => { if (change == "add") r.GetPart<StackerPart>().StackCount += 2; else { Pack.RemoveObject(r); Zone.AddEntity(r, 10, 10); } } });
            Assert.False(Act(f, q)); Assert.AreEqual(change == "add" ? 5 : 3, r.GetPart<StackerPart>().StackCount); Assert.AreEqual(0, f.GetPart<FuelPart>().FuelMass);
            if (change == "drop") { Assert.False(Pack.Objects.Contains(r)); Assert.NotNull(Zone.GetEntityCell(r)); }
        }
        [Test] public void TheNewFuelSurvivesTheNativeSavedEntityContract()
        {
            var f = Fire(); Resin(1); Assert.True(Act(f, Quote(f))); var copy = PartRoundTripHelper.RoundTripEntityViaTokenGraph(f);
            Assert.AreEqual(5, copy.GetPart<FuelPart>().FuelMass); Assert.AreEqual(25, copy.GetPart<ThermalPart>().Temperature);
        }
        [TestCase(false)] [TestCase(true)] public void SingletonDetachedChangesAreNotRecapturedOrOverwritten(bool forceFireRefusal)
        {
            var f = Fire(7); var r = Resin(1); string q = Quote(f);
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () => {
                r.GetPart<StackerPart>().StackCount += 2;
                if (forceFireRefusal) f.GetPart<FuelPart>().FuelMass += 1;
            } });
            Assert.False(Act(f, q)); Assert.False(Pack.Objects.Contains(r));
            Assert.AreEqual(3, r.GetPart<StackerPart>().StackCount, "An independently altered detached payload must not be reset to one and recaptured.");
            Assert.Null(r.GetPart<PhysicsPart>().InInventory); Assert.Null(Zone.GetEntityCell(r));
            Assert.AreEqual(forceFireRefusal ? 8 : 7, f.GetPart<FuelPart>().FuelMass);
        }
        [Test] public void ReceiptOwnershipIsAttachedAndCommandSpecificAndGrantsNoPermission()
        {
            var f = Fire(); Resin(); var part = f.GetPart<CampfirePart>(); var owner = (IInventoryActionReceiptOwner)part;
            Assert.True(owner.OwnsInventoryReceipt(Quote(f))); Assert.False(owner.OwnsInventoryReceipt("FeedCookingFire"));
            Assert.False(Act(f, "FeedReagentFuel|forged")); Assert.AreEqual(0, f.GetPart<FuelPart>().FuelMass);
            f.RemovePart(part); Assert.False(owner.OwnsInventoryReceipt("FeedReagentFuel|forged"));
        }
        [Test] public void TorchReceiptOwnerKeepsOnlyItsExistingKindlingFamily()
        {
            var torch = Place("Torch"); var part = torch.GetPart<TorchLightPart>(); var owner = (IInventoryActionReceiptOwner)part;
            Assert.True(owner.OwnsInventoryReceipt("KindleFuel|forged")); Assert.False(owner.OwnsInventoryReceipt("FeedReagentFuel|forged"));
            Assert.False(owner.OwnsInventoryReceipt("LightTorch")); Assert.False(Act(torch, "KindleFuel|forged"));
            torch.RemovePart(part); Assert.False(owner.OwnsInventoryReceipt("KindleFuel|forged"));
        }
        // NUnit's default seven-digit float display gives these distinct inputs
        // the same name. Pin separate names without changing either precision boundary.
        [TestCase(134217728f, TestName = "UnrepresentableFuelGainAt134217728NeverSpendsAReagent")]
        [TestCase(134217720f, TestName = "RoundedUpFuelGainAt134217720NeverSpendsAReagent")]
        public void UnrepresentableOrRoundedUpFuelGainsNeverSpendAReagent(float before)
        {
            var f = Fire(before); f.GetPart<FuelPart>().MaxFuel = 134217760f; Resin(1);
            Assert.IsEmpty(Rows(f), "A precision gap must not consume stock for zero fuel or create more fuel than the item provides.");
            Assert.AreEqual(1, Count("PitchpodResin"));
        }
        [TestCase("source")] [TestCase("fire")] public void LateIdentityChangesRefuseAndPreserveTheIndependentNewIdentity(string which)
        {
            var f = Fire(7); var r = Resin(); string q = Quote(f); string before = which == "source" ? r.ID : f.ID;
            Actor.AddPart(new ReagentFuelCallbackPart { Callback = () => { if (which == "source") r.ID += "_changed"; else f.ID += "_changed"; } });
            Assert.False(Act(f, q)); Assert.AreEqual(before + "_changed", which == "source" ? r.ID : f.ID);
            Assert.AreEqual(7, f.GetPart<FuelPart>().FuelMass);
            Assert.AreEqual(which == "source" ? 2 : 3, r.GetPart<StackerPart>().StackCount, "An independently renamed payload has no safely identified refund target.");
        }
        [Test] public void UnstableFuelHasAReasonAndSuccessAndRefusalEmitDiagnostics()
        {
            var f = Fire(); var spore = Carry("BlastcapSpore");
            var disabled = Actions(f).Single(a => a.Name == "FeedReagentFuel"); Assert.True(disabled.IsDisabled);
            StringAssert.Contains("Volatile", disabled.DisabledReason); Assert.True(Pack.RemoveObject(spore));
            Resin(); Diag.ResetAll(); Assert.True(Act(f, Quote(f)));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "ReagentFuelFed", Limit = 10 }).Records.Count);
            Assert.False(Act(f, "FeedReagentFuel|forged"));
            Assert.AreEqual(1, DiagQuery.Apply(new DiagQuery.Filter { Category = "event", Kind = "ReagentFuelRefused", Limit = 10 }).Records.Count);
        }
        [TestCase("PitchpodResin", 5)] [TestCase("LampOil", 15)] [TestCase("DriedPeatBrick", 10)]
        public void TheMaterialExplainsItsFiniteFuelUseWithoutSpendingAnything(string blueprint, int amount)
        {
            var item = Carry(blueprint); var text = new System.Collections.Generic.List<string>(); int tick = Clock.TickCount;
            UseGuides.Collect(item, Zone, Zone.GetEntityCell(Actor), Actor, text);
            string read = string.Join(" ", text); StringAssert.Contains(amount + " fuel", read); StringAssert.Contains("press C on the fire", read);
            StringAssert.Contains("adds no flame", read); Assert.AreEqual(tick, Clock.TickCount); Assert.True(Pack.Objects.Contains(item));
        }
    }
    public sealed class ReagentFuelCallbackPart : Part
    {
        public Action Callback;
        public override bool HandleEvent(GameEvent e) { if (e.ID == "AfterInventoryAction") Callback(); return true; }
    }
}
