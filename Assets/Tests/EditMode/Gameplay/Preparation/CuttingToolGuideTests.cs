using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CuttingToolGuideTests : FiftySecondPreparationFixture
    {
        [SetUp] public void Catalogue() { MaterialProcessRegistry.ResetForTests(); MaterialProcessRegistry.LoadDefaults(); }
        [TearDown] public void ClearCatalogue() => MaterialProcessRegistry.ResetForTests();
        string Guide(Entity tool)
        {
            string text = UseGuides.SectionText(tool, Zone, Zone.GetEntityCell(tool), Actor);
            Assert.NotNull(text, "The tool should explain its existing material preparations.");
            return text;
        }
        static bool Cut(InventoryAction row) => row.Command?.StartsWith("CutBarrier|", StringComparison.Ordinal) == true;

        Entity FieldAxe()
        {
            Assert.True(WeaponForgingService.TryForge(Actor, Factory, Stock("CinderhookAxeHeadComponent"),
                Stock("FieldHaftComponent"), Stock("LeatherBindingComponent"), out var axe, out var why), why);
            return axe;
        }

        [TestCase(true)] [TestCase(false)]
        public void AssembledExtractionAxeCutsFromToolOrTreeWithoutAHatchet(bool wield)
        {
            var axe = FieldAxe();
            if (wield) Assert.True(InventorySystem.Equip(Actor, axe));
            var tree = Place("Tree");
            var harvest = CellMenu(11, 10).Single(r => r.Name == "Harvest");
            Assert.False(harvest.IsDisabled, harvest.DisabledReason);
            Assert.That(Guide(axe), Does.Contain("timber").And.Contain("binding"));
            Assert.True(wield ? ChooseRow(harvest, 11, 10) : Act(axe, Choice(axe, "CutTimber|")));
            Assert.True(tree.GetPart<HarvestablePart>().Harvested);
            Assert.AreEqual(3, PackCount("SalvagedTimber"));
            Assert.True(wield ? Pack.EquippedItems.ContainsValue(axe) : Pack.Objects.Contains(axe));
            Assert.Zero(PackCount("Hatchet"));
        }

        [TestCase(false)] [TestCase(true)]
        public void InspectionExplainsWhatSurvivesTakingAnAxeApart(bool wield)
        {
            var axe = FieldAxe();
            Stock("Dagger");
            if (wield) Assert.True(InventorySystem.Equip(Actor, axe));
            var cut = wield ? null : Actions(axe).Single(r => r.Command.StartsWith("CutBindingForHead|", StringComparison.Ordinal)).Command;
            int tick = Clock.TickCount;

            string text = InventoryDecisionDetails.Disassembly(Actor, axe);
            Assert.That(text, Does.Contain("working forge").And.Contain("head and haft")
                .And.Contain("separate cutter").And.Contain("only the head")
                .And.Contain("binding").And.Contain("improvements").And.Not.Contain("Nothing worth keeping"));
            Assert.AreEqual(wield, text.Contains("Unequip"));
            Assert.AreEqual(tick, Clock.TickCount);
            Assert.AreEqual(wield, Pack.EquippedItems.ContainsValue(axe));
            Assert.Zero(PackCount("CinderhookAxeHeadComponent"));
            if (wield) return;

            // A read must not replace the pending choice, consume a tool, or give back the haft in the field.
            Assert.True(Act(axe, cut));
            Assert.AreEqual(1, PackCount("CinderhookAxeHeadComponent"));
            Assert.AreEqual(1, PackCount("Dagger"));
            Assert.Zero(PackCount("FieldHaftComponent"));
            Assert.Zero(PackCount("LeatherBindingComponent"));
        }

        [Test] public void RecoveryReadoutRespectsTheAssemblyAndKeepsTheOrdinaryHatchetDistinct()
        {
            var axe = FieldAxe();
            axe.GetPart<StackerPart>().StackCount = 2;
            Assert.That(InventoryDecisionDetails.Disassembly(Actor, axe),
                Does.Contain("head and haft").And.Not.Contain("cutter"));
            axe.GetPart<StackerPart>().StackCount = 1;
            axe.GetPart<WeaponAssemblyPart>().HaftBlueprint = "LeatherBindingComponent";
            Assert.That(InventoryDecisionDetails.Disassembly(Actor, axe),
                Does.Contain("unavailable").And.Not.Contain("head").And.Not.Contain("cutter"));
            Assert.That(InventoryDecisionDetails.Disassembly(Actor, Stock("Hatchet")),
                Does.Contain("working forge").And.Contain("iron").IgnoreCase.And.Not.Contain("haft"));
        }

        [Test] public void AssembledExtractionAxeCutsHedgesAfterSaving()
        {
            var axe = FieldAxe();
            var wall = Place("VineWall");
            var session = RoundTrip();
            Actor = session.Player;
            Zone = session.ZoneManager.ActiveZone;
            var loaded = Pack.Objects.Single(item => item.ID == axe.ID);
            var hp = Zone.GetCell(11, 10).Objects.Single(item => item.ID == wall.ID).GetPart<DestructiblePart>();
            var row = CellMenu(11, 10).Single(Cut);
            Assert.AreSame(loaded, row.Via);
            Assert.True(ChooseRow(row, 11, 10));
            Assert.AreEqual(7, hp.HP);
            Assert.Zero(PackCount("SalvagedTimber"));
        }

        [Test] public void RebindingPreservesTheAxeButRequiresAFreshCut()
        {
            var axe = FieldAxe();
            Place("Tree");
            Carry("PlainCordBindingComponent");
            Assert.False(Actions(axe).Any(r => r.Command.StartsWith("FieldBinding|")));
            Carry("Dagger");
            var rows = Actions(axe);
            var old = rows.Single(r => r.Command.StartsWith("CutTimber|")).Command;
            Assert.True(Act(axe, rows.Single(r => r.Command.StartsWith("FieldBinding|")).Command));
            Assert.False(Act(axe, old));
            Assert.True(Act(axe, Choice(axe, "CutTimber|")));
            Assert.AreEqual(3, PackCount("SalvagedTimber"));
        }

        [Test] public void RefittingTheHeadChangesTheToolAndInvalidatesTheOldCut()
        {
            var axe = FieldAxe();
            var tree = Place("Tree");
            var old = Choice(axe, "CutTimber|");
            Assert.True(WeaponForgingService.TryReforge(Actor, Factory, axe, Stock("SteelBladeComponent"),
                out _, out var head, out var why), why);
            Assert.False(Act(axe, old));
            Assert.True(Actions(tree).Single(r => r.Name == "Harvest").IsDisabled);
            Assert.That(Guide(axe), Does.Not.Contain("timber"));
            Assert.True(WeaponForgingService.TryReforge(Actor, Factory, axe, head, out _, out _, out why), why);
            Assert.True(Act(axe, Choice(axe, "CutTimber|")));
            Assert.AreEqual(3, PackCount("SalvagedTimber"));
        }

        [TestCase("broken")] [TestCase("frozen")] [TestCase("bad haft")] [TestCase("duplicate")]
        public void InvalidExtractionAxeDoesNotKeepAPendingCut(string change)
        {
            var axe = FieldAxe();
            var tree = Place("Tree");
            // The default assembled shell cannot freeze. Exercise the material
            // gate with a freezable tool and keep its parts stable across selection.
            if (change == "frozen" && !axe.HasPart<MaterialPart>())
                axe.AddPart(new MaterialPart { MaterialTagsRaw = "Metal" });
            if (!axe.HasPart<StatusEffectsPart>()) axe.AddPart(new StatusEffectsPart());
            var old = Choice(axe, "CutTimber|");
            switch (change)
            {
                case "broken": Assert.True(axe.ApplyEffect(new BrokenEffect())); break;
                case "frozen": Assert.True(axe.ApplyEffect(new FrozenEffect())); break;
                case "bad haft": axe.GetPart<WeaponAssemblyPart>().HaftBlueprint = "LeatherBindingComponent"; break;
                case "duplicate": axe.AddPart(new WeaponAssemblyPart()); break;
            }
            Assert.False(Act(axe, old));
            Assert.True(Actions(tree).Single(r => r.Name == "Harvest").IsDisabled);
            Assert.False(tree.GetPart<HarvestablePart>().Harvested);
            Assert.Zero(PackCount("SalvagedTimber"));
        }

        [Test]
        public void SpareHatchetPreservesTheWorkingToolAndTheIdentityOfBothDrops()
        {
            var first = Carry("Hatchet");
            var tree = Place("Tree");
            var chop = Actions(first).Single(row => row.Command.StartsWith("CutTimber|"));
            int before = Pack.GetCarriedWeight();
            var spare = Carry("Hatchet");
            Assert.True(Pack.Objects.Contains(spare));
            Assert.AreEqual(before * 2, Pack.GetCarriedWeight());
            Assert.AreEqual(1, first.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(1, spare.GetPart<StackerPart>().StackCount);
            Assert.True(spare.ApplyEffect(new BrokenEffect()));
            Assert.False(Actions(tree).Single(row => row.Name == "Harvest").IsDisabled);
            Assert.True(Act(first, chop.Command));
            Assert.AreEqual(3, PackCount("SalvagedTimber"));
            Assert.True(spare.HasEffect<BrokenEffect>());
            Assert.AreEqual(2, PackCount("Hatchet"));
            Carry("Dagger"); Carry("Dagger");
            Assert.AreEqual(2, Pack.Objects.Single(e => e.BlueprintName == "Dagger").GetPart<StackerPart>().StackCount);
        }

        [Test]
        public void AnAssembledWoodAxeCanAlsoRecoverStockWithoutLosingItsParts()
        {
            var axe = FieldAxe();
            var club = Carry("Cudgel");
            int before = PackCount("SalvagedTimber");
            Assert.False(Actions(club).Single(a => a.Name == "DismantleGear").IsDisabled);
            Assert.True(InventorySystem.PerformAction(Actor, club, "DismantleGear", Zone));
            Assert.AreEqual(before + 2, PackCount("SalvagedTimber"));
            Assert.True(axe.GetPart<WeaponAssemblyPart>().IsWoodAxe);
        }

        [Test]
        public void AStackCannotBeUsedToDismantleUntilSeparated()
        {
            var pair = Stock("Hatchet", 2);
            var club = Carry("Cudgel");
            var row = Actions(club).Single(a => a.Name == "DismantleGear");
            Assert.True(row.IsDisabled);
            StringAssert.Contains("Separate one", row.DisabledReason);
            StringAssert.Contains("timber", Guide(pair));
            Assert.AreEqual(2, pair.GetPart<StackerPart>().StackCount);
            Assert.False(InventorySystem.PerformAction(Actor, club, "DismantleGear", Zone));
            Assert.AreEqual(1, PackCount("Cudgel"));
        }

        [TestCase(2)] [TestCase(3)]
        public void ExistingHatchetBundleExplainsSeparationWithoutCuttingOrSpending(int count)
        {
            var pair = Stock("Hatchet", count);
            var tree = Place("Tree");
            int before = Pack.GetCarriedWeight();
            var row = Actions(tree).Single(a => a.Name == "Harvest");
            Assert.True(row.IsDisabled);
            StringAssert.Contains("Separate one", row.DisabledReason);
            StringAssert.Contains("Separate one", Guide(pair));
            Assert.AreEqual(count, pair.GetPart<StackerPart>().StackCount);
            Assert.False(tree.GetPart<HarvestablePart>().Harvested);
            Assert.AreEqual(before, Pack.GetCarriedWeight());
            var split = new CavesOfOoo.Core.Inventory.Commands.SeparateOneCommand(pair);
            Assert.True(InventorySystem.ExecuteCommand(split, Actor, Zone).Success);
            Assert.AreEqual(before, Pack.GetCarriedWeight());
            Assert.False(Actions(tree).Single(a => a.Name == "Harvest").IsDisabled);
            Assert.AreSame(pair, Pack.Objects.Single(e => e == pair));
            Assert.AreEqual(1, split.SeparatedItem.GetPart<StackerPart>().StackCount);
            Assert.True(pair.ApplyEffect(new BrokenEffect()));
            StringAssert.DoesNotContain("Separate one", Guide(pair));
        }

        [TestCase("VineWall", false)] [TestCase("VineWall", true)]
        [TestCase("Hedge", false)] [TestCase("Hedge", true)]
        public void HatchetMakesOneCutOnExactlyOnePlantBarrier(string blueprint, bool fromPack)
        {
            var tool = Carry("Hatchet");
            if (!fromPack) Assert.True(InventorySystem.Equip(Actor, tool));
            var target = Place(blueprint); var hp = target.GetPart<DestructiblePart>();
            var other = Place("VineWall", 11, 11);
            var reeds = Place("Reeds");
            var row = (fromPack ? Actions(tool).AsEnumerable() : CellMenu(11, 10)).Single(a => Cut(a) && a.Display.Contains(" east "));
            Assert.That(row.Display, Does.Contain(target.GetDisplayName()));
            if (!fromPack) Assert.AreSame(tool, row.Via);
            StringAssert.Contains("Cut back", Guide(tool));
            Assert.True(fromPack ? Act(tool, row.Command) : ChooseRow(row, 11, 10));
            Assert.False(Act(tool, row.Command));
            if (blueprint == "VineWall")
            {
                Assert.AreEqual(7, hp.HP);
                Assert.True(ChooseRow(CellMenu(11, 10).Single(Cut), 11, 10));
            }
            Assert.True(hp.Gone);
            Assert.Null(Zone.GetEntityCell(target));
            Assert.AreSame(Zone.GetCell(11, 10), Zone.GetEntityCell(reeds));
            Assert.AreEqual(14, other.GetPart<DestructiblePart>().HP);
            Assert.Zero(Count("Rubble")); Assert.Zero(Count("SalvagedTimber"));
            Assert.False(CellMenu(11, 10).Any(Cut));
        }

        [Test] public void SolidTerrainGetsAttentionBeforeReedsButNeverBeforeARealObject()
        {
            var wall = Place("VineWall"); var cell = Zone.GetCell(11, 10);
            Place("Reeds");
            Assert.AreSame(wall, WorldInteractionSystem.ResolveTarget(cell, Actor));
            StringAssert.Contains(wall.GetDisplayName(), WorldInteractionSystem.DescribeCell(cell));
            Assert.True(CellMenu(11, 10).Any(a => a.Command == DestructiblePart.BreakCommand));
            var item = Place("SalvagedTimber");
            Assert.AreSame(item, WorldInteractionSystem.ResolveTarget(cell, Actor));
        }

        [Test] public void HiddenWallCannotDisplaceReedsOrOfferACut()
        {
            var tool = Carry("Hatchet"); var wall = Place("VineWall"); var reeds = Place("Reeds");
            wall.GetPart<RenderPart>().Visible = false;
            Assert.AreSame(reeds, WorldInteractionSystem.ResolveTarget(Zone.GetCell(11, 10), Actor));
            Assert.False(CellMenu(11, 10).Any(Cut)); Assert.False(Actions(tool).Any(Cut));
        }

        [Test] public void LookingAtOtherSquaresPreservesTimberAndBarrierChoices()
        {
            var tool = Carry("Hatchet"); var tree = Place("Tree", 10, 11); var wall = Place("VineWall");
            var actions = Actions(tool); string timber = actions.Single(a => a.Command.StartsWith("CutTimber|")).Command;
            var cut = actions.Single(Cut);
            Assert.True(CellMenu(11, 10).Single(Cut).Command == cut.Command);
            Assert.False(CellMenu(10, 11).Any(Cut));
            Assert.True(Act(tool, timber)); Assert.Null(Zone.GetEntityCell(tree));
            Assert.AreEqual(14, wall.GetPart<DestructiblePart>().HP);
        }

        [TestCase("Tree")] [TestCase("DeadTree")] [TestCase("HollowLog")] [TestCase("StoneWall")]
        [TestCase("Bush")] [TestCase("BerryBush")] [TestCase("DryBrush")] [TestCase("Saltbriar")]
        [TestCase("MycelialColumn")] [TestCase("FruitingBody")] [TestCase("BloomingFruitingBody")]
        [TestCase("HearthPatch")] [TestCase("Greatdew")] [TestCase("WineLeafSundew")]
        [TestCase("FoundingPlume")] [TestCase("OverwritNewGrowth")] [TestCase("PeatBog")] [TestCase("CandyCarrotCrop")]
        public void PlantMatterAloneAndHardnessAloneAreInsufficient(string other)
        {
            var tool = Carry("Hatchet"); Place(other);
            Assert.False(Actions(tool).Any(Cut)); Assert.False(CellMenu(11, 10).Any(Cut));
        }

        [TestCase("Dagger")] [TestCase("ShortSword")]
        public void FlexibleCuttersCannotDoHeavyClearing(string blueprint)
        {
            var tool = Carry(blueprint); Place("VineWall");
            Assert.False(Actions(tool).Any(Cut)); Assert.False(CellMenu(11, 10).Any(Cut));
        }

        [TestCase("broken")] [TestCase("protected")] [TestCase("hidden")] [TestCase("changed")]
        [TestCase("replaced")] [TestCase("creature")] [TestCase("storage")] [TestCase("nonblocking")]
        public void StaleCutNeverSwitchesToolsOrTargets(string change)
        {
            var tool = Carry("Hatchet"); var target = Place("VineWall");
            var hp = target.GetPart<DestructiblePart>(); string command = Choice(tool, "CutBarrier|");
            if (change == "broken") { Assert.True(tool.ApplyEffect(new BrokenEffect())); Carry("Hatchet"); }
            if (change == "protected") hp.Indestructible = true;
            if (change == "hidden") Zone.GetCell(11, 10).IsVisible = false;
            if (change == "changed") hp.HP--;
            if (change == "replaced") { Zone.RemoveEntity(target); Place("VineWall"); }
            if (change == "creature") target.SetTag("Creature");
            if (change == "storage") target.AddPart(new ContainerPart());
            if (change == "nonblocking") target.GetPart<PhysicsPart>().Solid = false;
            int before = hp.HP;
            Assert.False(Act(tool, command)); Assert.AreEqual(before, hp.HP);
            if (change != "changed" && change != "replaced") Assert.False(Actions(tool).Any(Cut));
        }

        sealed class ObserveCutPart : Part
        {
            public override string Name => "ObserveCut";
            public Entity Source;
            public bool Resist;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "TakeDamage")
                {
                    Source = e.GetParameter<Entity>("Source");
                    if (Resist) e.GetParameter<Damage>("Damage").Amount = 0;
                }
                return e.ID != "BeforeDestroy";
            }
        }
        [TestCase(true)] [TestCase(false)]
        public void CutHonorsResistanceAndDestructionVeto(bool resist)
        {
            var tool = Carry("Hatchet"); var target = Place("Hedge");
            var observer = new ObserveCutPart { Resist = resist }; target.AddPart(observer);
            Assert.True(Act(tool, Choice(tool, "CutBarrier|")));
            Assert.AreSame(Actor, observer.Source); Assert.NotNull(Zone.GetEntityCell(target));
            Assert.False(target.GetPart<DestructiblePart>().Gone);
            if (resist) Assert.AreEqual(10, target.GetPart<DestructiblePart>().HP);
        }

        [TestCase("VineWall", "Rubble", 0)] [TestCase("StoneWall", "Rubble", 1)]
        [TestCase("VineWall", "SalvagedTimber", 1)]
        public void OnlyInheritedStoneDebrisIsSuppressed(string blueprint, string wreckage, int expected)
        {
            var previous = DestructionSystem.EntityFactoryRef;
            try
            {
                DestructionSystem.EntityFactoryRef = Factory;
                var target = Place(blueprint);
                if (wreckage != "Rubble") target.GetPart<DestructiblePart>().WreckageBlueprint = wreckage;
                DestructionSystem.Damage(target, 99, Actor, Zone);
                Assert.AreEqual(expected, Count(wreckage));
            }
            finally { DestructionSystem.EntityFactoryRef = previous; }
        }

        [Test] public void PassiveFireKeepsAttributionWithoutClaimingASwing()
        {
            var wall = Place("VineWall"); var observer = new ObserveCutPart(); wall.AddPart(observer);
            var turn = GameEvent.New("BeginTakeAction"); turn.SetParameter("Zone", (object)Zone);
            MessageLog.Clear();
            try { new BurningEffect(1, Actor, new System.Random(42)).OnTurnStart(wall, turn); }
            finally { turn.Release(); }
            Assert.AreSame(Actor, observer.Source);
            Assert.Less(wall.GetPart<DestructiblePart>().HP, 14);
            Assert.False(MessageLog.GetRecent(8).Any(m => m.Contains("You strike")));
            DestructionSystem.Damage(wall, 1, Actor, Zone);
            Assert.True(MessageLog.GetRecent(8).Any(m => m.Contains("You strike")));
        }

        [Test] public void KnifeExplainsThreeMaterialChoicesWithoutHidingCombatDetails()
        {
            var knife = Carry("Dagger"); string text = Guide(knife);
            StringAssert.Contains("material", text.ToLowerInvariant());
            StringAssert.Contains("leather", text.ToLowerInvariant());
            StringAssert.Contains("guard lashing", text.ToLowerInvariant());
            StringAssert.Contains("2 spurgrass", text.ToLowerInvariant());
            Assert.AreEqual(3, text.Split('\n').Count(line => line.Contains(" -> ")), "Examples need separate lines with arrows supported by the pixel reader.");
            StringAssert.DoesNotContain("→", text);
            Assert.True(ItemExamineService.TryDescribeDetails(knife, out var combat));
            StringAssert.Contains("Hit bonus", combat); StringAssert.Contains("Penetration", combat);
        }
        [TestCase("disabled")] [TestCase("broken")] [TestCase("stacked")] [TestCase("duplicate")]
        public void UnavailableExactToolDoesNotBorrowAnotherKnifesAvailability(string state)
        {
            var knife = Carry("Dagger");
            var other = Factory.CreateEntity("Dagger");
            other.GetPart<CuttingToolPart>().FlexibleStock = false;
            Assert.True(Pack.AddObject(other));
            other.GetPart<CuttingToolPart>().FlexibleStock = true;
            Assert.AreEqual(1, knife.GetPart<StackerPart>().StackCount);
            Assert.True(Pack.Objects.Contains(other), "A separate usable knife must really remain available.");
            if (state == "disabled") knife.GetPart<CuttingToolPart>().FlexibleStock = false;
            if (state == "broken") Assert.True(knife.ApplyEffect(new BrokenEffect()));
            if (state == "stacked") knife.GetPart<StackerPart>().StackCount = 2;
            if (state == "duplicate") knife.AddPart(new CuttingToolPart());
            string text = Guide(knife);
            StringAssert.DoesNotContain(UseGuides.NowCan, text);
            StringAssert.Contains("unavailable", text.ToLowerInvariant());
        }
        [Test] public void GroundToolExplainsThatItMustBePickedUpFirst()
        { StringAssert.Contains(UseGuides.PickUpFirst, Guide(Place("Dagger", 11, 10))); }
        [Test] public void ReadingTheKnifePreservesARealMaterialQuoteAndAllQuantities()
        {
            var knife = Carry("Dagger"); var offcut = Carry("CuredLeatherOffcut");
            string quote = Choice(offcut, MaterialProcessInputPart.CommandPrefix, a => a.Name == "cut_binding");
            int tick = Clock.TickCount, hp = Actor.GetStatValue("Hitpoints"), weight = Pack.GetCarriedWeight();
            for (int i = 0; i < 3; i++) Guide(knife);
            Assert.AreEqual(tick, Clock.TickCount); Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints")); Assert.AreEqual(weight, Pack.GetCarriedWeight());
            Assert.True(Pack.Objects.Contains(offcut)); Assert.AreEqual(0, Count("LeatherBindingComponent"));
            Assert.True(Act(offcut, quote), "A guide must not regather the material menu and replace its retained quote token.");
            Assert.AreEqual(1, Count("LeatherBindingComponent")); Assert.True(Pack.Objects.Contains(knife));
        }
        [Test] public void LongAuthorCatalogueIsBoundedAndUsesItsLiveCounts()
        {
            string rows = string.Join(",", Enumerable.Range(1, 4).Select(i =>
                "{\"Id\":\"example" + i + "\",\"SourceBlueprint\":\"CuredLeatherOffcut\",\"Mode\":\"Process\",\"WorkKind\":\"HandCutting\",\"InputCount\":" + i +
                ",\"ActionText\":\"cut example\",\"OutputBlueprints\":[\"LeatherBindingComponent\"],\"OutputCounts\":[1]}"));
            Assert.IsEmpty(MaterialProcessRegistry.InitializeFromJson("{\"Processes\":[" + rows + "]}"));
            Assert.IsEmpty(MaterialProcessRegistry.Validate(Factory));
            string text = Guide(Carry("Dagger"));
            Assert.AreEqual(3, text.Split('\n').Count(line => line.Contains(" -> ")));
            StringAssert.Contains("3 cured", text.ToLowerInvariant());
        }
        [Test] public void MissingFactoryDoesNotAdvertiseRecipesItCannotValidate()
        {
            var knife = Carry("Dagger"); ForgePart.Factory = null;
            Assert.That(Guide(knife), Does.Not.Contain(" -> "));
        }
        [TestCase("Tree")] [TestCase("DeadTree")] [TestCase("HollowLog")]
        [TestCase("RepairTimberPile")] [TestCase("SoddenWorksSalvage")]
        [TestCase("GleanersTimberPallet")] [TestCase("AbandonedFieldWorkRig")]
        public void HatchetNamesTheNearbyStockAndItsActualCuttingAction(string source)
        {
            var tool = Carry("Hatchet");
            var item = Place(source);
            var cell = Zone.GetEntityCell(item);
            cell.Explored = cell.IsVisible = true;
            string action = Actions(item).Single(a => a.Command == "Harvest" && !a.IsDisabled).Display;
            string text = Guide(tool);
            Assert.That(text, Does.Contain("Press C").And.Contain(item.GetDisplayName()).And.Contain(action));
            if (source == "HollowLog") Assert.That(text, Does.Contain("spill").IgnoreCase);
            if (source == "AbandonedFieldWorkRig") Assert.That(text, Does.Contain("lose workshop"));
            Assert.False(item.GetPart<HarvestablePart>().Harvested);
            Assert.AreSame(cell, Zone.GetEntityCell(item));
            Assert.AreEqual(0, PackCount("SalvagedTimber"));
        }

        [Test]
        public void HollowLogWarnsAboutTheContainerBeforeChoppingWithoutNamingAnythingInside()
        {
            Carry("Hatchet");
            var log = Place("HollowLog");
            string hint = Actions(log).Single(a => a.Command == "Harvest").Hint;
            Assert.That(hint, Does.Contain("destroy").IgnoreCase.And.Contain("spill").IgnoreCase.And.Contain("ground"));
            Assert.That(Actions(Place("Tree", 10, 11)).Single(a => a.Command == "Harvest").Hint,
                Does.Not.Contain("spill").IgnoreCase);
        }

        [TestCase("hidden")] [TestCase("unexplored")] [TestCase("far")] [TestCase("spent")]
        [TestCase("burning")] [TestCase("broken tool")] [TestCase("stacked tool")] [TestCase("chest")]
        [TestCase("invisible")] [TestCase("gone")] [TestCase("bad yield")]
        public void HatchetDoesNotPromiseAnUnavailableTree(string reason)
        {
            var tool = Carry("Hatchet");
            var item = Place(reason == "chest" ? "Chest" : "Tree", reason == "far" ? 12 : 11, 10);
            var cell = Zone.GetEntityCell(item);
            cell.IsVisible = reason != "hidden"; cell.Explored = reason != "unexplored";
            switch (reason)
            {
                case "spent": item.GetPart<HarvestablePart>().Harvested = true; break;
                case "invisible": item.GetPart<RenderPart>().Visible = false; break;
                case "burning": Assert.True(item.ApplyEffect(new BurningEffect())); break;
                case "broken tool": Assert.True(tool.ApplyEffect(new BrokenEffect())); break;
                case "stacked tool":
                    if (!tool.HasPart<StackerPart>()) tool.AddPart(new StackerPart());
                    tool.GetPart<StackerPart>().StackCount = 2; break;
                case "gone": item.GetPart<DestructiblePart>().HP = 0; break;
                case "bad yield": item.GetPart<HarvestablePart>().YieldMax = 0; break;
            }
            var text = Guide(tool);
            Assert.False(InventorySystem.GetActions(Actor, tool).Any(row => row.Command?.StartsWith("CutTimber|") == true));
            Assert.That(text, Does.Not.Contain("chop for timber (3)").And.Not.Contain("One action cuts one length"));
        }

        [Test]
        public void OrdinaryWoodComesBeforeDismantlingAWorkshopOrSpillingAContainer()
        {
            var tool = Carry("Hatchet");
            Place("HollowLog", 9, 9);
            Place("AbandonedFieldWorkRig", 10, 9);
            Place("Tree", 11, 11);
            foreach (var cell in new[] { Zone.GetCell(9, 9), Zone.GetCell(10, 9), Zone.GetCell(11, 11) })
                cell.Explored = cell.IsVisible = true;
            var text = Guide(tool);
            Assert.That(text, Does.Contain("southeast").And.Contain("chop for timber (3)")
                .And.Not.Contain("lose workshop").And.Not.Contain("chop for timber (1)"));
        }

        [Test] public void AWoodHatchetDescribesItsActualUseAndKeepsFlexibleStockSeparate()
        {
            string text = UseGuides.SectionText(Carry("Hatchet"), Zone, null, Actor);
            StringAssert.Contains("dry, exposed fallen branch", text);
            StringAssert.DoesNotContain("prepared material", text);
        }
        [Test] public void AuthoredShortSwordCutsOneBindingWithNoOtherFlexibleStockTool()
        {
            var hatchet = Carry("Hatchet");
            var offcut = Carry("CuredLeatherOffcut");
            Assert.That(hatchet.GetPart<CuttingToolPart>(), Is.Not.Null);
            Assert.That(hatchet.GetPart<CuttingToolPart>().WoodStock, Is.True);
            Assert.That(hatchet.GetPart<CuttingToolPart>().FlexibleStock, Is.False);
            Assert.False(Actions(offcut).Any(action => action.Name == "cut_binding" && !action.IsDisabled));
            Assert.AreEqual(0, PackCount("LeatherBindingComponent"));

            var sword = Carry("ShortSword");
            var quote = Choice(offcut, MaterialProcessInputPart.CommandPrefix, action => action.Name == "cut_binding");
            Assert.True(sword.GetPart<CuttingToolPart>()?.FlexibleStock == true);
            Assert.True(Act(offcut, quote));

            Assert.False(Pack.Objects.Contains(offcut));
            Assert.Null(offcut.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(1, PackCount("LeatherBindingComponent"));
            Assert.AreSame(sword, Packed("ShortSword"));
            Assert.AreEqual(1, PackCount("ShortSword"));
            Assert.AreSame(Actor, sword.GetPart<PhysicsPart>().InInventory);
            Assert.AreSame(hatchet, Packed("Hatchet"));
        }
        [Test] public void KnifeDoesNotGainFictionalDirectMaterialActions()
        {
            var knife = Carry("Dagger"); GuideOrAbsent(knife);
            Assert.False(Actions(knife).Any(a => MaterialProcessInputPart.IsCommand(a.Command)));
        }
        void GuideOrAbsent(Entity knife) => UseGuides.SectionText(knife, Zone, null, Actor);
        [Test] public void SavedKnifeRetainsTheGuideWithoutNewInstanceState()
        {
            var knife = Carry("Dagger"); string id = knife.ID, before = Guide(knife);
            var loaded = RoundTrip(); Actor = loaded.Player; Zone = loaded.ZoneManager.ActiveZone; SettlementRuntime.ActiveZone = Zone;
            knife = Pack.Objects.Single(e => e.ID == id);
            Assert.AreEqual(before, Guide(knife)); Assert.AreEqual(1, knife.Parts.Count(p => p is CuttingToolPart));
        }
        [TestCase("ShortSword", false)]
        [TestCase("ShortSword", true)]
        [TestCase("Hatchet", false)]
        [TestCase("Hatchet", true)]
        public void LoadedToolHonorsWhetherItHasAlreadySeenTheCuttingDefinition(string blueprint, bool known)
        {
            var tool = Carry(blueprint);
            string id = tool.ID;
            Assert.True(tool.RemovePart(tool.GetPart<CuttingToolPart>()));
            if (!known) tool.IntProperties.Remove("CuttingToolDefinitionSeen");
            using (var stream = new MemoryStream())
            {
                var writer = new SaveWriter(stream);
                writer.WriteEntityReference(tool);
                writer.WriteQueuedEntityBodies();
                stream.Position = 0;
                var reader = new SaveReader(stream, Factory);
                var loaded = reader.ReadEntityReference();
                reader.ReadEntityBodies();
                Assert.AreEqual(id, loaded.ID);
                Assert.That(loaded.Parts.Count(p => p is CuttingToolPart), Is.EqualTo(known ? 0 : 1));
                if (!known)
                {
                    Assert.AreEqual(blueprint == "Hatchet", loaded.GetPart<CuttingToolPart>().WoodStock);
                    Assert.AreEqual(blueprint == "ShortSword", loaded.GetPart<CuttingToolPart>().FlexibleStock);
                }
            }
        }
    }
}
