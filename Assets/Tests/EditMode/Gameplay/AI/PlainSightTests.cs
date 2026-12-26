using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>Docs/SYSTEMIC-DEPTH.md §S57: looking at somebody says who they are and what they are busy with.</summary>
    public class PlainSightTests : BeastFixture
    {
        string Doing(Entity who) => ActivityReadout.Line(who, Zone);
        T Busy<T>(Entity who, T goal) where T : GoalHandler { who.GetPart<BrainPart>().PushGoal(goal); return goal; }

        static readonly string[] Plain = { "Magpie", "PetDog", "VillageChild", "Villager", "Farmer", "Merchant", "Elder", "Scribe", "Quartermaster", "Innkeeper", "Warden", "Tinker", "WellKeeper", "Undertaker",
            "SaccharineEnvoy", "ConcordFactor", "ChoirTendril", "Mogu", "Nam", "Grib", "Sien", "Sopp", "GinFrog", "IronKey", "CounterStoreKey", "Wall", "IceWall", "HollowStump", "UntendedFire", "RainClaySeam",
            "RainFallenSealbark", "SillSettlingDeposit", "GleanersDryBranch", "PaleCurator" };
        [Test] public void PeopleAnimalsAndThings_HaveWordsOfTheirOwn()
        {
            var said = Plain.Select(n => (n, words: Factory.CreateEntity(n).GetPart<ExaminablePart>()?.GetDescriptionText())).ToList();
            foreach (var (n, words) in said) { Assert.IsNotEmpty(words ?? "", n); Assert.Less(words.Length, 180, n); StringAssert.EndsWith(".", words, n); }
            Assert.AreEqual(Plain.Length, said.Select(s => s.words).Distinct().Count());
        }
        [Test] public void EveryCreature_HasADescription()
            => Assert.IsEmpty(Factory.Blueprints.Keys.Where(n => n != "Creature" && n != "Player" && Factory.CreateEntity(n) is Entity e && e.HasTag("Creature") && string.IsNullOrWhiteSpace(e.GetPart<ExaminablePart>()?.GetDescriptionText())).ToList());

        [Test] public void AHuntingAnimal_IsSeenToBeAfterYou()
        {
            var viper = Beast("Viper", 14); Assert.IsNull(Doing(viper)); StringAssert.DoesNotContain("After you.", Look(viper));
            Busy(viper, new KillGoal(Actor)); Assert.AreEqual("After you.", Doing(viper)); StringAssert.Contains("After you.", Look(viper));
        }
        [Test] public void AHunterThatLostYou_IsLookingForYou() { var viper = Beast("Viper", 14); Busy(viper, new KillGoal(Actor)).Searching = true; Assert.AreEqual("Looking for you.", Doing(viper)); }
        [Test] public void WhoItIsAfter_IsNamed_OnlyWhenThatIsInSight()
        {
            var viper = Beast("Viper", 14); var dog = Beast("PetDog", 18); Busy(viper, new KillGoal(dog)); Assert.AreEqual("After the dog.", Doing(viper));
            Zone.GetEntityCell(dog).IsVisible = false; Assert.AreEqual("After something.", Doing(viper));
        }
        [Test] public void AMawToadCanThreatenANeighbourWithoutChasingIt()
        {
            var toad = Beast("MawToad", 11);
            var hunt = Busy(toad, new KillGoal(Actor));
            Assert.AreEqual("Threatening you.", Doing(toad));
            StringAssert.Contains("Threatening you.", toad.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, Zone.GetEntityCell(toad), Actor));
            hunt.Target = Beast("PetDog", 12);
            Zone.GetEntityCell(hunt.Target).IsVisible = false;
            Assert.AreEqual("Threatening something.", Doing(toad));
        }

        [Test] public void Somebody_RunningAway_IsSeenToBe() { var child = Beast("VillageChild", 14); Busy(child, new FleeGoal(Actor)); Assert.AreEqual("Running from you.", Doing(child)); }
        [Test] public void ADog_FetchingWhatYouThrew_ShowsIt()
        {
            var dog = Beast("PetDog", 12); var stick = Place("Torch", 15); var fetch = Busy(dog, GoFetchGoal.ForThrow(stick, Actor, false)); string name = stick.GetDisplayName(); Assert.AreEqual("Going for the " + name + ".", Doing(dog));
            Assert.IsTrue(InventorySystem.Pickup(dog, stick, Zone)); fetch.CurrentPhase = GoFetchGoal.Phase.ReturnToThrower; Assert.AreEqual("Bringing the " + name + " back to you.", Doing(dog));
        }
        [Test] public void AMagpie_CarryingSomethingOff_ShowsIt()
        {
            var bird = Beast("Magpie", 12); var coin = Place("GoldCoin", 13); var fetch = Busy(bird, new GoFetchGoal(coin, true)); Assert.AreEqual("Going for the gold coin.", Doing(bird));
            Assert.IsTrue(InventorySystem.Pickup(bird, coin, Zone)); fetch.CurrentPhase = GoFetchGoal.Phase.WalkHome; Assert.AreEqual("Carrying off the gold coin.", Doing(bird));
        }
        [Test] public void AStepOnTheWay_StillSaysWhatItIsFor()
        { var farmer = Beast("Farmer", 14); var well = Place("Well", 20); Busy(farmer, new VisitWaterSourceGoal(Zone.ZoneID, well)); Busy(farmer, new MoveToGoal(18, 10)); Assert.AreEqual("Going to the " + well.GetDisplayName() + ".", Doing(farmer)); }
        [Test] public void SomethingLyingInWait_GivesNothingAway()
        { var lurker = Beast("DuneLurker", 14); Busy(lurker, new KillGoal(Actor)); Busy(lurker, new DormantGoal()); Assert.IsNull(Doing(lurker)); }
        [Test] public void AnIdlePerson_IsNotGivenWords() { var who = Beast("Villager", 14); Busy(who, new BoredGoal()); Busy(who, new WaitGoal(3)); Assert.IsNull(Doing(who)); }
        [Test] public void ACalmedAnimal_IsNoLongerAfterYou() { var viper = Beast("Viper", 14); Busy(viper, new KillGoal(Actor)); Busy(viper, new NoFightGoal(10)); Assert.AreEqual("Not looking for a fight.", Doing(viper)); }
        [Test] public void OneThatCannotMove_IsNotSaidToBeBusy()
        { var viper = Beast("Viper", 14); Busy(viper, new KillGoal(Actor)); viper.ForceApplyEffect(new StunnedEffect(5)); Assert.IsNull(Doing(viper)); }
        [Test] public void OutOfSight_NothingIsSaid() { var viper = Beast("Viper", 14); Busy(viper, new KillGoal(Actor)); Zone.GetEntityCell(viper).IsVisible = false; Assert.IsNull(Doing(viper)); }
        [Test] public void Examine_SaysTheSame_AndVitalsComeFirstInLook()
        {
            var viper = Beast("Viper", 14); Busy(viper, new KillGoal(Actor)); var at = Zone.GetEntityCell(viper);
            StringAssert.Contains("After you.", viper.GetPart<ExaminablePart>().BuildWorldExamineLine(Zone, at, Actor));
            StringAssert.Contains("After you.", string.Join("|", ExamineDocumentBuilder.BuildWorld(viper, Zone, at, Actor).Sections.Select(s => s.Text)));
            string look = Look(viper); Assert.Less(look.IndexOf("Hostile", System.StringComparison.OrdinalIgnoreCase), look.IndexOf("After you.")); Assert.AreEqual(1, look.Split(new[] { "After you." }, System.StringSplitOptions.None).Length - 1);
        }
        [Test] public void Looking_ChangesNothing() { var viper = Beast("Viper", 14); var kill = Busy(viper, new KillGoal(Actor)); int age = kill.Age; Look(viper); Doing(viper); Assert.AreEqual(age, kill.Age); Assert.AreSame(kill, viper.GetPart<BrainPart>().PeekGoal()); Assert.IsEmpty(Log); }
    }
}
