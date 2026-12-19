using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class OpenMireTests
    {
        static readonly (int dx, int dy)[] Directions = { (0,-1), (1,0), (0,1), (-1,0) };

        static IEnumerable<string> Ordinary(OverworldZoneManager manager)
        {
            for (int y=0; y<WorldMap.Height; y++)
            for (int x=0; x<WorldMap.Width; x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if (SoddenCompositionPlan.IsWildernessZone(id) && !SoddenDistrictPlan.IsSupportedZone(id)
                    && manager.WorldMap.GetPOI(x,y)==null && FormationSelector.For(BiomeType.Sodden,id)==Formation.OpenMire)
                    yield return id;
            }
        }

        // Flood passable land, independently of the builder's pockets check (which allows wading).
        static bool[,] Reach(int x, int y, System.Func<int,int,bool> pass)
        {
            var seen=new bool[Zone.Width,Zone.Height];
            var queue=new Queue<(int x,int y)>();
            if (pass(x,y)) { seen[x,y]=true; queue.Enqueue((x,y)); }
            while (queue.Count>0)
            {
                var c=queue.Dequeue();
                foreach (var d in Directions)
                {
                    int nx=c.x+d.dx, ny=c.y+d.dy;
                    if (nx<0 || ny<0 || nx>=Zone.Width || ny>=Zone.Height || seen[nx,ny] || !pass(nx,ny)) continue;
                    seen[nx,ny]=true;
                    queue.Enqueue((nx,ny));
                }
            }
            return seen;
        }

        [TestCase(1)] [TestCase(17)] [TestCase(64)] [TestCase(65)] [TestCase(777)]
        public void OrdinaryMiresHaveOneReachableCutAndConnectedReedClumps(int seed)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            int count=0;
            foreach (string id in Ordinary(m))
            {
                count++;
                var p=SoddenCompositionPlan.Create(id,seed);
                var dry=Reach(p.FocalX,p.FocalY,(x,y)=>!p.IsWet(x,y) && p.ObjectAt(x,y)!="PeatBank");
                var path=Reach(p.FocalX,p.FocalY,p.IsApproach);
                var label=id+" seed "+seed;
                int pools=0, reeds=0, bank=0, bx=0, by=0;
                for (int y=0; y<Zone.Height; y++)
                for (int x=0; x<Zone.Width; x++)
                {
                    string bp=p.ObjectAt(x,y);
                    if (p.IsApproach(x,y) && (!dry[x,y] || bp!=null || !path[x,y]))
                        Assert.Fail(label+" broken crossing at "+x+","+y);
                    if (p.IsWet(x,y))
                    {
                        pools++;
                        if (bp!="MirePool" || Directions.Count(d=>p.IsWet(x+d.dx,y+d.dy))<2)
                            Assert.Fail(label+" stray mire at "+x+","+y);
                    }
                    else if (bp=="PeatBank") { bank++; bx=x; by=y; }
                    else
                    {
                        if (!dry[x,y]) Assert.Fail(label+" isolated grass at "+x+","+y);
                        if (bp!="Reeds") continue;
                        reeds++;
                        Assert.IsTrue(Directions.Any(d=>p.ObjectAt(x+d.dx,y+d.dy)=="Reeds"),label);
                        Assert.IsTrue(Directions.Any(d=>p.IsWet(x+d.dx,y+d.dy)),label);
                    }
                }
                Assert.That(bank,Is.InRange(5,11),label);
                Assert.AreEqual(bank,Reach(bx,by,(x,y)=>p.ObjectAt(x,y)=="PeatBank").Cast<bool>().Count(v=>v),label);
                Assert.That(pools,Is.InRange(400,1050),label);
                Assert.That(reeds,Is.InRange(12,85),label);
                foreach (var c in new[]{ (0,p.WestY), (79,p.EastY), (p.NorthX,0), (p.SouthX,24), (40,12) })
                    Assert.True(path[c.Item1,c.Item2],label);
            }
            Assert.Greater(count,0);
            TestContext.WriteLine("ordinary OpenMire "+seed+" = "+count);
        }

        [TestCase(1)] [TestCase(17)] [TestCase(64)] [TestCase(65)] [TestCase(777)]
        public void CaveMouthsStayOnDryGrassAfterPopulation(int seed)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            var broken=new List<string>();
            int stairs=0;
            foreach (var id in Ordinary(m))
            {
                var zone=m.GetZone(id);
                var dry=Reach(40,12,(x,y)=>!zone.GetCell(x,y).BlocksMovement()
                    && !zone.GetCell(x,y).Objects.Any(e=>e.HasPart<LiquidPoolPart>()));
                foreach (var stair in zone.GetAllEntities().Where(e=>e.BlueprintName=="StairsDown"))
                {
                    stairs++;
                    var cell=zone.GetEntityCell(stair);
                    if (!dry[cell.X,cell.Y]) broken.Add(id+" at "+cell.X+","+cell.Y);
                }
            }
            TestContext.WriteLine("stairs "+seed+" = "+stairs);
            Assert.Greater(stairs,0);
            CollectionAssert.IsEmpty(broken,"inaccessible stairs "+string.Join(" ",broken));
        }

        [TestCase(14, false)] [TestCase(17, true)]
        public void OnlyTheForkReservesASecondCrossingAroundTheLanding(int wx,bool outer)
        {
            var p=SoddenCompositionPlan.Create(WorldMap.ToZoneID(wx,3),65);
            var detour=Reach(0,p.WestY,(x,y)=>p.IsApproach(x,y)
                && (System.Math.Abs(x-p.FocalX)>5 || System.Math.Abs(y-p.FocalY)>4));
            Assert.AreEqual(outer,detour[79,p.EastY]);
        }

        [TestCase(14,3)] [TestCase(17,3)]
        public void FullPipelineLeavesTheDryWalkAndWorkingFaceIntact(int wx,int wy)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),65);
            var id=WorldMap.ToZoneID(wx,wy);
            CollectionAssert.Contains(Ordinary(m),id);
            var p=SoddenCompositionPlan.Create(id,65);
            var z=m.GetZone(id);
            var dry=Reach(40,12,(x,y)=>!z.GetCell(x,y).BlocksMovement()
                && !z.GetCell(x,y).Objects.Any(e=>e.HasPart<LiquidPoolPart>()));
            foreach (var c in new[]{ (0,p.WestY), (79,p.EastY), (p.NorthX,0), (p.SouthX,24), (p.FocalX,p.FocalY) })
                Assert.True(dry[c.Item1,c.Item2],id);
            var bank=z.GetAllEntities().Where(e=>e.BlueprintName=="PeatBank").ToArray();
            Assert.GreaterOrEqual(bank.Length,5);
            Assert.True(bank.All(e=>z.GetEntityCell(e).BlocksMovement()));
            Assert.True(bank.Any(e=>{
                var c=z.GetEntityCell(e);
                return Directions.Any(d=>dry[c.X+d.dx,c.Y+d.dy]);
            }));
        }
    }
}
