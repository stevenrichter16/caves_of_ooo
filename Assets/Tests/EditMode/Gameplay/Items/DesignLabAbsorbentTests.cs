using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabAbsorbentTests : BodyCoatingCleanupFixture
    {
        [TestCase(false, "oil")] [TestCase(true, "honey")] [TestCase(false, "bog-mire")]
        public void BandageSacrificesOneDressingForTwelveUnits(bool friend, string liquid)
        {
            var target = friend ? Friend() : Actor; var coat = Coat(target, liquid, 28);
            var bandage = Carry("KnotflaxBandage");
            Assert.True(Offered(bandage), "ordinary dressing should offer the new competing use");
            string command = Pick(bandage, target);
            Assert.True(Act(bandage, command));
            Assert.AreEqual(16, coat.Amount); Assert.False(Pack.Objects.Contains(bandage));
        }
        [Test] public void DedicatedPithRetainsStrongerBodyAndGroundUses()
        {
            var pith = Carry("PrismreedPith"); var coat = Coat(Actor, "pitch", 28);
            Zone.TileState.WriteCoating(11, 10, "oil", 5);
            Assert.True(Actions(pith).Any(a => a.Command.StartsWith("MaterialField|Wick|")));
            Assert.True(Act(pith, Pick(pith, Actor))); Assert.AreEqual(8, coat.Amount);
        }
        [Test] public void BandagePreviewStatesPaidCostRemainingCoatAndMedicalSacrifice()
        {
            var bandage = Carry("KnotflaxBandage"); Coat(Actor, "pitch", 28);
            var row = Actions(bandage).Single(a => a.Command.StartsWith("WickBody|"));
            Assert.That(row.Display, Does.Contain("1 knotflax bandage"));
            Assert.That(row.Display, Does.Contain("16 remain"));
            Assert.That(ItemTacticalUseDescription.Describe(bandage), Does.Contain("bleeding"));
        }
        [Test] public void ClothTagAloneDoesNotAuthorizeCleanup()
        {
            Coat(Actor); var item = Carry("ClaspbeanPulp"); item.SetTag("Cloth");
            Assert.False(Offered(item));
        }
        [TestCase("honey",22,0,11,2)] [TestCase("honey",22,8,3,2)]
        [TestCase("honey",22,12,0,1)] [TestCase("honey",22,20,0,1)]
        [TestCase("pitch",28,0,21,4)] [TestCase("pitch",28,8,13,3)]
        [TestCase("pitch",28,12,9,3)] [TestCase("pitch",28,20,1,2)]
        public void CapacityComparisonUsesProductionActionAndRealEndTurn(string liquid,int amount,int capacity,int afterFirst,int expectedTurns)
        {
            var bandage = Carry("KnotflaxBandage"); bandage.GetPart<BodyAbsorbentPart>().Capacity = capacity;
            Coat(Actor, liquid, amount);
            if (capacity > 0) Assert.True(Act(bandage, Pick(bandage, Actor)));
            Clock.EndTurn(Actor, Zone); int after = Actor.GetEffect<LiquidCoveredEffect>()?.Amount ?? 0;
            Assert.AreEqual(afterFirst, after);
            int turns = 1; while (Actor.HasEffect<LiquidCoveredEffect>() && turns < 8) { Clock.EndTurn(Actor, Zone); turns++; }
            Assert.AreEqual(expectedTurns, turns); Assert.AreEqual(capacity == 0, Pack.Objects.Contains(bandage));
            TestContext.WriteLine($"DL008 liquid={liquid}; initial={amount}; capacity={capacity}; afterFirst={after}; endsUntilClear={turns}; dressingsSpent={(capacity==0?0:1)}");
        }
        [TestCase(false)] [TestCase(true)]
        public void MedicalAndCleanupActionsAreMutuallyExclusiveUses(bool clean)
        {
            var bandage = Carry("KnotflaxBandage"); var coat = Coat(Actor,"oil",12);
            var bleed = new BleedingEffect(99,"1"); Assert.True(Actor.ApplyEffect(bleed));
            Assert.True(Act(bandage,clean ? Pick(bandage,Actor) : "ApplyTonic"));
            Assert.AreEqual(!clean,Actor.HasEffect<LiquidCoveredEffect>());
            Assert.AreEqual(clean,Actor.HasEffect<BleedingEffect>()); Assert.False(Pack.Objects.Contains(bandage));
        }
        [Test] public void CleanupLeavesOtherConditionsAndPartialPenalties()
        {
            var bandage=Carry("KnotflaxBandage"); var wet=new WetEffect(1); var poison=new PoisonedEffect(); var fire=new BurningEffect();
            Assert.True(Actor.ApplyEffect(wet)); Assert.True(Actor.ApplyEffect(poison)); Assert.True(Actor.ApplyEffect(fire));
            var coat=Coat(Actor,"pitch",28); int dv=Actor.GetStatValue("DV");
            Assert.True(Act(bandage,Pick(bandage,Actor))); Assert.AreEqual(16,coat.Amount); Assert.AreEqual(dv,Actor.GetStatValue("DV"));
            Assert.AreSame(wet,Actor.GetEffect<WetEffect>()); Assert.AreSame(poison,Actor.GetEffect<PoisonedEffect>()); Assert.AreSame(fire,Actor.GetEffect<BurningEffect>());
        }
        [TestCase("capacity")] [TestCase("replacement")] [TestCase("removed")] [TestCase("duplicate")]
        public void StaleAbsorbentSelectionRefusesBeforePayment(string change)
        {
            var bandage=Carry("KnotflaxBandage"); var coat=Coat(Actor); string command=Pick(bandage,Actor);
            var part=bandage.GetPart<BodyAbsorbentPart>();
            if(change=="capacity")part.Capacity++;
            if(change=="replacement") { bandage.RemovePart(part); bandage.AddPart(new BodyAbsorbentPart{Capacity=12}); }
            if(change=="removed")bandage.RemovePart(part);
            if(change=="duplicate")bandage.AddPart(new BodyAbsorbentPart{Capacity=12});
            Diag.ResetAll(); Assert.False(Act(bandage,command)); Assert.Contains(bandage,Pack.Objects); Assert.AreEqual(35,coat.Amount);
            Assert.IsNotEmpty(DiagQuery.Apply(new DiagQuery.Filter{Category="event",Kind="BodyCoatingCleanupRejected"}).Records);
        }
        [TestCase("capacity")] [TestCase("replacement")] [TestCase("container")]
        public void LateAbsorbentMutationRollsBackPayment(string change)
        {
            var bandage=Carry("KnotflaxBandage"); var coat=Coat(Actor); string command=Pick(bandage,Actor);
            Actor.AddPart(new Hook("AfterInventoryAction",e=>{
                if(change=="capacity")bandage.GetPart<BodyAbsorbentPart>().Capacity=20;
                if(change=="replacement") { bandage.RemovePart(bandage.GetPart<BodyAbsorbentPart>()); bandage.AddPart(new BodyAbsorbentPart{Capacity=12}); }
                if(change=="container")bandage.AddPart(new ContainerPart());
                return true;
            }));
            Assert.False(Act(bandage,command)); Assert.Contains(bandage,Pack.Objects); Assert.AreEqual(35,coat.Amount);
        }
        [Test] public void DifferentItemCannotReuseACommandEvenWithCopiedId()
        {
            var bandage=Carry("KnotflaxBandage"); var coat=Coat(Actor); string command=Pick(bandage,Actor);
            Assert.True(Pack.RemoveObject(bandage)); var replacement=Carry("KnotflaxBandage"); replacement.ID=bandage.ID;
            Assert.False(Act(replacement,command)); Assert.Contains(replacement,Pack.Objects); Assert.AreEqual(35,coat.Amount);
        }
        [TestCase("KnotflaxBandage",12)] [TestCase("PrismreedPith",20)]
        public void OldSavedItemsWithoutNewPartRemainUsableWithoutPreviewMutation(string bp,int capacity)
        {
            var item=Carry(bp); item.RemovePart(item.GetPart<BodyAbsorbentPart>());
            var loaded=RoundTrip(Actor); Zone.RemoveEntity(Actor); Actor=loaded; Zone.AddEntity(Actor,10,10);
            item=Pack.Objects.Single(e=>e.BlueprintName==bp); Coat(Actor,"oil",30);
            int count=item.Parts.Count; string command=Pick(item,Actor);
            Assert.AreEqual(count,item.Parts.Count); Assert.False(item.HasPart<BodyAbsorbentPart>());
            Assert.True(Act(item,command)); Assert.AreEqual(30-capacity,Actor.GetEffect<LiquidCoveredEffect>().Amount);
        }
        [Test] public void SavedExplicitOptOutIsNotOverriddenByLegacyAdapter()
        {
            var item=Carry("KnotflaxBandage"); item.GetPart<BodyAbsorbentPart>().Capacity=0;
            var loaded=RoundTrip(Actor); Zone.RemoveEntity(Actor); Actor=loaded; Zone.AddEntity(Actor,10,10);
            item=Pack.Objects.Single(e=>e.BlueprintName=="KnotflaxBandage"); Coat(Actor);
            Assert.AreEqual(0,item.GetPart<BodyAbsorbentPart>().Capacity); Assert.False(Offered(item));
        }
        [Test] public void ExplicitCapabilityTransfersToAnotherItemWithoutMaterialTagPermission()
        {
            var item=Carry("ClaspbeanPulp"); item.AddPart(new BodyAbsorbentPart{Capacity=5});
            var ally=Friend(); Coat(ally,"bog-mire",5); Assert.True(Act(item,Pick(item,ally)));
            Assert.False(ally.HasEffect<LiquidCoveredEffect>()); Assert.False(Pack.Objects.Contains(item));
        }
        [Test] public void StoredContentsCannotBeDiscardedThroughAbsorbentUse()
        {
            var item=Carry("KnotflaxBandage"); item.AddPart(new ContainerPart()); Coat(Actor);
            Assert.False(Offered(item));
        }
        [Test] public void SavedPaymentAndCapacityPersistAfterUse()
        {
            var item=Carry("KnotflaxBandage"); var stack=item.GetPart<StackerPart>(); Assert.NotNull(stack); stack.StackCount=2;
            Coat(Actor,"pitch",28); Assert.True(Act(item,Pick(item,Actor))); var saved=RoundTrip(Actor);
            var remaining=saved.GetPart<InventoryPart>().Objects.Single(e=>e.ID==item.ID);
            Assert.AreEqual(1,remaining.GetPart<StackerPart>().StackCount); Assert.AreEqual(12,remaining.GetPart<BodyAbsorbentPart>().Capacity);
            Assert.AreEqual(16,saved.GetEffect<LiquidCoveredEffect>().Amount);
        }
        [Test] public void OrdinaryCordRecipeProducesUsableDressingWithoutAStation()
        {
            var cord=Carry("KnotflaxCord"); Assert.True(Act(cord,"PrepareRecipe|bandage"));
            var bandage=Pack.Objects.Single(e=>e.BlueprintName=="KnotflaxBandage"); Coat(Actor,"honey",12);
            Assert.True(Act(bandage,Pick(bandage,Actor))); Assert.False(Actor.HasEffect<LiquidCoveredEffect>());
            Assert.False(Pack.Objects.Contains(cord)); Assert.False(Pack.Objects.Contains(bandage));
        }
        [TestCase(false)] [TestCase(true)]
        public void ChangedAbsorbencyCannotMergeInEitherDirection(bool reverse)
        {
            var a=Factory.CreateEntity("KnotflaxBandage"); var b=Factory.CreateEntity("KnotflaxBandage");
            b.GetPart<BodyAbsorbentPart>().Capacity=20; if(reverse) { var swap=a;a=b;b=swap; }
            Assert.False(a.GetPart<StackerPart>().CanStackWith(b));
            Assert.AreEqual(0,a.GetPart<StackerPart>().MergeFrom(b));
            Assert.AreEqual(1,a.GetPart<StackerPart>().StackCount); Assert.AreEqual(1,b.GetPart<StackerPart>().StackCount);
        }
        [Test] public void SameDefaultAndLegacyCapacityCanMergeAndSplitRetainsInstanceCapacity()
        {
            var a=Factory.CreateEntity("KnotflaxBandage"); var b=Factory.CreateEntity("KnotflaxBandage");
            b.RemovePart(b.GetPart<BodyAbsorbentPart>());
            Assert.True(a.GetPart<StackerPart>().CanStackWith(b)); Assert.AreEqual(1,a.GetPart<StackerPart>().MergeFrom(b));
            a.GetPart<BodyAbsorbentPart>().Capacity=9; var split=a.GetPart<StackerPart>().SplitStack(1);
            Assert.NotNull(split); Assert.AreEqual(9,split.GetPart<BodyAbsorbentPart>().Capacity);
        }
        [TestCase(false)] [TestCase(true)]
        public void ChangedClatteringCannotMergeIfAStackableVersionIsAuthored(bool reverse)
        {
            var a=Factory.CreateEntity("Dagger"); var b=Factory.CreateEntity("Dagger");
            a.AddPart(new StackerPart()); b.AddPart(new StackerPart()); b.GetPart<ClatteringPart>().Enabled=false;
            if(reverse) { var swap=a;a=b;b=swap; }
            Assert.False(a.GetPart<StackerPart>().CanStackWith(b)); Assert.AreEqual(0,a.GetPart<StackerPart>().MergeFrom(b));
        }
        [TestCase("KnotflaxBandage")] [TestCase("PrismreedPith")]
        public void ReadersFollowCurrentCapacityAndExplicitOptOut(string blueprint)
        {
            var item=Carry(blueprint); item.GetPart<BodyAbsorbentPart>().Capacity=9;
            Assert.That(ItemTacticalUseDescription.Describe(item),Does.Contain("up to 9"));
            Assert.True(MaterialUseDescription.TryDescribe(Actor,item,Factory,out string help)); Assert.That(help,Does.Contain("up to 9"));
            item.GetPart<BodyAbsorbentPart>().Capacity=0; Coat(Actor);
            Assert.False(Offered(item)); Assert.That(ItemTacticalUseDescription.Describe(item),Does.Not.Contain("up to"));
            if(MaterialUseDescription.TryDescribe(Actor,item,Factory,out help))Assert.That(help,Does.Not.Contain("Body cleanup"));
        }
        [TestCase("vessel")] [TestCase("waterskin")] [TestCase("fuel")] [TestCase("effects")] [TestCase("unknown")]
        public void StatefulOrUnknownPayloadsCannotBeDestroyedByAbsorbentCapability(string kind)
        {
            var item=Carry("KnotflaxBandage"); Coat(Actor);
            if(kind=="vessel")item.AddPart(new LiquidVesselPart{Volume=2,LiquidId="water"});
            if(kind=="waterskin")item.AddPart(new WaterskinPart{Charges=2});
            if(kind=="fuel")item.AddPart(new FuelPart());
            if(kind=="effects")Assert.True(item.ApplyEffect(new WetEffect(1)));
            if(kind=="unknown")item.AddPart(new Hook("irrelevant",e=>true));
            Assert.False(Offered(item)); Assert.Contains(item,Pack.Objects);
        }
        [Test] public void OrphanedCapabilityCannotMergeIntoUsableState()
        {
            var a=Factory.CreateEntity("KnotflaxBandage"); var b=Factory.CreateEntity("KnotflaxBandage");
            b.GetPart<BodyAbsorbentPart>().ParentEntity=a;
            Assert.False(a.GetPart<StackerPart>().CanStackWith(b)); Assert.AreEqual(0,a.GetPart<StackerPart>().MergeFrom(b));
        }
        Entity RoundTrip(Entity entity)
        {
            using var stream=new MemoryStream(); var writer=new SaveWriter(stream); writer.WriteEntityReference(entity); writer.WriteQueuedEntityBodies(); stream.Position=0;
            var reader=new SaveReader(stream,Factory); var result=reader.ReadEntityReference(); reader.ReadEntityBodies(); return result;
        }
    }
}
