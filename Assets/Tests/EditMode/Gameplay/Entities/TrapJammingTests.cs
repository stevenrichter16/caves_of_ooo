using System;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public abstract class TrapJammingFixture
    {
        protected Entity Actor, Target;
        protected Zone Zone;
        protected Part Jam;
        protected const string Command = "JamTrap";
        protected InventoryPart Inventory => Actor.GetPart<InventoryPart>();
        protected static Type JamType => typeof(Entity).Assembly.GetType("CavesOfOoo.Core.TrapJammingPart");
        [SetUp] public void Setup()
        {
            Diag.ResetAll(); MessageLog.Clear(); Zone = new Zone("trap-jamming-tests");
            Actor = Make("Player", false); Actor.SetTag("Player"); Actor.SetTag("Creature");
            Actor.Statistics["Hitpoints"] = new Stat { BaseValue=100, Max=100, Owner=Actor };
            Actor.AddPart(new InventoryPart()); Actor.AddPart(new StatusEffectsPart());
            Assert.True(Zone.AddEntity(Actor, 4, 4)); SetTarget("SpikeTrap");
        }
        [TearDown] public void Cleanup() { Diag.ResetAll(); MessageLog.Clear(); }
        protected static Entity Make(string blueprint, bool portable)
        {
            var e = new Entity { ID=Guid.NewGuid().ToString("N"), BlueprintName=blueprint };
            e.AddPart(new PhysicsPart { Takeable=portable }); e.AddPart(new RenderPart { DisplayName=blueprint }); return e;
        }
        protected void SetTarget(string blueprint, bool optIn=true)
        {
            if (Target != null) Zone.RemoveEntity(Target);
            Target = Make(blueprint, false);
            Target.AddPart(blueprint == "SpikeTrap" ? (Part)new SpikeTrapTriggerPart()
                : blueprint == "FireTrap" ? new FireTrapTriggerPart()
                : blueprint == "BearTrap" ? new BearTrapTriggerPart()
                : blueprint == "PressurePlate" ? new PressurePlateTriggerPart()
                : blueprint == "TripWire" ? new TripWireTriggerPart() : new RuneFlameTriggerPart());
            if (optIn) { Assert.NotNull(JamType, "The native trap-jamming Part must exist."); Jam=(Part)Activator.CreateInstance(JamType);Target.AddPart(Jam); }
            else Jam=null;
            Assert.True(Zone.AddEntity(Target,5,4)); var cell=Zone.GetEntityCell(Target); cell.IsVisible=true;cell.Explored=true;
            var standing=Zone.GetEntityCell(Actor);standing.IsVisible=true;standing.Explored=true;
        }
        protected Entity Supply(int count=2,string blueprint="SalvagedTimber")
        {var e=Make(blueprint,true);e.AddPart(new StackerPart { StackCount=count });Inventory.Objects.Add(e);e.GetPart<PhysicsPart>().InInventory=Actor;return e;}
        protected bool Act()=>InventorySystem.ExecuteCommand(new PerformInventoryActionCommand(Target,Command),Actor,Zone).Success;
        protected bool Jammed=>Jam!=null && (bool)JamType.GetField("Jammed").GetValue(Jam);
        protected int Records(string kind)=>DiagQuery.Apply(new DiagQuery.Filter { Category="furniture",Kind=kind,Limit=100 }).Records.Count;
        protected bool Offer()=>WorldInteractionSystem.GatherActions(Target,Actor).Any(a=>a.Command==Command);
        protected bool Facade(Part part)=>(bool)JamType.GetMethod("TryJam").Invoke(part,new object[]{Actor,Zone});
    }
    public sealed class TrapJammingTests : TrapJammingFixture
    {
        [TestCase("SpikeTrap")][TestCase("FireTrap")][TestCase("BearTrap")][TestCase("PressurePlate")]
        public void OneRealTimberMakesCurrentTrapSafeWithoutRemovingIt(string blueprint)
        {
            SetTarget(blueprint);var timber=Supply();var original=Target;
            Assert.True(Offer());Assert.True(Act());Assert.True(Jammed);Assert.AreEqual(1,timber.GetPart<StackerPart>().StackCount);
            Assert.False(Offer());Assert.False(Act());Assert.AreEqual(1,timber.GetPart<StackerPart>().StackCount);
            Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.AreEqual(100,Actor.GetStatValue("Hitpoints"));
            Assert.False(Actor.HasEffect<BurningEffect>());Assert.False(Actor.HasEffect<StunnedEffect>());Assert.False(Actor.HasEffect<BleedingEffect>());
            Assert.AreSame(original,Target);Assert.AreSame(Zone.GetEntityCell(Actor),Zone.GetEntityCell(Target));
            Assert.AreEqual(1,Records("TrapJammed"));
        }
        [TestCase("SpikeTrap")][TestCase("FireTrap")][TestCase("BearTrap")][TestCase("PressurePlate")]
        public void SameUnjammedTrapRetainsItsOriginalDamageAndConsumption(string blueprint)
        {
            SetTarget(blueprint);Supply();Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));
            Assert.Less(Actor.GetStatValue("Hitpoints"),100);Assert.AreEqual(blueprint=="PressurePlate",Zone.GetEntityCell(Target)!=null);
            Assert.False(Jammed);Assert.AreEqual(0,Records("TrapJammed"));
        }
        [TestCase(1)][TestCase(3)] public void SingletonOrStackPaysExactlyOneWithCorrectBacklinks(int count)
        {
            var timber=Supply(count);Assert.True(Act());Assert.AreEqual(count>1,Inventory.Objects.Contains(timber));
            Assert.AreEqual(count>1?Actor:null,timber.GetPart<PhysicsPart>().InInventory);
            if(count>1)Assert.AreEqual(count-1,timber.GetPart<StackerPart>().StackCount);
        }
        [Test] public void RequirementIsDiscoverableWithoutMaterialButAttemptIsFree()
        {Assert.True(Offer());Assert.False(Act());Assert.False(Jammed);Assert.AreEqual(0,Records("TrapJammed"));Assert.Greater(Records("TrapJamRejected"),0);}
        [TestCase(false)]
        [TestCase(true)]
        public void SeeWhatThePlateDoesUnderAThrownToolThenStepOnIt(bool wedge)
        {
            SetTarget("PressurePlate");
            if (wedge) { Supply(1); Assert.True(Act()); }
            Actor.Statistics["Strength"] = new Stat { BaseValue = 16, Max = 30, Owner = Actor };
            var tool = Make("hatchet", true);
            tool.GetPart<PhysicsPart>().Weight = 6;
            tool.AddPart(new HandlingPart { GripType = GripType.OneHand, Throwable = true, Carryable = true });
            Assert.True(Inventory.AddObject(tool));
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(tool, 5, 4), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage);
            Assert.AreSame(Zone.GetEntityCell(Target), Zone.GetEntityCell(tool));
            Assert.AreEqual(wedge, Jammed);
            Assert.AreEqual(100, Actor.GetStatValue("Hitpoints"));
            string message = wedge ? "The wedge holds the plate still."
                : "The plate stays raised under the hatchet. The linkage is still free.";
            Assert.AreEqual(1, MessageLog.GetRecent(12).Count(text => text == message));

            for (int n = 1; n <= 2; n++)
            {
                Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
                Assert.AreEqual(wedge ? 100 : 100 - 8 * n, Actor.GetStatValue("Hitpoints"));
                Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
            }
        }

        [Test]
        public void NoPlateReportForANearMissConcealedMechanismOrUnseenThrow()
        {
            SetTarget("PressurePlate");
            var at = Zone.GetEntityCell(Target);
            var tool = Make("hatchet", true);
            var other = Make("villager", false);
            Assert.True(Zone.AddEntity(other, 6, 6));
            Assert.True(Zone.AddEntity(tool, 5, 5));
            Zone.GetEntityCell(tool).IsVisible = Zone.GetEntityCell(tool).Explored = true;
            ItemLandedEvent.Broadcast(Zone, Actor, tool, Zone.GetEntityCell(tool));
            ItemLandedEvent.Broadcast(Zone, Actor, tool, at);
            Assert.True(Zone.MoveEntity(tool, 5, 4));
            at.IsVisible = false;
            ItemLandedEvent.Broadcast(Zone, Actor, tool, at);
            at.IsVisible = true;
            Target.GetPart<RenderPart>().Visible = false;
            ItemLandedEvent.Broadcast(Zone, Actor, tool, at);
            Target.GetPart<RenderPart>().Visible = true;
            ItemLandedEvent.Broadcast(Zone, other, tool, at);
            tool.GetPart<RenderPart>().Visible = false;
            ItemLandedEvent.Broadcast(Zone, Actor, tool, at);
            Assert.False(MessageLog.GetRecent(12).Any(text => text.Contains("plate")));
            tool.GetPart<RenderPart>().Visible = true;
            ItemLandedEvent.Broadcast(Zone, Actor, tool, at);
            Assert.AreEqual(1, MessageLog.GetRecent(12).Count(text => text.Contains("stays raised")));
        }

        [Test] public void MissingMaterialCanBeFoundAndRetriedOnTheSameTrap()
        {Assert.False(Act());Supply(1);Assert.True(Act());Assert.True(Jammed);Assert.IsEmpty(Inventory.Objects);}
        [Test] public void JammedPlateStaysSafeAfterLeavingAndReentering()
        {SetTarget("PressurePlate");Supply();Assert.True(Act());for(int i=0;i<3;i++){Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.True(MovementSystem.TryMove(Actor,Zone,-1,0));}Assert.AreEqual(100,Actor.GetStatValue("Hitpoints"));Assert.NotNull(Zone.GetEntityCell(Target));}
        [TestCase("TripWire")][TestCase("RuneOfFlame")]
        public void UnsupportedTriggersDoNotBecomeMechanicalByAddingThePart(string blueprint)
        {SetTarget(blueprint);var timber=Supply();Assert.False(Offer());Assert.False(Act());Assert.False(Jammed);Assert.AreEqual(2,timber.GetPart<StackerPart>().StackCount);Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.Less(Actor.GetStatValue("Hitpoints"),100);}
        [TestCase("SpikeTrap")][TestCase("FireTrap")][TestCase("BearTrap")][TestCase("PressurePlate")]
        public void AuthoredBlueprintsOptIn(string blueprint)
        {var factory=new EntityFactory();factory.LoadBlueprints(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Blueprints/Objects.json")));var entity=factory.CreateEntity(blueprint);Assert.True(entity.Parts.Any(p=>p.GetType()==JamType));}
        [TestCase(false)][TestCase(true)] public void NativeSaveRestoresExactOwnerAndSavedJam(bool jammed)
        {
            if(jammed){Supply();Assert.True(Act());}
            using(var stream=new MemoryStream())
            {
                var writer=new SaveWriter(stream);writer.WriteEntityReference(Target);writer.WriteQueuedEntityBodies();stream.Position=0;
                var reader=new SaveReader(stream,null);var restored=reader.ReadEntityReference();reader.ReadEntityBodies();
                Assert.AreNotSame(Target,restored);var restoredPart=restored.Parts.Single(p=>p.GetType()==JamType);
                Assert.AreSame(restored,restoredPart.ParentEntity);Assert.AreEqual(jammed,JamType.GetField("Jammed").GetValue(restoredPart));
                Zone.RemoveEntity(Target);Target=restored;Jam=restoredPart;Assert.True(Zone.AddEntity(Target,5,4));
                Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.AreEqual(jammed,Actor.GetStatValue("Hitpoints")==100);
            }
        }
        [Test] public void LegacyTrapWithoutOptInKeepsPriorBehaviorThroughSave()
        {
            SetTarget("SpikeTrap",false);
            using(var stream=new MemoryStream())
            {
                var writer=new SaveWriter(stream);writer.WriteEntityReference(Target);writer.WriteQueuedEntityBodies();stream.Position=0;
                var reader=new SaveReader(stream,null);var restored=reader.ReadEntityReference();reader.ReadEntityBodies();
                Assert.False(restored.Parts.Any(p=>p.GetType()==JamType));
                Zone.RemoveEntity(Target);Target=restored;Assert.True(Zone.AddEntity(Target,5,4));
            }
            Assert.False(Offer());Supply();Assert.False(Act());Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.AreEqual(88,Actor.GetStatValue("Hitpoints"));
        }
    }

    public sealed class TrapJammingFieldHaftTests : FiftyWorldFixture
    {
        const string Haft = "FieldHaftComponent";
        const string Timber = "SalvagedTimber";

        Entity VisibleTrap(string blueprint = "SpikeTrap")
        {
            var trap = Place(blueprint);
            var cell = Zone.GetEntityCell(trap);
            cell.IsVisible = true;
            cell.Explored = true;
            return trap;
        }

        Entity ShapeHaft()
        {
            Assert.True(Act(Carry(Timber), "PrepareRecipe|shape_haft"));
            return Pack.Objects.Single(item => item.BlueprintName == Haft);
        }

        InventoryAction JamRow() => CellMenu(11, 10).Single(row => row.Command == TrapJammingPart.JamCommand);

        [TestCase(1)]
        [TestCase(3)]
        public void OrdinaryTrapMenuSpendsOneExactPreparedHaftAndTheTrapStaysSafe(int quantity)
        {
            var trap = VisibleTrap();
            var haft = ShapeHaft();
            haft.GetPart<StackerPart>().StackCount = quantity;
            var row = JamRow();

            Assert.True(ChooseRow(row, 11, 10), "The ordinary C menu accepts the carried rough field haft.");
            Assert.True(TrapJammingPart.IsJammed(trap));
            Assert.AreEqual(quantity > 1, Pack.Objects.Contains(haft));
            Assert.AreSame(quantity > 1 ? Actor : null, haft.GetPart<PhysicsPart>().InInventory);
            if (quantity > 1) Assert.AreEqual(quantity - 1, haft.GetPart<StackerPart>().StackCount);
            Assert.False(ChooseRow(row, 11, 10));
            int hp = Actor.GetStatValue("Hitpoints");
            Assert.True(MovementSystem.TryMove(Actor, Zone, 1, 0));
            Assert.AreEqual(hp, Actor.GetStatValue("Hitpoints"));
            Assert.AreSame(Zone.GetEntityCell(Actor), Zone.GetEntityCell(trap));
        }

        [Test]
        public void JamHintShowsWhichWedgeIsAtRiskBeforeTakingTheAction()
        {
            var trap = VisibleTrap();
            Assert.That(JamRow().Hint, Does.Contain("No usable wedge").And.Contain("hatchet"));
            var haft = ShapeHaft();
            Assert.That(JamRow().Hint, Does.Contain("Would spend 1 rough field haft"));
            var timber = Carry(Timber);
            Assert.That(JamRow().Hint, Does.Contain("Would spend 1 salvaged timber"));
            CollectionAssert.AreEquivalent(new[] { haft, timber }, Pack.Objects);
            Assert.False(TrapJammingPart.IsJammed(trap));
        }

        [Test]
        public void OrdinaryTimberStillTakesPriorityOverAnEarlierRoughHaft()
        {
            var trap = VisibleTrap();
            var haft = ShapeHaft();
            var timber = Carry(Timber);

            Assert.True(ChooseRow(JamRow(), 11, 10));
            Assert.True(TrapJammingPart.IsJammed(trap));
            CollectionAssert.AreEqual(new[] { haft }, Pack.Objects);
            Assert.AreSame(Actor, haft.GetPart<PhysicsPart>().InInventory);
            Assert.IsNull(timber.GetPart<PhysicsPart>().InInventory);
        }

        [TestCase("altered")]
        [TestCase("assembled")]
        [TestCase("equipped")]
        public void AlteredOrAttachedHaftsDoNotPayForAJam(string condition)
        {
            var trap = VisibleTrap();
            var haft = ShapeHaft();
            switch (condition)
            {
                case "altered": haft.GetPart<WeaponComponentPart>().MaxStrengthBonus++; break;
                case "assembled":
                    Assert.True(WeaponForgingService.TryForge(Actor, Factory, Carry("PeatMalletHeadComponent"),
                        haft, Carry("LeatherBindingComponent"), out var assembled, out var reason), reason);
                    Assert.That(assembled.GetPart<WeaponAssemblyPart>().HaftBlueprint, Is.EqualTo(Haft));
                    break;
                case "equipped": haft.GetPart<PhysicsPart>().Equipped = Actor; break;
            }
            var before = Pack.Objects.ToArray();

            Assert.That(JamRow().Hint, Does.Contain("No usable wedge"));
            Assert.False(ChooseRow(JamRow(), 11, 10));
            Assert.False(TrapJammingPart.IsJammed(trap));
            CollectionAssert.AreEqual(before, Pack.Objects);
        }

        [Test]
        public void LateInterruptionRestoresThePaidHaftAndPreservesIndependentInjury()
        {
            var trap = VisibleTrap();
            var haft = ShapeHaft();
            var hp = Actor.GetStat("Hitpoints");
            int before = hp.BaseValue;
            bool interrupted = false;
            Actor.AddPart(new TrapJammingAdversarialTests.AfterAction { Callback = () =>
            {
                interrupted = true;
                hp.BaseValue--;
                throw new InvalidOperationException("interrupted haft jam");
            }});

            Assert.False(ChooseRow(JamRow(), 11, 10));
            Assert.True(interrupted, "The successful haft payment must reach the late callback.");
            Assert.False(TrapJammingPart.IsJammed(trap));
            CollectionAssert.AreEqual(new[] { haft }, Pack.Objects);
            Assert.AreSame(Actor, haft.GetPart<PhysicsPart>().InInventory);
            Assert.AreEqual(before - 1, hp.BaseValue);
        }

        [Test]
        public void VisibleTrapExplainsBothMaterialsButHiddenOrUnsupportedTrapsHaveNoJamRow()
        {
            var trap = VisibleTrap();
            var row = JamRow();
            string menu = row.Display + " " + row.Hint;
            string help = trap.GetPart<TrapJammingPart>().DescribeJamming();
            Assert.False(ChooseRow(row, 11, 10));
            StringAssert.Contains("salvaged timber", menu);
            StringAssert.Contains("field haft", menu);
            StringAssert.Contains("salvaged timber", help);
            StringAssert.Contains("field haft", help);

            ShapeHaft();
            Zone.GetEntityCell(trap).IsVisible = false;
            Assert.False(CellMenu(11, 10).Any(action => action.Command == TrapJammingPart.JamCommand));
            Assert.True(Zone.RemoveEntity(trap));
            var rune = VisibleTrap("RuneOfFlame");
            rune.AddPart(new TrapJammingPart());
            Assert.False(CellMenu(11, 10).Any(action => action.Command == TrapJammingPart.JamCommand));
            Assert.IsEmpty(rune.GetPart<TrapJammingPart>().DescribeJamming());
        }
    }
}
