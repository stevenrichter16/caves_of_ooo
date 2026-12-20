using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
using static CavesOfOoo.Tests.GroveRoutes;

namespace CavesOfOoo.Tests
{
    public class HaywaterTests : FiftyWorldFixture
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
        }

        [TestCase(9,52,11)][TestCase(10,76,9)]
        public void RiverStairsUseTheFieldDescentWhileVisible(int map,int x,int y)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z=world.GetZone(WorldMap.ToZoneID(map,3));
            world.SetActiveZone(z);
            var cell=z.GetCell(x,y);
            cell.Explored=cell.IsVisible=true;
            var stair=cell.Objects.Single(o=>o.HasPart<StairsDownPart>());
            using var catalog=new CavesOfOoo.Rendering.FlatPixelGreyboxCatalog();
            Assert.True(catalog.TryResolvePresentation(z,x,y,out var view));
            Assert.AreSame(stair,view.Owner);
            var grid=new UnityEngine.GameObject("River descent");
            try
            {
                using var art=new CavesOfOoo.Rendering.PeatWorksRelief();
                art.BeginFog(z,grid.transform);
                var sprite=view.ForegroundTile.sprite;
                var frame=art.FieldPlant(stair,x,y,sprite);
                Assert.NotNull(frame);
                Assert.AreSame(frame,art.FieldPlant(stair,x,y,sprite));
                stair.GetPart<RenderPart>().Visible=false;
                Assert.IsNull(art.FieldPlant(stair,x,y,sprite));
            }
            finally { UnityEngine.Object.DestroyImmediate(grid); }
        }

        [TestCase(1)][TestCase(17)][TestCase(64)][TestCase(65)][TestCase(777)]
        public void WalkTheFinishedSites(int seed)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            int checkedSites=0, camps=0, timber=0, mills=0, barns=0;
            foreach(var e in world.Exploration.Entries)
            {
                if(!e.PlacementEligible || e.Topology==SpreadExplorationTopology.Legacy)continue;
                var form=FormationSelector.For(BiomeType.Spread,e.ZoneID);
                if(form!=Formation.FieldStrips && form!=Formation.RiverMeadow)continue;
                var z=world.GetZone(e.ZoneID);
                checkedSites++;
                if(z.Haywater==Zone.HaywaterSite.None)continue;
                Routes(z,SpreadCompositionPlan.Create(e.ZoneID,seed,form,e.Topology));
                bool Above(string key)=>Top(z).Any(c=>c.Objects.Any(o=>o.BlueprintName==key));
                bool Below(string key)=>z.Cells.Cast<Cell>().Any(c=>c.Objects.Any(o=>o.BlueprintName==key));
                switch(z.Haywater)
                {
                    case Zone.HaywaterSite.Camp:
                        Assert.True(Below("Campfire") && Below("Bedroll") && Above("WickrushCandle"));
                        camps++;
                        break;
                    case Zone.HaywaterSite.Timber:
                        Assert.True(Below("FallenBeam") && Below("SpreadDrawPoint") && Above("Hatchet"));
                        timber++;
                        break;
                    case Zone.HaywaterSite.Mill:
                        Assert.True(Below("MillStone") && Above("Oven") && Above("BerryBush"));
                        mills++;
                        break;
                    case Zone.HaywaterSite.Barn:
                        Assert.True(Below("CopperPipe") && Above("VillageDoor") && Above("Bed") && Above("Cistern"));
                        barns++;
                        break;
                }
                if(form==Formation.RiverMeadow)
                {
                    Assert.True(z.CanSpill(out _));
                    Assert.AreEqual(6,z.BankPool.GetPart<LiquidPoolPart>().Volume);
                    Assert.True(Top(z).Any(c=>z.TileState.CoatingTurns(c.X,c.Y,"water")==ZoneTileState.Permanent &&
                        !z.GetCell(c.X,c.Y).IsFoundation));
                }
                TestContext.WriteLine($"Route {seed} {z.ZoneID} {z.Haywater} {Top(z).Length} cells {Feet(z).Length} flights");
            }
            TestContext.WriteLine($"Haywater {seed} {checkedSites} checked, camp {camps}, timber {timber}, mill {mills}, barn {barns}");
        }

        [TestCase(8,66,5,2,"Mill")][TestCase(9,11,15,3,"Camp")]
        [TestCase(10,50,17,3,"Timber")][TestCase(11,47,5,4,"Barn")]
        public void ClimbReturnEditAndReload(int x,int u,int v,int flights,string site)
        {
            using var scope=new DensityLootTestScope();
            var w=OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var id=WorldMap.ToZoneID(x,3);
            var z=w.GetZone(id);
            w.SetActiveZone(z);
            Assert.AreEqual(site,z.Haywater.ToString(),id);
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
            if(x==10)
            {
                var beam=z.GetCell(48,16);
                Assert.True(beam.Objects.Any(o=>o.BlueprintName=="FallenBeam"));
                Assert.IsNull(z.GetCell(48,17,High),"Do not project a deck over the working beam.");
                Assert.True(Dry(z,z.GetCell(40,12),true).Contains(z.GetCell(49,16)));
                var axe=z.GetCell(51,16,High).Objects.Single(o=>o.BlueprintName=="Hatchet");
                using var art=new CavesOfOoo.Rendering.ArchwayArt(z);
                var tile=art.Item(axe);
                Assert.NotNull(tile);
                Assert.AreSame(tile,art.Item(axe));
                Assert.AreNotSame(tile,art.Item(scope.Factory.CreateEntity("WovenBasket")));
            }
            Assert.True(z.AddEntity(hero,u,v,High));

            if(x==8)CheckOven(z,hero);
            if(x==11)
            {
                Assert.True(ShadePart.CoversFromAbove(z,z.GetCell(u,v,High)));
                var wall=z.GetCell(45,3,High).Objects.Single(o=>o.BlueprintName=="StoneWall");
                DestructionSystem.Destroy(wall,hero,z,"test");
                Assert.False(z.GetCell(45,3,High).BlocksMovement());
            }
            using var stream=new System.IO.MemoryStream();
            GameSessionState.Capture("haywater","test",w,null,hero).Save(new SaveWriter(stream));
            stream.Position=0;
            var state=GameSessionState.Load(new SaveReader(stream,scope.Factory));
            var back=state.ZoneManager.GetZone(id);
            Assert.AreEqual(site,back.Haywater.ToString());
            if(x==9 || x==10)Assert.True(back.CanSpill(out _));
            Assert.AreSame(back.GetCell(u,v,High),back.GetEntityCell(state.Player));
            Assert.AreEqual(flights,Feet(back).Length);
            var reachable=Dry(back,back.GetEntityCell(state.Player),false);
            foreach(var f in Feet(back))
            {
                Assert.True(reachable.Contains(f));
                Assert.False(back.AddEntity(scope.Factory.CreateEntity("SandstoneWall"),f.X,f.Y));
            }

            if(x==8)CheckOven(back,state.Player);
            if(x==11)Assert.False(back.GetCell(45,3,High).BlocksMovement());
        }

        static void CheckOven(Zone z,Entity hero)
        {
            var cell=z.GetCell(66,4,High);
            cell.Explored=cell.IsVisible=true;
            var oven=cell.Objects.Single(o=>o.BlueprintName=="Oven");
            Assert.False(oven.GetPart<CampfirePart>().AllowRest);
            Assert.True(CookingService.StationsBeside(hero,z).Contains(oven));
            using var art=new CavesOfOoo.Rendering.ArchwayArt(z);
            Assert.AreSame(UnityEngine.Resources.Load<UnityEngine.Texture2D>(
                CavesOfOoo.Rendering.FlatPixelEastKitchenCatalog.ResourcePath),art.Item(oven).sprite.texture);
        }
    }
}
