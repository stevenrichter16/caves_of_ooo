using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using CavesOfOoo.Rendering;
using CavesOfOoo.Core.Inventory;

namespace CavesOfOoo.Tests
{
    public sealed class SpreadRiverMeadowTests
    {
        const string Channel="Spread.Reach", Path="Spread.ReedPath", Reed="Spread.Rushes";

        [TestCase("Overworld.8.6.0",85,1)]
        [TestCase("Overworld.11.6.0",98,2)]
        public void SameReedBudgetAndRealFiniteWater(string id,int count,int shape)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone(id);
            var all=z.GetReadOnlyEntities().ToArray();
            Assert.AreEqual(count,all.Count(e=>e.BlueprintName=="Reeds"));
            // The shrine brings four independent reeds with its stamp.
            int grove=4*all.Count(e=>e.BlueprintName=="RiverShrine");
            Assert.AreEqual(count-grove,all.Count(e=>e.GetIntProperty(Reed)==shape));
            Assert.Greater(all.Count(e=>e.GetIntProperty(Channel)==shape),100);
            Assert.Greater(all.Count(e=>e.GetIntProperty(Path)>0),8);
            var source=all.Single(e=>e.BlueprintName=="SpreadDrawPoint");
            Assert.AreEqual(3,source.GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual(2,m.Exploration.DispositionFor(id));
            Assert.AreSame(z,m.GetZone(id));
        }

