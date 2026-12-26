using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using CavesOfOoo.Core.Inventory.Commands;
using NUnit.Framework;
using static CavesOfOoo.Core.CombatMomentum;

namespace CavesOfOoo.Tests
{
    public sealed class SlingshotTests : FiftyWorldFixture
    {
        Entity frame;
        SlingGearPart Gear=>frame.GetPart<SlingGearPart>();
        [SetUp] public void SetUpSling()
        {
            Actor.GetStat("Strength").BaseValue=20;
            Actor.GetStat("Agility").BaseValue=20;
            frame=Carry("Slingshot");
            for(int x=10;x<32;x++) Zone.GetCell(x,10).IsVisible=Zone.GetCell(x,10).Explored=true;
        }
        void Equip()
        {
            Assert.True(InventorySystem.ExecuteCommand(new EquipCommand(frame),Actor,Zone).Success);
            Assert.True(Gear.Held(Actor));
        }
        bool Fire(Entity item,int x=16)=>InventorySystem.ExecuteCommand(
            new ThrowItemCommand(item,ThrowIntent.AtCell(x,10),new System.Random(123),launcher:frame),Actor,Zone).Success;
        void Fit(Entity item,Entity stock)
        {
            string command=Choice(item,"FitSling|"+Id(stock)+"|");
            Assert.True(Act(item,command),command);
            Assert.False(Act(item,command),"replayed");
        }
        Entity Victim()
        {
            var target=Place("SariSnake",16,10);
            target.GetStat("Hitpoints").Max=target.GetStat("Hitpoints").BaseValue=250;
            return target;
        }
        [TestCase("ShortBlades")][TestCase("LongBlades")][TestCase("Cudgels")][TestCase("Glaives")]
        [TestCase("Axes")][TestCase("Cutting")][TestCase("Improvised")]
        public void CraftEveryLauncherAndFitOnlyOnce(string family)
        {
            var cord=Carry("KnotflaxCord");
            var haft=Carry("FieldHaftComponent");
            Assert.True(Act(cord,Choice(cord,"PrepareRecipe|sling_fork_"+family+"|")));
            Assert.False(Pack.Objects.Contains(haft));
            var part=Pack.Objects.Single(e=>e.BlueprintName=="SlingFork"+family);
            Fit(frame,part);
            Assert.AreEqual(family,Gear.First);
            Assert.False(Pack.Objects.Contains(part));
            Assert.AreEqual(family=="ShortBlades",Gear.Accepts(Actor,Carry("Dagger")));
        }
        [Test]
        public void FrameBraceAndBallComeFromPackWork()
        {
            var wood=Carry("SalvagedTimber"); Carry("KnotflaxCord");
            Assert.True(Act(wood,Choice(wood,"PrepareRecipe|sling_frame|")));
            Assert.AreEqual(2,Pack.Objects.Count(x=>x.BlueprintName=="Slingshot"));
            wood=Carry("SalvagedTimber"); Carry("ChoirIron");
            Assert.True(Act(wood,Choice(wood,"PrepareRecipe|sling_brace|")));
            Fit(frame,Pack.Objects.Single(e=>e.BlueprintName=="SlingBrace"));
            Assert.True(Gear.Braced);
            var clay=Carry("FireClay");
            Assert.True(Act(clay,"PrepareRecipe|sling_ball"));
            Assert.NotNull(Pack.Objects.Single(e=>e.BlueprintName=="SlingBall").GetPart<SlingGearPart>());
        }
        [Test]
        public void SecondNeedsBraceAndCurrentStrengthWhileFirstStaysUsable()
        {
            var axe=Carry("Hatchet");var dagger=Carry("Dagger");
            Fit(frame,Carry("SlingForkShortBlades"));
            var fork=Carry("SlingForkAxes");
            Assert.False(Actions(frame).Any(x=>x.Command.StartsWith("FitSling|")));
            Fit(frame,Carry("SlingBrace"));
            var fit=Choice(frame,"FitSling|");
            Actor.GetStat("Strength").BaseValue=17;
            Assert.False(Act(frame,fit));
            Assert.True(Pack.Objects.Contains(fork));
            Actor.GetStat("Strength").BaseValue=18;
            Fit(frame,fork);
            Equip();
            Actor.GetStat("Strength").BaseValue=17;
            Assert.False(Fire(axe));
            Assert.True(Pack.Objects.Contains(axe));
            Assert.True(Fire(dagger));
            Assert.NotNull(Zone.GetEntityCell(dagger));
            Actor.GetStat("Strength").BaseValue=18;
            Assert.True(Fire(axe));
            Assert.True(Gear.Held(Actor));
        }
        [TestCase("SillBankGravel")][TestCase("SlingBall")][TestCase("GlowQuartz")][TestCase("PoisonTonic")]
        public void ShotTrainsOnlyTheLauncher(string name)
        {
            var ammo=Carry(name);
            Victim();
            Assert.False(Fire(ammo));
            Assert.True(Pack.Objects.Contains(ammo));
            Equip();
            Assert.True(Fire(ammo));
            Assert.AreEqual(10,Points(Actor,Discipline.Ranged));
            Assert.AreEqual(10,Points(Actor,Discipline.Ranged,Family.Slingshot));
            Assert.Zero(Points(Actor,Discipline.Ranged,Family.Improvised));
            Assert.AreEqual(name=="PoisonTonic",Zone.GetEntityCell(ammo)==null);
            Assert.True(Gear.Held(Actor));
        }
        [Test]
        public void SpikeStaysAndOneUnitOfOilTransfersOnImpact()
        {
            var ball=Carry("SlingBall"); var oil=Flask(4,"oil");
            Fit(ball,Carry("IronSpikeComponent"));
            Fit(ball,oil);
            Assert.AreEqual(3,Units(oil));
            var target=Victim();
            Equip();
            Assert.True(Fire(ball));
            var gear=ball.GetPart<SlingGearPart>();
            Assert.True(gear.Spiked);
            Assert.AreEqual("",gear.Liquid);
            Assert.True(target.HasEffect<LiquidCoveredEffect>());
            Assert.NotNull(Zone.GetEntityCell(ball));
        }
        [Test]
        public void CoatingAndLandingSurviveAnArmorStopInOneRecord()
        {
            var ball = Carry("SlingBall");
            Fit(ball, Flask(4, "oil"));
            var target = Victim();
            if (target.GetPart<ArmorPart>() == null) target.AddPart(new ArmorPart());
            target.GetPart<ArmorPart>().AV = 100;
            Equip();
            MessageLog.Clear();
            Assert.True(Fire(ball));
            Assert.True(target.HasEffect<LiquidCoveredEffect>());
            Assert.AreEqual(1, CombatHistory.Count);
            var facts = CombatHistory.At(0).Facts;
            Assert.True(facts.Any(f => f.Kind == CombatChange.Applied));
            Assert.True(facts.Any(f => f.Kind == CombatChange.Block));
            Assert.False(facts.Any(f => f.Kind == CombatChange.Damage));
            var landed = Zone.GetEntityCell(ball);
            Assert.AreEqual(CombatHistory.Place(landed), facts.Single(f => f.Kind == CombatChange.Landing).Subject);
        }

