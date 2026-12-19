using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GorgeReliefTests
    {
        static MethodInfo Method(string name) => typeof(ZoneRenderer).Assembly
            .GetType("CavesOfOoo.Rendering.PeatWorksRelief",true)
            .GetMethod(name,BindingFlags.NonPublic|BindingFlags.Static);


        [Test]
        public void ShoreOnlyJoinsVisibleWaterAndReopensAfterRemoval()
        {
            using var scope=new DensityLootTestScope();
            var z=new Zone("Overworld.3.1.0");
            int Edges()=>(int)Method("SprayEdges").Invoke(null,new object[]{z,37,8});
            var c=z.GetCell(36,8);
            var water=scope.Factory.CreateEntity("SprayPool");
            Assert.True(z.AddEntity(water,c.X,c.Y));
            c.Explored=true;c.IsVisible=false;
            Assert.AreEqual(15,Edges());
            c.IsVisible=true;
            Assert.AreEqual(7,Edges());
            var frog=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(frog,c.X,c.Y));
            Assert.AreEqual(7,Edges());
            c.IsVisible=false;
            Assert.AreEqual(15,Edges());
            c.IsVisible=true;
            water.GetPart<LiquidPoolPart>().Volume=0;
            Assert.AreEqual(7,Edges(),"The empty pool remains wet.");
            Assert.True(z.RemoveEntity(water));
            Assert.AreEqual(15,Edges());
        }

        [Test]
        public void OnlyLiveFoothillsUseGorgeRelief()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            bool Active(Zone z)=>(bool)Method("Supports").Invoke(null,new object[]{z});
            Assert.True(Active(world.GetZone("Overworld.3.1.0")));
            Assert.False(Active(new Zone("Overworld.3.1.0")));
            Assert.False(Active(world.GetZone("Overworld.2.2.0")));
            Assert.False(Active(world.GetZone("Overworld.3.2.0")));
        }
    }
}
