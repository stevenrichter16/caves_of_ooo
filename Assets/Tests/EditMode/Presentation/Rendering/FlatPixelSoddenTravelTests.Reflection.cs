using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Player",4310)]
        [TestCase("Reedfrog",4310)]
        [TestCase("Player",9690)]
        [TestCase("Reedfrog",9690)]
        public void SoddenReedShoulderCheck(string visitor,int tick)
        {
            var prior=TurnManager.Active;
            try
            {
                zone=Attach("Overworld.17.2.0");
                Add("Grass"); Add("Grass",X,Y+1); Add("Grass",X-1,Y); Add("Grass",X+1,Y);
                Add("MirePool",X,Y+1); var reed=Add("Reeds");
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock,tick);
                Assert.AreEqual(tick,WorldClock.CurrentTick);
                paint.Step();
                var env=Read(paint.Renderer,"_envSpriteRenderer");
                Tile[] Edges()=>new[]{paint.DecorationAt(X-1,Y),paint.DecorationAt(X+1,Y)};
                var open=Edges(); Assert.That(open.All(e=>e!=null),"Both banks in view");
                var actor=Add(visitor);
                paint.Dirty(X,Y); paint.Step();
                int slot=(Zone.Height-1-Y)*Zone.Width+X;
                Assert.AreSame(reed,((EnvironmentSpriteRenderer)env).CoveredReed(zone,slot),"Still the same visible plant");
                var occupied=Edges();
                Assert.True(zone.RemoveEntity(actor));
                paint.Dirty(X,Y); paint.Step();
                CollectionAssert.AreEqual(open,Edges(),"Fans should survive departure");
                CollectionAssert.AreEqual(open,occupied,"Lost dry flanks when player or frog present");
                Assert.True(zone.RemoveEntity(reed));
                paint.Dirty(X,Y); paint.Step();
                Assert.True(Edges().All(e=>e==null),"Removing the reed clears both flanks");
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test]
        public void SoddenReflectionRainAndAirReadTheActualOpenPool()
        {
            zone=Attach("Overworld.19.2.0");
            var cell=zone.GetCell(X,Y);
            Add("Grass");
            var owner=Add("MirePool");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var grid=paint.Renderer.transform.parent;
            using var rain=new RegionalRain(grid) { Vegetation=env };
            using var air=new RegionalAtmosphere(grid,env);
            int tick=RegionalWeather.NextRainWindow(manager.WorldSeed,BiomeType.Sodden,0)*RegionalWeather.WindowTicks;
            int time=0;
            var listener=new PaintCountPart();

            (string kind,object[] motion) Observe()
            {
                air.Present(zone,tick,++time,true);
                rain.Present(zone,tick,time,true);
                string kind=((System.Array)Read(rain,"surfaces")).GetValue(Y*Zone.Width+X).ToString();
                var values=(System.Collections.IEnumerable)Read(air,"sources");
                return (kind,values.Cast<object>().ToArray());
            }
            void Same(bool clear,int count,string kind)
            {
                Assert.AreEqual(clear,FlatPixelSoddenTravelCatalog.OpenWater(zone,cell));
                // An extra, inert part forces the general rain and sky
                // checks on precisely the same cell in the same light.
                var first=Observe();
                owner.AddPart(listener);
                Assert.False(FlatPixelSoddenTravelCatalog.OpenWater(zone,cell));
                var second=Observe();
                Assert.True(owner.RemovePart(listener));
                Assert.AreEqual(kind,first.kind);
                Assert.AreEqual(count,first.motion.Length);
                Assert.AreEqual(first.kind,second.kind);
                CollectionAssert.AreEqual(first.motion,second.motion);
            }

            var body=owner.GetPart<DestructiblePart>();
            var water=owner.GetPart<LiquidPoolPart>();
            var heat=owner.GetPart<ThermalPart>();
            int stock=water.Volume;
            string id=water.LiquidId;
            float temp=heat.Temperature;
            Same(true,1,"Reflected");
            heat.Temperature=heat.FreezeTemperature;
            Same(false,0,"Reflected");
            heat.Temperature=heat.FlameTemperature;
            Same(false,0,"Reflected");
            heat.Temperature=temp;
            water.Volume=0;
            Same(false,0,"Ground");
            water.Volume=stock;
            water.LiquidId="water";
            Same(false,0,"Reflected");
            water.LiquidId=id;
            body.Gone=true;
            Same(false,0,"Reflected");
            body.Gone=false;
            cell.IsInterior=true;
            Same(false,0,"Hidden");
            cell.IsInterior=false;
            cell.IsVisible=false;
            Same(false,0,"Hidden");
            cell.IsVisible=true;
            var player=Add("Player");
            Same(false,0,"Reflected");
            Assert.True(zone.RemoveEntity(player));
            Same(true,1,"Reflected");
        }

        [Test]
        public void SoddenReflectionPeatFaceKeepsAllJoinsInLightAndMemory()
        {
            using var palette=new PeatWorksPalette();
            var native=(Color32[])Read(palette,"endpoints");
            const string face="Overworld.19.1.0";
            int Index(int x) => PeatWorksPalette.BankFrame(face,x,4);
            var cuts=new System.Collections.Generic.HashSet<int>();
            for (int x=0;x<SoddenPeat.Runs;x++) cuts.Add(Index(x));
            Assert.AreEqual(SoddenPeat.Runs,cuts.Count);
            Assert.AreEqual(Index(0),Index(SoddenPeat.Runs));
            Assert.False(cuts.Contains(PeatWorksPalette.BankFrame(SoddenDistrictPlan.CrossingZoneID,1,4)));
            foreach(int step in new[]{0,PeatWorksRelief.DuskSteps})
            {
                palette.SetLight(step);
                Color32[] Row(int x)
                {
                    var sprite=palette.Get(Index(x)).sprite;
                    var rect=sprite.rect;
                    var tile=new Color32[16*24];
                    for(int y=0;y<24;y++)
                    for(int i=0;i<16;i++)
                    {
                        var c=native[((int)rect.y+y)*sprite.texture.width+(int)rect.x+i];
                        if (c.a!=255 || step==0 && !palette.MemoryPixel(Index(x),i,y).Equals(c))
                            Assert.Fail($"Peat bank ({x},4) at ({i},{y}), light {step}");
                        tile[y*16+i]=c;
                    }
                    return tile;
                }
                var prior=Row(0);
                for(int x=1;x<=SoddenPeat.Runs;x++)
                {
                    var next=Row(x);
                    for (int y=0;y<24;y++)
                        if (!prior[y*16+15].Equals(next[y*16]))
                            Assert.Fail($"Seam at ({x},4), row {y}, light {step}");
                    prior=next;
                }
            }
        }

        [TestCase("Overworld.14.2.0",2)]
        [TestCase("Overworld.15.2.0",1)]
        [TestCase("Overworld.19.2.0",2)]
        [TestCase("Overworld.17.2.0",2)]
        public void SoddenReflectionLightOnGrassFollowsTheDisclosedSource(string id,int height)
        {
            var prior=TurnManager.Active;
            try
            {
                zone=Attach(id);
                for (int u=X-3;u<=X+3;u++)
                for (int v=Y-3;v<=Y+3;v++)
                    Add("Grass",u,v);
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock,4570);
                Assert.AreEqual(4570,WorldClock.CurrentTick);
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                Assert.True(env.PaintingFen);
                long Refresh(int x,int y)
                {
                    var dirty=new System.Collections.Generic.HashSet<int> {y*Zone.Width+x};
                    long before=EnvironmentSpriteRenderer.Perf.CellsResolved;
                    using (env.ShareWorksPaint(zone,null,new System.Collections.Generic.HashSet<int>()))
                        env.PostRender(zone,Zone.Width,Zone.Height,dirty);
                    return EnvironmentSpriteRenderer.Perf.CellsResolved-before;
                }

                Assert.AreEqual(1,Refresh(X,Y));
                var floor=paint.GroundAt(X,Y);
                var tree=Add("DeadTree",X,Y+height);
                var origin=zone.GetCell(X,Y+height);
                Assert.Greater(Refresh(X,Y+height),1);
                Assert.NotNull(paint.BranchAt(X,Y));
                origin.IsVisible=false;
                Refresh(X,Y+height);
                Assert.IsNull(paint.BranchAt(X,Y));
                origin.IsVisible=true;
                Refresh(X,Y+height);
                Assert.NotNull(paint.BranchAt(X,Y));
                Assert.True(zone.RemoveEntity(tree));
                Refresh(X,Y+height);
                Assert.IsNull(paint.BranchAt(X,Y));
                var rush=Add("Reeds",X+1,Y);
                Refresh(X+1,Y);
                Assert.NotNull(paint.DecorationAt(X,Y));
                Assert.True(zone.RemoveEntity(rush));
                Refresh(X+1,Y);
                Assert.IsNull(paint.DecorationAt(X,Y));
                Assert.AreSame(floor,paint.GroundAt(X,Y));
                Assert.AreEqual(1,Refresh(X,Y));
                // A departing fire leaves no visible source to test. Its
                // previous wear must still clear on all six receiving cells.
                var before=new Tile[6];
                Tile Bed(int i)=>paint.GroundAt(X+i%3-1,Y-1+i/3);
                for (int i=0;i<before.Length;i++) before[i]=Bed(i);
                var fire=Add("Campfire",X,Y-1);
                Refresh(X,Y-1);
                Assert.IsNull(paint.DecorationAt(X,Y),"Direct sun, no lamp");
                for (int i=0;i<before.Length;i++) Assert.AreNotSame(before[i],Bed(i));
                Assert.True(zone.RemoveEntity(fire));
                Refresh(X,Y-1);
                for (int i=0;i<before.Length;i++) Assert.AreSame(before[i],Bed(i),"Old hearth at "+i);
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test]
        public void SoddenReflectionNightFollowsTheDisclosedPeatShelfOnBothLevels()
        {
            var setting=ArchwayArt.PlatformSetting;
            var prior=TurnManager.Active;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
                zone=manager.GetZone("Overworld.17.2.0");
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach(var c in zone.UpperCells) c.IsVisible=c.Explored=true;
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                var ticks=typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock,4310);
                Assert.AreEqual(4310,WorldClock.CurrentTick);
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var material=(Material)Read(env,"fenBridge");
                var cells=(Color32[])Read(Read(env,"shores"),"cells");
                byte Support(int x,int y)=>cells[(Zone.Height-1-y)*Zone.Width+x].a;
                Assert.AreEqual(0,material.GetFloat("_WetShelf"));
                Assert.AreEqual(0,Support(40,8),"The low flight has its own light");
                Assert.AreEqual(3,Support(45,6),"Woven floor");
                var upper=zone.GetCell(45,6,WalkLevel.Upper);
                var ground=zone.GetCell(45,6);
                var pos=new Vector3Int(45,Zone.Height-7,0);
                var floor=(Tilemap)Read(env,"masonry");
                var props=(Tilemap)Read(env,"upperObjects");
                var weave=floor.GetTile(pos);
                var basket=props.GetTile(pos);
                Assert.NotNull(basket);
                void Redraw(int tick,bool seen)
                {
                    ticks.SetValue(clock,tick);
                    paint.Dirty(45,6);
                    paint.Step();
                    Assert.AreEqual(seen?3:0,Support(45,6));
                    Assert.AreEqual(PeatWorksRelief.LightStep(tick)/(float)PeatWorksRelief.DuskSteps,
                        material.GetFloat("_WetShelf"),.0001f);
                    Assert.AreSame(weave,floor.GetTile(pos));
                    Assert.AreSame(seen?basket:null,props.GetTile(pos));
                }
                Redraw(6000,true);
                Redraw(9690,true);
                upper.IsVisible=false;
                Redraw(9690,false);
                upper.IsVisible=true;
                ground.IsVisible=false;
                Redraw(9690,false);
                upper.IsVisible=false;
                var memory=floor.GetColor(pos);
                Redraw(4310,false);
                Assert.AreEqual(memory,floor.GetColor(pos));
                upper.IsVisible=ground.IsVisible=true;
                Redraw(9690,true);
            }
            finally
            {
                ArchwayArt.PlatformSetting=setting;
                typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior);
            }
        }

        [Test]
        public void SoddenReflectionDryingMatKeepsTheRealBasketAndHidesItsStockInFog()
        {
            var previous=ArchwayArt.PlatformSetting;
            try
            {
                const int x=45,y=6;
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
                zone=manager.GetZone("Overworld.17.2.0");
                manager.SetActiveZone(zone);
                Assert.True(zone.HasPeatRim && PeatWorksRelief.OpenFen(zone));
                Reveal(zone);
                foreach(var c in zone.UpperCells) c.IsVisible=c.Explored=true;
                var deck=zone.GetCell(x,y,WalkLevel.Upper);
                var basket=deck.Objects.Single(o=>o.BlueprintName=="WovenBasket");
                var box=basket.GetPart<ContainerPart>();
                var brick=box.Contents.Single();
                Assert.AreEqual("DriedPeatBrick",brick.BlueprintName);
                var pos=new Vector3Int(x,Zone.Height-1-y,0);
                using var paint=new Paint(world,zone);
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var art=(ArchwayArt)Read(env,"upperArt");
                var items=(Tilemap)Read(env,"upperObjects");
                var floor=(Tilemap)Read(env,"masonry");
                var woven=art.Floor[(x,y)];
                Tile Refresh()
                {
                    paint.Dirty(x,y);
                    paint.Step();
                    Assert.AreSame(woven,floor.GetTile(pos));
                    return items.GetTile<Tile>(pos);
                }
                var full=Refresh();
                Assert.NotNull(full);
                Assert.AreSame(art.Item(basket),full);
                Assert.True(box.RemoveItem(brick));
                var empty=Refresh();
                Assert.NotNull(empty);
                Assert.AreSame(art.Item(basket),empty);
                Assert.AreNotSame(full,empty);
                deck.IsVisible=false;
                Assert.IsNull(Refresh());
                Assert.True(box.AddItem(brick));
                Assert.IsNull(Refresh());
                deck.IsVisible=true;
                Assert.AreSame(full,Refresh());
                Assert.True(zone.RemoveEntity(basket));
                Assert.IsNull(Refresh());
                Assert.AreEqual(8,zone.GetCell(x,y).Objects[0].GetIntProperty(Zone.DryingMat));
            }
            finally { ArchwayArt.PlatformSetting=previous; }
        }

        [Test]
        public void SoddenReflectionEachCopseCrownHasItsOwnSpaceAndKeepsTheRootInOneCell()
        {
            const int count=PeatWorksPalette.BoleCount;
            const string copse="Overworld.15.2.0";
            var shapes=new bool[count];
            for(int y=0;y<9;y+=3)
            for(int x=0;x<12;x+=3)
            {
                int v=PeatWorksRelief.BoleShape(copse,x,y);
                Assert.That(v,Is.InRange(0,count-1));
                Assert.False(shapes[v]);
                shapes[v]=true;
            }
            var page=Resources.Load<Texture2D>("SoddenSnags");
            Assert.AreEqual((48*count,48),(page.width,page.height));
            Assert.AreEqual(FilterMode.Point,page.filterMode);
            Assert.AreEqual(1,page.mipmapCount);
            var cells=page.GetPixels32();
            for(int i=0;i<count;i++)
            {
                int above=0,below=0;
                for(int y=0;y<48;y++)
                for(int x=0;x<48;x++)
                {
                    byte a=cells[y*page.width+48*i+x].a;
                    if (a==0) continue;
                    Assert.AreEqual(255,a);
                    Assert.Less(y,47,"A root outline wrapped onto the sky.");
                    if (y>=24) above++;
                    else
                    {
                        Assert.That(x,Is.InRange(16,31));
                        below++;
                    }
                }
                Assert.Positive(below);
                Assert.AreEqual(i is 0 or 7,above==0,"Only the short forms must leave the upper row clear.");
            }
        }

        [Test]
        public void SoddenReflectionBorrowsTheSameDeathFrameInBothLights()
        {
            using var palette=new PeatWorksPalette();
            using var body=new BodySample();
            var endpoints=(Color32[])Read(palette,"endpoints");
            var buffer=new Color32[16*24];
            foreach(int step in new[]{0, PeatWorksRelief.DuskSteps})
            {
                palette.SetLight(step);
                foreach (int key in new[]{PeatWorksPalette.Banded,PeatWorksPalette.Adder,
                    PeatWorksPalette.Gin,PeatWorksPalette.ReedFrog,PeatWorksPalette.Toad})
                {
                    var sprite=palette.Get(key).sprite;
                    Assert.False(sprite.texture.isReadable);
                    Assert.True(body.Read(sprite));
                    Assert.AreEqual(sprite.pivot,body.Pivot);
                    Assert.That(body.Shoulder,Is.GreaterThan(body.Hip));
                    for (int y=0;y<24;y++)
                    for (int x=0;x<16;x++)
                    {
                        var index=((int)sprite.rect.y+y)*sprite.texture.width+(int)sprite.rect.x+x;
                        Assert.AreEqual(endpoints[index],body.Pixel(x,y));
                    }
                    Assert.False(PeatWorksPalette.CopyBody(sprite.texture,sprite.rect,32,48,buffer));
                    var off=sprite.rect;
                    off.x+=1;
                    Assert.False(PeatWorksPalette.CopyBody(sprite.texture,off,16,24,buffer));
                }
            }
            palette.SetLight(4);
            var blended=palette.Get(PeatWorksPalette.Banded).sprite;
            Assert.True(blended.texture.isReadable);
            Assert.False(PeatWorksPalette.CopyBody(blended.texture,blended.rect,16,24,buffer));
            Assert.True(body.Read(blended));
        }

        [Test]
        public void SoddenReflectionRainStaysWithThePoolWhenAnActorCoversIt()
        {
            zone=Attach("Overworld.19.2.0");
            var cell=zone.GetCell(X,Y);
            Add("Grass");
            Add("MirePool");
            using var paint=new Paint(world,zone);
            var grid=paint.Renderer.transform.parent;
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            using var rain=new RegionalRain(grid) { Vegetation=env };
            int tick=RegionalWeather.NextRainWindow(manager.WorldSeed,BiomeType.Sodden,0)*RegionalWeather.WindowTicks;
            Color32 Mask()
            {
                paint.Dirty(X,Y);
                paint.Step();
                rain.Present(zone,tick,1,true);
                var mask=(Texture2D)Read(rain,"mask");
                Assert.NotNull(mask);
                return mask.GetPixels32()[(Zone.Height-1-Y)*Zone.Width+X];
            }
            var reflected=new Color32(255,0,0,0);
            Assert.AreEqual(reflected,Mask());
            var player=Add("Player");
            Assert.AreEqual(reflected,Mask());
            // The shower still throws rings. Only the wet film is omitted.
            var surfaces=(System.Array)Read(rain,"surfaces");
            Assert.AreEqual("Reflected",surfaces.GetValue(Y*Zone.Width+X).ToString());
            Assert.True(zone.RemoveEntity(player));
            Assert.AreEqual(reflected,Mask());
            cell.IsVisible=false;
            Assert.AreEqual(default(Color32),Mask());
            cell.IsVisible=true;
            Assert.AreEqual(reflected,Mask());
            rain.Vegetation=null;
            Assert.AreEqual(new Color32(255,0,0,255),Mask());
        }

        [Test]
        public void SoddenReflectionKeepsWornApproachBoardsDistinctFromBreaks()
        {
            using var palette = new PeatWorksPalette();
            var native = (Color32[])Read(palette, "endpoints");
            foreach (int mask in new[] { 0, 2, 8, 10 })
            {
                int[] cover = new int[6];
                foreach (int step in new[] { 0, PeatWorksRelief.DuskSteps })
                {
                    palette.SetLight(step);
                    var prior = new Color32[16 * 24];
                    for (int damage = 0; damage < cover.Length; damage++)
                    {
                        var sprite = palette.Get(PeatWorksPalette.ApronFrame(mask, damage)).sprite;
                        var region = sprite.rect;
                        int different = 0, occupied = 0;
                        for (int y = 0; y < 24; y++)
                        for (int x = 0; x < 16; x++)
                        {
                            int i = ((int)region.y + y) * sprite.texture.width + (int)region.x + x;
                            var pixel = native[i];
                            if (pixel.a == 255) occupied++;
                            int slot = y * 16 + x;
                            if (!prior[slot].Equals(pixel)) different++;
                            prior[slot] = pixel;
                        }
                        if (step == 0) cover[damage] = occupied;
                        else Assert.AreEqual(cover[damage], occupied, $"Damaged footprint {mask}/{damage}");
                        Assert.Greater(different, 5, $"Adjacent damage bands {mask}/{damage}");
                        if (damage >= 3) Assert.Less(occupied, cover[0], "The broken end exposes the bed.");
                    }
                }
            }
        }

        [TestCase("Overworld.18.2.0",50,8)]
        [TestCase("Overworld.15.2.0",41,6)]
        public void SoddenReflectionKeepsWetTimberVisibleAndOutOfMemoryLight(string id,int x,int y)
        {
            var setting=ArchwayArt.PlatformSetting;
            var prior=TurnManager.Active;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
                zone=manager.GetZone(id);
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach (var c in zone.UpperCells) c.IsVisible=c.Explored=true;
                var top=zone.GetCell(x,y,WalkLevel.Upper);
                var baseCell=zone.GetCell(x,y);
                Assert.NotNull(top);
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                var ticks=typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                ticks.SetValue(clock,4310);
                Assert.AreEqual(4310,WorldClock.CurrentTick);
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var floor=(Tilemap)Read(env,"masonry");
                var at=new Vector3Int(x,Zone.Height-1-y,0);
                var wood=floor.GetTile(at);
                Assert.NotNull(wood);
                var day=floor.GetColor(at);

                ticks.SetValue(clock,9690);
                paint.Dirty(x,y);
                paint.Step();
                var night=floor.GetColor(at);
                Assert.AreEqual(day.a,night.a);
                Assert.Greater(night.b,night.r);
                Assert.Greater(day.r,night.r);
                Assert.AreSame(wood,floor.GetTile(at));

                // A lit patch underneath cannot glint off a hidden deck.
                // Compare the same submitted timber, camera and clock.
                top.IsVisible=false;
                paint.Dirty(x,y);
                paint.Step();
                var under=floor.GetColor(at);
                Assert.Greater(night.r,under.r);
                Assert.Greater(night.b,under.b);
                Assert.AreEqual(night.a,under.a);
                baseCell.IsVisible=false;
                paint.Dirty(x,y);
                paint.Step();
                var memory=floor.GetColor(at);
                Assert.AreNotEqual(memory,night);
                ticks.SetValue(clock,4310);
                paint.Dirty(x,y);
                paint.Step();
                Assert.AreEqual(memory,floor.GetColor(at));
                top.IsVisible=baseCell.IsVisible=true;
                paint.Dirty(x,y);
                paint.Step();
                Assert.AreEqual(day,floor.GetColor(at));
            }
            finally
            {
                ArchwayArt.PlatformSetting=setting;
                typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior);
            }
        }

        [Test]
        public void SoddenReflectionBridgeChecksBothLevelsAndKeepsTheUpperPlayerAboveIt()
        {
            var previous=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
                zone=manager.GetZone("Overworld.18.2.0");
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach(var c in zone.UpperCells) c.IsVisible=c.Explored=true;
                const int x=50,y=8;
                var above=zone.GetCell(x,y,WalkLevel.Upper);
                var below=zone.GetCell(x,y);
                var player=Add("Player",x,y);
                using var paint=new Paint(world,zone);
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var surface=Read(env,"shores");
                var cells=(Color32[])Read(surface,"cells");
                byte Support()=>cells[(Zone.Height-1-y)*Zone.Width+x].a;
                Vector4 Focus()
                {
                    paint.Dirty(x,y);
                    paint.Step();
                    var bridge=(Material)Read(env,"fenBridge");
                    Assert.True(bridge && bridge.shader.isSupported);
                    env.FocusGrove(zone,player,null);
                    return bridge.GetVector("_Feet");
                }
                Vector4 low=new Vector4(x*16+8,(Zone.Height-1-y)*24,0,0);
                Vector4 away=new Vector4(-100,-100,0,0);
                Assert.AreEqual(low,Focus());
                Assert.Greater(Support(),0);
                above.IsVisible=false;
                Assert.AreEqual(low,Focus());
                Assert.AreEqual(0,Support());
                above.IsVisible=true;
                below.IsVisible=false;
                Assert.AreEqual(away,Focus());
                Assert.AreEqual(0,Support());
                below.IsVisible=true;
                Assert.True(zone.RemoveEntity(player));
                Assert.True(zone.AddEntity(player,x,y,WalkLevel.Upper));
                Assert.AreEqual(away,Focus());
                Assert.Greater(Support(),0);
            }
            finally { ArchwayArt.PlatformSetting=previous; }
        }

        [Test]
        public void SoddenReflectionBreaksAtTheBankAndUsesOnlyTheDisclosedBough()
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone("Overworld.15.2.0");
            manager.SetActiveZone(zone);
            Reveal(zone);
            foreach(var c in zone.UpperCells) c.IsVisible=c.Explored=true;
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var surface=Read(env,"shores");
            var cells=(Color32[])Read(surface,"cells");
            var test=surface.GetType().GetMethod("Mirror",I);
            (byte liquid,float weight) At(int x,int y,float u,float v)
            {
                var boot=new Vector2(x*16+u,(Zone.Height-1-y)*24+v-3);
                object[] args={boot,0f};
                byte water=(byte)test.Invoke(surface,args);
                return (water,(float)args[1]);
            }
            var center=At(28,14,8,12);
            var upper=At(28,14,8,20);
            Assert.AreEqual((2,1f),((int)center.liquid,center.weight));
            Assert.AreEqual(2,upper.liquid);
            Assert.That(upper.weight,Is.InRange(.01f,.65f));
            Assert.Zero(At(28,13,8,1).liquid);
            Assert.Zero(At(-1,13,8,1).liquid);
            Assert.Zero(At(28,Zone.Height,8,1).liquid);
            // On the eastbound walk the boot passes directly behind
            // the split trunk. The dry crown is one row north of its foot.
            const int x=30,y=16;
            var tree=zone.GetCell(x,y+1);
            int slot=(Zone.Height-1-y)*Zone.Width+x;
            var original=paint.BranchAt(x,y);
            Assert.True(original);
            Assert.AreEqual(2,cells[slot].r);
            int branch=PeatWorksPalette.LocalFrame(original.sprite.rect)-PeatWorksPalette.Bole;
            Assert.AreEqual(32+branch,cells[slot].b);
            Assert.AreEqual(1+branch/6,cells[slot-Zone.Width].g);
            // The two side slices can be lost independently. The shader
            // checks the lower (source of the root's column) and the upper
            // (actual projected pixels). Do not permit a stale permission.
            foreach(int side in new[]{-1,1})
            {
                int bottom=slot+side-Zone.Width;
                Assert.AreEqual(32+branch+side,cells[slot+side].b);
                Assert.AreEqual(32+branch+side+3,cells[bottom].b);
                var neighbor=zone.GetCell(x+side,y);
                neighbor.IsVisible=false;
                paint.Dirty(x+side,y);
                paint.Step();
                Assert.Zero(cells[slot+side].b);
                Assert.Zero(cells[slot+side].r);
                Assert.AreEqual(32+branch,cells[slot].b);
                neighbor.IsVisible=true;
                paint.Dirty(x+side,y);
                paint.Step();
                Assert.AreEqual(32+branch+side,cells[slot+side].b);
            }
            tree.IsVisible=false;
            paint.Dirty(x,y+1);
            paint.Step();
            Assert.IsNull(paint.BranchAt(x,y));
            for(int i=-1;i<=1;i++)
            {
                Assert.Less(cells[slot+i].b,32);
                Assert.Less(cells[slot+i-Zone.Width].b,32);
            }
            Assert.Zero(cells[slot-Zone.Width].g);
            tree.IsVisible=true;
            paint.Dirty(x,y+1);
            paint.Step();
            Assert.AreEqual(32+branch,cells[slot].b);
            zone.GetCell(x,y).IsVisible=false;
            paint.Dirty(x,y);
            paint.Step();
            Assert.Zero(At(x,y,8,12).liquid);
            Assert.Zero(cells[slot].b);
        }

        [TestCase("Player")]
        [TestCase("Reedfrog")]
        [TestCase("Dagger")]
        public void SoddenReflectionKeepsTheBrineRimUnderARealVisitor(string visitor)
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            Add("Grass",X,Y-1);
            Add("BrinePool",X,Y-1);
            var pool=Add("BrinePool");
            var water=pool.GetPart<LiquidPoolPart>();
            var heat=pool.GetPart<ThermalPart>();
            int stock=water.Volume;
            float temp=heat.Temperature;
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var cells=(Color32[])Read(Read(env,"shores"),"cells");
            var memory=zone.LastSeenTerrain[Y*Zone.Width+X];
            int index=(Zone.Height-1-Y)*Zone.Width+X;
            var open=paint.At(X,Y);
            var joined=paint.At(X,Y-1);
            var actor=Add(visitor);
            void Check(bool active)
            {
                paint.Dirty(X,Y);
                paint.Step();
                Assert.AreEqual(3,cells[index+Zone.Width].r);
                bool liquid=active && water.Volume>0;
                Assert.AreEqual(!liquid?0:water.Volume<=12?4:3,cells[index].r,visitor);
                if (active && water.Volume<=12)
                    Assert.AreEqual(1,cells[index].b,"Keep the surrounding wet turf under "+visitor);
                if (active && water.Volume>12) Assert.AreSame(joined,paint.At(X,Y-1));
                Assert.AreEqual(liquid,env.ReflectsRain(zone,X,Y));
                Assert.AreSame(actor,View().Owner);
                Assert.True(env.TryResolveFlatPresentation(paint.Renderer,zone,X,Y,out var paintCell,out _));
                Assert.AreEqual(active,paintCell.RepresentedBrine);
                Assert.AreSame(actor,paintCell.Owner);
                if (active)
                {
                    Assert.AreEqual(memory,zone.LastSeenTerrain[Y*Zone.Width+X]);
                    if (zone.TileState.Charge(X,Y)>0) Assert.NotNull(paint.Mark);
                    else Assert.Null(paint.Mark);
                    Assert.NotNull(paint.GroundAt(X,Y));
                }
            }
            Check(true);
            heat.Temperature=heat.FreezeTemperature;
            Check(false);
            heat.Temperature=temp;
            water.Volume=0;
            Check(true);
            var trace=paint.GroundAt(X,Y);
            Assert.True(zone.TileState.RemoveCoating(X,Y,"brine"));
            Check(true);
            Assert.AreNotSame(trace,paint.GroundAt(X,Y));
            zone.TileState.WriteCoating(X,Y,"brine",4);
            Check(true);
            Assert.AreSame(trace,paint.GroundAt(X,Y));
            water.Volume=1;
            Check(true);
            var shallow=paint.GroundAt(X,Y);
            Assert.AreNotSame(shallow,trace);
            water.Volume=12;
            Check(true);
            Assert.AreSame(shallow,paint.GroundAt(X,Y));
            water.Volume=13;
            Check(true);
            Assert.AreNotSame(shallow,paint.GroundAt(X,Y));
            water.Volume=stock;
            Check(true);
            zone.TileState.AddCharge(X,Y,1);
            Check(true);
            zone.TileState.AddCharge(X,Y,-1);
            zone.TileState.AddCold(X,Y,1);
            Check(false);
            zone.TileState.AddCold(X,Y,-1);
            Check(true);
            var cell=zone.GetCell(X,Y);
            cell.IsVisible=false;
            paint.Dirty(X,Y);
            paint.Step();
            Assert.False(env.ReflectsRain(zone,X,Y));
            Assert.Zero(cells[index].r);
            Assert.AreNotSame(joined,paint.At(X,Y-1));
            cell.IsVisible=true;
            Check(true);
            var body=pool.GetPart<RenderPart>();
            body.Visible=false;
            Check(false);
            body.Visible=true;
            Check(true);
            Assert.True(zone.RemoveEntity(actor));
            paint.Dirty(X,Y);
            paint.Step();
            Assert.AreSame(open,paint.At(X,Y));
            water.Volume=1;
            paint.Dirty(X,Y);
            paint.Step();
            Assert.AreEqual(4,cells[index].r);
            Assert.AreEqual(1,cells[index].b,"Keep the surrounding wet turf after departure");
            Assert.AreNotSame(open,paint.At(X,Y));
            water.Volume=stock;
            actor=Add(visitor);
            zone.TileState.WriteCoating(X,Y,"water",3);
            Check(false);
            Assert.NotNull(paint.Mark);
        }

        [TestCase("Overworld.14.2.0",true)]
        [TestCase("Overworld.19.2.0",true)]
        [TestCase("Overworld.15.2.0",false)]
        public void SoddenReflectionBrineRenewalStillTracksTheLastFlask(string address,bool native)
        {
            zone=Attach(address);
            Add("Grass");
            var pool=Add("BrinePool");
            var liquid=pool.GetPart<LiquidPoolPart>();
            int stock=liquid.Volume;
            var cell=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            bool Same()=>env.RetainsPool(zone,X,Y);
            Assert.AreEqual(native,Same(),string.Join("/",pool.Tags.Keys)+" "+
                string.Join("/",pool.Parts.Select(p=>p.Name))+" "+string.Join("/",pool.IntProperties.Keys));
            if (!native) return;

            var full=paint.At(X,Y);
            Assert.NotNull(full);
            ZoneTileStateSystem.SeedTerrainSources(zone);
            Assert.True(Same());
            cell.IsVisible=false;
            Assert.False(Same());
            cell.IsVisible=true;
            var heat=pool.GetPart<ThermalPart>();
            float temp=heat.Temperature;
            heat.Temperature=heat.FreezeTemperature;
            Assert.False(Same());
            heat.Temperature=temp;
            var listener=new PaintCountPart();
            pool.AddPart(listener);
            Assert.False(Same());
            pool.RemovePart(listener);
            var actor=Add("Player");
            Assert.False(Same());
            Assert.True(zone.RemoveEntity(actor));
            Assert.True(Same());
            void Update(int amount)
            {
                liquid.Volume=amount;
                Assert.False(Same());
                paint.Renderer.MarkCellDirty(X,Y,"TileState");
                paint.Step();
                Assert.True(Same());
                Assert.AreEqual(amount,liquid.Volume);
                Assert.Null(paint.Mark);
            }
            Update(1);
            var low=paint.At(X,Y);
            Assert.AreNotSame(full,low);
            Update(0);
            Assert.AreNotSame(full,paint.At(X,Y));
            Assert.AreNotSame(low,paint.At(X,Y));
            Update(stock);
            Assert.AreSame(full,paint.At(X,Y));
            zone.TileState.WriteCoating(X,Y,"water",3);
            Assert.False(Same());
            paint.Renderer.MarkCellDirty(X,Y,"TileState");
            paint.Step();
            Assert.NotNull(paint.Mark);
            Assert.AreNotSame(full,paint.At(X,Y));
        }

        [Test]
        public void SoddenReflectionRechecksTheActualSourceAtEveryRenewal()
        {
            zone=Attach("Overworld.19.2.0");
            var grass=Add("Grass");
            var pool=Add("MirePool");
            var water=pool.GetPart<LiquidPoolPart>();
            var cell=zone.GetCell(X,Y);
            var state=zone.TileState.Get(X,Y);
            using var paint=new Paint(world,zone);
            paint.Step();
            var environment=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            Assert.True(environment.PaintingFen);
            bool Keep()=>environment.RetainsPool(zone,X,Y);
            bool Plain()=>FlatPixelSoddenTravelCatalog.PlainMire(pool,state,out _,out _);
            Assert.True(Plain(),string.Join("/",pool.Tags.Keys)+" "+string.Join("/",pool.Parts.Select(p=>p.Name)));
            Assert.True(Keep());
            int stock=water.Volume;
            var render=grass.GetPart<RenderPart>();
            int layer=render.RenderLayer;
            render.RenderLayer=300;
            Assert.False(Keep());
            render.RenderLayer=layer;
            var original=pool.GetPart<ThermalPart>();
            float ambient=original.Temperature;
            original.Temperature=original.FreezeTemperature;
            Assert.False(Plain());
            Assert.False(Keep());
            original.Temperature=ambient;
            pool.Tags["Solid"]="";
            Assert.False(Keep());
            pool.Tags.Remove("Solid");
            pool.Parts.Add(water);
            Assert.False(Keep());
            pool.Parts.RemoveAt(pool.Parts.Count-1);
            cell.IsVisible=false;
            Assert.False(Keep());
            cell.IsVisible=true;
            Assert.True(Keep());
            water.Volume=0;
            Assert.False(Keep());
            paint.Renderer.MarkCellDirty(X,Y,"TileState");
            paint.Step();
            Assert.AreEqual(0,water.Volume);
            Assert.False(environment.ShowsWater(zone,(Zone.Height-1-Y)*Zone.Width+X));
            Assert.True(Keep());
            water.Volume=stock;
            Assert.False(Keep());
            paint.Renderer.MarkCellDirty(X,Y,"TileState");
            paint.Step();
            Assert.True(environment.ShowsWater(zone,(Zone.Height-1-Y)*Zone.Width+X));
            zone.TileState.AddCharge(X,Y,1);
            Assert.False(Keep());
            paint.Step();
            Assert.NotNull(paint.Mark);
        }

        [TestCase("Overworld.17.2.0",40,8)]
        [TestCase("Overworld.15.2.0",41,10)]
        public void SoddenReflectionNoSecondContactOnTheStair(string address,int x,int y)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(address);
            manager.SetActiveZone(zone);
            Reveal(zone);
            var cell=zone.GetCell(x,y);
            Assert.Greater(ArchwayArt.FootHeight(cell),0);
            var player=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,x,y));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var relief=(PeatWorksRelief)Read(env,"_peatWorks");
            var tile=paint.DecorationAt(x,y);
            Assert.False(relief.IsActorFooting(tile) || relief.IsLitFooting(tile));
            Assert.True(MovementSystem.TryMove(player,zone,0,1));
            paint.Dirty(x,y);
            paint.Dirty(x,y+1);
            paint.Step();
            tile=paint.DecorationAt(x,y+1);
            Assert.True(relief.IsActorFooting(tile) || relief.IsLitFooting(tile));
        }

        [TestCase("Overworld.14.2.0","MirePool")]
        [TestCase("Overworld.17.0.0","BrinePool")]
        [TestCase("Overworld.14.2.0","BrinePool")]
        public void SoddenReflectionKeepsTheAnimalOutsideTheWaterFrames(string address,string pool)
        {
            zone=Attach(address);
            Add("Grass");
            Add(pool);
            using var paint=new Paint(world,zone);
            paint.Step();
            var wet=PeatWorksPalette.WetPage;
            var salt=PeatWorksPalette.SaltFrames;
            // Use the actual submitted sheet. Drowned Copse borrows the
            // horizontal brine strip. The other pools use a tall atlas.
            bool Admitted(Sprite sprite)
            {
                var rect=sprite.rect;
                int columns=sprite.texture.width/16,rows=sprite.texture.height/24;
                int x=(int)rect.x/16, y=(int)rect.y/24;
                if (rows==1 && columns==salt.z)
                    return pool=="BrinePool" && x>=salt.w && x<salt.w+4;
                if (columns!=wet.x || (rows!=wet.y && rows!=2*wet.y)) return false;
                int frame=columns*(y%(int)wet.y)+x;
                return pool=="MirePool" ? frame>=wet.z && frame<wet.w : frame>=salt.x && frame<salt.y;
            }
            var tile=paint.At(X,Y);
            Assert.True(Admitted(tile.sprite),tile.sprite.name);
            Add("Bandfrog");
            paint.Dirty(X,Y);
            paint.Step();
            Assert.False(Admitted(paint.At(X,Y).sprite));
            if (pool!="MirePool") return;
            using var palette=new PeatWorksPalette();
            foreach(int light in new[]{0, PeatWorksRelief.DuskSteps/2, PeatWorksRelief.DuskSteps})
            {
                palette.SetLight(light);
                for(int k=0;k<PeatWorksPalette.WaterPatterns;k++)
                {
                    var ripple=(PeatWorksRippleTile)palette.Get(PeatWorksPalette.Mire+16*k+15);
                    foreach (var sprite in ripple.Frames) Assert.True(Admitted(sprite),sprite.name);
                }
                Assert.False(Admitted(palette.Get(PeatWorksPalette.Toad).sprite));
            }
        }

        [TestCase("MirePool",false)]
        [TestCase("MirePool",true)]
        [TestCase("Reeds",false)]
        [TestCase("Reeds",true)]
        public void SoddenReflectionReleasesTheDepartingActorsPose(string surface,bool full)
        {
            zone=Attach("Overworld.17.2.0");
            Add("Grass");
            Add("Grass",X+1);
            Add(surface);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var layer=(Tilemap)Read(env,"_overlayTilemap");
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            var water=paint.At(X,Y);
            Assert.NotNull(water);
            var baseline=layer.GetTransformMatrix(pos);
            Assert.AreEqual(water.transform,baseline);

            var frog=Add("Bandfrog");
            paint.Dirty(X,Y);
            paint.Step();
            Assert.AreNotSame(water,paint.At(X,Y));
            // The actual low pose in the ridge walk, frame 88. Tile flags
            // let this drawn actor move independently of the world grid.
            var squash=Matrix4x4.TRS(new Vector3(0,-.04707f,0),Quaternion.identity,
                new Vector3(1.02251f,.93724f,1));
            layer.SetTransformMatrix(pos,squash);
            Assert.AreEqual(squash,layer.GetTransformMatrix(pos));
            Assert.True(zone.MoveEntity(frog,X+1,Y));
            if (full) paint.Renderer.MarkDirty();
            else { paint.Dirty(X,Y); paint.Dirty(X+1,Y); }
            paint.Step();
            Assert.AreSame(water,paint.At(X,Y));
            Assert.AreEqual(baseline,layer.GetTransformMatrix(pos));
            Assert.AreSame(frog,zone.GetCell(X+1,Y).GetTopVisibleObject());
            paint.Renderer.MarkDirty();
            paint.Step();
            Assert.AreEqual(baseline,layer.GetTransformMatrix(pos));
        }

        [TestCase("BrinePool",3)]
        [TestCase("MirePool",1)]
        public void SoddenReflectionJoinsOnlyTheDisclosedStock(string name,int water)
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            Add("Grass",X,Y-1);
            Add(name);
            var second=Add(name,X,Y-1);
            var liquid=second.GetPart<LiquidPoolPart>();
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var surface=Read(env,"shores");
            var cells=(Color32[])Read(surface,"cells");
            byte Water(int y)=>cells[(Zone.Height-1-y)*Zone.Width+X].r;
            void Check(int expected)
            {
                paint.Dirty(X,Y-1);
                paint.Step();
                Assert.AreEqual(water,Water(Y));
                Assert.AreEqual(expected,Water(Y-1));
            }
            Check(water);
            var c=zone.GetCell(X,Y-1);
            c.IsVisible=false;
            Check(0);
            int stock=liquid.Volume;
            liquid.Volume=0;
            Check(0);
            c.IsVisible=true;
            Check(0);
            liquid.Volume=stock;
            Check(water);
            second.GetPart<RenderPart>().VisualID="Special";
            Check(0);
            second.GetPart<RenderPart>().VisualID=null;
            Check(water);
            zone.TileState.WriteCoating(X,Y-1,"oil",3);
            Check(0);
            Assert.True(zone.RemoveEntity(second));
            Check(0);
        }

        [TestCase("Player")]
        [TestCase("Reedfrog")]
        public void SoddenReflectionKeepsTheDisclosedWorkingEndUnderAVisitor(string actor)
        {
            zone=Attach("Overworld.16.2.0");
            for(int x=X-1;x<=X+1;x++)Add("Grass",x);
            Add("Grass",X,Y+1);
            var wood=Add("Duckboard");
            var bank=Add("PeatBank",X+1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var surface=Read(env,"shores");
            var cells=(Color32[])Read(surface,"cells");
            byte Pen(int x)=>cells[(Zone.Height-1-Y)*Zone.Width+x].g;
            void Check(int board,int edge)
            {
                paint.Dirty(X,Y);
                paint.Dirty(X+1,Y);
                paint.Step();
                Assert.AreEqual(board,Pen(X));
                Assert.AreEqual(edge,Pen(X+1));
                Assert.AreEqual(0,Pen(X-1));
            }
            Check(18,17);
            var body=Add(actor);
            Check(18,17);
            Assert.True(zone.MoveEntity(body,X-1,Y));
            Check(18,17);
            zone.GetCell(X,Y).IsVisible=false;
            Check(0,17);
            zone.GetCell(X+1,Y).IsVisible=false;
            Check(0,0);
            zone.GetCell(X,Y).IsVisible=true;
            Check(18,0);
            Assert.True(zone.RemoveEntity(wood));
            zone.GetCell(X+1,Y).IsVisible=true;
            Check(0,17);
            Assert.True(zone.RemoveEntity(bank));
            Check(0,0);
        }

        [Test]
        public void SoddenReflectionVacantPoolAndTravelerUseTheSameMossyWood()
        {
            using var palette=new PeatWorksPalette();
            var pixels=(Color32[])Read(palette,"endpoints");
            int Start(int key)
            {
                var sprite=palette.Get(key).sprite;
                return (int)sprite.rect.y*sprite.texture.width+(int)sprite.rect.x;
            }
            foreach(int light in new[]{0,PeatWorksRelief.DuskSteps})
            {
                palette.SetLight(light);
                int stride=palette.Get(PeatWorksPalette.MossSnag).sprite.texture.width;
                for(int i=0;i<PeatWorksPalette.TreeCount;i++)
                {
                    int wood=0,limbs=0;
                    for(int col=0;col<3;col++)
                    {
                        int front=Start(PeatWorksPalette.MossSnag+i*9+3+col);
                        int rear=Start(PeatWorksPalette.MossBack+i*3+col);
                        int wet=Start(PeatWorksPalette.MossWet+i*3+col);
                        for(int y=0;y<24;y++)
                        for(int x=0;x<16;x++)
                        {
                            int k=y*stride+x;
                            var near=pixels[front+k];
                            var far=pixels[rear+k];
                            if (near.a!=0) limbs++;
                            if (far.a!=0) wood++;
                            if (!(near.a==0 ? far : near).Equals(pixels[wet+k]))
                                Assert.Fail($"Light {light}, shape {i}, column {col}, pixel {x},{y}");
                        }
                    }
                    Assert.Greater(wood,limbs,"Let the actor stand in front of the bole");
                    Assert.Positive(limbs);
                }
            }
        }

        [Test]
        public void SoddenReflectionRemovesAllSlicesWithTheTrunk()
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            Add("MirePool");
            Add("Grass",X,Y+1);
            var tree=Add("DeadTree",X,Y+1);
            using var paint=new Paint(world,zone);
            paint.Step();
            var crown=paint.BranchAt(X,Y-1);
            var overWater=paint.BranchAt(X,Y);
            Assert.True(crown);
            Assert.True(overWater);
            var root=zone.GetCell(X,Y+1);
            root.IsVisible=false;
            paint.Dirty(X,Y+1);
            paint.Step();
            Assert.IsNull(paint.BranchAt(X,Y));
            Assert.IsNull(paint.BranchAt(X,Y-1));
            root.IsVisible=true;
            paint.Dirty(X,Y+1);
            paint.Step();
            Assert.AreSame(overWater,paint.BranchAt(X,Y));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y+1);
            paint.Step();
            Assert.IsNull(paint.BranchAt(X,Y));
            Assert.IsNull(paint.BranchAt(X,Y-1));
        }

        [Test]
        public void SoddenReflectionSelectiveTwilightMatchesFullBlendOnBothSlopes()
        {
            using var palette=new PeatWorksPalette();
            using var reference=new PeatWorksPalette();
            // Include fine transparency, frames first encountered during
            // twilight, a dry tree, the foreground bole and wet soil.
            int[] keys={PeatWorksPalette.Meadow+72,PeatWorksPalette.Snag+3,
                PeatWorksPalette.WetWood+4,PeatWorksPalette.Bole+24,
                PeatWorksPalette.Slices+7,PeatWorksPalette.Ties+22,PeatWorksPalette.Bole+47};
            palette.SetLight(3);
            int count=1;
            palette.Get(keys[0]);
            foreach(int light in new[]{5,9,12,17,19,11,6,1})
            {
                palette.ShiftFenLight(light);
                reference.SetLight(light);
                if (count<keys.Length) count++;
                for (int j=0;j<count;j++) palette.Get(keys[j]);
                palette.FlushLight();
                for (int j=0;j<count;j++)
                {
                    Color[] ReadFrame(Tile t)
                    {
                        var r=t.sprite.rect;
                        return t.sprite.texture.GetPixels((int)r.x,(int)r.y,(int)r.width,(int)r.height);
                    }
                    CollectionAssert.AreEqual(ReadFrame(reference.Get(keys[j])),ReadFrame(palette.Get(keys[j])));
                }
            }
        }
        [Test]
        public void SoddenBranchReviewPlank()
        {
            zone=Attach("Overworld.16.2.0");
            Add("Grass",47,14); Add("Grass",47,15);
            var board=Add("Duckboard",47,14); Add("Duckboard",47,15);
            using var paint = new Paint(world,zone);
            paint.Step();
            var intact=paint.At(47,14); Assert.NotNull(intact);
            Assert.AreEqual(DestroyVerdict.Damaged,DestructionSystem.Damage(board,1,null,zone));
            paint.Step();
            var damaged=paint.At(47,14);
            paint.Renderer.MarkDirty(); paint.Step();
            var forced=paint.At(47,14);
            Assert.AreNotSame(intact,forced,"Distinct damaged art");
            Assert.AreSame(forced,damaged,"First hit changes the visible board without forced repaint. Still intact="+(damaged==intact));
        }

        [TestCase("Overworld.16.2.0",false)]
        [TestCase("Overworld.18.2.0",true)]
        public void SoddenBranchReviewEveryBand(string address,bool causeway)
        {
            zone=Attach(address);
            typeof(Zone).GetProperty(nameof(Zone.HasCauseway)).SetValue(zone,causeway);
            Add("Grass",47,14); Add("Grass",47,15);
            var timber=Add("Duckboard",47,14);
            Add("Duckboard",47,15);
            var part=timber.GetPart<DestructiblePart>();
            part.HP=part.MaxHP=20;
            using var paint=new Paint(world,zone);
            paint.Step();
            int band=0;
            for(int hp=19;hp>0;--hp)
            {
                var prior=paint.At(47,14);
                var passes=EnvironmentSpriteRenderer.Perf.IncrementalPasses;
                Assert.AreEqual(DestroyVerdict.Damaged,DestructionSystem.Damage(timber,1,null,zone));
                Assert.AreEqual(hp,part.HP);
                paint.Step();
                int next=DestructiblePart.DamageBand(hp,20);
                var shown=paint.At(47,14);
                Assert.AreEqual(next!=band,shown!=prior,"Wear at "+hp);
                Assert.AreEqual(passes+(next!=band?1:0),EnvironmentSpriteRenderer.Perf.IncrementalPasses);
                paint.Renderer.MarkDirty();
                paint.Step();
                Assert.AreSame(shown,paint.At(47,14));
                band=next;
            }
            Assert.AreEqual(5,band);
        }

        [Test]
        public void SoddenBranchReviewReed() => ReedWithVisitor("Player");

        [Test]
        public void SoddenBranchReviewOtherVisitor() => ReedWithVisitor("Reedfrog");

        void ReedWithVisitor(string visitor)
        {
            zone=Attach("Overworld.17.2.0");
            Add("Grass"); Add("Grass",X,Y+1);
            Add("MirePool",X,Y+1); var reed=Add("Reeds");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            byte Pen()=>((Color32[])Read(Read(env,"shores"),"cells"))[(Zone.Height-1-Y)*Zone.Width+X].g;
            Assert.AreEqual(16,Pen(),"Initial marker");
            var actor=Add(visitor);
            paint.Dirty(X,Y); paint.Step();
            int slot=(Zone.Height-1-Y)*Zone.Width+X;
            Assert.AreSame(reed,((EnvironmentSpriteRenderer)env).CoveredReed(zone,slot),"Still the same visible plant");
            Assert.NotNull(((Tilemap)Read(env,"undergrowth")).GetTile(new Vector3Int(X,Zone.Height-1-Y,0)),"Drawn underfoot");
            Assert.AreEqual(16,Pen(),"Reed marker under visible actor");
            var renderer=(EnvironmentSpriteRenderer)env;
            void Repaint(bool covered)
            {
                paint.Dirty(X,Y);
                paint.Step();
                Assert.AreEqual(covered?16:0,Pen());
                Assert.AreSame(covered ? reed:null,renderer.CoveredReed(zone,slot));
                var layer=(Tilemap)Read(env,"undergrowth");
                Assert.AreEqual(covered,layer.HasTile(new Vector3Int(X,Zone.Height-1-Y,0)));
            }
            zone.GetCell(X,Y).IsVisible=false;
            Repaint(false);
            zone.GetCell(X,Y).IsVisible=true;
            Repaint(true);
            Assert.True(zone.RemoveEntity(reed));
            Repaint(false);
            Assert.True(zone.RemoveEntity(actor));
            Repaint(false);
        }

        [TestCase("Player",0)]
        [TestCase("Reedfrog",2)]
        public void SoddenBranchReviewDisclosedReedAtFirstPaint(string visitor,int form)
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass"); Add("Grass",X,Y+1); Add("MirePool",X,Y+1);
            var reed=Add("Reeds");
            reed.SetIntProperty(SoddenCompositionPlan.ReedFormKey,form);
            var actor=Add(visitor);
            var ink=reed.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            int slot=pos.y*Zone.Width+pos.x;
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();

            TileBase Check(bool seen)
            {
                paint.Step();
                var mask=(Color32[])Read(Read(env,"shores"),"cells");
                Assert.AreEqual(seen?16:0,mask[slot].g);
                Assert.AreSame(seen ? reed : null,env.CoveredReed(zone,slot));
                var layer=(Tilemap)Read(env,"undergrowth");
                var tile=layer?.GetTile(pos);
                Assert.AreEqual(seen,tile!=null);
                return tile;
            }

            var first=Check(true);
            ink.Visible=false;
            paint.Dirty(X,Y); Check(false);
            ink.Visible=true;
            paint.Dirty(X,Y); Assert.AreSame(first,Check(true));
            ink.RenderString="?";
            paint.Dirty(X,Y); Check(false);
            ink.RenderString="|";
            paint.Renderer.MarkDirty();
            Assert.AreSame(first,Check(true));
            Assert.True(zone.RemoveEntity(actor));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(first,paint.At(X,Y));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SoddenBranchReviewBridgeTint(bool brine) => CheckDistantSpan(brine,6040);

        [TestCase(true)]
        [TestCase(false)]
        public void SoddenBranchReviewDawn(bool brine) => CheckDistantSpan(brine,11950);

        private void CheckDistantSpan(bool brine,int start)
        {
            var prior=TurnManager.Active;
            try
            {
                zone=Attach("Overworld.18.2.0");
                var plan=new UpperLevelLayout();
                Assert.True(plan.TryAddSurface(X+6,Y,UpperSupport.Solid));
                Assert.True(plan.TryAddSurface(X+7,Y,UpperSupport.Span));
                Assert.True(plan.TryAddStair(X+5,Y,X+6,Y));
                Assert.True(zone.TryInstallUpperLevel(plan));
                typeof(Zone).GetProperty(nameof(Zone.HasCauseway)).SetValue(zone,true);
                foreach(var c in zone.UpperCells)c.IsVisible=c.Explored=true;
                Add("Grass");
                if(brine) Add("BrinePool");
                var actor=Add("Player");
                using var paint=new Paint(world,zone);
                var clock=new TurnManager();
                void TimeAt(int tick)=>typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock,tick);
                TimeAt(start);
                paint.Renderer.PlayerEntity=actor;
                paint.Renderer.FovRadius=15;
                paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                var layer=(Tilemap)Read(env,"masonry");
                var pos=new Vector3Int(X+7,Zone.Height-1-Y,0);
                Assert.True(layer.HasTile(pos),"Deck installed");
                if(brine) Assert.AreEqual(3,((Color32[])Read(Read(env,"shores"),"cells"))[(Zone.Height-1-Y)*Zone.Width+X].r,"Visible brine");
                var before=layer.GetColor(pos);
                TimeAt(start+10);
                Assert.AreNotEqual(PeatWorksRelief.LightStep(start),PeatWorksRelief.LightStep(start+10));
                paint.Step();
                var step=layer.GetColor(pos);
                paint.Renderer.MarkDirty();paint.Step();
                var forced=layer.GetColor(pos);
                Assert.AreNotEqual(before,forced,"Control lighting changed");
                Assert.AreEqual(forced,step,"Initial tint "+before+" after a wait in brine="+brine);
            }
            finally {typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior);}
        }
    }
}
