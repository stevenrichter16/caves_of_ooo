using System;
using System.Collections;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class InventoryLedgerInteractionTests
    {
        [Test] public void SelfHealingForecastFlagsOtherEffectsOfMixedBrews()
        {
            using var r = new Rig();
            var item = r.Factory.CreateEntity("BrewedTonic");
            item.GetPart<TonicPart>().Healing = "3d4";
            item.AddPart(new BrewItemPart { EffectsRaw = "Burning:2" });
            Assert.True(r.Pack.AddObject(item));
            var hp = r.Player.GetStat("Hitpoints"); hp.Max = 44; hp.BaseValue = 18;
            var row = InventorySystem.GetActions(r.Player, item).Single(a=>a.Command == "ApplyTonic");
            Assert.AreEqual("Restores 3-12 HP now. Examine for other effects.", row.Hint);
            Assert.AreEqual(18,hp.Value);
        }

        [TestCase("HealingTonic","FieldSatchel",26,0,true,"Restores 8-26 HP now. Won't stop bleeding.")]
        [TestCase("KnitmossPad","CampBox",26,0,true,"Restores 2-8 HP now. Won't stop bleeding.")]
        [TestCase("HealingTonic","BaseChest",3,0,false,"Restores 3 HP now.")]
        [TestCase("KnitmossPad","FieldSatchel",0,0,true,"HP is full. Won't stop bleeding.")]
        [TestCase("HealingTonic","CampBox",26,3,false,"Restores 8-23 HP now.")]
        [TestCase("KnitmossPad","BaseChest",6,-2,false,"Restores 2-6 HP now.")]
        public void SelfHealingForecastMatchesPackAndStoredDose(string blueprint, string container, int gap, int bonus, bool bleeding, string hint)
        {
            using var r = new Rig();
            var loose = r.Factory.CreateEntity(blueprint);
            var stored = r.Factory.CreateEntity(blueprint);
            var bag = r.Factory.CreateEntity(container);
            Assert.True(bag.GetPart<ContainerPart>().AddItem(stored));
            Assert.True(r.Pack.AddObject(bag));
            Assert.True(r.Pack.AddObject(loose));
            var hp = r.Player.GetStat("Hitpoints"); hp.Max = 44; hp.BaseValue = 44-gap; hp.Bonus = bonus;
            if (bleeding) Assert.True(r.Player.ApplyEffect(new BleedingEffect(), null, r.UI.CurrentZone));
            int before = hp.Value;
            var ordinary = InventorySystem.GetActions(r.Player, loose).Single(a => a.Command == "ApplyTonic");
            Assert.AreEqual(hint, ordinary.Hint);
            r.Open(); r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(bag)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(stored)));
            Assert.True(r.Labels().Any(row => row.Content == hint), "The same amount and limits should be visible before using a stored dose.");
            Call(r.UI, "CancelLedgerPopup");
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.AreEqual(before,hp.Value); Assert.AreEqual(bleeding,r.Player.GetEffect<BleedingEffect>() != null);
            Assert.True(r.Pack.Contains(loose)); Assert.True(bag.GetPart<ContainerPart>().Contents.Contains(stored));
        }

        [TestCase("4d6+4",false,"Restores 8-26 HP now. Won't stop bleeding.")]
        [TestCase("3d2+1",false,"Restores 4-7 HP now. Won't stop bleeding.")]
        [TestCase("4d6+4",true,"Stops bleeding.")]
        [TestCase("nonsense",false,null)]
        public void SelfHealingForecastUsesActualDoseAndPreservesCureHint(string dice, bool treatsBleeding, string expected)
        {
            using var r = new Rig();
            var item = r.Factory.CreateEntity("HealingTonic");
            Assert.True(r.Pack.AddObject(item));
            Assert.True(r.Player.ApplyEffect(new BleedingEffect(), null, r.UI.CurrentZone));
            var hp = r.Player.GetStat("Hitpoints"); hp.Max = 44; hp.BaseValue = 18;
            item.GetPart<TonicPart>().Healing = dice;
            if (treatsBleeding) item.AddPart(new CureTonicPart { CureEffect=nameof(BleedingEffect) });
            var offer = InventorySystem.GetActions(r.Player, item).Single(a => a.Command == "ApplyTonic");
            Assert.AreEqual(expected ?? "", offer.Hint ?? "");
        }

        [TestCase("HealingTonic", "FieldSatchel", "Drink", 2, false)]
        [TestCase("HealingTonic", "FieldSatchel", "Drink", 1, false)]
        [TestCase("HealingTonic", "FieldSatchel", "Drink", 2, true)]
        [TestCase("KnitmossPad", "FieldSatchel", "Apply", 2, false)]
        [TestCase("KnitmossPad", "CampBox", "Apply", 1, false)]
        [TestCase("KnitmossPad", "BaseChest", "Apply", 2, true)]
        public void ExpandedStorageUsesTheSelectedHealingItemAndQueuesOneTurn(
            string blueprint, string containerBlueprint, string verb, int doses, bool cancel)
        {
            using var r = new Rig();
            var tonic = r.Factory.CreateEntity(blueprint);
            var looseTonic = r.Factory.CreateEntity(blueprint);
            var vessel = r.Factory.CreateEntity(containerBlueprint);
            tonic.GetPart<StackerPart>().StackCount = doses;
            looseTonic.GetPart<StackerPart>().StackCount = 2;
            var container = vessel.GetPart<ContainerPart>();
            Assert.True(container.AddItem(tonic));
            Assert.True(r.Pack.AddObject(vessel));
            Assert.True(r.Pack.AddObject(looseTonic));
            Assert.AreEqual(verb == "Drink", tonic.GetPart<TonicPart>().Drink);
            int emptyFlasks = r.Pack.Objects.Count(item => item.BlueprintName == "TonicFlask");
            var hp = r.Player.GetStat("Hitpoints");
            hp.BaseValue = 10;
            int originalHp = hp.Value;

            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(vessel)));
            Assert.AreEqual(r.InventoryRow(vessel) + 1, r.InventoryRow(tonic));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(tonic)));
            Assert.AreSame(tonic, DenseSelected(r));
            var displayed = DenseOwners(r);
            int storedPosition = Array.IndexOf(displayed, tonic);
            var survivingRows = displayed.Where(item => item != tonic).ToArray();
            var fallback = survivingRows[Math.Min(storedPosition, survivingRows.Length - 1)];

            var options = ((IList)Get(r.UI, "_ledgerCommands")).Cast<object>().ToArray();
            var useRows = Enumerable.Range(0, options.Length).Where(index =>
                ((string)Get(options[index], "Label")).StartsWith(verb + " ", StringComparison.Ordinal)).ToArray();
            Assert.That(useRows, Has.Length.EqualTo(1), $"The stored item must offer {verb}.");
            Assert.AreEqual($"{verb} one {tonic.GetPart<RenderPart>().DisplayName} (one action)",
                (string)Get(options[useRows[0]], "Label"));
            Assert.False(r.UI.ConsumePendingEverydayTurn(), "Opening the menu is free.");

            if (cancel)
                Call(r.UI, "CancelLedgerPopup");
            else
                r.ActivatePainted(r.FindHit("PopupRow", useRows[0]));

            int remaining = cancel ? doses : doses - 1;
            if (remaining > 0)
            {
                Assert.AreEqual(remaining, tonic.GetPart<StackerPart>().StackCount);
                Assert.AreSame(vessel, tonic.GetPart<PhysicsPart>().InInventory);
                CollectionAssert.AreEqual(new[] { tonic }, container.Contents);
            }
            else
            {
                Assert.IsEmpty(container.Contents);
                Assert.IsNull(tonic.GetPart<PhysicsPart>().InInventory);
            }
            Assert.AreEqual(emptyFlasks + (!cancel && verb == "Drink" ? 1 : 0),
                r.Pack.Objects.Count(item => item.BlueprintName == "TonicFlask"));
            Assert.AreEqual(2, looseTonic.GetPart<StackerPart>().StackCount);
            Assert.AreSame(r.Player, looseTonic.GetPart<PhysicsPart>().InInventory);
            Assert.True(r.UI.IsOpen);
            Assert.AreEqual(!cancel, r.UI.ConsumePendingEverydayTurn());
            var selection = (Entity)Call(r.UI, "ConsumePendingHealingSelection");
            if (cancel)
            {
                Assert.AreEqual(originalHp, hp.Value);
                Assert.IsNull(selection);
            }
            else
            {
                Assert.Greater(hp.Value, originalHp);
                Assert.AreSame(tonic, selection);
                Call(r.UI, "RefreshAfterHealing", selection);
            }

            Assert.AreSame(remaining > 0 ? tonic : fallback, DenseSelected(r));
            if (remaining == 0) CollectionAssert.DoesNotContain(DenseOwners(r), tonic);
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [TestCase("complete")]
        [TestCase("changed quantity")]
        [TestCase("late lock")]
        [TestCase("holder dropped")]
        public void StoredTonicKeepsScopedPaymentAndUsesHealingOnlyOnCommit(string outcome)
        {
            using var r = new Rig();
            var tonic = r.Factory.CreateEntity("HealingTonic");
            var vessel = r.Factory.CreateEntity("FieldSatchel");
            var container = vessel.GetPart<ContainerPart>();
            var stack = tonic.GetPart<StackerPart>();
            stack.StackCount = outcome == "changed quantity" || outcome == "holder dropped" ? 2 : 1;
            Assert.True(container.AddItem(tonic));
            Assert.True(r.Pack.AddObject(vessel));
            var hp = r.Player.GetStat("Hitpoints");
            hp.BaseValue = 10;
            int originalHp = hp.Value;
            if (outcome != "complete")
                r.Player.AddPart(new FiftyWorldEventProbe
                {
                    Callback = e =>
                    {
                        if (e.ID != "AfterInventoryAction") return;
                        hp.BaseValue -= 2;
                        if (outcome == "late lock") container.Locked = true;
                        else if (outcome == "holder dropped")
                        {
                            Assert.True(r.Pack.RemoveObject(vessel));
                            Assert.True(r.UI.CurrentZone.AddEntity(vessel, 11, 10));
                        }
                        else stack.StackCount++;
                    }
                });

            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(vessel)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(tonic)));
            var options = ((IList)Get(r.UI, "_ledgerCommands")).Cast<object>().ToArray();
            int drink = Array.FindIndex(options, row => ((string)Get(row, "Label")).StartsWith("Drink", StringComparison.Ordinal));
            Assert.That(drink, Is.GreaterThanOrEqualTo(0));
            r.ActivatePainted(r.FindHit("PopupRow", drink));

            if (outcome == "complete")
            {
                Assert.IsEmpty(container.Contents);
                Assert.IsNull(tonic.GetPart<PhysicsPart>().InInventory);
                Assert.That(hp.Value, Is.GreaterThan(originalHp));
                Assert.True(r.UI.ConsumePendingEverydayTurn());
            }
            else
            {
                Assert.AreEqual(originalHp - 2, hp.Value, "The independent injury remains and tonic healing was never applied.");
                Assert.AreSame(vessel, tonic.GetPart<PhysicsPart>().InInventory);
                CollectionAssert.AreEqual(new[] { tonic }, container.Contents);
                int expectedUnits = outcome == "late lock" ? 1 : outcome == "holder dropped" ? 2 : 3;
                Assert.AreEqual(expectedUnits, stack.StackCount);
                if (outcome == "holder dropped")
                {
                    Assert.False(r.Pack.Contains(vessel));
                    Assert.AreSame(r.UI.CurrentZone.GetCell(11, 10), r.UI.CurrentZone.GetEntityCell(vessel));
                }
                Assert.False(r.UI.ConsumePendingEverydayTurn());
            }
        }

        [TestCase("SumpsievePad", "gas poison", false)]
        [TestCase("SumpsievePad", "poison", false)]
        [TestCase("Antidote", "gas poison", true)]
        [TestCase("Panacea", "all ailments", true)]
        [TestCase("KnotflaxBandage", "bleeding", false)]
        [TestCase("ClaspbeanPulp", "bleeding", false)]
        [TestCase("MargincressRibbon", "bleeding", false)]
        [TestCase("BurnSalve", "burning", false)]
        [TestCase("SootrootPulp", "burning", false)]
        [TestCase("AbsentmintLeaf", "confusion", false)]
        [TestCase("BrinebuttonPaste", "fungus", false)]
        [TestCase("SumpsievePad", "no matching ailment", false)]
        public void UseOneStoredCureThroughThePack(string blueprint, string treatment, bool bottled)
        {
            using var r = new Rig();
            var item = r.Factory.CreateEntity(blueprint);
            item.GetPart<StackerPart>().StackCount = 2;
            var bag = r.Factory.CreateEntity("FieldSatchel");
            Assert.True(bag.GetPart<ContainerPart>().AddItem(item));
            Assert.True(r.Pack.AddObject(bag));
            var conditions = PaidSelfConsumptionInputTests.ConditionsToTreat(treatment);
            var unrelated = PaidSelfConsumptionInputTests.UnrelatedCondition(treatment);
            foreach (var effect in conditions) Assert.True(r.Player.ApplyEffect(effect, null, r.UI.CurrentZone));
            Assert.True(r.Player.ApplyEffect(unrelated, null, r.UI.CurrentZone));
            var looseActions = new InventoryActionList();
            var offer = GameEvent.New("GetInventoryActions");
            offer.SetParameter("Actions", (object)looseActions);
            item.FireEventAndRelease(offer);
            var looseHint = looseActions.Actions.Single(action => action.Command == "ApplyTonic").Hint;
            Assert.That(looseHint, Is.Not.Null.And.Not.Empty);
            var effects = r.Player.GetPart<StatusEffectsPart>();
            var hp = r.Player.GetStat("Hitpoints");
            int before = hp.Value;
            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(bag)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(item)));
            var row = ((IList)Get(r.UI, "_ledgerCommands")).Cast<object>().First();
            StringAssert.StartsWith(bottled ? "Drink one " : "Apply one ", (string)Get(row, "Label"));
            Assert.That(r.Labels().Any(text => text.Content == looseHint), "Show the same use hint as the loose remedy.");
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            r.ActivatePainted(r.FindHit("PopupRow", 0));
            Assert.True(r.UI.IsOpen);
            Assert.True(r.UI.ConsumePendingEverydayTurn());
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            Assert.AreSame(item, Call(r.UI, "ConsumePendingHealingSelection"));
            Assert.AreEqual(before, hp.Value);
            foreach (var effect in conditions) CollectionAssert.DoesNotContain(effects.GetAllEffects(), effect);
            CollectionAssert.Contains(effects.GetAllEffects(), unrelated);
            Assert.AreEqual(1, item.GetPart<StackerPart>().StackCount);
            Assert.AreSame(bag, item.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(bottled ? 1 : 0, r.Pack.Objects.Count(o => o.BlueprintName == "TonicFlask"));
        }

        [TestCase("different cure")]
        [TestCase("replaced cure part")]
        [TestCase("different empty bottle")]
        [TestCase("changed trade restriction")]
        public void ChangedStoredRemedyLeavesBothTheConditionAndDoseIntact(string change)
        {
            using var r = new Rig();
            var item = r.Factory.CreateEntity("Antidote");
            var bag = r.Factory.CreateEntity("CampBox");
            Assert.True(bag.GetPart<ContainerPart>().AddItem(item));
            Assert.True(r.Pack.AddObject(bag));
            var poison = new PoisonedByGasEffect { Duration = 9 };
            Assert.True(r.Player.ApplyEffect(poison, null, r.UI.CurrentZone));
            r.Player.AddPart(new FiftyWorldEventProbe
            {
                Callback = ev =>
                {
                    if (ev.ID != "AfterInventoryAction") return;
                    var cure = item.GetPart<CureTonicPart>();
                    switch (change)
                    {
                        case "different cure": cure.CureEffect = nameof(BleedingEffect); break;
                        case "replaced cure part":
                            Assert.True(item.RemovePart(cure));
                            item.AddPart(new CureTonicPart { CureEffect = cure.CureEffect });
                            break;
                        case "different empty bottle": item.GetPart<TonicPart>().EmptyVesselBlueprint = "LiquidFlask"; break;
                        case "changed trade restriction": item.SetTag("NoTrade"); break;
                    }
                }
            });
            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(bag)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(item)));
            r.ActivatePainted(r.FindHit("PopupRow", 0));
            Assert.True(r.UI.IsOpen);
            Assert.False(r.UI.ConsumePendingEverydayTurn());
            CollectionAssert.Contains(r.Player.GetPart<StatusEffectsPart>().GetAllEffects(), poison);
            CollectionAssert.AreEqual(new[] { item }, bag.GetPart<ContainerPart>().Contents);
            Assert.AreSame(bag, item.GetPart<PhysicsPart>().InInventory);
            Assert.False(r.Pack.Objects.Any(o => o.BlueprintName == "TonicFlask" || o.BlueprintName == "LiquidFlask"));
        }

        [TestCase("BrewedTonic", "mending brew")]
        [TestCase("KnitmossPad", "prepared food")]
        [TestCase("KnitmossPad", "unrecognized effect")]
        [TestCase("ClaspbeanPulp", "unknown target")]
        [TestCase("ClaspbeanPulp", "missing target")]
        [TestCase("ClaspbeanPulp", "mixed healing")]
        [TestCase("ClaspbeanPulp", "two cures")]
        [TestCase("ShalebeanWax", "status")]
        public void StoredGoodsWithOtherUsesRetainTheTakeAction(string blueprint, string kind)
        {
            using var r = new Rig();
            var item = r.Factory.CreateEntity(blueprint);
            var tonic = item.GetPart<TonicPart>();
            if (kind == "unknown target") item.GetPart<CureTonicPart>().CureEffect = "UnrecognizedAilment";
            if (kind == "two cures") item.AddPart(new CureTonicPart { CureEffect = "All" });
            if (kind == "missing target") item.GetPart<CureTonicPart>().CureEffect = "";
            if (kind == "mixed healing") tonic.Healing = "1d4";
            if (kind == "mending brew")
            {
                tonic.Healing = "3d4";
                item.AddPart(new BrewItemPart { EffectsRaw = "Burning:2" });
            }
            if (kind == "prepared food") tonic.PreparedFood = true;
            if (kind == "unrecognized effect") tonic.Effect = "Other";
            var vessel = r.Factory.CreateEntity("FieldSatchel");
            Assert.True(vessel.GetPart<ContainerPart>().AddItem(item));
            Assert.True(r.Pack.AddObject(vessel));
            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(vessel)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(item)));
            var labels = ((IList)Get(r.UI, "_ledgerCommands")).Cast<object>()
                .Select(row => (string)Get(row, "Label")).ToArray();
            CollectionAssert.Contains(labels, "Take to pack");
            Assert.False(labels.Any(label => label.StartsWith("Apply ", StringComparison.Ordinal)
                || label.StartsWith("Drink ", StringComparison.Ordinal)));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }

        [TestCase("2147483649d6")]
        [TestCase("2d2147483647")]
        [TestCase("1d4-9")]
        public void AnInvalidHealingPayloadRetainsTakeWithoutOfferingDirectUse(string dice)
        {
            using var r = new Rig();
            var tonic = r.Factory.CreateEntity("HealingTonic");
            tonic.GetPart<TonicPart>().Healing = dice;
            var vessel = r.Factory.CreateEntity("FieldSatchel");
            Assert.True(vessel.GetPart<ContainerPart>().AddItem(tonic));
            Assert.True(r.Pack.AddObject(vessel));
            r.Open();
            r.Tab(1);
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(vessel)));
            r.ActivatePainted(r.FindHit("Item", r.InventoryRow(tonic)));
            var options = ((IList)Get(r.UI, "_ledgerCommands")).Cast<object>()
                .Select(row => (string)Get(row, "Label")).ToArray();
            CollectionAssert.Contains(options, "Take to pack");
            Assert.False(options.Any(label => label.StartsWith("Drink", StringComparison.Ordinal)));
            Assert.False(r.UI.ConsumePendingEverydayTurn());
        }
    }
}