        [Test]
        public void FilledFlaskBreaksOnContactAndSharesOneFiniteVolume()
        {
            var oil=Flask(7,"oil");var target=Victim();
            Equip();
            Assert.True(Fire(oil));
            Assert.False(Pack.Objects.Contains(oil)); Assert.Null(Zone.GetEntityCell(oil));
            Assert.AreEqual(0,Units(oil));
            Assert.True(target.HasEffect<LiquidCoveredEffect>());
            Assert.AreEqual(4,Zone.GetReadOnlyEntities().Single(e=>e.HasPart<FiniteLiquidFilmPart>()).GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(10,Points(Actor,Discipline.Ranged,Family.Slingshot));
        }
        [Test]
        public void RangeAndGroundShotsAreDistinctFromThrows()
        {
            var ball=Carry("SlingBall");
            Equip();
            int x=10+SlingGearPart.Range(Actor,ball);
            Assert.False(Fire(ball,x+1));
            Assert.False(InventorySystem.ExecuteCommand(new ThrowItemCommand(ball,x,10),Actor,Zone).Success);
            Assert.True(Fire(ball,x));
            Assert.Zero(Points(Actor,Discipline.Ranged));
        }

        [Test]
        public void FirstShotAndFittingsSurviveSaveWithoutMergingBalls()
        {
            var world=OverworldZoneManager.CreateDetached(Factory,65,true);
            var z=world.GetZone("Overworld.6.5.0");
            world.SetActiveZone(z);
            var at=z.GetCell(40,12);
            Fit(frame,Carry("SlingForkShortBlades"));
            Fit(frame,Carry("SlingBrace"));
            Fit(frame,Carry("SlingForkAxes"));
            var raw=Carry("SlingBall");
            var altered=Carry("SlingBall");
            Fit(altered,Carry("IronSpikeComponent"));
            Fit(altered,Flask(3,"oil"));
            Equip();
            Victim();
            Assert.True(Fire(Carry("Dagger")));
            Assert.True(Zone.RemoveEntity(Actor));
            Assert.True(z.AddEntity(Actor,at.X,at.Y));
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("forkshot","test",world,null,Actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,Factory));
            var owner=state.Player;
            var pack=owner.GetPart<InventoryPart>();
            var saved=pack.EquippedItems.Values.First(e=>e.ID==frame.ID).GetPart<SlingGearPart>();
            Assert.True(saved.Held(owner));
            Assert.True(saved.Braced);
            Assert.AreEqual("ShortBlades",saved.First);
            Assert.AreEqual("Axes",saved.Second);
            Assert.AreEqual(10,Points(owner,Discipline.Ranged,Family.Slingshot));
            var ball=pack.Objects.Single(e=>e.ID==altered.ID).GetPart<SlingGearPart>();
            Assert.True(ball.Spiked);
            Assert.AreEqual("oil",ball.Liquid);
            Assert.False(pack.Objects.Single(e=>e.ID==raw.ID).GetPart<SlingGearPart>().Spiked);
        }

