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
        const string OpenPan=OverworldZoneManager.TenthFireZoneID;

        [TestCase(OpenPan)] [TestCase(Lens)] [TestCase(SoddenDistrictPlan.WorksZoneID)]
        public void OuterFlatsWalkingReusesOnlyAnUnchangedFloor(string id)
        {
            zone=Attach(id);
            for(int i=1;i<48;i++)Add(id==SoddenDistrictPlan.WorksZoneID?"Grass":"Sand",i,Y);
            using var p=new Paint(world,zone);p.Step();
            var tile=p.GroundAt(X,Y);
            Assert.True(tile);
            var ground=(UnityEngine.Tilemaps.Tilemap)Read(p.Renderer,"_bgTilemap");
            var at=new Vector3Int(X,Zone.Height-1-Y,0);
            ground.SetColor(at,Color.magenta);
            ground.SetTransformMatrix(at,Matrix4x4.Scale(new Vector3(.5f,.5f,1)));
            long keep=EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles;
            var full=EnvironmentSpriteRenderer.Perf.FullPasses;
            p.Renderer.MarkDirty("Move.Player");p.Step();
            Assert.AreEqual(full+1,EnvironmentSpriteRenderer.Perf.FullPasses);
            Assert.AreSame(tile,p.GroundAt(X,Y));
            Assert.AreNotEqual(Color.magenta,ground.GetColor(at));
            Assert.AreEqual(Matrix4x4.identity,ground.GetTransformMatrix(at));
            Assert.GreaterOrEqual(EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles-keep,45);
            zone.GetCell(X,Y).IsVisible=false;zone.GetCell(X,Y).Explored=false;
            p.Renderer.MarkDirty("Move.Player");p.Step();
            Assert.AreNotSame(tile,p.GroundAt(X,Y));
            zone.GetCell(X,Y).Explored=true;zone.GetCell(X,Y).IsVisible=true;
            p.Renderer.MarkDirty("Move.Player");p.Step();
            Assert.AreSame(tile,p.GroundAt(X,Y));
            p.Renderer.MarkDirty("Unknown");p.Step();
            Assert.AreSame(tile,p.GroundAt(X,Y));
        }

        [TestCase(Lens)] [TestCase(SoddenDistrictPlan.WorksZoneID)]
        public void DeclaredHarvestRevalidatesFloorsWithoutThrowingAwayUnchangedRuns(string id)
        {
            zone=Attach(id);
            for(int i=1;i<48;i++)Add(id==Lens?"Sand":"Grass",i,Y);
            using var p=new Paint(world,zone);p.Step();
            var tile=p.GroundAt(X,Y);
            var ground=(UnityEngine.Tilemaps.Tilemap)Read(p.Renderer,"_bgTilemap");
            var at=new Vector3Int(X,Zone.Height-1-Y,0);
            ground.SetColor(at,Color.magenta);
            ground.SetTransformMatrix(at,Matrix4x4.Scale(new Vector3(.5f,.5f,1)));
            var other=zone.GetCell(X+1,Y);
            var neighbour=p.GroundAt(X+1,Y);
            Assert.True(neighbour);
            other.IsVisible=other.Explored=false;
            EnvironmentSpriteRenderer.Perf.Reset();
            p.Renderer.MarkDirty("World.DeclaredAction");p.Step();
            Assert.AreEqual(1,EnvironmentSpriteRenderer.Perf.FullPasses);
            Assert.AreSame(tile,p.GroundAt(X,Y));
            Assert.AreNotEqual(Color.magenta,ground.GetColor(at));
            Assert.AreEqual(Matrix4x4.identity,ground.GetTransformMatrix(at));
            Assert.AreNotSame(neighbour,p.GroundAt(X+1,Y));
            Assert.GreaterOrEqual(EnvironmentSpriteRenderer.Perf.ReusedSurfaceTiles,45);
            other.IsVisible=other.Explored=true;
            p.Renderer.MarkDirty("Unknown");p.Renderer.MarkDirty("World.DeclaredAction");p.Step();
            Assert.AreSame(neighbour,p.GroundAt(X+1,Y));
        }

        [Test] public void OuterFlatsLocalLightEndsAtFogOrColdAsh()
        {
            zone=Attach(OpenPan);Add("Sand");Add("Sand",X+1,Y);
            var fire=Add("UntendedFire");var lamp=fire.GetPart<LightSourcePart>();
            using var p=new Paint(world,zone);
            var prior=TurnManager.Active;
            try
            {
                var clock=new TurnManager();
                var ticks=typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock,WorldClock.DayLengthTicks/4);p.Step();
                Assert.IsNull(p.DecorationAt(X+1,Y));
                ticks.SetValue(clock,3*WorldClock.DayLengthTicks/4);p.Step();
                Assert.True(DryArt(p.DecorationAt(X+1,Y)));
                lamp.Enabled=false;p.Dirty(X,Y);p.Step();
                Assert.IsNull(p.DecorationAt(X+1,Y));
                lamp.Enabled=true;zone.GetCell(X,Y).IsVisible=false;p.Dirty(X,Y);p.Step();
                Assert.IsNull(p.DecorationAt(X+1,Y));
                zone.GetCell(X,Y).IsVisible=true;p.Dirty(X,Y);p.Step();
                Assert.True(DryArt(p.DecorationAt(X+1,Y)));
                fire.GetPart<ThermalPart>().Temperature=25;p.Dirty(X,Y);p.Step();
                Assert.IsNull(p.DecorationAt(X+1,Y));
            }
            finally {typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior);}
        }

        [TestCase(65)] [TestCase(160)]
        public void OuterFlatsPanPreservesTheBareSurface(int seed)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            zone=manager.GetZone(OpenPan);manager.SetActiveZone(zone);Reveal(zone);
            var fire=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="UntendedFire");
            var cell=zone.GetEntityCell(fire);
            int version=zone.EntityVersion;
            Assert.False(BeatingCompositionPlan.IsWildernessZone(OpenPan));
            Assert.False(FlatPixelBeatingMaterialsCatalog.IsSupportedZone(zone));
            using var p=new Paint(world,zone);p.Step();
            var missing=new List<string>();
            foreach(var e in zone.GetReadOnlyEntities())
            {
                var c=zone.GetEntityCell(e);
                if(c.GetTopVisibleObject()!=e)continue;
                var front=p.At(c.X,c.Y);
                if(!DryArt(p.GroundAt(c.X,c.Y)))missing.Add("under "+e.BlueprintName);
                if(e.BlueprintName is "Sand" or "SaltCrust" && front)missing.Add("glyph "+e.BlueprintName);
                if(e.BlueprintName is "Rock" or "Cactus" or "Bones" or "SandstoneWall" or "UntendedFire"
                    && !DryArt(front))missing.Add(e.BlueprintName);
            }
            Assert.AreEqual(version,zone.EntityVersion);
            Assert.AreSame(fire,cell.GetTopVisibleObject());
            Assert.IsEmpty(missing,string.Join(", ",missing.GroupBy(s=>s).Select(g=>g.Key+" "+g.Count())));
            Assert.IsNull(Read(Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating"),"frontier"));
        }

        [Test] public void OuterFlatsPanShowsOnlyTheDisclosedSourceAndKeepsTheFloor()
        {
            zone=Attach(OpenPan);Add("Sand");Add("Sand",X+1,Y);
            var f=Add("UntendedFire");
            Texture2D sheet;
            using(var p=new Paint(world,zone))
            {
                p.Step();
                var tile=p.At(X,Y);var floor=p.GroundAt(X,Y);
                Assert.True(DryArt(tile));Assert.True(DryArt(floor));
                sheet=tile.sprite.texture;
                var heat=f.GetPart<ThermalPart>();float hot=heat.Temperature;
                heat.Temperature=25;p.Dirty(X,Y);p.Step();
                Assert.AreNotSame(tile,p.At(X,Y));
                Assert.True(DryArt(p.At(X,Y)));
                heat.Temperature=hot;p.Dirty(X,Y);p.Step();
                Assert.AreSame(tile,p.At(X,Y));
                f.GetPart<RenderPart>().VisualVariant="foreign";p.Dirty(X,Y);p.Step();
                Assert.False(DryArt(p.At(X,Y)));
                f.GetPart<RenderPart>().VisualVariant=null;p.Dirty(X,Y);p.Step();
                Assert.AreSame(tile,p.At(X,Y));
                zone.GetCell(X,Y).IsVisible=false;p.Dirty(X,Y);p.Step();
                Assert.AreNotSame(tile,p.At(X,Y));
                var memory=(System.Array)typeof(Zone).GetField("LastSeenTerrain",I).GetValue(zone);
                Assert.AreEqual("Sand",memory.GetValue(Y*Zone.Width+X).ToString());
                Assert.True(zone.RemoveEntity(f));p.Dirty(X,Y);p.Step();
                Assert.AreEqual("Sand",memory.GetValue(Y*Zone.Width+X).ToString());
                zone.GetCell(X,Y).IsVisible=true;p.Dirty(X,Y);p.Step();
                Assert.IsNull(p.At(X,Y));Assert.AreSame(floor,p.GroundAt(X,Y));
            }
            Assert.False(sheet);
        }

        [TestCase(OverworldZoneManager.AbandonedCounterZoneB,"Player")]
        [TestCase(OverworldZoneManager.AbandonedCounterZoneA,"SariSnake")]
        [TestCase(Lens,"Player")]
        [TestCase(Lens,"Dagger")]
        public void SaltShoreKeepsWaterBelowTravelersAndItems(string id,string bp)
        {
            zone=Attach(id);
            Add("Sand");Add("Sand",X+1,Y);
            var source=Add("BrinePool");
            Add("BrinePool",X+1,Y);
            using var p=new Paint(world,zone);p.Step();
            var bank=p.At(X,Y);var other=p.At(X+1,Y);
            Assert.True(DryArt(bank));Assert.True(DryArt(other));
            var visitor=Add(bp);
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(visitor,View().Owner);
            Assert.AreSame(bank,p.GroundAt(X,Y),"brine survives underfoot");
            Assert.AreSame(other,p.At(X+1,Y),"no false shoreline");
            Assert.IsNull(p.MarkAt(X,Y));Assert.AreNotSame(bank,p.At(X,Y));
            zone.TileState.AddCharge(X,Y,3);p.Step();
            Assert.NotNull(p.MarkAt(X,Y));
            zone.TileState.AddCharge(X,Y,-3);p.Step();
            source.GetPart<RenderPart>().Visible=false;p.Dirty(X,Y);p.Step();
            Assert.AreNotSame(bank,p.GroundAt(X,Y));
            Assert.AreNotSame(other,p.At(X+1,Y));
            Assert.NotNull(p.MarkAt(X,Y));
            source.GetPart<RenderPart>().Visible=true;p.Dirty(X,Y);p.Step();
            Assert.AreSame(bank,p.GroundAt(X,Y));
            Assert.True(zone.RemoveEntity(visitor));
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(bank,p.At(X,Y));
            Assert.IsNull(p.MarkAt(X,Y));
        }

        [Test] public void SaltShoreRetiredMasonryReceivesTheSameLightAsOrdinaryStone()
        {
            zone=Attach(OverworldZoneManager.AbandonedCounterZoneA);
            Add("Sand");Add("Sand",X+1,Y);
            Add("SandstoneWall").Properties["SecondExploration.Stamp"]="AbandonedCounter";
            Add("SandstoneWall",X+1,Y);
            using var p=new Paint(world,zone);p.Step();
            var page=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
            Write(page,"light",new Color(.49f,.54f,.75f,1f));
            Color Tint(int x)=>(Color)page.GetType().GetMethod("Tint",I).Invoke(page,new object[]{p.At(x,Y),Color.white});
            Assert.AreNotEqual(Color.white,Tint(X+1));
            Assert.AreEqual(Tint(X+1),Tint(X));
        }

        [TestCase(OverworldZoneManager.AbandonedCounterZoneB)]
        [TestCase(Lens)]
        public void SaltShoreRefreshingTheSameBrineOnlyRepaintsChangedSurfaces(string id)
        {
            zone=Attach(id);
            for(int x=X;x<X+14;x++)
            for(int y=Y;y<Y+5;y++){Add("Sand",x,y);Add("BrinePool",x,y);}
            using var p=new Paint(world,zone);
            p.Step();
            var pool=zone.GetCell(X,Y).Objects.Single(e=>e.BlueprintName=="BrinePool");
            var full=p.At(X,Y);
            Assert.True(DryArt(full));
            EnvironmentSpriteRenderer.Perf.Reset();
            for(int i=0;i<3;i++)
            {
                ZoneTileStateSystem.SeedTerrainSources(zone);
                zone.TileState.Tick();
                p.Step();
            }
            long work=EnvironmentSpriteRenderer.Perf.CellsResolved;
            TestContext.Out.WriteLine($"Three brine renewals, {work} cells, {EnvironmentSpriteRenderer.Perf.TilemapWrites} writes.");
            Assert.Zero(work);
            Assert.Zero(EnvironmentSpriteRenderer.Perf.TilemapWrites);
            Assert.Zero(EnvironmentSpriteRenderer.Perf.FogUploads);
            Assert.AreEqual(ZoneTileState.Permanent,zone.TileState.Get(X,Y).Coatings.Single().Turns);
            pool.GetPart<LiquidPoolPart>().Volume=0;
            ZoneTileStateSystem.SeedTerrainSources(zone);
            p.Step();
            Assert.AreNotSame(full,p.At(X,Y));
            Assert.Less(EnvironmentSpriteRenderer.Perf.CellsResolved,32);
            Assert.Zero(EnvironmentSpriteRenderer.Perf.FullPasses);
            zone.TileState.AddCharge(X,Y,2);p.Step();
            Assert.NotNull(p.MarkAt(X,Y));
            zone.TileState.Tick();p.Step();Assert.NotNull(p.MarkAt(X,Y));
            zone.TileState.Tick();p.Step();Assert.IsNull(p.MarkAt(X,Y));
            Assert.True(zone.TileState.RemoveCoating(X,Y,"brine"));
            p.Step();
            Assert.False(DryArt(p.At(X,Y)));
            ZoneTileStateSystem.SeedTerrainSources(zone);p.Step();
            Assert.True(DryArt(p.At(X,Y)));
            zone.TileState.WriteCoating(X,Y,"oil",2);p.Step();
            Assert.NotNull(p.MarkAt(X,Y));
        }

        [TestCase(OverworldZoneManager.AbandonedCounterZoneA)]
        [TestCase(OverworldZoneManager.AbandonedCounterZoneB)]
        [TestCase(Lens)]
        public void SaltShorePlainBrineHasNoSecondWaveButHazardsAndFallbackKeepTheirMarks(string id)
        {
            zone=Attach(id);
            Add("Sand");
            var e=Add("BrinePool");
            using var p=new Paint(world,zone);
            p.Step();
            var full=p.At(X,Y);
            Assert.True(DryArt(full));
            Assert.IsNull(p.MarkAt(X,Y),"duplicate blue glyph over visible brine");
            e.GetPart<LiquidPoolPart>().Volume=0;
            p.Dirty(X,Y);p.Step();
            Assert.True(DryArt(p.At(X,Y)));Assert.AreNotSame(full,p.At(X,Y));
            Assert.IsNull(p.MarkAt(X,Y));
            zone.TileState.AddCharge(X,Y,4);
            p.Dirty(X,Y);p.Step();
            Assert.NotNull(p.MarkAt(X,Y),"charged water needs its own warning");
            zone.TileState.AddCharge(X,Y,-4);
            var render=e.GetPart<RenderPart>();
            render.VisualID="foreign";
            p.Dirty(X,Y);p.Step();
            Assert.False(DryArt(p.At(X,Y)));
            Assert.NotNull(p.MarkAt(X,Y),"no replacement art");
            render.VisualID=null;
            zone.TileState.WriteCoating(X,Y,"oil",5);
            p.Dirty(X,Y);p.Step();
            Assert.NotNull(p.MarkAt(X,Y),"mixed coating");
            zone.GetCell(X,Y).IsVisible=false;
            p.Dirty(X,Y);p.Step();
            Assert.IsNull(p.MarkAt(X,Y),"concealed");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SaltShoreChalkAndCrustMeetWithoutLosingTheirDistinctMaterials(bool crustFirst)
        {
            zone=Attach(Lens);
            Add("Sand").SetIntProperty(BeatingPassageBuilder.Surface,(int)BeatingSurface.Chalk);
            if(crustFirst)Add("SaltCrust");
            using var p=new Paint(world,zone);
            p.Step();
            var single=p.GroundAt(X,Y);
            Add("Sand",X+1,Y).SetIntProperty(BeatingPassageBuilder.Surface,(int)BeatingSurface.Chalk);
            if(!crustFirst)Add("SaltCrust",X+1,Y);
            p.Dirty(X+1,Y);p.Step();
            var joined=p.GroundAt(X,Y);
            Assert.AreNotSame(single,joined,"no sand gutter between the two kinds of salt");
            var field=typeof(Zone).GetField("LastSeenTerrain",I);
            string Material(int dx)=>((System.Array)field.GetValue(zone)).GetValue(Y*Zone.Width+X+dx).ToString();
            Assert.AreEqual("SaltPlate",Material(crustFirst?0:1));
            Assert.AreEqual("SaltFlat",Material(crustFirst?1:0));
            var other=zone.GetCell(X+1,Y);
            other.IsVisible=false;p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(single,p.GroundAt(X,Y));
            other.IsVisible=true;p.Dirty(X+1,Y);p.Step();
            Assert.AreSame(joined,p.GroundAt(X,Y));
        }

        [Test] public void SaltShoreSingleSeepsHaveBroadShallowMarginsWithDifferentContours()
        {
            zone=Attach(OverworldZoneManager.AbandonedCounterZoneB);
            for(int x=6;x<48;x+=2){Add("Sand",x,Y);Add("BrinePool",x,Y);}
            using var p=new Paint(world,zone);p.Step();
            var sheet=Read(Read(p.Renderer,"_envSpriteRenderer"),"_beating");
            var pixels=(Color32[])Read(sheet,"pixels");
            var contours=new HashSet<string>();
            for(int x=6;x<48;x+=2)
            {
                var sprite=p.At(x,Y).sprite;
                string outline="";int area=0;
                for(int y=0;y<24;y++)
                {
                    int row=0;
                    for(int i=0;i<16;i++)
                    {
                        var c=pixels[((int)sprite.rect.y+y)*sprite.texture.width+(int)sprite.rect.x+i];
                        Assert.AreEqual(255,c.a);
                        if(c.g>c.r && c.b>c.r){row|=1<<i;area++;}
                    }
                    outline+=row+",";
                }
                Assert.That(area,Is.InRange(140,245));
                contours.Add(outline);
            }
            Assert.GreaterOrEqual(contours.Count,3,"a group of separate seeps should not all be identical");
        }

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
                // Dry to dry across a season boundary must lift the layer even
                // when the weather did not change. In memory only the ground remains.
                int sun=RegionalWeather.WindowsPerSeason*RegionalWeather.WindowTicks;
                ticks.SetValue(clock,sun);p.Step();
                var lifted=p.At(x,y);
                Assert.True(DryArt(lifted));
                Assert.AreNotSame(dry,lifted);
                var motion=new UnityEngine.Tilemaps.TileAnimationData();
                Assert.True(lifted.GetTileAnimationData(default,null,ref motion));
                Assert.AreEqual(6,motion.animatedSprites.Distinct().Count());
                EnvironmentSpriteRenderer.Perf.Reset();
                ticks.SetValue(clock,sun+1);p.Step();
                Assert.AreSame(lifted,p.At(x,y));
                Assert.Zero(EnvironmentSpriteRenderer.Perf.CellsResolved);
                cell.IsVisible=false;p.Dirty(x,y);p.Step();
                Assert.False(DryArt(p.At(x,y)));
                cell.IsVisible=true;stock.Peeled=true;p.Dirty(x,y);p.Step();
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
