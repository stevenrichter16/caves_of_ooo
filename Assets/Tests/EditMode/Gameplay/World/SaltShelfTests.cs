using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Core.Inventory;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class SaltShelfTests
    {
        const string West="Overworld.15.13.0", Split="Overworld.18.13.0";
        static Entity[] Veins(Zone zone) => zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="PaleSaltVein").ToArray();

        [TestCase(West,26,15,31,13)]
        [TestCase(Split,12,19,65,13)]
        public void RaisesTheActualDepositsWithoutMovingOrMultiplyingThem(string id,int x,int y,int u,int v)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=world.GetZone(id);
            var plan=BeatingCompositionPlan.Create(id,65);
            foreach(var vein in Veins(zone))
            {
                var c=zone.GetEntityCell(vein);
                Assert.AreEqual("PaleSaltVein",plan.ObjectAt(c.X,c.Y));
            }
            Assert.AreEqual(id==West ? 3 : 4,Veins(zone).Length);
            Assert.NotNull(zone.UpperLayout);
            Assert.AreEqual(2,Veins(zone).Count(e=>zone.LevelOf(e)==WalkLevel.Upper));
            foreach(var p in new[]{(x,y),(u,v)})
            {
                var c=zone.GetCell(p.Item1,p.Item2,WalkLevel.Upper);
                Assert.NotNull(c,p.ToString());
                Assert.True(c.Objects.Any(e=>e.HasPart<HarvestablePart>()));
            }
        }

        static readonly (int dx,int dy)[] Steps={(0,1),(0,-1),(1,0),(-1,0)};
        internal static HashSet<Cell> Reach(Zone zone,Cell start,bool levelOnly)
        {
            var reached=new HashSet<Cell>{start};
            var q=new Queue<Cell>();
            q.Enqueue(start);
            while(q.Count!=0)
            {
                var c=q.Dequeue();
                foreach(var d in Steps)
                {
                    var n=zone.StepDestination(c,c.X+d.dx,c.Y+d.dy);
                    if(n==null || levelOnly && n.Level!=c.Level || n.BlocksMovement() || !reached.Add(n)) continue;
                    if(zone.StepDestination(n,c.X,c.Y)!=c) Assert.Fail("No return at "+zone.ZoneID);
                    q.Enqueue(n);
                }
            }
            return reached;
        }

        static void Prove(Zone z,BeatingCompositionPlan site,bool mined)
        {
            string id=z.ZoneID;
            var start=z.GetCell(40,12);
            Assert.False(start.BlocksMovement(),id);
            var low=Reach(z,start,true);
            foreach(var c in new[]{(0,site.WestY),(79,site.EastY),(site.NorthX,0),(site.SouthX,24),(site.FocalX,site.FocalY)})
                Assert.True(low.Contains(z.GetCell(c.Item1,c.Item2)),id);
            foreach(var cave in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(cave)),id);
            var all=Reach(z,start,false);
            var tops=new HashSet<Cell>();
            foreach(var baseCell in z.Cells)
            {
                int x=baseCell.X,y=baseCell.Y;
                var top=z.GetCell(x,y,WalkLevel.Upper);
                if(top==null) continue;
                Assert.True(baseCell.IsFoundation && baseCell.BlocksMovement() && !site.IsApproach(x,y),id);
                if(top.BlocksMovement()) Assert.True(top.Objects.Any(e=>e.BlueprintName=="PaleSaltVein"),id);
                else
                {
                    Assert.True(all.Contains(top),id);
                    tops.Add(top);
                }
            }
            foreach(var vein in Veins(z))
            {
                var c=z.GetEntityCell(vein);
                Assert.AreEqual("PaleSaltVein",site.ObjectAt(c.X,c.Y));
                Assert.True(Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),id);
            }
            int islands=0;
            while(tops.Count>0)
            {
                var part=Reach(z,tops.First(),true);
                tops.ExceptWith(part);
                int flights=0;
                foreach(var c in part)
                    if(z.UpperLayout.TryStair(c.X,c.Y,out var foot))
                    {
                        flights++;
                        Assert.True(low.Contains(z.GetCell(foot.x,foot.y)),id);
                        Assert.True(low.Contains(z.GetCell(2*foot.x-c.X,2*foot.y-c.Y)),id);
                    }
                Assert.AreEqual(2,flights,id);
                Assert.True(mined || Veins(z).Select(z.GetEntityCell).Any(c=>c.Level==WalkLevel.Upper &&
                    Steps.Any(d=>part.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level)))),id+" purposeless shelf");
                islands++;
            }
            Assert.That(islands,Is.InRange(1,2));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void CheckAllOrdinaryPansAfterPopulationAndRemoval(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int eligible=0,installed=0,caves=0,deposits=0,twins=0;
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(id) || world.WorldMap.GetPOI(x,y)!=null ||
                   FormationSelector.For(BiomeType.Beating,id)!=Formation.SaltPan) continue;
                var z=world.GetZone(id);
                ++eligible;
                var planned=BeatingCompositionPlan.Create(id,seed);
                var authored=z.Cells.Cast<Cell>().Where(c=>planned.ObjectAt(c.X,c.Y)=="PaleSaltVein").ToList();
                Assert.That(authored.Count,Is.InRange(2,4),id);
                foreach(var c in authored)
                    if(!Veins(z).Any(e=>z.GetEntityCell(e).X==c.X && z.GetEntityCell(e).Y==c.Y))
                        Assert.Fail(id+" lost salt at "+c.X+","+c.Y+" under "+string.Join(",",c.Objects.Select(e=>e.BlueprintName)));
                Assert.AreEqual(authored.Count,Veins(z).Length,id);
                if(!z.HasSaltShelf) {Assert.Null(z.UpperLayout);continue;}
                installed++;
                var site=planned;
                Prove(z,site,false);
                caves+=z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>());
                if(z.Cells.Cast<Cell>().Count(c=>z.UpperLayout.TryStair(c.X,c.Y,out _) && !c.IsFoundation)==4) ++twins;
                foreach(var e in Veins(z))
                {
                    if(z.LevelOf(e)==WalkLevel.Upper) ++deposits;
                    Assert.True(z.RemoveEntity(e));
                }
                Prove(z,site,true);
            }
            TestContext.WriteLine($"Salt {seed} raised {installed}/{eligible}, split {twins}, veins {deposits}, caves {caves}");
            Assert.Positive(installed);
        }

        [TestCase(0,West)][TestCase(30,West)]
        [TestCase(0,StrandlineTests.Arc)][TestCase(30,StrandlineTests.Tongue)]
        public void RefusalRollbackAndOverflowKeepMineAndProductOnTheirFloor(int capacity,string site)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(site);
            world.SetActiveZone(z);
            var vein=Veins(z).First(e=>z.LevelOf(e)==WalkLevel.Upper);
            var at=z.GetEntityCell(vein);
            var near=Steps.Select(d=>z.GetCell(at.X+d.dx,at.Y+d.dy,at.Level)).First(c=>c!=null && !c.BlocksMovement());
            var actor=scope.Factory.CreateEntity("Player");
            var pack=actor.GetPart<InventoryPart>();
            pack.MaxWeight=capacity;
            Assert.True(z.AddEntity(actor,near.X,near.Y,near.Level));
            var old=HarvestablePart.Factory;
            try
            {
                HarvestablePart.Factory=scope.Factory;
                void Gather(InventoryTransaction tx=null)
                {
                    var action=GameEvent.New("InventoryAction");
                    try
                    {
                        action.SetParameter("Command","Harvest");
                        action.SetParameter("Actor",actor);
                        action.SetParameter("Zone",z);
                        action.SetParameter("Random",new System.Random(65));
                        if(tx!=null) action.SetParameter("InventoryTransaction",tx);
                        vein.FireEvent(action);
                        Assert.True(action.Handled);
                    }
                    finally { action.Release(); }
                }
                var tx=new InventoryTransaction();
                try
                {
                    Gather(tx);
                    Assert.Null(z.GetEntityCell(vein));
                }
                finally { tx.Rollback(); }
                Assert.AreSame(at,z.GetEntityCell(vein));
                Assert.False(pack.Objects.Any(e=>e.BlueprintName=="PaleSalt"));
                Assert.False(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="PaleSalt"));
                Gather();
                Assert.Null(z.GetEntityCell(vein));
                Assert.False(at.BlocksMovement());
                Assert.True(MovementSystem.TryMove(actor,z,at.X-near.X,at.Y-near.Y));
                Assert.AreSame(at,z.GetEntityCell(actor));
                Assert.AreEqual(capacity==0,at.Objects.Any(e=>e.BlueprintName=="PaleSalt"));
                Assert.AreEqual(capacity!=0,pack.Objects.Any(e=>e.BlueprintName=="PaleSalt"));
                Assert.False(z.GetCell(at.X,at.Y).Objects.Any(e=>e.BlueprintName=="PaleSalt"));
                using var stream=new System.IO.MemoryStream();
                GameSessionState.Capture("salt","test",world,null,actor).Save(new SaveWriter(stream));
                stream.Position=0;
                var loaded=GameSessionState.Load(new SaveReader(stream,scope.Factory));
                var back=loaded.ZoneManager.GetZone(site);
                Assert.AreSame(loaded.ZoneManager.ActiveZone,back);
                Assert.True(back.HasSaltShelf);
                Assert.False(back.HasGrainBank || back.HasCopseWalk || back.HasCauseway || back.HasPeatRim);
                var spot=back.GetEntityCell(loaded.Player);
                Assert.AreEqual((at.X,at.Y,at.Level),(spot.X,spot.Y,spot.Level));
                Assert.AreEqual(capacity==0,spot.Objects.Any(e=>e.BlueprintName=="PaleSalt"));
                if(site!=West)
                {
                    Assert.True(back.HasStrandline);
                    Assert.IsEmpty(Veins(back));
                    Assert.True(back.RemoveEntity(loaded.Player));
                    StrandlineTests.Access(back,BeatingCompositionPlan.Create(site,65),false);
                    return;
                }
                Assert.AreEqual(2,Veins(back).Length);
                Assert.AreEqual(1,Veins(back).Count(e=>back.LevelOf(e)==WalkLevel.Upper));
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),spot.X,spot.Y,spot.Level));
                Assert.True(back.RemoveEntity(loaded.Player));
                Prove(back,BeatingCompositionPlan.Create(West,65),false);
            }
            finally { HarvestablePart.Factory=old; }
        }

        [Test]
        public void OccupyingOneStairLeavesARealWayBackAndSunlightStillDriesThePlayer()
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(West);
            var feet=z.Cells.Cast<Cell>().Where(c=>!c.IsFoundation && z.UpperLayout.TryStair(c.X,c.Y,out _)).ToArray();
            Assert.AreEqual(2,feet.Length);
            var c=feet[0];
            z.UpperLayout.TryStair(c.X,c.Y,out var top);
            var player=scope.Factory.CreateEntity("Player");
            Assert.False(z.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),c.X,c.Y));
            Assert.True(z.AddEntity(player,c.X,c.Y));
            Assert.True(MovementSystem.TryMove(player,z,top.x-c.X,top.y-c.Y));
            var above=z.GetEntityCell(player);
            Assert.AreEqual(WalkLevel.Upper,above.Level);
            Assert.True(z.AddEntity(scope.Factory.CreateEntity("SariSnake"),c.X,c.Y));
            Assert.False(MovementSystem.TryMove(player,z,c.X-top.x,c.Y-top.y));
            Assert.True(Reach(z,above,false).Contains(feet[1]));
            BeatingGlareSystem.ResetForTests();
            try
            {
                for(int i=0;i<BeatingGlareSystem.ExposureTurnsPerStack;i++)
                    BeatingGlareSystem.OnPlayerTurnEnd(player,z,WorldClock.BandLengthTicks+50+i);
                Assert.True(player.HasEffect<ParchedEffect>());
            }
            finally { BeatingGlareSystem.ResetForTests(); }
        }

        [TestCase("Overworld.2.19.0")]
        [TestCase("Overworld.19.18.0")]
        [TestCase("Overworld.19.19.0")]
        [TestCase("Overworld.5.17.0")]
        [TestCase("Overworld.13.14.0")]
        public void NamedAndOtherLayoutsDoNotInheritSaltWork(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(id);
            Assert.NotNull(z);
            Assert.False(z.HasSaltShelf);
        }

        [Test]
        public void WalkingBesideAnExposedVeinBelowCannotHarvestIt()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(West);
            var at=z.GetCell(31,13,WalkLevel.Upper);
            var vein=at.Objects.Single(e=>e.BlueprintName=="PaleSaltVein");
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,31,12));
            var old=HarvestablePart.Factory;
            var action=GameEvent.New("InventoryAction");
            try
            {
                HarvestablePart.Factory=scope.Factory;
                action.SetParameter("Command","Harvest");
                action.SetParameter("Actor",player);
                action.SetParameter("Zone",z);
                vein.FireEvent(action);
                Assert.AreSame(at,z.GetEntityCell(vein));
                Assert.False(player.GetPart<InventoryPart>().Objects.Any(e=>e.BlueprintName=="PaleSalt"));
                Assert.False(z.GetReadOnlyEntities().Any(e=>e.BlueprintName=="PaleSalt"));
            }
            finally { action.Release(); HarvestablePart.Factory=old; }
        }
    }
}
