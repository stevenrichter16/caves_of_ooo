using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class SheafgateTests : FiftyWorldFixture
    {
        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Top(Zone z)=>z.Cells.Cast<Cell>().Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        static void Routes(Zone z,SpreadCompositionPlan p)
        {
            var start=z.GetCell(0,p.WestY);
            var low=Dry(z,start,true);
            var both=Dry(z,start,false);
            foreach(var exit in new[]{z.GetCell(79,p.EastY),z.GetCell(p.NorthX,0),z.GetCell(p.SouthX,24),z.GetCell(40,12)})
                Assert.True(low.Contains(exit),z.ZoneID);
            foreach(var o in z.GetReadOnlyEntities().Where(e=>e.HasPart<StairsDownPart>()))
                Assert.True(low.Contains(z.GetEntityCell(o)),z.ZoneID);
            foreach(var c in Top(z))
                if(!c.BlocksMovement())Assert.True(both.Contains(c),$"{z.ZoneID} {c.X},{c.Y}");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                Assert.True(low.Contains(f) && low.Contains(z.GetCell(f.X*2-a.x,f.Y*2-a.y)));
                Assert.True(both.Contains(z.GetCell(a.x,a.y,High)));
            }
            Assert.True(Top(z).SelectMany(c=>c.Objects).Any(e=>e.BlueprintName==(z.HasHoneyBank ? "Beehive" : "Hatchet")));
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void GroundRoutesRemainOpenAcrossCompletePopulations(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int road=0,field=0,yards=0,orchards=0,prior=0,flat=0;
            foreach(var e in world.Exploration.Entries)
            {
                if(e.PlacementEligible!=true || e.Topology==SpreadExplorationTopology.Legacy)continue;
                var form=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(form==Formation.OldRoad && e.Family==SpreadExplorationFamily.RoadSpill)road++;
                else if(form==Formation.Hedgerow && e.Family==SpreadExplorationFamily.None)field++;
                else continue;
                var z=world.GetZone(e.ZoneID);
                if(!z.HasHoneyBank && !z.HasWheelYard)
                {
                    if(z.UpperLayout==null)flat++;
                    else prior++;
                    continue;
                }
                Assert.AreEqual(form==Formation.OldRoad,z.HasWheelYard);
                if(z.HasWheelYard)yards++;else orchards++;
                Routes(z,SpreadCompositionPlan.Create(e.ZoneID,seed,form,e.Topology));
                TestContext.WriteLine($"Route {e.ZoneID} {Top(z).Length} cells {Feet(z).Length} flights");
            }
            TestContext.WriteLine($"Sheafgate {seed} orchards {orchards}/{field} yards {yards}/{road} prior {prior} flat {flat}");
        }

        [Test]
        public void WheelBinShowsActualMaterialAndReusesTheSheet()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(WorldMap.ToZoneID(10,2));
            var bin=z.GetCell(24,5,High).Objects.Single(a=>a.GetIntProperty(Zone.WheelBin)==1);
            var stock=bin.GetPart<ContainerPart>();
            var board=stock.Contents.Single();
            var other=scope.Factory.CreateEntity("LanternOil");
            UnityEngine.Texture2D sheet;
            using(var art=new CavesOfOoo.Rendering.ArchwayArt(z))
            {
                var full=art.Item(bin);
                sheet=full.sprite.texture;
                Assert.True(stock.RemoveItem(board));
                var empty=art.Item(bin);
                Assert.True(stock.AddItem(other));
                var parcel=art.Item(bin);
                Assert.AreNotSame(full,empty);
                Assert.AreNotSame(full,parcel);
                Assert.AreNotSame(empty,parcel);
                Assert.AreSame(sheet,parcel.sprite.texture);
                Assert.True(stock.AddItem(board));
                Assert.AreSame(full,art.Item(bin));
                Assert.True(stock.RemoveItem(board));
                Assert.AreSame(parcel,art.Item(bin));
                Assert.True(stock.RemoveItem(other));
                Assert.AreSame(empty,art.Item(bin));
            }
            Assert.True(sheet==null);
        }

        [TestCase(10,26,6,6)]
        [TestCase(11,24,7,4)]
        public void TwoWayWalkAfterUseAndContinue(int x,int u,int v,int flights)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,2);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            Assert.True(z.HasBridleway,id);
            Assert.AreEqual(x==11,z.HasHoneyBank);
            Assert.AreEqual(x==10,z.HasWheelYard);
            Assert.False(z.HasGrainBank);
            Assert.AreEqual(flights,Feet(z).Length);
            var hero=scope.Factory.CreateEntity("Player");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                var top=z.GetCell(a.x,a.y,High);
                int dx=a.x-f.X,dy=a.y-f.Y;
                Assert.True(z.AddEntity(hero,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(top,z.GetEntityCell(hero));
                Assert.False(z.RemoveEntity(z.GetCell(a.x,a.y).Objects[0]));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(Dry(z,top,false).Contains(z.GetCell(40,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(hero));
                Assert.True(z.RemoveEntity(hero));
            }
            Assert.True(z.AddEntity(hero,u,v,High));
            if(x==11)
            {
                Assert.True(z.GetCell(12,5).Objects.Any(a=>a.BlueprintName=="RiverShrine"));
                Assert.True(z.GetCell(23,3).Objects.Any(a=>a.BlueprintName=="Beehive"));
                Assert.True(z.GetCell(20,5).Objects.Any(a=>a.BlueprintName=="Hedge"));
                var target=z.GetCell(24,6,High);
                var b=z.GetCell(24,6);
                b.Explored=b.IsVisible=target.Explored=target.IsVisible=true;
                var hive=target.Objects.Single(o=>o.BlueprintName=="Beehive");
                var old=HarvestablePart.Factory;
                try
                {
                    HarvestablePart.Factory=scope.Factory;
                    Assert.True(BiomeAffordanceTests.Act(hive,hero,z));
                }
                finally { HarvestablePart.Factory=old; }
                Assert.False(target.Objects.Contains(hive));
            }
            else
            {
                Assert.True(z.GetCell(40,15).Objects.Any(a=>a.BlueprintName=="Crate"));
                Assert.True(z.UpperLayout.TryStair(38,7,out var landing));
                Assert.AreEqual((39,7),landing);
                Assert.True(z.GetCell(42,4,High).Objects.Any(a=>a.BlueprintName=="Bed"));
                Assert.True(z.GetCell(44,4,High).Objects.Any(a=>a.BlueprintName=="Chair"));
                Assert.True(z.GetCell(landing.x,landing.y-1,High).Objects.Any(o=>o.GetPart<ContainerPart>()?.Contents.Any(a=>a.BlueprintName=="Antidote")==true));
                var bin=z.GetCell(24,5,High).Objects.Single(o=>o.GetIntProperty(Zone.WheelBin)==1);
                var stock=bin.GetPart<ContainerPart>();
                Assert.AreEqual("SalvagedTimber",stock.Contents.Single().BlueprintName);
                Assert.True(ShadePart.CoversFromAbove(z,z.GetCell(u,v,High)));
                Assert.AreEqual(3,Top(z).SelectMany(a=>a.Objects).Count(a=>a.HasPart<DoorPart>()));
                var wall=z.GetCell(23,4,High).Objects.Single(o=>o.BlueprintName=="StoneWall");
                DestructionSystem.Destroy(wall,hero,z,"test");
                Assert.False(z.GetCell(23,4,High).BlocksMovement());
                Assert.True(z.GetCell(24,4,High).BlocksMovement());
            }
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("sheafgate","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.True(back.HasBridleway);
            Assert.AreEqual(x==11,back.HasHoneyBank);
            Assert.AreSame(back.GetCell(u,v,High),back.GetEntityCell(state.Player));
            Assert.AreEqual(flights,Feet(back).Length);
            var reachable=Dry(back,back.GetEntityCell(state.Player),false);
            foreach(var f in Feet(back))
            {
                Assert.True(reachable.Contains(f));
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
            }
            if(x==11)Assert.False(back.GetCell(24,6,High).Objects.Any(a=>a.BlueprintName=="Beehive"));
            else
            {
                Assert.False(back.GetCell(23,4,High).BlocksMovement());
                var bin=back.GetCell(24,5,High).Objects.Single(o=>o.GetIntProperty(Zone.WheelBin)==1);
                Assert.AreEqual("SalvagedTimber",bin.GetPart<ContainerPart>().Contents.Single().BlueprintName);
            }
        }
    }
}
