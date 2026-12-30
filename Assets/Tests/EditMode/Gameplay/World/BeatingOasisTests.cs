using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class BeatingOasisTests
    {
        const string Hook="Overworld.1.16.0", Fork="Overworld.9.16.0", Reach="Overworld.14.19.0";
        static readonly string[] Sites={Hook,Fork,Reach};

        static Entity[] Wet(Zone z) => z.GetReadOnlyEntities()
            .Where(e=>BeatingOasis.At(e,z.GetEntityCell(e))).OrderBy(e=>e.GetIntProperty(BeatingOasis.Mark)).ToArray();

        static HashSet<Cell> Flood(Zone zone,Cell origin,HashSet<Cell> water,bool wet)
        {
            var reached=new HashSet<Cell>{origin};
            var pending=new Queue<Cell>();
            pending.Enqueue(origin);
            while(pending.Count!=0)
            {
                var c=pending.Dequeue();
                void Visit(int x,int y)
                {
                    var dest=zone.StepDestination(c,x,y);
                    if(dest==null || dest.Level!=WalkLevel.Ground || dest.BlocksMovement() ||
                        water.Contains(dest)!=wet || !wet && zone.TileState.Get(x,y) is { IsEmpty:false }) return;
                    if(reached.Add(dest)) pending.Enqueue(dest);
                }
                Visit(c.X-1,c.Y);Visit(c.X+1,c.Y);Visit(c.X,c.Y-1);Visit(c.X,c.Y+1);
            }
            return reached;
        }

        [Test]
        public void ExactlyThreeSeparatedBarrensCanHoldAnOasis()
        {
            var found=new List<string>();
            for(int y=0;y<WorldMap.Height;y++)
            for(int x=0;x<WorldMap.Width;x++)
            {
                var id=WorldMap.ToZoneID(x,y);
                if(BeatingOasis.Site(id)==0)continue;
                Assert.True(BeatingCompositionPlan.IsWildernessZone(id));
                Assert.AreEqual(Formation.WindBarrens,FormationSelector.For(BiomeType.Beating,id));
                foreach(var adjacent in found)
                {
                    var at=WorldMap.FromZoneID(adjacent);
                    Assert.GreaterOrEqual(System.Math.Abs(at.x-x)+System.Math.Abs(at.y-y),6);
                }
                found.Add(id);
            }
            CollectionAssert.AreEquivalent(Sites,found);
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        [TestCase(713)][TestCase(42)][TestCase(999)][TestCase(1234)][TestCase(-31)]
        public void EachOasisIsConnectedClearOfTrafficAndLimitedToOnePuddlesSupply(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int volume=scope.Factory.CreateEntity("WaterPuddle").GetPart<LiquidPoolPart>().Volume;
            foreach(string id in Sites)
            {
                var plan=BeatingCompositionPlan.Create(id,world.WorldSeed);
                var zone=world.GetZone(id);
                Assert.IsNull(zone.PendingOasis);
                var wet=Wet(zone);
                var at=WorldMap.FromZoneID(id);
                var who=world.WorldSeed+" "+id;
                if(world.WorldMap.GetPOI(at.x,at.y)!=null || LairStacks.HasSavedColumn(world,id))
                {
                    Assert.IsEmpty(wet,who+" protected site");
                    continue;
                }
                Assert.GreaterOrEqual(wet.Length,12,who);
                var cells=new HashSet<Cell>(wet.Select(e=>zone.GetEntityCell(e)));
                double center=cells.Average(c=>c.X);
                TestContext.WriteLine($"{who} {wet.Length} at {center:F1}, {cells.Average(c=>c.Y):F1}");
                Assert.That(center,Is.InRange(id==Hook?5d:id==Fork?53d:28d,id==Hook?27d:id==Fork?75d:57d),who);
                Assert.AreEqual(volume,wet.Sum(e=>e.GetPart<LiquidPoolPart>().Volume),who);
                Assert.AreEqual(wet.Length,cells.Count,who);
                var plants=wet.Count(e=>e.GetIntProperty(BeatingOasis.Bank) is >=1 and <=3);
                Assert.That(plants,Is.InRange(1,4),who);
                Assert.True(Flood(zone,cells.First(),cells,true).SetEquals(cells),who);
                foreach(var c in cells)
                {
                    Assert.AreEqual(WalkLevel.Ground,c.Level);
                    Assert.IsFalse(c.BlocksMovement() || c.IsFoundation || plan.IsApproach(c.X,c.Y),who+$" {c.X} {c.Y}");
                    Assert.AreEqual(2,c.Objects.Count);
                    Assert.IsTrue(zone.TileState.Get(c.X,c.Y) is { IsEmpty:false });
                    Assert.IsNull(zone.GetCell(c.X,c.Y,WalkLevel.Upper));
                    Assert.IsNull(BeatingWildGround.Bed(c));
                    var sand=c.Objects.Single(e=>e.BlueprintName=="Sand");
                    Assert.AreNotEqual((int)BeatingSurface.Track,sand.GetIntProperty(BeatingPassageBuilder.Surface));
                }
                var low=Flood(zone,zone.GetCell(0,plan.WestY),cells,false);
                foreach(var (x,y) in new[]{(79,plan.EastY),(plan.NorthX,0),(plan.SouthX,24),(plan.FocalX,plan.FocalY)})
                    Assert.True(low.Contains(zone.GetCell(x,y)),who+" dry portal "+x+","+y);
                Assert.IsTrue(cells.Any(c=>low.Contains(zone.GetCell(c.X-1,c.Y)) ||
                    low.Contains(zone.GetCell(c.X+1,c.Y))),who);
            }
        }

        [Test]
        public void ARealFillLeavesAFormerWaterSquareDampAndEndsItsSupply()
        {
            using var scope=new DensityLootTestScope();
            using var liquids=new ShippedLiquidScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Hook);
            world.SetActiveZone(z);
            var source=Wet(z).First();
            var pool=source.GetPart<LiquidPoolPart>();
            int before=pool.Volume;
            var c=z.GetEntityCell(source);
            c.Explored=c.IsVisible=true;
            var actor=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(actor,c.X,c.Y));
            var flask=scope.Factory.CreateEntity("LiquidFlask");
            Assert.True(actor.GetPart<InventoryPart>().AddObject(flask));
            Assert.AreSame(source,BeatingRelief.OasisAt(z,c.X,c.Y));
            string fill=InventorySystem.GetActions(actor,flask).Single(a=>a.Name=="FillLiquid" &&
                a.Command.Split('|')[1]==System.Uri.EscapeDataString(source.ID)).Command;
            Assert.True(InventorySystem.PerformAction(actor,flask,fill,z));
            Assert.AreEqual(0,pool.Volume);
            Assert.AreEqual(before,flask.GetPart<LiquidVesselPart>().Volume);
            Assert.AreEqual("spent oasis shallows",source.GetDisplayName());
            Assert.IsFalse(BeatingOasis.At(source,c));
            Assert.AreSame(source,BeatingRelief.OasisAt(z,c.X,c.Y));
            Assert.IsTrue(FlatPixelStumpMaterialsCatalog.PermanentWater(z.TileState.Get(c.X,c.Y)));
            Assert.IsFalse(InventorySystem.PerformAction(actor,flask,fill,z));
            Assert.AreEqual(before,flask.GetPart<LiquidVesselPart>().Volume);
            c.IsVisible=false;
            Assert.IsNull(BeatingRelief.OasisAt(z,c.X,c.Y));
            c.IsVisible=true;
            Assert.True(z.RemoveEntity(source));
            Assert.IsNull(BeatingRelief.OasisAt(z,c.X,c.Y));
        }

        [Test]
        public void NoOasisArtForHiddenForeignMixedOrUnmarkedWater()
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(Fork);
            world.SetActiveZone(z);
            var source=Wet(z).First();
            var c=z.GetEntityCell(source);
            Entity Read()=>BeatingRelief.OasisAt(z,c.X,c.Y);
            c.IsVisible=true;
            c.Explored=false;
            Assert.IsNull(Read());
            c.Explored=true;
            Assert.AreSame(source,Read());
            var render=source.GetPart<RenderPart>();
            render.Visible=false;
            Assert.IsNull(Read());
            render.Visible=true;
            render.VisualID="changed";
            Assert.IsNull(Read());
            render.VisualID=null;
            int mark=source.GetIntProperty(BeatingOasis.Mark);
            source.SetIntProperty(BeatingOasis.Mark,0);
            Assert.IsNull(Read());
            source.SetIntProperty(BeatingOasis.Mark,mark);
            Assert.AreSame(source,Read());
            z.TileState.WriteCoating(c.X,c.Y,"oil",10);
            Assert.IsNull(Read());
        }

        [TestCase(Hook)][TestCase(Fork)][TestCase(Reach)]
        public void OasesRoundTripWithDepletionAndOldFloorsRemainUnmarked(string id)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone=world.GetZone(id);
            world.SetActiveZone(zone);
            var wet=Wet(zone);
            Assert.IsNotEmpty(wet);
            Assert.True(zone.RemoveEntity(wet[0]));
            wet[1].GetPart<LiquidPoolPart>().Volume=1;
            Assert.AreEqual("oasis water",wet[1].GetDisplayName());
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,0,BeatingCompositionPlan.Create(id,65).WestY));
            using var stream=new MemoryStream();
            GameSessionState.Capture("oasis","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var restored=state.ZoneManager.GetZone(id);
            var after=Wet(restored);
            Assert.AreEqual(wet.Length-1,after.Length);
            Assert.AreEqual(1,after[0].GetPart<LiquidPoolPart>().Volume);
            Assert.AreEqual("oasis water",after[0].GetDisplayName());
            var old=new Zone(id);
            world.SetActiveZone(old);
            Assert.True(old.AddEntity(scope.Factory.CreateEntity("WaterPuddle"),20,10));
            Assert.AreSame(old,world.GetZone(id));
            Assert.IsEmpty(Wet(old));
            Assert.True(BeatingWildGround.Retain(world,id));
        }
    }
}
