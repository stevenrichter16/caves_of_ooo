using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.SoddenDryRoutes;

namespace CavesOfOoo.Tests
{
    public class PeatCutsTests
    {
        [TestCase(1)] [TestCase(17)] [TestCase(64)] [TestCase(65)] [TestCase(777)]
        public void PeatCutsPreservesDryApproachesAndCaveMouthsAfterPopulation(int seed)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            var broken=new List<string>();
            int zones=0, stairs=0;
            foreach (var id in Ordinary(m,Formation.PeatCuts))
            {
                zones++;
                var z=m.GetZone(id);
                var p=SoddenCompositionPlan.Create(id,seed);
                bool Dry(int x,int y)=>!z.GetCell(x,y).BlocksMovement()
                    && !z.GetCell(x,y).Objects.Any(e=>e.HasPart<LiquidPoolPart>());
                var dry=Reach(40,12,Dry);
                var outside=Reach(40,12,(x,y)=>Dry(x,y) && p.ObjectAt(x,y)!="Duckboard");
                foreach (var c in new[]{ (0,p.WestY), (79,p.EastY), (p.NorthX,0), (p.SouthX,24), (p.FocalX,p.FocalY) })
                    if (!outside[c.Item1,c.Item2]) broken.Add(id+" gate "+c);
                var boards=new List<(int x,int y)>();
                var stock=new List<Cell>();
                foreach (var e in z.GetAllEntities())
                {
                    if (e.BlueprintName=="Duckboard")
                    {
                        var at=z.GetEntityCell(e);
                        boards.Add((at.X,at.Y));
                    }
                    if (e.BlueprintName=="WovenBasket" && e.GetPart<ContainerPart>().Contents.Any(
                        item=>item.BlueprintName=="SalvagedTimber" && item.GetPart<PhysicsPart>().InInventory==e))
                        stock.Add(z.GetEntityCell(e));
                    if (e.BlueprintName!="StairsDown") continue;
                    stairs++;
                    var cell=z.GetEntityCell(e);
                    if (!outside[cell.X,cell.Y])
                    {
                        string owners=string.Join(",",cell.Objects.Select(o=>o.BlueprintName));
                        broken.Add(id+" stairs "+cell.X+","+cell.Y+" with "+owners);
                    }
                }
                if (!stock.Any(b=>outside[b.X,b.Y] && boards.Any(c=>System.Math.Abs(c.x-b.X)+System.Math.Abs(c.y-b.Y)==1)))
                    broken.Add(id+" no stocked landing");
                if (boards.Count<4 || boards.Count>8 || boards.Any(c=>!dry[c.x,c.y])) broken.Add(id+" crossing");
            }
            TestContext.WriteLine($"PeatCuts {seed} zones {zones} stairs {stairs}");
            Assert.Greater(stairs,0);
            CollectionAssert.IsEmpty(broken,string.Join(" ",broken));
        }

        [TestCase(19,1,true)] [TestCase(16,2,false)]
        public void PeatCutsMatchTheTwoDifferentWorkingFaces(int wx,int wy,bool broad)
        {
            var p=SoddenCompositionPlan.Create(WorldMap.ToZoneID(wx,wy),65);
            int longest=0;
            for (int y=0;y<Zone.Height;y++)
            {
                int run=0;
                for (int x=0;x<Zone.Width;x++)
                {
                    run=p.ObjectAt(x,y)=="PeatBank" ? run+1 : 0;
                    longest=System.Math.Max(longest,run);
                }
            }
            Assert.AreEqual(broad,longest>=24);
        }

        [TestCase(1)] [TestCase(17)] [TestCase(64)] [TestCase(65)] [TestCase(777)]
        public void PeatCutsHaveASecondWayHome(int seed)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            foreach (var id in Ordinary(m,Formation.PeatCuts))
            {
                var p=SoddenCompositionPlan.Create(id,seed);
                var approach=Reach(40,12,p.IsApproach);
                var land=Reach(40,12,(x,y)=>!p.IsWet(x,y) && p.ObjectAt(x,y) is not ("PeatBank" or "DeadTree" or "Duckboard"));
                int stems=0, crossings=0, water=0, timber=0;
                for (int y=0;y<Zone.Height;y++)
                for (int x=0;x<Zone.Width;x++)
                {
                    string bp=p.ObjectAt(x,y);
                    if (p.IsApproach(x,y) && (!approach[x,y] || bp is not (null or "Duckboard")))
                        Assert.Fail(id+" obstructed route "+x+","+y);
                    if (p.IsWet(x,y))
                    {
                        water++;
                        if (bp!="MirePool" || Directions.Count(d=>p.IsWet(x+d.dx,y+d.dy))<2)
                            Assert.Fail(id+" isolated water "+x+","+y);
                        continue;
                    }
                    if (bp=="Duckboard")
                    {
                        Assert.True(approach[x,y],id);
                        if (p.IsWet(x-1,y) && p.IsWet(x+1,y)) crossings++;
                        continue;
                    }
                    if (bp=="PeatBank") continue;
                    if (bp=="DeadTree")
                    {
                        timber++;
                        Assert.False(p.IsWet(x,y-1) || p.IsWet(x,y-2),id+" clipped crown");
                        Assert.True(Directions.Any(d=>land[x+d.dx,y+d.dy]),id);
                        continue;
                    }
                    if (!land[x,y]) Assert.Fail(id+" trapped land "+x+","+y);
                    if (bp!="Reeds") continue;
                    stems++;
                    if (!Directions.Any(d=>p.ObjectAt(x+d.dx,y+d.dy)=="Reeds")) Assert.Fail(id+" lone rush");
                }
                Assert.That(crossings,Is.GreaterThanOrEqualTo(3),id);
                Assert.That(timber,Is.GreaterThan(0),id);
                Assert.That(stems,Is.InRange(18,240),id);
                Assert.That(water,Is.InRange(140,540),id);
                foreach (var c in new[]{(0,p.WestY),(79,p.EastY),(p.NorthX,0),(p.SouthX,24),(p.FocalX,p.FocalY)})
                    Assert.True(approach[c.Item1,c.Item2] && land[c.Item1,c.Item2],id);
            }
        }
    }
}
