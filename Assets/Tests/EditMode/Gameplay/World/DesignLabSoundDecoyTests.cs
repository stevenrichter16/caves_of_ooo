using System;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class DesignLabSoundDecoyTests : FiftyWorldFixture
    {
        [SetUp] public void SetupSound()
        {
            for (int y = 0; y < Zone.Height; y++) for (int x = 0; x < Zone.Width; x++)
            { Zone.GetCell(x,y).IsVisible = true; Zone.GetCell(x,y).Explored = true; }
            Actor.IntProperties.Remove(Noise.Property);
        }
        Entity Hunter(string blueprint = "PaleStalker", int x = 15, int y = 13)
        {
            var hunter = Place(blueprint, x, y);
            var brain = hunter.GetPart<BrainPart>(); brain.CurrentZone = Zone; brain.Rng = new Random(91);
            brain.Wanders = false; brain.WandersRandomly = false;
            brain.SetPersonallyHostile(Actor, alertAllies:false); brain.Target = null;
            return hunter;
        }
        void Tick(Entity hunter)
        {
            var e = GameEvent.New("TakeTurn"); hunter.FireEvent(e); e.Release();
        }
        [Test] public void ACommittedDaggerThrowMakesAnIdleHunterApproachItsLanding()
        {
            var hunter = Hunter(); var dagger = Carry("Dagger");
            var before = Zone.GetEntityPosition(hunter);
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(dagger, 14, 10, new Random(51)), Actor, Zone);
            Assert.True(result.Success, result.ErrorMessage); Assert.True(result.ActionCommitted);
            Assert.AreEqual((14,10), Zone.GetEntityPosition(dagger));
            Tick(hunter);
            Assert.AreNotEqual(before, Zone.GetEntityPosition(hunter), "The idle sound hunter should investigate the clatter.");
            Assert.Less(SpatialQuery.Distance(Zone,hunter,dagger), 3);
            Assert.IsNull(hunter.GetPart<BrainPart>().Target, "A sound location is not a creature target.");
        }

        void Throw(Entity item, int x=14, int y=10)
        {
            var result = InventorySystem.ExecuteCommand(new ThrowItemCommand(item,x,y,new Random(51)),Actor,Zone);
            Assert.True(result.Success,result.ErrorMessage); Assert.True(result.ActionCommitted);
        }
        void Heard(Entity hunter, Entity item)
            => ItemLandedEvent.Broadcast(Zone,Actor,item,Zone.GetEntityCell(item));

        [TestCase("Bone", "PaleStalker")]
        [TestCase("Dagger", "PaleMatriarch")]
        public void DifferentItemAndHunterReuseTheRule(string itemName,string hunterName)
        {
            var hunter=Hunter(hunterName);var item=Carry(itemName);Throw(item);
            Assert.AreEqual(HuntsBySoundPart.InvestigationActions,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Tick(hunter);Assert.AreNotEqual((15,13),Zone.GetEntityPosition(hunter));
        }
        [Test] public void LegacySavedItemsGainAuthoredUseWithoutMutationButAnExplicitQuietOverrideWins()
        {
            var hunter=Hunter();var item=Carry("Dagger");item.RemovePart(item.GetPart<ClatteringPart>());
            string hint=ItemTacticalUseDescription.Describe(item);StringAssert.Contains("clatter",hint);
            Assert.False(item.HasPart<ClatteringPart>(),"reading never upgrades or rewrites a saved item");
            Throw(item);Assert.Greater(hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining,0);
            var quiet=Carry("Bone");quiet.GetPart<ClatteringPart>().Enabled=false;
            Assert.False(ClatteringPart.Applies(quiet));Assert.IsNull(ItemTacticalUseDescription.Describe(quiet));
        }
        [TestCase("KnotflaxBandage")]
        public void SoftThrownItemsDoNotDistract(string blueprint)
        {
            var hunter=Hunter();Throw(Carry(blueprint));Tick(hunter);
            Assert.AreEqual((15,13),Zone.GetEntityPosition(hunter));
            Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }
        [Test] public void QuietOverrideAndCarriedItemsProduceNoClatter()
        {
            var hunter=Hunter();var item=Carry("Dagger");item.GetPart<ClatteringPart>().Enabled=false;Throw(item);
            Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            var held=Carry("Bone");
            ItemLandedEvent.Broadcast(Zone,Actor,held,Zone.GetCell(14,10));
            Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }
        [Test] public void OutOfRangeAndSightOnlyCreaturesDoNotInvestigate()
        {
            var far=Hunter(x:30,y:13);var sight=Hunter("BrittleHound",20,14);
            // Keep sight-only control out of actual player LOS/range so ordinary combat cannot move it.
            sight.GetPart<BrainPart>().SightRadius=1;
            Throw(Carry("Dagger"));Tick(far);Tick(sight);
            Assert.AreEqual((30,13),Zone.GetEntityPosition(far));Assert.AreEqual((20,14),Zone.GetEntityPosition(sight));
        }
        [Test] public void ARefusedThrowKeepsItsItemAndPublishesNoSound()
        {
            var hunter=Hunter();var item=Carry("Dagger");
            var result=InventorySystem.ExecuteCommand(new ThrowItemCommand(item,70,20),Actor,Zone);
            Assert.False(result.Success);Assert.False(result.ActionCommitted);Assert.Contains(item,Pack.Objects);
            Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }
        [Test] public void MovingOrRecoveringTheItemDoesNotMoveTheRememberedSound()
        {
            var hunter=Hunter();var item=Carry("Dagger");Throw(item);
            Assert.True(Zone.MoveEntity(item,20,15));var hearing=hunter.GetPart<HuntsBySoundPart>();
            Assert.AreEqual(14,hearing.SoundX);Assert.AreEqual(10,hearing.SoundY);
            for(int i=0;i<3;i++)Tick(hunter);
            Assert.AreEqual((14,10),Zone.GetEntityPosition(hunter));Assert.AreEqual(0,hearing.InvestigationRemaining);
            Assert.AreEqual((20,15),Zone.GetEntityPosition(item));
        }
        [Test] public void SoundMemoryExpiresAcrossTravelTimeAndRejectsFutureOrWrongZoneState()
        {
            var hunter=Hunter();Throw(Carry("Dagger"));Clock.AdvanceClock(HuntsBySoundPart.MaximumMemoryTicks);
            Tick(hunter);Assert.AreEqual((15,13),Zone.GetEntityPosition(hunter));
            var h=hunter.GetPart<HuntsBySoundPart>();Assert.AreEqual(0,h.InvestigationRemaining);
            hunter.GetPart<BrainPart>().ClearGoals();h.SoundZoneID=Zone.ZoneID;h.SoundTick=WorldClock.CurrentTick+1;h.InvestigationRemaining=8;
            Tick(hunter);Assert.AreEqual(0,h.InvestigationRemaining);
            hunter.GetPart<BrainPart>().ClearGoals();h.SoundZoneID="somewhere-else";h.SoundTick=WorldClock.CurrentTick;h.InvestigationRemaining=8;
            Tick(hunter);Assert.AreEqual(0,h.InvestigationRemaining);
        }
        [Test] public void BlockedInvestigationSpendsItsBudgetAndRepeatedSameLandingDoesNotRefillIt()
        {
            var hunter=Hunter();var item=Carry("Dagger");Throw(item);
            for(int y=12;y<=14;y++)for(int x=14;x<=16;x++)if(x!=15||y!=13)Place("StoneWall",x,y);
            var h=hunter.GetPart<HuntsBySoundPart>();
            for(int i=0;i<HuntsBySoundPart.InvestigationActions;i++)
            {
                Heard(hunter,item);Tick(hunter);
                Assert.AreEqual(HuntsBySoundPart.InvestigationActions-i-1,h.InvestigationRemaining);
            }
            Assert.AreEqual((15,13),Zone.GetEntityPosition(hunter));
        }
        [Test] public void LiveAudibleHostileWinsOverTheRememberedLanding()
        {
            var hunter=Hunter();var item=Carry("Dagger");Throw(item);Noise.Mark(Actor);
            Assert.AreSame(Actor,AIHelpers.FindNearestHostile(hunter,Zone,10));
            Tick(hunter);Assert.AreSame(Actor,hunter.GetPart<BrainPart>().Target);
            Assert.True(hunter.GetPart<BrainPart>().HasGoal<KillGoal>());
        }
        [Test] public void ExistingCombatSearchAndCommandedCompanionsDoNotAdmitClatter()
        {
            var hunter=Hunter();var brain=hunter.GetPart<BrainPart>();brain.PushGoal(new KillGoal(Actor));
            Throw(Carry("Dagger"));Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Assert.True(brain.HasGoal<KillGoal>());
            brain.ClearGoals();brain.PartyLeader=Actor;
            Throw(Carry("Bone"),13,9);Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }
        [Test] public void SavedLocationResumesWithoutAnyReferenceToTheLandedItem()
        {
            var hunter=Hunter();Throw(Carry("Dagger"));Tick(hunter);
            var before=Zone.GetEntityPosition(hunter);var old=hunter.GetPart<HuntsBySoundPart>();
            var restored=PartRoundTripHelper.RoundTripEntityViaTokenGraph(hunter);Zone.RemoveEntity(hunter);Assert.True(Zone.AddEntity(restored,before.x,before.y));
            var brain=restored.GetPart<BrainPart>();brain.CurrentZone=Zone;brain.Rng=new Random(91);
            var h=restored.GetPart<HuntsBySoundPart>();Assert.AreEqual(old.SoundTick,h.SoundTick);Assert.AreEqual(old.InvestigationRemaining,h.InvestigationRemaining);
            Assert.AreEqual(old.SoundZoneID,h.SoundZoneID);Assert.AreEqual(old.SoundX,h.SoundX);Assert.AreEqual(old.SoundY,h.SoundY);
            Tick(restored);Assert.AreNotEqual(before,Zone.GetEntityPosition(restored));
        }
        [TestCase(0)] [TestCase(300)] [TestCase(700)]
        public void RealTurnScheduleAdvancesInvestigationAcrossDifferentEnergyPhases(int hunterEnergy)
        {
            var hunter=Hunter();
            Clock.RestoreSavedState(100,true,Actor,new System.Collections.Generic.List<TurnManager.SavedTurnEntry>{
                new TurnManager.SavedTurnEntry{Entity=Actor,Energy=1000},new TurnManager.SavedTurnEntry{Entity=hunter,Energy=hunterEnergy}});
            Throw(Carry("Dagger"));Clock.EndTurn(Actor,Zone);Clock.ProcessUntilPlayerTurn();
            Assert.Greater(Clock.TickCount,100);Assert.AreNotEqual((15,13),Zone.GetEntityPosition(hunter));
            Assert.IsNull(hunter.GetPart<BrainPart>().Target);
        }

        [Test] public void PacificationWinsButAnExecutedUnconditionalPursuitPrototypeStealsItsTurn()
        {
            var hunter=Hunter();var brain=hunter.GetPart<BrainPart>();brain.PushGoal(new NoFightGoal(20));
            Throw(Carry("Dagger"));Tick(hunter);
            Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Assert.AreEqual((15,13),Zone.GetEntityPosition(hunter),"selected rule leaves pacification in control");
            // Declared test-only competing prototype: unconditional event-driven
            // pursuit pushes an ordinary MoveToGoal above every existing goal.
            // Same geometry and budget, actual movement code, no production flag.
            brain.PushGoal(new MoveToGoal(14,10,HuntsBySoundPart.InvestigationActions));Tick(hunter);
            Assert.AreNotEqual((15,13),Zone.GetEntityPosition(hunter),"the rejected prototype steals a pacified action");
            Assert.True(brain.HasGoal<NoFightGoal>(),"underlying pacification still exists but was displaced");
        }
        [Test] public void DuplicateCapabilityIsAmbiguousAndDoesNotFallBackToBlueprintPermission()
        {
            var hunter=Hunter();var item=Carry("Dagger");item.AddPart(new ClatteringPart{Enabled=false});
            Assert.False(ClatteringPart.Applies(item));Throw(item);
            Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
        }
        [Test] public void HiddenHuntersDoNotPublishNamesOrLocationsWhenTheyHearTheLanding()
        {
            var hunter=Hunter();Zone.GetEntityCell(hunter).IsVisible=false;MessageLog.Clear();
            Throw(Carry("Dagger"));Assert.Greater(hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining,0);
            StringAssert.DoesNotContain("pale stalker",string.Join(" ",MessageLog.GetRecent(20)));
            Assert.IsNull(hunter.GetPart<HuntsBySoundPart>().DescribeState(new DescribeContext{Owner=hunter,Viewer=Actor,Zone=Zone}));
        }
        [Test] public void AClatterOpensABlockedQuietRouteThatWaitingAloneDoesNot()
        {
            // Controlled corridor with a side alcove: there is no path around
            // the hunter at x14. The player can throw into the alcove at12,13.
            for(int y=8;y<=14;y++)for(int x=9;x<=16;x++)
                if(!(y==10 && x>=10 && x<=15) && !(x>=10 && x<=13 && y>=11 && y<=13))Place("StoneWall",x,y);
            var hunter=Hunter(x:14,y:10);
            for(int x=11;x<=15;x++)Place("HushStripLaid",x,10);
            Clock.RestoreSavedState(100,true,Actor,new System.Collections.Generic.List<TurnManager.SavedTurnEntry>{
                new TurnManager.SavedTurnEntry{Entity=Actor,Energy=1000},new TurnManager.SavedTurnEntry{Entity=hunter,Energy=0}});
            Clock.EndTurn(Actor,Zone);Clock.ProcessUntilPlayerTurn();
            Assert.True(Zone.GetCell(14,10).BlocksMovement(Actor),"hush and patience alone do not move the blocking body");
            var dagger=Carry("Dagger");Throw(dagger,12,13);
            for(int i=0;i<3;i++){Clock.EndTurn(Actor,Zone);Clock.ProcessUntilPlayerTurn();}
            Assert.False(Zone.GetCell(14,10).BlocksMovement(Actor),"investigation opens the corridor");
            for(int i=0;i<4;i++)
            {
                Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));
                Clock.EndTurn(Actor,Zone);Clock.ProcessUntilPlayerTurn();
                Assert.IsNull(hunter.GetPart<BrainPart>().Target,"quiet route preserves the opening");
            }
            Assert.AreEqual((14,10),Zone.GetEntityPosition(Actor));
            Assert.AreEqual((12,13),Zone.GetEntityPosition(dagger),"the sacrificed weapon must still be recovered");
        }
        [Test] public void APetCanFetchTheThrownBoneWhileTheHunterRemembersOnlyItsLanding()
        {
            var hunter=Hunter();var dog=Place("PetDog",12,9);var brain=dog.GetPart<BrainPart>();brain.CurrentZone=Zone;brain.Rng=new Random(31);
            // Establish the normal ally prerequisite in this detached fixture.
            brain.PartyLeader=Actor;
            Assert.True(FactionManager.IsAllied(dog,Actor));
            var bone=Carry("Bone");Throw(bone);
            Assert.True(brain.HasGoal<GoFetchGoal>(),"the existing fetch listener also accepts this committed throw");
            var h=hunter.GetPart<HuntsBySoundPart>();Assert.Greater(h.InvestigationRemaining,0);
            for(int i=0;i<35;i++)Tick(dog);
            Assert.NotNull(Zone.GetEntityCell(bone),"the existing fetch goal returns the same bone to the ground");
            Assert.AreNotEqual((14,10),Zone.GetEntityPosition(bone));
            Assert.AreEqual(14,h.SoundX);Assert.AreEqual(10,h.SoundY);
            for(int i=0;i<3;i++)Tick(hunter);
            Assert.AreEqual((14,10),Zone.GetEntityPosition(hunter));
            Assert.AreNotEqual((14,10),Zone.GetEntityPosition(bone));
        }

        [Test] public void LegacyFallbackHonorsAuthoredDisabledClatterWithoutMutatingTheSavedItem()
        {
            var hunter=Hunter();var dagger=Carry("Dagger");dagger.RemovePart(dagger.GetPart<ClatteringPart>());
            Factory.GetBlueprint("Dagger").Parts["Clattering"]["Enabled"]="false";
            Assert.False(ClatteringPart.Applies(dagger),"legacy and fresh items must honor the same authored permission");
            Assert.IsNull(ItemTacticalUseDescription.Describe(dagger));
            Assert.False(dagger.HasPart<ClatteringPart>(),"readers must not attach a migration Part");
            Throw(dagger);Assert.AreEqual(0,hunter.GetPart<HuntsBySoundPart>().InvestigationRemaining);
            Factory.GetBlueprint("Dagger").Parts["Clattering"]["Enabled"]="true";
            Assert.True(ClatteringPart.Applies(dagger),"explicit true retains the authored capability");
            Assert.False(dagger.HasPart<ClatteringPart>());
        }
    }
}
