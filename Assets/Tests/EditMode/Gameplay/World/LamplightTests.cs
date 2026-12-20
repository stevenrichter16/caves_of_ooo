using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class LamplightTests : FiftyWorldFixture
    {
        const string Mouth="Overworld.12.3.0";

        [Test]
        public void RimFollowsSightAndStairUsesItsOwnFrame()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Mouth);
            world.SetActiveZone(z);
            foreach(var c in z.Cells)c.Explored=c.IsVisible=true;
            var type=typeof(FlatPixelGreyboxCatalog).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief",true);
            const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
            bool Admits()=> (bool)type.GetMethod("IsLampwellMouth",flags).Invoke(null,new object[]{z});
            object Art(Cell c,Entity e)=>type.GetMethod("LampwellBody",flags).Invoke(null,new object[]{z,c.X,c.Y,e});
            Assert.True(Admits());
            var grid=new UnityEngine.GameObject("Lampwell grid",typeof(UnityEngine.Grid));
            try
            {
                using var relief=(System.IDisposable)System.Activator.CreateInstance(type,true);
                type.GetMethod("BeginFog",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(relief,new object[]{z,grid.transform});
            }
            finally { UnityEngine.Object.DestroyImmediate(grid); }
            var stairs=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="StairsDown");
            var frame=Art(z.GetEntityCell(stairs),stairs);
            Assert.NotNull(frame);
            foreach (var lip in z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SinkholeLip"))
            {
                var cell=z.GetEntityCell(lip);
                var actual=Art(cell,lip);
                Assert.NotNull(actual);
                Assert.AreNotEqual(frame,actual);
                cell.IsVisible=false;
                Assert.Null(Art(cell,lip));
                cell.IsVisible=true;
            }
            var left=z.GetCell(33,7);
            var edge=left.Objects.Single(e=>e.BlueprintName=="SinkholeLip");
            var joined=Art(left,edge);
            z.GetCell(34,7).IsVisible=false;
            Assert.AreNotEqual(joined,Art(left,edge));
            edge.GetPart<RenderPart>().RenderString="!";
            Assert.Null(Art(left,edge));
            world.WorldMap.GetPOI(12,3).Name="Another mouth";
            Assert.False(Admits());
        }

        [Test]
        public void PetalsNeverSuppressMixedMatter()
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(Mouth);
            var tile=z.TileState;
            Assert.False(FlatPixelSpreadEnvironmentCatalog.SolePetals(tile.Get(40,12)));
            tile.WriteResidue(40,12,"petals",3);
            Assert.True(FlatPixelSpreadEnvironmentCatalog.SolePetals(tile.Get(40,12)));
            tile.WriteResidue(40,12,"embers",2);
            Assert.False(FlatPixelSpreadEnvironmentCatalog.SolePetals(tile.Get(40,12)));
        }

        const WalkLevel High=WalkLevel.Upper;
        static Cell[] Upper(Zone z)=>z.Cells.Cast<Cell>()
            .Select(c=>z.GetCell(c.X,c.Y,High)).Where(c=>c!=null).ToArray();

        static void ReturnRoutes(Zone z)
        {
            var mouth=z.GetCell(52,12);
            Assert.True(mouth.Objects.Any(e=>e.HasPart<StairsDownPart>()));
            var lower=Dry(z,mouth,true);
            var reachable=Dry(z,mouth,false);
            Assert.True(lower.Contains(z.GetCell(40,12)));
            foreach (var c in Upper(z))
            {
                if (!c.BlocksMovement()) Assert.True(reachable.Contains(c),$"No way back from {c.X},{c.Y}");
                if (!z.GetCell(c.X,c.Y).IsFoundation)
                    Assert.True(lower.Contains(z.GetCell(c.X,c.Y)),"No dry lane under the bridge");
            }
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                Assert.True(lower.Contains(f) && lower.Contains(z.GetCell(2*f.X-a.x,2*f.Y-a.y)));
                Assert.True(reachable.Contains(z.GetCell(a.x,a.y,High)));
            }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void OutfittingBothSidesOfTheApproach(int seed)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var z=w.GetZone(Mouth);
            w.SetActiveZone(z);
            Assert.AreEqual(1,w.GetConnections(Mouth).Count(c=>c.Type=="StairsDown" && c.TargetZoneID=="Overworld.12.3.1"));
            Assert.AreEqual(1,z.GetReadOnlyEntities().Count(e=>e.HasPart<StairsDownPart>()));
            Assert.True(z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SinkholeLip")
                .All(e=>z.GetEntityCell(e).Level==WalkLevel.Ground && !z.GetEntityCell(e).IsFoundation));
            Assert.True(z.HasLampHouse,"No clear fit on seed "+seed);
            var top=Upper(z);
            TestContext.WriteLine($"Route {seed} {top.Length} cells, entries {string.Join(" ",Feet(z).Select(f=>$"{f.X},{f.Y}"))}");
            Assert.GreaterOrEqual(Feet(z).Length,2);
            ReturnRoutes(z);
            var items=top.SelectMany(c=>c.Objects).ToList();
            Assert.True(items.Any(e=>e.BlueprintName=="Torch"));
            Assert.AreEqual(2,items.Count(e=>e.HasPart<DoorPart>()));
            foreach (var name in new[]{"LanternOil","Antidote"})
                Assert.True(items.Any(e=>e.GetPart<ContainerPart>()?.Contents.Any(o=>o.BlueprintName==name)==true));
            var hero=scope.Factory.CreateEntity("Player");
            foreach(var f in Feet(z))
            {
                Assert.True(z.UpperLayout.TryStair(f.X,f.Y,out var a));
                var head=z.GetCell(a.x,a.y,High);
                int dx=a.x-f.X,dy=a.y-f.Y;
                Assert.True(z.AddEntity(hero,f.X,f.Y));
                Assert.True(MovementSystem.TryMove(hero,z,dx,dy));
                Assert.AreSame(head,z.GetEntityCell(hero));
                Assert.False(z.RemoveEntity(z.GetCell(a.x,a.y).Objects[0]));
                var snake=scope.Factory.CreateEntity("SariSnake");
                Assert.True(z.AddEntity(snake,f.X,f.Y));
                Assert.False(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.True(Dry(z,head,false).Contains(z.GetCell(52,12)));
                Assert.True(z.RemoveEntity(snake));
                Assert.True(MovementSystem.TryMove(hero,z,-dx,-dy));
                Assert.AreSame(f,z.GetEntityCell(hero));
                Assert.True(z.RemoveEntity(hero));
                Assert.False(z.AddEntity(scope.Factory.CreateEntity("StoneWall"),f.X-dx,f.Y-dy));
            }
        }

        [Test]
        public void EmptyBarrelEditedWallAndDoorSurviveContinue()
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=w.GetZone(Mouth);
            w.SetActiveZone(z);
            Assert.True(z.HasLampHouse);
            var hero=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(hero,69,7,High));
            var door=z.GetCell(69,8,High).Objects.Single(e=>e.HasPart<DoorPart>()).GetPart<DoorPart>();
            Assert.True(door.TrySetOpen(hero,z,false));
            Assert.True(z.GetCell(69,8,High).BlocksMovement());
            ReturnRoutes(z);
            Assert.True(door.TrySetOpen(hero,z,true));
            var barrel=Upper(z).SelectMany(c=>c.Objects).Single(o=>o.BlueprintName=="WoodenBarrel");
            var fuel=barrel.GetPart<ContainerPart>();
            using var art=new ArchwayArt(z);
            var full=art.Item(barrel);
            Assert.NotNull(full);
            Assert.AreSame(full,art.Item(barrel));
            Assert.True(fuel.RemoveItem(fuel.Contents.Single()));
            Assert.AreNotSame(full,art.Item(barrel));
            DestructionSystem.Destroy(z.GetCell(69,4,High).Objects.Single(e=>e.BlueprintName=="StoneWall"),hero,z,"test");
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("lampwell","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(Mouth);
            Assert.True(back.HasLampHouse);
            Assert.AreSame(back.GetCell(69,7,High),back.GetEntityCell(state.Player));
            Assert.False(back.GetCell(69,4,High).BlocksMovement());
            Assert.AreEqual(0,Upper(back).SelectMany(c=>c.Objects)
                .Single(o=>o.BlueprintName=="WoodenBarrel").GetPart<ContainerPart>().Contents.Count);
            Assert.True(back.RemoveEntity(state.Player));
            ReturnRoutes(back);
            foreach (var f in Feet(back))
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("StoneWall"),f.X,f.Y));
        }
    }
}
