using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public abstract class ItemUtility35CompanionFixture : FiftyWorldFixture
    {
        protected Entity Companion(int x = 11, int y = 10)
        {
            var target = Place("MarlbackScrabbler", x, y);
            Assert.True(target.GetPart<BrainPart>().SetPartyLeader(Actor));
            target.GetStat("Hitpoints").BaseValue = target.GetStat("Hitpoints").Max;
            return target;
        }
        protected string SelectCare(Entity item, Entity target, bool meal = false)
            => Choice(item, meal ? "ShareMeal|" : "TreatCompanion|", a => a.Command.Split('|')[4] == Id(target));
        protected static bool CareAction(InventoryAction a) => a.Command.StartsWith("TreatCompanion|", StringComparison.Ordinal)
            || a.Command.StartsWith("ShareMeal|", StringComparison.Ordinal);
        protected static int Amount(Entity item) => item.GetPart<StackerPart>()?.StackCount ?? 1;
        protected static Effect Need(Entity target, string item)
        {
            Effect effect = null;
            switch (item)
            {
                case "HealingTonic": case "KnitmossPad": target.GetStat("Hitpoints").BaseValue = 1; break;
                case "Antidote": case "SumpsievePad": case "SoddenFieldDressing": effect = new PoisonedEffect(); break;
                case "BurnSalve": case "SootrootPulp": effect = new BurningEffect(); break;
                case "Panacea": case "AbsentmintLeaf": effect = new ConfusedEffect(); break;
                default: effect = new BleedingEffect(); break;
            }
            if (effect != null) Assert.True(target.ApplyEffect(effect));
            return effect;
        }
        protected sealed class Hook : Part
        {
            readonly string eventId; readonly Func<GameEvent, bool> callback;
            public Hook(string id, Func<GameEvent, bool> action) { eventId = id; callback = action; }
            public override bool HandleEvent(GameEvent e) => e.ID != eventId || callback(e);
        }
    }

    public sealed class ItemUtility35CompanionTests : ItemUtility35CompanionFixture
    {
        const string Meals = "share a meal";

        Cell SharedSquare()
        {
            var cell = Zone.GetCell(11, 10);
            cell.IsVisible = cell.Explored = true;
            return cell;
        }

        [TestCase(false)] [TestCase(true)]
        public void SelectThePatient_NotAnotherCreatureOnTheSameSquare(bool group)
        {
            var cell = SharedSquare();
            var friend = Companion();
            var bear = Place("CaveBear");
            var floor = Place("SandstoneFloor");
            friend.GetStat("Hitpoints").BaseValue = 1;
            var food = Carry("ToastedEmberwheat");
            Carry("HealingTonic");
            if (group) { Carry("RoastedHearthbulb"); Carry("CookedMeat"); }
            Flask();
            var picker = WorldInteractionSystem.BuildTargetPickerActions(cell, Actor);
            foreach (var other in new[] { bear, floor })
            {
                Assert.True(picker.Any(r => r.Command == WorldInteractionSystem.PickTargetCommandPrefix + other.ID));
                var menu = WorldMenuLayout.Target(other, cell, Actor);
                Assert.False(menu.Any(r => r.Name == "TreatCompanion" || r.Name == "ShareMeal"
                    || WorldInteractionSystem.ToolGroupHeading(r.Command) == Meals), other.BlueprintName);
                Assert.False(WorldMenuLayout.Children(cell, Actor, Meals, other, false).Any(r => r.Via == food));
                Assert.True(menu.Any(r => r.Display.IndexOf("pour", StringComparison.OrdinalIgnoreCase) >= 0));
            }
            var rows = WorldMenuLayout.Target(friend, cell, Actor);
            Assert.True(rows.Any(r => r.Name == "TreatCompanion" && r.VisibleWorldTarget == friend));
            Assert.AreEqual(group, rows.Any(r => WorldInteractionSystem.ToolGroupHeading(r.Command) == Meals));
            if (group) rows = WorldMenuLayout.Children(cell, Actor, Meals, friend, false);
            var share = rows.Single(r => r.Via == food && r.Name == "ShareMeal");
            Assert.That(share.Display, Does.Contain(friend.GetDisplayName()));
            Assert.True(Act(share.Via, share.Command));
            Assert.True(friend.HasEffect<PreparedMealEffect>());
            Assert.False(bear.HasEffect<PreparedMealEffect>());
        }

        [Test]
        public void SelectThePatient_KeepIdenticalRecipientsSeparateAndExpireTheOldSelection()
        {
            var cell = SharedSquare();
            var first = Companion();
            var second = Companion();
            var toast = Carry("ToastedEmberwheat");
            Carry("RoastedHearthbulb"); Carry("CookedMeat");
            Assert.AreEqual(first.GetDisplayName(), second.GetDisplayName());
            foreach (var friend in new[] { first, second })
            {
                var group = WorldMenuLayout.Children(cell, Actor, Meals, friend, false).Where(r => r.Via != null).ToList();
                Assert.AreEqual(3, group.Count);
                Assert.True(group.All(r => r.VisibleWorldTarget == friend));
            }
            var all = WorldMenuLayout.Children(cell, Actor, Meals, null, true).Where(r => r.Via == toast).ToList();
            Assert.AreEqual(2, all.Count);
            Assert.That(all[0].Display, Does.Contain(first.GetDisplayName()));
            Assert.AreNotEqual(all[0].WorldMenuAside, all[1].WorldMenuAside);
            var old = all.Single(r => r.VisibleWorldTarget == first);
            Assert.True(Zone.MoveEntity(first, 12, 10));
            Assert.False(Act(toast, old.Command));
            Assert.That(Pack.Objects, Has.Member(toast));
            Assert.False(second.HasEffect<PreparedMealEffect>());
            Assert.False(WorldMenuLayout.Children(cell, Actor, Meals, first, false).Any(r => r.Via == toast));
            Assert.True(Actions(toast).Any(r => r.VisibleWorldTarget == second));
        }

        [Test]
        public void SelectThePatient_AidFollowsTheDisclosedPatientEvenWhenTheDoseIsDisabled()
        {
            var cell = SharedSquare();
            var friend = Companion();
            var bear = Place("CaveBear");
            var low = friend.GetStat("Hitpoints");
            low.BaseValue = 1;
            Need(friend, "Antidote");
            var tonic = Carry("HealingTonic"); Carry("Antidote"); Carry("SumpsievePad");
            const string aid = "give first aid";
            Assert.False(WorldMenuLayout.Target(bear, cell, Actor)
                .Any(r => WorldInteractionSystem.ToolGroupHeading(r.Command) == aid || r.Name == "TreatCompanion"));
            var rows = WorldMenuLayout.Children(cell, Actor, aid, friend, false).Where(r => r.Via != null).ToList();
            Assert.AreEqual(3, rows.Count);
            Assert.True(rows.All(r => r.VisibleWorldTarget == friend && r.Display.Contains(friend.GetDisplayName())));
            tonic.GetPart<TonicPart>().EmptyVesselBlueprint = "Dagger";
            Assert.False(WorldMenuLayout.Target(bear, cell, Actor).Any(r => r.Via == tonic));
            Assert.True(WorldMenuLayout.Target(friend, cell, Actor).Any(r => r.Via == tonic && r.IsDisabled));
            friend.GetPart<RenderPart>().Visible = false;
            Assert.False(WorldMenuLayout.Children(cell, Actor, aid, null, true).Any(r => r.Via != null));
            Assert.AreEqual(1, low.Value);
            Assert.That(Pack.Objects, Has.Member(tonic));
        }

        [Test]
        public void SelectThePatient_ReceiptNamesTheSharedUnitInsteadOfWhatRemains()
        {
            var friend = Companion();
            var toast = Carry("ToastedEmberwheat");
            toast.GetPart<StackerPart>().StackCount = 3;
            Assert.True(Act(toast, SelectCare(toast, friend, true)));
            Assert.AreEqual(2, Amount(toast));
            Assert.That(MessageLog.GetLast(), Is.EqualTo("You share toasted emberwheat with " + friend.GetDisplayName() + "."));
        }

        [TestCase("ClayFlask", "clay flask")]
        [TestCase("TonicFlask", "tonic flask")]
        [TestCase("GreybladderCup", "greybladder cup")]
        [TestCase("LiquidFlask", "liquid flask")]
        [TestCase("WritingInkVial", "writing ink vial")]
        public void AidPreview_TheNamedEmptyIsTheOneTheHelperActuallyGets(string blueprint, string name)
        {
            var patient = Companion();
            var hp = patient.GetStat("Hitpoints");
            hp.BaseValue = hp.Max - 4;
            var tonic = Carry("HealingTonic");
            tonic.GetPart<TonicPart>().EmptyVesselBlueprint = blueprint;
            var choice = Actions(tonic).Single(CareAction);
            Assert.That(choice.Hint, Does.Contain("empty " + name));
            Assert.That(CompanionCareActions.DescribeSelection(Actor, tonic, Zone, choice.Command),
                Does.Contain("empty " + name));
            Assert.False(Pack.Objects.Any(i => i.BlueprintName == blueprint));
            Assert.True(Act(tonic, choice.Command));
            Assert.That(hp.Value, Is.EqualTo(hp.Max));
            Assert.That(Pack.Objects.Single(i => i.BlueprintName == blueprint).GetPart<LiquidVesselPart>().Volume, Is.Zero);
        }

        [Test]
        public void AidPreview_InvalidBottleDoesNotPromiseAPaymentOrAHeal()
        {
            var patient = Companion();
            patient.GetStat("Hitpoints").BaseValue = 1;
            var tonic = Carry("HealingTonic");
            string command = SelectCare(tonic, patient);
            tonic.GetPart<TonicPart>().EmptyVesselBlueprint = "Dagger";
            var refusal = Actions(tonic).Single(c => c.DisabledCode == "care-container");
            Assert.That(refusal.Display, Does.Not.Contain("HP now"));
            Assert.That(refusal.DisabledReason, Does.Contain("another remedy"));
            Assert.Null(CompanionCareActions.DescribeSelection(Actor, tonic, Zone, command));
            Assert.False(Act(tonic, command));
            Assert.That(patient.GetStatValue("Hitpoints"), Is.EqualTo(1));
            Assert.That(Pack.Objects, Has.Member(tonic));
        }

        [TestCase("Starapple", 2, 8)]
        [TestCase("CandyCarrot", 1, 4)]
        [TestCase("Emberwheat", 2, 8)]
        [TestCase("Mushroom", 1, 4)]
        [TestCase("DriedMeat", 3, 12)]
        [TestCase("WildBerries", 1, 3)]
        [TestCase("Honeycomb", 1, 6)]
        [TestCase("SaltbriarSprig", 1, 2)]
        [TestCase("Hearthbulb", 1, 4)]
        [TestCase("LakePerch", 2, 8)]
        [TestCase("RoastedLakePerch", 4, 10)]
        [TestCase("CutlassPerch", 2, 8)]
        [TestCase("RoastedCutlassPerch", 4, 10)]
        [TestCase("SaltCuredPerch", 4, 13)]
        [TestCase("CookedMeat", 3, 12, "Toughness")]
        [TestCase("ToastedEmberwheat", 3, 12, "replaces")]
        [TestCase("RoastedMushroom", 3, 12, "replaces")]
        [TestCase("RoastedHearthbulb", 2, 8, "replaces")]
        [TestCase("RoastedStarapple", 3, 12, "replaces")]
        [TestCase("FieldMeal", 3, 12, "one bleed")]
        [TestCase("HealingTonic", 8, 28, "empty tonic flask")]
        [TestCase("KnitmossPad", 2, 8)]
        public void AidPreview_EverySharedHealUsesTheRecipientsCap(string name, int low, int high, string extra = null)
        {
            var target = Companion();
            var hp = target.GetStat("Hitpoints");
            hp.Max = 40;
            hp.BaseValue = 1;
            Assert.True(target.ApplyEffect(new BleedingEffect()));
            var supply = Carry(name);
            var choice = Actions(supply).Single(CareAction);
            Assert.That(choice.Display, Does.Contain($"heal {low} to {high} HP now"), name);
            if (extra != null) Assert.That(choice.Hint, Does.Contain(extra));
            Assert.That(choice.Hint.Contains("empty tonic flask"), Is.EqualTo(name == "HealingTonic"));
            Assert.That(choice.Hint.Contains("Won't stop bleeding"), Is.EqualTo(name != "FieldMeal"));
            hp.BaseValue = 39;
            string details = CompanionCareActions.DescribeSelection(Actor, supply, Zone, choice.Command);
            Assert.That(details, Does.Contain("heal 1 HP now").And.Contain("39 / 40"));
            if (extra != null) Assert.That(details, Does.Contain(extra));
            Assert.That(hp.Value, Is.EqualTo(39));
            Assert.That(Pack.Objects, Has.Member(supply));
            Assert.That(Act(supply, choice.Command), Is.True);
            Assert.That(hp.Value, Is.EqualTo(40));
            Assert.That(target.GetEffect<BleedingEffect>() != null, Is.EqualTo(name != "FieldMeal"));
        }

        [Test]
        public void AidPreview_TwoDifferentPatientsAndAnOutdatedSelection()
        {
            var near = Companion();
            var far = Companion(9, 10);
            near.GetStat("Hitpoints").BaseValue = near.GetStat("Hitpoints").Max - 2;
            far.GetStat("Hitpoints").BaseValue = far.GetStat("Hitpoints").Max - 5;
            var medicine = Carry("HealingTonic");
            string first = SelectCare(medicine, near), second = SelectCare(medicine, far);
            var choices = Actions(medicine);
            Assert.That(choices.Single(c => c.Command == first).Display, Does.Contain("heal 2 HP now"));
            Assert.That(choices.Single(c => c.Command == second).Display, Does.Contain("heal 5 HP now"));
            Assert.True(Zone.MoveEntity(near, 13, 10));
            Assert.Null(CompanionCareActions.DescribeSelection(Actor, medicine, Zone, first));
            Assert.False(Act(medicine, first));
            Assert.That(Pack.Objects, Has.Member(medicine));
        }

        [Test]
        public void AidPreview_FullHealthPreparationAndFieldMealKeepTheirOtherUses()
        {
            var target = Companion();
            Assert.True(target.ApplyEffect(new BleedingEffect()));
            var meal = Actions(Carry("FieldMeal")).Single(CareAction);
            var food = Actions(Carry("RoastedMushroom")).Single(CareAction);
            Assert.That(meal.Display + meal.Hint, Does.Contain("one bleed").And.Not.Contain("heal 3"));
            Assert.That(food.Display + food.Hint, Does.Contain("replaces").And.Not.Contain("heal 3"));
            Assert.False(Actions(Carry("HealingTonic")).Any(CareAction));
        }

        [TestCase("HealingTonic")] [TestCase("Antidote")] [TestCase("BurnSalve")] [TestCase("Panacea")]
        [TestCase("KnotflaxBandage")] [TestCase("SoddenFieldDressing")] [TestCase("SumpsievePad")]
        [TestCase("ClaspbeanPulp")] [TestCase("MargincressRibbon")] [TestCase("AbsentmintLeaf")]
        [TestCase("KnitmossPad")] [TestCase("SootrootPulp")]
        public void RealCarriedRemedyTreatsAnActuallyNeedyCompanion(string blueprint)
        {
            var target = Companion(); var effect = Need(target, blueprint); var item = Carry(blueprint);
            bool bottled = blueprint is "HealingTonic" or "Panacea" or "Antidote";
            if (bottled) item.GetPart<TonicPart>().EmptyVesselBlueprint = "ClayFlask";
            var preview = Actions(item).Single(CareAction);
            Assert.That(preview.Hint.Contains("empty clay flask"), Is.EqualTo(bottled));
            Assert.That(preview.Hint, Does.Contain("1 turn"));
            if (effect != null) Assert.That(preview.Display, Does.Not.Contain("HP now"));
            int helperHp = Actor.GetStatValue("Hitpoints"), before = target.GetStatValue("Hitpoints");
            Assert.True(Act(item, SelectCare(item, target)));
            Assert.False(Pack.Objects.Contains(item)); Assert.AreEqual(helperHp, Actor.GetStatValue("Hitpoints"));
            var vessels = Pack.Objects.Where(i => i.GetPart<LiquidVesselPart>() != null).ToArray();
            Assert.That(vessels.Length, Is.EqualTo(bottled ? 1 : 0));
            if (bottled)
            {
                Assert.That(vessels[0].BlueprintName, Is.EqualTo("ClayFlask"));
                Assert.That(vessels[0].GetPart<LiquidVesselPart>().Volume, Is.Zero);
            }
            if (effect != null) Assert.False(target.GetPart<StatusEffectsPart>().GetAllEffects().Contains(effect));
            else Assert.Greater(target.GetStatValue("Hitpoints"), before);
            if (blueprint == "BurnSalve" || blueprint == "SootrootPulp")
                Assert.LessOrEqual(target.GetPart<ThermalPart>().Temperature, target.GetPart<ThermalPart>().AmbientTemperature);
        }

        [Test]
        public void OlderBurnSalveIsAppliedFromItsWrapping()
        {
            var salve = Factory.CreateEntity("BurnSalve");
            Assert.That(salve.GetPart<TonicPart>().Drink, Is.False);
            salve.GetPart<TonicPart>().Drink = true;
            var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(salve, Factory);
            Assert.That(loaded.GetPart<TonicPart>().Drink, Is.False);
        }

        [Test]
        public void GivingFoodUsesTheMealEvenIfTheItemAlsoHasABottledAction()
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 1;
            var meal = Carry("RoastedLakePerch");
            meal.AddPart(new TonicPart { Drink = true, EmptyVesselBlueprint = "Dagger" });
            Assert.True(Act(meal, SelectCare(meal, target, true)));
            Assert.Greater(target.GetStatValue("Hitpoints"), 1);
            Assert.False(Pack.Objects.Any(i => i.HasPart<LiquidVesselPart>()));
        }

        [TestCase(true)] [TestCase(false)]
        public void RefusedCompanionDrinkReturnsNeitherHealingNorAFlask(bool lateVeto)
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 1;
            var medicine = Carry("HealingTonic");
            var selected = SelectCare(medicine, target);
            if (lateVeto) FailAfter();
            else medicine.GetPart<TonicPart>().EmptyVesselBlueprint = "Dagger";

            Assert.False(Act(medicine, selected));
            Assert.That(target.GetStatValue("Hitpoints"), Is.EqualTo(1));
            Assert.That(Pack.Objects, Does.Contain(medicine));
            Assert.False(Pack.Objects.Any(i => i.HasPart<LiquidVesselPart>()));
        }

        [Test]
        public void VesselChangedDuringTreatmentKeepsTheDoseAndItsNewVesselType()
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 1;
            var item = Carry("HealingTonic");
            string command = SelectCare(item, target);
            Actor.AddPart(new Hook("AfterInventoryAction", e =>
            {
                item.GetPart<TonicPart>().EmptyVesselBlueprint = "ClayFlask";
                return true;
            }));
            Assert.False(Act(item, command));
            Assert.That(target.GetStatValue("Hitpoints"), Is.EqualTo(1));
            Assert.That(Pack.Objects, Does.Contain(item));
            Assert.That(item.GetPart<TonicPart>().EmptyVesselBlueprint, Is.EqualTo("ClayFlask"));
            Assert.False(Pack.Objects.Any(i => i.HasPart<LiquidVesselPart>()));
        }

        [TestCase("HealingTonic")] [TestCase("Antidote")] [TestCase("BurnSalve")] [TestCase("Panacea")]
        [TestCase("KnotflaxBandage")] [TestCase("SoddenFieldDressing")] [TestCase("SumpsievePad")]
        [TestCase("ClaspbeanPulp")] [TestCase("MargincressRibbon")] [TestCase("AbsentmintLeaf")]
        [TestCase("KnitmossPad")] [TestCase("SootrootPulp")] [TestCase("FieldMeal")]
        public void UnaffectedCompanionNeverOffersWastefulCare(string blueprint)
        {
            Companion(); var item = Carry(blueprint);
            Assert.False(Actions(item).Any(CareAction)); Assert.Contains(item, Pack.Objects);
        }

        [TestCase("CookedMeat", "Toughness", 2)] [TestCase("ToastedEmberwheat", "HeatResistance", 20)]
        [TestCase("RoastedMushroom", "AcidResistance", 20)] [TestCase("RoastedHearthbulb", "ColdResistance", 20)]
        [TestCase("RoastedStarapple", "DV", 1)]
        public void SharedPreparedMealChangesOnlyTheCompanionsPreparation(string blueprint, string stat, int bonus)
        {
            var target = Companion(); int original = target.GetStatValue(stat); var item = Carry(blueprint);
            Assert.True(Act(item, SelectCare(item, target, true)));
            var meal = target.GetEffect<PreparedMealEffect>(); Assert.NotNull(meal);
            Assert.AreEqual(stat, meal.StatName); Assert.AreEqual(bonus, meal.Bonus); Assert.AreEqual(100, meal.Duration);
            Assert.AreEqual(original + bonus, target.GetStatValue(stat)); Assert.False(Actor.HasEffect<PreparedMealEffect>());
            Assert.False(Pack.Objects.Contains(item));
        }

        [Test] public void FieldMealSharesItsActualHealingAndOneBleedWithoutReplacingPreparation()
        {
            var target = Companion(); target.GetStat("Hitpoints").BaseValue = 1;
            var bleed = new BleedingEffect(); Assert.True(target.ApplyEffect(bleed));
            var meal = new PreparedMealEffect("ColdResistance", 20); Assert.True(target.ApplyEffect(meal));
            var item = Carry("FieldMeal"); Assert.True(Act(item, SelectCare(item, target, true)));
            Assert.Greater(target.GetStatValue("Hitpoints"), 1); Assert.False(target.HasEffect<BleedingEffect>());
            Assert.AreSame(meal, target.GetEffect<PreparedMealEffect>()); Assert.False(Pack.Objects.Contains(item));
        }

        [TestCase("LakePerch", false)] [TestCase("LakePerch", true)]
        [TestCase("CutlassPerch", false)] [TestCase("CutlassPerch", true)]
        [TestCase("RoastedLakePerch", false)] [TestCase("RoastedLakePerch", true)]
        [TestCase("RoastedCutlassPerch", false)] [TestCase("RoastedCutlassPerch", true)]
        [TestCase("SaltCuredPerch", false)] [TestCase("SaltCuredPerch", true)]
        public void PerchSharesOnePortionWithoutReplacingPreparation(string blueprint, bool loaded)
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 1;
            var prepared = new PreparedMealEffect("ColdResistance", 20);
            Assert.True(target.ApplyEffect(prepared));
            var bleeding = new BleedingEffect();
            Assert.True(target.ApplyEffect(bleeding));
            var perch = Factory.CreateEntity(blueprint);
            perch.GetPart<StackerPart>().StackCount = 2;
            if (loaded) perch = PartRoundTripHelper.RoundTripEntityViaTokenGraph(perch);
            Assert.True(Pack.AddObject(perch));
            int actorHp = Actor.GetStatValue("Hitpoints");

            var (low, high) = blueprint switch {
                "LakePerch" or "CutlassPerch" => (2, 8),
                "SaltCuredPerch" => (4, 13),
                _ => (4, 10)
            };
            var share = Actions(perch).Single(CareAction);
            Assert.That(share.Display, Does.Contain($"heal {low} to {high} HP"));
            Assert.True(Act(perch, share.Command));
            Assert.That(target.GetStatValue("Hitpoints"), Is.InRange(1 + low, 1 + high));
            Assert.AreEqual(actorHp, Actor.GetStatValue("Hitpoints"));
            Assert.AreEqual(1, Amount(perch));
            Assert.AreSame(prepared, target.GetEffect<PreparedMealEffect>());
            Assert.AreSame(bleeding, target.GetEffect<BleedingEffect>());
        }

        [Test]
        public void PerchShareLateVetoRestoresTheExactMealAndItsHealing()
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 2;
            var perch = Carry("RoastedLakePerch");
            string choice = SelectCare(perch, target, true);
            FailAfter();

            Assert.False(Act(perch, choice));
            Assert.AreSame(perch, Pack.Objects.Single(item => item.BlueprintName == "RoastedLakePerch"));
            Assert.AreEqual(2, target.GetStatValue("Hitpoints"));
        }

        [TestCase("RoastedLakePerch")]
        [TestCase("LakePerch")]
        [TestCase("CutlassPerch")]
        public void HealthyCompanionKeepsTheFishInYourPack(string blueprint)
        {
            var target = Companion();
            Assert.That(target.GetStatValue("Hitpoints"), Is.EqualTo(target.GetStat("Hitpoints").Max));
            var perch = Carry(blueprint);
            Assert.False(Actions(perch).Any(CareAction));
            Assert.AreEqual(1, Amount(perch));
        }

        [TestCase("2d2147483648")]
        [TestCase("2d2147483647")]
        [TestCase("2d4+2147483647")]
        public void InvalidMealRollCannotOfferAid(string roll)
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 1;
            var food = Carry("DriedMeat");
            food.GetPart<FoodPart>().Healing = roll;
            Assert.False(Actions(food).Any(CareAction));
            Assert.That(Pack.Objects, Does.Contain(food));
        }

        [Test]
        public void RawMeatClassifiedAsAnIngredientCannotBeSharedAsAMeal()
        {
            var target = Companion();
            target.GetStat("Hitpoints").BaseValue = 1;
            var food = Carry("RawMeat");
            Assert.False(Actions(food).Any(CareAction));
        }

        [TestCase("SoddenFieldDressing", false)] [TestCase("SumpsievePad", true)] [TestCase("Antidote", true)]
        public void RealGasPoisonCureDistinctionIsPreserved(string blueprint, bool treatsGas)
        {
            var target = Companion(); var poison = new PoisonedByGasEffect { Duration = 5 }; Assert.True(target.ApplyEffect(poison));
            var item = Carry(blueprint); Assert.AreEqual(treatsGas, Actions(item).Any(CareAction));
            if (treatsGas) Assert.True(Act(item, SelectCare(item, target)));
            Assert.AreEqual(!treatsGas, target.HasEffect<PoisonedByGasEffect>());
            Assert.AreEqual(!treatsGas, Pack.Objects.Contains(item));
        }

        [Test] public void BroadCurePreservesPositiveMealAndPartyAllegiance()
        {
            var target = Companion(); var meal = new PreparedMealEffect("HeatResistance", 20); target.ApplyEffect(meal);
            target.ApplyEffect(new ConfusedEffect()); target.ApplyEffect(new PoisonedEffect());
            var item = Carry("Panacea"); Assert.True(Act(item, SelectCare(item, target)));
            Assert.AreSame(meal, target.GetEffect<PreparedMealEffect>()); Assert.AreEqual(20, target.GetStatValue("HeatResistance"));
            Assert.False(target.HasEffect<ConfusedEffect>()); Assert.False(target.HasEffect<PoisonedEffect>());
            Assert.AreSame(Actor, target.GetPart<BrainPart>().PartyLeader);
        }

        [TestCase("stranger")] [TestCase("hostile")] [TestCase("dead")] [TestCase("distant")] [TestCase("self")]
        public void CareRequiresALivingWillingNearbyCompanion(string fault)
        {
            var target = fault == "self" ? Actor : Companion(); target.GetStat("Hitpoints").BaseValue = 1;
            if (fault == "stranger") target.GetPart<BrainPart>().SetPartyLeader(null);
            if (fault == "hostile") target.GetPart<BrainPart>().SetPersonallyHostile(Actor);
            if (fault == "dead") target.GetStat("Hitpoints").BaseValue = 0;
            if (fault == "distant") Zone.MoveEntity(target, 15, 10);
            var item = Carry("HealingTonic"); Assert.False(Actions(item).Any(CareAction)); Assert.Contains(item, Pack.Objects);
        }

        [Test] public void IncapacitatedCompanionCanReceiveTheCureTheyNeed()
        {
            var target = Companion(); target.ApplyEffect(new StunnedEffect()); target.ApplyEffect(new PoisonedEffect());
            var item = Carry("Antidote"); Assert.True(Act(item, SelectCare(item, target)));
            Assert.False(target.HasEffect<PoisonedEffect>()); Assert.True(target.HasEffect<StunnedEffect>());
        }

        [Test] public void ANewMealReplacesRatherThanStacksAndIdenticalFullMealIsANoOp()
        {
            var target = Companion(); int cold = target.GetStatValue("ColdResistance"), heat = target.GetStatValue("HeatResistance");
            target.ApplyEffect(new PreparedMealEffect("ColdResistance", 20));
            var item = Carry("ToastedEmberwheat"); Assert.True(Act(item, SelectCare(item, target, true)));
            Assert.AreEqual(cold, target.GetStatValue("ColdResistance")); Assert.AreEqual(heat + 20, target.GetStatValue("HeatResistance"));
            Assert.AreEqual(1, target.GetPart<StatusEffectsPart>().GetAllEffects().OfType<PreparedMealEffect>().Count());
            var second = Carry("ToastedEmberwheat"); Assert.False(Actions(second).Any(CareAction)); Assert.Contains(second, Pack.Objects);
        }

        [Test] public void SharedMealBenefitSurvivesNativeEntitySaveAndExpiresNormally()
        {
            var target = Companion(); var item = Carry("RoastedStarapple"); int before = target.GetStatValue("DV");
            Assert.True(Act(item, SelectCare(item, target, true)));
            var restored = PartRoundTripHelper.RoundTripEntityViaTokenGraph(target);
            Assert.AreEqual(before + 1, restored.GetStatValue("DV"));
            Assert.True(restored.GetPart<StatusEffectsPart>().RemoveEffect<PreparedMealEffect>());
            Assert.AreEqual(before, restored.GetStatValue("DV"));
        }
    }
}
