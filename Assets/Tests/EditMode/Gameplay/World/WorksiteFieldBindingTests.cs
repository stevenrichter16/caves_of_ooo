using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class WorksiteFieldBindingTests : FiftyWorldFixture
    {
        const string Prefix="FieldBinding|";EntityFactory prior;
        [SetUp] public void PrepareBindings(){prior=ForgePart.Factory;ForgePart.Factory=Factory;foreach(var c in Zone.Cells){c.IsVisible=true;c.Explored=true;}Carry("Dagger");}
        [TearDown] public void RestoreBindings(){ForgePart.Factory=prior;}
        Entity Weapon()
        {
            var head=Carry("CinderhookAxeHeadComponent");var haft=Carry("FieldHaftComponent");var binding=Carry("GuardLashingComponent");
            Assert.True(WeaponForgingService.TryForge(Actor,Factory,head,haft,binding,out var weapon,out var reason),reason);return weapon;
        }
        bool Offered(Entity w)=>Actions(w).Any(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal));
        [Test] public void BindingCanBeReplacedInTheFieldWhileHeadHaftAndIdentityRemain()
        {
            var weapon=Weapon();var replacement=Carry("PlainCordBindingComponent");var assembly=weapon.GetPart<WeaponAssemblyPart>();
            string id=weapon.ID,head=assembly.BladeBlueprint,haft=assembly.HaftBlueprint;int hit=weapon.GetPart<MeleeWeaponPart>().HitBonus,pen=weapon.GetPart<MeleeWeaponPart>().PenBonus;
            Assert.False(ForgePart.IsNearForge(Actor,Zone));string command=Choice(weapon,Prefix);
            Assert.True(Act(weapon,command));Assert.AreEqual(id,weapon.ID);Assert.AreSame(assembly,weapon.GetPart<WeaponAssemblyPart>());
            Assert.AreEqual(head,assembly.BladeBlueprint);Assert.AreEqual(haft,assembly.HaftBlueprint);Assert.AreEqual(replacement.BlueprintName,assembly.BindingBlueprint);
            Assert.AreEqual(hit-2,weapon.GetPart<MeleeWeaponPart>().HitBonus);Assert.AreEqual(pen+1,weapon.GetPart<MeleeWeaponPart>().PenBonus);
            Assert.AreEqual(0,Count("PlainCordBindingComponent"));Assert.AreEqual(0,Count("GuardLashingComponent"));Assert.False(Act(weapon,command));
        }
        [Test] public void PackRowDeclaresOneActionRatherThanFreeFieldWork()
        {
            var weapon=Weapon();Carry("PlainCordBindingComponent");
            Assert.AreEqual(ActionTime.OneAction,Actions(weapon).Single(a=>a.Command.StartsWith(Prefix,StringComparison.Ordinal)).Time);
        }

        [Test]
        public void FieldBindingPreviewNamesBothBindingsTheCutterAndTheActualWeaponChanges()
        {
            var weapon = Weapon();
            var replacement = Carry("PlainCordBindingComponent");
            var cutter = Pack.Objects.Single(item => item.BlueprintName == "Dagger");
            var assembly = weapon.GetPart<WeaponAssemblyPart>();
            var melee = weapon.GetPart<MeleeWeaponPart>();
            string id = weapon.ID;
            string damage = melee.BaseDamage;
            Assert.That(melee.HitBonus, Is.Zero);
            Assert.That(melee.PenBonus, Is.EqualTo(2));

            var choice = Actions(weapon).Single(row => row.Command.StartsWith(Prefix, StringComparison.Ordinal));
            string preview = string.Join("\n", choice.Display, choice.Hint, choice.RecipeEffects);
            Assert.That(preview, Does.Contain("guard lashing").IgnoreCase
                .And.Contain("plain knotflax binding").IgnoreCase.And.Contain("dagger").IgnoreCase);
            Assert.That(preview, Does.Match(@"(?i)hit bonus\s*:?\s*0\s*(?:to|->|→)\s*-2\b")
                .And.Match(@"(?i)penetration(?: bonus)?\s*:?\s*2\s*(?:to|->|→)\s*3\b"));
            Assert.That(choice.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(Choice(weapon, Prefix), Is.EqualTo(choice.Command),
                "Returning from the reader rebuilds item actions while the open popup still owns its selection.");

            Assert.True(Act(weapon, choice.Command));
            Assert.That(weapon.ID, Is.EqualTo(id));
            Assert.That(weapon.GetPart<WeaponAssemblyPart>(), Is.SameAs(assembly));
            Assert.That(assembly.BladeBlueprint, Is.EqualTo("CinderhookAxeHeadComponent"));
            Assert.That(assembly.HaftBlueprint, Is.EqualTo("FieldHaftComponent"));
            Assert.That(assembly.BindingBlueprint, Is.EqualTo(replacement.BlueprintName));
            Assert.That(melee.BaseDamage, Is.EqualTo(damage));
            Assert.That(melee.HitBonus, Is.EqualTo(-2));
            Assert.That(melee.PenBonus, Is.EqualTo(3));
            Assert.That(Pack.Objects.Single(item => item.BlueprintName == "Dagger"), Is.SameAs(cutter));
            Assert.That(Count("PlainCordBindingComponent") + Count("GuardLashingComponent"), Is.Zero);
        }

        // All twelve distinct binding transitions, with each authored blade,
        // haft, and usable cutter represented without a full Cartesian product.
        [TestCase("CinderhookAxeHeadComponent", "FieldHaftComponent", "GuardLashingComponent", "PlainCordBindingComponent", "Dagger", false, false)]
        [TestCase("CinderhookAxeHeadComponent", "BracedHaftComponent", "GuardLashingComponent", "LeatherBindingComponent", "ShortSword", true, false)]
        [TestCase("TepuiboneHeadComponent", "OakHaftComponent", "GuardLashingComponent", "SerratedEdgeComponent", "Dagger", true, false)]
        [TestCase("TepuiboneHeadComponent", "WillowHaftComponent", "PlainCordBindingComponent", "GuardLashingComponent", "ShortSword", false, false)]
        [TestCase("PeatMalletHeadComponent", "FieldHaftComponent", "PlainCordBindingComponent", "LeatherBindingComponent", "Dagger", true, false)]
        [TestCase("PeatMalletHeadComponent", "BracedHaftComponent", "PlainCordBindingComponent", "SerratedEdgeComponent", "ShortSword", false, false)]
        [TestCase("CounterweightLongBladeComponent", "OakHaftComponent", "LeatherBindingComponent", "GuardLashingComponent", "Dagger", false, false)]
        [TestCase("CounterweightLongBladeComponent", "WillowHaftComponent", "LeatherBindingComponent", "PlainCordBindingComponent", "ShortSword", true, false)]
        [TestCase("SteelBladeComponent", "FieldHaftComponent", "LeatherBindingComponent", "SerratedEdgeComponent", "Dagger", false, true)]
        [TestCase("SteelBladeComponent", "BracedHaftComponent", "SerratedEdgeComponent", "GuardLashingComponent", "ShortSword", true, false)]
        [TestCase("IronSpikeComponent", "OakHaftComponent", "SerratedEdgeComponent", "PlainCordBindingComponent", "Dagger", true, false)]
        [TestCase("IronSpikeComponent", "WillowHaftComponent", "SerratedEdgeComponent", "LeatherBindingComponent", "ShortSword", false, false)]
        public void AuthoredFieldRefitQuotesAndPaysOneExactBinding(string headBlueprint, string haftBlueprint,
            string oldBlueprint, string newBlueprint, string cutterBlueprint, bool equipped, bool sharp)
        {
            var cutter = Pack.Objects.Single(item => item.BlueprintName == "Dagger");
            if (cutterBlueprint != cutter.BlueprintName)
            {
                Assert.True(Pack.RemoveObject(cutter));
                cutter = Carry(cutterBlueprint);
            }
            if (equipped) Assert.True(InventorySystem.Equip(Actor, cutter));

            var head = Carry(headBlueprint);
            var haft = Carry(haftBlueprint);
            var original = Carry(oldBlueprint);
            Assert.True(WeaponForgingService.TryForge(Actor, Factory, head, haft, original, out var weapon, out var reason), reason);
            if (sharp) Assert.True(new SharpTinkerModification().Apply(weapon, out reason), reason);
            var replacement = Carry(newBlueprint);
            var stack = replacement.GetPart<StackerPart>();
            int replacementCount = equipped ? 2 : 1;
            stack.StackCount = replacementCount;

            var bladePart = head.GetPart<WeaponComponentPart>();
            var haftPart = haft.GetPart<WeaponComponentPart>();
            var oldPart = original.GetPart<WeaponComponentPart>();
            var newPart = replacement.GetPart<WeaponComponentPart>();
            int baseHit = bladePart.HitBonus + haftPart.HitBonus;
            int basePenetration = bladePart.PenBonus + haftPart.PenBonus + WeaponForgingService.FittedPenetration + (sharp ? 1 : 0);
            int beforeHit = baseHit + oldPart.HitBonus;
            int beforePenetration = basePenetration + oldPart.PenBonus;
            int afterHit = baseHit + newPart.HitBonus;
            int afterPenetration = basePenetration + newPart.PenBonus;
            var assembly = weapon.GetPart<WeaponAssemblyPart>();
            var melee = weapon.GetPart<MeleeWeaponPart>();
            string weaponId = weapon.ID;
            string damage = melee.BaseDamage;
            var otherOwners = Pack.Objects.Where(item => item != replacement).ToArray();
            Assert.That(melee.HitBonus, Is.EqualTo(beforeHit));
            Assert.That(melee.PenBonus, Is.EqualTo(beforePenetration));

            var row = Actions(weapon).Single(action => action.Command.StartsWith(Prefix, StringComparison.Ordinal));
            Assert.That(row.Display, Does.Contain("old binding lost"));
            Assert.That(row.Hint, Does.Contain(original.GetPart<RenderPart>().DisplayName)
                .And.Contain(replacement.GetPart<RenderPart>().DisplayName).And.Contain(cutter.GetPart<RenderPart>().DisplayName)
                .And.Contain($"Hit bonus: {beforeHit} to {afterHit}")
                .And.Contain($"Penetration: {beforePenetration} to {afterPenetration}"));
            Assert.That(row.Time, Is.EqualTo(ActionTime.OneAction));
            Assert.That(Choice(weapon, Prefix), Is.EqualTo(row.Command));

            Assert.True(Act(weapon, row.Command));
            Assert.That(weapon.ID, Is.EqualTo(weaponId));
            Assert.That(weapon.GetPart<WeaponAssemblyPart>(), Is.SameAs(assembly));
            Assert.That(assembly.BladeBlueprint, Is.EqualTo(headBlueprint));
            Assert.That(assembly.HaftBlueprint, Is.EqualTo(haftBlueprint));
            Assert.That(assembly.BindingBlueprint, Is.EqualTo(newBlueprint));
            Assert.That(melee.BaseDamage, Is.EqualTo(damage));
            Assert.That(melee.HitBonus, Is.EqualTo(afterHit));
            Assert.That(melee.PenBonus, Is.EqualTo(afterPenetration));
            Assert.That(weapon.HasTag("ModSharp"), Is.EqualTo(sharp));
            Assert.That(equipped ? Pack.EquippedItems.Values.Contains(cutter) : Pack.Objects.Contains(cutter), Is.True);
            Assert.That(Count(oldBlueprint), Is.Zero);
            Assert.That(Count(newBlueprint), Is.EqualTo(replacementCount - 1));
            Assert.That(Pack.Objects.Contains(replacement), Is.EqualTo(replacementCount > 1));
            CollectionAssert.AreEquivalent(otherOwners, Pack.Objects.Where(item => item != replacement));
            Assert.False(Act(weapon, row.Command));
        }

        [Test]
        public void WoodOnlyHatchetDoesNotOfferFieldBinding()
        {
            var weapon = Weapon();
            Assert.True(Pack.RemoveObject(Pack.Objects.Single(item => item.BlueprintName == "Dagger")));
            var hatchet = Carry("Hatchet");
            var replacement = Carry("PlainCordBindingComponent");
            var cutter = hatchet.GetPart<CuttingToolPart>();

            Assert.True(cutter.WoodStock);
            Assert.False(cutter.FlexibleStock);
            Assert.False(Offered(weapon));
            Assert.That(weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint, Is.EqualTo("GuardLashingComponent"));
            Assert.True(Pack.Objects.Contains(replacement));
            Assert.True(Pack.Objects.Contains(hatchet));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RefreshedFieldMenuCannotRetargetAStaleCutterOrBinding(bool staleCutter)
        {
            var weapon = Weapon();
            var cutter = Pack.Objects.Single(item => item.BlueprintName == "Dagger");
            var replacement = Carry("PlainCordBindingComponent");
            string previous = Choice(weapon, Prefix);
            var stale = staleCutter ? cutter : replacement;
            Assert.True(Pack.RemoveObject(stale));
            var substitute = Carry(stale.BlueprintName);
            string current = Choice(weapon, Prefix);

            Assert.That(current, Is.Not.EqualTo(previous));
            Assert.False(Act(weapon, previous));
            Assert.That(weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint, Is.EqualTo("GuardLashingComponent"));
            Assert.That(Count("PlainCordBindingComponent"), Is.EqualTo(1));
            Assert.True(Act(weapon, current));
            Assert.That(Pack.Objects.Contains(substitute), Is.EqualTo(staleCutter));
            Assert.That(weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint, Is.EqualTo("PlainCordBindingComponent"));
        }

        [TestCase("no-tool")] [TestCase("blade")] [TestCase("haft")] [TestCase("tempered")] [TestCase("equipped")] [TestCase("stack")]
        public void FieldWorkDoesNotGrantAnOrdinaryForgeRefit(string change)
        {
            var weapon=Weapon();Carry(change=="blade"?"IronSpikeComponent":change=="haft"?"OakHaftComponent":"PlainCordBindingComponent");
            if(change=="no-tool")Pack.RemoveObject(Pack.Objects.Single(e=>e.BlueprintName=="Dagger"));
            if(change=="tempered")weapon.AddPart(new WeaponTemperPart{TemperCount=1});
            if(change=="equipped")Assert.True(InventorySystem.Equip(Actor,weapon));
            if(change=="stack")weapon.GetPart<StackerPart>().StackCount=2;
            Assert.False(Offered(weapon));Assert.AreEqual("GuardLashingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);
        }
        [TestCase("tool-drop")] [TestCase("assembly")] [TestCase("replacement-drop")]
        public void AChangedSelectionCannotExecute(string change)
        {
            var weapon=Weapon();var replacement=Carry("PlainCordBindingComponent");string command=Choice(weapon,Prefix);
            if(change=="tool-drop")Pack.RemoveObject(Pack.Objects.Single(e=>e.BlueprintName=="Dagger"));
            if(change=="assembly")weapon.GetPart<WeaponAssemblyPart>().HaftBlueprint="OakHaftComponent";
            if(change=="replacement-drop")Pack.RemoveObject(replacement);
            Assert.False(Act(weapon,command));Assert.AreEqual("GuardLashingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);
        }
        [Test] public void FailureRefundsTheBindingAndRestoresWeaponContributions()
        {
            var weapon=Weapon();var replacement=Carry("PlainCordBindingComponent");int pen=weapon.GetPart<MeleeWeaponPart>().PenBonus;
            string command=Choice(weapon,Prefix);FailAfter();Assert.False(Act(weapon,command));
            Assert.AreEqual("GuardLashingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);
            Assert.AreEqual(pen,weapon.GetPart<MeleeWeaponPart>().PenBonus);Assert.True(Pack.Objects.Contains(replacement));Assert.AreEqual(0,Count("GuardLashingComponent"));
        }
        [Test] public void SavingTheRefittedWeaponDoesNotProduceAnotherBinding()
        {
            var weapon=Weapon();Carry("PlainCordBindingComponent");Assert.True(Act(weapon,Choice(weapon,Prefix)));
            var saved=PartRoundTripHelper.RoundTripEntityViaTokenGraph(weapon);Assert.AreEqual(weapon.ID,saved.ID);
            Assert.AreEqual("PlainCordBindingComponent",saved.GetPart<WeaponAssemblyPart>().BindingBlueprint);Assert.AreEqual(0,Count("GuardLashingComponent"));
        }
        [Test] public void ReadingWeaponCannotInvalidateItsOpenFieldQuote()
        {
            var weapon=Weapon();Carry("PlainCordBindingComponent");string command=Choice(weapon,Prefix);
            for(int i=0;i<4;i++)Assert.IsNotEmpty(UseGuides.SectionText(weapon,Zone,null,Actor));
            Assert.True(Act(weapon,command));Assert.AreEqual("PlainCordBindingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);
        }
        public sealed class After : Part
        {public Action Callback;public override bool HandleEvent(GameEvent e){if(e.ID=="AfterInventoryAction")Callback?.Invoke();return true;}}
        [Test] public void FailureDoesNotHealIndependentPlayerOrWeaponDamage()
        {
            var weapon=Weapon();Carry("PlainCordBindingComponent");string command=Choice(weapon,Prefix);
            int playerHP=Actor.GetStatValue("Hitpoints"),weaponHP=weapon.GetStatValue("Hitpoints");
            Actor.AddPart(new After{Callback=()=>{Actor.GetStat("Hitpoints").BaseValue--;weapon.GetStat("Hitpoints").BaseValue--;throw new InvalidOperationException("independent injuries");}});
            Assert.False(Act(weapon,command));Assert.AreEqual(playerHP-1,Actor.GetStatValue("Hitpoints"));Assert.AreEqual(weaponHP-1,weapon.GetStatValue("Hitpoints"));
            Assert.AreEqual("GuardLashingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);Assert.AreEqual(1,Count("PlainCordBindingComponent"));
        }
        [Test] public void PaidSharpContributionSurvivesWithoutAccumulating()
        {
            var weapon=Weapon();weapon.SetTag("ModSharp");weapon.GetPart<MeleeWeaponPart>().PenBonus++;
            int before=weapon.GetPart<MeleeWeaponPart>().PenBonus;Carry("PlainCordBindingComponent");
            Assert.True(Act(weapon,Choice(weapon,Prefix)));Assert.AreEqual(before+1,weapon.GetPart<MeleeWeaponPart>().PenBonus);Assert.True(weapon.HasTag("ModSharp"));
        }
        [Test] public void WeaponCannotSupplyItsOwnCuttingWork()
        {
            var weapon=Weapon();weapon.AddPart(new CuttingToolPart());Carry("PlainCordBindingComponent");
            Pack.RemoveObject(Pack.Objects.Single(e=>e.BlueprintName=="Dagger"));Assert.False(Offered(weapon));
        }
        [Test] public void NonemptyTemperResidueCannotBeSilentlyErased()
        {
            var weapon=Weapon();weapon.AddPart(new WeaponTemperPart{TemperCount=0,AppliedSpecsRaw="Burning,20,,2,1"});Carry("PlainCordBindingComponent");Assert.False(Offered(weapon));
        }
        [Test] public void ChangedAuthoredComponentNumbersInvalidateTheQuote()
        {
            var weapon=Weapon();Carry("PlainCordBindingComponent");string command=Choice(weapon,Prefix);
            Factory.Blueprints["FieldHaftComponent"].Parts["WeaponComponent"]["HitBonus"]="500";
            Assert.False(Act(weapon,command));Assert.AreEqual(1,Count("PlainCordBindingComponent"));Assert.AreEqual("GuardLashingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);
        }
        [Test] public void RollbackCannotWriteIntoAMeleePartTransferredToAnotherOwner()
        {
            var weapon=Weapon();Carry("PlainCordBindingComponent");string command=Choice(weapon,Prefix);var melee=weapon.GetPart<MeleeWeaponPart>();var foreign=Factory.CreateEntity("Dagger");
            Actor.AddPart(new After{Callback=()=>{weapon.RemovePart(melee);foreign.RemovePart(foreign.GetPart<MeleeWeaponPart>());foreign.AddPart(melee);melee.PenBonus=71;}});
            Assert.False(Act(weapon,command));Assert.AreEqual(71,melee.PenBonus);Assert.AreSame(foreign,melee.ParentEntity);Assert.AreEqual(1,Count("PlainCordBindingComponent"));
        }
        [Test] public void RefundCannotConvertASpentUnitIntoAnAlteredBinding()
        {
            var weapon=Weapon();var replacement=Carry("PlainCordBindingComponent");replacement.GetPart<StackerPart>().StackCount=2;
            string command=Choice(weapon,Prefix);
            Actor.AddPart(new After{Callback=()=>replacement.GetPart<WeaponComponentPart>().HitBonus=90});
            Assert.False(Act(weapon,command));Assert.AreEqual(1,replacement.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(90,replacement.GetPart<WeaponComponentPart>().HitBonus);Assert.AreEqual("GuardLashingComponent",weapon.GetPart<WeaponAssemblyPart>().BindingBlueprint);
        }
    }
}
