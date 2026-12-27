using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
namespace CavesOfOoo.Tests
{
    public sealed class RecipeBookLessonAuditTests : FiftyWorldFixture
    {
        [Test]
        public void ExplicitLessonsNameAndSaveOnlyNewRecipesFromTheLiveCatalogue()
        {
            var known = new RecipeKnowledgePart { KnownIds = new[] { "bandage" } };
            Actor.AddPart(known);
            var book = LessonBook(" bandage, retired-recipe, shape_haft, shape_haft ");
            var row = Reading(book);
            Assert.That(row.Display, Does.Contain("1 new recipe"));
            Assert.That(row.Hint, Does.Contain("rough field haft").And.Not.Contain("retired-recipe"));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.True(Act(book, row.Command));
            Assert.That(known.KnownIds, Is.EqualTo(new[] { "bandage", "shape_haft" }));
            Assert.That(MessageLog.ConsumeAnnouncement(), Does.Contain("rough field haft").And.Not.Contain("retired-recipe"));
            Assert.That(Reading(book).DisabledCode, Is.EqualTo("no-new-recipes"));
            Assert.False(Act(book, row.Command));
            Assert.True(Pack.RemoveObject(book));
            var restored = PartRoundTripHelper.RoundTripEntityWithBodies(Actor).GetPart<RecipeKnowledgePart>();
            Assert.That(restored.KnownIds, Is.EqualTo(known.KnownIds));
            Assert.False(restored.KnowsAll);
        }

