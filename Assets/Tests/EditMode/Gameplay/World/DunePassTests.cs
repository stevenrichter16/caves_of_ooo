using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class DunePassTests
    {
        const string Notch="Overworld.0.14.0", Sweep="Overworld.19.14.0", Lee="Overworld.3.15.0";

        [TestCase(Notch)]
        [TestCase(Sweep)]
        [TestCase(Lee)]
        public void ExistingCrestsCarryTheWorkingPath(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            if(z.UpperLayout!=null)
                TestContext.WriteLine(id+" feet "+string.Join(" ",Feet(z).Select(c=>$"{c.X},{c.Y}"))+
                    " assets "+string.Join(" ",Tops(z).Where(c=>c.Objects.Count>0).Select(c=>$"{c.Objects[0].BlueprintName} {c.X},{c.Y}")));
            Assert.NotNull(z.UpperLayout);
            Assert.True(z.GetReadOnlyEntities().Any(e=>z.LevelOf(e)==WalkLevel.Upper && e.HasPart<ShadePart>()));
        }

        static IEnumerable<Cell> Tops(Zone z)
            => z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,WalkLevel.Upper)).Where(c=>c!=null);

        static Cell[] Feet(Zone z)
            => z.Cells.Cast<Cell>().Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();

        static Entity Cloth(Zone z)=>z.GetReadOnlyEntities().Single(e=>z.LevelOf(e)==WalkLevel.Upper && e.HasPart<ShadePart>());

        static void Prove(Zone z,BeatingCompositionPlan site,bool stocked)
        {
            var id=z.ZoneID;
            var start=z.GetCell(40,12);
            var low=SaltShelfTests.Reach(z,start,true);
            var all=SaltShelfTests.Reach(z,start,false);
            foreach(var p in new[]{(0,site.WestY),(79,site.EastY),(site.NorthX,0),(site.SouthX,24),(site.FocalX,site.FocalY)})
                Assert.True(low.Contains(z.GetCell(p.Item1,p.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            var tops=new HashSet<Cell>(Tops(z));
            Assert.IsNotEmpty(tops);
            int ridges=0;
            while(tops.Count>0)
            {
                var part=SaltShelfTests.Reach(z,tops.First(),true);
                tops.ExceptWith(part);
                int steps=0;
                foreach(var c in part)
                {
                    Assert.AreEqual(WalkLevel.Upper,c.Level,id);
                    Assert.True(all.Contains(c),id);
                    Assert.False(c.BlocksMovement(),id);
                    Assert.AreEqual("DuneCrest",site.ObjectAt(c.X,c.Y),id);
                    Assert.False(site.IsApproach(c.X,c.Y),id);
                    var ground=z.GetCell(c.X,c.Y);
                    Assert.True(ground.IsFoundation && ground.BlocksMovement(),id);
                    CollectionAssert.AreEqual(new[]{"Sand","DuneCrest"},ground.Objects.Select(e=>e.BlueprintName),id);
                    if(!z.UpperLayout.TryStair(c.X,c.Y,out var foot)) continue;
                    ++steps;
                    Assert.True(low.Contains(z.GetCell(foot.x,foot.y)),id);
                    Assert.True(low.Contains(z.GetCell(2*foot.x-c.X,2*foot.y-c.Y)),id);
                    Assert.True(part.Contains(z.GetCell(2*c.X-foot.x,2*c.Y-foot.y,WalkLevel.Upper)),id);
                }
                Assert.AreEqual(2,steps,id);
                if(stocked) Assert.True(part.Any(c=>c.Objects.Any(e=>e.HasPart<ShadePart>() ||
                    e.GetPart<HarvestablePart>()?.YieldBlueprint=="Bone")),id);
                ++ridges;
            }
            Assert.That(ridges,Is.InRange(1,2));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void NoMissingSaddleOnPopulatedMapOrAfterRemovingTheCloth(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int ordinary=0,raised=0,paired=0,caves=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.DuneBelt) continue;
                var z=world.GetZone(id);
                ++ordinary;
                if(!z.HasDunePass) { Assert.Null(z.UpperLayout,id);continue; }
                var site=BeatingCompositionPlan.Create(id,seed);
                ++raised;
                if(Feet(z).Length==4) ++paired;
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                Prove(z,site,true);
                var tent=Cloth(z);
                var at=z.GetEntityCell(tent);
                Assert.False(tent.GetPart<PhysicsPart>().Takeable);
                Assert.AreEqual(9,Tops(z).Count(c=>ShadePart.CoversFromAbove(z,c)),id);
                Assert.False(ShadePart.CoversFromAbove(z,z.GetCell(at.X,at.Y)),id);
                DestructionSystem.Destroy(tent,null,z,"test");
                Assert.Null(z.GetEntityCell(tent),id);
                Assert.False(ShadePart.Covers(z,at),id);
                Assert.AreSame(z,world.GetZone(id));
                Prove(z,site,false);
            }
            TestContext.WriteLine($"Windward {seed} raised {raised}/{ordinary}, paired {paired}, caves {caves}");
            Assert.Positive(raised);
        }

        [TestCase(Notch)][TestCase(Sweep)][TestCase(Lee)]
        public void StepsStayProtectedWhileAnAnimalCanTemporarilyBlockOne(string id)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            var feet=Feet(z);
            foreach(var foot in feet)
            {
                z.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                var sand=z.GetCell(top.x,top.y);
                int dx=top.x-foot.X,dy=top.y-foot.Y;
                foreach(var owner in sand.Objects.ToArray())
                {
                    Assert.False(z.MoveEntity(owner,foot.X,foot.Y));
                    Assert.False(z.RemoveEntity(owner));
                }
                var wall=scope.Factory.CreateEntity("SandstoneWall");
                Assert.False(z.AddEntity(wall,foot.X,foot.Y));
                Assert.False(z.AddEntity(wall,foot.X-dx,foot.Y-dy));
                Assert.False(z.AddEntity(wall,top.x,top.y,WalkLevel.Upper));
                var actor=scope.Factory.CreateEntity("Player");
                Assert.True(z.AddEntity(actor,foot.X,foot.Y));
                Assert.True(MovementSystem.TryMove(actor,z,dx,dy));
                var above=z.GetEntityCell(actor);
                Assert.AreEqual(WalkLevel.Upper,above.Level);
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,foot.X,foot.Y));
                Assert.False(MovementSystem.TryMove(actor,z,-dx,-dy));
                var reached=SaltShelfTests.Reach(z,above,false);
                Assert.True(reached.Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(actor,z,-dx,-dy));
                Assert.AreSame(foot,z.GetEntityCell(actor));
                Assert.True(z.RemoveEntity(actor));
            }
        }

        [Test]
        public void MarkedDiveRechecksUpperClothAtImpact()
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(Notch);
            var tent=Cloth(z);
            var peg=z.GetEntityCell(tent);
            Assert.True(z.RemoveEntity(tent));
            var player=scope.Factory.CreateEntity("Player");
            var bird=scope.Factory.CreateEntity("SkySari");
            Assert.True(z.AddEntity(player,peg.X,peg.Y,WalkLevel.Upper));
            Assert.True(z.AddEntity(bird,peg.X+4,peg.Y,WalkLevel.Upper));
            var dive=bird.GetPart<StoopPart>();
            var rng=new System.Random(65);
            Assert.True(dive.TryAct(player,z,rng,true));
            Assert.True(dive.Shadows(z,peg.X,peg.Y));
            Assert.True(z.AddEntity(tent,peg.X,peg.Y,WalkLevel.Upper));
            Assert.False(dive.Shadows(z,peg.X,peg.Y));
            var hp=player.GetStatValue("Hitpoints");
            while(dive.IsAloft) dive.AdvancePending(z,rng);
            Assert.AreEqual(hp,player.GetStatValue("Hitpoints"));
            Assert.AreEqual(peg.X+4,z.GetEntityCell(bird).X);
        }

        [Test]
        public void AThreatenedTravelerUsesTheHighAwning()
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(Notch);
            var peg=z.GetEntityCell(Cloth(z));
            var worker=scope.Factory.CreateEntity("Merchant");
            var bird=scope.Factory.CreateEntity("SkySari");
            Assert.True(z.AddEntity(worker,peg.X-2,peg.Y,WalkLevel.Upper));
            Assert.True(z.AddEntity(bird,peg.X+6,peg.Y,WalkLevel.Upper));
            var duty=new WaitGoal(12);
            var brain=worker.GetPart<BrainPart>();
            brain.CurrentZone=z;
            brain.Rng=new System.Random(65);
            brain.PushGoal(duty);
            var dive=bird.GetPart<StoopPart>();
            Assert.True(dive.TryAct(worker,z,new System.Random(65),true));
            worker.FireEventAndRelease(GameEvent.New("TakeTurn"));
            Assert.True(ShadePart.CoversFromAbove(z,z.GetEntityCell(worker)));
            Assert.AreEqual(0,duty.Age);
        }

        [TestCase(true)][TestCase(false)]
        public void ContinueKeepsThePhysicalAwningAndTheShadedFloor(bool destroy)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Notch);
            world.SetActiveZone(z);
            var tent=Cloth(z);
            var peg=z.GetEntityCell(tent);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,peg.X-1,peg.Y,WalkLevel.Upper));
            FieldOfView.Compute(z,peg.X-1,peg.Y,7);
            var under=z.GetEntityCell(player);
            Assert.True(ShadePart.Covers(z,under));
            bool Shown()=>LookQueryService.BuildSnapshot(player,z,under.X,under.Y).DetailLines.Any(l=>l.Contains("blocks dives"));
            Assert.True(Shown());
            peg.IsVisible=false;
            Assert.False(Shown());
            Assert.True(ShadePart.Covers(z,under));
            peg.IsVisible=true;
            if(destroy) DestructionSystem.Destroy(tent,player,z,"test");
            else DestructionSystem.Damage(tent,4,player,z);
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("dunes","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(Notch);
            Assert.True(back.HasDunePass);
            Assert.False(back.HasSaltShelf || back.HasGrainBank || back.HasPortico);
            var actor=state.Player;
            var spot=back.GetEntityCell(actor);
            Assert.AreEqual((under.X,under.Y,under.Level),(spot.X,spot.Y,spot.Level));
            Assert.AreEqual(!destroy,ShadePart.CoversFromAbove(back,spot));
            if(!destroy) Assert.AreEqual(8,Cloth(back).GetPart<DestructiblePart>().HP);
            var foot=Feet(back).First();
            Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),foot.X,foot.Y));
            BeatingGlareSystem.ResetForTests();
            try
            {
                for(int i=0;i<BeatingGlareSystem.ExposureTurnsPerStack;i++)
                    BeatingGlareSystem.OnPlayerTurnEnd(actor,back,WorldClock.BandLengthTicks+50+i);
                Assert.AreEqual(destroy,actor.HasEffect<ParchedEffect>());
            }
            finally { BeatingGlareSystem.ResetForTests(); }
            Assert.True(back.RemoveEntity(actor));
            Prove(back,BeatingCompositionPlan.Create(Notch,65),!destroy);
        }

        [TestCase(0)][TestCase(40)]
        public void BoneGatheringStaysOnItsOwnSpur(int capacity)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(Notch);
            var socket=Tops(z).Single(c=>c.Objects.Any(e=>e.BlueprintName=="Bones"));
            var source=socket.Objects.Single();
            var player=scope.Factory.CreateEntity("Player");
            var pack=player.GetPart<InventoryPart>();
            pack.MaxWeight=capacity;
            Assert.True(z.AddEntity(player,socket.X-1,socket.Y,socket.Level));
            var prior=HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory=scope.Factory;
                var action=GameEvent.New("InventoryAction");
                try
                {
                    action.SetParameter("Command","Harvest");
                    action.SetParameter("Actor",player);
                    action.SetParameter("Zone",z);
                    action.SetParameter("Random",new System.Random(65));
                    source.FireEvent(action);
                    Assert.True(action.Handled);
                }
                finally { action.Release(); }
                Assert.Null(z.GetEntityCell(source));
                Assert.AreEqual(capacity==0,socket.Objects.Any(e=>e.BlueprintName=="Bone"));
                Assert.AreEqual(capacity!=0,pack.Objects.Any(e=>e.BlueprintName=="Bone"));
                Assert.True(MovementSystem.TryMove(player,z,1,0));
                Assert.AreSame(socket,z.GetEntityCell(player));
            }
            finally { HarvestablePart.Factory=prior; }
        }

        [TestCase("Overworld.5.17.0")][TestCase("Overworld.18.18.0")]
        [TestCase("Overworld.15.13.0")][TestCase("Overworld.13.14.0")]
        public void NoDunePassAtProtectedOrOtherSites(string id)
        {
            using var scope=new DensityLootTestScope();
            Assert.False(OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id).HasDunePass);
        }
    }
}
