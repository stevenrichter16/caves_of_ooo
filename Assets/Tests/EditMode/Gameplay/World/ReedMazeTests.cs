using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class ReedMazeTests
    {
        static readonly (int dx, int dy)[] Directions = { (0,-1), (1,0), (0,1), (-1,0) };

        static IEnumerable<string> Ordinary(OverworldZoneManager manager)
        {
            for (int y=0; y<WorldMap.Height; y++)
            for (int x=0; x<WorldMap.Width; x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if (SoddenCompositionPlan.IsWildernessZone(id) && !SoddenDistrictPlan.IsSupportedZone(id)
                    && manager.WorldMap.GetPOI(x,y)==null && FormationSelector.For(BiomeType.Sodden,id)==Formation.ReedMaze)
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

        [TestCase(13,1,false)] [TestCase(14,2,true)]
        public void ReedMazeOnlyTheLongReachHasAnUnbrokenDiagonal(int wx,int wy,bool open)
        {
            var p=SoddenCompositionPlan.Create(WorldMap.ToZoneID(wx,wy),65);
            bool straight=true;
            for (int x=0; x<Zone.Width; x++)
            {
                int y=(int)System.Math.Round(p.WestY+(p.EastY-p.WestY)*x/(double)(Zone.Width-1));
                if (!p.IsApproach(x,y)) straight=false;
            }
            Assert.AreEqual(open,straight);
        }

        [TestCase(1)] [TestCase(17)] [TestCase(64)] [TestCase(65)] [TestCase(777)]
        public void ReedMazeHasClumpsBreaksAndAnOpenDryWalk(int seed)
        {
            var manager=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            foreach (string id in Ordinary(manager))
            {
                var p=SoddenCompositionPlan.Create(id,seed);
                var label=id+" seed "+seed;
                var path=Reach(40,12,p.IsApproach);
                var dry=Reach(40,12,(x,y)=>!p.IsWet(x,y) && p.ObjectAt(x,y) is not ("DeadTree" or "VineWall"));
                int reeds=0, pools=0, wall=0, wood=0;
                for (int y=0; y<Zone.Height; y++)
                for (int x=0; x<Zone.Width; x++)
                {
                    var bp=p.ObjectAt(x,y);
                    if (p.IsApproach(x,y) && (!path[x,y] || bp!=null || p.IsWet(x,y)))
                        Assert.Fail(label+" broken passage at "+x+","+y);
                    if (bp=="VineWall") { wall++; continue; }
                    if (bp=="DeadTree") { wood++; Assert.True(Directions.Any(d=>dry[x+d.dx,y+d.dy]),label); continue; }
                    if (p.IsWet(x,y))
                    {
                        pools++;
                        if (bp!="MirePool" || Directions.Count(d=>p.IsWet(x+d.dx,y+d.dy))<2)
                            Assert.Fail(label+" isolated mire at "+x+","+y);
                        continue;
                    }
                    if (!dry[x,y]) Assert.Fail(label+" dry pocket at "+x+","+y);
                    if (bp!="Reeds") continue;
                    reeds++;
                    if (!Directions.Any(d=>p.ObjectAt(x+d.dx,y+d.dy)=="Reeds"))
                        Assert.Fail(label+" lone reed at "+x+","+y);
                }
                Assert.That(reeds,Is.InRange(135,550),label);
                Assert.That(pools,Is.InRange(145,610),label);
                Assert.That(wall,Is.InRange(4,16),label);
                Assert.That(wood,Is.InRange(1,3),label);
                foreach (var c in new[]{ (0,p.WestY), (79,p.EastY), (p.NorthX,0), (p.SouthX,24), (p.FocalX,p.FocalY) })
                    Assert.True(path[c.Item1,c.Item2],label);
            }
        }

        [TestCase(1)] [TestCase(17)] [TestCase(64)] [TestCase(65)] [TestCase(777)]
        public void ReedMazePreservesDryApproachesAndCaveMouthsAfterPopulation(int seed)
        {
            var m=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            var broken=new List<string>();
            int zones=0, stairs=0;
            foreach (var id in Ordinary(m))
            {
                zones++;
                var z=m.GetZone(id);
                var p=SoddenCompositionPlan.Create(id,seed);
                var dry=Reach(40,12,(x,y)=>!z.GetCell(x,y).BlocksMovement()
                    && !z.GetCell(x,y).Objects.Any(e=>e.HasPart<LiquidPoolPart>()));
                foreach (var c in new[]{ (0,p.WestY), (79,p.EastY), (p.NorthX,0), (p.SouthX,24), (p.FocalX,p.FocalY) })
                    if (!dry[c.Item1,c.Item2]) broken.Add(id+" gate "+c);
                bool plume=false, sedge=false;
                foreach (var e in z.GetAllEntities())
                {
                    if (e.BlueprintName=="Reeds")
                    {
                        int form=e.GetIntProperty(SoddenCompositionPlan.ReedFormKey);
                        plume|=form==1;
                        sedge|=form==2;
                    }
                    if (e.BlueprintName!="StairsDown") continue;
                    stairs++;
                    var cell=z.GetEntityCell(e);
                    if (!dry[cell.X,cell.Y])
                    {
                        string owners=string.Join(",",cell.Objects.Select(o=>o.BlueprintName));
                        broken.Add(id+" stairs "+cell.X+","+cell.Y+" with "+owners);
                    }
                }
                Assert.True(plume && sedge,id);
            }
            TestContext.WriteLine($"ReedMaze {seed} zones {zones} stairs {stairs}");
            Assert.Greater(stairs,0);
            CollectionAssert.IsEmpty(broken,string.Join(" ",broken));
        }
    }
}