        [Test]
        public void BrewIsUsedOnceAndAChangedFlaskCancelsAnOldDip()
        {
            var ball=Carry("SlingBall");
            var oil=Flask(4,"oil");
            var offer=Choice(ball,"FitSling|");
            oil.GetPart<LiquidVesselPart>().Volume=2;
            Assert.False(Act(ball,offer));
            Assert.AreEqual(2,Units(oil));
            var bottle=Carry("BrewedTonic");
            // BrewingService adds the resolved mixture at brew time.
            bottle.AddPart(new BrewItemPart { Form="Coating", EffectsRaw="Poison:2" });
            Fit(ball,bottle);
            Assert.False(Pack.Objects.Contains(bottle));
            Assert.AreEqual("Poison:2",ball.GetPart<SlingGearPart>().Brew);
            var target=Victim();
            Equip();
            Assert.True(Fire(ball));
            Assert.True(target.HasEffect<PoisonedEffect>());
            Assert.AreEqual("",ball.GetPart<SlingGearPart>().Brew);
        }

        [Test]
        public void EmptyGlassAndUnmatchedSteelCannotUseLauncher()
        {
            Equip();
            foreach(var ammo in new[]{Flask(0),Carry("Dagger"),Carry("Hatchet")})
            {
                Assert.False(Fire(ammo));
                Assert.True(Pack.Objects.Contains(ammo));
            }
            Assert.Zero(Points(Actor,Discipline.Ranged));
        }

        [Test]
        public void AShotSplitsOneStoneAndHandThrowStillTrainsImprovised()
        {
            var stones=Carry("SillBankGravel");
            stones.GetPart<StackerPart>().StackCount=3;
            var target=Victim();
            Equip();
            Assert.True(Fire(stones));
            Assert.AreEqual(2,stones.GetPart<StackerPart>().StackCount);
            Assert.True(InventorySystem.ExecuteCommand(new ThrowItemCommand(stones,16,10,new System.Random(1)),Actor,Zone).Success);
            Assert.AreEqual(1,stones.GetPart<StackerPart>().StackCount);
            Assert.AreEqual(10,Points(Actor,Discipline.Ranged,Family.Improvised));
            Assert.AreEqual(10,Points(Actor,Discipline.Ranged,Family.Slingshot));
            Assert.AreEqual(20,Points(Actor,Discipline.Ranged));
        }
    }
}