        [TestCase("Overworld.8.6.0")][TestCase("Overworld.11.6.0")]
        public void UnstockedReachesOfferNoNetCast(string id)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone(id);
            m.SetActiveZone(z);
            var actor=scope.Factory.CreateEntity("Player");
            var net=scope.Factory.CreateEntity("KnotflaxCastNet");
            var pack=actor.GetPart<InventoryPart>();
            pack.MaxWeight=400;
            Assert.True(pack.AddObject(net));
            var banks=z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="Grass"&&z.GetEntityCell(e).Objects.Count==1)
                .Select(z.GetEntityCell).Where(c=>z.TileState.HasCoating(c.X,c.Y-1,"water")
                    ||z.TileState.HasCoating(c.X,c.Y+1,"water")).ToList();
            Assert.IsNotEmpty(banks);
            foreach(var cell in z.Cells)cell.Explored=cell.IsVisible=true;
            foreach(var bank in banks)
            {
                if(z.TileState.Get(bank.X,bank.Y) is { IsEmpty:false })continue;
                var stance=bank.IsFoundation ? z.GetCell(bank.X,bank.Y,WalkLevel.Upper) : bank;
                Assert.NotNull(stance);
                stance.IsVisible=stance.Explored=true;
                Assert.True(z.AddEntity(actor,stance.X,stance.Y,stance.Level));
                var ev=GameEvent.New("GetInventoryActions");
                try
                {
                    var actions=new InventoryActionList();
                    ev.SetParameter("Actions",(object)actions);
                    ev.SetParameter("Actor",(object)actor);
                    ev.SetParameter("Zone",(object)z);
                    net.GetPart<CastNetPart>().HandleEvent(ev);
                    Assert.IsEmpty(actions.Actions);
                }
                finally{ev.Release();z.RemoveEntity(actor);}
            }
        }

        [Test]
        public void DrenchedMagpieKeepsABodyWhileItsStatusIsBlue()
        {
            using var scope=new DensityLootTestScope();
            var bird=scope.Factory.CreateEntity("Magpie");
            var render=bird.GetPart<RenderPart>();
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief",true);
            var method=type.GetMethod("FieldBody",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            object Frame()=>method.Invoke(null,new object[]{bird,40,14});
            Assert.IsNull(Frame(),"Ordinary dry bird uses its approved native sheet");
            Assert.True(bird.ApplyEffect(new WetEffect()));
            Assert.NotNull(Frame());
            render.VisualID="changed-bird";
            Assert.IsNull(Frame());
            render.VisualID=null;
            render.Visible=false;
            Assert.IsNull(Frame());
        }

        [Test]
        public void StonePocketSurvivesDrawingButDoesNotRefill()
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone("Overworld.8.6.0");
            m.SetActiveZone(z);
            foreach(var cell in z.Cells)cell.Explored=cell.IsVisible=true;
            var source=z.GetReadOnlyEntities().Single(e=>e.BlueprintName=="SpreadDrawPoint");
            var (x,y)=z.GetEntityPosition(source);
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief",true);
            var method=type.GetMethod("FieldPool",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            object Frame()=>method.Invoke(null,new object[]{z,x,y,source});
            object full=Frame();
            Assert.NotNull(full);
            source.GetPart<LiquidPoolPart>().Volume=0;
            // Drawing the last three drinks during rain leaves wet
            // ground. The old blue coating glyph obscured the empty bowl.
            z.TileState.WriteCoating(x,y,"water",5);
            object damp=Frame();
            Assert.NotNull(damp);
            Assert.AreNotEqual(full,damp);
            z.TileState.RemoveCoating(x,y,"water");
            Assert.NotNull(Frame());
            Assert.AreNotEqual(damp,Frame());
            Assert.AreNotEqual(full,Frame());
            z.RemoveEntity(source);
            Assert.IsNull(Frame());
        }

        [Test]
        public void OnlyExposedLivingWaterCanJoin()
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=m.GetZone("Overworld.8.6.0");
            m.SetActiveZone(z);
            foreach(var cell in z.Cells)cell.Explored=cell.IsVisible=true;
            var grass=z.GetReadOnlyEntities().First(e=>e.GetIntProperty(Channel)!=0
                &&z.GetEntityCell(e).Objects.Count==1
                &&z.GetCell(z.GetEntityCell(e).X+1,z.GetEntityCell(e).Y).Objects.Any(n=>n.GetIntProperty(Channel)!=0));
            var (x,y)=z.GetEntityPosition(grass);
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksRelief",true);
            var method=type.GetMethod("FieldPool",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
            object Frame(Entity top)=>method.Invoke(null,new object[]{z,x,y,top});
            var joined=Frame(grass);
            Assert.NotNull(joined);
            var east=z.GetCell(x+1,y);
            east.IsVisible=false;
            Assert.AreNotEqual(joined,Frame(grass));
            east.IsVisible=true;
            var actor=scope.Factory.CreateEntity("SariSnake");
            Assert.True(z.AddEntity(actor,x,y));
            Assert.AreEqual(joined,Frame(actor));
            Assert.IsNull(Frame(grass));
            Assert.True(z.RemoveEntity(actor));
            z.TileState.WriteCoating(x,y,"oil",3);
            Assert.IsNull(Frame(grass));
            z.TileState.RemoveCoating(x,y,"oil");
            Assert.AreEqual(joined,Frame(grass));
            z.TileState.RemoveCoating(x,y,"water");
            Assert.IsNull(Frame(grass));
            z.TileState.WriteCoating(x,y,"water",3);
            Assert.IsNull(Frame(grass));
        }

        [TestCase(1)][TestCase(65)][TestCase(817)][TestCase(1729)][TestCase(3391)][TestCase(88041)]
        public void DryBanksAndEscapeRoutes(int seed)
        {
            using var scope=new DensityLootTestScope();
            var m=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int runs=0,sources=0,changed=0;
            foreach(var entry in m.Exploration.Entries)
            {
                string id=entry.ZoneID;
                if(!entry.PlacementEligible||entry.Family is not (SpreadExplorationFamily.None or SpreadExplorationFamily.WateringMargin)
                    ||FormationSelector.For(BiomeType.Spread,id)!=Formation.RiverMeadow
                    ||id is "Overworld.11.9.0" or "Overworld.12.10.0" or "Overworld.11.11.0" or "Overworld.1.6.0")continue;
                var original=SpreadCompositionPlan.Create(id,seed,Formation.RiverMeadow,entry.Topology);
                var z=m.GetZone(id);
                Assert.NotNull(z,id);
                var wet=new HashSet<(int,int)>();
                var path=new HashSet<(int,int)>();
                int reeds=0,water=0,plants=0,shift=0;
                for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)
                {
                    if(original.IsWater(x,y))water++;
                    if(original.ObjectAt(x,y)=="Reeds")plants++;
                }
                foreach(var e in z.GetReadOnlyEntities())
                {
                    var (x,y)=z.GetEntityPosition(e);
                    if(e.GetIntProperty(Channel)!=0)
                    {
                        if(e.BlueprintName!="Grass"||!z.TileState.HasCoating(x,y,"water")||original.IsLawn(x,y)
                            ||original.IsApproach(x,y)||FishPond.PoolAt(z,x,y)!=null)Assert.Fail(id+" wrong water at "+x+","+y);
                        wet.Add((x,y));
                        if(!original.IsWater(x,y))shift++;
                    }
                    if(e.GetIntProperty(Reed)!=0)reeds++;
                    if(e.GetIntProperty(Path)==0)continue;
                    if(e.BlueprintName!="Grass"||z.TileState.Get(x,y) is {IsEmpty:false}||original.IsLawn(x,y))Assert.Fail(id+" wet route");
                    path.Add((x,y));
                }
                Assert.AreEqual(water,wet.Count,id);
                Assert.AreEqual(plants,reeds,id);
                Assert.Greater(path.Count,1,id);
                int ends=0;
                foreach(var (x,y) in path)
                {
                    int degree=(path.Contains((x+1,y))?1:0)+(path.Contains((x-1,y))?1:0)
                        +(path.Contains((x,y+1))?1:0)+(path.Contains((x,y-1))?1:0);
                    Assert.That(degree,Is.InRange(1,2),id+" ladder or extra branch");
                    if(degree!=1)continue;
                    ends++;
                    bool destination=x==2&&y==original.WestY||x==Zone.Width-3&&y==original.EastY;
                    for(int u=x-1;u<=x+1;u++)for(int v=y-1;v<=y+1;v++)
                    {
                        var foot=z.GetCell(u,v);
                        if(z.HasWillowbank && !foot.IsFoundation && z.UpperLayout.TryStair(u,v,out var top))
                        {
                            var landing=z.StepDestination(foot,top.x,top.y);
                            Assert.AreSame(z.GetCell(top.x,top.y,WalkLevel.Upper),landing);
                            Assert.AreSame(foot,z.StepDestination(landing,u,v));
                            destination=true;
                        }
                        destination|=foot.Objects.Any(e=>e.BlueprintName is "SpreadDrawPoint"
                            or "RiverShrine" or "Sack" or "Crate" or "BerryBush" or "HollowStump" or "StrongBox" or "StairsDown");
                    }
                    Assert.True(destination,id+" blind end "+x+","+y);
                }
                Assert.AreEqual(2,ends,id);
                var queue=new Queue<(int,int)>();
                var seen=new HashSet<(int,int)>();
                void Visit(int x,int y)
                {
                    if(path.Contains((x,y))&&seen.Add((x,y)))queue.Enqueue((x,y));
                }
                var first=path.First();Visit(first.Item1,first.Item2);
                while(queue.Count>0)
                {
                    var (x,y)=queue.Dequeue();
                    Visit(x-1,y);Visit(x+1,y);Visit(x,y-1);Visit(x,y+1);
                }
                Assert.AreEqual(path.Count,seen.Count,id);
                foreach(var e in z.GetReadOnlyEntities().Where(e=>e.BlueprintName=="SpreadDrawPoint"))
                {
                    var (x,y)=z.GetEntityPosition(e);
                    Assert.True(wet.Contains((x,y-1))||wet.Contains((x-1,y))||wet.Contains((x+1,y))||wet.Contains((x,y+1)),id);
                    Assert.AreEqual(3,e.GetPart<LiquidPoolPart>().Volume);
                    Assert.AreEqual(2,m.Exploration.DispositionFor(id));
                    sources++;
                }
                if(shift>0)changed++;
                runs++;
            }
            TestContext.WriteLine($"seed {seed} banks {runs} shaped {changed} sources {sources}");
            Assert.Greater(runs,0);
            Assert.AreEqual(runs,changed);
        }

        [TestCase("Overworld.10.10.0",true)][TestCase("Overworld.12.12.0",true)]
        [TestCase("Overworld.1.6.0",true)][TestCase("Overworld.11.13.0",true)]
        [TestCase("Overworld.8.6.0",false)]
        public void LeaveSitesKitchenAndLegacyAlone(string id,bool fresh)
        {
            using var scope=new DensityLootTestScope();
            var z=OverworldZoneManager.CreateDetached(scope.Factory,65,fresh).GetZone(id);
            Assert.False(z.GetReadOnlyEntities().Any(e=>e.GetIntProperty(Channel)!=0
                ||e.GetIntProperty(Path)!=0||e.GetIntProperty(Reed)!=0));
        }
    }
}
