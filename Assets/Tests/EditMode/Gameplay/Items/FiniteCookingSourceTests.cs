using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    // Core state/transaction/save and actual grain-content tests only.
    // No native keyboard, presentation, site placement or offscreen cooling claim.
    public sealed partial class FiniteCookingSourceTests
    {
        const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        HotbarSaveFixture scope;EntityFactory factory,oldFactory;Entity actor;Zone zone,oldActive;
        Action<string> oldMessage;Action<Entity> oldProbe;
        Array oldBuffer;object oldWrite,oldFilled,oldDropped;
        List<MaterialReactionBlueprint> oldReactions;MaterialReactionBlueprint[] oldReactionItems;bool oldReactionsInitialized;
        [SetUp] public void Setup()
        {
            scope=new HotbarSaveFixture(false,false);
            oldFactory=MaterialReactionResolver.Factory;oldMessage=MessageLog.OnMessage;oldProbe=CookingOutputProbe.Callback;oldActive=SettlementRuntime.ActiveZone;
            oldBuffer=(Array)((Array)typeof(Diag).GetField("_buffer",Static).GetValue(null)).Clone();
            oldWrite=typeof(Diag).GetField("_writeIndex",Static).GetValue(null);oldFilled=typeof(Diag).GetField("_filledCount",Static).GetValue(null);oldDropped=typeof(Diag).GetField("_droppedCount",Static).GetValue(null);
            oldReactions=(List<MaterialReactionBlueprint>)typeof(MaterialReactionResolver).GetField("_reactions",Static).GetValue(null);
            oldReactionItems=oldReactions.ToArray();oldReactionsInitialized=(bool)typeof(MaterialReactionResolver).GetField("_initialized",Static).GetValue(null);
            MaterialReactionResolver.InitializeFromJsonSources(Directory.GetFiles(Path.Combine(Application.dataPath,"Resources/Content/Data/MaterialReactions"),"*.json").OrderBy(p=>p,StringComparer.Ordinal).Select(File.ReadAllText));
            Assert.True(MaterialReactionResolver.IsInitialized);Assert.Greater(MaterialReactionResolver.ReactionCount,0,"Use the actual reaction catalog, not an accidentally empty global.");
            MessageLog.OnMessage=null;CookingOutputProbe.Callback=null;SettlementRuntime.ActiveZone=null;
            factory=new EntityFactory();factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Blueprints/Objects.json")));
            MaterialReactionResolver.Factory=factory;zone=new Zone("Overworld.11.9.0");actor=new Entity{ID="finite-cooking-player",BlueprintName="Player"};actor.SetTag("Player");
            actor.AddPart(new PhysicsPart());actor.AddPart(new InventoryPart{MaxWeight=100});
            actor.Statistics["Hitpoints"]=new Stat{Name="Hitpoints",Owner=actor,BaseValue=40,Min=0,Max=40};
            actor.Statistics["Speed"]=new Stat{Name="Speed",Owner=actor,BaseValue=100,Min=1,Max=1000};
            Assert.True(zone.AddEntity(actor,10,10));
        }
        [TearDown] public void Cleanup()
        {
            CookingOutputProbe.Callback=oldProbe;MaterialReactionResolver.Factory=oldFactory;MessageLog.OnMessage=oldMessage;SettlementRuntime.ActiveZone=oldActive;
            if(oldBuffer!=null)
            {
                oldBuffer.CopyTo((Array)typeof(Diag).GetField("_buffer",Static).GetValue(null),0);
                typeof(Diag).GetField("_writeIndex",Static).SetValue(null,oldWrite);typeof(Diag).GetField("_filledCount",Static).SetValue(null,oldFilled);typeof(Diag).GetField("_droppedCount",Static).SetValue(null,oldDropped);
            }
            if(oldReactions!=null)
            {
                oldReactions.Clear();oldReactions.AddRange(oldReactionItems);
                typeof(MaterialReactionResolver).GetField("_reactions",Static).SetValue(null,oldReactions);
                typeof(MaterialReactionResolver).GetField("_initialized",Static).SetValue(null,oldReactionsInitialized);
            }
            scope?.Dispose();
        }
        static FieldInfo Flag()
        {
            var field=typeof(CampfirePart).GetField("FiniteCooking",BindingFlags.Public|BindingFlags.Instance);
            Assert.NotNull(field,"New utility source needs an explicit saved opt-in; established stations must default to legacy.");Assert.AreEqual(typeof(bool),field.FieldType);return field;
        }
        static void SetFinite(Entity station,bool value)=>Flag().SetValue(station.GetPart<CampfirePart>(),value);
        static bool IsFinite(Entity station)=>(bool)Flag().GetValue(station.GetPart<CampfirePart>());
        Entity Station(bool finite=false,int x=11,int y=10)
        {var source=factory.CreateEntity("Campfire");Assert.NotNull(source);Assert.True(zone.AddEntity(source,x,y));if(finite)SetFinite(source,true);return source;}
        Entity Raw(int quantity=2)
        {var raw=factory.CreateEntity("RawMeat");raw.GetPart<StackerPart>().StackCount=quantity;Assert.True(actor.GetPart<InventoryPart>().AddObject(raw));Assert.AreSame(actor,raw.GetPart<PhysicsPart>().InInventory);return raw;}
        int Units(string blueprint)=>actor.GetPart<InventoryPart>().Objects.Where(e=>e.BlueprintName==blueprint).Sum(e=>e.GetPart<StackerPart>()?.StackCount??1);

        [Test] public void SupperRequiresTheTravelersCommittedCookingAndCanFinishWhileAnotherLessonIsPinned()
        {
            var previousJournal = CavesOfOoo.Storylets.StoryletPart.Current;
            var previousPlayer = CavesOfOoo.Storylets.StoryletPart.LocalPlayer;
            try
            {
                var journal = new CavesOfOoo.Storylets.StoryletPart();
                CavesOfOoo.Storylets.StoryletPart.Current = journal;
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = actor;
                var supper = GuidedLesson.All.Single(l => l.Id == GuidedLesson.Supper);
                var rest = GuidedLesson.All.Single(l => l.Id == GuidedLesson.Rest);
                supper.Toggle(actor); rest.Toggle(actor);
                var raw = Raw(1);
                Assert.False(CookingService.TryCook(actor, raw, zone, factory));
                Assert.False(journal.IsQuestCompleted(supper.Id));
                Station();
                var tx = new CavesOfOoo.Core.Inventory.InventoryTransaction();
                try
                {
                    Assert.True(CookingService.TryCook(actor, raw, zone, factory, tx));
                    Assert.False(journal.IsQuestCompleted(supper.Id));
                }
                finally { tx.Rollback(); }
                Assert.AreEqual(1, Units("RawMeat"));
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = new Entity();
                Assert.True(CookingService.TryCook(actor, raw, zone, factory));
                Assert.False(journal.IsQuestCompleted(supper.Id), "Another actor cooking cannot complete the traveler's lesson.");
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = actor;
                Assert.True(CookingService.TryCook(actor, Raw(1), zone, factory));
                Assert.True(journal.IsQuestCompleted(supper.Id));
                Assert.AreSame(rest, GuidedLesson.Tracked(actor));
            }
            finally
            {
                CavesOfOoo.Storylets.StoryletPart.Current = previousJournal;
                CavesOfOoo.Storylets.StoryletPart.LocalPlayer = previousPlayer;
            }
        }

        [Test] public void LessonMarksOnlyVisibleFoodAndNeverGeneratesAZoneForDirections()
        {
            var food = factory.CreateEntity("Hearthbulb");
            Assert.True(zone.AddEntity(food,12,10));
            var cell=zone.GetCell(12,10);
            var lesson=GuidedLesson.All.Single(l => l.Id == GuidedLesson.Supper);
            cell.Explored=true; cell.IsVisible=false;
            Assert.IsNull(lesson.Next(actor).Target);
            cell.IsVisible=true;
            Assert.AreSame(cell,lesson.Next(actor).Target);
            food.GetPart<RenderPart>().Visible=false;
            Assert.IsNull(lesson.Next(actor).Target);
        }

        private Entity Perch(int quantity = 2)
        {
            var raw = factory.CreateEntity("LakePerch");
            raw.GetPart<StackerPart>().StackCount = quantity;
            Assert.True(actor.GetPart<InventoryPart>().AddObject(raw));
            return raw;
        }

        private InventoryAction[] WorldCookingRows(Entity station)
        {
            var here = zone.GetEntityCell(actor);
            var cell = zone.GetEntityCell(station);
            here.IsVisible = here.Explored = cell.IsVisible = cell.Explored = true;
            return WorldInteractionSystem.GatherCellActions(station, cell, actor).Where(row => row.Name == "Cook").ToArray();
        }

        private void ExpectNoFireGuide(Entity raw, InventoryAction row)
        {
            Assert.True(row.IsDisabled);
            Assert.AreEqual("no_fire", row.DisabledCode);
            StringAssert.StartsWith("No usable fire within reach.", row.DisabledReason);
            string guide = UseGuides.SectionText(raw, zone, null, actor);
            Assert.That(guide.Split('\n'), Does.Contain(row.DisabledReason));
            Assert.That(guide, Does.Not.Contain(UseGuides.NowCannot));
        }

        private Entity Cart(bool burning)
        {
            var cart = factory.CreateEntity("OverturnedCart");
            Assert.NotNull(cart.GetPart<ThermalPart>());
            Assert.IsNull(cart.GetPart<FuelPart>());
            Assert.IsNull(cart.GetPart<CampfirePart>());
            Assert.True(zone.AddEntity(cart, 11, 10));
            foreach (var cell in new[] { zone.GetEntityCell(actor), zone.GetEntityCell(cart) })
                cell.IsVisible = cell.Explored = true;
            if (burning) Assert.True(cart.ApplyEffect(new BurningEffect(1f, actor), actor, zone));
            return cart;
        }

        private static bool IsExactCookRow(InventoryAction row)
            => !row.IsDisabled && row.Command.StartsWith("CookAt|", StringComparison.Ordinal);

        private static readonly (string Raw, string Cooked)[] AuthoredMeals =
        {
            ("Starapple", "RoastedStarapple"),
            ("Emberwheat", "ToastedEmberwheat"),
            ("Mushroom", "RoastedMushroom"),
            ("RawMeat", "CookedMeat"),
            ("LakePerch", "RoastedLakePerch"),
            ("CutlassPerch", "RoastedCutlassPerch"),
            ("Hearthbulb", "RoastedHearthbulb"),
        };

        private static readonly string[] AuthoredCookingFires =
        {
            "Campfire", "FieldCampfire", "SpreadCookingCoals", "CampHearth",
        };

        private static IEnumerable<TestCaseData> AuthoredMealsAndCookingFires()
        {
            foreach (var (raw, cooked) in AuthoredMeals)
                foreach (var fire in AuthoredCookingFires.Append("OverturnedCart"))
                    yield return new TestCaseData(raw, cooked, fire);
        }

        [Test]
        public void CookingCensusCoversEveryAuthoredMealAndCampfireBlueprint()
        {
            var meals = factory.Blueprints.Where(pair => pair.Value.Parts.ContainsKey("Cookable")).Select(pair => pair.Key);
            CollectionAssert.AreEquivalent(AuthoredMeals.Select(meal => meal.Raw), meals);
            var fires = factory.Blueprints.Where(pair => pair.Value.Parts.ContainsKey("Campfire")).Select(pair => pair.Key);
            CollectionAssert.AreEquivalent(AuthoredCookingFires, fires);
        }

        [TestCaseSource(nameof(AuthoredMealsAndCookingFires))]
        public void WorldCookingUsesTheChosenFireForEachAuthoredMeal(string rawBlueprint, string cookedBlueprint, string fireBlueprint)
        {
            Entity fire;
            if (fireBlueprint == "OverturnedCart")
                fire = Cart(burning: true);
            else
            {
                fire = factory.CreateEntity(fireBlueprint);
                Assert.AreEqual(fireBlueprint != "Campfire", IsFinite(fire));
                if (fireBlueprint == "CampHearth")
                {
                    fire.GetPart<PhysicsPart>().Takeable = false;
                    fire.AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed });
                    fire.AddPart(new InstallationMarkerPart { Origin = HeldFixtureActions.PlayerOrigin });
                }
                Assert.True(zone.AddEntity(fire, 11, 10));
                if (IsFinite(fire))
                {
                    fire.GetPart<ThermalPart>().Temperature = 450f;
                    fire.GetPart<FuelPart>().FuelMass = 7f;
                }
            }

            var raw = factory.CreateEntity(rawBlueprint);
            Assert.AreEqual(cookedBlueprint, raw.GetPart<CookablePart>()?.Into);
            raw.GetPart<StackerPart>().StackCount = 2;
            Assert.True(actor.GetPart<InventoryPart>().AddObject(raw));
            var fuelBefore = fire.GetPart<FuelPart>()?.FuelMass;
            var row = WorldCookingRows(fire).Single(IsExactCookRow);
            Assert.AreSame(raw, row.Via);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            StringAssert.Contains(raw.GetPart<RenderPart>().DisplayName, row.Display);

            Assert.True(InventorySystem.PerformAction(actor, row.Via, row.Command, zone));
            Assert.AreEqual(0, Units(rawBlueprint));
            Assert.AreEqual(2, Units(cookedBlueprint));
            Assert.AreEqual(fuelBefore, fire.GetPart<FuelPart>()?.FuelMass);
        }

        [Test]
        public void BurningCartOffersTheSameNamedPaidCookingCommandInThePackAndWorld()
        {
            var cart = Cart(burning: true);
            var raw = Perch(1);
            var packRow = InventorySystem.GetActions(actor, raw).Single(IsExactCookRow);
            var worldRow = WorldInteractionSystem.GatherCellActions(cart, zone.GetEntityCell(cart), actor)
                .Single(IsExactCookRow);
            StringAssert.Contains(cart.GetDisplayName(), packRow.Display);
            Assert.AreEqual(ActionTime.OneAction, packRow.Time);
            Assert.AreEqual(packRow.Time, worldRow.Time);
            Assert.AreEqual(packRow.Command, worldRow.Command);
            Assert.AreSame(raw, worldRow.Via);

            var originalBurn = cart.GetEffect<BurningEffect>();
            Assert.True(InventorySystem.PerformAction(actor, worldRow.Via, worldRow.Command, zone));
            Assert.AreEqual(0, Units("LakePerch"));
            Assert.AreEqual(1, Units("RoastedLakePerch"));
            Assert.AreSame(originalBurn, cart.GetEffect<BurningEffect>());
        }

        [Test]
        public void DirectCookCanUseAnAdjacentBurningCartWithoutAStation()
        {
            Cart(burning: true);
            CookAndCheck(Raw(), true);
        }

        [TestCase("Hedge", true)]
        [TestCase("WoodenBarrel", true)]
        [TestCase("WoodenBarrel", false)]
        public void ImprovisedCookingFollowsTheGroundObjectsOwnLiveFire(string blueprint, bool hasHeat)
        {
            var source = factory.CreateEntity(blueprint);
            Assert.True(zone.AddEntity(source, 11, 10));
            var cell = zone.GetEntityCell(source);
            cell.IsVisible = cell.Explored = true;
            Assert.True(source.ApplyEffect(new BurningEffect(1f, actor), actor, zone));
            if (!hasHeat) source.GetPart<FuelPart>().FuelMass = 0;

            var raw = Raw();
            Assert.AreEqual(hasHeat, WorldCookingRows(source).Any(IsExactCookRow));
            CookAndCheck(raw, hasHeat);
        }

        [Test]
        public void BurningCreatureCannotBeAnImprovisedCookingSource()
        {
            var source = Cart(burning: true);
            source.SetTag("Creature");
            var raw = Raw();
            Assert.False(WorldCookingRows(source).Any(IsExactCookRow));
            CookAndCheck(raw, false);
        }

        [TestCase("cold")]
        [TestCase("hot-without-fire")]
        [TestCase("hidden")]
        [TestCase("invalid-flame-threshold")]
        public void CartCookingRequiresVisibleActiveFire(string condition)
        {
            var cart = Cart(burning: condition == "hidden" || condition == "invalid-flame-threshold");
            var cell = zone.GetEntityCell(cart);
            if (condition == "hot-without-fire")
                cart.GetPart<ThermalPart>().Temperature = 500f;
            if (condition == "hidden")
                cell.IsVisible = false;
            if (condition == "invalid-flame-threshold")
                cart.GetPart<ThermalPart>().FlameTemperature = float.NegativeInfinity;
            var raw = Perch(1);

            Assert.False(InventorySystem.GetActions(actor, raw).Any(IsExactCookRow));
            Assert.False(InventorySystem.PerformAction(actor, raw, "Cook", zone));
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, Units("LakePerch"));
            Assert.AreEqual(0, Units("RoastedLakePerch"));
        }

        [Test]
        public void ExtinguishedExactCartRowCannotFallBackToAReadyCampfire()
        {
            var cart = Cart(burning: true);
            var raw = Perch(1);
            var row = InventorySystem.GetActions(actor, raw).Single(IsExactCookRow);
            var fallback = Station(finite: true, x: 10, y: 11);
            Assert.That(CookingService.StationsBeside(actor, zone), Does.Contain(fallback));
            Assert.True(cart.RemoveEffect<BurningEffect>());

            Assert.False(InventorySystem.PerformAction(actor, raw, row.Command, zone));
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, Units("LakePerch"));
            Assert.AreEqual(0, Units("RoastedLakePerch"));
        }

        [Test]
        public void ASelectedCampfireDoesNotFallBackToABurningCart()
        {
            var campfire = Station(finite: true, x: 10, y: 11);
            var raw = Raw();
            var row = WorldCookingRows(campfire).Single(IsExactCookRow);
            campfire.GetPart<FuelPart>().FuelMass = 0;
            Cart(burning: true);

            Assert.False(InventorySystem.PerformAction(actor, raw, row.Command, zone));
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, Units("RawMeat"));
            Assert.AreEqual(0, Units("CookedMeat"));
        }

        [Test]
        public void WorldCookingBindsToTheChosenAuthoredFireAndCooksTheWholeStack()
        {
            var first = Station(finite: true);
            var chosen = Station(finite: true, x: 10, y: 11);
            first.GetPart<RenderPart>().DisplayName = "first fire";
            chosen.GetPart<RenderPart>().DisplayName = "second fire";
            var raw = Raw(quantity: 3);

            var firstRow = WorldCookingRows(first).Single();
            var chosenRow = WorldCookingRows(chosen).Single();
            Assert.AreNotEqual(firstRow.Command, chosenRow.Command);
            Assert.True(IsExactCookRow(chosenRow));
            Assert.AreEqual(ActionTime.OneAction, chosenRow.Time);
            Assert.AreSame(raw, chosenRow.Via);
            Assert.That(InventorySystem.GetActions(actor, raw).Single(row => row.Name == "Cook").Command,
                Is.EqualTo("Cook"), "The pack keeps its ordinary nearby-fire choice.");

            Assert.True(InventorySystem.PerformAction(actor, raw, chosenRow.Command, zone));
            Assert.AreEqual(0, Units("RawMeat"));
            Assert.AreEqual(3, Units("CookedMeat"));
            Assert.That(MessageLog.GetRecent(3), Has.Some.Contains("over second fire"));
        }

        [TestCase(false, false, 1)] [TestCase(false, false, 3)]
        [TestCase(true, false, 1)] [TestCase(true, false, 3)]
        [TestCase(false, true, 3)] [TestCase(true, true, 1)]
        public void AFireOffersOneOrTheAdvertisedStack(bool cart, bool changed, int quantity)
        {
            var fire = cart ? Cart(burning: true) : Station(finite: true);
            var raw = Raw(quantity: 3);
            var row = WorldCookingRows(fire).Single();
            Assert.NotNull(row.WorldMenuOptions);
            var option = row.WorldMenuOptions.Single(choice => choice.Label == (quantity == 1 ? "One" : "All 3")).Action;
            Assert.AreSame(raw, option.Via);
            if (changed) raw.GetPart<StackerPart>().StackCount = 4;
            Assert.AreEqual(!changed, InventorySystem.PerformAction(actor, raw, option.Command, zone));
            Assert.AreEqual(changed ? 4 : 3 - quantity, Units("RawMeat"));
            Assert.AreEqual(changed ? 0 : quantity, Units("CookedMeat"));
        }

        [Test]
        public void PackCanCookOneAndLeaveTheOtherRawFoodForAnotherUse()
        {
            Station(finite: true);
            var raw = Raw(quantity: 2);
            var row = InventorySystem.GetActions(actor, raw).Single(action => action.Name == "CookOne");
            Assert.True(InventorySystem.PerformAction(actor, raw, row.Command, zone));
            Assert.AreEqual(1, Units("CookedMeat"));
            Assert.AreEqual(1, Units("RawMeat"));
            Assert.False(InventorySystem.GetActions(actor, raw).Any(action => action.Name == "CookOne"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ASelectedAuthoredFireCannotFallBackWhenItRunsOutOfFuel(bool duringAction)
        {
            var alternate = Station(finite: true);
            var chosen = Station(finite: true, x: 10, y: 11);
            var raw = Raw();
            var choice = WorldCookingRows(chosen).Single();
            var fuel = chosen.GetPart<FuelPart>();
            int calls = 0;
            if (duringAction)
                actor.AddPart(new CookingInventoryProbe { Callback = () => { calls++; fuel.FuelMass = 0; } });
            else
                fuel.FuelMass = 0;

            Assert.False(InventorySystem.PerformAction(actor, raw, choice.Command, zone));
            Assert.AreEqual(duringAction ? 1 : 0, calls);
            Assert.AreEqual(0, fuel.FuelMass);
            Assert.That(CookingService.StationsBeside(actor, zone), Does.Contain(alternate));
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, Units("RawMeat"));
            Assert.AreEqual(0, Units("CookedMeat"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ASelectedAuthoredFireCannotBeUsedAfterItLeavesView(bool duringAction)
        {
            var chosen = Station(finite: true);
            var raw = Raw();
            var choice = WorldCookingRows(chosen).Single();
            var cell = zone.GetEntityCell(chosen);
            if (duringAction)
                actor.AddPart(new CookingInventoryProbe { Callback = () => cell.IsVisible = false });
            else
                cell.IsVisible = false;

            Assert.False(InventorySystem.PerformAction(actor, raw, choice.Command, zone));
            Assert.False(cell.IsVisible);
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, Units("RawMeat"));
            Assert.AreEqual(0, Units("CookedMeat"));
        }

        [Test]
        public void ExactCartCookingRollsBackIfTheCookedStackChangesBeforeCommit()
        {
            Cart(burning: true);
            var raw = Raw();
            var row = InventorySystem.GetActions(actor, raw).Single(IsExactCookRow);
            int calls = 0;
            actor.AddPart(new CookingInventoryProbe { Callback = () =>
            {
                calls++;
                var cooked = actor.GetPart<InventoryPart>().Objects.Single(e => e.BlueprintName == "CookedMeat");
                cooked.GetPart<StackerPart>().StackCount++;
            } });

            Assert.False(InventorySystem.PerformAction(actor, raw, row.Command, zone));
            Assert.AreEqual(1, calls);
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, Units("RawMeat"));
            Assert.AreEqual(0, Units("CookedMeat"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ExactCartCookingRefusesReplacementFireDuringTheTransaction(bool inventoryCallback)
        {
            var cart = Cart(burning: true);
            var raw = Raw();
            var row = InventorySystem.GetActions(actor, raw).Single(IsExactCookRow);
            var first = cart.GetEffect<BurningEffect>();
            var replacement = new BurningEffect(1f, actor);
            int calls = 0;
            void ReplaceFire()
            {
                calls++;
                Assert.True(cart.RemoveEffect<BurningEffect>());
                Assert.True(cart.ApplyEffect(replacement, actor, zone));
            }
            if (inventoryCallback)
                actor.AddPart(new CookingInventoryProbe { Callback = ReplaceFire });
            else
                DuringOutput(ReplaceFire);

            Assert.False(InventorySystem.PerformAction(actor, raw, row.Command, zone));
            Assert.AreEqual(1, calls);
            Assert.AreNotSame(first, cart.GetEffect<BurningEffect>());
            Assert.AreSame(replacement, cart.GetEffect<BurningEffect>());
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(2, Units("RawMeat"));
            Assert.AreEqual(0, Units("CookedMeat"));
        }

        [Test]
        public void UnheatedPerchExplainsOptionalCookingAndStillOffersRawEat()
        {
            var raw = Perch();
            var rows = InventorySystem.GetActions(actor, raw);
            var cook = rows.Single(row => row.Name == "Cook");
            Assert.True(rows.Any(row => row.Command == "Eat" && !row.IsDisabled));
            ExpectNoFireGuide(raw, cook);

            Assert.False(InventorySystem.PerformAction(actor, raw, "Cook", zone));
            Assert.That(Units("LakePerch"), Is.EqualTo(2));
            Assert.That(Units("RoastedLakePerch"), Is.Zero);
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false, 25f, 0f, true)]
        [TestCase(true, 149.99f, 7f, false)]
        [TestCase(true, 500f, 0f, false)]
        [TestCase(true, 150f, 1f, true)]
        public void PerchPackAndReaderUseTheSameLegacyOrFiniteReadinessAsTheCookingStation(bool finite, float heat, float fuel, bool ready)
        {
            var raw = Perch();
            var station = Station(finite);
            station.GetPart<ThermalPart>().Temperature = heat;
            station.GetPart<FuelPart>().FuelMass = fuel;
            var cook = InventorySystem.GetActions(actor, raw).Single(row => row.Name == "Cook");
            Assert.AreEqual(ready, WorldCookingRows(station).Any(row => IsExactCookRow(row) && row.Via == raw));

            if (ready)
            {
                Assert.False(cook.IsDisabled);
                Assert.AreEqual("Cook", cook.Command);
                Assert.False(cook.ActsOnCell(11, 10));
                Assert.That(UseGuides.SectionText(raw, zone, null, actor).Split('\n'), Does.Contain("Ready to cook."));
            }
            else ExpectNoFireGuide(raw, cook);
        }

        [Test]
        public void AColdNeighborDoesNotHideAnotherReadyFireAndAnOldCookQuoteCannotSpend()
        {
            var raw = Perch();
            var cold = Station(true);
            cold.GetPart<ThermalPart>().Temperature = 149f;
            var hot = Station(true, 10, 11);
            hot.GetPart<ThermalPart>().Temperature = 150f;
            hot.GetPart<FuelPart>().FuelMass = 1f;
            var cook = InventorySystem.GetActions(actor, raw).Single(row => row.Name == "Cook");
            Assert.False(cook.IsDisabled);
            Assert.False(cook.ActsOnCell(11, 10));
            Assert.False(cook.ActsOnCell(10, 11));
            Assert.False(WorldCookingRows(cold).Any(row => !row.IsDisabled));
            Assert.True(WorldCookingRows(hot).Any(row => IsExactCookRow(row) && row.Via == raw));

            hot.GetPart<FuelPart>().FuelMass = 0f;
            Assert.False(InventorySystem.PerformAction(actor, raw, cook.Command, zone));
            Assert.That(Units("LakePerch"), Is.EqualTo(2));
            Assert.That(Units("RoastedLakePerch"), Is.Zero);
            Assert.AreSame(actor, raw.GetPart<PhysicsPart>().InInventory);
            ExpectNoFireGuide(raw, InventorySystem.GetActions(actor, raw).Single(row => row.Name == "Cook"));
        }

        [Test]
        public void LakePerchHasAnOptionalOneForOneCookingRecipeWithAModestHealingBonus()
        {
            var raw = factory.CreateEntity("LakePerch");
            Assert.True(actor.GetPart<InventoryPart>().AddObject(raw));
            Assert.AreEqual("2d4", raw.GetPart<FoodPart>().Healing);
            Assert.AreEqual("RoastedLakePerch", raw.GetPart<CookablePart>()?.Into);
            Assert.False(InventorySystem.PerformAction(actor, raw, "Cook", zone));
            Assert.AreEqual(1, Units("LakePerch"));
            Station();
            Assert.True(InventorySystem.GetActions(actor, raw).Any(row => row.Command == "Cook"));
            Assert.True(InventorySystem.PerformAction(actor, raw, "Cook", zone));
            Assert.AreEqual(0, Units("LakePerch"));
            Assert.AreEqual(1, Units("RoastedLakePerch"));

            var meal = actor.GetPart<InventoryPart>().Objects.Single();
            Assert.AreEqual(1, meal.GetPart<PhysicsPart>().Weight);
            Assert.AreEqual(raw.GetPart<CommercePart>().Value, meal.GetPart<CommercePart>().Value);
            Assert.AreEqual("2d4+2", meal.GetPart<FoodPart>().Healing);
            Assert.IsNull(meal.GetPart<CookablePart>());
            Assert.AreEqual(40, actor.GetStatValue("Hitpoints"));
            actor.GetStat("Hitpoints").BaseValue = 20;
            Assert.True(InventorySystem.PerformAction(actor, meal, "Eat", zone));
            Assert.AreEqual(0, Units("RoastedLakePerch"));
            Assert.That(actor.GetStatValue("Hitpoints"), Is.InRange(24, 30));
        }

        [Test]
        public void APreviouslySavedLakePerchCanUseItsAuthoredCookingRecipe()
        {
            var raw = factory.CreateEntity("LakePerch");
            if (raw.GetPart<CookablePart>() is CookablePart recipe) raw.RemovePart(recipe);
            raw.GetPart<StackerPart>().StackCount = 2;
            Assert.True(actor.GetPart<InventoryPart>().AddObject(raw));
            Station();
            var manager = OverworldZoneManager.CreateDetached(factory, 1);
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { zone.ZoneID, zone } }, zone.ZoneID,
                new Dictionary<string, List<ZoneConnection>>());
            var state = GameSessionState.Capture("saved-lake-perch", "core-only", manager, null, actor);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            var loaded = GameSessionState.Load(new SaveReader(stream, factory));
            var pack = loaded.Player.GetPart<InventoryPart>();
            var fish = pack.Objects.Single();
            Assert.AreEqual(raw.ID, fish.ID);
            Assert.AreEqual(2, fish.GetPart<StackerPart>().StackCount);
            Assert.AreSame(loaded.Player, fish.GetPart<PhysicsPart>().InInventory);
            Assert.True(InventorySystem.GetActions(loaded.Player, fish).Any(row => row.Command == "Cook"));
            Assert.True(InventorySystem.PerformAction(loaded.Player, fish, "Cook", loaded.ZoneManager.ActiveZone));
            var meal = pack.Objects.Single();
            Assert.AreEqual("RoastedLakePerch", meal.BlueprintName);
            Assert.AreEqual(2, meal.GetPart<StackerPart>().StackCount);
        }

        void CookAndCheck(Entity raw,bool expected)
        {
            Assert.AreEqual(expected,CookingService.TryCook(actor,raw,zone,factory));Assert.AreEqual(expected?0:2,Units("RawMeat"));Assert.AreEqual(expected?2:0,Units("CookedMeat"));
            if(!expected){Assert.True(actor.GetPart<InventoryPart>().Objects.Contains(raw));Assert.AreSame(actor,raw.GetPart<PhysicsPart>().InInventory);Assert.AreEqual(2,raw.GetPart<StackerPart>().StackCount);}
        }
        [TestCase(150f,200f,true)][TestCase(149.99f,200f,false)][TestCase(500f,0f,false)][TestCase(500f,200f,true)]
        [TestCase(float.NaN,200f,false)][TestCase(150f,float.NaN,false)][TestCase(float.PositiveInfinity,200f,false)][TestCase(150f,float.PositiveInfinity,false)]
        public void OptedInSourceRequiresFiniteUsableHeatAndFuelWithoutRequiringBurning(float temperature,float fuel,bool expected)
        {
            var source=Station(true);var heat=source.GetPart<ThermalPart>();var combustible=source.GetPart<FuelPart>();heat.Temperature=temperature;combustible.FuelMass=fuel;
            Assert.False(source.HasEffect<BurningEffect>(),"Fresh factory Campfire is initially hot but has no active Burning effect.");var raw=Raw();CookAndCheck(raw,expected);
            Assert.AreEqual(temperature,heat.Temperature);Assert.AreEqual(fuel,combustible.FuelMass,"Cooking does not invent a fuel charge.");Assert.False(source.HasEffect<BurningEffect>());
        }
        [TestCase("Fuel")][TestCase("Thermal")]
        public void MalformedFiniteSourceDoesNotFallBackToLegacy(string part)
        {var source=Station(true);source.RemovePart(source.Parts.Single(p=>p.Name==part));CookAndCheck(Raw(),false);Assert.True(IsFinite(source));}
        [TestCase(false)][TestCase(true)]
        public void EstablishedAuthoredStationsRemainUsableWhenColdSpentOrThermalless(bool thermalless)
        {
            var source=Station();if(thermalless){source.RemovePart(source.GetPart<FuelPart>());source.RemovePart(source.GetPart<ThermalPart>());}
            else{source.GetPart<FuelPart>().FuelMass=0;source.GetPart<ThermalPart>().Temperature=25;}
            CookAndCheck(Raw(),true);
            Assert.True(WorldInteractionSystem.GatherActions(source,actor).Any(a=>a.Command=="RestAtCampfire"),"Cooking policy does not remove ordinary rest.");
        }
        [Test]
        public void FactoryAndPlainCampfirePartsDoNotOptEstablishedSourcesIn()
        {Assert.False((bool)Flag().GetValue(new CampfirePart()));Assert.False(IsFinite(Station()));}
        void DuringOutput(Action action)
        {
            factory.RegisterPartType<CookingOutputProbe>();factory.Blueprints["CookedMeat"].Parts[nameof(CookingOutputProbe)]=new Dictionary<string,string>();
            CookingOutputProbe.Callback=_=>action();
        }
        [TestCase("unchanged")][TestCase("remove-part")][TestCase("replace-part")][TestCase("move-adjacent")]
        public void OutputFactoryCannotKeepPermissionFromChangedExactLegacyStation(string mutation)
        {
            var source=Station();var original=source.GetPart<CampfirePart>();var originalCell=zone.GetEntityCell(source);int calls=0;
            DuringOutput(()=>
            {
                calls++;if(mutation=="remove-part")Assert.True(source.RemovePart(original));
                if(mutation=="replace-part"){Assert.True(source.RemovePart(original));source.AddPart(new CampfirePart());Assert.AreNotSame(original,source.GetPart<CampfirePart>());}
                if(mutation=="move-adjacent"){Assert.True(zone.MoveEntity(source,10,11));Assert.AreEqual((10,11),zone.GetEntityPosition(source));}
            });
            CookAndCheck(Raw(),mutation=="unchanged");Assert.AreEqual(1,calls,"Exact actual output factory hook ran once.");
            if(mutation=="remove-part")Assert.IsNull(source.GetPart<CampfirePart>());
            if(mutation=="replace-part")Assert.AreNotSame(original,source.GetPart<CampfirePart>());
            Assert.AreSame(mutation=="move-adjacent"?zone.GetCell(10,11):originalCell,zone.GetEntityCell(source),"Refusal must not undo the callback's independent move.");
        }
        [TestCase("recipe")][TestCase("stack")]
        public void OutputFactoryCannotKeepPermissionFromReplacedInputParts(string mutation)
        {
            Station();var raw=Raw();var recipe=raw.GetPart<CookablePart>();var stack=raw.GetPart<StackerPart>();int calls=0;
            DuringOutput(()=>
            {
                calls++;
                if(mutation=="recipe"){Assert.True(raw.RemovePart(recipe));raw.AddPart(new CookablePart{Into=recipe.Into});Assert.AreNotSame(recipe,raw.GetPart<CookablePart>());}
                else{Assert.True(raw.RemovePart(stack));raw.AddPart(new StackerPart{StackCount=stack.StackCount,MaxStack=stack.MaxStack});Assert.AreNotSame(stack,raw.GetPart<StackerPart>());}
            });
            CookAndCheck(raw,false);Assert.AreEqual(1,calls);Assert.AreEqual(2,raw.GetPart<StackerPart>().StackCount);
            if(mutation=="recipe")Assert.AreNotSame(recipe,raw.GetPart<CookablePart>());else Assert.AreNotSame(stack,raw.GetPart<StackerPart>());
        }
        [TestCase("unchanged")][TestCase("replace-fuel")][TestCase("replace-thermal")][TestCase("cool")][TestCase("spent")][TestCase("clear-opt-in")]
        public void OutputFactoryRechecksExactOptedInPartsAndCurrentEligibility(string mutation)
        {
            var source=Station(true);var heat=source.GetPart<ThermalPart>();var fuel=source.GetPart<FuelPart>();int calls=0;
            DuringOutput(()=>
            {
                calls++;
                if(mutation=="replace-fuel"){Assert.True(source.RemovePart(fuel));source.AddPart(new FuelPart{FuelMass=fuel.FuelMass});Assert.AreNotSame(fuel,source.GetPart<FuelPart>());}
                if(mutation=="replace-thermal"){Assert.True(source.RemovePart(heat));source.AddPart(new ThermalPart{Temperature=heat.Temperature});Assert.AreNotSame(heat,source.GetPart<ThermalPart>());}
                if(mutation=="cool")heat.Temperature=149;
                if(mutation=="spent")fuel.FuelMass=0;
                if(mutation=="clear-opt-in")SetFinite(source,false);
            });
            CookAndCheck(Raw(),mutation=="unchanged");Assert.AreEqual(1,calls);
            if(mutation=="replace-fuel")Assert.AreNotSame(fuel,source.GetPart<FuelPart>());
            if(mutation=="replace-thermal")Assert.AreNotSame(heat,source.GetPart<ThermalPart>());
            if(mutation=="cool")Assert.AreEqual(149,heat.Temperature);if(mutation=="spent")Assert.AreEqual(0,fuel.FuelMass);
            Assert.AreEqual(mutation!="clear-opt-in",IsFinite(source));
        }
        [Test]
        public void ExhaustedFirstNeighborDoesNotHideTheNextUsableAuthoredStation()
        {
            var spent=Station(true);spent.GetPart<FuelPart>().FuelMass=0;var usable=Station(false,10,11);
            CookAndCheck(Raw(),true);Assert.AreEqual(0,spent.GetPart<FuelPart>().FuelMass);Assert.AreSame(usable.GetPart<CampfirePart>().ParentEntity,usable);
        }
        [Test]
        public void ActualLocalMaterialTicksCloseStoredHeatWindowWithoutInventingBurningOrFuelUse()
        {
            var source=Station(true);var heat=source.GetPart<ThermalPart>();var fuel=source.GetPart<FuelPart>();float originalFuel=fuel.FuelMass;
            Assert.AreEqual(500,heat.Temperature);Assert.False(source.HasEffect<BurningEffect>());
            for(int i=0;i<66;i++)MaterialSimSystem.TickMaterialEntities(zone);
            Assert.That(heat.Temperature,Is.GreaterThanOrEqualTo(150));Assert.Less(heat.Temperature,151);Assert.False(source.HasEffect<BurningEffect>());Assert.AreEqual(originalFuel,fuel.FuelMass);
            var raw=Raw();CookAndCheck(raw,true);foreach(var food in actor.GetPart<InventoryPart>().Objects.ToArray())Assert.True(actor.GetPart<InventoryPart>().RemoveObject(food));
            MaterialSimSystem.TickMaterialEntities(zone);Assert.Less(heat.Temperature,150);Assert.False(source.HasEffect<BurningEffect>());Assert.AreEqual(originalFuel,fuel.FuelMass);CookAndCheck(Raw(),false);
        }
        [TestCase(true,500f,200f,true)][TestCase(true,140f,200f,false)][TestCase(true,500f,0f,false)][TestCase(false,25f,0f,true)]
        public void FullSaveRestoresSameOptInHeatFuelAndCookingOutcome(bool finite,float temperature,float amount,bool expected)
        {
            var source=Station(finite);source.GetPart<ThermalPart>().Temperature=temperature;source.GetPart<FuelPart>().FuelMass=amount;var raw=Raw();
            var manager=OverworldZoneManager.CreateDetached(factory,1);manager.ReplaceLoadedState(new Dictionary<string,Zone>{{zone.ZoneID,zone}},zone.ZoneID,new Dictionary<string,List<ZoneConnection>>());
            var turns=(TurnManager)Activator.CreateInstance(typeof(TurnManager),BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{false},null);
            turns.RestoreSavedState(17,true,actor,new List<TurnManager.SavedTurnEntry>{new TurnManager.SavedTurnEntry{Entity=actor,Energy=1000}});
            var loaded=HotbarSaveFixture.RoundTrip(GameSessionState.Capture("finite-cooking-save","core-audit",manager,turns,actor));
            Assert.AreNotSame(actor,loaded.Player);Assert.AreNotSame(zone,loaded.ZoneManager.ActiveZone);Assert.AreEqual(17,loaded.TurnManager.TickCount);Assert.AreEqual(1000,loaded.TurnManager.GetEnergy(loaded.Player));
            actor=loaded.Player;zone=loaded.ZoneManager.ActiveZone;var restored=zone.GetReadOnlyEntities().Single(e=>e.ID==source.ID);var restoredRaw=actor.GetPart<InventoryPart>().Objects.Single(e=>e.ID==raw.ID);
            Assert.AreNotSame(source,restored);Assert.AreNotSame(raw,restoredRaw);Assert.AreEqual((11,10),zone.GetEntityPosition(restored));Assert.AreSame(zone,typeof(Entity).GetField("SpatialZone",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(restored));
            Assert.AreSame(restored,restored.GetPart<CampfirePart>().ParentEntity);Assert.AreEqual(finite,IsFinite(restored));Assert.AreEqual(temperature,restored.GetPart<ThermalPart>().Temperature);Assert.AreEqual(amount,restored.GetPart<FuelPart>().FuelMass);Assert.AreSame(actor,restoredRaw.GetPart<PhysicsPart>().InInventory);
            CookAndCheck(restoredRaw,expected);Assert.AreEqual(temperature,restored.GetPart<ThermalPart>().Temperature);Assert.AreEqual(amount,restored.GetPart<FuelPart>().FuelMass);
        }
        [Test]
        public void OldZeroFieldCampfirePartWireLoadsAsLegacyWithoutRetrofit()
        {
            // This is the actual old Campfire part field layout, constructed in
            // this runtime, not a claim about cross-runtime historical save bytes.
            using(var stream=new MemoryStream())
            {
                var writer=new SaveWriter(stream);var getType=typeof(SaveGraphSerializer).GetMethod("GetTypeName",Static);
                writer.WriteString((string)getType.Invoke(null,new object[]{typeof(CampfirePart)}));writer.Write(0);stream.Position=0;
                var part=(CampfirePart)typeof(SaveGraphSerializer).GetMethod("LoadPart",Static).Invoke(null,new object[]{new SaveReader(stream,null)});
                Assert.NotNull(part);Assert.False((bool)Flag().GetValue(part));Assert.AreEqual(stream.Length,stream.Position);
            }
        }
        public sealed class CookingOutputProbe:Part
        {
            public static Action<Entity> Callback;public override string Name=>nameof(CookingOutputProbe);
            public override bool HandleEvent(GameEvent e){if(e.ID=="ObjectCreated"){var callback=Callback;Callback=null;callback?.Invoke(ParentEntity);}return true;}
        }

        private sealed class CookingInventoryProbe : Part
        {
            public Action Callback;
            public override string Name => nameof(CookingInventoryProbe);
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "AfterInventoryAction") Callback?.Invoke();
                return true;
            }
        }
    }
}
