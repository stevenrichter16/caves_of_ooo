using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Sand",BeatingSurface.Sand,"Sand")]
        [TestCase("Sand",BeatingSurface.Track,"PackedTrail")]
        [TestCase("Sand",BeatingSurface.Clay,"DryClay")]
        [TestCase("Sand",BeatingSurface.Shingle,"Shingle")]
        [TestCase("Sand",BeatingSurface.Chalk,"SaltFlat")]
        [TestCase("RoadStone",BeatingSurface.Sand,"Paving")]
        [TestCase("SandstoneFloor",BeatingSurface.Sand,"Court")]
        public void OuterFlatsGroundKeepsItsOwnIdentityAcrossSightAndSave(string bp,BeatingSurface finish,string expected)
        {
            zone=Attach(Lens);
            var e=Add(bp);
            e.SetIntProperty(BeatingPassageBuilder.Surface,(int)finish);
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            string Material()=>((System.Array)field.GetValue(zone)).GetValue(Y*Zone.Width+X).ToString();
            using(var p=new Paint(world,zone))
            {
                p.Step();
                var tile=p.GroundAt(X,Y);
                Assert.True(DryArt(tile));
                Assert.AreEqual(expected,Material(),"material in sight");
                zone.GetCell(X,Y).IsVisible=false;
                Assert.True(zone.RemoveEntity(e));
                Add("Sand",X,Y);
                p.Dirty(X,Y);p.Step();
                Assert.AreEqual(expected,Material(),"unobserved destruction");
                var relief=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
                var frame=relief.GetType().GetMethod("MemoryFrame",I);
                var cells=(System.Array)field.GetValue(zone);
                int id=(int)frame.Invoke(relief,new object[]{cells.GetValue(Y*Zone.Width+X),X,Y,0});
                Assert.AreSame(tile,((UnityEngine.Tilemaps.Tile[])Read(relief,"tiles"))[id]);
            }
            var map=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            var copy=(Entity)map.GetMethod("BindForSave",Static).Invoke(null,new object[]{manager,null});
            field.SetValue(zone,null);
            map.GetMethod("Restore",Static).Invoke(null,new object[]{manager,copy});
            Assert.AreEqual(expected,Material(),"restored");
            zone.GetCell(X,Y).IsVisible=true;
            using var again=new Paint(world,zone);
            again.Step();
            Assert.AreEqual("Sand",Material(),"updated on return");
        }

        [TestCase(OverworldZoneManager.AbandonedCounterZoneA,65)]
        [TestCase(OverworldZoneManager.AbandonedCounterZoneA,160)]
        [TestCase(OverworldZoneManager.AbandonedCounterZoneB,65)]
        [TestCase(OverworldZoneManager.AbandonedCounterZoneB,160)]
        public void OuterFlatsFormerPostsUseSandAndWeatheredStone(string id,int seed)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=manager.GetZone(id);manager.SetActiveZone(zone);Reveal(zone);
            int version=zone.EntityVersion;
            using var p=new Paint(world,zone);p.Step();
            var missing=new Dictionary<string,int>();
            void Note(string name)=>missing[name]=missing.TryGetValue(name,out int count)?count+1:1;
            var stamped=new List<string>();
            foreach(var e in zone.GetReadOnlyEntities())
            {
                var cell=zone.GetEntityCell(e);
                int x=cell.X,y=cell.Y;
                if(e.GetProperty("SecondExploration.Stamp")=="AbandonedCounter")
                    stamped.Add($"{e.BlueprintName} at {x},{y}");
                if(cell.GetTopVisibleObject()!=e)continue;
                if(e.BlueprintName is "Sand" or "SaltCrust" or "Floor" && p.At(x,y))Note("glyph "+e.BlueprintName);
                if(!DryArt(p.GroundAt(x,y)))Note("under "+e.BlueprintName);
                if(e.BlueprintName is "SandstoneWall" or "Bones" or "Rock" or "DryBrush" or "PaleSaltVein" or "Saltbriar" or "DuneCrest" or "BrinePool" or "StoneWall"
                    or "Cactus" or "CounterStoreChest" or "FrontierClothScreen" or "TentWall" or "TarSeep")
                    if(!DryArt(p.At(x,y)))Note(e.BlueprintName);
            }
            var census=zone.GetReadOnlyEntities().GroupBy(e=>e.BlueprintName).Select(g=>$"{g.Key} {g.Count()}");
            TestContext.Out.WriteLine(id+" / "+string.Join(", ",census)+" / "+string.Join(", ",stamped));
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.IsNotEmpty(stamped);
            Assert.False(BeatingCompositionPlan.IsWildernessZone(id));
            Assert.IsEmpty(missing,string.Join(", ",missing.Select(k=>k.Key+" "+k.Value)));
        }
        [Test] public void OuterFlatsRuinUsesTheSurvivingStoneAndForgetsUnseenDamage()
        {
            zone=Attach(OverworldZoneManager.AbandonedCounterZoneB);
            for(int i=0;i<3;i++)Add("Sand",X+i,Y);
            var wall=Add("SandstoneWall");
            var next=Add("SandstoneWall",X+1,Y);
            using var p=new Paint(world,zone);
            p.Step();
            var plain=p.At(X,Y);
            Assert.True(DryArt(plain));
            wall.Properties["SecondExploration.Stamp"]="AbandonedCounter";
            p.Dirty(X,Y);p.Step();
            var trim=p.At(X,Y);
            Assert.True(DryArt(trim));
            Assert.AreNotSame(plain,trim);
            zone.GetCell(X+1,Y).IsVisible=false;
            p.Dirty(X+1,Y);p.Step();
            var end=p.At(X,Y);
            Assert.AreNotSame(trim,end);
            zone.RemoveEntity(next);
            p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(end,p.At(X,Y));
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            string Material(int i)=>((System.Array)field.GetValue(zone)).GetValue(Y*Zone.Width+X+i).ToString();
            Assert.AreEqual("DesertWall",Material(1));
            zone.GetCell(X+1,Y).IsVisible=true;
            p.Dirty(X+1,Y);p.Step();
            Assert.AreEqual("Sand",Material(1));
            Assert.AreSame(end,p.At(X,Y));
            wall.GetPart<RenderPart>().VisualVariant="something-else";
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)));
            Assert.AreEqual("Unknown",Material(0),"custom art cannot be inferred as wall or floor");
        }

        [Test] public void OuterFlatsLockAndClothReflectStateOnlyWhenPresent()
        {
            zone=Attach(OverworldZoneManager.AbandonedCounterZoneA);
            Add("Sand");Add("Sand",X+1,Y);
            var chest=Add("CounterStoreChest");
            var hero=Add("Player",X-1,Y);
            var key=content.Factory.CreateEntity("CounterStoreKey");
            hero.GetPart<InventoryPart>().AddObject(key);
            var rag=Add("FrontierClothScreen",X+1,Y);
            Texture2D page;
            using(var p=new Paint(world,zone))
            {
                p.Step();
                var locked=p.At(X,Y);
                var screen=p.At(X+1,Y);
                Assert.True(DryArt(locked));Assert.True(DryArt(screen));
                page=locked.sprite.texture;
                Assert.AreSame(page,screen.sprite.texture);
                var relief=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
                Assert.IsNull(Read(relief,"frontier"));
                Assert.IsNull(Read(relief,"crossings"));
                Assert.IsNull(Read(relief,"encampments"));
                var unlock=GameEvent.New("AttemptUnlock");
                unlock.SetParameter("Actor",(object)hero);
                unlock.SetParameter("Zone",(object)zone);
                chest.FireEventAndRelease(unlock);
                Assert.False(chest.GetPart<ContainerPart>().IsLocked,"key must actually work");
                p.Step();
                Assert.AreNotSame(locked,p.At(X,Y));
                Assert.AreSame(page,p.At(X,Y).sprite.texture);
                Assert.AreSame(screen,p.At(X+1,Y));
                zone.RemoveEntity(rag);
                p.Dirty(X+1,Y);p.Step();
                Assert.IsNull(p.At(X+1,Y));
                Assert.True(DryArt(p.GroundAt(X+1,Y)));
                zone=Attach(OverworldZoneManager.AbandonedCounterZoneB);
                Add("Sand");Add("Cactus");
                p.Renderer.SetZone(zone);p.Step();
                Assert.AreSame(page,p.At(X,Y).sprite.texture);
            }
            Assert.False(page);
        }
        [Test] public void OuterFlatsRimFollowsRainAndCollectionWithoutMarkingOrdinarySaltOrMemory()
        {
            var prior=TurnManager.Active;
            try
            {
                zone=manager.GetZone(Lens);manager.SetActiveZone(zone);Reveal(zone);
                var rim=zone.GetReadOnlyEntitiesWithPart<BrineRimStockPart>().Single();
                var stock=rim.GetPart<BrineRimStockPart>();
                var cell=zone.GetEntityCell(rim);
                int x=cell.X,y=cell.Y;
                using var p=new Paint(world,zone);
                var clock=new TurnManager();
                var ticks=typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock,1798);
                p.Step();
                Assert.True(stock.IsWorkable(zone),$"tick {WorldClock.CurrentTick} active {manager.ActiveZone==zone} seed {manager.WorldSeed}");
                var dry=p.At(x,y);
                Assert.True(DryArt(dry),"ready flake");
                Assert.True(DryArt(p.GroundAt(x,y)));
                var field=typeof(Zone).GetField("LastSeenTerrain",I);
                string Material()=>((System.Array)field.GetValue(zone)).GetValue(y*Zone.Width+x).ToString();
                Assert.AreEqual("SaltPlate",Material());
                EnvironmentSpriteRenderer.Perf.Reset();
                ticks.SetValue(clock,1799);p.Step();
                Assert.Zero(EnvironmentSpriteRenderer.Perf.CellsResolved,"one quiet tick in the same light and weather");
                ticks.SetValue(clock,2390);p.Step();
                Assert.False(stock.IsWorkable(zone));
                var wet=p.At(x,y);
                Assert.True(DryArt(wet));Assert.AreNotSame(dry,wet);
                ticks.SetValue(clock,2400);p.Step();
                Assert.True(stock.IsWorkable(zone));
                Assert.AreSame(dry,p.At(x,y));
                cell.IsVisible=false;p.Dirty(x,y);p.Step();
                Assert.AreNotSame(dry,p.At(x,y));
                stock.Spent=true;p.Dirty(x,y);p.Step();
                Assert.AreEqual("SaltPlate",Material());
                Assert.False(DryArt(p.At(x,y)));
                cell.IsVisible=true;p.Dirty(x,y);p.Step();
                var scrape=p.At(x,y);
                Assert.True(DryArt(scrape));Assert.AreNotSame(dry,scrape);Assert.AreNotSame(wet,scrape);
                Assert.AreEqual("SaltPlate",Material());
                var atop=Add("Player",x,y);p.Dirty(x,y);p.Step();
                Assert.AreNotSame(scrape,p.At(x,y));
                zone.RemoveEntity(atop);p.Dirty(x,y);p.Step();
                Assert.AreSame(scrape,p.At(x,y));
                zone.RemoveEntity(rim);Add("SaltCrust",x,y);p.Dirty(x,y);p.Step();
                Assert.IsNull(p.At(x,y));
            }
            finally{typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior);}
        }
        [Test] public void OuterFlatsIdleAndOneRemovalStayLocalAndPersistOnlyTerrain()
        {
            zone=Attach(OverworldZoneManager.AbandonedCounterZoneA);
            for(int i=0;i<4;i++)Add("Sand",X+i,Y);
            var rag=Add("FrontierClothScreen");
            Add("CounterStoreChest",X+1,Y);
            Add("SandstoneWall",X+2,Y);
            Add("StoneWall",X+3,Y);
            using(var p=new Paint(world,zone))
            {
                p.Step();
                EnvironmentSpriteRenderer.Perf.Reset();
                for(int i=0;i<20;i++)p.Step();
                Assert.Zero(EnvironmentSpriteRenderer.Perf.CellsResolved);
                Assert.Zero(EnvironmentSpriteRenderer.Perf.FogUploads);
                Assert.True(zone.RemoveEntity(rag));p.Dirty(X,Y);p.Step();
                Assert.IsNull(p.At(X,Y));
                long cells=EnvironmentSpriteRenderer.Perf.CellsResolved;
                Assert.Greater(cells,0);
                Assert.Less(cells,32);
                Assert.Zero(EnvironmentSpriteRenderer.Perf.FullPasses);
                Assert.Zero(EnvironmentSpriteRenderer.Perf.FogUploads);
                TestContext.Out.WriteLine($"screen removal cells {cells}, writes {EnvironmentSpriteRenderer.Perf.TilemapWrites}");
            }
            var map=typeof(Zone).Assembly.GetType("CavesOfOoo.Core.PeatWorksMap");
            var copy=(Entity)map.GetMethod("BindForSave",Static).Invoke(null,new object[]{manager,null});
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            field.SetValue(zone,null);
            map.GetMethod("Restore",Static).Invoke(null,new object[]{manager,copy});
            string Material(int i)=>((System.Array)field.GetValue(zone)).GetValue(Y*Zone.Width+X+i).ToString();
            Assert.AreEqual("Sand",Material(0));Assert.AreEqual("Sand",Material(1));
            Assert.AreEqual("DesertWall",Material(2));Assert.AreEqual("RuinStone",Material(3));
        }
    }
}
