using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GatheringGrainTests : FiftyWorldFixture
    {
        const int X=48,Y=5;
        const string Seed="EmberwheatSeed";
        Entity row, reserve;
        static int Span => RegionalWeather.WindowTicks*RegionalWeather.WindowsPerSeason;
        void Field(int season=2,string zoneID="Overworld.12.7.0")
        {
            var world=OverworldZoneManager.CreateDetached(Factory,65,true);
            Assert.True(Zone.RemoveEntity(Actor));
            Zone=new Zone(zoneID);
            SettlementRuntime.ActiveZone=Zone;
            for(int y=4;y<=12;y++)for(int x=44;x<=50;x++)
            {
                Place("Grass",x,y);
                Zone.GetCell(x,y).Explored=Zone.GetCell(x,y).IsVisible=true;
            }
            row=Place("RipeCropRow",X,Y);
            reserve=Place("RipeCropRow",44,6);
            Assert.True(Zone.AddEntity(Actor,X,Y+1)); world.SetActiveZone(Zone);
            Clock.AdvanceClock(Span*season);
        }

        InventoryAction Offer()=>CellMenu(X,Y).SingleOrDefault(a=>a.Name=="StripSeed");
        int Seeds()=>Zone.GetCell(X,Y).Objects.Count(i=>i.BlueprintName==Seed);
        SpreadGrazerPart Grazer()
        {
            Assert.True(Zone.MoveEntity(Actor,X,11));
            var body=Place("ReedbackGrazer",47,4);
            var g=body.GetPart<SpreadGrazerPart>();
            Assert.True(g.ConfigureForage(Zone,row,reserve));
            return g;
        }
        void Feed(SpreadGrazerPart g)
        {
            typeof(SpreadGrazerPart).GetMethod("TakeIdleAction",System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.NonPublic).Invoke(g,new object[]{g.ParentEntity.GetPart<BrainPart>(),Zone});
        }

        [Test] public void GatheringOffersASinglePlantableSeedInsteadOfTheSheaf()
        {
            Field();var seed=Offer(); Assert.NotNull(seed);
            Assert.True(ChooseRow(seed,X,Y));
            Assert.AreEqual(1,Count(Seed));Assert.AreEqual(0,Count("Emberwheat"));
            Assert.AreEqual("EmberwheatCrop",Pack.Objects.Single(i=>i.BlueprintName==Seed).GetPart<SeedPart>().CropBlueprint);
            Assert.IsNull(Offer());Assert.False(Act(row,seed.Command));Assert.False(Act(row,"Harvest"));
            Assert.True(Act(row,"PrepareFieldBed"));
        }
        [Test] public void NormalCutKeepsTheWholeSheafAndSpendsTheHeads()
        {
            Field();var seed=Offer();Assert.NotNull(seed);
            Assert.True(Act(row,"Harvest")); Assert.False(Act(row,seed.Command));
            Assert.AreEqual(1,Count("Emberwheat"));Assert.AreEqual(0,Count(Seed)+Seeds());
        }
        [Test] public void GrazingShakesOneLooseSeedOntoTheEatenRowAndPreservesTheOther()
        {
            Field();var g=Grazer();Feed(g);
            Assert.True(g.Fed);Assert.True(row.GetPart<FieldHarvestPart>().Harvested);
            Assert.False(reserve.GetPart<FieldHarvestPart>().Harvested);
            Assert.False(Pack.Objects.Any(i=>i.BlueprintName==Seed));Assert.AreEqual(1,Seeds());
            Clock.AdvanceClock(Span*4); Feed(g); Assert.AreEqual(1,Seeds());
        }
        [Test] public void OrdinaryGrazeDropsNothingAndNeverMintsRetroactiveSeed()
        {
            Field(1);var g=Grazer();Feed(g);Assert.True(g.Fed);Assert.AreEqual(0,Seeds());
            Clock.AdvanceClock(Span);Feed(g); Assert.AreEqual(0,Seeds());
        }
    }
}
