using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadTrailWearTests
    {
        [TestCase("Overworld.9.9.0","Spread.MeadowPath",1)]
        [TestCase("Overworld.8.9.0","Spread.CroftPath",2)]
        public void FreshFootWearOnlyMarksActualTread(string id,string key,int use)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone(id);
            int found=0;
            foreach(var e in z.GetReadOnlyEntities())
            {
                int wear=e.GetIntProperty("Spread.FootWear");
                if(e.GetIntProperty(key)>0)
                {
                    Assert.AreEqual(use,wear);
                    found++;
                }
                else if(wear!=0)Assert.Fail("wear outside a worn path");
            }
            Assert.Positive(found);
        }
    }

    // Read the finished map, including actors and supplies placed after
    // the path was laid out. No access to the builder's selected waypoints.
    internal static class SpreadFootpathChecks
    {
        internal static void Check(Zone zone,SpreadCompositionPlan plan,HashSet<(int,int)> path,string key)
        {
            var stops=new HashSet<(int,int)>();
            int ends=0,links=0;
            foreach(var (x,y) in path)
            {
                bool north=path.Contains((x,y-1)),east=path.Contains((x+1,y));
                bool south=path.Contains((x,y+1)),west=path.Contains((x-1,y));
                if(east&&south&&path.Contains((x+1,y+1)))Assert.Fail($"{plan.ZoneID} ladder at {x},{y}");
                int mask=(north?1:0)|(east?2:0)|(south?4:0)|(west?8:0);
                if(!zone.GetCell(x,y).Objects.Any(e=>e.BlueprintName=="Grass"&&e.GetIntProperty(key)==mask))
                    Assert.Fail($"{plan.ZoneID} incorrect joins at {x},{y}");
                if(east)links++;
                if(south)links++;
                bool end=mask is 1 or 2 or 4 or 8;
                if(end)ends++;
                bool approach=x==2&&y==plan.WestY||x==Zone.Width-3&&y==plan.EastY;
                if(approach)stops.Add((x,y));
                bool destination=approach;
                for(int v=y-1;v<=y+1;v++)
                for(int u=x-1;u<=x+1;u++)
                {
                    // A field trail may end at the foot of a real flight.
                    // A foundation with goods overhead is not a ground stop.
                    var foot=zone.GetCell(u,v);
                    if((zone.HasBellflower || zone.HasStubble) && !foot.IsFoundation && zone.UpperLayout.TryStair(u,v,out var top))
                    {
                        var landing=zone.StepDestination(foot,top.x,top.y);
                        Assert.AreEqual(WalkLevel.Upper,landing.Level);
                        Assert.AreSame(foot,zone.StepDestination(landing,u,v));
                        stops.Add((u,v));
                        destination=true;
                    }
                    if(!foot.Objects.Any(e=>e.BlueprintName is "Crate" or "Sack" or "StrongBox" or "BerryBush"
                        or "StairsDown" or "RiverShrine" or "HollowStump" or "OverturnedCart" or "Signpost" or "TokenDish"))continue;
                    stops.Add((u,v));
                    destination=true;
                }
                if(end&&!destination)Assert.Fail($"{plan.ZoneID} blind path end at {x},{y}");
            }
            Assert.LessOrEqual(links,path.Count,plan.ZoneID+" extra circuit");
            if(plan.Seed==65&&plan.ZoneID=="Overworld.10.9.0")
            {
                Assert.IsTrue(path.Contains((17,20)),"approach the stump from the grove");
                Assert.IsFalse(path.Contains((61,6)),"avoid curling around the descent");
            }
            if(plan.Seed==65&&plan.ZoneID=="Overworld.9.9.0")
                Assert.AreEqual(2,ends,"no spur to a lone bush");
            Assert.GreaterOrEqual(stops.Count,2,plan.ZoneID+" trail has nowhere to go");
            Assert.LessOrEqual(ends,4,plan.ZoneID+" too many spurs");
        }
    }
}
