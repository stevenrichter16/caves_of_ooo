using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // Ten ticks is authored balance for this creature family. It is not a
    // listener-speed-derived duration and does not rewrite saved/custom Parts.
    public sealed class PaleHearingPolicyTests : FiftyWorldFixture
    {
        bool Perceived(Entity hunter)
        {
            Assert.True(hunter.GetPart<HuntsBySoundPart>().TryPerceive(Actor,Zone,out bool perceived));
            return perceived;
        }
        [TestCase("PaleStalker",10)][TestCase("PaleMatriarch",16)]
        public void FreshPaleFamilyInheritsTenTicksWithoutChangingTheGenericPartDefault(string blueprint,int radius)
        {
            var hunter=Place(blueprint,15,10);
            Assert.AreEqual(10,hunter.GetPart<HuntsBySoundPart>().Window);
            Assert.AreEqual(radius,hunter.GetPart<BrainPart>().SightRadius,"Hearing distance remains distinct from duration.");
            Assert.AreEqual(1,new HuntsBySoundPart().Window,"Saved or independently authored listeners retain the conservative Part default.");
            Clock.AdvanceClock(100);Noise.Mark(Actor);Clock.AdvanceClock(10);Assert.True(Perceived(hunter));
            Clock.AdvanceClock(1);Assert.False(Perceived(hunter));
        }
        [TestCase(1)][TestCase(4)][TestCase(23)]
        public void SavedLegacyAndCustomWindowsSurviveProductionLoadHooksAndKeepTheirOwnExpiry(int savedWindow)
        {
            var original=Place("PaleStalker",15,10);original.GetPart<HuntsBySoundPart>().Window=savedWindow;
            var restored=PartRoundTripHelper.RoundTripEntityViaTokenGraph(original);
            Assert.AreEqual(savedWindow,restored.GetPart<HuntsBySoundPart>().Window);
            Assert.AreSame(restored,restored.GetPart<HuntsBySoundPart>().ParentEntity);
            Assert.True(Zone.RemoveEntity(original));Assert.True(Zone.AddEntity(restored,15,10));
            Clock.AdvanceClock(100);Noise.Mark(Actor);Clock.AdvanceClock(savedWindow);Assert.True(Perceived(restored));
            Clock.AdvanceClock(1);Assert.False(Perceived(restored),"Load never normalizes a saved value to the fresh blueprint's ten ticks.");
        }
        [Test] public void AnExplicitContentOverrideIsUsedLiterally()
        {
            Factory.Blueprints["PaleStalker"].Parts["HuntsBySound"]["Window"]="4";
            var custom=Place("PaleStalker",15,10);Assert.AreEqual(4,custom.GetPart<HuntsBySoundPart>().Window);
            Clock.AdvanceClock(100);Noise.Mark(Actor);Clock.AdvanceClock(4);Assert.True(Perceived(custom));
            Clock.AdvanceClock(1);Assert.False(Perceived(custom));
        }
        [Test] public void SpeedChangesNeitherShortenTheFixedWindowNorResurrectAnExpiredEmission()
        {
            var hunter=Place("PaleStalker",15,10);Clock.AdvanceClock(100);Noise.Mark(Actor);
            Clock.AdvanceClock(8);hunter.Statistics["Speed"].BaseValue=200;
            Assert.True(Perceived(hunter),"Faster action intervals do not shorten an already authored ten-tick duration.");
            Clock.AdvanceClock(2);Assert.True(Perceived(hunter));Clock.AdvanceClock(1);Assert.False(Perceived(hunter));
            hunter.Statistics["Speed"].BaseValue=40;
            Assert.False(Perceived(hunter),"Slowing the listener cannot make an eleven-tick-old emission recent again.");
            Assert.AreEqual(10,hunter.GetPart<HuntsBySoundPart>().Window);
        }
        [Test] public void TheLongerAuthoredWindowStillCannotLocateASilentHushStep()
        {
            var hunter=Place("PaleStalker",15,10);Clock.AdvanceClock(100);
            Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.True(Perceived(hunter));
            Place("HushStripLaid",12,10);Clock.AdvanceClock(1);
            Assert.True(MovementSystem.TryMove(Actor,Zone,1,0));Assert.True(Noise.Recent(Actor,10));
            Assert.False(Perceived(hunter),"The remembered source cell does not follow a quiet relocation.");
        }
    }
}
