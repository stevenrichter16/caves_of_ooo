using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public sealed class WaysideTests
    {
        static readonly (int x,int y)[] East={(3,10),(4,11),(4,12),(3,13),(3,14)};

        [Test]
        public void TwoRoutesStayClearOfTheLowGatheringAndAllFourExits()
        {
            using var scope=new DensityLootTestScope();
            var missing=new List<string>();
            int fitted=0,harvests=0,caves=0;
            foreach(int seed in new[]{1,17,64,65,777,1729,729490642})
            {
                scope.Seed(seed);
                var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
                foreach(var (x,y) in East)
                {
                    string id=WorldMap.ToZoneID(x,y);
                    var z=world.GetZone(id);
                    var plan=OverwritCompositionPlan.Create(id,seed);
                    var actors=z.GetReadOnlyEntities().ToArray();
                    var crops=actors.Where(e=>e.HasPart<CropPart>()).ToArray();
                    var fixtures=actors.Where(e=>e.BlueprintName is "OverwritPilgrimBench" or "OverwritWaymarker").ToArray();
                    var down=actors.Where(e=>e.HasPart<StairsDownPart>()).ToArray();
                    var low=Dry(z,z.GetCell(40,12),true);
                    string label=$"{seed} {x},{y}";
                    string At(IEnumerable<Entity> owners)=>string.Join(" ",owners.Select(e=>z.GetEntityPosition(e)));
                    TestContext.WriteLine($"Rim {label} E{plan.EastY} {crops.FirstOrDefault()?.BlueprintName} {At(crops)} seats {At(fixtures)} cave {At(down)}");
                    if(y==12)Assert.AreEqual(3,fixtures.Length,label);
                    foreach(var e in fixtures)
                    {
                        var c=z.GetEntityCell(e);
                        Assert.AreEqual(WalkLevel.Ground,c.Level,label);
                        Assert.AreEqual(plan.ObjectAt(c.X,c.Y),e.BlueprintName,label);
                        for(int dx=-1;dx<=1;dx++)
                        for(int dy=-1;dy<=1;dy++)
                        {
                            var near=z.GetCell(c.X+dx,c.Y+dy);
                            if(near!=c && !fixtures.Any(f=>z.GetEntityCell(f)==near))
                                Assert.True(low.Contains(near) && !near.IsFoundation,label);
                        }
                    }
                    if(z.UpperLayout==null){missing.Add(label);continue;}
                    Assert.True(z.HasWayside && !z.HasSuncut && !z.HasGreenfold && !z.HasGrainBank,label);
                    fitted++;
                    if(crops.Length!=0)harvests++;
                    caves+=down.Length;
                    Assert.True(low.Contains(z.GetCell(plan.NorthX,0)) && low.Contains(z.GetCell(plan.SouthX,24))
                        && low.Contains(z.GetCell(0,plan.WestY)) && low.Contains(z.GetCell(79,plan.EastY)),label);
                    foreach(var exit in down)Assert.True(low.Contains(z.GetEntityCell(exit)),label);
                    var all=Dry(z,z.GetCell(40,12),false);
                    var raised=z.Cells.Cast<Cell>().Where(c=>c.IsFoundation).ToArray();
                    var feet=Feet(z);
                    Assert.AreEqual(2,feet.Length,label);
                    var beds=actors.Where(e=>e.HasPart<CultivatedSoilPart>()).ToArray();
                    TestContext.WriteLine($"Bank {label} {raised.Length} beds {At(beds)} via {string.Join(" ",feet.Select(f=>$"{f.X},{f.Y}"))}");
                    foreach(var c in raised)
                    {
                        Assert.True(plan.IsRim(c.X,c.Y) && c.X<Zone.Width-2 && !plan.IsApproach(c.X,c.Y),label);
                        Assert.True(all.Contains(z.GetCell(c.X,c.Y,WalkLevel.Upper)),label);
                    }
                    foreach(var foot in feet)
                    {
                        z.UpperLayout.TryStair(foot.X,foot.Y,out var top);
                        Assert.True(low.Contains(foot) && low.Contains(z.GetCell(2*foot.X-top.x,2*foot.Y-top.y)),label);
                        Assert.True(all.Contains(z.GetCell(2*top.x-foot.X,2*top.y-foot.Y,WalkLevel.Upper)),label);
                    }
                    Assert.AreEqual(2,beds.Count(e=>z.GetEntityCell(e).Level==WalkLevel.Upper),label);
                    Assert.AreEqual(BiomeCropPlan.ForZone(world,id)==null?0:2,crops.Length,label);
                    if(crops.Length==2)
                    {
                        var pair=z.LevelOf(crops[0]);
                        Assert.AreEqual(pair,z.LevelOf(crops[1]),label);
                        Assert.AreEqual(pair,z.LevelOf(actors.Single(e=>e.HasPart<BiomeCropPatchPart>())),label);
                        Assert.AreEqual(pair==WalkLevel.Ground ? 4 : 2,beds.Length,label);
                    }
                    else Assert.AreEqual(2,beds.Length,label);
                    foreach(var e in beds.Concat(crops))
                    {
                        var c=z.GetEntityCell(e);
                        if(c.Level==WalkLevel.Ground)Assert.True(low.Contains(c) && !c.IsFoundation,label);
                        Assert.True(all.Contains(c) && CultivatedSoilPart.IsCultivated(z,c),label);
                    }
                    Assert.AreSame(z,world.GetZone(id));
                }
            }
            TestContext.WriteLine($"Wayside {fitted}/35 sites, {harvests} wild pairs, {caves} descents");
            Assert.IsEmpty(missing,string.Join(" / ",missing));
        }
    }
}