        [TestCase(" ,   ", "no-lessons")]
        [TestCase("retired-recipe,SHAPE_HAFT", "no-available-lessons")]
        public void BlankAndUnavailableLessonsSpendNoAction(string ids, string code)
        {
            var book = LessonBook(ids);
            var row = Reading(book);
            Assert.That(row.DisabledCode, Is.EqualTo(code));
            Assert.False(Act(book, RecipeBookPart.ReadCommand));
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [Test]
        public void LessonPreviewCannotBeUsedAfterTheBookChanges()
        {
            var book = LessonBook("shape_haft");
            string oldCommand = Reading(book).Command;
            book.GetPart<RecipeBookPart>().RecipeIds = "bandage";
            Assert.False(Act(book, oldCommand));
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
            Assert.True(Act(book, Reading(book).Command));
            Assert.That(Actor.GetPart<RecipeKnowledgePart>().KnownIds, Is.EqualTo(new[] { "bandage" }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InterruptedReadingPreservesIndependentDropAndInjury(bool all)
        {
            var book = LessonBook("shape_haft");
            book.GetPart<RecipeBookPart>().TeachAll = all;
            var probe = new DropDuringRead { Book = book, Zone = Zone };
            Actor.AddPart(probe);
            int before = Actor.GetStatValue("Hitpoints");
            Assert.False(Act(book, Reading(book).Command));
            Assert.True(probe.Dropped);
            Assert.That(Actor.GetStatValue("Hitpoints"), Is.EqualTo(before - 3));
            Assert.False(Pack.Objects.Contains(book));
            Assert.That(Zone.GetEntityCell(book), Is.EqualTo(Zone.GetCell(10, 11)));
            Assert.That(book.GetPart<PhysicsPart>().InInventory, Is.Null);
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
        }

        [TestCase("GodRecipeBook", true)]
        [TestCase("LanternOilRecipe", false)]
        public void AnUnreadGroundRecipeBookTeachesThroughOneWorldActionWithoutPickingItUp(string blueprint, bool teachesAll)
        {
            var book = InspectableBook(blueprint);
            var ground = Zone.GetEntityCell(book);
            var row = GroundReading(book);
            Assert.False(row.IsDisabled);
            Assert.AreEqual(ActionTime.OneAction, row.Time);
            Assert.False(Actor.HasPart<RecipeKnowledgePart>(), "looking at the menu grants no lesson");
            Assert.False(Act(book, RecipeBookPart.ReadCommand), "a carried read command cannot authorize a ground read");

            var probe = new GroundReadProbe();
            Actor.AddPart(probe);
            Clock.AddEntity(Actor);
            Clock.ProcessUntilPlayerTurn();
            var host = new GameObject("Ground recipe book input test");
            try
            {
                var input = host.AddComponent<InputHandler>();
                input.PlayerEntity = Actor;
                input.CurrentZone = Zone;
                input.TurnManager = Clock;
                var choose = typeof(InputHandler).GetMethod("ExecuteWorldActionSelection", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(choose);
                choose.Invoke(input, new object[] { row, book, ground, false });
                var learned = Actor.GetPart<RecipeKnowledgePart>();
                Assert.NotNull(learned);
                Assert.AreEqual(teachesAll, learned.KnowsAll);
                Assert.True(learned.Knows("make_ward_oil"));
                if (!teachesAll) CollectionAssert.AreEqual(new[] { "make_ward_oil" }, learned.KnownIds);
                Assert.AreEqual(1, probe.PaidTurns);
                Assert.Zero(probe.Pickups);
                Assert.AreSame(ground, Zone.GetEntityCell(book));
                Assert.IsNull(book.GetPart<PhysicsPart>().InInventory);
                Assert.False(Pack.Contains(book));
                Assert.True(MessageLog.HasPendingAnnouncement);

                var repeat = GroundReading(book);
                Assert.AreEqual("no-new-recipes", repeat.DisabledCode);
                choose.Invoke(input, new object[] { row, book, ground, false });
                Assert.AreEqual(1, probe.PaidTurns, "the old selection cannot charge another action");
                Assert.AreSame(learned, Actor.GetPart<RecipeKnowledgePart>());
            }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        [Test]
        public void APartlyKnownGroundBookNamesAndTeachesOnlyItsNewAvailableLesson()
        {
            var known = new RecipeKnowledgePart { KnownIds = new[] { "bandage" } };
            Actor.AddPart(known);
            var book = LessonBook("bandage, retired-recipe, shape_haft, shape_haft");
            PutBookOnFloor(book);
            var row = GroundReading(book);
            Assert.That(row.Display, Does.Contain("1 new recipe"));
            Assert.That(row.Hint, Does.Contain("rough field haft").And.Not.Contain("retired-recipe"));
            Assert.True(ChooseRow(row, 10, 11));
            Assert.That(known.KnownIds, Is.EqualTo(new[] { "bandage", "shape_haft" }));
            Assert.False(known.KnowsAll);
            Assert.AreEqual((10, 11), Zone.GetEntityPosition(book));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void AQuotedGroundReadCannotFollowItsBookToAnotherCellOrThePack(bool duringAction, bool intoPack)
        {
            var book = InspectableBook("GodRecipeBook");
            var row = GroundReading(book);
            Assert.False(row.IsDisabled);
            int hp = Actor.GetStatValue("Hitpoints");
            int tick = Clock.TickCount;
            bool moved = false;
            void Relocate()
            {
                moved = intoPack ? Zone.RemoveEntity(book) && Pack.AddObject(book) : Zone.MoveEntity(book, 11, 10);
                if (duringAction) Actor.GetStat("Hitpoints").BaseValue -= 3;
            }

            if (duringAction) Actor.AddPart(new GroundReadProbe { Interrupt = Relocate });
            else Relocate();

            Assert.False(Act(book, row.Command));
            Assert.True(moved);
            Assert.AreEqual(hp - (duringAction ? 3 : 0), Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(intoPack ? (-1, -1) : (11, 10), Zone.GetEntityPosition(book));
            Assert.AreSame(intoPack ? Actor : null, book.GetPart<PhysicsPart>().InInventory);
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
            Assert.False(MessageLog.HasPendingAnnouncement);
            Assert.AreEqual(tick, Clock.TickCount);
        }

        [TestCase("unseen")]
        [TestCase("hidden book")]
        [TestCase("out of reach")]
        [TestCase("stunned reader")]
        public void AnOldReadRowCannotBypassCurrentDisclosureReachOrActionBlock(string changed)
        {
            var book = InspectableBook("LanternOilRecipe");
            var quote = GroundReading(book);
            switch (changed)
            {
                case "unseen": Zone.GetEntityCell(book).IsVisible = false; break;
                case "hidden book": book.GetPart<RenderPart>().Visible = false; break;
                case "out of reach": Assert.True(Zone.MoveEntity(Actor, 10, 9)); break;
                case "stunned reader": Assert.True(Actor.ApplyEffect(new StunnedEffect(duration: 3))); break;
            }

            Assert.False(WorldInteractionSystem.GatherActions(book, Actor).Any(row => row.Name == RecipeBookPart.ReadCommand && !row.IsDisabled));
            Assert.False(Act(book, quote.Command));
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [TestCase("private")]
        [TestCase("merchant stock")]
        [TestCase("locked chest")]
        public void BooksInPrivateCustodyCannotTeachThroughTheWorld(string custody)
        {
            var book = InspectableBook("LanternOilRecipe");
            var quote = GroundReading(book);
            if (custody == "locked chest")
            {
                var box = Place("Chest").GetPart<ContainerPart>();
                Assert.True(Zone.RemoveEntity(book));
                Assert.True(box.AddItem(book));
                box.Locked = true;
                Assert.Contains(book, box.Contents);
            }
            else if (custody == "merchant stock")
            {
                var merchant = Place("Merchant");
                Assert.True(Zone.RemoveEntity(book));
                Assert.True(merchant.GetPart<InventoryPart>().AddObject(book));
                Assert.AreSame(merchant, book.GetPart<PhysicsPart>().InInventory);
            }
            else book.SetTag("Owned");

            Assert.False(WorldInteractionSystem.GatherActions(book, Actor).Any(row => row.Name == RecipeBookPart.ReadCommand && !row.IsDisabled));
            Assert.False(Act(book, quote.Command));
            Assert.False(Act(book, RecipeBookPart.ReadCommand));
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        [Test]
        public void AWeaponSchematicOnTheGroundDoesNotOfferRecipeBookLessons()
        {
            var schematic = InspectableBook("SchematicHonedEdge");
            Assert.False(schematic.HasPart<RecipeBookPart>());
            Assert.False(WorldInteractionSystem.GatherActions(schematic, Actor)
                .Any(row => row.Name == RecipeBookPart.ReadCommand));
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ADepletedGroundBookCannotTeachEvenIfItWasPreviouslyQuoted(bool depletedDuringRead)
        {
            var book = InspectableBook("LanternOilRecipe");
            var stack = book.GetPart<StackerPart>();
            if (stack == null)
            {
                stack = new StackerPart();
                book.AddPart(stack);
            }
            var quote = GroundReading(book);
            Assert.False(quote.IsDisabled);
            int health = Actor.GetStatValue("Hitpoints");
            if (depletedDuringRead)
                Actor.AddPart(new GroundReadProbe { Interrupt = () =>
                {
                    stack.StackCount = 0;
                    Actor.GetStat("Hitpoints").BaseValue -= 3;
                } });
            else
            {
                stack.StackCount = 0;
                Assert.False(WorldInteractionSystem.GatherActions(book, Actor)
                    .Any(row => row.Name == RecipeBookPart.ReadCommand && !row.IsDisabled));
            }

            Assert.False(Act(book, quote.Command));
            Assert.AreEqual(0, stack.StackCount);
            Assert.AreEqual(health - (depletedDuringRead ? 3 : 0), Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual((10, 11), Zone.GetEntityPosition(book));
            Assert.False(Actor.HasPart<RecipeKnowledgePart>());
            Assert.False(MessageLog.HasPendingAnnouncement);
        }

        private Entity InspectableBook(string blueprint)
        {
            MessageLog.Clear();
            var book = Carry(blueprint);
            PutBookOnFloor(book);
            return book;
        }

        private void PutBookOnFloor(Entity book)
        {
            Assert.True(Pack.RemoveObject(book));
            Assert.True(Zone.AddEntity(book, 10, 11));
            foreach (var cell in new[] { Zone.GetCell(10, 10), Zone.GetCell(10, 11), Zone.GetCell(11, 10) })
                cell.IsVisible = cell.Explored = true;
        }

        private InventoryAction GroundReading(Entity book)
        {
            var cell = Zone.GetEntityCell(book);
            Assert.NotNull(cell);
            var row = CellMenu(cell.X, cell.Y).SingleOrDefault(action => action.Name == RecipeBookPart.ReadCommand);
            Assert.NotNull(row, "The visible adjacent book needs a read action on its normal world menu.");
            return row;
        }

        private sealed class GroundReadProbe : Part
        {
            public int PaidTurns, Pickups;
            public Action Interrupt;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EndTurn") PaidTurns++;
                if (e.ID == "BeforePickup") Pickups++;
                if (e.ID == "AfterInventoryAction") Interrupt?.Invoke();
                return true;
            }
        }

        [Test]
        public void WorkbenchRecognizesOnlyACraftedHoeAndOnlyWhenTheActionCommits()
        {
            var previous = StoryletPart.Current;
            var player = StoryletPart.LocalPlayer;
            try
            {
                var journal = StoryletPart.Current = new StoryletPart();
                StoryletPart.LocalPlayer = Actor;
                var lesson = GuidedLesson.All.Single(entry => entry.Id == GuidedLesson.Workbench);
                var book = LessonBook("make_wooden_hoe");
                Carry("WoodenHoe");
                lesson.Toggle(Actor);
                Assert.False(journal.IsQuestCompleted(lesson.Id));
                Assert.That(lesson.Next(Actor).Direction, Does.Contain("Read"));
                Assert.True(Act(book, Reading(book).Command));
                var wood = Carry("SalvagedTimber");
                const string craft = "PrepareRecipe|make_wooden_hoe";
                wood.GetPart<StackerPart>().StackCount = 1;
                Assert.False(Act(wood, craft));
                Assert.True(journal.IsQuestActive(lesson.Id));
                wood.GetPart<StackerPart>().StackCount = 2;
                Assert.That(lesson.Next(Actor).Direction, Does.Contain("Tools & gear"));
                Assert.True(Act(wood, craft));
                Assert.True(journal.IsQuestCompleted(lesson.Id));
                Assert.AreEqual(2, Count("WoodenHoe"));
            }
            finally { StoryletPart.Current = previous; StoryletPart.LocalPlayer = player; }
        }

        private Entity LessonBook(string ids)
        {
            MessageLog.Clear();
            var book = Carry(RecipeBookPart.StarterBlueprint);
            var lessons = book.GetPart<RecipeBookPart>();
            lessons.TeachAll = false;
            lessons.RecipeIds = ids;
            return book;
        }

        private InventoryAction Reading(Entity book) => Actions(book).Single(row => row.Name == RecipeBookPart.ReadCommand);

        private sealed class DropDuringRead : Part
        {
            public Entity Book;
            public Zone Zone;
            public bool Dropped;

            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID != "AfterInventoryAction") return true;
                ParentEntity.GetStat("Hitpoints").BaseValue -= 3;
                Dropped = ParentEntity.GetPart<InventoryPart>().RemoveObject(Book) && Zone.AddEntity(Book, 10, 11);
                return true;
            }
        }
    }

    public abstract class CraftingFlowFixture : StackIdentityFixture
    {
        protected InventoryUI UI; protected Entity Player, Steel, Iron, Oak, Leather, Station; protected Zone Zone;
        EntityFactory _oldForge, _oldStill; Camera _camera; readonly List<Camera> _oldMainCameras = new List<Camera>();
        protected InventoryPart Inventory => Player.GetPart<InventoryPart>();
        [SetUp] public void SetupUI()
        {
            _oldForge = ForgePart.Factory; _oldStill = AlchemyStillPart.Factory; ForgePart.Factory = AlchemyStillPart.Factory = Factory;
            Player = Actor(); Inventory.MaxWeight = -1; Zone = new Zone("CraftingFlow"); Assert.IsTrue(Zone.AddEntity(Player, 10, 10));
            Station = Item("TinkersForge"); Assert.IsTrue(Zone.AddEntity(Station, 11, 10));
            Steel = Carry("SteelBladeComponent"); Iron = Carry("IronSpikeComponent"); Oak = Carry("OakHaftComponent"); Leather = Carry("LeatherBindingComponent");
            UI = new GameObject("Crafting flow test").AddComponent<InventoryUI>(); UI.PlayerEntity = Player; UI.CurrentZone = Zone; UI.EntityFactory = Factory; UI.Open(); Set("_panel", 4); Call("Rebuild");
        }
        [TearDown] public void CleanupUI()
        {
            if (UI != null) { UI.Close(); UnityEngine.Object.DestroyImmediate(UI.gameObject); }
            if (_camera != null) UnityEngine.Object.DestroyImmediate(_camera.gameObject);
            foreach (var camera in _oldMainCameras) if (camera != null) camera.tag = "MainCamera"; _oldMainCameras.Clear();
            ForgePart.Factory = _oldForge; AlchemyStillPart.Factory = _oldStill;
        }
        protected Entity Carry(string bp, int quantity = 2)
        { var item = Item(bp); item.GetPart<StackerPart>().StackCount = quantity; Assert.IsTrue(Inventory.AddObject(item)); Assert.IsTrue(Inventory.Contains(item)); return item; }
        protected object Get(string field) => typeof(InventoryUI).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(UI);
        protected void Set(string field, object value) => typeof(InventoryUI).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(UI, value);
        protected object Call(string name, params object[] args)
        { var method = typeof(InventoryUI).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic); Assert.NotNull(method, name); return method.Invoke(UI, args); }
        protected static object Field(object owner, string name) => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(owner);
        protected int Row(Entity item)
        { var rows = (IList)Get("_craftRows"); for (int i = 0; i < rows.Count; i++) if (ReferenceEquals(Field(rows[i], "Item"), item)) return i; Assert.Fail("Actual carried item must have a crafting row."); return -1; }
        protected void Pick(Entity item) { Set("_craftCursorIndex", Row(item)); Call("ToggleCraftPickUnderCursor"); }
        protected void BrewMode()
        { var f = typeof(InventoryUI).GetField("_craftingMode", BindingFlags.Instance | BindingFlags.NonPublic); f.SetValue(UI, Enum.Parse(f.FieldType, "Brew")); Call("Rebuild"); }
        protected int Hit(int x, int y) => (int)Call("GetCraftingRowAtGrid", new Vector2Int(x, y));
        protected void PointerAt(int x, int y)
        {
            if (_camera == null)
            {
                foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (camera.CompareTag("MainCamera")) { _oldMainCameras.Add(camera); camera.tag = "Untagged"; }
                _camera = new GameObject("Crafting pointer test").AddComponent<Camera>(); _camera.tag = "MainCamera"; _camera.orthographic = true; _camera.orthographicSize = 22.5f; _camera.transform.position = new Vector3(40, 22.5f, -10);
            }
            Vector3 actual = _camera.ScreenToWorldPoint(Input.mousePosition); Vector3 desired = new Vector3(x + .5f, 44 - y + .5f, actual.z);
            _camera.transform.position += desired - actual;
            Assert.AreEqual(new Vector2Int(x, y), (Vector2Int)Call("MouseToGrid"), "Existing legacy pointer must land on the test cell.");
        }
    }
    public class GameAuditCraftingFlowTests : CraftingFlowFixture
    {
        [TestCase(false)] [TestCase(true)] public void SelectingAnotherBladeUnifiesPreviewAndPackOrStationOutput(bool station)
        {
            Pick(Steel); Pick(Iron); Pick(Oak); Pick(Leather);
            Assert.IsFalse(CraftingMarkPart.IsMarked(Steel)); Assert.IsTrue(CraftingMarkPart.IsMarked(Iron)); Assert.AreSame(Iron, Get("_pickedBlade"));
            var preview = (ForgePreview)Get("_forgePreview"); Assert.IsTrue(preview.IsComplete);
            if (station)
            {
                var e = GameEvent.New("InventoryAction"); e.SetParameter("Actor", (object)Player); e.SetParameter("Zone", (object)Zone); e.SetParameter("Command", "CraftKit");
                try { Station.FireEvent(e); } finally { e.Release(); }
            }
            else Call("ExecuteCraft", false);
            var weapon = Inventory.Objects.Single(i => i.GetPart<WeaponAssemblyPart>() != null);
            Assert.AreEqual("IronSpikeComponent", weapon.GetPart<WeaponAssemblyPart>().BladeBlueprint); Assert.AreEqual(preview.BaseDamage, weapon.GetPart<MeleeWeaponPart>().BaseDamage);
            Assert.AreEqual(2, Steel.GetPart<StackerPart>().StackCount); Assert.AreEqual(1, Iron.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, Oak.GetPart<StackerPart>().StackCount); Assert.AreEqual(1, Leather.GetPart<StackerPart>().StackCount);
        }
        [Test] public void PickingSelectedRowAgainClearsOnlyThatGroup()
        { Pick(Steel); Pick(Oak); Pick(Leather); Pick(Steel); Assert.IsFalse(CraftingMarkPart.IsMarked(Steel)); Assert.IsNull(Get("_pickedBlade")); Assert.IsTrue(CraftingMarkPart.IsMarked(Oak)); Assert.IsTrue(CraftingMarkPart.IsMarked(Leather)); }
        [Test] public void AlternativeHaftSelectionPreservesBladeAndBinding()
        { var willow = Carry("WillowHaftComponent"); Call("Rebuild"); Pick(Steel); Pick(Leather); Pick(Oak); Pick(willow); Assert.IsFalse(CraftingMarkPart.IsMarked(Oak)); Assert.AreSame(willow, Get("_pickedHaft")); Assert.IsTrue(CraftingMarkPart.IsMarked(Steel)); Assert.IsTrue(CraftingMarkPart.IsMarked(Leather)); }
        [Test] public void ActualQuenchMediaAreExclusiveButReagentsRemainMultiple()
        {
            var weak = Brew(Player, false, false); var strong = Brew(Player, false, true); Call("Rebuild"); Pick(weak); Pick(strong);
            Assert.IsFalse(CraftingMarkPart.IsMarked(weak)); Assert.IsTrue(CraftingMarkPart.IsMarked(strong)); Assert.AreSame(strong, Get("_pickedQuench"));
            var a = Carry("GlimmerBrine"); var b = Carry("SparkRoot"); BrewMode(); Pick(a); Pick(b);
            Assert.IsTrue(CraftingMarkPart.IsMarked(a)); Assert.IsTrue(CraftingMarkPart.IsMarked(b)); CollectionAssert.AreEquivalent(new[] { a, b }, (IEnumerable)Get("_pickedReagents"));
            Assert.IsTrue(CraftingMarkPart.IsMarked(strong));
        }
        [TestCase(false)] [TestCase(true)] public void OpeningAnOldDuplicateSelectionKeepsTheStationWinner(bool quench)
        {
            var first = quench ? Brew(Player,false,false) : Steel; var last = quench ? Brew(Player,false,true) : Iron;
            CraftingMarkPart.Toggle(first); CraftingMarkPart.Toggle(last); var survivor = last.GetPart<CraftingMarkPart>();
            Assert.IsTrue(CraftingMarkPart.IsMarked(first)); Assert.IsTrue(CraftingMarkPart.IsMarked(last));
            Call("Rebuild"); Assert.IsFalse(CraftingMarkPart.IsMarked(first)); Assert.AreSame(survivor,last.GetPart<CraftingMarkPart>());
            Assert.AreSame(last,Get(quench?"_pickedQuench":"_pickedBlade"));
        }
        [TestCase(false)] [TestCase(true)] public void StaleRemovedRowCannotMarkUnownedItem(bool removed)
        { int row = Row(Steel); if (removed) Assert.IsTrue(Inventory.RemoveObject(Steel)); Set("_craftCursorIndex", row); Call("ToggleCraftPickUnderCursor"); Assert.AreEqual(!removed, CraftingMarkPart.IsMarked(Steel)); Assert.AreEqual(!removed, Inventory.Contains(Steel)); }
        [TestCase(false)] [TestCase(true)] public void HoverOverVisibleOakDoesNotSelectHiddenHeadEquipment(bool equipment)
        {
            Set("_panel", equipment ? 0 : 4); PointerAt(13, 9); Call("UpdateMouseHover");
            Assert.AreEqual(equipment ? 0 : 4, Get("_panel"));
            if (equipment) { var slots = (IList)Get("_equipSlots"); Assert.AreEqual("Head", Field(slots[(int)Get("_equipCursorIndex")], "ShortLabel")); }
            else Assert.AreEqual(Row(Oak), Get("_craftCursorIndex"));
            Assert.IsFalse(CraftingMarkPart.IsMarked(Oak)); Assert.IsNull(Get("_equipPopup"));
        }
        [TestCase(13,4)] [TestCase(13,7)] [TestCase(13,8)] [TestCase(13,10)] [TestCase(13,15)] [TestCase(47,9)] [TestCase(49,9)] [TestCase(52,9)] [TestCase(0,9)]
        public void HeadersSpacersNotesAndRightSideHaveNoCraftingHit(int x, int y)
        { Assert.AreEqual(-1, Hit(x, y)); }
        [Test] public void HitTestingUsesSectionSpacingAndScrolledVisibleRows()
        {
            Assert.AreEqual(Row(Steel), Hit(13,5)); Assert.AreEqual(Row(Iron), Hit(13,6)); Assert.AreEqual(Row(Oak), Hit(13,9)); Assert.AreEqual(Row(Leather), Hit(13,12));
            Set("_craftScrollOffset", 3); Call("BuildCraftingLayout"); Assert.AreEqual(Row(Oak), Hit(13,5)); Assert.AreEqual(-1, Hit(13,6)); Assert.AreEqual(Row(Leather), Hit(13,8));
        }
        [Test] public void ParkedPointerDoesNotUndoKeyboardSelection()
        {
            PointerAt(13,5); Call("UpdateMouseHover"); Assert.AreEqual(Row(Steel), Get("_craftCursorIndex"));
            Call("MoveCraftCursor", 1); Assert.AreEqual(Row(Iron), Get("_craftCursorIndex")); Call("UpdateMouseHover"); Assert.AreEqual(Row(Iron), Get("_craftCursorIndex"));
            PointerAt(13,9); Call("UpdateMouseHover"); Assert.AreEqual(Row(Oak), Get("_craftCursorIndex")); Assert.IsFalse(CraftingMarkPart.IsMarked(Oak));
        }
        [TestCase(false)] [TestCase(true)] public void ExplicitPointerClickSelectsAndTogglesOnlyVisibleItem(bool header)
        {
            int y = header ? 8 : 9; Call("HandleCraftingClick", new Vector2Int(13,y)); Assert.AreEqual(!header, CraftingMarkPart.IsMarked(Oak)); Assert.IsNull(Get("_equipPopup")); Assert.AreEqual(4, Get("_panel"));
            Call("HandleCraftingClick", new Vector2Int(13,y)); Assert.IsFalse(CraftingMarkPart.IsMarked(Oak));
        }
    }

    public class InventoryPackRecipesTests : CraftingFlowFixture
    {
        object CurrentRow => ((IList)Get("_craftRows"))[(int)Get("_craftCursorIndex")];
        InventoryAction CurrentAction => (InventoryAction)Field(CurrentRow, "RecipeAction");
        Array Materials => (Array)Field(CurrentRow, "Materials");

        void SelectGear(string product, string binding = null)
        {
            string id = "tinker:" + TinkerRecipeRegistry.GetAllRecipes().First(r =>
                GearMaking.IsBuild(r) && r.Blueprint == product && r.Needs.Count > 0).ID;
            var rows = (IList)Get("_craftRows");
            int index = Enumerable.Range(0, rows.Count).Single(i =>
                Field(rows[i], "RecipeAction") is InventoryAction action && action.RecipeId == id
                    && action.GearPlan?.Binding == binding);
            Set("_craftCursorIndex", index);
            Call("Render");
        }

        void ClickMaterial(string name)
        {
            int index = Enumerable.Range(0, Materials.Length).Single(i => (string)Field(Materials.GetValue(i), "Name") == name);
            var hit = ((IList)Get("_ledgerHits")).Cast<object>().Single(h =>
                Field(h, "Kind").ToString() == "CraftMaterial" && (int)Field(h, "Index") == index);
            Call("ActivateLedgerHit", hit);
        }

        [TestCase("CampBox", "make_camp_box", "SalvagedTimber", 4)]
        [TestCase("FieldSatchel", "make_field_satchel", "KnotflaxCord", 2)]
        public void OtherRecipeUsesTheVisibleBookAndActualSuppliesEvenInAClosedSection(
            string product, string simple, string material, int count)
        {
            string id = "tinker:" + TinkerRecipeRegistry.GetAllRecipes().Single(r =>
                GearMaking.IsBuild(r) && r.Blueprint == product && r.Needs.Count > 0).ID;
            var book = new RecipeKnowledgePart { KnownIds = new[] { id, "make_wooden_chest" } };
            Player.AddPart(book);
            OpenRecipes();
            ((HashSet<PackRecipeCategory>)Get("_openRecipeSections")).Remove(PackRecipeCategory.Storage);

            string Preview()
            {
                Call("Rebuild");
                SelectGear(product);
                Assert.True(CurrentAction.IsDisabled);
                Assert.False(((IList)Get("_craftRows")).Cast<object>().Any(row =>
                    (Field(row, "RecipeAction") as InventoryAction)?.RecipeId == simple));
                string detail = (string)Call("PackRecipeDescription", false, false);
                StringAssert.Contains(detail, (string)Call("SelectedPackRecipeDetails"));
                return detail;
            }

            Assert.That(Preview(), Does.Not.Contain("Storage"));
            book.KnownIds = new[] { id, simple };
            Assert.That(Preview(), Does.Contain("Another recipe in Storage").And.Not.Contain("Another recipe in Storage (available)"));
            var stock = Carry(material, count);
            var previousFactory = SeedPart.Factory;
            try
            {
                SeedPart.Factory = null;
                Assert.That(Preview(), Does.Not.Contain("Another recipe in Storage (available)"));
                SeedPart.Factory = Factory;
                Assert.That(Preview(), Does.Contain("Another recipe in Storage (available)"));
                Call("ExecutePackRecipe", KeyCode.Return);
                Assert.AreEqual(count, stock.GetPart<StackerPart>().StackCount);
                Assert.False(Inventory.Objects.Any(i => i.BlueprintName == product));
                Assert.False(UI.ConsumePendingEverydayTurn());
                stock.GetPart<StackerPart>().StackCount--;
                Assert.That(Preview(), Does.Contain("Another recipe in Storage").And.Not.Contain("Another recipe in Storage (available)"));
                book.KnownIds = new[] { id };
                Assert.That(Preview(), Does.Not.Contain("Storage"));
            }
            finally { SeedPart.Factory = previousFactory; }
        }

        [Test]
        public void ABookAloneLetsMeCompareASpearWithoutLearningOrSpendingAnything()
        {
            string id = TinkerRecipeRegistry.GetAllRecipes().First(r => r.Blueprint == "Spear" && r.Needs.Count > 0).ID;
            var book = new RecipeKnowledgePart { KnownIds = new[] { "tinker:" + id } };
            Player.AddPart(book);
            var before = Inventory.Objects.ToArray();
            OpenRecipes();
            SelectGear("Spear");
            Assert.AreEqual(4, Materials.Length);
            Assert.AreEqual(1, ((IList)Get("_craftRows")).Cast<object>().Count(r => Field(r, "RecipeAction") != null));
            Call("OpenLedgerCommands");
            var commands = (IList)Get("_ledgerCommands");
            int preview = Enumerable.Range(0, commands.Count).Single(i => (string)Field(commands[i], "Label") == "Preview Tepuibone");
            Call("ExecuteLedgerCommand", preview);
            Assert.AreEqual("Tepuibone", CurrentAction.GearPlan.Swap.Use);
            ClickMaterial("Bone");
            Assert.AreEqual(4, Field(CurrentRow, "RecipeWeight"));
            Assert.True(CurrentAction.IsDisabled);
            Assert.That(CurrentAction.Command, Does.StartWith(InventoryAction.DisabledCommandPrefix));
            string details = UI.SelectedDecisionDetails();
            Assert.That(details, Does.Contain("Bone spear").And.Contain("porous").And.Contain("2 × bone")
                .And.Contain("Cutting tool").And.Not.Contain("dip").And.Not.Contain("venom"));
            Assert.AreEqual("Bone", CurrentAction.GearPlan.Swap.Use, "F1 must retain the preview.");
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.False(UI.ConsumePendingPackRecipeTurn());
            CollectionAssert.AreEqual(before, Inventory.Objects);
            CollectionAssert.AreEqual(new[] { "tinker:" + id }, book.KnownIds);
        }

        [Test]
        public void ComparingMaterialsKeepsBindingAndOnlyTheSelectedOfferCanSpend()
        {
            var blanks = Carry("RecoveredIronBlank", 1);
            Carry("Bone", 2); Carry("SalvagedTimber", 4); Carry("KnotflaxCord", 4);
            Inventory.AddObject(Item("Dagger"));
            OpenRecipes();
            SelectGear("Spear", "LeatherBindingComponent");
            ClickMaterial("Iron");
            Assert.That(CurrentAction.RecipeEffects, Does.Contain("Hit bonus: +1").And.Contain("Penetration bonus: +2"));
            Call("ToggleCraftPickUnderCursor");
            Assert.AreEqual("ChoirIron", CurrentAction.GearPlan.Swap.Use);
            Assert.That(CurrentAction.RecipeEffects, Does.Contain("+6 damage").And.Not.Contain("tagged"));
            Assert.False(UI.ConsumePendingPackRecipeTurn());
            ClickMaterial("Bone");
            Assert.That(CurrentAction.RecipeEffects, Does.Contain("Hit bonus: +1").And.Contain("Penetration bonus: +1"));
            Assert.AreEqual("leather-bound bone spear", CurrentAction.RecipeResult);
            Assert.IsFalse(CurrentAction.IsDisabled, CurrentAction.DisabledReason);
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.True(UI.ConsumePendingPackRecipeTurn());
            Assert.AreEqual("leather-bound bone spear", Inventory.Objects.Single(e => e.BlueprintName == "Spear").GetDisplayName());
            Assert.True(Inventory.Contains(blanks));
            Assert.False(Inventory.Objects.Any(e => e.BlueprintName == "Bone"));
            UI.RefreshAfterPackRecipe();
            Assert.AreEqual("Bone", CurrentAction.GearPlan.Swap.Use);
            Assert.True(CurrentAction.IsDisabled);
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.False(UI.ConsumePendingPackRecipeTurn());
            Assert.True(Inventory.Contains(blanks));
        }

        [Test]
        public void EveryComparedMaterialAgreesWithItsFinishedEquipment()
        {
            Player.AddPart(new RecipeKnowledgePart { KnowsAll = true });
            OpenRecipes();
            var before = Inventory.Objects.ToArray();
            int count = 0;
            foreach (object row in (IList)Get("_craftRows"))
            {
                if (Field(row, "Materials") is not Array choices) continue;
                foreach (var choice in choices)
                {
                    var option = Field(choice, "Row");
                    var action = (InventoryAction)Field(option, "RecipeAction");
                    var plan = action.GearPlan;
                    var made = Item(plan.Recipe.Blueprint);
                    Assert.True(plan.Apply(made), plan.Label);
                    Assert.AreEqual(made.GetPart<PhysicsPart>().Weight, Field(option, "RecipeWeight"), plan.Label);
                    if (made.GetPart<MeleeWeaponPart>() is { } weapon)
                    {
                        Assert.AreEqual(weapon.PenBonus, Field(choice, "Pen"), plan.Label);
                        Assert.AreEqual(weapon.BaseDamage, Field(choice, "Damage"), plan.Label);
                    }
                    else
                    {
                        var armor = made.GetPart<ArmorPart>();
                        Assert.AreEqual(armor.AV, Field(choice, "Armor"), plan.Label);
                        Assert.AreEqual(armor.DV, Field(choice, "Dodge"), plan.Label);
                    }
                    count++;
                }
            }
            Assert.Greater(count, 30);
            TestContext.WriteLine("Compared " + count + " gear variants with their products.");
            CollectionAssert.AreEqual(before, Inventory.Objects);
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void RemovingTheQuotedMaterialCannotSpendTheOtherOne()
        {
            var iron = Carry("RecoveredIronBlank", 1);
            var bone = Carry("Bone", 2);
            Carry("KnotflaxCord", 1);
            Inventory.AddObject(Item("ShortSword"));
            OpenRecipes();
            SelectGear("Dagger");
            ClickMaterial("Bone");
            Assert.False(CurrentAction.IsDisabled);
            Assert.True(Inventory.RemoveObject(bone));
            var before = Inventory.Objects.ToArray();
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.False(UI.ConsumePendingEverydayTurn());
            Assert.True(Inventory.Contains(iron));
            CollectionAssert.AreEqual(before, Inventory.Objects);
            Assert.AreEqual("Bone", CurrentAction.GearPlan.Swap.Use);
        }

        [Test]
        public void AFocusedMaterialCannotSpendAnotherByComparison()
        {
            Carry("RecoveredIronBlank", 1); Carry("KnotflaxCord", 2); Carry("SalvagedTimber", 2);
            var bone = Carry("Bone", 1);
            FocusIngredient(bone);
            SelectGear("Spear");
            Assert.AreEqual("Bone", CurrentAction.GearPlan.Swap.Use);
            ClickMaterial("Iron");
            Assert.True(CurrentAction.IsDisabled);
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.False(UI.ConsumePendingEverydayTurn());
            Assert.False(Inventory.Objects.Any(e => e.BlueprintName == "Spear"));
            Assert.True(Inventory.Contains(bone));
        }

        [Test]
        public void StoredBoneShowsItsOwnNeedsAndComparingIronCannotWithdrawIt()
        {
            var holder = Item("FieldSatchel");
            Inventory.AddObject(holder);
            var bone = Carry("Bone", 2);
            Assert.True(CarriedStorage.TryDeposit(Player, holder, bone, Zone, out var reason), reason);
            Call("ExecuteLedgerCommand", StoredCraftOption(holder, bone));
            SelectGear("Spear");
            Assert.AreEqual("Bone", CurrentAction.GearPlan.Swap.Use);
            ClickMaterial("Iron");
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.True(holder.GetPart<ContainerPart>().Contents.Contains(bone));
            Assert.False(UI.ConsumePendingEverydayTurn());
            ClickMaterial("Bone");
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.True(Inventory.Contains(bone));
            Assert.AreEqual("Bone", CurrentAction.GearPlan.Swap.Use);
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [TestCase("IronHelmet", "Tepuibone", 3, "Speed: -5")]
        [TestCase("LeatherArmor", "Shell", 2, "Acid resistance: -15")]
        [TestCase("LongSword", "Choir-iron", 3, "+6 damage")]
        public void OnlyCompatibleMaterialsAppearAndTheirTradeoffsAreVisible(string product, string material, int options, string effect)
        {
            Player.AddPart(new RecipeKnowledgePart { KnowsAll = true });
            OpenRecipes();
            SelectGear(product);
            Assert.AreEqual(options, Materials.Length);
            ClickMaterial(material);
            Canvas.ForceUpdateCanvases();
            var words = UI.GetComponentsInChildren<SkillScreenText>(false).Select(label => label.Content).ToArray();
            Assert.True(words.Any(line => line.Contains(effect)), string.Join("|", words));
            Assert.True(words.Any(line => line == "> " + material));
            Assert.True(words.Any(line => line == "0/" + CurrentAction.GearPlan.Needs[0].Count));
            Assert.That(UI.SelectedDecisionDetails(), Does.Contain(effect));
            SelectGear("AcidworkerApron");
            Assert.Null(Materials);
        }

        const string Haft = "PrepareRecipe|shape_haft";
        const string Binding = "PrepareRecipe|braid_binding";
        const string Bandage = "PrepareRecipe|bandage";
        const string Satchel = "PrepareRecipe|make_field_satchel";

        [Test]
        public void FishCuringShowsBothIngredientsOneInstructionAndAMakeButton()
        {
            var previous = MaterialReactionResolver.Factory;
            try
            {
                MaterialReactionResolver.Factory = Factory;
                var fish = Carry("LakePerch", 2);
                Carry("PaleSalt", 1);
                OpenRecipes();
                var rows = (IList)Get("_craftRows");
                int index = Enumerable.Range(0, rows.Count).Single(i =>
                    (Field(rows[i], "RecipeAction") as InventoryAction)?.RecipeId == "cure:SaltCuredPerch");
                Set("_craftCursorIndex", index);
                var action = (InventoryAction)Field(rows[index], "RecipeAction");
                Assert.AreEqual(1, Field(rows[index], "RecipeWeight"));
                Assert.That(ReadIngredients(action, fish), Is.EquivalentTo(new[]
                {
                    ("Fresh perch (either species)", 2, 2), ("pale-salt", 1, 1)
                }));
                string body = (string)Call("PackRecipeDetailsBody");
                Assert.AreEqual(1, body.Split(new[] { "Use 2 lake perch" }, StringSplitOptions.None).Length - 1);
                Assert.AreEqual("Make", Call("get_PackRecipeCommitLabel"));
            }
            finally { MaterialReactionResolver.Factory = previous; }
        }

        [TestCase(0, "0 / 2", "LRed")]
        [TestCase(1, "1 / 2", "LGold")]
        [TestCase(2, "2 / 2", "LGreen")]
        public void RecipeShowsStationAboveIngredientsAndColorsTheAvailableAmount(int quantity, string amount, string paletteField)
        {
            Player.AddPart(new RecipeKnowledgePart { KnowsAll = true });
            if (quantity > 0) Carry("FireClay", quantity);
            OpenRecipes();
            var rows = (IList)Get("_craftRows");
            int index = Enumerable.Range(0, rows.Count).Single(i =>
                (Field(rows[i], "RecipeAction") as InventoryAction)?.RecipeId == "make_clay_flask");
            Set("_craftCursorIndex", index);
            Call("Render");
            Canvas.ForceUpdateCanvases();
            var labels = UI.GetComponentsInChildren<SkillScreenText>(false);
            var tool = labels.Single(label => label.Content == "Working forge nearby");
            var ingredients = labels.Single(label => label.Content == "INGREDIENTS");
            var count = labels.Single(label => label.Content == amount);
            Assert.Greater(tool.rectTransform.anchoredPosition.y, ingredients.rectTransform.anchoredPosition.y);
            Assert.Greater(count.rectTransform.anchoredPosition.x, ingredients.rectTransform.anchoredPosition.x);
            var palette = typeof(InventoryUI).Assembly.GetType("CavesOfOoo.Rendering.LedgerPalette", true);
            Assert.AreEqual(palette.GetField(paletteField, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), count.color);
            Assert.AreEqual(1, Field(rows[index], "RecipeWeight"));
        }

        [TestCase(1, 1)]
        [TestCase(2, 0)]
        public void ProofingCountsOnlyAFlaskItCanActuallyFill(int flaskStack, int expected)
        {
            WithStockLiquids(() =>
            {
                var reagent = Give(Player, "FrostLichen");
                GiveFlask(flaskStack);
                var action = InventorySystem.GetActions(Player, reagent).Single(row => row.RecipeId == "proofing:cold");
                Assert.AreEqual(expected == 0, action.IsDisabled);
                Assert.AreEqual(("Compatible flask with room", expected, 1), ReadIngredients(action, reagent).Last());
                var vesselCount = typeof(BrewingService).GetMethod("VesselCount", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.AreEqual(flaskStack, vesselCount.Invoke(null, new object[] { Player }));
            });
        }

        [TestCase(430, 9)]
        [TestCase(32, 1)]
        public void ProofingListKeepsTheElementSourceAndDestinationReadable(int width, int glyph)
        {
            WithStockLiquids(() =>
            {
                Give(Player, "EmberFruit");
                Give(Player, "FireMoss");
                Give(Player, "GlimmerBrine");
                var garden = GiveFlask(1);
                var labeled = GiveFlask(1);
                garden.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 3, Text = "Garden water" });
                labeled.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 4, Text = "Long expedition supplies" });
                OpenRecipes();
                var rows = (IList)Get("_craftRows");
                var format = typeof(InventoryUI).GetMethod("PackRecipeListLabels", BindingFlags.NonPublic | BindingFlags.Static);
                var visible = new List<string>();
                foreach (var row in rows)
                {
                    if (Field(row, "RecipeAction") is not InventoryAction action || action.Name != "PressProofing" || action.IsDisabled) continue;
                    var labels = ((string Name, string Highlights))format.Invoke(null, new[] { row, width, glyph, glyph });
                    string name = labels.Name;
                    Assert.That(name.Length, Is.LessThanOrEqualTo(width / glyph), name);
                    StringAssert.StartsWith(action.RecipeTitle.Split('-')[0].ToLowerInvariant(), name.ToLowerInvariant());
                    var source = (Entity)Field(row, "Item");
                    StringAssert.Contains(source.GetPart<RenderPart>().DisplayName, name);
                    if (action.Command.EndsWith("|" + Uri.EscapeDataString(garden.ID), StringComparison.Ordinal))
                        StringAssert.Contains(glyph == 9 ? "Garden water" : "Garden", name);
                    else StringAssert.Contains("Long", name);
                    visible.Add(name);
                }
                Assert.AreEqual(8, visible.Count);
                Assert.AreEqual(visible.Count, visible.Distinct().Count(), string.Join(" / ", visible));
            });
        }

        [Test]
        public void RecipeRefreshKeepsTheExactProofingFlaskWhenItsVolumeChanges()
        {
            WithStockLiquids(() =>
            {
                var reagent = Carry("FrostLichen", 2);
                var flasks = new[] { GiveFlask(1), GiveFlask(1) };
                OpenRecipes();
                var rows = (IList)Get("_craftRows");
                var choices = Enumerable.Range(0, rows.Count)
                    .Where(i => (Field(rows[i], "RecipeAction") as InventoryAction)?.RecipeId == "proofing:cold").ToArray();
                Assert.AreEqual(2, choices.Length);
                int index = choices[1];
                var before = (InventoryAction)Field(rows[index], "RecipeAction");
                var destination = flasks.Single(item => before.Command.EndsWith("|" + Uri.EscapeDataString(item.ID), StringComparison.Ordinal));
                var other = flasks.Single(item => item != destination);
                Set("_craftCursorIndex", index);

                Call("ExecutePackRecipe", KeyCode.Return);
                Assert.True(UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(true, Call("ConsumePendingPackRecipeTurn"));
                Call("RefreshAfterPackRecipe");

                var selected = (InventoryAction)Field(rows[(int)Get("_craftCursorIndex")], "RecipeAction");
                Assert.True(UI.IsOpen);
                Assert.False(selected.IsDisabled);
                Assert.AreEqual(before.Command, selected.Command);
                Assert.AreNotEqual(before.Display, selected.Display);
                Assert.AreEqual(1, reagent.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(2, destination.GetPart<LiquidVesselPart>().Volume);
                Assert.Zero(other.GetPart<LiquidVesselPart>().Volume);
            });
        }

        private static void WithStockLiquids(Action run)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var initialized = typeof(LiquidRegistry).GetField("_initialized", flags);
            var registry = (Dictionary<string, LiquidDefinition>)typeof(LiquidRegistry).GetField("_byId", flags).GetValue(null);
            bool priorInitialized = LiquidRegistry.IsInitialized;
            var priorLiquids = new Dictionary<string, LiquidDefinition>(registry);
            try
            {
                LiquidRegistry.InitializeFromJsonSources(Resources.LoadAll<TextAsset>("Content/Data/LiquidDefinitions").Select(asset => asset.text));
                run();
            }
            finally
            {
                registry.Clear();
                foreach (var pair in priorLiquids) registry.Add(pair.Key, pair.Value);
                initialized.SetValue(null, priorInitialized);
            }
        }

        [TestCase(1, 12, 1, 1)]
        [TestCase(2, 12, 0, 0)]
        [TestCase(1, 1, 0, 1)]
        public void DistillationCountsOnlySeparateReceiversWithRoomForTheChosenYield(
            int flaskStack, int capacity, int waterReceivers, int crustReceivers)
        {
            var still = Item("AlchemyStill");
            Assert.True(Zone.AddEntity(still, 10, 11));
            var fire = Item("SpreadCookingCoals");
            fire.GetPart<FuelPart>().MaxFuel = 50;
            fire.GetPart<FuelPart>().FuelMass = 25;
            fire.GetPart<ThermalPart>().Temperature = 500;
            Assert.True(Zone.AddEntity(fire, 9, 10));
            Assert.True(Zone.AddEntity(Item("Floor"), 10, 10));
            var ground = Zone.GetEntityCell(Player);
            ground.IsVisible = ground.Explored = true;

            var feed = GiveFlask(1, 12, 4, "brine");
            GiveFlask(flaskStack, capacity);
            var worldActions = InventorySystem.GetActions(Player, still);
            var catalog = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.PackRecipeCatalog", true);
            var recipes = ((InventoryActionList)catalog.GetMethod("Build", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { Factory })).Actions;
            Check("still:distill-water", "DistillBrine", waterReceivers);
            Check("still:distill-crust", "DistillBrineKeepCrust", crustReceivers);

            void Check(string recipeId, string command, int expected)
            {
                Assert.AreEqual(expected > 0, worldActions.Any(row => row.Name == command && !row.IsDisabled));
                var action = recipes.Single(row => row.RecipeId == recipeId);
                var ingredients = ReadIngredients(action);
                Assert.AreEqual(("Separate empty flask", expected, 1), ingredients.Last());
                Assert.AreEqual(("Brine measures", 4, 4), ingredients.First());
            }

            feed.GetPart<LiquidVesselPart>().Volume = 2;
            var partial = ReadIngredients(recipes.Single(row => row.RecipeId == "still:distill-water"));
            Assert.AreEqual(("Brine measures", 2, 4), partial.First());
        }

        private List<(string Name, int Have, int Need)> ReadIngredients(InventoryAction action, Entity source = null)
        {
            var type = typeof(Entity).Assembly.GetType("CavesOfOoo.Core.PackRecipeRequirements", true);
            var requirements = type.GetMethod("Read", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { Factory, Player, action, source });
            return (List<(string Name, int Have, int Need)>)Field(requirements, "Ingredients");
        }

        private Entity GiveFlask(int count, int capacity = 12, int volume = 0, string liquid = "")
        {
            var item = Item("LiquidFlask");
            var vessel = item.GetPart<LiquidVesselPart>();
            vessel.Capacity = capacity;
            vessel.Volume = volume;
            vessel.LiquidId = liquid;
            if (item.GetPart<StackerPart>() is { } stack) stack.StackCount = count;
            else if (count > 1) item.AddPart(new StackerPart { StackCount = count });
            Assert.True(Inventory.AddObject(item));
            return item;
        }

        [Test]
        public void EnterOpensTheSelectedRecipeCategoryAndLeavesOtherCategoriesCollapsed()
        {
            Carry("SalvagedTimber");
            Carry("KnotflaxCord");
            SwitchToRecipes();
            var rows = (IList)Get("_craftRows");
            Assert.Greater(rows.Count, 1);
            Assert.True(rows.Cast<object>().All(row => (bool)Field(row, "IsHeader")));
            Call("ExecutePackRecipe", KeyCode.Return);
            var visible = rows.Cast<object>().Select(row => Field(row, "RecipeAction") as InventoryAction).Where(action => action != null).ToArray();
            Assert.NotZero(visible.Length);
            Assert.AreEqual(1, visible.Select(action => action.RecipeCategory).Distinct().Count());
            Assert.False(UI.ConsumePendingEverydayTurn());
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.True(rows.Cast<object>().All(row => (bool)Field(row, "IsHeader")));
        }

        [Test]
        public void StarterBookIsAReadableInventoryItem()
        {
            Assert.True(RecipeBookPart.GrantStarter(Player, Factory));
            Assert.False(RecipeBookPart.GrantStarter(Player, Factory));
            var book = Inventory.Objects.Single(item => item.BlueprintName == RecipeBookPart.StarterBlueprint);
            Assert.AreEqual(ItemCategory.Books, ItemCategory.GetCategory(book));
            var read = InventorySystem.GetActions(Player, book).Single(action => action.Command == RecipeBookPart.ReadCommand);
            Assert.That(read.Hint, Does.Contain("Crafting").And.Contain("need materials"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ContinueGrantsAWeightlessBookOnceWithoutTeachingRecipes(bool alreadyCarryingBook)
        {
            using var runtime = new HotbarSaveFixture();
            HotbarSaveFixture.Set(runtime.Bootstrap, "_factory", Factory);
            var oldSave = HotbarSaveFixture.MakeState(-1);
            var pack = new InventoryPart { MaxWeight = 0 };
            oldSave.Player.AddPart(pack);
            var original = alreadyCarryingBook ? Factory.CreateEntity(RecipeBookPart.StarterBlueprint) : null;
            if (original != null) Assert.True(pack.AddObject(original));

            var restored = HotbarSaveFixture.RoundTrip(oldSave);
            runtime.Bootstrap.ApplyLoadedGame(restored);
            var traveler = restored.Player;
            var restoredPack = traveler.GetPart<InventoryPart>();
            var book = restoredPack.Objects.Single(item => item.BlueprintName == RecipeBookPart.StarterBlueprint);
            if (original != null) Assert.That(book.ID, Is.EqualTo(original.ID));
            Assert.That(restoredPack.GetCarriedWeight(), Is.Zero);
            Assert.That(traveler.GetPart<RecipeKnowledgePart>()?.KnowsAll, Is.False);
            Assert.True(InventorySystem.GetActions(traveler, book).Any(action => action.Command == RecipeBookPart.ReadCommand));
            Assert.True(restoredPack.RemoveObject(book));

            var reloaded = HotbarSaveFixture.RoundTrip(runtime.Capture());
            runtime.Bootstrap.ApplyLoadedGame(reloaded);
            Assert.False(reloaded.Player.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == RecipeBookPart.StarterBlueprint));
            Assert.That(reloaded.Player.GetPart<RecipeKnowledgePart>()?.KnowsAll, Is.False);
        }

        [Test]
        public void ReadingTheBookUnlocksReferencesAndLiveActionsThenSurvivesContinue()
        {
            var timber = Carry("SalvagedTimber");
            Assert.True(RecipeBookPart.GrantStarter(Player, Factory));
            var book = Inventory.Objects.Single(item => item.BlueprintName == RecipeBookPart.StarterBlueprint);
            OpenRecipes();
            Assert.IsEmpty((IList)Get("_craftRows"), "Even carried timber should not reveal its recipes yet.");
            StringAssert.Contains("Read a recipe book", (string)Call("PackRecipeDetailsBody"));

            Assert.True(InventorySystem.PerformAction(Player, book, RecipeBookPart.ReadCommand, Zone));
            Assert.False(InventorySystem.PerformAction(Player, book, RecipeBookPart.ReadCommand, Zone));
            Assert.True(Inventory.RemoveObject(book), "The physical book survives reading.");
            Assert.True(Inventory.RemoveObject(Iron));
            Call("Rebuild");
            FindRecipe(timber, Haft);
            var rows = ((IList)Get("_craftRows")).Cast<object>()
                .Select(row => (InventoryAction)Field(row, "RecipeAction")).Where(action => action != null).ToArray();
            var pump = rows.Single(action => action.RecipeId == "make_hand_pump");
            Assert.True(pump.IsDisabled, "With no clay or binding the reference remains visible without an executable quote.");
            StringAssert.Contains("fire clay", pump.RecipeInstructions);
            Assert.AreEqual("recipe-reference", pump.DisabledCode);
            Assert.That(rows.Any(action => action.RecipeId == "cook:Starapple"));
            Assert.That(rows.Any(action => action.RecipeId == "brew:brew_burning"));
            Assert.That(rows.Any(action => action.RecipeId == "forge:assembly"));
            Assert.That(rows.Any(action => action.RecipeId.StartsWith("repair:", StringComparison.Ordinal)));
            Assert.That(rows.Single(action => action.RecipeId == "make_field_satchel").RecipeCategory,
                Is.EqualTo(PackRecipeCategory.Storage));
            Assert.That(rows.Single(action => action.RecipeId == "make_camp_box").RecipeCategory,
                Is.EqualTo(PackRecipeCategory.Storage));
            Assert.That(rows.Single(action => action.RecipeId == "make_wooden_chest").RecipeCategory,
                Is.EqualTo(PackRecipeCategory.Storage));
            Assert.That(rows.Single(action => action.RecipeId == "forge:quench").DisabledReason, Does.Contain("Forge"));
            Assert.That(rows.Single(action => action.RecipeId == "still:distill-water").Display,
                Does.Contain("4 brine").And.Contain("5 fuel"));
            Assert.That(rows.Single(action => action.RecipeId == "still:bake-clay").Display,
                Does.Contain("8 bog mire").And.Contain("10 fuel"));

            var replacement = PartRoundTripHelper.RoundTripEntityWithBodies(Player);
            Assert.True(replacement.GetPart<RecipeKnowledgePart>().KnowsAll);
            Assert.False(replacement.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == RecipeBookPart.StarterBlueprint));
        }

        [Test]
        public void TheGodRecipeBookListsTinkeringWithoutTeachingSchematics()
        {
            var bits = new BitLockerPart();
            Player.AddPart(bits);
            var knowledge = new RecipeKnowledgePart { KnowsAll = true, StarterBookGranted = true };
            Player.AddPart(knowledge);
            OpenRecipes();
            var rows = ((IList)Get("_craftRows")).Cast<object>()
                .Select(row => (InventoryAction)Field(row, "RecipeAction")).Where(action => action != null).ToArray();
            var recipes = TinkerRecipeRegistry.GetAllRecipes().Where(recipe => recipe.Needs.Count > 0).ToArray();
            var indexed = rows.Where(action => action.RecipeId?.StartsWith("tinker:") == true).ToArray();
            CollectionAssert.AreEquivalent(recipes.Select(recipe => "tinker:" + recipe.ID), indexed.Select(action => action.RecipeId));
            Assert.That(indexed.Single(action => action.RecipeId == "tinker:craft_dagger").Display, Does.Contain("1 × recovered iron blank").And.Contain("forge"));
            Assert.That(indexed.Single(action => action.RecipeId == "tinker:mod_sharp_melee").RecipePurpose, Does.Contain("penetration"));
            Assert.That(bits.GetKnownRecipes(), Is.Empty);
        }

        [Test]
        public void SatchelRecipeUsesTwoCordAndStoresGoodsThroughContinue()
        {
            var cord = Carry("KnotflaxCord", 3);
            var timber = Carry("SalvagedTimber", 2);
            // Cord that predates the storage recipes carries only the original two
            // permissions, and braid_binding is what lets it weave: the satchel row must
            // come from that fallback, not from the blueprint listing the satchel.
            var permissions = cord.GetPart<PreparationRecipePart>();
            Assert.That(permissions.RecipeIds.Split(','), Does.Contain("braid_binding").And.Contain("bandage"));
            Assert.That(permissions.RecipeIds.Split(','), Does.Not.Contain("make_field_satchel"),
                "The original permission on previously saved cord supports weaving.");
            permissions.RecipeIds = "braid_binding,bandage";
            var before = Inventory.GetCarriedWeight();
            var oldFactory = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                OpenRecipes();
                var row = FindRecipe(cord, Satchel);
                Assert.That(row.Action.RecipeCategory, Is.EqualTo(PackRecipeCategory.Storage));
                Assert.False(row.Action.IsDisabled);
                Set("_craftCursorIndex", row.Index);
                Call("ExecutePackRecipe", KeyCode.Return);
                Assert.True(UI.ConsumePendingEverydayTurn());
            }
            finally { SeedPart.Factory = oldFactory; }

            Assert.That(cord.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            var satchel = Inventory.Objects.Single(item => item.BlueprintName == "FieldSatchel");
            Assert.That(Inventory.GetCarriedWeight(), Is.EqualTo(before - 1));
            Assert.That(satchel.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(satchel.GetPart<ContainerPart>().MaxItems, Is.EqualTo(6));
            Assert.True(CarriedStorage.TryDeposit(Player, satchel, timber, Zone, out string refusal), refusal);
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(Player);
            var restoredSatchel = restored.GetPart<InventoryPart>().Objects.Single(item => item.ID == satchel.ID);
            Assert.True(CarriedStorage.TryBrowse(restored, restoredSatchel, out var contents));
            Assert.That(contents.Contents.Single().ID, Is.EqualTo(timber.ID));
            Assert.That(restored.GetPart<InventoryPart>().GetCarriedWeight(), Is.EqualTo(before - 1));
        }

        [TestCase(1, 50, "short-on-material")]
        [TestCase(2, -2, "over-capacity")]
        public void AnUnavailableSatchelRecipeSpendsNothing(int units, int room, string disabledCode)
        {
            var cord = Carry("KnotflaxCord", units);
            Inventory.MaxWeight = Inventory.GetCarriedWeight() + room;
            var oldFactory = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                OpenRecipes();
                var recipe = InventorySystem.GetActions(Player, cord).Single(action => action.RecipeId == "make_field_satchel");
                Assert.That(recipe.DisabledCode, Is.EqualTo(disabledCode));
                Assert.False(InventorySystem.PerformAction(Player, cord, Satchel, Zone));
            }
            finally { SeedPart.Factory = oldFactory; }
            Assert.That(cord.GetPart<StackerPart>().StackCount, Is.EqualTo(units));
            Assert.False(Inventory.Objects.Any(item => item.BlueprintName == "FieldSatchel"));
        }

        [Test]
        public void ABookCanTeachOneLessonWithoutRevealingTheOthers()
        {
            var timber = Carry("SalvagedTimber");
            Assert.True(RecipeBookPart.GrantStarter(Player, Factory));
            var book = Inventory.Objects.Single(item => item.BlueprintName == RecipeBookPart.StarterBlueprint);
            var text = book.GetPart<RecipeBookPart>();
            text.TeachAll = false;
            text.RecipeIds = "shape_haft";
            var oldFactory = HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory = Factory;
                Assert.True(InventorySystem.PerformAction(Player, book, RecipeBookPart.ReadCommand, Zone));
            }
            finally { HarvestablePart.Factory = oldFactory; }
            OpenRecipes();
            FindRecipe(timber, Haft);
            Assert.AreEqual(2, ((IList)Get("_craftRows")).Count, "One category and one learned recipe.");
            var restored = PartRoundTripHelper.RoundTripEntityWithBodies(Player).GetPart<RecipeKnowledgePart>();
            Assert.True(restored.Knows("shape_haft"));
            Assert.False(restored.Knows("make_camp_box"));
        }

        [TestCase(16, 17)] [TestCase(16, 16)] [TestCase(3, 11)]
        public void PreparationNamesEachTimberStackAndUsesOnlyTheSelectedOne(int first, int second)
        {
            var prior = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                var left = Carry("SalvagedTimber", first);
                var right = Item("SalvagedTimber");
                right.GetPart<StackerPart>().StackCount = second;
                Assert.True(Inventory.AddRetrievedObject(right));
                OpenRecipes();
                var rows = (IList)Get("_craftRows");
                var format = typeof(InventoryUI).GetMethod("PackRecipeListLabels", BindingFlags.NonPublic | BindingFlags.Static);
                var labels = new HashSet<string>();
                int selected = -1;
                for (int i = 0; i < rows.Count; i++)
                {
                    if (Field(rows[i], "RecipeAction") is not InventoryAction { RecipeId: "make_camp_box" } action) continue;
                    var item = (Entity)Field(rows[i], "Item");
                    var count = item.GetPart<StackerPart>().StackCount;
                    var label = ((string Name, string Highlights))format.Invoke(null, new[] { rows[i], 24, 1, 1 });
                    Assert.That(label.Name, Does.StartWith("Camp box").And.Contain("x" + count));
                    Assert.LessOrEqual(label.Name.Length, 24);
                    Assert.True(labels.Add(label.Name), "Each physical stack needs a distinct row.");
                    Assert.AreEqual(count < 4, action.IsDisabled);
                    if (item == right) selected = i;
                }
                Assert.AreEqual(2, labels.Count);
                Assert.GreaterOrEqual(selected, 0);
                Set("_craftCursorIndex", selected);
                Call("ExecutePackRecipe", KeyCode.Return);
                Assert.True(UI.ConsumePendingPackRecipeTurn());
                Assert.AreEqual(first, left.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(second - 4, right.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(1, Inventory.Objects.Count(i => i.BlueprintName == "CampBox"));
            }
            finally { SeedPart.Factory = prior; }
        }

        [Test]
        public void PackRecipesGroupTheSameActionsOfferedOnTimberAndCord()
        {
            var timber = Carry("SalvagedTimber");
            var cord = Carry("KnotflaxCord");
            var oldSeedFactory = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                OpenRecipes();
            }
            finally { SeedPart.Factory = oldSeedFactory; }

            var haft = FindRecipe(timber, Haft);
            var binding = FindRecipe(cord, Binding);
            var bandage = FindRecipe(cord, Bandage);
            Assert.AreEqual(haft.Category, binding.Category);
            Assert.AreNotEqual(binding.Category, bandage.Category);
            Assert.That(haft.Text, Is.EqualTo("rough field haft").IgnoreCase);
            Assert.That(binding.Text, Is.EqualTo("plain knotflax binding").IgnoreCase);
            Assert.That(bandage.Text, Is.EqualTo("knotflax bandage").IgnoreCase);
            CollectionAssert.AreEqual(new[] { "Strength cap 1" }, haft.Action.RecipeHighlights);
            Assert.IsNull(binding.Action.RecipeHighlights);
            CollectionAssert.AreEqual(new[] { "Stops bleeding" }, bandage.Action.RecipeHighlights);
            Set("_craftCursorIndex", haft.Index);
            Assert.That((string)Call("PackRecipeDetailsBody"),
                Does.StartWith("Use it as the handle when making a weapon.").And.Match(@"(?i)(?:str|strength) cap\s*:?\s*1"));
            Set("_craftCursorIndex", bandage.Index);
            Assert.That((string)Call("PackRecipeDetailsBody"),
                Does.StartWith("Apply it to a bleeding wound.").And.Contain("Stops bleeding when applied. Restores no health."));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void MakingAHaftSpendsOneSelectedUnitOrRefusesAStaleSource(bool sourceRemoved)
        {
            // Shaping a haft is an ordinary hand recipe. Move the fixture's
            // forge out of the scene so it cannot accidentally satisfy it.
            Zone.RemoveEntity(Station);
            var timber = Carry("SalvagedTimber");
            var alternate = Carry("KnotflaxCord");
            OpenRecipes();
            var recipe = FindRecipe(timber, Haft);
            Set("_craftCursorIndex", recipe.Index);

            Entity replacement = null;
            if (sourceRemoved)
            {
                Assert.True(Inventory.RemoveObject(timber));
                replacement = Carry("SalvagedTimber", 3);
            }

            var oldSeedFactory = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                Call("ExecuteCraft", false);
                if (sourceRemoved) Call("ExecuteCraft", false);
            }
            finally { SeedPart.Factory = oldSeedFactory; }

            int hafts = Inventory.Objects.Where(item => item.BlueprintName == "FieldHaftComponent")
                .Sum(item => item.GetPart<StackerPart>()?.StackCount ?? 1);
            Assert.AreEqual(sourceRemoved ? 0 : 1, hafts);
            Assert.AreEqual(sourceRemoved ? 2 : 1, timber.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(2, alternate.GetPart<StackerPart>().StackCount);
            if (sourceRemoved) Assert.AreEqual(3, replacement.GetPart<StackerPart>().StackCount);
            Assert.True(UI.IsOpen, "Recipes stays open after either a craft or a refusal.");
            Assert.AreEqual(!sourceRemoved, UI.ConsumePendingEverydayTurn());
            Assert.False(UI.ConsumePendingEverydayTurn(), "The action receipt is single-use.");
        }

        [Test]
        public void AStillRecipeExplainsTheMissingStationWithoutSpendingAnything()
        {
            var mendleaf = Carry("MendleafSprig");
            OpenRecipes();
            var rows = (IList)Get("_craftRows");
            for (int index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                if (!ReferenceEquals(mendleaf, Field(row, "Item"))
                    || Field(row, "RecipeAction") is not InventoryAction action || action.Name != "concentrate_mendleaf") continue;
                Assert.AreEqual("still-required", action.DisabledCode);
                Set("_craftCursorIndex", index);
                Assert.That((string)Call("SelectedPackRecipeDetails"), Does.Contain("alchemy still"));
                Call("ExecuteCraft", false);
                Assert.AreEqual(2, mendleaf.GetPart<StackerPart>().StackCount);
                Assert.True(UI.IsOpen);
                Assert.False(UI.ConsumePendingEverydayTurn());
                return;
            }
            Assert.Fail("The unavailable recipe must still explain the station requirement.");
        }

        [TestCase("DryClaySpoil", "FireClay", "fire clay", 2)]
        [TestCase("RainClaySpoil", "FireClay", "fire clay", 2)]
        [TestCase("SillBankGravel", "SilverSand", "silver sand", 1)]
        public void ScreeningRecipesShowTheirDestinationsAndMakeTheChosenSplit(
            string stockBlueprint, string fineBlueprint, string fineName, int fineCount)
        {
            const string packCommand = "MaterialProcess|screen_size_grades|";
            const string groundCommand = "MaterialProcess|screen_size_grades_leave_grit|";
            string recipeId = "screen_size_grades:" + stockBlueprint;
            var feet = Zone.GetEntityCell(Player);
            feet.IsVisible = feet.Explored = true;
            var stock = Carry(stockBlueprint, 1);
            var sieve = Give(Player, "HandSieve");
            Player.AddPart(new RecipeKnowledgePart { KnownIds = new[] { recipeId } });
            OpenRecipes();

            var rows = (IList)Get("_craftRows");
            var choices = Enumerable.Range(0, rows.Count)
                .Select(i => (Index: i, Action: Field(rows[i], "RecipeAction") as InventoryAction))
                .Where(choice => choice.Action?.RecipeId == recipeId).ToArray();
            Assert.That(choices, Has.Length.EqualTo(2));
            var pack = choices.Single(choice => choice.Action.Command.StartsWith(packCommand, StringComparison.Ordinal));
            var ground = choices.Single(choice => choice.Action.Command.StartsWith(groundCommand, StringComparison.Ordinal));
            Assert.That(pack.Action.RecipeTitle, Is.EqualTo(fineName + " + coarse grit").IgnoreCase);
            Assert.That(ground.Action.RecipeTitle, Is.EqualTo(pack.Action.RecipeTitle));
            Assert.False(pack.Action.IsDisabled);
            Assert.False(ground.Action.IsDisabled);

            Set("_craftCursorIndex", ground.Index);
            Call("Render");
            Canvas.ForceUpdateCanvases();
            var labels = UI.GetComponentsInChildren<SkillScreenText>(false).Select(label => label.Content).ToArray();
            Assert.That(labels.Any(label => label.IndexOf("Grit to ground", StringComparison.OrdinalIgnoreCase) >= 0),
                Is.True, "The Recipes list must distinguish the ground destination before selection.");
            Assert.That(labels.Any(label => label.IndexOf("Both to pack", StringComparison.OrdinalIgnoreCase) >= 0),
                Is.True, "The other available row must identify the pack destination.");
            Assert.That((string)Call("SelectedPackRecipeDetails"),
                Does.Contain("into your pack").And.Contain("at your feet"));
            Assert.False(UI.ConsumePendingEverydayTurn());

            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.False(Inventory.Contains(stock));
            Assert.True(Inventory.Contains(sieve));
            Assert.That(Inventory.Objects.Single(item => item.BlueprintName == fineBlueprint)
                .GetPart<StackerPart>().StackCount, Is.EqualTo(fineCount));
            Assert.False(Inventory.Objects.Any(item => item.BlueprintName == "CoarseGrit"));
            var grit = feet.Objects.Single(item => item.BlueprintName == "CoarseGrit");
            Assert.That(grit.GetPart<StackerPart>().StackCount, Is.EqualTo(1));
            Assert.That(Zone.GetEntityCell(grit), Is.SameAs(feet));
            Assert.True(UI.IsOpen);
            Assert.True(UI.ConsumePendingEverydayTurn());
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void AChoirIronInfusionNamesTheItemAndPreviewsItsBonusDamage()
        {
            var mineral = Carry("ChoirIron");
            var dagger = Item("Dagger");
            Assert.True(Inventory.AddObject(dagger));
            OpenRecipes();

            var recipe = FindRecipe(mineral, "InfuseMineral|" + Uri.EscapeDataString(dagger.ID));
            Assert.That(recipe.Text, Is.EqualTo("dagger").IgnoreCase);
            CollectionAssert.AreEqual(new[] { "+6 damage vs Fungal" }, recipe.Action.RecipeHighlights);
            Set("_craftCursorIndex", recipe.Index);
            var details = (string)Call("SelectedPackRecipeDetails");
            Assert.That(details, Does.Contain("+6").And.Contain("Fungal"));
            Assert.Null(dagger.GetPart("EnhancementChoirIron"));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void CookingWithoutAFireStillPreviewsTheFoodsEffects()
        {
            var starapple = Carry("Starapple");
            var oldMaterialFactory = MaterialReactionResolver.Factory;
            try
            {
                MaterialReactionResolver.Factory = Factory;
                OpenRecipes();

                var recipe = FindRecipe(starapple, InventoryAction.DisabledCommandPrefix + "no_fire");
                Assert.True(recipe.Action.IsDisabled);
                Assert.That(recipe.Text, Is.EqualTo("roasted starapple").IgnoreCase);
                CollectionAssert.AreEqual(new[] { "Heals 3d4 HP", "+1 DV (100 turns)" }, recipe.Action.RecipeHighlights);
                Set("_craftCursorIndex", recipe.Index);
                Assert.That((string)Call("PackRecipeDetailsBody"), Does.StartWith("Eat it as a prepared meal.").And.Contain("Heals 3d4 HP when eaten.")
                    .And.Contain("+1 DV for 100 of your turns.").And.Contain("No usable fire within reach."));

                Call("ExecuteCraft", false);
                Assert.AreEqual(2, starapple.GetPart<StackerPart>().StackCount);
                Assert.True(UI.IsOpen);
                Assert.False(UI.ConsumePendingEverydayTurn());
            }
            finally { MaterialReactionResolver.Factory = oldMaterialFactory; }
        }

        [TestCase("LakePerch")]
        [TestCase("CutlassPerch")]
        [TestCase("PaleSalt")]
        [TestCase("ShortSword")]
        [TestCase("empty flask")]
        [TestCase("brine")]
        [TestCase("FireClay")]
        [TestCase("IronSpikeComponent")]
        public void StoredCraftWithMatchesIngredientDiscoveryInThePack(string kind)
        {
            var holder = Item("FieldSatchel");
            Assert.True(Inventory.AddObject(holder));
            var input = kind == "empty flask" ? GiveFlask(1) : kind == "brine" ? GiveFlask(1, 12, 4, "brine")
                : kind == "IronSpikeComponent" ? Iron : Item(kind);
            if (!Inventory.Contains(input)) Assert.True(Inventory.AddObject(input));
            string[] Possibilities() => ((IEnumerable<InventoryAction>)Call("IngredientRecipes", input)).Select(a => a.RecipeId).ToArray();
            var expected = Possibilities();
            Assert.IsNotEmpty(expected, "Check a real ingredient.");
            Assert.True(CarriedStorage.TryDeposit(Player, holder, input, Zone, out var error), error);
            CollectionAssert.AreEquivalent(expected, Possibilities());
            int option = StoredCraftOption(holder, input);
            Assert.GreaterOrEqual(option, 0);
            Call("ExecuteLedgerCommand", option);
            var actions = ((IList)Get("_craftRows")).Cast<object>().Select(r => Field(r, "RecipeAction") as InventoryAction)
                .Where(a => a != null).ToList();
            CollectionAssert.AreEquivalent(expected.Distinct(), actions.Select(a => a.RecipeId));
            Assert.True(actions.All(a => a.IsDisabled));
            Assert.True(holder.GetPart<ContainerPart>().Contents.Contains(input));
        }

        [Test]
        public void StoredCraftWithKeepsTwoTimberTogetherWhenTheOtherStackHasOnlyOneSpace()
        {
            var prior = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                var (vessel, wood) = PrepareStoredWood("FieldSatchel");
                var max = wood.GetPart<StackerPart>().MaxStack;
                var spare = Carry("SalvagedTimber", max - 1);
                Call("ExecuteLedgerCommand", StoredCraftOption(vessel, wood));
                CraftFocused("make_wooden_hoe");
                Assert.AreSame(wood, Get("_craftWithItem"));
                Assert.AreEqual(2, wood.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(max - 1, spare.GetPart<StackerPart>().StackCount);
                Call("ExecutePackRecipe", KeyCode.Return);
                Assert.True(UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(max - 1, spare.GetPart<StackerPart>().StackCount);
                Assert.False(Inventory.Contains(wood));
            }
            finally { SeedPart.Factory = prior; }
        }

        int StoredCraftOption(Entity vessel, Entity input)
        {
            Set("_panel", 1);
            Call("Rebuild");
            Call("SetStorageExpanded", vessel, vessel.GetPart<ContainerPart>(), true);
            var rows = ((IList)Get("_rows")).Cast<object>().ToList();
            int index = rows.FindIndex(r => Field(r, "StorageOwner") == vessel && Field(Field(r, "Item"), "Item") == input);
            Assert.GreaterOrEqual(index, 0, "Find the item inside its holder.");
            Set("_cursorIndex", index);
            Call("OpenStoredItemActions", rows[index]);
            return ((IList)Get("_ledgerCommands")).Cast<object>().ToList().FindIndex(c => (string)Field(c, "Label") == "Craft with");
        }

        (Entity vessel, Entity wood) PrepareStoredWood(string holder)
        {
            var vessel = Item(holder);
            Assert.True(Inventory.AddObject(vessel));
            var wood = Carry("SalvagedTimber", 2);
            Assert.True(CarriedStorage.TryDeposit(Player, vessel, wood, Zone, out var error), error);
            return (vessel, wood);
        }

        [TestCase("FieldSatchel")]
        [TestCase("BaseChest")]
        [TestCase("CampBox")]
        [TestCase("WovenBasket")]
        public void StoredCraftWithPreviewsBeforeTakingThenUsesTheMergedStack(string holder)
        {
            var prior = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                Player.AddPart(new RecipeKnowledgePart());
                var (vessel, wood) = PrepareStoredWood(holder);
                var packWood = Carry("SalvagedTimber", 1);
                int pounds = Inventory.MaxWeight = Inventory.GetCarriedWeight();
                var option = StoredCraftOption(vessel, wood);
                Assert.GreaterOrEqual(option, 0, "Stored ingredients should also offer Craft with.");
                Call("ExecuteLedgerCommand", option);
                var actions = ((IList)Get("_craftRows")).Cast<object>().Select(r => Field(r, "RecipeAction") as InventoryAction)
                    .Where(a => a != null).ToList();
                Assert.True(actions.Any(a => a.RecipeId == "shape_haft"));
                Assert.True(actions.All(a => a.IsDisabled), "A pack lookalike is not payment.");
                Assert.True(vessel.GetPart<ContainerPart>().Contents.Contains(wood));
                Call("ReturnFromCraftWith");
                Assert.True(vessel.GetPart<ContainerPart>().Contents.Contains(wood));
                Assert.False(UI.ConsumePendingEverydayTurn());
                Call("ExecuteLedgerCommand", StoredCraftOption(vessel, wood));
                CraftFocused("shape_haft");
                Assert.AreSame(packWood, Get("_craftWithItem"));
                Assert.True(Inventory.Contains(packWood));
                Assert.AreEqual(3, packWood.GetPart<StackerPart>().StackCount);
                Assert.True(vessel.GetPart<ContainerPart>().Contents.Count == 0);
                Assert.AreEqual(pounds, Inventory.GetCarriedWeight());
                Assert.False(Inventory.Objects.Any(x => x.BlueprintName == "FieldHaftComponent"));
                Assert.False(UI.ConsumePendingEverydayTurn());
                Assert.False(Player.GetPart<RecipeKnowledgePart>().Knows("shape_haft"));
                Call("ExecutePackRecipe", KeyCode.Return);
                Assert.True(UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(2, packWood.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(1, Inventory.Objects.Count(x => x.BlueprintName == "FieldHaftComponent"));
            }
            finally { SeedPart.Factory = prior; }
        }

        [TestCase("claim")]
        [TestCase("count")]
        [TestCase("lock")]
        [TestCase("vessel")]
        [TestCase("label")]
        [TestCase("reserved")]
        [TestCase("other holder")]
        public void StoredCraftWithNeverWithdrawsChangedOrProtectedStock(string changed)
        {
            var (vessel, wood) = PrepareStoredWood("FieldSatchel");
            var option = StoredCraftOption(vessel, wood);
            Assert.GreaterOrEqual(option, 0);
            Call("ExecuteLedgerCommand", option);
            var storage = vessel.GetPart<ContainerPart>();
            if (changed == "claim") wood.SetTag("Owned");
            if (changed == "count") wood.GetPart<StackerPart>().StackCount--;
            if (changed == "lock") storage.Locked = true;
            if (changed == "vessel") vessel.SetTag("Owned");
            if (changed == "label") wood.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "Repairs" });
            if (changed == "reserved") vessel.AddPart(new LocalPorterReservationPart());
            if (changed == "other holder")
            {
                var other = Item("FieldSatchel");
                Assert.True(Inventory.AddObject(other));
                Assert.True(CarriedStorage.TryWithdraw(Player, vessel, wood, Zone, out _));
                Assert.True(CarriedStorage.TryDeposit(Player, other, wood, Zone, out _));
                storage = other.GetPart<ContainerPart>();
            }
            CraftFocused("shape_haft");
            Assert.True(storage.Contents.Contains(wood));
            Assert.False(Inventory.Contains(wood));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void StoredCraftWithSecondaryInputReopensTheSameRecipeAndKeepsLabels()
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var vessel = Item("FieldSatchel");
            Assert.True(Inventory.AddObject(vessel));
            var clay = Carry("FireClay", 1);
            vessel.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 1, Text = "Workshop" });
            Assert.True(CarriedStorage.TryDeposit(Player, vessel, clay, Zone, out _));
            var spare = Carry("FireClay", 1);
            spare.AddPart(new StorageLabelPart { Mode = (int)StorageLabelMode.Text, ColorIndex = 2, Text = "Keep" });
            int option = StoredCraftOption(vessel, clay);
            Assert.GreaterOrEqual(option, 0);
            Call("ExecuteLedgerCommand", option);
            StringAssert.Contains("Workshop", (string)Call("SelectedPackRecipeDetails"));
            CraftFocused("make_steam_condenser");
            Assert.AreSame(clay, Get("_craftWithItem"));
            Assert.False(UI.ConsumePendingEverydayTurn());
            Call("ExecutePackRecipe", KeyCode.Return);
            Assert.True(UI.ConsumePendingEverydayTurn());
            Assert.True(Inventory.Contains(spare));
            Assert.False(Inventory.Contains(clay));
            Assert.AreEqual("Keep", spare.GetPart<StorageLabelPart>().Text);
            Assert.AreEqual(1, Inventory.Objects.Count(x => x.BlueprintName == "SteamCondenser"));
        }

        [Test]
        public void StoredCraftWithDoesNotOfferClaimedOrBorrowedMaterials()
        {
            var (vessel, wood) = PrepareStoredWood("FieldSatchel");
            wood.AddPart(new RentalPart());
            Assert.AreEqual(-1, StoredCraftOption(vessel, wood));
        }

        int CraftWithOption(Entity input)
        {
            Set("_panel", 1);
            Call("Rebuild");
            var display = InventoryScreenData.Build(Player).Categories.SelectMany(c => c.Items).Single(d => d.Item == input);
            Call("OpenItemActionPopup", display);
            var actions = (IList)Field(Get("_itemActionPopup"), "Actions");
            return actions.Cast<object>().ToList().FindIndex(a => (string)Field(a, "Label") == "Craft with");
        }

        List<InventoryAction> FocusIngredient(Entity input)
        {
            int index = CraftWithOption(input);
            Assert.GreaterOrEqual(index, 0, "Open Craft with from the real item menu.");
            Call("ExecuteItemAction", index);
            Assert.AreEqual(4, Get("_panel"));
            Assert.False(UI.ConsumePendingEverydayTurn());
            return ((IList)Get("_craftRows")).Cast<object>().Select(row => Field(row, "RecipeAction") as InventoryAction)
                .Where(a => a != null).ToList();
        }

        void CraftFocused(string id)
        {
            int row = ((IList)Get("_craftRows")).Cast<object>().ToList()
                .FindIndex(r => (Field(r, "RecipeAction") as InventoryAction)?.RecipeId == id);
            Assert.GreaterOrEqual(row, 0, id);
            Set("_craftCursorIndex", row);
            Call("ExecutePackRecipe", KeyCode.Return);
        }

        [Test]
        public void CraftWithTimberShowsEveryHandProductAndCanMakeOneWithoutReadingTheBook()
        {
            var old = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                Player.AddPart(new RecipeKnowledgePart());
                var wood = Carry("SalvagedTimber", 2);
                var actions = FocusIngredient(wood);
                var ids = actions.Select(a => a.RecipeId).ToArray();
                CollectionAssert.IsSubsetOf(new[] { "shape_haft", "make_camp_guard", "make_camp_pump_intake", "make_camp_box", "make_wooden_chest", "make_wooden_hoe" }, ids);
                CollectionAssert.DoesNotContain(ids, "make_clay_flask");
                Assert.True(actions.Single(a => a.RecipeId == "make_wooden_chest").IsDisabled);
                CraftFocused("shape_haft");
                Assert.True(UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(1, wood.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(1, Inventory.Objects.Count(i => i.BlueprintName == "FieldHaftComponent"));
                Assert.False(Player.GetPart<RecipeKnowledgePart>().Knows("shape_haft"));
            }
            finally { SeedPart.Factory = old; }
        }

        [Test]
        public void CraftWithClayKeepsStationRecipeVisibleButCannotUseForgeUnderfoot()
        {
            Assert.True(Zone.MoveEntity(Station, 10, 10));
            var clay = Carry("FireClay", 1);
            var actions = FocusIngredient(clay);
            Assert.True(actions.Single(a => a.RecipeId == "make_tonic_flask").IsDisabled);
            CraftFocused("make_tonic_flask");
            Assert.True(Inventory.Contains(clay));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void CraftWithIgnoresUnderfootForgeEvenWhenItPrecedesADiagonalAlternative()
        {
            Assert.True(Zone.MoveEntity(Station, 10, 10));
            Assert.Null(StationQuery.Resolve(Player, Zone, "forge"));
            var other = Item("TinkersForge");
            Assert.True(Zone.AddEntity(other, 11, 11));
            Assert.AreSame(other, StationQuery.Resolve(Player, Zone, "forge"));
            Assert.False(StationQuery.Near(Player, Station, Zone, "forge"));
            Assert.True(StationQuery.Near(Player, other, Zone, "forge"));
        }

        [TestCase("Owned")]
        [TestCase("QuestItem")]
        [TestCase("NoTake")]
        public void CraftWithDoesNotOfferEncumberedInputs(string tag)
        {
            var wood = Carry("SalvagedTimber");
            wood.SetTag(tag);
            Assert.AreEqual(-1, CraftWithOption(wood));
        }

        [Test]
        public void CraftWithSecondaryClayOffersOnlyItsToolsAndPaysTheSelectedStack()
        {
            var clay = Carry("FireClay", 1);
            foreach (var cell in Zone.Cells) cell.IsVisible = cell.Explored = true;
            Set("_inventoryQuery", "clay");
            var actions = FocusIngredient(clay);
            var ids = actions.Select(a => a.RecipeId).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "make_tonic_flask", "make_clay_flask", "make_hearth_nozzle", "make_hand_pump", "make_steam_condenser" }, ids);
            CollectionAssert.DoesNotContain(ids, "make_hand_sieve");
            Assert.False(actions.Single(a => a.RecipeId == "make_steam_condenser").IsDisabled);
            CraftFocused("make_steam_condenser");
            Assert.True(UI.ConsumePendingEverydayTurn());
            Assert.False(Inventory.Contains(clay));
            Assert.AreEqual(1, Iron.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, Inventory.Objects.Count(i => i.BlueprintName == "SteamCondenser"));
            Call("RefreshAfterPackRecipe");
            Assert.AreEqual(1, Get("_panel"), "Last unit gone, return to the pack.");
            Assert.AreEqual("", Get("_inventoryQuery"));
            Assert.AreSame(Inventory.Objects.Single(i => i.BlueprintName == "SteamCondenser"), Call("CurrentActionContext"));
        }

        [TestCase(0, 1)] [TestCase(0, -1)] [TestCase(-1, 0)] [TestCase(1, 0)]
        [TestCase(1, 1)] [TestCase(-1, 1)] [TestCase(1, -1)] [TestCase(-1, -1)]
        public void CraftWithNeighborThenForgeMovesUnderfootBeforeConfirmation(int dx, int dy)
        {
            if (dx != 1 || dy != 0) Assert.True(Zone.MoveEntity(Station, 10 + dx, 10 + dy));
            var clay = Carry("FireClay", 1);
            Assert.False(FocusIngredient(clay).Single(a => a.RecipeId == "make_tonic_flask").IsDisabled);
            Assert.True(Zone.MoveEntity(Station, 10, 10));
            CraftFocused("make_tonic_flask");
            Assert.False(UI.ConsumePendingEverydayTurn());
            Assert.True(Inventory.Contains(clay));
            Assert.False(Inventory.Objects.Any(i => i.BlueprintName == "TonicFlask"));
        }

        [Test]
        public void CraftWithLateClaimCannotSpendTimberOrTeachRecipes()
        {
            var wood = Carry("SalvagedTimber", 6);
            var prior = SeedPart.Factory;
            try
            {
                SeedPart.Factory = Factory;
                Assert.False(FocusIngredient(wood).Single(a => a.RecipeId == "make_wooden_chest").IsDisabled);
            }
            finally { SeedPart.Factory = prior; }
            wood.SetTag("Owned");
            CraftFocused("make_wooden_chest");
            Assert.False(UI.ConsumePendingEverydayTurn());
            Assert.AreEqual(6, wood.GetPart<StackerPart>().StackCount);
            Assert.False(Inventory.Objects.Any(i => i.BlueprintName == "BaseChest"));
        }

        [Test]
        public void CraftWithDoesNotPromoteBorrowedOrReservedSupplies()
        {
            var loan = Carry("SalvagedTimber");
            loan.AddPart(new RentalPart());
            var claimed = Carry("FireClay");
            claimed.AddPart(new ReserveYieldPart());
            Assert.AreEqual(-1, CraftWithOption(loan));
            Assert.AreEqual(-1, CraftWithOption(claimed));
        }

        [Test]
        public void CraftWithBackReturnsToPackAndNormalRecipeKnowledge()
        {
            Player.AddPart(new RecipeKnowledgePart());
            var wood = Carry("SalvagedTimber");
            Set("_inventoryQuery", "timber");
            Assert.True(FocusIngredient(wood).Any(a => a.RecipeId == "make_hand_sieve"));
            Call("ReturnFromCraftWith");
            Assert.AreEqual("timber", Get("_inventoryQuery"));
            Assert.AreEqual(1, Get("_panel"));
            Assert.AreEqual(2, wood.GetPart<StackerPart>().StackCount);
            Assert.False(UI.ConsumePendingEverydayTurn());
            Set("_panel", 4);
            OpenRecipes();
            Assert.IsEmpty((IList)Get("_craftRows"));
        }

        [TestCase("FireMoss")] [TestCase("SparkRoot")] [TestCase("FrostLichen")]
        public void CraftWithCartridgeChoosesOnlyItsOwnTrapLoad(string blueprint)
        {
            var trap = Item("SpringTrap");
            Assert.True(Inventory.AddObject(trap));
            var cartridge = Carry(blueprint);
            Carry(blueprint == "FireMoss" ? "SparkRoot" : "FireMoss");
            var actions = FocusIngredient(cartridge);
            var load = actions.Single(a => a.RecipeId == "LoadSpringTrap");
            Assert.False(load.IsDisabled);
            Assert.That(load.Command, Does.EndWith(blueprint));
            CraftFocused("LoadSpringTrap");
            Assert.True(UI.ConsumePendingEverydayTurn());
            Assert.AreEqual(1, cartridge.GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void CraftWithFoodIgnoresHeatUnderfootAndChecksTheSpecificAdjacentFireAgain()
        {
            var previous = MaterialReactionResolver.Factory;
            try
            {
                MaterialReactionResolver.Factory = Factory;
                var fruit = Carry("Starapple");
                var fire = Item("SpreadCookingCoals");
                fire.GetPart<FuelPart>().MaxFuel = 50;
                fire.GetPart<FuelPart>().FuelMass = 25;
                fire.GetPart<ThermalPart>().Temperature = 500;
                Assert.True(Zone.AddEntity(fire, 10, 10));
                Assert.True(FocusIngredient(fruit).Single(a => a.RecipeId == "cook:Starapple").IsDisabled);
                Assert.True(Zone.MoveEntity(fire, 9, 11));
                Zone.GetEntityCell(fire).IsVisible = Zone.GetEntityCell(fire).Explored = true;
                Assert.False(FocusIngredient(fruit).Single(a => a.RecipeId == "cook:Starapple").IsDisabled);
                Assert.True(Zone.MoveEntity(fire, 10, 10));
                CraftFocused("cook:Starapple");
                Assert.False(UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(2, fruit.GetPart<StackerPart>().StackCount);
                Assert.AreEqual(25, fire.GetPart<FuelPart>().FuelMass);
            }
            finally { MaterialReactionResolver.Factory = previous; }
        }

        [TestCase("make_hand_pump")] [TestCase("make_hand_sieve")] [TestCase("make_cargo_sled")]
        [TestCase("make_hand_bellows")] [TestCase("make_field_haft_bellows")]
        [TestCase("make_hearth_nozzle")] [TestCase("make_discharge_rod")] [TestCase("make_steam_condenser")]
        public void CraftWithFindsEveryInputOfBenchToolsWithoutAStation(string id)
        {
            var recipe = MaterialProcessRegistry.Get(id);
            Assert.True(Zone.MoveEntity(Station, 5, 5));
            foreach (var blueprint in recipe.AdditionalInputBlueprints.Prepend(recipe.SourceBlueprint))
            {
                var item = Inventory.Objects.FirstOrDefault(i => i.BlueprintName == blueprint) ?? Carry(blueprint, 1);
                var actions = FocusIngredient(item);
                Assert.That(actions.Any(a => a.RecipeId == id), Is.True, id + " / " + blueprint);
                Assert.That(actions.Where(a => a.RecipeId == id).All(a => a.IsDisabled), Is.True);
                foreach (var option in actions.Where(a => a.RecipeId == id))
                    StringAssert.Contains("camp bench", option.RecipeInstructions, id + " / " + blueprint);
            }
        }

        [Test]
        public void CraftWithGroveRedDoesNotPromiseMendingFromAToxicIngredient()
        {
            var herb = Carry("GroveRed");
            var actions = FocusIngredient(herb);
            Assert.False(actions.Any(a => a.RecipeId == "brew:brew_mending"));
            Assert.True(actions.Any(a => a.RecipeId.StartsWith("brew:")));
        }

        [Test]
        public void CraftWithWeaponCombinationOpensTheHandPickerWithoutSpendingOrMarking()
        {
            Assert.True(Zone.MoveEntity(Station, 6, 4));
            Assert.True(FocusIngredient(Steel).Any(a => a.RecipeId == "forge:assembly"));
            CraftFocused("forge:assembly");
            Assert.AreEqual("Forge", Get("_craftingMode").ToString());
            Assert.AreEqual(Row(Steel), Get("_craftCursorIndex"));
            Assert.False(CraftingMarkPart.IsMarked(Steel));
            Assert.False(UI.ConsumePendingEverydayTurn());
        }

        [Test]
        public void CraftWithAnvilMustBeNearbyOnAnotherTile()
        {
            var anvil = Item("SmithAnvil");
            Assert.True(Zone.AddEntity(anvil, 10, 10));
            Assert.Null(StationQuery.Resolve(Player, Zone, "anvil-dressing"));
            Assert.True(Zone.MoveEntity(anvil, 9, 9));
            Assert.AreSame(anvil, StationQuery.Resolve(Player, Zone, "anvil-dressing"));
            Assert.True(Zone.MoveEntity(anvil, 8, 10));
            Assert.Null(StationQuery.Resolve(Player, Zone, "anvil-dressing"));
        }

        [TestCase(0, 0, false)] [TestCase(2, 0, false)]
        [TestCase(1, 1, true)] [TestCase(-1, 0, true)]
        public void CraftWithVillageOvenRequiresAnotherAdjacentTile(int dx, int dy, bool allowed)
        {
            var oldFactory = MaterialReactionResolver.Factory;
            var oldActive = SettlementRuntime.ActiveZone;
            try
            {
                MaterialReactionResolver.Factory = Factory;
                Zone.ZoneID = SettlementSiteDefinitions.StartingVillageZoneId;
                var manager = OverworldZoneManager.CreateDetached(Factory, 64, true);
                manager.SetActiveZone(Zone);
                SettlementRuntime.ActiveZone = Zone;
                var (x, y, _) = WorldMap.FromZoneID(Zone.ZoneID);
                const string siteId = SettlementSiteDefinitions.VillageOvenSiteId;
                var site = manager.SettlementManager.GetOrCreateSettlement(Zone.ZoneID, manager.WorldMap.GetPOI(x, y)).GetSite(siteId);
                site.Stage = RepairStage.StableRepair;
                var oven = Item("Oven");
                oven.Properties["SettlementId"] = Zone.ZoneID;
                oven.Properties["SettlementSiteId"] = siteId;
                oven.AddPart(new OvenSitePart { SettlementId = Zone.ZoneID, SiteId = siteId });
                Assert.True(Zone.AddEntity(oven, 10 + dx, 10 + dy));
                foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
                var fish = Carry("LakePerch", 1);
                Assert.AreEqual(allowed, !FocusIngredient(fish).Single(a => a.RecipeId == "cook:LakePerch").IsDisabled);
                CraftFocused("cook:LakePerch");
                Assert.AreEqual(allowed, UI.ConsumePendingEverydayTurn());
                Assert.AreEqual(!allowed, Inventory.Contains(fish));
                Assert.AreEqual(allowed ? 1 : 0, Inventory.Objects.Count(i => i.BlueprintName == "RoastedLakePerch"));
            }
            finally { MaterialReactionResolver.Factory = oldFactory; SettlementRuntime.ActiveZone = oldActive; }
        }

        [Test]
        public void CraftWithPaysSecondSeparateClayWithoutSubstitutingAnEarlierStack()
        {
            foreach (var cell in Zone.Cells) cell.Explored = cell.IsVisible = true;
            var first = Carry("FireClay", 1);
            var second = Item("FireClay");
            second.GetPart<PhysicsPart>().InInventory = Player;
            Inventory.Objects.Add(second);
            var selected = StringComparer.Ordinal.Compare(first.ID, second.ID) < 0 ? second : first;
            var keep = selected == first ? second : first;
            Assert.False(FocusIngredient(selected).Single(a => a.RecipeId == "make_steam_condenser").IsDisabled);
            CraftFocused("make_steam_condenser");
            Assert.True(UI.ConsumePendingEverydayTurn());
            Assert.True(Inventory.Contains(keep));
            Assert.False(Inventory.Contains(selected));
            Assert.AreEqual(1, Inventory.Objects.Count(i => i.BlueprintName == "SteamCondenser"));
        }

        void OpenRecipes()
        {
            SwitchToRecipes();
            var sections = (HashSet<PackRecipeCategory>)Get("_openRecipeSections");
            sections.UnionWith((PackRecipeCategory[])Enum.GetValues(typeof(PackRecipeCategory)));
            Call("Rebuild");
        }

        void SwitchToRecipes()
        {
            var mode = typeof(InventoryUI).GetNestedType("CraftingMode", BindingFlags.NonPublic);
            Assert.NotNull(mode);
            Call("SwitchCraftingMode", Enum.Parse(mode, "Recipes"));
        }

        (int Index, string Category, string Text, InventoryAction Action) FindRecipe(Entity source, string command)
        {
            var original = InventorySystem.GetActions(Player, source).Single(action => action.Command == command);
            var rows = (IList)Get("_craftRows");
            string category = null;
            for (int index = 0; index < rows.Count; index++)
            {
                var row = rows[index];
                if ((bool)Field(row, "IsHeader")) category = (string)Field(row, "Text");
                if (!ReferenceEquals(source, Field(row, "Item"))
                    || !(Field(row, "RecipeAction") is InventoryAction action) || action.Command != command) continue;
                Assert.That(category, Is.Not.Null.And.Not.Empty);
                Assert.True((bool)Field(row, "IsSelectable"));
                Assert.AreEqual(original.Display, action.Display);
                Assert.AreEqual(original.Time, action.Time);
                return (index, category, (string)Field(row, "Text"), action);
            }
            Assert.Fail($"Missing pack recipe for {source.BlueprintName}: {command}");
            return (-1, null, null, null);
        }
    }
}
