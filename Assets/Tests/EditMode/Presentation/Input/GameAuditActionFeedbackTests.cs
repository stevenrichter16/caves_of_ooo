using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
namespace CavesOfOoo.Tests
{
    public abstract class ActionFeedbackFixture : CraftingFlowFixture
    {
        EntityFactory _oldSeed;
        [SetUp] public void SetupFeedback() { _oldSeed=SeedPart.Factory;SeedPart.Factory=Factory; }
        [TearDown] public void CleanupFeedback() { SeedPart.Factory=_oldSeed; }
        protected string Status
        { get { var field=typeof(InventoryUI).GetField("_actionStatus",BindingFlags.Instance|BindingFlags.NonPublic);Assert.NotNull(field,"Visible command status must exist.");return (string)field.GetValue(UI); } }
        protected Entity Sack(int entries=6)
        {
            var sack=Item("Sack");Assert.AreEqual(6,sack.GetPart<ContainerPart>().MaxItems);
            foreach(var bp in new[]{"Torch","SilverSand","FireClay","WardOil","HealingTonic","OvenBuildersGuide"}.Take(entries))Assert.IsTrue(sack.GetPart<ContainerPart>().AddItem(Item(bp)));
            Assert.IsTrue(Zone.AddEntity(sack,10,10));return sack;
        }
        protected object OpenAction(Entity item,string command,out int index)
        {
            Assert.IsTrue(UI.ReopenItemActionPopupFor(item));var popup=Get("_itemActionPopup");var actions=(IList)Field(popup,"Actions");index=-1;
            for(int i=0;i<actions.Count;i++)if((string)Field(actions[i],"Command")==command){index=i;break;}
            Assert.GreaterOrEqual(index,0,"Actual item menu offers "+command);SetField(popup,"CursorIndex",index);return popup;
        }
        protected static void SetField(object owner,string field,object value) => owner.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).SetValue(owner,value);
        protected void SelectRecipe(string id,bool mod=false)
        {
            Player.GetPart<BitLockerPart>().LearnRecipe(id);Set("_panel",2);
            var f=typeof(InventoryUI).GetField("_tinkeringMode",BindingFlags.Instance|BindingFlags.NonPublic);f.SetValue(UI,Enum.Parse(f.FieldType,mod?"Mod":"Build"));Call("Rebuild");
            var rows=(IList)Get("_tinkerRows");int index=-1;for(int i=0;i<rows.Count;i++)if(((TinkerRecipe)Field(rows[i],"Recipe")).ID==id){index=i;break;}
            Assert.GreaterOrEqual(index,0);Set("_tinkerCursorIndex",index);
        }
        protected void Tiles()
        { var grid=new GameObject("Feedback test grid");grid.transform.SetParent(UI.transform);grid.AddComponent<Grid>();var tiles=new GameObject("Feedback tiles");tiles.transform.SetParent(grid.transform);UI.Tilemap=tiles.AddComponent<Tilemap>(); }
        protected SkillScreenText[] LedgerLabels()
            => UI.GetComponentsInChildren<SkillScreenText>(true).Where(t=>t.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(t.Content)).ToArray();
        protected Rect LedgerBounds(RectTransform transform)
        {
            var content=(RectTransform)Get("_ledgerContent");
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(content,transform);
            return new Rect(bounds.min.x-content.rect.xMin,content.rect.yMax-bounds.max.y,bounds.size.x,bounds.size.y);
        }
        protected bool CoveredByLaterPanel(SkillScreenText label)
        {
            var bounds=LedgerBounds(label.rectTransform);
            return UI.GetComponentsInChildren<UnityEngine.UI.Image>(true).Any(image=>image.isActiveAndEnabled
                &&image.transform.parent==label.transform.parent&&image.transform.GetSiblingIndex()>label.transform.GetSiblingIndex()
                &&image.color.a>.5f&&LedgerBounds(image.rectTransform).Overlaps(bounds));
        }
        protected void AssertRetainedLabelFits(SkillScreenText label)
        {
            var lines=label.Content.Split('\n');
            Assert.Greater(label.GlyphHeight,0);
            Assert.LessOrEqual(lines.Max(line=>line.Length)*label.GlyphHeight*.5f,label.rectTransform.rect.width+.1f,"Visible text must fit its own glyph mesh.");
            Assert.LessOrEqual(lines.Length*label.GlyphHeight+(lines.Length-1)*4,label.rectTransform.rect.height+.1f);
            var bounds=LedgerBounds(label.rectTransform);var content=(RectTransform)Get("_ledgerContent");
            Assert.GreaterOrEqual(bounds.xMin,-.1f);Assert.GreaterOrEqual(bounds.yMin,-.1f);
            Assert.LessOrEqual(bounds.xMax,content.rect.width+.1f);Assert.LessOrEqual(bounds.yMax,content.rect.height+.1f);
            Assert.IsFalse(CoveredByLaterPanel(label),"An active label beneath the modal scrim is not readable command feedback.");
        }
        private static Color LedgerColor(string name) => (Color)typeof(InventoryUI).Assembly
            .GetType("CavesOfOoo.Rendering.LedgerPalette", throwOnError: true)
            .GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        protected SkillScreenText AssertStatusView(string text)
        {
            Call("Render");Canvas.ForceUpdateCanvases();Assert.Zero(UI.Tilemap.GetUsedTilesCount());
            var matches=LedgerLabels().Where(t=>t.Content==text).ToArray();Assert.AreEqual(1,matches.Length,"Show the exact failure once in the retained view.");
            var label=matches[0];AssertRetainedLabelFits(label);
            Color failureColor=LedgerColor("LRed");
            Assert.AreEqual(failureColor,label.color);return label;
        }
        protected SkillScreenText AssertCraftSuccessView(string text)
        {
            Assert.AreEqual(text,Status,"A completed craft must report actual committed output, not the next recipe preview.");
            Call("Render");Canvas.ForceUpdateCanvases();
            var matches=LedgerLabels().Where(t=>t.Content==text).ToArray();
            Assert.AreEqual(1,matches.Length,"Show the completion exactly once in the retained view.");
            var label=matches[0];AssertRetainedLabelFits(label);
            Color positive=LedgerColor("LGreen");
            Assert.AreEqual(positive,label.color,"A completed craft must not use refusal red.");
            AssertActionLegendRemainsReadable(label);
            if(UI.Tilemap!=null)Assert.Zero(UI.Tilemap.GetUsedTilesCount());
            return label;
        }
        protected SkillScreenText AssertActionLegendRemainsReadable(SkillScreenText status)
        {
            var legends=LedgerLabels().Where(t=>(t.Content.Contains("Enter:")||t.Content.Contains("A:"))&&!CoveredByLaterPanel(t)).ToArray();
            Assert.IsNotEmpty(legends,"The current keyboard/controller confirmation legend must survive the failure.");
            var legend=legends.OrderByDescending(t=>LedgerBounds(t.rectTransform).yMin).First();
            AssertRetainedLabelFits(legend);Assert.IsFalse(LedgerBounds(status.rectTransform).Overlaps(LedgerBounds(legend.rectTransform)),"Failure feedback must not replace or cover the action legend.");
            return legend;
        }
    }
    public class GameAuditActionFeedbackTests : ActionFeedbackFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public void DropAmountKeepsTheRemainderSelectedAndRefusesAChangedStack(bool stale)
        {
            var timber = Carry("SalvagedTimber", 10);
            var stack = timber.GetPart<StackerPart>();
            Assert.True((bool)Call("OpenDropAmount", timber));
            Call("AdjustDropAmount", 2);
            if (stale) stack.StackCount = 9;
            Call("ExecuteLedgerCommand", 0);
            Assert.True(UI.IsOpen);
            Assert.True(Inventory.Contains(timber));
            Assert.AreEqual(stale ? 9 : 7, stack.StackCount);
            Assert.AreEqual(stale ? 0 : 3, Zone.GetEntityCell(Player).Objects
                .Where(item => item.BlueprintName == "SalvagedTimber").Sum(item => item.GetPart<StackerPart>().StackCount));
        }
        private Entity PlaceStore(string blueprint, int x = 9, int y = 10)
        {
            var store = Item(blueprint);
            Assert.IsTrue(Zone.AddEntity(store, x, y));
            var cell = Zone.GetCell(x, y);
            cell.Explored = cell.IsVisible = true;
            return store;
        }

        private object[] Deposits(Entity item)
        {
            Assert.IsTrue(UI.ReopenItemActionPopupFor(item));
            return ((IList)Field(Get("_itemActionPopup"), "Actions")).Cast<object>()
                .Where(a => (string)Field(a, "Command") == "put_container").ToArray();
        }

        [TestCase("HollowLog")] [TestCase("Crate")] [TestCase("Chest")] [TestCase("WovenBasket")]
        [TestCase("WoodenBarrel")] [TestCase("Urn")] [TestCase("Sack")] [TestCase("OreCache")]
        [TestCase("BoneCache")] [TestCase("Graveyard")] [TestCase("Bookshelf")] [TestCase("WeaponRack")]
        [TestCase("AlchemyShelf")] [TestCase("PeatWorksStillCase")] [TestCase("SoddenWorksLocker")]
        [TestCase("GantryExchangeCounter")] [TestCase("QuillholdArchiveShelf")] [TestCase("TokenDish")]
        [TestCase("CurationRecoveryCabinet")] [TestCase("CurationConservationCase")] [TestCase("CurationMaintenanceRack")]
        [TestCase("ConnectedKitchenEscrow")] [TestCase("ConnectedKitchenPickup")] [TestCase("ConnectedReserveTray")]
        [TestCase("FieldSatchel")]
        public void FieldCacheStoresTheChosenItemAndPreservesTheOriginalContents(string blueprint)
        {
            var store = PlaceStore(blueprint);
            var part = store.GetPart<ContainerPart>();
            var item = Carry("FieldHaftComponent", 1);
            if (blueprint == "PeatWorksStillCase") store.GetPart<RepairablePart>().Repaired = true;
            if (part.MaxItems != 1) Assert.True(part.AddItem(Item("SilverSand")));
            var before = part.Contents.ToArray();
            var popup = OpenAction(item, "put_container", out int index);
            var row = ((IList)Field(popup, "Actions"))[index];
            Assert.AreSame(store, Field(row, "Container"));
            StringAssert.Contains("west", (string)Field(row, "Label"));
            Assert.False(InventorySystem.GetDepositContainers(Player, Zone).Contains(store));
            Call("ExecuteItemAction", index);
            Assert.IsFalse(Inventory.Contains(item), Status);
            Assert.AreSame(store, item.GetPart<PhysicsPart>().InInventory);
            CollectionAssert.AreEqual(before.Append(item), part.Contents);
        }

        [TestCase("hidden")] [TestCase("unseen")] [TestCase("locked")] [TestCase("moved")]
        [TestCase("far")] [TestCase("replaced")] [TestCase("corpse")]
        public void FieldCacheRetainsItsExactLocationAndAccess(string change)
        {
            var store = PlaceStore("HollowLog");
            var item = Carry("FieldHaftComponent", 1);
            OpenAction(item, "put_container", out int index);
            var box = store.GetPart<ContainerPart>();
            if (change == "hidden") store.GetPart<RenderPart>().Visible = false;
            if (change == "unseen") Zone.GetCell(9,10).IsVisible = false;
            if (change == "locked") box.Locked = true;
            if (change == "corpse") store.SetTag("Corpse");
            if (change == "replaced") { Zone.RemoveEntity(store); PlaceStore("HollowLog"); }
            if (change == "moved" || change == "far")
            {
                Zone.RemoveEntity(store);
                Assert.True(Zone.AddEntity(store, change == "far" ? 7 : 9, 11));
                Zone.GetEntityCell(store).IsVisible = Zone.GetEntityCell(store).Explored = true;
            }
            Call("ExecuteItemAction", index);
            Assert.True(Inventory.Contains(item));
            Assert.IsEmpty(box.Contents);
            if (change != "moved" && change != "replaced") Assert.IsEmpty(Deposits(item));
        }

        [TestCase("CinderholdOilRecoveryTray")] [TestCase("MimicChest")] [TestCase("LockedChest")]
        [TestCase("StrongBox")] [TestCase("Reliquary")] [TestCase("CounterStoreChest")]
        [TestCase("StillleafFileCabinet")] [TestCase("WellmeetGuestLocker")] [TestCase("CurationToolCabinet")]
        [TestCase("BaseChest")] [TestCase("CampBox")]
        public void FieldCacheDoesNotAdvertiseSpecialOrClosedStorage(string blueprint)
        {
            PlaceStore(blueprint);
            Assert.IsEmpty(Deposits(Carry("FieldHaftComponent", 1)));
        }

        [TestCase("locked")] [TestCase("moved")] [TestCase("reserved")] [TestCase("hidden")]
        public void FieldCacheAccessMustLastUntilCommit(string change)
        {
            var store = PlaceStore("HollowLog");
            var item = Carry("FieldHaftComponent", 1);
            var row = Deposits(item).Single();
            var command = (CavesOfOoo.Core.Inventory.Commands.PutInContainerCommand)Field(row, "DepositQuote");
            var context = new CavesOfOoo.Core.Inventory.InventoryContext(Player, Zone);
            var transaction = new CavesOfOoo.Core.Inventory.InventoryTransaction();
            var box = store.GetPart<ContainerPart>();
            try
            {
                Assert.IsTrue(command.Validate(context).IsValid);
                Assert.IsTrue(command.Execute(context, transaction).Success);
                Assert.Contains(item, box.Contents);
                if (change == "locked") box.Locked = true;
                if (change == "reserved") store.AddPart(new LocalPorterReservationPart());
                if (change == "hidden") store.GetPart<RenderPart>().Visible = false;
                if (change == "moved")
                {
                    Zone.RemoveEntity(store);
                    Assert.True(Zone.AddEntity(store, 9, 11));
                    Zone.GetEntityCell(store).IsVisible = Zone.GetEntityCell(store).Explored = true;
                }
                Assert.Throws<InvalidOperationException>(() => transaction.Commit());
            }
            finally { transaction.Rollback(); }
            Assert.IsEmpty(box.Contents);
            Assert.True(Inventory.Contains(item));
            Assert.AreSame(Player, item.GetPart<PhysicsPart>().InInventory);
            if (change == "locked") Assert.True(box.Locked);
            if (change == "reserved") Assert.True(store.HasPart<LocalPorterReservationPart>());
            if (change == "hidden") Assert.False(store.GetPart<RenderPart>().Visible);
            if (change == "moved") Assert.AreSame(Zone.GetCell(9,11), Zone.GetEntityCell(store));
        }

        [Test] public void FieldCacheDoesNotDiscloseANewFaultOnAHiddenCase()
        {
            var store = PlaceStore("PeatWorksStillCase");
            var item = Carry("FieldHaftComponent", 1);
            Assert.IsEmpty(Deposits(item));
            store.GetPart<RepairablePart>().Repaired = true;
            var row = Deposits(item).Single();
            var command = (CavesOfOoo.Core.Inventory.Commands.PutInContainerCommand)Field(row, "DepositQuote");
            store.GetPart<RenderPart>().Visible = false;
            store.GetPart<RepairablePart>().Repaired = false;
            var result = command.Validate(new CavesOfOoo.Core.Inventory.InventoryContext(Player, Zone));
            StringAssert.Contains("no longer available", result.ErrorMessage);
            Assert.True(Inventory.Contains(item));
        }

        [TestCase("LiningClayParcel")] [TestCase("GleanersSaleBox")] [TestCase("LiningClayReceivingShelf")]
        [TestCase("LiningClaySupplyTray")] [TestCase("WaysideClayReceivingShelf")]
        public void FieldCacheLeavesDeliveryPermissionsWithTheExistingService(string blueprint)
        {
            var store = PlaceStore(blueprint);
            bool offered = InventorySystem.GetDepositContainers(Player, Zone).Contains(store);
            var rows = Deposits(Carry("FieldHaftComponent", 1));
            Assert.AreEqual(offered ? 1 : 0, rows.Length);
            if (offered) Assert.IsNull(Field(rows[0], "DepositQuote"));
        }

        [Test] public void FieldCacheFullButMergeableAndTwoDirections()
        {
            var west = PlaceStore("WovenBasket");
            var north = PlaceStore("WovenBasket",10,9);
            var box = north.GetPart<ContainerPart>();
            var pile = Item("SilverSand");
            Assert.True(box.AddItem(pile));
            box.MaxItems = 1;
            var item = Carry("SilverSand", 2);
            var rows = Deposits(item);
            Assert.AreEqual(2, rows.Length);
            var chosen = rows.Single(row => ((string)Field(row, "Label")).Contains("north"));
            var popup = Get("_itemActionPopup");
            int index = ((IList)Field(popup, "Actions")).IndexOf(chosen);
            Call("ExecuteItemAction", index);
            Assert.AreEqual(3, pile.GetPart<StackerPart>().StackCount);
            Assert.IsEmpty(west.GetPart<ContainerPart>().Contents);
            Assert.IsFalse(Inventory.Contains(item));
        }

        [TestCase(false)] [TestCase(true)] public void ActualSackRefusalPreservesPopupWhileSuccessClosesIt(bool full)
        {
            var sack=Sack(full?6:5);var dagger=Carry("Dagger",1);var popup=OpenAction(dagger,"put_container",out int action);var before=Inventory.Objects.ToArray();
            Call("ExecuteItemAction",action);
            if(full){Assert.AreSame(popup,Get("_itemActionPopup"));Assert.AreEqual(action,Field(popup,"CursorIndex"));Assert.AreEqual("Container is full.",Status);CollectionAssert.AreEqual(before,Inventory.Objects);Assert.AreSame(Player,dagger.GetPart<PhysicsPart>().InInventory);}
            else{Assert.IsNull(Get("_itemActionPopup"));Assert.IsTrue(string.IsNullOrEmpty(Status));Assert.IsFalse(Inventory.Contains(dagger));Assert.IsTrue(sack.GetPart<ContainerPart>().Contents.Contains(dagger));}
        }
        [Test] public void SameFailedPopupRetriesAfterOneContainerSlotIsFreed()
        {
            var sack=Sack();var box=sack.GetPart<ContainerPart>();var dagger=Carry("Dagger",1);var popup=OpenAction(dagger,"put_container",out int action);
            Call("ExecuteItemAction",action);Assert.AreSame(popup,Get("_itemActionPopup"));Assert.AreEqual("Container is full.",Status);
            Assert.IsTrue(box.RemoveItem(box.Contents[0]));Call("Rebuild");Call("Render");Assert.AreSame(popup,Get("_itemActionPopup"));Assert.AreEqual("Container is full.",Status);
            Call("ExecuteItemAction",action);Assert.IsNull(Get("_itemActionPopup"));Assert.IsTrue(string.IsNullOrEmpty(Status));Assert.AreEqual(6,box.Contents.Count);Assert.AreEqual(1,box.Contents.Count(e=>e==dagger));Assert.IsFalse(Inventory.Contains(dagger));
        }
        [Test] public void LockedContainerShowsSpecificReasonAndCanRetryAfterUnlock()
        {
            var box=Sack(5).GetPart<ContainerPart>();box.Locked=true;var dagger=Carry("Dagger",1);var popup=OpenAction(dagger,"put_container",out int action);Call("ExecuteItemAction",action);
            Assert.AreSame(popup,Get("_itemActionPopup"));Assert.AreEqual("Container is locked.",Status);Assert.IsTrue(Inventory.Contains(dagger));box.Locked=false;Call("ExecuteItemAction",action);Assert.IsNull(Get("_itemActionPopup"));Assert.IsTrue(string.IsNullOrEmpty(Status));Assert.IsTrue(box.Contents.Contains(dagger));
        }
        [Test] public void FullButCompletelyMergeableSackRemainsAValidAction()
        {
            var box=Sack().GetPart<ContainerPart>();var salt=Carry("SilverSand",1);var target=box.Contents.Single(e=>e.BlueprintName=="SilverSand");int before=target.GetPart<StackerPart>().StackCount;
            OpenAction(salt,"put_container",out int action);Call("ExecuteItemAction",action);Assert.IsNull(Get("_itemActionPopup"));Assert.IsTrue(string.IsNullOrEmpty(Status));Assert.AreEqual(6,box.Contents.Count);Assert.AreEqual(before+1,target.GetPart<StackerPart>().StackCount);
        }
        [Test] public void DisassemblyStaysOffAnOrdinaryDaggerMenuWithoutTinkering()
        {
            Assert.True(Player.RemovePart(Player.GetPart<BitLockerPart>()));
            var dagger=Carry("Dagger",1);
            Assert.True(UI.ReopenItemActionPopupFor(dagger));
            var actions=((IList)Field(Get("_itemActionPopup"),"Actions")).Cast<object>()
                .Select(row=>(string)Field(row,"Command")).ToArray();
            CollectionAssert.DoesNotContain(actions,"disassemble");
            CollectionAssert.Contains(actions,"equip_auto");
            CollectionAssert.Contains(actions,"throw");
            Assert.IsNull(Player.GetPart<BitLockerPart>());
            Assert.True(Inventory.Contains(dagger));
        }

        [TestCase(false)] [TestCase(true)]
        public void DisassemblyLetterChecksCurrentAccessBeforeSpendingOneDagger(bool stale)
        {
            var dagger=Carry("Dagger",2);
            var locker=Player.GetPart<BitLockerPart>();
            int before=locker.GetBitCount('B');
            var popup=OpenAction(dagger,"disassemble",out int index);
            if(stale) Assert.True(Player.RemovePart(locker));
            Call("ExecuteItemActionWithActivationKey",index,KeyCode.A+index);
            Assert.AreEqual(stale?2:1,dagger.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(before+(stale?0:1),locker.GetBitCount('B'));
            if(stale)
            {
                Assert.AreSame(popup,Get("_itemActionPopup"));
                Assert.IsNull(Player.GetPart<BitLockerPart>());
                Assert.That(Status,Does.Contain("tinkering").IgnoreCase.And.Not.Contain("BitLocker"));
            }
            else Assert.IsNull(Get("_itemActionPopup"));
        }

        [TestCase("Dagger","equip_auto")] [TestCase("Dagger","drop")] [TestCase("Dagger","disassemble")] [TestCase("SteelBladeComponent","toggle_craftmark")] [TestCase("CandyCarrotSeed","PlantSeed")]
        public void StaleActionKeepsItsContextAndCannotConsumeAnotherItem(string bp,string command)
        {
            if (command == "PlantSeed") Assert.True(Zone.AddEntity(Item("Grass"), 10, 10));
            var item=bp=="SteelBladeComponent"?Steel:Carry(bp,1);var popup=OpenAction(item,command,out int action);Assert.IsTrue(Inventory.RemoveObject(item));var remaining=Inventory.Objects.ToArray();
            Call("ExecuteItemAction",action);Assert.AreSame(popup,Get("_itemActionPopup"));Assert.AreEqual(action,Field(popup,"CursorIndex"));Assert.IsNotEmpty(Status);CollectionAssert.AreEqual(remaining,Inventory.Objects);
        }
        [TestCase(false)] [TestCase(true)] public void ActualSeedCommandFailureAndSuccessHaveTruthfulPopupOutcomes(bool plantable)
        {
            Assert.IsTrue(Zone.AddEntity(Item(plantable ? "Grass" : "StoneFloor"), 10, 10));
            var seed = Carry("CandyCarrotSeed", 2);
            var popup = OpenAction(seed, plantable ? "PlantSeed" : "Disabled:not_plantable", out int action);
            Call("ExecuteItemAction", action);
            Assert.AreEqual(plantable ? 1 : 2, seed.GetPart<StackerPart>().StackCount);
            if (plantable)
            {
                Assert.IsNull(Get("_itemActionPopup"));
                Assert.IsTrue(string.IsNullOrEmpty(Status));
            }
            else
            {
                Assert.AreSame(popup, Get("_itemActionPopup"));
                Assert.AreEqual(action, Field(popup, "CursorIndex"));
                var selected = ((IList)Field(popup, "Actions"))[action];
                // Disabled rows keep their reason in the selected preview.
                Assert.That(selected.GetType().GetProperty("Preview").GetValue(selected),
                    Is.EqualTo("The ground here is too hard to plant in."));
            }
        }
        [Test] public void IncompleteForgeShowsReasonAndCompletedKitClearsIt()
        {
            Call("ExecuteCraft",false);Assert.IsNotEmpty(Status);Assert.IsFalse(Inventory.Objects.Any(e=>e.HasPart<WeaponAssemblyPart>()));Pick(Steel);Pick(Oak);Pick(Leather);Call("ExecuteCraft",false);AssertCraftSuccessView("Forged 1 weapon.");Assert.AreEqual(1,Steel.GetPart<StackerPart>().StackCount);
        }
        [TestCase(false)] [TestCase(true)] public void OffStationBatchRefusesVisiblyWhileSingleForgeRemainsValid(bool batch)
        {
            Pick(Steel);Pick(Oak);Pick(Leather);Assert.IsTrue(Zone.RemoveEntity(Station));Call("Rebuild");Call("ExecuteCraft",batch);
            if(batch){Assert.IsNotEmpty(Status);Assert.AreEqual(2,Steel.GetPart<StackerPart>().StackCount);}else{AssertCraftSuccessView("Forged 1 weapon.");Assert.AreEqual(1,Steel.GetPart<StackerPart>().StackCount);}
        }
        [TestCase(false)] [TestCase(true)] public void BrewPreviewGateShowsFailureWithoutConsumingInvalidReagents(bool valid)
        {
            if (valid) BrewingServiceTests.GiveEmptyBrewFlasks(Player, 1);
            var reagent=Carry(valid?"GlimmerBrine":"FireMoss",1);BrewMode();Pick(reagent);Call("ExecuteCraft",false);
            if(valid){AssertCraftSuccessView("Brewed 1 item.");Assert.IsFalse(Inventory.Contains(reagent));}else{Assert.IsNotEmpty(Status);Assert.IsTrue(Inventory.Contains(reagent));Assert.AreEqual(1,reagent.GetPart<StackerPart>().StackCount);}
        }

        [TestCase(false)] [TestCase(true)]
        public void ActualSingleCraftKeepsReadableCompletionWithoutRepeatingOnRedraw(bool brew)
        {
            Tiles();Entity reagent=null;
            if(brew){BrewingServiceTests.GiveEmptyBrewFlasks(Player, 1);reagent=Carry("GlimmerBrine",2);BrewMode();Pick(reagent);}
            else{Pick(Steel);Pick(Oak);Pick(Leather);}
            int tick=TurnManager.Active?.TickCount??0;
            Call("ExecuteCraft",false);
            var output=Inventory.Objects.Where(e=>brew?e.HasPart<BrewItemPart>():e.HasPart<WeaponAssemblyPart>()).ToArray();
            Assert.AreEqual(1,output.Sum(e=>e.GetPart<StackerPart>()?.StackCount??1));
            if(brew)Assert.AreEqual(1,reagent.GetPart<StackerPart>().StackCount);
            else{Assert.AreEqual(1,Steel.GetPart<StackerPart>().StackCount);Assert.AreEqual(1,Oak.GetPart<StackerPart>().StackCount);Assert.AreEqual(1,Leather.GetPart<StackerPart>().StackCount);}
            string expected=brew?"Brewed 1 item.":"Forged 1 weapon.";
            AssertCraftSuccessView(expected);
            var owners=Inventory.Objects.ToArray();var quantities=owners.Select(e=>e.GetPart<StackerPart>()?.StackCount??1).ToArray();
            int messages=MessageLog.GetAllEntries().Count,hp=Player.GetStatValue("Hitpoints");
            for(int i=0;i<3;i++)AssertCraftSuccessView(expected);
            CollectionAssert.AreEqual(owners,Inventory.Objects);
            CollectionAssert.AreEqual(quantities,owners.Select(e=>e.GetPart<StackerPart>()?.StackCount??1).ToArray());
            Assert.AreEqual(messages,MessageLog.GetAllEntries().Count,"Painting completion must not republish or repeat the command.");
            Assert.AreEqual(hp,Player.GetStatValue("Hitpoints"));Assert.AreEqual(tick,TurnManager.Active?.TickCount??0);
            Assert.True(UI.IsOpen);Assert.False(UI.ConsumePendingEverydayTurn());Assert.IsNull(UI.ConsumePendingThrowRequest());
        }

        [Test]
        public void MergedBrewBatchReportsNewUnitsInsteadOfTheWholeResidentStack()
        {
            Tiles();Assert.True(Zone.AddEntity(Item("AlchemyStill"),9,10));
            BrewingServiceTests.GiveEmptyBrewFlasks(Player, 2);
            var resident=Brew(Player,false,false);Assert.AreSame(resident,Brew(Player,false,false));
            Assert.AreEqual(2,resident.GetPart<StackerPart>().StackCount);
            var reagent=Carry("GlimmerBrine",2);BrewMode();Pick(reagent);Assert.AreEqual(2,Get("_craftBatchMax"));
            Call("ExecuteCraft",true);
            Assert.False(Inventory.Contains(reagent));
            Assert.AreSame(resident,Inventory.Objects.Single(e=>e.HasPart<BrewItemPart>()));
            Assert.AreEqual(4,resident.GetPart<StackerPart>().StackCount);
            AssertCraftSuccessView("Brewed 2 items.");
            Assert.True(UI.IsOpen);Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [TestCase("mode")] [TestCase("pick")] [TestCase("panel")] [TestCase("close")]
        public void CompletedCraftStatusRetiresWhenTheUserChangesItsContext(string transition)
        {
            Tiles();Pick(Steel);Pick(Oak);Pick(Leather);Call("ExecuteCraft",false);
            const string completion="Forged 1 weapon.";AssertCraftSuccessView(completion);
            var owners=Inventory.Objects.ToArray();var quantities=owners.Select(e=>e.GetPart<StackerPart>()?.StackCount??1).ToArray();
            if(transition=="mode")Call("SwitchCraftingMode",Enum.Parse(Get("_craftingMode").GetType(),"Brew"));
            else if(transition=="pick")Pick(Iron);
            else if(transition=="panel"){Set("_panel",1);Call("Render");}
            else UI.Close();
            Assert.IsTrue(string.IsNullOrEmpty(Status));
            Assert.False(LedgerLabels().Any(label=>label.Content==completion),"The old completion must leave the active retained view.");
            CollectionAssert.AreEqual(owners,Inventory.Objects);
            CollectionAssert.AreEqual(quantities,owners.Select(e=>e.GetPart<StackerPart>()?.StackCount??1).ToArray());
            Assert.False(UI.ConsumePendingEverydayTurn());
        }
        [Test] public void TinkerMissingBitsShowsReasonThenRetryClearsIt()
        {
            SelectRecipe("craft_dagger");Assert.IsFalse((bool)Call("TryCraftSelectedRecipeViaCommand"));Assert.IsNotEmpty(Status);Assert.IsTrue(TinkerRecipeRegistry.TryGetRecipe("craft_dagger",out var recipe));Player.GetPart<BitLockerPart>().AddBits(recipe.Cost);Call("Rebuild");Assert.IsTrue((bool)Call("TryCraftSelectedRecipeViaCommand"));Assert.IsTrue(string.IsNullOrEmpty(Status));
        }
        [Test] public void ModificationFailureRetainsTargetAndRetryAppliesOnce()
        {
            var dagger=Carry("Dagger",1);int beforePen=dagger.GetPart<MeleeWeaponPart>().PenBonus;int beforeMods=dagger.GetIntProperty("ModificationCount");SelectRecipe("mod_sharp_melee",true);Call("OpenModTargetPopupForSelectedRecipe");var popup=Get("_modTargetPopup");Assert.NotNull(popup);var targets=(IList)Field(popup,"Targets");int row=targets.IndexOf(dagger);Assert.GreaterOrEqual(row,0);
            Call("ApplySelectedModToPopupTarget",row);Assert.AreSame(popup,Get("_modTargetPopup"));Assert.IsNotEmpty(Status);Assert.IsFalse(dagger.HasTag("ModSharp"));Assert.IsTrue(TinkerRecipeRegistry.TryGetRecipe("mod_sharp_melee",out var recipe));Player.GetPart<BitLockerPart>().AddBits(recipe.Cost);Call("ApplySelectedModToPopupTarget",row);Assert.IsNull(Get("_modTargetPopup"));Assert.IsTrue(string.IsNullOrEmpty(Status));Assert.IsTrue(dagger.HasTag("ModSharp"));Assert.AreEqual(beforePen+1,dagger.GetPart<MeleeWeaponPart>().PenBonus);Assert.AreEqual(beforeMods+1,dagger.GetIntProperty("ModificationCount"));
        }
        [Test] public void FailureIsDrawnInTheSharedDetailRowWithoutReplacingActionLegend()
        {
            var box=Sack().GetPart<ContainerPart>();var dagger=Carry("Dagger",1);var popup=OpenAction(dagger,"put_container",out int action);Tiles();
            var inventoryBefore=Inventory.Objects.ToArray();var contentsBefore=box.Contents.ToArray();Call("ExecuteItemAction",action);
            var status=AssertStatusView("Container is full.");var legend=AssertActionLegendRemainsReadable(status);StringAssert.Contains("select",legend.Content);
            Assert.AreSame(popup,Get("_itemActionPopup"));Assert.AreEqual(action,Field(popup,"CursorIndex"));
            var hits=((IList)Get("_ledgerHits")).Cast<object>().ToArray();
            var retry=hits.Single(h=>Field(h,"Kind").ToString()=="PopupRow"&&(int)Field(h,"Index")==action);
            var cancel=hits.Single(h=>Field(h,"Kind").ToString()=="Cancel");
            Assert.IsFalse(((Rect)Field(retry,"Bounds")).Overlaps(LedgerBounds(status.rectTransform)));
            Assert.IsTrue(LedgerLabels().Any(t=>t.Content.Contains("Back")&&LedgerBounds(t.rectTransform).Overlaps((Rect)Field(cancel,"Bounds"))&&!CoveredByLaterPanel(t)),"The retained retry menu still exposes a readable Back action.");
            CollectionAssert.AreEqual(inventoryBefore,Inventory.Objects);CollectionAssert.AreEqual(contentsBefore,box.Contents);Assert.AreSame(Player,dagger.GetPart<PhysicsPart>().InInventory);
        }
        [TestCase("panel")] [TestCase("popup")] [TestCase("close")] public void DeliberateContextExitClearsOldFailure(string transition)
        {
            Sack();var dagger=Carry("Dagger",1);OpenAction(dagger,"put_container",out int action);Call("ExecuteItemAction",action);Assert.IsNotEmpty(Status);
            if(transition=="panel"){Set("_itemActionPopup",null);Set("_panel",4);Call("Render");}else if(transition=="popup"){Assert.IsTrue(UI.ReopenItemActionPopupFor(Steel));}else UI.Close();Assert.IsTrue(string.IsNullOrEmpty(Status));
        }
        private sealed class EquipmentVeto : Part
        {
            public bool Block;public string Event;
            public override string Name=>"FeedbackEquipmentVeto";
            public override bool HandleEvent(GameEvent e)=>!(Block&&e.ID==Event);
        }
        private object OpenSlot(Entity item,bool equipped=false)
        {
            Set("_panel",0);Call("Rebuild");var slots=(IList)Get("_equipSlots");var type=item.GetPart<EquippablePart>().GetSlotArray()[0].Trim();object selected=null;
            foreach(var slot in slots)if(equipped?Field(slot,"EquippedItem")==item:(string)Field(slot,"SlotName")==type){selected=slot;break;}
            Assert.NotNull(selected);Call("OpenEquipPopup",selected);return Get("_equipPopup");
        }
        [TestCase(false)] [TestCase(true)] public void EquipSlotRefusalRetainsSelectionForDirectRetry(bool blocked)
        {
            var item=Carry("Dagger",1);var popup=OpenSlot(item);int row=((IList)Field(popup,"Items")).IndexOf(item);SetField(popup,"CursorIndex",row);var veto=new EquipmentVeto{Block=blocked,Event="BeforeEquip"};Player.AddPart(veto);Call("EquipFromPopup",row);
            if(blocked){Assert.AreSame(popup,Get("_equipPopup"));Assert.AreEqual(row,Field(popup,"CursorIndex"));Assert.IsNotEmpty(Status);Assert.IsFalse(InventorySystem.IsEquipped(Player,item));veto.Block=false;Call("EquipFromPopup",row);}
            Assert.IsNull(Get("_equipPopup"));Assert.IsTrue(InventorySystem.IsEquipped(Player,item));Assert.IsTrue(string.IsNullOrEmpty(Status));
        }
        [TestCase(false)] [TestCase(true)] public void ManualBodyPickerRefusalPreservesExactTargetForRetry(bool blocked)
        {
            var item=Carry("Dagger",1);var popup=OpenAction(item,"equip_manual",out int action);Call("ExecuteItemAction",action);Assert.IsTrue((bool)Field(popup,"InBodyPartPicker"));var part=(BodyPart)((IList)Field(popup,"BodyParts"))[0];var veto=new EquipmentVeto{Block=blocked,Event="BeforeEquip"};Player.AddPart(veto);Call("EquipToBodyPart",0);
            if(blocked){Assert.AreSame(popup,Get("_itemActionPopup"));Assert.IsTrue((bool)Field(popup,"InBodyPartPicker"));Assert.IsNotEmpty(Status);Assert.IsNull(part._Equipped);veto.Block=false;Call("EquipToBodyPart",0);}
            Assert.IsNull(Get("_itemActionPopup"));Assert.AreSame(item,part._Equipped);Assert.IsTrue(string.IsNullOrEmpty(Status));
        }
        [TestCase(false)] [TestCase(true)] public void UnequipSlotRefusalRetainsEquipmentAndRetryContext(bool blocked)
        {
            var item=Carry("Dagger",1);Assert.IsTrue(InventorySystem.Equip(Player,item));var popup=OpenSlot(item,true);var veto=new EquipmentVeto{Block=blocked,Event="BeforeUnequip"};Player.AddPart(veto);Call("UnequipFromPopup");
            if(blocked){Assert.AreSame(popup,Get("_equipPopup"));Assert.IsNotEmpty(Status);Assert.IsTrue(InventorySystem.IsEquipped(Player,item));veto.Block=false;Call("UnequipFromPopup");}
            Assert.IsNull(Get("_equipPopup"));Assert.IsFalse(InventorySystem.IsEquipped(Player,item));Assert.IsTrue(string.IsNullOrEmpty(Status));
        }
        [TestCase(false,false)] [TestCase(false,true)] [TestCase(true,false)] [TestCase(true,true)] public void DisplacementRefusalKeepsConfirmationAndOriginForRetry(bool manual,bool blocked)
        {
            var old=Carry("Dagger",1);Assert.IsTrue(InventorySystem.Equip(Player,old));var target=Player.GetPart<Body>().GetParts().First(p=>p._Equipped==old);var replacement=Carry("Dagger",1);Assert.AreNotSame(old,replacement);object origin;
            if(manual){origin=OpenAction(replacement,"equip_manual",out int action);Call("ExecuteItemAction",action);var parts=(IList)Field(origin,"BodyParts");int row=parts.IndexOf(target);Assert.GreaterOrEqual(row,0);SetField(origin,"BodyPartCursor",row);Call("EquipToBodyPart",row);}
            else{origin=OpenSlot(old,true);int row=((IList)Field(origin,"Items")).IndexOf(replacement);Assert.GreaterOrEqual(row,0);Call("EquipFromPopup",row);}
            var confirm=Get("_displaceConfirm");Assert.NotNull(confirm);Assert.Greater(((IList)Field(confirm,"Displacements")).Count,0);var veto=new EquipmentVeto{Block=blocked,Event="BeforeEquip"};Player.AddPart(veto);Call("ConfirmDisplacement");
            if(blocked){Assert.AreSame(confirm,Get("_displaceConfirm"));Assert.AreSame(origin,Get(manual?"_itemActionPopup":"_equipPopup"));Assert.IsNotEmpty(Status);Assert.AreSame(old,target._Equipped);veto.Block=false;Call("ConfirmDisplacement");}
            Assert.IsNull(Get("_displaceConfirm"));Assert.IsNull(Get(manual?"_itemActionPopup":"_equipPopup"));Assert.AreSame(replacement,target._Equipped);Assert.IsTrue(string.IsNullOrEmpty(Status));
        }
        [Test] public void ReopeningInventoryStartsWithoutPreviousFailure()
        { Sack();var dagger=Carry("Dagger",1);OpenAction(dagger,"put_container",out int action);Call("ExecuteItemAction",action);Assert.IsNotEmpty(Status);UI.Open();Assert.IsTrue(string.IsNullOrEmpty(Status)); }
    }
}
