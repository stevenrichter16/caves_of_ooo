using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class WorksiteBoxProcessingTests : FiftyWorldFixture
    {
        const string Prefix="CampBoxWork|";
        EntityFactory prior;
        [SetUp] public void PrepareBoxWork()
        {
            prior=ForgePart.Factory;ForgePart.Factory=Factory;MaterialProcessRegistry.ResetForTests();
            Assert.IsEmpty(MaterialProcessRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(Application.dataPath,"Resources/Content/Data/MaterialProcesses.json"))));
            foreach(var c in Zone.Cells){c.IsVisible=true;c.Explored=true;}
            Carry("Dagger");
        }
        [TearDown] public void RestoreBoxWork(){ForgePart.Factory=prior;MaterialProcessRegistry.ResetForTests();}
        Entity Box()
        {
            var box=Place("CampBox");box.AddPart(new InstallablePart());
            box.AddPart(new InstallationMarkerPart{Origin="Player",InstallationId="player:"+box.ID,RetainZone=true});return box;
        }
        Entity Stock(Entity box,string blueprint,int count=1)
        {
            var item=Factory.CreateEntity(blueprint);Assert.NotNull(item);item.GetPart<StackerPart>().StackCount=count;
            Assert.True(box.GetPart<ContainerPart>().AddItem(item));return item;
        }
        // Drive the opened holder's actual selection. Keep the tests independent
        // of alphabetical grouping and any particular row number.
        CavesOfOoo.Rendering.PickupUI picker;
        [TearDown] public void CloseBoxPicker()
        {
            if (picker != null) UnityEngine.Object.DestroyImmediate(picker.gameObject);
        }

        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        object InvokePicker(string name, params object[] args)
        {
            var method = picker.GetType().GetMethod(name, Private);
            Assert.NotNull(method, "Missing opened box action " + name);
            return method.Invoke(picker, args);
        }
        object PickerField(string name) => picker.GetType().GetField(name, Private).GetValue(picker);
        bool Pending => (bool)picker.GetType().GetProperty("TurnPending", Private).GetValue(picker);

        void OpenOn(Entity box, Entity item)
        {
            if (picker == null) picker = new GameObject("Camp box test").AddComponent<CavesOfOoo.Rendering.PickupUI>();
            picker.PlayerEntity = Actor;
            picker.CurrentZone = Zone;
            var contents = box.GetPart<ContainerPart>().Contents;
            picker.Open(contents, box);
            var rows = (System.Collections.Generic.List<(string,int,int)>)PickerField("_storageRows");
            Assert.True(contents.Contains(item), "Select a physical stack, not a merged-away donor.");
            int selected = rows.FindIndex(row => row.Item2 == contents.IndexOf(item));
            Assert.GreaterOrEqual(selected, 0);
            InvokePicker("HighlightRow", selected);
            InvokePicker("Render");
        }

        void PickProduct(string id)
        {
            var recipes = (System.Collections.Generic.List<InventoryAction>)PickerField("_boxRecipes");
            int index = recipes.FindIndex(recipe => recipe.RecipeId == id);
            Assert.GreaterOrEqual(index, 0, id);
            InvokePicker("SelectBoxRecipe", index);
        }

        void CommitProduct() => InvokePicker("ConfirmBoxRecipe", KeyCode.Return);
        Entity InstallBench()
        {
            var bench = Place("CampBench", 10, 11);
            bench.AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed });
            return bench;
        }

        [TestCase("make_hand_pump")] [TestCase("make_hand_sieve")] [TestCase("make_cargo_sled")]
        [TestCase("make_hand_bellows")] [TestCase("make_field_haft_bellows")]
        [TestCase("make_hearth_nozzle")] [TestCase("make_discharge_rod")] [TestCase("make_steam_condenser")]
        public void PlacedCraftWithEveryInputLeadsToTheSamePhysicalJob(string id)
        {
            var box = Box();
            InstallBench();
            var definition = MaterialProcessRegistry.Get(id);
            var contents = box.GetPart<ContainerPart>().Contents;
            Stock(box, definition.SourceBlueprint, definition.InputCount);
            for (int i = 0; i < definition.AdditionalInputCounts.Count; i++)
            {
                var extra = Factory.CreateEntity(definition.AdditionalInputBlueprints[i]);
                if (extra.GetPart<StackerPart>() is { } stack) stack.StackCount = definition.AdditionalInputCounts[i];
                Assert.True(box.GetPart<ContainerPart>().AddItem(extra));
            }
            var before = contents.ToArray();
            int weight = Pack.MaxWeight = Pack.GetCarriedWeight();
            foreach (var item in before)
            {
                OpenOn(box, item);
                int selected = (int)PickerField("_cursorIndex");
                Assert.True((bool)InvokePicker("OpenBoxRecipes"), id + " / " + item.BlueprintName);
                PickProduct(id);
                StringAssert.Contains("Leave the finished tool", picker.SelectedDecisionDetails());
                InvokePicker("ChangeBoxDestination", 1);
                CommitProduct();
                Assert.False(Pending);
                Assert.True(picker.IsOpen);
                CollectionAssert.AreEqual(before, contents);
                InvokePicker("BackFromBoxRecipes");
                Assert.AreEqual(selected, PickerField("_cursorIndex"));
                Assert.False(Pending);
            }
            Assert.True((bool)InvokePicker("OpenBoxRecipes"));
            PickProduct(id);
            CommitProduct();
            Assert.True(Pending);
            Assert.False(picker.IsOpen);
            Assert.AreEqual(definition.OutputBlueprints.Single(), contents.Single().BlueprintName);
            Assert.AreEqual(weight, Pack.GetCarriedWeight());
            CommitProduct();
            Assert.AreEqual(1, contents.Count);
        }

        [TestCase("make_steam_condenser", false)]
        [TestCase("make_steam_condenser", true)]
        [TestCase("make_hearth_nozzle", true)]
        public void PlacedCraftWithSpendsTheSelectedClayEvenInAPool(string id, bool store)
        {
            var box = Box();
            InstallBench();
            Stock(box, "IronSpikeComponent");
            // As in the loaded Sill box, keep three distinct physical units.
            // AddItem would merge these fixtures before we opened the menu.
            var clay = Enumerable.Range(0, 3).Select(i => Factory.CreateEntity("FireClay")).OrderBy(i => i.ID, StringComparer.Ordinal).ToArray();
            foreach (var unit in clay)
            {
                box.GetPart<ContainerPart>().Contents.Add(unit);
                unit.GetPart<PhysicsPart>().InInventory = box;
                unit.GetPart<StackerPart>().StackCount = 1;
            }
            var keep = Carry("FireClay");
            // Reopening an existing ordinary quote must not redirect this one.
            var definition = MaterialProcessRegistry.Get(id);
            Assert.NotNull(ToolRow(box, definition.ActionText));
            var contents = box.GetPart<ContainerPart>().Contents;
            OpenOn(box, clay[2]);
            Assert.True((bool)InvokePicker("OpenBoxRecipes"));
            PickProduct(id);
            if (store) InvokePicker("ChangeBoxDestination", 1);
            CommitProduct();
            Assert.False(picker.IsOpen);
            Assert.True(Pending);
            Assert.True(Pack.Contains(keep));
            Assert.False(contents.Contains(clay[2]));
            Assert.AreEqual(id == "make_hearth_nozzle" ? 1 : 2, contents.Count(e => e.BlueprintName == "FireClay"));
            Assert.AreEqual(store ? 1 : 0, contents.Count(e => e.BlueprintName == definition.OutputBlueprints.Single()));
            Assert.AreEqual(store ? 0 : 1, Pack.Objects.Count(e => e.BlueprintName == definition.OutputBlueprints.Single()));
        }

        [TestCase("locked")] [TestCase("unseen")] [TestCase("far")] [TestCase("loan")]
        [TestCase("claimed")] [TestCase("box reserved")] [TestCase("late count")]
        [TestCase("changed label")] [TestCase("moved bench")] [TestCase("pending pickup")]
        [TestCase("item hidden")] [TestCase("different viewer")] [TestCase("different zone")]
        [TestCase("late pack limit")] [TestCase("other clay")] [TestCase("lost spike")]
        public void PlacedCraftWithRefusesAChangedQuote(string change)
        {
            var box = Box();
            var bench = InstallBench();
            var spike = Stock(box, "IronSpikeComponent");
            var clay = Stock(box, "FireClay", 2);
            var c = box.GetPart<ContainerPart>();
            OpenOn(box, clay);
            Assert.True((bool)InvokePicker("OpenBoxRecipes"));
            PickProduct("make_steam_condenser");
            switch (change)
            {
                case "locked": c.Locked = true; break;
                case "unseen": Zone.GetEntityCell(box).IsVisible = false; break;
                case "far": Zone.MoveEntity(box, 13, 10); break;
                case "loan": clay.AddPart(new RentalPart()); break;
                case "claimed": clay.SetTag("Owned"); break;
                case "item hidden": clay.GetPart<RenderPart>().Visible = false; break;
                case "different viewer": picker.PlayerEntity = Factory.CreateEntity("Dagger"); break;
                case "different zone": picker.CurrentZone = null; break;
                case "box reserved": box.AddPart(new LocalPorterReservationPart()); break;
                case "late count": clay.GetPart<StackerPart>().StackCount = 1; break;
                case "changed label": box.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Mine", ColorIndex = 1 }); break;
                case "moved bench": Zone.MoveEntity(bench, 14, 10); break;
                case "pending pickup": picker.GetType().GetField("_pickedUpAny", Private).SetValue(picker, true); break;
                case "late pack limit": Pack.MaxWeight = Pack.GetCarriedWeight(); break;
                case "other clay": c.RemoveItem(clay); Stock(box, "FireClay", 2); break;
                case "lost spike": c.RemoveItem(spike); Stock(box, "IronSpikeComponent"); break;
            }
            var before = c.Contents.Select(e => (e, e.GetPart<StackerPart>().StackCount)).ToArray();
            CommitProduct();
            Assert.AreEqual(change == "pending pickup", Pending);
            Assert.False(Pack.Objects.Any(e => e.BlueprintName == "SteamCondenser"));
            CollectionAssert.AreEqual(before, c.Contents.Select(e => (e, e.GetPart<StackerPart>().StackCount)).ToArray());
        }

        [Test]
        public void PlacedCraftWithMissingStationLeavesAPreviewAndNoPayment()
        {
            var box = Box();
            var clay = Stock(box, "FireClay");
            Stock(box, "IronSpikeComponent");
            OpenOn(box, clay);
            Assert.True((bool)InvokePicker("OpenBoxRecipes"));
            foreach (string id in new[] { "make_steam_condenser", "make_hearth_nozzle", "make_tonic_flask" })
            {
                PickProduct(id);
                StringAssert.Contains(id == "make_tonic_flask" ? "forge" : "bench", picker.SelectedDecisionDetails().ToLowerInvariant());
                CommitProduct();
                Assert.True(picker.IsOpen);
                Assert.False(Pending);
            }
            Assert.AreEqual(2, box.GetPart<ContainerPart>().Contents.Count);
        }

        private (System.Collections.Generic.List<(string Place, string Contents, string Advice, bool CanWork)> Nearby,
            System.Collections.Generic.List<(string Name, int Have, int Need)> Ingredients) Hint(string id = "make_steam_condenser", Entity source = null)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic;
            var catalog = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.PackRecipeCatalog", true);
            var actions = (InventoryActionList)catalog.GetMethod("Build", flags | System.Reflection.BindingFlags.Static)
                .Invoke(null, new object[] { Factory });
            var action = actions.Actions.Single(row => row.RecipeId == id);
            var type = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.PackRecipeRequirements", true);
            var read = type.GetMethod("Read", flags | System.Reflection.BindingFlags.Static)
                .Invoke(null, new object[] { Factory, Actor, action, source });
            object Field(string name) => type.GetField(name, flags | System.Reflection.BindingFlags.Instance)?.GetValue(read);
            Assert.NotNull(Field("Nearby"), "Recipe sheet needs separate nearby information.");
            return ((System.Collections.Generic.List<(string, string, string, bool)>)Field("Nearby"),
                (System.Collections.Generic.List<(string, int, int)>)Field("Ingredients"));
        }

        [TestCase("make_hand_pump")] [TestCase("make_hand_sieve")] [TestCase("make_cargo_sled")]
        [TestCase("make_hand_bellows")] [TestCase("make_field_haft_bellows")]
        [TestCase("make_hearth_nozzle")] [TestCase("make_discharge_rod")] [TestCase("make_steam_condenser")]
        public void RecipePointsToRealBoxActionWithoutSpendingOrReplacingTheQuote(string id)
        {
            var box = Box();
            Place("CampBench", 10, 11).AddPart(new InstallablePart { Mode = InstallablePart.Portable, State = InstallablePart.Installed });
            var def = MaterialProcessRegistry.Get(id);
            Stock(box, def.SourceBlueprint, def.InputCount);
            for (int i = 0; i < def.AdditionalInputCounts.Count; i++)
            {
                var extra = Factory.CreateEntity(def.AdditionalInputBlueprints[i]);
                if (extra.GetPart<StackerPart>() is { } stack) stack.StackCount = def.AdditionalInputCounts[i];
                Assert.True(box.GetPart<ContainerPart>().AddItem(extra));
            }
            var contents = box.GetPart<ContainerPart>().Contents.ToArray();
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var held = ToolRow(box, def.ActionText).WorldMenuOptions.Single(o => o.Label == "Camp box").Action;
            var view = Hint(id);
            Assert.True(view.Ingredients.All(a => a.Have == 0));
            var nearby = view.Nearby.Single();
            Assert.True(nearby.CanWork);
            StringAssert.Contains("east", nearby.Place);
            StringAssert.Contains("1 iron spike", nearby.Contents);
            StringAssert.Contains("box", nearby.Advice);
            CollectionAssert.AreEqual(contents, box.GetPart<ContainerPart>().Contents);
            Assert.True(ChooseRow(held, 11, 10));
            Assert.AreEqual(def.OutputBlueprints.Single(), box.GetPart<ContainerPart>().Contents.Single().BlueprintName);
            Assert.IsEmpty(Hint(id).Nearby);
        }

        [TestCase("locked")] [TestCase("unseen")] [TestCase("unexplored")] [TestCase("far")]
        [TestCase("loan")] [TestCase("reserved")] [TestCase("borrowed box")] [TestCase("reserved box")]
        [TestCase("owned")] [TestCase("wrong holder")] [TestCase("duplicate")] [TestCase("broken")]
        public void RecipeDoesNotDiscloseIneligibleNearbySupplies(string reason)
        {
            var box = Box(); var stock = box.GetPart<ContainerPart>();
            var clay = Stock(box, "FireClay");
            switch (reason)
            {
                case "locked": stock.Locked = true; break;
                case "unseen": Zone.GetEntityCell(box).IsVisible = false; break;
                case "unexplored": Zone.GetEntityCell(box).Explored = false; break;
                case "far": Zone.MoveEntity(box, 12, 10); break;
                case "loan": clay.AddPart(new RentalPart()); break;
                case "reserved": clay.AddPart(new LocalPorterReservationPart()); break;
                case "borrowed box": box.AddPart(new RentalPart()); break;
                case "reserved box": box.AddPart(new LocalPorterReservationPart()); break;
                case "owned": clay.SetTag("Owned"); break;
                case "wrong holder": clay.GetPart<PhysicsPart>().InInventory = Actor; break;
                case "duplicate": stock.Contents.Add(clay); break;
                case "broken": box.GetPart<DestructiblePart>().HP = 0; break;
            }
            Assert.IsEmpty(Hint().Nearby);
        }

        [TestCase(0)] [TestCase(1)]
        public void SplitStockNamesEachBoxAndNeverOffersCombinedPayment(int room)
        {
            var spike = Carry("IronSpikeComponent");
            var box = Box(); var other = Box();
            Zone.MoveEntity(other, 9, 9);
            Place("TinkersForge", 10, 11);
            foreach (var holder in new[] { box, other })
            {
                holder.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Lining" });
                Stock(holder, "FireClay", 2);
            }
            Pack.MaxWeight = Pack.GetCarriedWeight() + room;
            var view = Hint("make_steam_condenser", spike);
            Assert.AreEqual(1, view.Ingredients[0].Have);
            Assert.AreEqual(0, view.Ingredients[1].Have);
            Assert.AreEqual(2, view.Nearby.Count);
            Assert.AreEqual(2, view.Nearby.Select(h => h.Place).Distinct().Count());
            foreach (var hint in view.Nearby)
            {
                Assert.False(hint.CanWork);
                StringAssert.Contains("Lining", hint.Place);
                StringAssert.Contains("2 fire clay", hint.Contents);
                StringAssert.Contains(room == 0 ? "room" : "Take", hint.Advice);
            }
            Pack.MaxWeight = 100;
            Carry("FireClay");
            Assert.IsEmpty(Hint("make_steam_condenser", spike).Nearby);
        }

        [Test]
        public void RecipeRechecksDirectionsCapacityStationAndBlockedStock()
        {
            var box = Box();var spike = Stock(box, "IronSpikeComponent", 2);
            Stock(box, "FireClay", 2);
            Assert.False(Hint().Nearby.Single().CanWork);
            var station = Place("TinkersForge", 10, 11);
            Assert.True(Hint().Nearby.Single().CanWork);
            var stock = box.GetPart<ContainerPart>();
            stock.MaxItems = 2;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.False(Hint().Nearby.Single().CanWork);
            stock.MaxItems = 3;
            Assert.True(Hint().Nearby.Single().CanWork);
            spike.AddPart(new RentalPart());
            var partial = Hint().Nearby.Single();
            Assert.False(partial.CanWork);
            StringAssert.DoesNotContain("spike", partial.Contents);
            stock.Locked = true;
            Assert.IsEmpty(Hint().Nearby);
        }

        [TestCase("FireClay")] [TestCase("IronSpikeComponent")] [TestCase("SalvagedTimber")]
        public void ProcessingStockComparesTradeValueIndependentlyOfWhereItWasLoaded(string blueprint)
        {
            var a = Factory.CreateEntity(blueprint);
            var b = Factory.CreateEntity(blueprint);
            var value = b.GetPart<CommercePart>();
            Assert.NotNull(value);
            Assert.True(a.GetPart<StackerPart>().CanStackWith(b));
            b.Parts.Remove(value);
            b.Parts.Insert(a.Parts[0] is CommercePart ? b.Parts.Count : 0, value);
            var order = b.Parts.ToArray();
            Assert.True(a.GetPart<StackerPart>().CanStackWith(b));
            Assert.True(b.GetPart<StackerPart>().CanStackWith(a));
            CollectionAssert.AreEqual(order, b.Parts);
            value.Value++;
            Assert.False(a.GetPart<StackerPart>().CanStackWith(b));
            value.Value--;
            b.Parts.Reverse();
            Assert.False(a.GetPart<StackerPart>().CanStackWith(b));
        }

        [Test]
        public void TwoAlreadyStoredClayLotsWithTheSamePayloadCanMakeOneNozzle()
        {
            var box = Box();
            Place("TinkersForge", 10, 11);
            Stock(box, "IronSpikeComponent");
            Stock(box, "FireClay");
            // Mirror two existing unmerged lots on an older save.
            var other = Factory.CreateEntity("FireClay");
            box.GetPart<ContainerPart>().Contents.Add(other);
            other.GetPart<PhysicsPart>().InInventory = box;
            var value = other.GetPart<CommercePart>();
            other.Parts.Remove(value);
            other.Parts.Insert(0, value);
            var plan = Hint("make_hearth_nozzle").Nearby.Single();
            StringAssert.Contains("2 fire clay", plan.Contents);
            Assert.True(plan.CanWork);
            var choice = ToolRow(box, "make hearth nozzle").WorldMenuOptions.Single(o => o.Label == "Camp box").Action;
            Assert.True(ChooseRow(choice, 11, 10));
            Assert.AreEqual("HearthNozzle", box.GetPart<ContainerPart>().Contents.Single().BlueprintName);
        }

        Entity OtherBox(int x = 9, int y = 9)
        {
            var other = Box();
            Zone.MoveEntity(other, x, y);
            other.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Orders" });
            return other;
        }

        [TestCase("make_hand_pump")] [TestCase("make_hand_sieve")] [TestCase("make_cargo_sled")]
        [TestCase("make_hand_bellows")] [TestCase("make_field_haft_bellows")]
        [TestCase("make_hearth_nozzle")] [TestCase("make_discharge_rod")] [TestCase("make_steam_condenser")]
        public void WorkbenchCanSendOneToolToTheSelectedNeighbor(string id)
        {
            var supply = Box();
            var target = OtherBox();
            var twin = OtherBox(11, 9);
            InstallBench();
            var def = MaterialProcessRegistry.Get(id);
            var source = supply.GetPart<ContainerPart>();
            var output = target.GetPart<ContainerPart>();
            Stock(supply, def.SourceBlueprint, def.InputCount);
            for (int i = 0; i < def.AdditionalInputCounts.Count; i++)
            {
                var extra = Factory.CreateEntity(def.AdditionalInputBlueprints[i]);
                if (extra.GetPart<StackerPart>() is { } stack) stack.StackCount = def.AdditionalInputCounts[i];
                Assert.True(source.AddItem(extra));
            }
            var old = Stock(target, "FireClay", 2);
            output.MaxItems = 2;
            var weight = Pack.MaxWeight = Pack.GetCarriedWeight();
            var choices = ToolRow(supply, def.ActionText).WorldMenuOptions;
            Assert.AreEqual(4, choices.Count);
            Assert.AreEqual(4, choices.Select(o => o.Label).Distinct().Count());
            var pick = choices.Single(o => o.Action.Hint?.Contains("northwest") == true).Action;
            StringAssert.Contains("Orders", pick.Hint);
            Assert.AreEqual(pick.Command, ToolRow(supply, def.ActionText).WorldMenuOptions.Single(o => o.Action.Hint?.Contains("northwest") == true).Action.Command);
            Assert.True(ChooseRow(pick, 11, 10));
            Assert.IsEmpty(source.Contents);
            Assert.IsEmpty(twin.GetPart<ContainerPart>().Contents);
            Assert.AreEqual(2, output.Contents.Count);
            Assert.AreSame(old, output.Contents.First());
            var made = output.Contents.Last();
            Assert.AreEqual(def.OutputBlueprints.Single(), made.BlueprintName);
            Assert.AreSame(target, made.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(weight, Pack.GetCarriedWeight());
            Assert.False(Act(supply, pick.Command));
        }

        [TestCase("late lock")] [TestCase("late full")] [TestCase("late veto")] [TestCase("moved")]
        [TestCase("reserved")] [TestCase("borrowed")] [TestCase("label")] [TestCase("replaced")] [TestCase("hidden")]
        public void WorkbenchNeverRedirectsAStaleDelivery(string change)
        {
            var supply = Box();
            var target = OtherBox();
            var spike = Stock(supply, "IronSpikeComponent", 2);
            var clay = Stock(supply, "FireClay", 2);
            InstallBench();
            var receiver = target.GetPart<ContainerPart>();
            var row = ToolRow(supply).WorldMenuOptions.Single(o => o.Action.Hint?.Contains("Orders") == true).Action;
            switch (change)
            {
                case "late lock": Actor.AddPart(new After { Callback = () => receiver.Locked = true }); break;
                case "late full": Actor.AddPart(new After { Callback = () => receiver.MaxItems = 0 }); break;
                case "late veto": FailAfter(); break;
                case "moved": Zone.MoveEntity(target, 10, 9); break;
                case "reserved": target.AddPart(new LocalPorterReservationPart()); break;
                case "borrowed": target.AddPart(new RentalPart()); break;
                case "label": target.GetPart<StorageLabelPart>().Text = "Other"; break;
                case "replaced": Zone.RemoveEntity(target); OtherBox(); break;
                case "hidden": Zone.GetEntityCell(target).IsVisible = false; break;
            }
            Assert.False(Act(supply, row.Command));
            Assert.AreEqual(2, spike.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, clay.GetPart<StackerPart>().StackCount);
            CollectionAssert.AreEquivalent(new[] { spike, clay }, supply.GetPart<ContainerPart>().Contents);
            Assert.IsEmpty(receiver.Contents);
            Assert.Zero(Count("SteamCondenser"));
        }

        [Test]
        public void PlacedCraftWithCanUseTheOnlyVacancyEvenWithNoRoomInPackOrSource()
        {
            var supply = Box();
            var target = OtherBox();
            var spike = Stock(supply, "IronSpikeComponent", 2);
            var clay = Stock(supply, "FireClay", 2);
            InstallBench();
            Pack.MaxWeight = Pack.GetCarriedWeight();
            supply.GetPart<ContainerPart>().MaxItems = 2;
            var destination = target.GetPart<ContainerPart>();
            destination.MaxItems = 1;
            var choices = ToolRow(supply).WorldMenuOptions;
            Assert.AreEqual(3, choices.Count);
            Assert.AreEqual(1, choices.Count(o => !o.Action.IsDisabled));
            OpenOn(supply, clay);
            Assert.True((bool)InvokePicker("OpenBoxRecipes"));
            PickProduct("make_steam_condenser");
            StringAssert.Contains("Orders", picker.SelectedDecisionDetails());
            CommitProduct();
            Assert.True(Pending);
            Assert.AreEqual(1, spike.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, clay.GetPart<StackerPart>().StackCount);
            Assert.AreEqual("SteamCondenser", destination.Contents.Single().BlueprintName);
            Assert.AreSame(target, destination.Contents.Single().GetPart<PhysicsPart>().InInventory);
            Assert.Zero(Count("SteamCondenser"));
        }

        [TestCase("lock")] [TestCase("hidden")] [TestCase("borrowed")] [TestCase("reserved")] [TestCase("far")]
        public void IneligibleOutputBoxRemainsPrivate(string condition)
        {
            var supply = Box();
            var target = OtherBox();
            Stock(supply, "IronSpikeComponent");
            Stock(supply, "FireClay");
            InstallBench();
            switch (condition)
            {
                case "lock": target.GetPart<ContainerPart>().Locked = true; break;
                case "hidden": Zone.GetEntityCell(target).IsVisible = false; break;
                case "reserved": target.AddPart(new LocalPorterReservationPart()); break;
                case "borrowed": target.AddPart(new RentalPart()); break;
                case "far": Zone.MoveEntity(target, 8, 10); break;
            }
            var choices = ToolRow(supply).WorldMenuOptions;
            Assert.AreEqual(2, choices.Count);
            Assert.False(choices.Any(o => o.Action.Hint?.Contains("Orders") == true));
        }

        [Test]
        public void PointerTripPastOtherActionsPreservesTheExactDestinationUntilAClick()
        {
            var supply = Box();
            var target = OtherBox();
            InstallBench();
            Stock(supply, "IronSpikeComponent");
            Stock(supply, "FireClay", 2);
            var row = ToolRow(supply);
            var ordinary = new InventoryAction("read", "examine", "Read");
            var other = ToolRow(supply, "make hearth nozzle");
            var send = row.WorldMenuOptions.Single(o => o.Action.Hint?.Contains("Orders") == true).Action;
            var gameObject = new GameObject("workshop-pointer");
            try
            {
                var menu = gameObject.AddComponent<CavesOfOoo.Rendering.WorldActionMenuUI>();
                menu.Open(Actor, supply, Zone.GetEntityCell(supply), new System.Collections.Generic.List<InventoryAction> { row, ordinary, other }, Zone);
                var pointer = menu.GetType().GetMethod("PointAtRow", Private);
                Assert.NotNull(pointer, "Hover and click need distinct behavior for destination rows.");
                void Point(int i, bool click) => pointer.Invoke(menu, new object[] { i, click });
                Point(0, true);
                Assert.False(menu.SelectionMade, "The first click should expose the alternatives.");
                menu.RestoreHighlight(send);
                Point(1, false);
                Point(2, false);
                Point(0, false);
                Assert.AreSame(send, menu.HighlightedAction);
                Point(0, true);
                Assert.AreSame(send, menu.SelectedAction);
                Assert.True(ChooseRow(menu.SelectedAction, 11, 10));
                Assert.AreEqual("SteamCondenser", target.GetPart<ContainerPart>().Contents.Single().BlueprintName);
                menu.ConsumeSelection();
                menu.Open(Actor, supply, Zone.GetEntityCell(supply), new System.Collections.Generic.List<InventoryAction> { row, ordinary }, Zone);
                Point(0, true);
                Assert.False(menu.SelectionMade);
                Point(1, true);
                Assert.AreSame(ordinary, menu.SelectedAction, "A different ordinary action takes one click.");
            }
            finally { UnityEngine.Object.DestroyImmediate(gameObject); }
        }

        [Test]
        public void OnlyOutputVacancyUpdatesIngredientAdviceAndNoFullBoxGetsCreditForAnotherBox()
        {
            var supply = Box();
            var target = OtherBox();
            InstallBench();
            Stock(supply, "IronSpikeComponent", 2);
            Stock(supply, "FireClay", 2);
            supply.GetPart<ContainerPart>().MaxItems = 2;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Assert.True(Hint().Nearby.Single().CanWork);
            target.GetPart<ContainerPart>().MaxItems = 0;
            Assert.False(Hint().Nearby.Single().CanWork);
            Assert.True(ToolRow(supply).WorldMenuOptions.All(o => o.Action.IsDisabled));
            supply.GetPart<ContainerPart>().MaxItems = 3;
            var choices = ToolRow(supply).WorldMenuOptions;
            Assert.AreEqual(1, choices.Count(o => !o.Action.IsDisabled));
            Assert.True(choices.Single(o => o.Label.Contains("northwest")).Action.IsDisabled);
        }

        [TestCase("open")] [TestCase("locked")] [TestCase("concealed")]
        [TestCase("foreign")] [TestCase("gone")]
        public void DroppedCampBoxKeepsItsMarkAtOpeningOnlyWhileCurrent(string scenario)
        {
            var box = Carry("CampBox");
            box.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 4, Text = "Free perch" });
            Assert.True(InventorySystem.Drop(Actor, box, Zone));
            var bank = Zone.GetEntityCell(box);
            var item = Stock(box, "IronSpikeComponent");
            OpenOn(box, item);
            var property = picker.GetType().GetProperty("StorageTitle", Private);
            if (scenario == "locked") box.GetPart<ContainerPart>().Locked = true;
            if (scenario == "concealed") bank.IsVisible = false;
            if (scenario == "foreign") box.AddPart(new InstallationMarkerPart { Origin = "Town" });
            if (scenario == "gone") Assert.True(Zone.MoveEntity(box, 11, 11));
            string title = (string)property.GetValue(picker);
            Assert.AreEqual(scenario == "open", title.Contains("[Free perch]"), title);
            StringAssert.DoesNotContain(item.GetDisplayName(), title);
            if (scenario == "open")
            {
                StringAssert.Contains("[Free perch]", ExamineDocumentBuilder.BuildWorld(box, Zone, bank, Actor).Title);
                StringAssert.Contains("[Free perch]", box.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, bank, Actor));
            }
        }

        [Test]
        public void ReturningToTheMarkedBoxNamesItWithoutMarkingPilesOrHiddenStock()
        {
            const string name = "Tools for the next visit";
            var box = OtherBox();
            box.GetPart<StorageLabelPart>().Text = name;
            var spike = Stock(box, "IronSpikeComponent");
            var cell = Zone.GetEntityCell(box);
            string Title() => CavesOfOoo.Rendering.WorldActionMenuUI.BuildTitleFor(cell, box);
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Title(), name).Count,
                "A takeable box already has its ground mark.");
            // Set down turns Takeable off. A held marker alone is not the actual fixture state.
            box.GetPart<PhysicsPart>().Takeable = false;
            Assert.AreEqual(1, System.Text.RegularExpressions.Regex.Matches(Title(), name).Count);
            StringAssert.Contains("HP", Title());
            StringAssert.DoesNotContain(name, CavesOfOoo.Rendering.WorldActionMenuUI.BuildTitleFor(cell, box, true));
            OpenOn(box, spike);
            var property = picker.GetType().GetProperty("StorageTitle", Private);
            Assert.NotNull(property);
            string Opened() => (string)property.GetValue(picker);
            StringAssert.Contains(name, Opened());
            cell.IsVisible = false;
            StringAssert.DoesNotContain(name, Title());
            StringAssert.DoesNotContain(name, Opened());
            cell.IsVisible = true;
            var container = box.GetPart<ContainerPart>();
            container.Locked = true;
            StringAssert.DoesNotContain(name, Title());
            StringAssert.DoesNotContain(name, Opened());
            container.Locked = false;
            box.GetPart<InstallationMarkerPart>().Origin = "Town";
            StringAssert.DoesNotContain(name, Title());
            StringAssert.DoesNotContain(name, Opened());
            box.GetPart<InstallationMarkerPart>().Origin = "Player";
            Zone.MoveEntity(box, 11, 11);
            StringAssert.DoesNotContain(name, Title());
            StringAssert.DoesNotContain(name, Opened());
        }

        private InventoryAction ToolRow(Entity box, string name = "make steam condenser")
            => WorldMenuLayout.Target(box, Zone.GetEntityCell(box), Actor).Single(a => a.Display == name && a.WorldMenuOptions != null);

        [TestCase("make_hand_pump")] [TestCase("make_hand_sieve")] [TestCase("make_cargo_sled")]
        [TestCase("make_hand_bellows")] [TestCase("make_field_haft_bellows")]
        [TestCase("make_hearth_nozzle")] [TestCase("make_discharge_rod")] [TestCase("make_steam_condenser")]
        public void StoredToolUsesExactBoxEvenWithNoPackRoom(string id)
        {
            var definition = MaterialProcessRegistry.Get(id);
            var box = Box();
            Place("TinkersForge", 10, 11);
            var container = box.GetPart<ContainerPart>();
            Stock(box, definition.SourceBlueprint, definition.InputCount);
            for (int i = 0; i < definition.AdditionalInputCounts.Count; i++)
            {
                var extra = Factory.CreateEntity(definition.AdditionalInputBlueprints[i]);
                if (extra.GetPart<StackerPart>() is { } stack) stack.StackCount = definition.AdditionalInputCounts[i];
                Assert.True(container.AddItem(extra));
            }
            container.MaxItems = container.Contents.Count;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var pack = Pack.Objects.ToArray();
            var options = ToolRow(box, definition.ActionText).WorldMenuOptions;
            Assert.AreEqual(2, options.Count);
            var carry = options.Single(o => o.Label == "Pack").Action;
            Assert.True(carry.IsDisabled);
            Assert.That(carry.DisabledReason, Does.Contain("lb"));
            var leave = options.Single(o => o.Label == "Camp box").Action;
            Assert.That(leave.Hint, Does.Contain("iron spike").And.Contain("box").And.Contain("turn"));
            Assert.AreEqual(ActionTime.OneAction, leave.Time);
            Assert.AreEqual(leave.Command, ToolRow(box, definition.ActionText).WorldMenuOptions.Single(o => o.Label == "Camp box").Action.Command);
            Assert.True(ChooseRow(leave, 11, 10));
            CollectionAssert.AreEqual(pack, Pack.Objects);
            var tool = container.Contents.Single();
            Assert.AreEqual(definition.OutputBlueprints.Single(), tool.BlueprintName);
            Assert.AreSame(box, tool.GetPart<PhysicsPart>().InInventory);
            Assert.False(Act(box, leave.Command));
        }

        [TestCase(1, 2, true)] [TestCase(2, 1, true)] [TestCase(2, 2, false)]
        public void CountSlotsActuallyFreedByBothStoredIngredients(int iron, int clay, bool room)
        {
            var box = Box(); Place("TinkersForge", 10, 11);
            var spike = Stock(box, "IronSpikeComponent", iron);
            var raw = Stock(box, "FireClay", clay);
            var container = box.GetPart<ContainerPart>();
            container.MaxItems = 2;
            Pack.MaxWeight = Pack.GetCarriedWeight() + 2;
            var options = ToolRow(box).WorldMenuOptions;
            var store = options.Single(o => o.Label == "Camp box").Action;
            var carry = options.Single(o => o.Label == "Pack").Action;
            Assert.AreEqual(!room, store.IsDisabled);
            Assert.False(carry.IsDisabled);
            Assert.That(carry.Hint, Does.Contain("2 lb"));
            Assert.True(ChooseRow(room ? store : carry, 11, 10));
            Assert.AreEqual(room ? 0 : 1, Count("SteamCondenser"));
            Assert.AreEqual(room ? 1 : 0, container.Contents.Count(o => o.BlueprintName == "SteamCondenser"));
            Assert.AreEqual(iron > 1, container.Contents.Contains(spike));
            Assert.AreEqual(clay > 1, container.Contents.Contains(raw));
            Assert.AreEqual(2, container.Contents.Count);
        }

        [TestCase("late lock")] [TestCase("late veto")] [TestCase("lost station")] [TestCase("renamed")]
        [TestCase("borrowed")] [TestCase("reserved")] [TestCase("shifted")] [TestCase("full")]
        public void StoredToolStaleOrInterruptedNeverLosesTheInputs(string change)
        {
            var box = Box(); var station = Place("TinkersForge", 10, 11);
            var spike = Stock(box, "IronSpikeComponent", 2);
            var clay = Stock(box, "FireClay", 2);
            var container = box.GetPart<ContainerPart>();
            var row = ToolRow(box).WorldMenuOptions.Single(o => o.Label == "Camp box").Action;
            switch (change)
            {
                case "late lock": Actor.AddPart(new After { Callback = () => container.Locked = true }); break;
                case "late veto": FailAfter(); break;
                case "lost station": Zone.RemoveEntity(station); break;
                case "renamed": box.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Market" }); break;
                case "borrowed": clay.AddPart(new RentalPart()); break;
                case "reserved": box.AddPart(new LocalPorterReservationPart()); break;
                case "shifted": Zone.MoveEntity(box, 9, 10); break;
                case "full": container.MaxItems = container.Contents.Count; break;
            }
            Assert.False(Act(box, row.Command));
            Assert.Zero(Count("SteamCondenser"));
            CollectionAssert.AreEquivalent(new[] { spike, clay }, container.Contents);
            Assert.AreEqual(2, spike.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, clay.GetPart<StackerPart>().StackCount);
        }

        [TestCase("capacity")] [TestCase("spike")] [TestCase("clay")] [TestCase("both full")]
        public void StoredToolRechecksLiveCapacityAndEveryConsumedInput(string change)
        {
            var box = Box();
            var stock = box.GetPart<ContainerPart>();
            Place("TinkersForge", 10, 11);
            int count = change == "both full" ? 2 : 1;
            var spike = Stock(box, "IronSpikeComponent", count);
            var clay = Stock(box, "FireClay", count);
            stock.MaxItems = 2;
            Pack.MaxWeight = Pack.GetCarriedWeight() + (change == "both full" ? 0 : 2);
            var options = ToolRow(box).WorldMenuOptions;
            if (change == "both full")
            {
                Assert.True(options.All(o => o.Action.IsDisabled && o.Action.DisabledReason.Contains("2 lb")
                    && o.Action.DisabledReason.Contains("slot")));
                return;
            }
            var chosen = options.Single(o => o.Label == (change == "capacity" ? "Pack" : "Camp box")).Action;
            Actor.AddPart(new After { Callback = () =>
            {
                if (change == "capacity") Pack.MaxWeight--;
                else stock.Contents.Add(change == "clay" ? clay : spike);
            } });
            Assert.False(Act(box, chosen.Command));
            Assert.Zero(Count("SteamCondenser"));
            CollectionAssert.AreEquivalent(new[] { spike, clay }, stock.Contents);
            Assert.AreEqual(1, stock.Contents.Count(o => o == clay));
            Assert.AreEqual(1, stock.Contents.Count(o => o == spike));
            Assert.AreSame(box, spike.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(box, clay.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase(false)] [TestCase(true)]
        public void ToolSettlementFailureReturnsBothStacksAndLeavesNoLooseDuplicate(bool move)
        {
            var box = Box();
            var stock = box.GetPart<ContainerPart>();
            var another = Place("CampBox", 9, 10).GetPart<ContainerPart>();
            Place("TinkersForge", 10, 11);
            var spike = Stock(box, "IronSpikeComponent");
            var clay = Stock(box, "FireClay", 2);
            var choice = ToolRow(box, "make hearth nozzle").WorldMenuOptions.Single(o => o.Label == "Camp box").Action;
            var transaction = new InventoryTransaction();
            try
            {
                Assert.True(new CavesOfOoo.Core.Inventory.Commands.PerformInventoryActionCommand(box, choice.Command)
                    .Execute(new InventoryContext(Actor, Zone), transaction).Success);
                Assert.IsEmpty(stock.Contents);
                var apply = typeof(InventoryTransaction).GetMethod("ApplyAtCommit",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Action interrupt = () =>
                {
                    var product = stock.Contents.Single();
                    Assert.AreEqual("HearthNozzle", product.BlueprintName);
                    if (move)
                    {
                        Assert.True(stock.RemoveItem(product));
                        Assert.True(another.AddItem(product));
                    }
                    throw new InvalidOperationException("Later settlement failed.");
                };
                apply.Invoke(transaction, new object[] { interrupt, null });
                var failure = Assert.Throws<InvalidOperationException>(() => transaction.Commit());
                Assert.AreEqual("Later settlement failed.", failure.Message);
            }
            finally { transaction.Rollback(); }
            Assert.IsEmpty(another.Contents);
            CollectionAssert.AreEquivalent(new[] { spike, clay }, stock.Contents);
            Assert.AreEqual(2, clay.GetPart<StackerPart>().StackCount);
            Assert.Zero(Count("HearthNozzle"));
        }

        private InventoryAction[] Meals(int x = 9, int y = 10)
            => WorldMenuLayout.Children(Zone.GetCell(x, y), Actor, ToolGroups.Cook, null, false)
                .Where(row => row.Group == ToolGroups.Cook).ToArray();

        [TestCase("Starapple", "RoastedStarapple")]
        [TestCase("Emberwheat", "ToastedEmberwheat")]
        [TestCase("Mushroom", "RoastedMushroom")]
        [TestCase("RawMeat", "CookedMeat")]
        [TestCase("LakePerch", "RoastedLakePerch")]
        [TestCase("CutlassPerch", "RoastedCutlassPerch")]
        [TestCase("Hearthbulb", "RoastedHearthbulb")]
        public void StoredMealReturnsOneUnitToItsBoxWithNoPackRoom(string source, string cooked)
        {
            var box = Box();
            var food = Stock(box, source, 2);
            Place("Campfire", 9);
            var contents = box.GetPart<ContainerPart>().Contents;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var row = CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook);
            Assert.That(row.Display, Does.Contain("cook").And.Contain("east"));
            Assert.That(row.Hint, Does.Contain("1 of 2").And.Contain("box"));
            Assert.AreSame(box, row.Via);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.AreEqual(row.Command, CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook).Command);
            Assert.True(ChooseRow(row, 9, 10));
            Assert.AreEqual(2, contents.Count);
            Assert.AreSame(food, contents[0]);
            Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(cooked, contents[1].BlueprintName);
            Assert.AreSame(box, contents[1].GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, contents[1].GetPart<StackerPart>().StackCount);
            Assert.AreEqual(Pack.MaxWeight, Pack.GetCarriedWeight());
            Assert.Zero(Count(cooked));
            Assert.False(Act(box, row.Command));
        }

        [TestCase("Campfire")]
        [TestCase("CampHearth")]
        [TestCase("FieldCampfire")]
        [TestCase("SpreadCookingCoals")]
        [TestCase("OverturnedCart")]
        [TestCase("Oven")]
        public void StoredMealUsesTheSelectedLiveHeatFromEitherSide(string station)
        {
            var box = Box();
            Stock(box, "LakePerch");
            var fire = Place(station, 9);
            if (station == "OverturnedCart")
                Assert.True(fire.ApplyEffect(new BurningEffect(1f, Actor), Actor, Zone));
            else if (station == "Oven")
            {
                Zone.ZoneID = SettlementSiteDefinitions.StartingVillageZoneId;
                var world = OverworldZoneManager.CreateDetached(Factory, 64, true);
                world.SetActiveZone(Zone);
                SettlementRuntime.ActiveZone = Zone;
                var (x, y, _) = WorldMap.FromZoneID(Zone.ZoneID);
                var siteId = SettlementSiteDefinitions.VillageOvenSiteId;
                world.SettlementManager.GetOrCreateSettlement(Zone.ZoneID, world.WorldMap.GetPOI(x, y))
                    .GetSite(siteId).Stage = RepairStage.StableRepair;
                fire.Properties["SettlementId"] = Zone.ZoneID;
                fire.Properties["SettlementSiteId"] = siteId;
                fire.AddPart(new OvenSitePart { SettlementId = Zone.ZoneID, SiteId = siteId });
            }
            else if (fire.GetPart<CampfirePart>().FiniteCooking)
            {
                fire.GetPart<ThermalPart>().Temperature = 250;
                fire.GetPart<FuelPart>().FuelMass = 2;
            }
            Assert.Contains(fire, CookingService.StationsBeside(Actor, Zone));
            var atBox = CellMenu(11, 10).Single(row => row.Group == ToolGroups.Cook);
            Assert.That(atBox.Hint, Does.Contain("west"));
            Assert.That(CellMenu(9, 10).Single(row => row.Group == ToolGroups.Cook).Via, Is.SameAs(box));
            Assert.True(ChooseRow(atBox, 11, 10));
            Assert.AreEqual("RoastedLakePerch", box.GetPart<ContainerPart>().Contents.Single().BlueprintName);
        }

        [TestCase(1)]
        [TestCase(3)]
        public void StoredMealSeparatesTwoBoxesFromMatchingPackFoodAndHonorsMarks(int carriedCount)
        {
            var box = Box();
            var north = Box();
            Assert.True(Zone.MoveEntity(north, 10, 9));
            var eastFish = Stock(box, "LakePerch", 2);
            var northFish = Stock(north, "LakePerch", 2);
            box.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Pantry" });
            northFish.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Tomorrow" });
            var carried = Carry("LakePerch");
            carried.GetPart<StackerPart>().StackCount = carriedCount;
            Place("Campfire", 9);
            Assert.AreEqual(1, CellMenu(9, 10).Count(row => row.Display == "cook >>"));
            var rows = Meals();
            Assert.AreEqual(3, rows.Length);
            string Words(InventoryAction a) => a.Display + " " + a.WorldMenuAside + " " + a.Hint;
            var fromPack = rows.Single(a => a.Via == carried);
            Assert.That(Words(fromPack), Does.Contain("pack").IgnoreCase);
            Assert.That(fromPack.WorldMenuAside, Does.Contain(carriedCount == 1 ? "x1" : "all 3"));
            Assert.AreEqual(carriedCount > 1, fromPack.Hint.Contains("Separate one"));
            foreach (var stored in rows.Where(a => a.Via != carried))
            {
                Assert.AreEqual("1 of 2", stored.WorldMenuAside);
                StringAssert.DoesNotContain("Separate one", stored.Hint ?? "");
            }
            Assert.That(Words(rows.Single(a => a.Via == north)), Does.Contain("Tomorrow").And.Contain("north"));
            var east = rows.Single(a => a.Via == box);
            Assert.That(Words(east), Does.Contain("Pantry").And.Contain("east"));
            Assert.True(ChooseRow(east, 9, 10));
            Assert.AreEqual(2, northFish.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, eastFish.GetPart<StackerPart>().StackCount);
            Assert.Contains(carried, Pack.Objects);
        }

        [TestCase(1)]
        [TestCase(2)]
        public void StoredMealCountsOnlyTheSlotFreedByTheLastUnit(int count)
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            var raw = Stock(box, "LakePerch", count);
            container.MaxItems = 1;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            Place("Campfire", 9);
            var row = CellMenu(9, 10).Single(r => r.Group == ToolGroups.Cook);
            Assert.AreEqual(count > 1, row.IsDisabled);
            if (count > 1)
            {
                Assert.That(row.DisabledReason, Does.Contain("room"));
                Assert.AreSame(raw, container.Contents.Single());
                Assert.AreEqual(2, raw.GetPart<StackerPart>().StackCount);
                return;
            }
            Assert.True(ChooseRow(row, 9, 10));
            Assert.AreEqual("RoastedLakePerch", container.Contents.Single().BlueprintName);
        }

        [TestCase("lock")]
        [TestCase("move")]
        [TestCase("hidden")]
        [TestCase("reserved")]
        [TestCase("handed over")]
        [TestCase("duplicate")]
        [TestCase("heat")]
        [TestCase("recipe")]
        [TestCase("count")]
        [TestCase("full")]
        public void StoredMealCannotSpendAStaleSelectionOrSwitchFires(string change)
        {
            var box = Box();
            var raw = Stock(box, "LakePerch", 2);
            var fire = Place("CampHearth", 9);
            fire.GetPart<ThermalPart>().Temperature = 250;
            fire.GetPart<FuelPart>().FuelMass = 2;
            Place("Campfire", 10, 11);
            var row = CellMenu(9, 10).Single(r => r.Group == ToolGroups.Cook);
            var storage = box.GetPart<ContainerPart>();
            switch (change)
            {
                case "lock": storage.Locked = true; break;
                case "move": Assert.True(Zone.MoveEntity(box, 14, 10)); break;
                case "hidden": Zone.GetEntityCell(box).IsVisible = false; break;
                case "reserved": raw.AddPart(new LocalPorterReservationPart()); break;
                case "handed over": box.GetPart<InstallationMarkerPart>().Origin = "Town"; break;
                case "duplicate": Place("CampBox", 14, 11).GetPart<ContainerPart>().Contents.Add(raw); break;
                case "heat": fire.GetPart<FuelPart>().FuelMass = 0; break;
                case "recipe": raw.GetPart<CookablePart>().Into = "CookedMeat"; break;
                case "count": raw.GetPart<StackerPart>().StackCount = 3; break;
                case "full": storage.MaxItems = 1; break;
            }
            Assert.False(ChooseRow(row, 9, 10));
            Assert.AreSame(raw, storage.Contents.Single());
            Assert.AreEqual(change == "count" ? 3 : 2, raw.GetPart<StackerPart>().StackCount);
            if (change != "count" && change != "recipe" && change != "full")
                Assert.False(CellMenu(9, 10).Any(a => a.Group == ToolGroups.Cook));
        }

        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        public void StoredMealRollsBackOnlyItsOwnChanges(int count, bool loseHeat)
        {
            var box = Box();
            var raw = Stock(box, "LakePerch", count);
            var fire = Place("FieldCampfire", 9);
            fire.GetPart<ThermalPart>().Temperature = 250;
            fire.GetPart<FuelPart>().FuelMass = 2;
            var action = CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook);
            if (loseHeat) Actor.AddPart(new After { Callback = () => fire.GetPart<FuelPart>().FuelMass = 0 });
            else FailAfter();
            Assert.False(ChooseRow(action, 9, 10));
            Assert.AreSame(raw, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(count, raw.GetPart<StackerPart>().StackCount);
            Assert.AreSame(box, raw.GetPart<PhysicsPart>().InInventory);
            if (loseHeat) Assert.Zero(fire.GetPart<FuelPart>().FuelMass);
        }

        [Test]
        public void StoredMealFromChestIsVisibleWithOtherToolsAndNamesEachHeatSource()
        {
            var box = Box();
            Stock(box, "LakePerch", 2);
            Flask();
            Place("Campfire", 9);
            var north = Place("Campfire", 10, 9);
            var cell = Zone.GetEntityCell(box);
            var top = WorldMenuLayout.Target(box, cell, Actor);
            Assert.That(top.Any(a => a.Display == "cook >>"), Is.True, string.Join(", ", top.Select(a => a.Display)));
            var rows = Meals(11);
            Assert.AreEqual(2, rows.Length);
            Assert.That(rows.Any(a => a.Display.Contains("west")));
            var choice = rows.Single(a => a.Display.Contains("north"));
            Zone.RemoveEntity(north);
            Assert.False(ChooseRow(choice, 11, 10));
            Assert.That(box.GetPart<ContainerPart>().Contents.Single().GetPart<StackerPart>().StackCount, Is.EqualTo(2));
            var single = WorldMenuLayout.Target(box, cell, Actor).Single(a => a.Group == ToolGroups.Cook);
            Assert.True(ChooseRow(single, 11, 10));
        }

        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(1, true)]
        [TestCase(2, true)]
        public void StoredMealIndependentMoveRetractsOnlyTheCookedUnit(int count, bool occupied)
        {
            var box = Box();
            var other = Place("CampBox", 10, 11);
            var target = other.GetPart<ContainerPart>();
            var priorServing = occupied ? Stock(other, "RoastedLakePerch", 2) : null;
            var raw = Stock(box, "LakePerch", count);
            Place("Campfire", 9);
            var storage = box.GetPart<ContainerPart>();
            var choice = CellMenu(9, 10).Single(row => row.Group == ToolGroups.Cook);
            bool moved = false;
            Actor.AddPart(new After { Callback = () =>
            {
                var cooked = storage.Contents.Single(item => item.BlueprintName == "RoastedLakePerch");
                moved = storage.RemoveItem(cooked) && target.AddItem(cooked);
            }});
            Assert.False(ChooseRow(choice, 9, 10));
            Assert.True(moved);
            if (occupied)
            {
                Assert.AreSame(priorServing, target.Contents.Single());
                Assert.AreEqual(2, priorServing.GetPart<StackerPart>().StackCount);
            }
            else Assert.IsEmpty(target.Contents);
            Assert.AreSame(raw, storage.Contents.Single());
            Assert.AreEqual(count, raw.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void StoredMealRejectsReplacementMarkAndLeavesUnchosenFoodUntouched()
        {
            var box = Box();
            var raw = Stock(box, "LakePerch", 2);
            var carried = Carry("LakePerch");
            Place("Campfire", 9);
            var old = Meals().Single(r => r.Via == box);
            raw.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Market" });
            Assert.False(ChooseRow(old, 9, 10));
            var packRow = Meals().Single(r => r.Via == carried);
            Assert.True(ChooseRow(packRow, 9, 10));
            Assert.AreEqual(1, Count("RoastedLakePerch"));
            Assert.AreSame(raw, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(2, raw.GetPart<StackerPart>().StackCount);
        }

        [TestCase("Starapple", "RoastedStarapple")]
        [TestCase("Emberwheat", "ToastedEmberwheat")]
        [TestCase("Mushroom", "RoastedMushroom")]
        [TestCase("RawMeat", "CookedMeat")]
        [TestCase("LakePerch", "RoastedLakePerch")]
        [TestCase("CutlassPerch", "RoastedCutlassPerch")]
        [TestCase("Hearthbulb", "RoastedHearthbulb")]
        public void StoredMealFillsMatchingFoodEvenInAFullBox(string source, string result)
        {
            var box = Box();
            var storage = box.GetPart<ContainerPart>();
            var food = Stock(box, source, 3);
            var previous = Stock(box, result, 2);
            Place("Campfire", 9);
            storage.MaxItems = 2;
            Pack.MaxWeight = Pack.GetCarriedWeight();
            var row = CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook);
            Assert.False(row.IsDisabled);
            Assert.True(ChooseRow(row, 9, 10));
            Assert.AreEqual(2, storage.Contents.Count);
            Assert.AreEqual(3, previous.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, food.GetPart<StackerPart>().StackCount);
            Assert.True(ChooseRow(CellMenu(11, 10).Single(a => a.Group == ToolGroups.Cook), 11, 10));
            Assert.AreEqual(4, previous.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, food.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void StoredMealRollbackKeepsOtherServingsAndNeverMergesLabeledFood()
        {
            var box = Box();
            var storage = box.GetPart<ContainerPart>();
            var raw = Stock(box, "LakePerch", 2);
            var previous = Stock(box, "RoastedLakePerch", 2);
            Place("Campfire", 9);
            bool sawMerge = false;
            Actor.AddPart(new After { Callback = () =>
            {
                var stack = previous.GetPart<StackerPart>();
                sawMerge = stack.StackCount == 3;
                stack.StackCount++;
                storage.Locked = true;
            }});
            Assert.False(ChooseRow(CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook), 9, 10));
            Assert.True(sawMerge);
            Assert.AreEqual(3, previous.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, raw.GetPart<StackerPart>().StackCount);
            storage.Locked = false;
            storage.MaxItems = 2;
            previous.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Mine" });
            Assert.True(CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook).IsDisabled);
        }

        [TestCase("loan")]
        [TestCase("cargo")]
        [TestCase("harvest")]
        [TestCase("owner")]
        [TestCase("pack basket")]
        [TestCase("box loan")]
        public void StoredMealDoesNotOfferOrSpendPrivateOrUncertainFood(string claim)
        {
            var box = Box();
            var raw = Stock(box, "LakePerch", 2);
            Place("Campfire", 9);
            var before = CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook);
            switch (claim)
            {
                case "loan": raw.AddPart(new RentalPart()); break;
                case "cargo": raw.Properties[CavesOfOoo.Concerns.ConcernItems.CargoProperty] = "consignment"; break;
                case "harvest": raw.AddPart(new ReserveYieldPart()); break;
                case "owner": raw.Properties["OwnerID"] = "someone"; break;
                case "pack basket":
                    var other = Carry("CampBox");
                    other.GetPart<ContainerPart>().Contents.Add(raw);
                    break;
                case "box loan": box.AddPart(new RentalPart()); break;
            }
            Assert.False(CellMenu(9, 10).Any(a => a.Group == ToolGroups.Cook));
            Assert.False(ChooseRow(before, 9, 10));
            Assert.AreSame(raw, box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreEqual(2, raw.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void StoredMealSkipsTheReservedStackBeforeAMatchingOne()
        {
            var box = Box();
            var storage = box.GetPart<ContainerPart>();
            Stock(box, "LakePerch", 2);
            var first = Stock(box, "RoastedLakePerch", 3);
            first.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, Text = "Other" });
            var next = Stock(box, "RoastedLakePerch", 2);
            first.RemovePart(first.GetPart<StorageLabelPart>());
            first.AddPart(new LocalPorterReservationPart());
            storage.MaxItems = storage.Contents.Count;
            Place("Campfire", 9);
            Assert.True(ChooseRow(CellMenu(9, 10).Single(a => a.Group == ToolGroups.Cook), 9, 10));
            Assert.AreEqual(3, first.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(3, next.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(3, storage.Contents.Count);
        }

        private static bool IsBoxScreeningRow(InventoryAction row) => !row.IsDisabled
            && row.Command?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && row.Display?.IndexOf("screen", StringComparison.OrdinalIgnoreCase) >= 0;

        private static bool IsKeepBoxGritRow(InventoryAction row) => !row.IsDisabled
            && row.Command?.StartsWith(Prefix, StringComparison.Ordinal) == true
            && row.Display?.StartsWith("sieve", StringComparison.OrdinalIgnoreCase) == true
            && row.Display.IndexOf("leave grit in box", StringComparison.OrdinalIgnoreCase) >= 0;

        InventoryAction KeepBoxGritChoice()
        {
            var choices = CellMenu(11, 10).Where(IsKeepBoxGritRow).ToArray();
            Assert.That(choices, Has.Length.EqualTo(1), "An installed box can keep the coarse fraction while the pack takes clay.");
            return choices[0];
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KeepBoxGritRollbackDropsTheExactPacketWhenItsOriginalSlotCannotBeRestored(bool replaceList)
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            container.MaxItems = 2;
            var resident = Stock(box, "CoarseGrit", 2);
            var packet = Stock(box, "DryClaySpoil");
            var cell = Zone.GetEntityCell(box);
            var originalList = container.Contents;
            Carry("HandSieve");
            var row = KeepBoxGritChoice();
            Actor.AddPart(new After { Callback = () =>
            {
                container.Locked = true;
                if (replaceList) container.Contents = originalList.ToList();
                else container.MaxItems = 1;
            } });

            Assert.False(Act(box, row.Command));
            Assert.True(container.Locked);
            Assert.That(ReferenceEquals(container.Contents, originalList), Is.EqualTo(!replaceList));
            Assert.That(container.Contents.Single(), Is.SameAs(resident));
            Assert.AreEqual(2, resident.GetPart<StackerPart>().StackCount);
            Assert.That(Zone.GetEntityCell(packet), Is.SameAs(cell));
            Assert.That(packet.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.Zero(Count("FireClay"));
        }

        [Test]
        public void KeepBoxGritReplacesOnePacketInAFullBoxWithTwoPoundsOfPackRoom()
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            container.MaxItems = 1;
            var packet = Stock(box, "DryClaySpoil");
            var sieve = Carry("HandSieve");
            int weight = Pack.GetCarriedWeight();
            int turn = Clock.TickCount;
            Pack.MaxWeight = weight + 1;
            Assert.False(CellMenu(11, 10).Any(IsKeepBoxGritRow));
            Assert.That(container.Contents.Single(), Is.SameAs(packet));
            Assert.AreEqual(turn, Clock.TickCount);

            Pack.MaxWeight = weight + 3;
            var menu = CellMenu(11, 10);
            var split = KeepBoxGritChoice();
            var allToPack = menu.Single(IsBoxScreeningRow);
            Assert.That(split.Command, Is.Not.EqualTo(allToPack.Command));
            Assert.That(split.Display, Does.Not.Contain("screen").IgnoreCase);
            Assert.That(split.Time, Is.EqualTo(ActionTime.OneAction));

            Pack.MaxWeight = weight + 2;
            Assert.False(Act(box, allToPack.Command));
            Assert.False(CellMenu(11, 10).Any(IsBoxScreeningRow));
            Assert.True(ChooseRow(KeepBoxGritChoice(), 11, 10));
            Assert.That(MessageLog.GetRecent(3), Does.Contain("You pack 2 fire clay. You leave 1 coarse grit in the box."));
            var grit = container.Contents.Single();
            Assert.AreEqual("CoarseGrit", grit.BlueprintName);
            Assert.That(grit.ID, Is.Not.EqualTo(packet.ID));
            Assert.That(grit.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.AreEqual(1, grit.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, InventoryPart.GetItemWeight(grit));
            Assert.That(packet.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.AreEqual(2, Count("FireClay"));
            Assert.Zero(Count("CoarseGrit"));
            Assert.AreEqual(weight + 2, Pack.GetCarriedWeight());
            Assert.That(Pack.Objects, Does.Contain(sieve));
            Assert.False(Act(box, split.Command));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KeepBoxGritMergesOnlyWithACompatibleExistingBoxStack(bool labelled)
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            container.MaxItems = 2;
            var existing = Stock(box, "CoarseGrit", 2);
            var packet = Stock(box, "DryClaySpoil");
            StorageLabelPart label = null;
            if (labelled)
            {
                label = new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "step repairs" };
                existing.AddPart(label);
            }
            Carry("HandSieve");
            Pack.MaxWeight = Pack.GetCarriedWeight() + 2;

            Assert.True(ChooseRow(KeepBoxGritChoice(), 11, 10));
            Assert.That(container.Contents.Contains(packet), Is.False);
            Assert.That(container.Contents, Does.Contain(existing));
            Assert.That(existing.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.AreEqual(labelled ? 2 : 3, existing.GetPart<StackerPart>().StackCount);
            if (labelled)
            {
                var fresh = container.Contents.Single(item => item != existing);
                Assert.AreEqual("CoarseGrit", fresh.BlueprintName);
                Assert.That(fresh.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
                Assert.AreEqual(1, fresh.GetPart<StackerPart>().StackCount);
                Assert.IsNull(fresh.GetPart<StorageLabelPart>());
                Assert.That(existing.GetPart<StorageLabelPart>(), Is.SameAs(label));
                Assert.AreEqual("step repairs", label.Text);
                Assert.AreEqual(2, label.ColorIndex);
            }
            else Assert.That(container.Contents.Single(), Is.SameAs(existing));
            Assert.AreEqual(2, Count("FireClay"));
            Assert.Zero(Count("CoarseGrit"));
        }

        [TestCase("lock")]
        [TestCase("lock after merge")]
        [TestCase("changed grit")]
        [TestCase("moved grit")]
        public void KeepBoxGritRollbackRefundsThePacketOnlyAfterRetractingItsOutputs(string change)
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            bool merging = change == "lock after merge";
            bool locking = change == "lock" || merging;
            container.MaxItems = merging ? 2 : 1;
            var resident = merging ? Stock(box, "CoarseGrit", 2) : null;
            var packet = Stock(box, "DryClaySpoil");
            var sieve = Carry("HandSieve");
            int weight = Pack.GetCarriedWeight();
            Pack.MaxWeight = weight + 2;
            var row = KeepBoxGritChoice();
            var tx = new InventoryTransaction();
            var action = GameEvent.New("InventoryAction");
            var drop = Zone.GetCell(10, 12);
            Entity grit = null;
            try
            {
                action.SetParameter("Actor", (object)Actor);
                action.SetParameter("Zone", (object)Zone);
                action.SetParameter("Command", row.Command);
                action.SetParameter("InventoryTransaction", (object)tx);
                box.FireEvent(action);
                Assert.True(action.Handled);
                Assert.AreEqual(2, Count("FireClay"));
                Assert.That(packet.GetPart<PhysicsPart>().InInventory, Is.Null);
                grit = container.Contents.Single();
                Assert.AreEqual("CoarseGrit", grit.BlueprintName);
                Assert.AreEqual(merging ? 3 : 1, grit.GetPart<StackerPart>().StackCount);
                if (merging) Assert.That(grit, Is.SameAs(resident));

                if (locking) container.Locked = true;
                else if (change == "changed grit") grit.GetPart<PhysicsPart>().Weight = 2;
                else
                {
                    Assert.True(container.RemoveItem(grit));
                    Assert.True(Zone.AddEntity(grit, drop.X, drop.Y));
                }
                Assert.Throws<InvalidOperationException>(tx.Commit);
                Assert.False(tx.ActionCommitted);
            }
            finally
            {
                action.Release();
                tx.Rollback();
            }

            Assert.True(tx.IsRolledBack);
            Assert.AreEqual(locking, container.IsLocked);
            Assert.Zero(Count("FireClay"));
            Assert.AreEqual(weight, Pack.GetCarriedWeight());
            Assert.That(Pack.Objects, Does.Contain(sieve));
            if (locking)
            {
                Assert.That(container.Contents, Does.Contain(packet));
                Assert.That(packet.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
                Assert.AreEqual(1, packet.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(merging ? 2 : 1, container.Contents.Count);
                if (merging)
                {
                    Assert.That(container.Contents, Does.Contain(resident));
                    Assert.That(resident.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
                    Assert.AreEqual(2, resident.GetPart<StackerPart>().StackCount);
                }
                else Assert.That(grit.GetPart<PhysicsPart>().InInventory, Is.Null);
            }
            else
            {
                Assert.That(container.Contents.Contains(packet), Is.False);
                Assert.That(packet.GetPart<PhysicsPart>().InInventory, Is.Null);
                Assert.That(Zone.GetEntityCell(packet), Is.Null);
                Assert.Zero(Count("DryClaySpoil"));
                if (change == "changed grit")
                {
                    Assert.That(container.Contents.Single(), Is.SameAs(grit));
                    Assert.That(grit.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
                    Assert.AreEqual(2, grit.GetPart<PhysicsPart>().Weight);
                }
                else
                {
                    Assert.That(container.Contents, Is.Empty);
                    Assert.That(Zone.GetEntityCell(grit), Is.SameAs(drop));
                    Assert.That(grit.GetPart<PhysicsPart>().InInventory, Is.Null);
                }
                Assert.AreEqual(1, grit.GetPart<StackerPart>().StackCount);
            }
        }

        [Test]
        public void InstalledBoxScreensOnlyItsExactStoredPacketAndRetainsTheHeldSieve()
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil", 2);
            var carried = Carry("DryClaySpoil");
            var sieve = Carry("HandSieve");
            int weight = Pack.GetCarriedWeight();
            int turn = Clock.TickCount;
            var row = CellMenu(11, 10).Single(IsBoxScreeningRow);
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            UseGuides.SectionText(box, Zone, Zone.GetEntityCell(box), Actor);
            Assert.That(CellMenu(11, 10).Single(IsBoxScreeningRow).Command, Is.EqualTo(row.Command));
            Assert.That(Clock.TickCount, Is.EqualTo(turn));

            Assert.That(ChooseRow(row, 11, 10), Is.True);
            Assert.That(Act(box, row.Command), Is.False, "An already spent quote cannot screen a second stored batch.");
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(Pack.Objects.Single(e => e.BlueprintName == "DryClaySpoil"), Is.SameAs(carried));
            Assert.That(carried.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Pack.Objects.Contains(sieve), Is.True);
            Assert.That(Count("FireClay"), Is.EqualTo(2));
            Assert.That(Count("CoarseGrit"), Is.EqualTo(1));
            Assert.That(Pack.Objects.Single(e => e.BlueprintName == "CoarseGrit").GetPart<PhysicsPart>().InInventory, Is.SameAs(Actor));
            Assert.That(Zone.GetReadOnlyEntities().Any(e => e.BlueprintName == "FireClay" || e.BlueprintName == "CoarseGrit"), Is.False);
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(weight + 3));
        }

        [Test]
        public void AnInstalledBoxCanSupplyBothTheSieveAndThePacket()
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            var sieve = Factory.CreateEntity("HandSieve");
            Assert.True(container.AddItem(sieve));
            Stock(box, "DryClaySpoil");
            var row = KeepBoxGritChoice();
            Assert.That(row.Hint, Does.Contain("sieve stays in the box"));
            Assert.True(ChooseRow(row, 11, 10));
            Assert.That(Count("FireClay"), Is.EqualTo(2));
            Assert.That(Count("HandSieve"), Is.Zero);
            Assert.That(container.Contents, Does.Contain(sieve));
            Assert.That(sieve.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(container.Contents.Select(item => item.BlueprintName),
                Is.EquivalentTo(new[] { "HandSieve", "CoarseGrit" }));
        }

        [Test]
        public void AStoredSaltPacketShowsOutputAndLossBeforeItIsOpened()
        {
            var box = Box();
            Assert.True(box.GetPart<ContainerPart>().AddItem(Factory.CreateEntity("HandSieve")));
            Stock(box, "QuarrySweepings");
            var row = CellMenu(11, 10).Single(IsBoxScreeningRow);
            Assert.That(row.Display, Is.EqualTo("screen salt-bearing quarry sweepings from box"));
            Assert.That(row.Hint, Does.Contain("1 pale-salt + 2 silver sand").And.Contain("2 lb").And.Contain("sieve stays in the box"));
        }

        [TestCase("removed")]
        [TestCase("reserved")]
        [TestCase("locked")]
        [TestCase("box-reserved")]
        public void TheStoredSieveMustStillBeAvailableWhenThePlayerStartsWork(string change)
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            var sieve = Factory.CreateEntity("HandSieve");
            Assert.True(container.AddItem(sieve));
            var packet = Stock(box, "DryClaySpoil");
            var command = KeepBoxGritChoice().Command;
            if (change == "removed") Assert.True(container.RemoveItem(sieve));
            if (change == "reserved") sieve.AddPart(new LocalPorterReservationPart());
            if (change == "locked") container.Locked = true;
            if (change == "box-reserved") box.AddPart(new LocalPorterReservationPart());
            int tick = Clock.TickCount;
            Assert.False(Act(box, command));
            Assert.False(CellMenu(11, 10).Any(IsBoxScreeningRow));
            Assert.That(container.Contents, Does.Contain(packet));
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Clock.TickCount, Is.EqualTo(tick));
        }

        [Test]
        public void ABoxSieveIsOnlyAvailableForWorkInsideThatBox()
        {
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            Assert.True(container.AddItem(Factory.CreateEntity("HandSieve")));
            var carriedPacket = Carry("DryClaySpoil");
            Assert.False(Actions(carriedPacket).Any(row => !row.IsDisabled
                && row.Command?.StartsWith("MaterialProcess|screen_size_grades|", StringComparison.Ordinal) == true));
            Stock(box, "DryClaySpoil");
            Assert.True(CellMenu(11, 10).Any(IsBoxScreeningRow));
            box.GetPart<InstallationMarkerPart>().Origin = "Generated";
            Assert.False(CellMenu(11, 10).Any(IsBoxScreeningRow));
            Assert.That(Count("DryClaySpoil"), Is.EqualTo(1));
        }

        [Test]
        public void CarriedScreeningDoesNotUseSpoilInTheNearbyBox()
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            var carried = Carry("DryClaySpoil");
            var sieve = Carry("HandSieve");
            int weight = Pack.GetCarriedWeight();
            string action = Choice(carried, "MaterialProcess|screen_size_grades|");

            Assert.That(Act(carried, action), Is.True);
            Assert.That(box.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Pack.Objects.Contains(carried), Is.False);
            Assert.That(Pack.Objects.Contains(sieve), Is.True);
            Assert.That(Count("FireClay"), Is.EqualTo(2));
            Assert.That(Count("CoarseGrit"), Is.EqualTo(1));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(weight));
        }

        [TestCase("sealed")]
        [TestCase("nested")]
        [TestCase("offsite")]
        public void PreviouslyQuotedBoxScreeningCannotReachSealedNestedOrDistantStock(string change)
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            var sieve = Carry("HandSieve");
            var container = box.GetPart<ContainerPart>();
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            int turn = Clock.TickCount;
            var actualOwner = box;
            if (change == "sealed") container.Locked = true;
            if (change == "nested")
            {
                actualOwner = Factory.CreateEntity("WovenBasket");
                Assert.That(container.RemoveItem(stored), Is.True);
                Assert.That(actualOwner.GetPart<ContainerPart>().AddItem(stored), Is.True);
                Assert.That(container.AddItem(actualOwner), Is.True);
            }
            if (change == "offsite") Assert.That(Zone.MoveEntity(Actor, 20, 10), Is.True);

            Assert.That(Act(box, action), Is.False);
            Assert.That(Actions(box).Any(IsBoxScreeningRow), Is.False);
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.SameAs(actualOwner));
            Assert.That(actualOwner.GetPart<ContainerPart>().Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count("CoarseGrit"), Is.Zero);
            Assert.That(Pack.Objects.Contains(sieve), Is.True);
            Assert.That(Clock.TickCount, Is.EqualTo(turn));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void ScreeningFromStoredStockNeedsThreePoundsOfFreeSpace(int insufficientSpace)
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            var sieve = Carry("HandSieve");
            var container = box.GetPart<ContainerPart>();
            int weight = Pack.GetCarriedWeight();
            Pack.MaxWeight = weight + 3;
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            Pack.MaxWeight = weight + insufficientSpace;

            Assert.That(Act(box, action), Is.False);
            Assert.That(container.Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count("CoarseGrit"), Is.Zero);
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(weight));

            Pack.MaxWeight = weight + 3;
            Assert.That(Act(box, Actions(box).Single(IsBoxScreeningRow).Command), Is.True);
            Assert.That(container.Contents, Is.Empty);
            Assert.That(Pack.Objects.Contains(sieve), Is.True);
            Assert.That(Count("FireClay"), Is.EqualTo(2));
            Assert.That(Count("CoarseGrit"), Is.EqualTo(1));
            Assert.That(Pack.GetCarriedWeight(), Is.EqualTo(Pack.MaxWeight));
        }

        [Test]
        public void FatalInterruptionReturnsTheExactPacketToTheIntactBoxAndLeavesOrdinaryDeathDrops()
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            var tool = Carry("HandSieve");
            var dagger = Pack.Objects.Single(e => e.BlueprintName == "Dagger");
            var container = box.GetPart<ContainerPart>();
            var drop = Zone.GetEntityCell(Actor);
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            bool sawProvisionalWork = false;
            Actor.AddPart(new After { Callback = () =>
            {
                sawProvisionalWork = !container.Contents.Contains(stored) && Count("FireClay") == 2 && Count("CoarseGrit") == 1;
                Actor.GetStat("Hitpoints").BaseValue = 0;
                CombatSystem.HandleDeath(Actor, null, Zone);
            } });

            Assert.That(Act(box, action), Is.False);
            Assert.That(sawProvisionalWork, Is.True);
            Assert.That(CombatSystem.IsDeathHandled(Actor), Is.True);
            Assert.That(container.Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Zone.GetEntityCell(dagger), Is.SameAs(drop));
            Assert.That(Zone.GetEntityCell(tool), Is.SameAs(drop));
            Assert.That(Pack.Objects.Contains(dagger) || Pack.Objects.Contains(tool), Is.False);
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count("CoarseGrit"), Is.Zero);
        }

        [Test]
        public void BrokenBoxSpillsTheExactLastPacketWithoutRestoringTheBoxOrProducts()
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            var unrelated = Stock(box, "KnotflaxCord");
            var tool = Carry("HandSieve");
            var container = box.GetPart<ContainerPart>();
            var boxCell = Zone.GetEntityCell(box);
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            var verdict = DestroyVerdict.NoTarget;
            bool sawProvisionalWork = false;
            Actor.AddPart(new After { Callback = () =>
            {
                sawProvisionalWork = !container.Contents.Contains(stored) && Count("FireClay") == 2 && Count("CoarseGrit") == 1;
                verdict = DestructionSystem.Destroy(box, null, Zone, "screening-interruption");
            } });

            Assert.That(Act(box, action), Is.False);
            Assert.That(sawProvisionalWork, Is.True);
            Assert.That(verdict, Is.EqualTo(DestroyVerdict.Destroyed));
            Assert.That(Zone.GetEntityCell(box), Is.Null);
            Assert.That(container.Contents, Is.Empty);
            Assert.That(Zone.GetEntityCell(stored), Is.SameAs(boxCell));
            Assert.That(Zone.GetEntityCell(unrelated), Is.SameAs(boxCell));
            Assert.That(boxCell.Objects.Single(e => e.BlueprintName == "DryClaySpoil"), Is.SameAs(stored));
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(stored.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Pack.Objects.Contains(tool), Is.True);
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count("CoarseGrit"), Is.Zero);
        }

        [Test]
        public void ChangedScreenedRecipientKeepsItsNewCustodyWithoutReturningTheStoredPacket()
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            var sieve = Carry("HandSieve");
            var oldClay = Carry("FireClay");
            Assert.True(ConnectedSpreadProgress.BindClay(oldClay, Guid.NewGuid().ToString("N"), 0));
            var cell = Zone.GetCell(10, 12);
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            Actor.AddPart(new After { Callback = () =>
            {
                Assert.That(oldClay.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
                Assert.True(Pack.RemoveObject(oldClay));
                Assert.True(Zone.AddEntity(oldClay, cell.X, cell.Y));
                oldClay.GetPart<PhysicsPart>().Weight = 2;
            } });

            Assert.That(Act(box, action), Is.False);
            Assert.That(box.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.That(Zone.GetEntityCell(stored), Is.Null);
            Assert.That(Zone.GetEntityCell(oldClay), Is.SameAs(cell));
            Assert.That(oldClay.GetPart<StackerPart>().StackCount, Is.EqualTo(3));
            Assert.That(oldClay.GetPart<ConnectedClayOriginPart>().Units, Is.EqualTo(1));
            Assert.That(Count("CoarseGrit"), Is.Zero);
            Assert.That(Pack.Objects.Contains(sieve), Is.True);
        }

        [TestCase("same-box-entry")]
        [TestCase("replacement-box-entry")]
        [TestCase("replacement-pack-entry")]
        [TestCase("replacement-box-container")]
        public void LateReappearanceOfPaidPacketRejectsOutputsWithoutAddingAnAlias(string change)
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            Carry("HandSieve");
            var container = box.GetPart<ContainerPart>();
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            var replacement = change == "same-box-entry" ? stored : Factory.CreateEntity("DryClaySpoil");
            replacement.ID = stored.ID;
            var current = change == "replacement-box-container" ? new ContainerPart() : container;
            var destination = change == "replacement-pack-entry" ? Pack.Objects : current.Contents;
            Actor.AddPart(new After { Callback = () =>
            {
                Assert.That(container.Contents, Is.Empty);
                Assert.That(Count("FireClay"), Is.EqualTo(2));
                if (current != container)
                {
                    box.RemovePart(container);
                    box.AddPart(current);
                }
                destination.Add(replacement);
            } });

            Assert.That(Act(box, action), Is.False);
            Assert.That(Count("FireClay"), Is.Zero);
            Assert.That(Count("CoarseGrit"), Is.Zero);
            Assert.That(destination.Single(e => e.ID == stored.ID), Is.SameAs(replacement));
            Assert.That(Pack.Objects.Concat(current.Contents).Count(e => e.ID == stored.ID), Is.EqualTo(1));
            Assert.That(Zone.GetReadOnlyEntities().Any(e => e.ID == stored.ID), Is.False);
        }

        [Test]
        public void InventoryReplacementStillReturnsThePaidPacketToAnIntactBox()
        {
            var box = Box();
            var stored = Stock(box, "DryClaySpoil");
            Carry("HandSieve");
            var oldPack = Pack;
            var container = box.GetPart<ContainerPart>();
            var action = Actions(box).Single(IsBoxScreeningRow).Command;
            Actor.AddPart(new After { Callback = () =>
            {
                Assert.That(container.Contents, Is.Empty);
                Assert.That(Count("FireClay"), Is.EqualTo(2));
                Actor.RemovePart(oldPack);
            } });

            Assert.That(Act(box, action), Is.False);
            Assert.That(Actor.GetPart<InventoryPart>(), Is.Null);
            Assert.That(container.Contents.Single(), Is.SameAs(stored));
            Assert.That(stored.GetPart<PhysicsPart>().InInventory, Is.SameAs(box));
            Assert.That(oldPack.Objects.Any(e => e.BlueprintName == "FireClay" || e.BlueprintName == "CoarseGrit"), Is.False);
        }

        [Test] public void SelectedOwnBoxProvidesDirectMaterialsWithoutCarryingThem()
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut",3);int tick=Clock.TickCount;
            string action=Choice(box,Prefix);Assert.AreEqual(tick,Clock.TickCount);
            Assert.True(Act(box,action));Assert.AreEqual(2,input.GetPart<StackerPart>().StackCount);
            Assert.AreSame(box,input.GetPart<PhysicsPart>().InInventory);Assert.False(Pack.Objects.Contains(input));
            Assert.AreEqual(1,Count("LeatherBindingComponent"));Assert.False(Act(box,action));
        }
        [Test] public void WorldRowDeclaresThePaidNativeCommandDispatch()
        {
            var box=Box();Stock(box,"CuredLeatherOffcut");
            var row=CellMenu(11,10).Single(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal));
            Assert.AreEqual(ActionTime.OneAction,row.Time,"The actual C-menu must route through the transaction-owning declared-action dispatcher.");
        }
        [Test] public void BoxInstructionsDescribeDirectStockWithoutReplacingItsOpenQuote()
        {
            var box=Box();Stock(box,"CuredLeatherOffcut");string command=Choice(box,Prefix);
            for(int i=0;i<3;i++)StringAssert.Contains("direct contents",UseGuides.SectionText(box,Zone,Zone.GetEntityCell(box),Actor));
            Assert.True(Act(box,command));Assert.AreEqual(1,Count("LeatherBindingComponent"));
        }
        [Test] public void RegatherForWorldDetailsRetainsOnlyAnUnchangedQuote()
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut",2);string command=Choice(box,Prefix);
            Assert.AreEqual(command,Choice(box,Prefix),"F1 compares the highlighted action with freshly gathered rows.");
            input.GetPart<StackerPart>().StackCount=3;string changed=Choice(box,Prefix);
            Assert.AreNotEqual(command,changed);Assert.False(Act(box,command));Assert.True(Act(box,changed));Assert.AreEqual(2,input.GetPart<StackerPart>().StackCount);
        }
        [TestCase("tool")] [TestCase("extra")] [TestCase("permission")] [TestCase("box")]
        public void RegatherNeverRetainsALostRequirement(string change)
        {
            var box=Box();var cord=Stock(box,"KnotflaxCord");var binding=Stock(box,"LeatherBindingComponent");string command=Choice(box,Prefix);
            if(change=="tool")Pack.RemoveObject(Pack.Objects.Single(e=>e.BlueprintName=="Dagger"));
            if(change=="extra")box.GetPart<ContainerPart>().RemoveItem(binding);
            if(change=="permission")cord.GetPart<PreparationRecipePart>().RecipeIds="";
            if(change=="box")box.GetPart<InstallationMarkerPart>().Origin="Generated";
            Assert.False(Actions(box).Any(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal)));Assert.False(Act(box,command));Assert.AreEqual(0,Count("GuardLashingComponent"));
        }
        [Test] public void ExtraInputsComeFromThatSameBoxOnly()
        {
            var box=Box();Stock(box,"KnotflaxCord");Carry("LeatherBindingComponent");
            Assert.False(Actions(box).Any(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal)));
            Pack.RemoveObject(Pack.Objects.Single(e=>e.BlueprintName=="LeatherBindingComponent"));Stock(box,"LeatherBindingComponent");
            Assert.True(Act(box,Choice(box,Prefix)));Assert.AreEqual(1,Count("GuardLashingComponent"));Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
        }

        [TestCase("make steam condenser", "SteamCondenser", 1, 3, false)]
        [TestCase("make hearth nozzle", "HearthNozzle", 2, 2, false)]
        [TestCase("make hearth nozzle", "HearthNozzle", 2, 3, true)]
        [TestCase("make hearth nozzle", "HearthNozzle", 2, 2, true)]
        public void OwnBoxForgePaymentSpendsAndRestoresTheExactClayUnits(
            string label, string result, int quantity, int initialCount, bool interrupted)
        {
            Place("TinkersForge", 10, 11);
            var box = Box();
            var container = box.GetPart<ContainerPart>();
            var spike = Stock(box, "IronSpikeComponent");
            var clay = Stock(box, "FireClay");
            string key = Guid.NewGuid().ToString("N");
            Assert.True(ConnectedSpreadProgress.BindClay(clay, key, 0));
            var origin = clay.GetPart<ConnectedClayOriginPart>();
            var stack = clay.GetPart<StackerPart>();
            stack.StackCount = initialCount;
            origin.Units = 3;
            var packClay = Carry("FireClay");
            Assert.That(Count("FireClay"), Is.EqualTo(1));

            string action = Choice(box, Prefix, a => a.Display.StartsWith(label, StringComparison.Ordinal));
            int remaining = initialCount - quantity;
            int paidMask = quantity == 1 ? 2 : 0;
            bool sawPayment = false;
            Actor.AddPart(new After { Callback = () =>
            {
                sawPayment = true;
                Assert.That(origin.Units, Is.EqualTo(paidMask));
                Assert.That(stack.StackCount, Is.EqualTo(Math.Max(1, remaining)));
                Assert.That(container.Contents.Contains(clay), Is.EqualTo(remaining > 0));
                Assert.That(Count(result), Is.EqualTo(1));
            } });
            if (interrupted) FailAfter();

            Assert.That(Act(box, action), Is.EqualTo(!interrupted));
            Assert.True(sawPayment);
            Assert.That(stack.StackCount, Is.EqualTo(interrupted ? initialCount : Math.Max(1, remaining)));
            Assert.That(origin.Units, Is.EqualTo(interrupted ? 3 : paidMask));
            Assert.That(origin.WorldKey, Is.EqualTo(key));
            Assert.That(origin.OwnerID, Is.EqualTo(clay.ID));
            Assert.That(clay.GetPart<ConnectedClayOriginPart>(), Is.SameAs(origin));
            Assert.That(container.Contents.Contains(clay), Is.EqualTo(interrupted || remaining > 0));
            Assert.That(clay.GetPart<PhysicsPart>().InInventory, Is.SameAs(interrupted || remaining > 0 ? box : null));
            Assert.That(container.Contents.Contains(spike), Is.EqualTo(interrupted));
            Assert.That(Pack.Objects.Single(e => e.BlueprintName == "FireClay"), Is.SameAs(packClay));
            Assert.That(Count("FireClay"), Is.EqualTo(1));
            Assert.That(Count(result), Is.EqualTo(interrupted ? 0 : 1));
        }

        [TestCase("locked")] [TestCase("handed-over")] [TestCase("loose")] [TestCase("far")] [TestCase("hidden")]
        [TestCase("no-tool")] [TestCase("town-chest")] [TestCase("duplicate-id")]
        public void AccessAndExactCustodyAreRequired(string change)
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut");
            if(change=="locked")box.GetPart<ContainerPart>().Locked=true;
            if(change=="handed-over")box.GetPart<InstallationMarkerPart>().Origin="Generated";
            if(change=="loose")box.GetPart<InstallablePart>().State=InstallablePart.Loose;
            if(change=="far"){Zone.RemoveEntity(box);Zone.AddEntity(box,20,10);}
            if(change=="hidden")Zone.GetEntityCell(box).IsVisible=false;
            if(change=="no-tool")Pack.RemoveObject(Pack.Objects.Single(e=>e.BlueprintName=="Dagger"));
            if(change=="town-chest")box.BlueprintName="Chest";
            if(change=="duplicate-id")Stock(box,"KnotflaxCord").ID=input.ID;
            Assert.False(Actions(box).Any(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal)));
        }
        [TestCase("locked")] [TestCase("handover")] [TestCase("replace-container")]
        public void RetainedQuoteCannotBypassChangedAccess(string change)
        {
            var box=Box();Stock(box,"CuredLeatherOffcut");string action=Choice(box,Prefix);
            if(change=="locked")box.GetPart<ContainerPart>().Locked=true;
            if(change=="handover")box.GetPart<InstallationMarkerPart>().Origin="Generated";
            if(change=="replace-container"){box.RemovePart(box.GetPart<ContainerPart>());box.AddPart(new ContainerPart());}
            Assert.False(Act(box,action));Assert.AreEqual(0,Count("LeatherBindingComponent"));
        }
        public sealed class After : Part
        { public Action Callback; public override bool HandleEvent(GameEvent e){if(e.ID=="AfterInventoryAction")Callback?.Invoke();return true;} }
        [Test] public void FailureRestoresPaymentWithoutRewindingIndependentRemainderTransferOrInjury()
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut",3);string action=Choice(box,Prefix);int hp=Actor.GetStatValue("Hitpoints");
            Actor.AddPart(new After{Callback=()=>{
                box.GetPart<ContainerPart>().RemoveItem(input);Zone.AddEntity(input,13,10);
                Actor.GetStat("Hitpoints").BaseValue--;throw new InvalidOperationException("outer failure");
            }});
            Assert.False(Act(box,action));Assert.AreEqual(3,input.GetPart<StackerPart>().StackCount);
            Assert.NotNull(Zone.GetEntityCell(input));Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            Assert.AreEqual(hp-1,Actor.GetStatValue("Hitpoints"));Assert.AreEqual(0,Count("LeatherBindingComponent"));
        }
        [Test] public void FullInputFailureRestoresTheExactOriginalBoxEntry()
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut");string action=Choice(box,Prefix);FailAfter();
            Assert.False(Act(box,action));Assert.AreSame(input,box.GetPart<ContainerPart>().Contents.Single());
            Assert.AreSame(box,input.GetPart<PhysicsPart>().InInventory);Assert.AreEqual(0,Count("LeatherBindingComponent"));
        }
        [Test] public void AnotherBoxCannotDispatchTheSelectedQuote()
        {
            var box=Box();Stock(box,"CuredLeatherOffcut");string action=Choice(box,Prefix);
            var other=Place("CampBox",10,11);Assert.False(Act(other,action));Assert.AreEqual(0,Count("LeatherBindingComponent"));
        }
        [TestCase("input")] [TestCase("actor")] [TestCase("tool")] [TestCase("world")]
        public void BoxIdentityCannotAliasAnotherOwner(string alias)
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut");
            if(alias=="input")input.ID=box.ID;
            if(alias=="actor")box.ID=Actor.ID;
            if(alias=="tool")box.ID=Pack.Objects.Single(e=>e.BlueprintName=="Dagger").ID;
            if(alias=="world")Place("Chest",13,10).ID=box.ID;
            Assert.False(Actions(box).Any(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal)));
        }
        [Test] public void ALogicallyDestroyedBoxDoesNotRegainItsPaidUnit()
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut");string action=Choice(box,Prefix);
            Actor.AddPart(new After{Callback=()=>{box.GetPart<DestructiblePart>().Gone=true;throw new InvalidOperationException("destroyed listener");}});
            Assert.False(Act(box,action));Assert.AreEqual((11,10),Zone.GetEntityPosition(input));Assert.IsEmpty(box.GetPart<ContainerPart>().Contents);
            Assert.False(Actions(box).Any(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal)));Assert.AreEqual(0,Count("LeatherBindingComponent"));
        }
        [TestCase("foreign-part")] [TestCase("overflow")]
        public void MalformedRemaindersCannotRedirectOrOverflowARefund(string mutation)
        {
            var box=Box();var input=Stock(box,"CuredLeatherOffcut",3);string action=Choice(box,Prefix);
            var part=input.GetPart<StackerPart>();var foreign=Factory.CreateEntity("SalvagedTimber");
            Actor.AddPart(new After{Callback=()=>{
                if(mutation=="foreign-part"){input.RemovePart(part);foreign.RemovePart(foreign.GetPart<StackerPart>());foreign.AddPart(part);part.StackCount=17;}
                else part.StackCount=int.MaxValue;
                throw new InvalidOperationException("changed remainder");
            }});
            Assert.False(Act(box,action));Assert.AreEqual(mutation=="foreign-part"?17:int.MaxValue,part.StackCount);Assert.AreEqual(0,Count("LeatherBindingComponent"));
        }
    }
}
