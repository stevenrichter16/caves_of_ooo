using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    // Reuse the submitted-grid fixture, including the real dirty queue,
    // foreground branches and the two levels. No reveal in production.
    public sealed partial class FlatPixelSoddenTravelTests
    {
        sealed class TintedGrowth : ExaminablePart
        {
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "Render") e.SetParameter("ColorString", "&R");
                return true;
            }
        }

        Paint SecondWalk(string id)
        {
            zone=manager.GetZone(id);
            manager.SetActiveZone(zone);
            Reveal(zone);
            if (zone.UpperLayout!=null)
                foreach (var c in zone.UpperCells) c.Explored=c.IsVisible=true;
            Assert.True(GroveSite.Read(zone).Current);
            return new Paint(world,zone);
        }

        static int NativeIndex(Tile tile)
        {
            Assert.True(tile && tile.sprite);
            Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size);
            Assert.AreEqual(new Vector2(8,12),tile.sprite.pivot);
            Assert.AreEqual(FilterMode.Point,tile.sprite.texture.filterMode);
            return PeatWorksPalette.LocalFrame(tile.sprite.rect);
        }

        static void SameAfterRepaint(Paint paint,int x,int y)
        {
            var body=paint.At(x,y);
            var ground=paint.GroundAt(x,y);
            var shoulder=paint.BranchAt(x,y-1);
            paint.Renderer.MarkDirty("Compare disclosed grove draws");
            paint.Step();
            Assert.AreSame(body,paint.At(x,y),"Owner");
            Assert.AreSame(ground,paint.GroundAt(x,y),"Bed");
            Assert.AreSame(shoulder,paint.BranchAt(x,y-1),"Projection");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroveSecondWalkNeitherHalfOfThePipeCanLightTheOther(bool lower)
        {
            using var paint=SecondWalk("Overworld.0.5.0");
            int y=lower ? 17 : 16, other=33-y;
            var seat=zone.GetCell(44,y);
            var post=seat.Objects.Single(e=>e.BlueprintName=="MycelialColumn");
            var light=post.GetPart<LightSourcePart>();
            var hp=post.GetPart<DestructiblePart>();
            paint.Step();
            Tile Joined() => paint.At(44,other);
            var start=Joined();
            Assert.That(NativeIndex(start),Is.InRange(PeatWorksPalette.Pipe,PeatWorksPalette.PipeEnd-1));
            Assert.AreEqual(8,((SeasonalStandTile)start).breeze.Distinct().Count());
            void Redraw() { paint.Dirty(44,y); paint.Step(); }
            long full=EnvironmentSpriteRenderer.Perf.FullPasses;
            light.Enabled=false;
            Redraw();
            var single=Joined();
            Assert.AreNotSame(start,single);
            Assert.That(NativeIndex(single),Is.InRange(PeatWorksPalette.Pillar,PeatWorksPalette.ColdPillar-1));
            light.Enabled=true;
            Redraw();
            Assert.AreSame(start,Joined());
            int before=hp.HP;
            hp.HP=1;
            Redraw();
            Assert.AreSame(single,Joined());
            hp.HP=before;
            Redraw();
            Assert.AreSame(start,Joined());
            seat.IsVisible=false;
            Redraw();
            Assert.AreSame(single,Joined());
            seat.IsVisible=true;
            Redraw();
            Assert.AreSame(start,Joined());
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
            Assert.True(zone.RemoveEntity(post));
            Redraw();
            Assert.AreSame(single,Joined());
            SameAfterRepaint(paint,44,other);
        }

        [Test]
        public void GroveSecondWalkLipFollowsTheSurvivingSocketsAndTheirOwnSky()
        {
            using var paint=SecondWalk("Overworld.3.9.0");
            var seat=zone.GetCell(45,17);
            var growth=seat.Objects.Single(e=>e.BlueprintName=="FruitingBody");
            var hp=growth.GetPart<DestructiblePart>();
            paint.Step();
            int Frame(int x,bool upper) => NativeIndex(upper ? paint.BranchAt(x,16) : paint.At(x,17));
            void CheckEdges(bool cut)
            {
                foreach(bool high in new[]{false,true})
                {
                    Assert.AreEqual(PeatWorksPalette.CorbelFrame(6,1,high,cut?2:0),Frame(44,high));
                    Assert.AreEqual(PeatWorksPalette.CorbelFrame(6,3,high,cut?1:0),Frame(46,high));
                }
            }
            CheckEdges(false);
            long full=EnvironmentSpriteRenderer.Perf.FullPasses;
            void Redraw(int y=17) { paint.Dirty(45,y); paint.Step(); }
            int before=hp.HP;
            hp.HP=1;
            Redraw();
            Assert.False(paint.BranchAt(45,16));
            CheckEdges(true);
            hp.HP=before;
            Redraw();
            CheckEdges(false);
            seat.IsVisible=false;
            Redraw();
            Assert.False(paint.BranchAt(45,16));
            CheckEdges(true);
            seat.IsVisible=true;
            Redraw();
            CheckEdges(false);
            zone.GetCell(45,16).IsVisible=false;
            Redraw(16);
            Assert.False(paint.BranchAt(45,16));
            zone.GetCell(45,16).IsVisible=true;
            Redraw(16);
            Assert.AreEqual(PeatWorksPalette.CorbelFrame(6,2,true,0),Frame(45,true));
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
            Assert.True(zone.RemoveEntity(growth));
            Redraw();
            CheckEdges(true);
            Assert.False(paint.BranchAt(45,16));
            SameAfterRepaint(paint,44,17);
            SameAfterRepaint(paint,46,17);
        }

        [Test]
        public void GroveSecondWalkTheTwoLowOpeningsPassContinuouslyThroughMidnight()
        {
            float Rake(int tick)=>GroveImprint.LowSun(tick);
            Assert.Greater(Rake(610),.95f);
            Assert.Zero(Rake(3010));
            Assert.Less(Rake(6010),-.8f);
            Assert.Zero(Rake(9010));
            Assert.AreEqual(Rake(0),Rake(WorldClock.DayLengthTicks),.0001f);
            for (int t=0;t<WorldClock.DayLengthTicks;t+=10)
                Assert.Less(Mathf.Abs(Rake(t+10)-Rake(t)),.02f,$"Light jumped on turn {t}");
        }

        [Test]
        public void GroveSecondWalkFenLipsMeetAtDifferentHeightsAndSeparateAtTheSightLine()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var grove=(PeatWorksRelief)Read(env,"_peatWorks");
            var print=grove.FloorPrint;
            const int y=14;
            int last=0, peak=0;
            for (int x=40;x<=44;x++)
            {
                int frame=print.ShelfProfile(x,y);
                int joins=x==40 ? 6 : x==44 ? 8 : 10;
                Assert.AreEqual(PeatWorksPalette.GillFrame(frame,joins),NativeIndex(paint.At(x,y)));
                Assert.AreEqual(last,frame/3,"Two sides of a vertical seam");
                last=frame%3;
                peak=Mathf.Max(peak,last);
            }
            Assert.Zero(last);
            Assert.Positive(peak,"The strand should not repeat a single corner from end to end");
            void Check(bool visible)
            {
                zone.GetCell(42,y).IsVisible=visible;
                paint.Dirty(42,y);
                paint.Step();
                Assert.AreEqual(PeatWorksPalette.GillFrame(print.ShelfProfile(41,y),visible ? 10 : 8),
                    NativeIndex(paint.At(41,y)));
                Assert.AreEqual(PeatWorksPalette.GillFrame(print.ShelfProfile(43,y),visible ? 10 : 2),
                    NativeIndex(paint.At(43,y)));
                SameAfterRepaint(paint,41,y);
                SameAfterRepaint(paint,43,y);
            }
            Check(false);
            Check(true);
        }

        [Test]
        public void GroveSecondWalkTheMirrorNeedsVisibleUnfrozenWaterAndKeepsItsBearing()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            const int x=32, y=18;
            var water=zone.TileState;
            var cell=zone.GetCell(x,y);
            Assert.AreEqual(ZoneTileState.Permanent,water.CoatingTurns(x,y,"water"));
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var grove=(PeatWorksRelief)Read(env,"_peatWorks");
            var sky=grove.FloorPrint.Roof;
            var upload=sky.updateCount;
            var wet=paint.GroundAt(x,y);
            Assert.AreEqual(PeatWorksPalette.FenWater(0,x,y),NativeIndex(wet));
            // This is the mask sampled by FoliageWind, in tilemap order.
            byte Profile() => ((Color32[])Read(env,"windArt"))[(Zone.Height-1-y)*Zone.Width+x].r;
            void Check(bool live)
            {
                paint.Dirty(x,y);
                paint.Step();
                Assert.AreEqual(live,(Profile()&15)==10);
                if(live) Assert.AreSame(wet,paint.GroundAt(x,y));
                Assert.AreSame(sky,grove.FloorPrint.Roof);
                Assert.AreEqual(upload,sky.updateCount,"The overhead wood follows the site, not the pool.");
            }
            Check(true);
            cell.IsVisible=false;
            Check(false);
            Assert.Zero(Profile());
            Assert.True(water.RemoveCoating(x,y,"water"));
            Check(false);
            cell.IsVisible=true;
            Check(false);
            water.WriteCoating(x,y,"water",ZoneTileState.Permanent);
            Check(true);
            water.AddCold(x,y,5);
            Check(false);
            water.AddCold(x,y,-5);
            Check(true);
            SameAfterRepaint(paint,x,y);
        }

        [Test]
        public void GroveSecondWalkSpentWaterStopsWithoutReplacingTheMoss()
        {
            using var paint=SecondWalk("Overworld.0.5.0");
            var source=zone.GetCell(52,12).Objects.Single(e=>e.BlueprintName=="GroveSeep");
            var pool=source.GetPart<LiquidPoolPart>();
            paint.Step();
            var wet=paint.At(52,12);
            var soil=paint.GroundAt(52,12);
            Assert.AreEqual(PeatWorksPalette.RisingWater,NativeIndex(wet));
            Assert.AreEqual(6,((SeasonalStandTile)wet).breeze.Distinct().Count());
            Assert.AreEqual(PeatWorksPalette.SourceBed,NativeIndex(soil));
            Assert.IsInstanceOf<ForestFloorTile>(soil);
            pool.Volume=0;
            paint.Dirty(52,12);
            paint.Step();
            var spent=paint.At(52,12);
            Assert.AreSame(soil,paint.GroundAt(52,12));
            Assert.AreEqual(PeatWorksPalette.StillWater,NativeIndex(spent));
            Assert.IsNotInstanceOf<SeasonalStandTile>(spent);
            Assert.AreEqual(ZoneTileState.Permanent,zone.TileState.CoatingTurns(52,12,"water"));
            SameAfterRepaint(paint,52,12);
            zone.TileState.WriteCoating(52,12,"oil",3);
            paint.Dirty(52,12);
            paint.Step();
            Assert.AreNotSame(soil,paint.GroundAt(52,12));
            Assert.AreNotSame(spent,paint.At(52,12));
        }

        [Test]
        public void GroveSecondWalkSleeveTraversesThreeRealRowsAndThePurseCanLeave()
        {
            using var paint=SecondWalk("Overworld.1.1.0");
            // Purses are rolled from eligible rows. The first visit from
            // the title screen need not pick the same row as this fixture.
            foreach (var cache in zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CompostCache"
                && zone.LevelOf(e)==WalkLevel.Ground).ToArray())
                Assert.True(zone.RemoveEntity(cache));
            paint.Step();
            var pieces=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="CompostRow")
                .Select(e=>zone.GetEntityCell(e)).Where(c=>c.Level==WalkLevel.Ground && paint.At(c.X,c.Y))
                .Where(c=>NativeIndex(paint.At(c.X,c.Y))-PeatWorksPalette.TendedBed-48 is >=8 and <=10)
                .OrderBy(c=>c.X).ToArray();
            Assert.AreEqual(3,pieces.Length);
            for(int i=0;i<3;i++)
            {
                Assert.AreEqual(pieces[0].X+i,pieces[i].X);
                Assert.AreEqual(pieces[0].Y,pieces[i].Y);
                Assert.AreEqual(PeatWorksPalette.TendedBed+56+i,NativeIndex(paint.At(pieces[i].X,pieces[i].Y)));
            }
            int x=pieces[1].X, y=pieces[1].Y;
            var seam=paint.At(x,y);
            var purse=Add("CompostCache",x,y);
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreEqual(PeatWorksPalette.TendedPocket+3,NativeIndex(paint.At(x,y)));
            Assert.True(zone.RemoveEntity(purse));
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreSame(seam,paint.At(x,y));
            SameAfterRepaint(paint,x,y);
            pieces[1].IsVisible=false;
            paint.Dirty(x,y);
            paint.Step();
            Assert.AreEqual(PeatWorksPalette.TendedBed+16+8,NativeIndex(paint.At(x-1,y)));
            Assert.AreEqual(PeatWorksPalette.TendedBed+32+10,NativeIndex(paint.At(x+1,y)));
            SameAfterRepaint(paint,x-1,y);
        }

        [Test]
        public void GroveSecondWalkNativeJointsStayOpaqueAndTimingsShareBothPages()
        {
            using var palette=new PeatWorksPalette();
            var pixels=(Color32[])Read(palette,"endpoints");
            int pitch=palette.BladeHeights.width;
            int count=pixels.Length/(2*16*24);
            Color32 Texel(int id,int x,int y)
                => pixels[(id/32*24+23-y)*pitch+id%32*16+x];
            foreach(int page in new[]{0,count})
            {
                palette.SetLight(page==0 ? 0 : PeatWorksRelief.DuskSteps);
                for(int f=0;f<3;f++)
                {
                    int north=PeatWorksPalette.PipeFrame(f,false);
                    int south=PeatWorksPalette.PipeFrame(f,true);
                    var a=(SeasonalStandTile)palette.Get(north);
                    var b=(SeasonalStandTile)palette.Get(south);
                    Assert.AreEqual(a.speed,b.speed);
                    Assert.AreEqual(8,a.breeze.Length);
                    Assert.AreEqual(8,b.breeze.Length);
                    for(int t=0;t<a.breeze.Length;t++)
                    {
                        int links=0;
                        for(int x=0;x<16;x++)
                            if(Texel(page+north+t,x,23).a==255 && Texel(page+south+t,x,0).a==255) ++links;
                        Assert.GreaterOrEqual(links,2,$"Join {f} phase {t}");
                    }
                }
                // The gold hood overlaps the next row on the upper bank.
                // Leave soil below the clasp on both atlas pages, including
                // when a harvest has just opened one side of the course.
                for (int links=0; links<4; ++links)
                {
                    int bag=page+PeatWorksPalette.TendedPocket+links;
                    int bed=page+PeatWorksPalette.TendedBed+PeatWorksPalette.CourseCount*links+15;
                    Assert.AreNotEqual(Texel(bag,6,9),Texel(bed,6,9));
                    for (int y=14; y<24; ++y)
                    for (int x=0; x<16; ++x)
                        Assert.AreEqual(Texel(bed,x,y),Texel(bag,x,y),$"Hood clearance at {x},{y}");
                }
                for(int y=12;y<=21;y++)
                {
                    int baseId=page+PeatWorksPalette.TendedBed;
                    Color32 seam=Texel(page+PeatWorksPalette.TendedPocket+3,15,y);
                    Assert.AreEqual(255,seam.a);
                    for(int v=0;v<16;v++)
                    {
                        // The three pieces of cloth show a different material
                        // above the furrow. The underside still goes through.
                        if (v>=8 && v<=10 && y<19) continue;
                        Assert.AreEqual(seam,Texel(baseId+32+v,15,y),$"right {v} row {y}");
                        Assert.AreEqual(seam,Texel(baseId+16+v,0,y),$"left {v} row {y}");
                        Assert.Zero(Texel(baseId+v,0,y).a);
                        Assert.Zero(Texel(baseId+v,15,y).a);
                    }
                }
            }
        }

        [TestCase(WalkLevel.Ground)]
        [TestCase(WalkLevel.Upper)]
        public void GroveSecondWalkSpeakerGivesOnlyWhatItHolds(WalkLevel level)
        {
            // The detached seed-65 Mossreach guarantees both seats. The
            // spring bank in the standalone game depends on population.
            using var paint=SecondWalk("Overworld.7.3.0");
            var singer=zone.GetReadOnlyEntities().Single(e=>e.BlueprintName=="ChoirTendril"
                && zone.LevelOf(e)==level);
            var seat=zone.GetEntityCell(singer);
            int x=seat.X,y=seat.Y;
            if (level==WalkLevel.Ground) Assert.True(zone.TileState.HasCoating(x,y,"water"));
            var pack=singer.GetPart<InventoryPart>();
            foreach (var old in pack.Objects.ToArray()) Assert.True(pack.RemoveObject(old));
            var ore=content.Factory.CreateEntity("ChoirIron");
            int wet=level==WalkLevel.Ground ? PeatWorksPalette.VoiceFrames : 0;
            var environment=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Tile Drawn() => level==WalkLevel.Ground ? paint.At(x,y) :
                ((Tilemap)Read(environment,"upperObjects")).GetTile<Tile>(new Vector3Int(x,Zone.Height-1-y,0));
            void Check(bool full)
            {
                var first=Drawn();
                Assert.AreEqual((full?PeatWorksPalette.Offering:PeatWorksPalette.Listener)+wet,NativeIndex(first));
                Assert.True(environment.TryGetFlatSubjectSprite(zone,singer,x,y,out var portrait,out _));
                Assert.AreSame(first.sprite,portrait);
                Assert.AreEqual(full?1:0,pack.Objects.Count);
            }
            paint.Step();
            Check(false);
            long passes=EnvironmentSpriteRenderer.Perf.FullPasses;
            Assert.True(pack.AddObject(ore));
            Assert.True(ChoirOffering.CanOffer(singer));
            paint.Step();
            Check(true);
            var full=Drawn();
            Assert.AreSame(full.sprite,environment.AfterChoirOffering(zone,singer,seat),"Refused or still holding");
            Assert.True(pack.RemoveObject(ore));
            var reply=environment.AfterChoirOffering(zone,singer,seat);
            Assert.AreEqual(PeatWorksPalette.Listener+wet,PeatWorksPalette.LocalFrame(reply.rect));
            Assert.AreSame(full,Drawn(),"Reading a reply cannot repaint the world");
            paint.Step();
            Check(false);
            Assert.AreSame(reply,Drawn().sprite);
            seat.IsVisible=false;
            Assert.IsNull(environment.AfterChoirOffering(zone,singer,seat));
            paint.Dirty(x,y);
            paint.Step();
            var hidden=Drawn();
            Assert.True(pack.AddObject(ore));
            paint.Step();
            Assert.AreSame(hidden,Drawn());
            seat.IsVisible=true;
            paint.Dirty(x,y);
            paint.Step();
            Check(true);
            Assert.AreEqual(passes,EnvironmentSpriteRenderer.Perf.FullPasses);
            paint.Renderer.MarkDirty("Same gesture after full paint");
            paint.Step();
            Check(true);
        }

        [Test]
        public void GroveSecondWalkNativeEyesAndTheTwoRootContacts()
        {
            using var palette=new PeatWorksPalette();
            var pixels=(Color32[])Read(palette,"endpoints");
            int pitch=palette.BladeHeights.width;
            int count=pixels.Length/(2*16*24);
            Color32 Texel(int id,int x,int y)
                => pixels[(id/32*24+23-y)*pitch+id%32*16+x];
            foreach(int page in new[]{0,count})
            {
                palette.SetLight(page==0 ? 0 : PeatWorksRelief.DuskSteps);
                int hulk=page+PeatWorksPalette.MossHulk, lash=page+PeatWorksPalette.Lasher;
                Assert.AreEqual(new Color32(249,255,101,255),Texel(hulk,6,9));
                Assert.AreEqual(Texel(hulk,6,9),Texel(hulk,9,9));
                Assert.Greater(Texel(lash,11,8).g,214);
                Assert.Zero(Texel(lash,6,5).a,"Keep the bend of the lash open");
                Assert.Zero(Texel(hulk,4,14).a,"Left elbow");
                Assert.Zero(Texel(hulk,11,14).a,"Right elbow");
                for (int type=0;type<4;type++)
                {
                    int frame=PeatWorksPalette.Listener+type*PeatWorksPalette.VoiceFrames;
                    var tile=(SeasonalStandTile)palette.Get(frame);
                    Assert.AreEqual(3,tile.speed);
                    Assert.AreEqual(8,tile.breeze.Length);
                    Assert.AreEqual(8,tile.breeze.Distinct().Count());
                    for(int t=0;t<tile.breeze.Length;t++)
                    {
                        int slot=frame+page+t;
                        Assert.AreEqual(frame+t,PeatWorksPalette.LocalFrame(tile.breeze[t].rect));
                        Assert.AreEqual(type>=2,Texel(slot,3,14).r>160,"Closed hand versus live gift");
                        for(int x=0;x<16;x++)
                        for(int y=19;y<24;y++)
                            if ((type&1)==0 || y!=21)
                                Assert.AreEqual(Texel(frame+page,x,y),Texel(slot,x,y),"Pinned root");
                    }
                }
            }
        }

        [TestCase("Overworld.0.5.0")]
        [TestCase("Overworld.7.3.0")]
        [TestCase("Overworld.3.9.0")]
        [TestCase("Overworld.6.2.0")]
        public void GroveSecondWalkDryStandsMatchTheIndependentSelector(string id)
        {
            using var paint=SecondWalk(id);
            var pass=new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            Assert.True(pass.GroveStand);
            var material=pass.GrovelandsMaterials;
            int stands=0, beds=0;
            Cell first=null;
            foreach (Cell cell in zone.Cells)
            {
                int x=cell.X,y=cell.Y;
                if (!world.TryResolveFallback(zone,x,y,out var picked)) continue;
                if (material.TryDryStand(zone,cell,picked,out var stand))
                {
                    Assert.True(world.TryResolvePresentation(zone,x,y,out var slow));
                    Assert.AreEqual(slow,stand,$"{picked.Owner.BlueprintName} at {x},{y}");
                    stands++;
                }
                else if (material.TryBareNeighbor(zone,cell,picked.Owner,out var ground))
                {
                    Assert.True(world.TryResolvePresentation(zone,x,y,out var slow));
                    Assert.True(slow.LocalGround && !slow.Remembered && !slow.NativeForeground);
                    Assert.IsNull(slow.ForegroundTile);
                    Assert.IsNull(slow.GroundDecorationTile);
                    Assert.AreSame(slow.GroundTile,ground.GroundTile);
                    Assert.AreSame(slow.Owner,ground.Owner);
                    Assert.AreEqual(slow.GroundColor,ground.GroundColor);
                    Assert.AreEqual(slow.GroundKind,ground.GroundKind);
                    beds++;
                    first??=cell;
                }
            }
            TestContext.Out.WriteLine($"{id} {stands} stands and {beds} bare beds");
            Assert.Greater(stands,0);
            Assert.Greater(beds,0);
            var grass=first.Objects[0];
            bool Eligible()=>material.TryBareNeighbor(zone,first,grass,out _);
            Assert.True(Eligible());
            first.IsVisible=false;
            Assert.False(Eligible(),"Through fog");
            first.IsVisible=true;
            var item=Add("Dagger",first.X,first.Y);
            Assert.False(Eligible(),"Covered");
            zone.RemoveEntity(item);
            Assert.True(Eligible());
            var extra=new PaintCountPart();
            grass.AddPart(extra);
            Assert.False(Eligible(),"Custom renderer");
            grass.RemovePart(extra);
            Assert.True(Eligible());
            zone.TileState.AddHeat(first.X,first.Y,25);
            Assert.False(Eligible(),"Hazard");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroveSecondWalkSingleBedChecksLiveCustodySightAndCoating(bool flooded)
        {
            using var paint = SecondWalk("Overworld.7.3.0");
            var pass = new FlatPixelGreyboxCatalog.PaintArt(world,zone);
            var material = pass.GrovelandsMaterials;
            var cell = zone.Cells.Cast<Cell>().First(c =>
                zone.TileState.HasCoating(c.X,c.Y,"water") == flooded && material.TrySingleBed(zone,c.X,c.Y,out _));
            int x = cell.X, y = cell.Y;
            var grass = cell.Objects[0];
            bool Accepted() => material.TrySingleBed(zone,x,y,out _);
            void CheckBed()
            {
                Assert.True(material.TrySingleBed(zone,x,y,out var bed));
                Assert.True(world.TryResolveFallback(zone,x,y,out var glyph));
                Assert.True(world.TryResolvePresentation(zone,x,y,out var slow));
                Assert.AreSame(glyph.Owner,bed.Owner);
                Assert.AreEqual(glyph.Remembered,bed.Remembered);
                Assert.AreEqual(glyph.ForegroundColor,bed.ForegroundColor);
                Assert.AreEqual(glyph.BlocksMovement,bed.BlocksMovement);
                Assert.AreSame(slow.GroundTile,bed.GroundTile);
                Assert.AreEqual(slow.GroundKind,bed.GroundKind);
                Assert.AreEqual(slow.GroundColor,bed.GroundColor);
                Assert.IsNull(bed.ForegroundTile);
            }
            CheckBed();
            var item = Add("Dagger",x,y);
            Assert.False(Accepted());
            zone.RemoveEntity(item);
            Assert.True(FlatPixelGrovelandsMaterialsCatalog.PlainGrassParts(grass));
            var original = grass.Parts[2];
            grass.Parts[2] = new TintedGrowth();
            Assert.False(FlatPixelGrovelandsMaterialsCatalog.PlainGrassParts(grass));
            Assert.False(Accepted());
            grass.Parts[2] = new StackerPart();
            Assert.False(Accepted(),"Same length, different parts");
            grass.Parts[2] = original;
            grass.SetTag("Item");
            Assert.False(Accepted());
            grass.Tags.Remove("Item");
            CheckBed();
            if (flooded)
            {
                zone.TileState.AddCold(x,y,5);
                Assert.False(Accepted(),"Frozen surface");
                zone.TileState.AddCold(x,y,-5);
                CheckBed();
            }
            zone.TileState.AddHeat(x,y,25);
            Assert.False(Accepted(),"Visible hazard");
            cell.IsVisible = false;
            CheckBed();
            cell.Explored = false;
            Assert.False(Accepted(),"Unknown");
        }

        [Test]
        public void GroveSecondWalkTwilightIsByteExactOnTheSharedPage()
        {
            using var palette = new PeatWorksPalette();
            var source = (Color32[])Read(palette,"endpoints");
            var sheet = (Texture2D)Read(palette,"twilight");
            const int end = PeatWorksRelief.DuskSteps;
            for (int s = 0; s <= end; ++s)
            {
                palette.SetWalkingLight(s);
                var actual = sheet.GetPixelData<Color32>(0);
                Assert.AreEqual(source.Length,2*actual.Length);
                for (int i = 0; i < actual.Length; ++i)
                {
                    // All pixels at the extremes and midpoint. Rotate the
                    // sample on other pages, including transparent fringes.
                    if (s > 1 && s < end-1 && s != end/2 && (i+s)%23 != 0) continue;
                    var a = source[i];
                    var b = source[i+actual.Length];
                    var p = actual[i];
                    if (s == 0 || s == end)
                    {
                        var expected = s == 0 ? a : b;
                        if (p.r != expected.r || p.g != expected.g || p.b != expected.b || p.a != expected.a)
                            Assert.Fail($"Sun endpoint {s} differs at pixel {i}");
                        continue;
                    }
                    int day = end-s;
                    if (a.a == 0) { a.r=b.r; a.g=b.g; a.b=b.b; }
                    else if (b.a == 0) { b.r=a.r; b.g=a.g; b.b=a.b; }
                    if (p.r != (a.r*day+b.r*s)/end || p.g != (a.g*day+b.g*s)/end ||
                        p.b != (a.b*day+b.b*s)/end || p.a != (a.a*day+b.a*s)/end)
                        Assert.Fail($"Twilight step {s} differs at pixel {i}");
                }
            }
        }

        [Test]
        public void GroveSecondWalkStationaryTwilightRefreshesTheStairAndKeepsStructuralInvalidations()
        {
            var prior = TurnManager.Active;
            try
            {
                using var paint = SecondWalk("Overworld.7.3.0");
                var foot = zone.Cells.Cast<Cell>().First(c => !c.IsFoundation && !c.BlocksMovement()
                    && zone.UpperLayout.TryStair(c.X,c.Y,out _));
                var clock = new TurnManager();
                var ticks = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                paint.Renderer.PlayerEntity = Add("Player",foot.X,foot.Y);
                paint.Renderer.FovRadius = 8;
                ticks.SetValue(clock,610);
                paint.Step();
                var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                var land = (PeatWorksRelief)Read(env,"_peatWorks");
                var deck = (Tilemap)Read(env,"masonry");
                var at = zone.UpperCells.Where(c=>c.IsVisible)
                    .Select(c=>new Vector3Int(c.X,Zone.Height-1-c.Y,0)).First(deck.HasTile);
                var initial = deck.GetColor(at);
                var full = EnvironmentSpriteRenderer.Perf.FullPasses;
                var before = land.Step;
                ticks.SetValue(clock,660);
                paint.Step();
                Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
                Assert.AreNotEqual(before,land.Step);
                Assert.AreEqual(PeatWorksRelief.LightStep(660),land.Step);
                var color = deck.GetColor(at);
                Assert.AreNotEqual(initial,color,"The disclosed upper surface must follow the sky.");
                var ground = paint.GroundAt(foot.X,foot.Y);
                paint.Renderer.MarkDirty("Force a fresh stair");
                paint.Step();
                Assert.AreEqual(color,deck.GetColor(at));
                Assert.AreSame(ground,paint.GroundAt(foot.X,foot.Y));
                ticks.SetValue(clock,760);
                paint.Renderer.MarkDirty("Wall.Layout");
                paint.Step();
                Assert.AreEqual(full+2,EnvironmentSpriteRenderer.Perf.FullPasses);
                Assert.AreEqual(PeatWorksRelief.LightStep(760),land.Step);
                ticks.SetValue(clock,3010);
                paint.Step();
                Assert.AreEqual(full+2,EnvironmentSpriteRenderer.Perf.FullPasses);
                Assert.Zero(land.Step);
                var noon = deck.GetColor(at);
                paint.Renderer.MarkDirty("Observe the whole midday stair");
                paint.Step();
                Assert.AreEqual(noon,deck.GetColor(at));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test]
        public void GroveSecondWalkOnlyDisclosedCrownsWakeWhenTheNightBandStarts()
        {
            var prior = TurnManager.Active;
            try
            {
                using var paint = SecondWalk("Overworld.0.5.0");
                var clock = new TurnManager();
                var ticks = typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                paint.Renderer.PlayerEntity = Add("Player",42,12);
                paint.Renderer.FovRadius = 999;
                ticks.SetValue(clock,8990);
                paint.Step();
                var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                int[] Watching()
                {
                    var eyes = (Tilemap)Read(env,"glances");
                    return eyes ? Enumerable.Range(0,Zone.Width*Zone.Height)
                        .Where(i=>eyes.HasTile(new Vector3Int(i%Zone.Width,i/Zone.Width,0))).ToArray()
                        : System.Array.Empty<int>();
                }
                Assert.IsEmpty(Watching());
                foreach (int t in new[] { 9000, 11060, 12000, 13900 })
                {
                    long full = EnvironmentSpriteRenderer.Perf.FullPasses;
                    ticks.SetValue(clock,t);
                    paint.Step();
                    Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses,t.ToString());
                    var partial = Watching();
                    paint.Renderer.MarkDirty("Redraw the same watch");
                    paint.Step();
                    CollectionAssert.AreEqual(Watching(),partial);
                    if (t < 12000) Assert.IsNotEmpty(partial);
                    else Assert.IsEmpty(partial);
                }
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test]
        public void GroveSecondWalkOpenMossTakesANewBranchAndItsRemoval()
        {
            using var paint=SecondWalk("Overworld.0.5.0");
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TracksGrove(zone));
            bool Empty(int x,int y)
            {
                var cell=zone.GetCell(x,y);
                return cell is { IsFoundation:false, IsInterior:false } && cell.Objects.Count==1 &&
                    cell.Objects[0].BlueprintName=="Grass" && cell.Objects[0].IntProperties.Count==0 &&
                    paint.GroundAt(x,y) is ForestFloorTile && !paint.At(x,y) && !paint.BranchAt(x,y) &&
                    zone.UpperLayout?.TryStair(x,y,out _)!=true;
            }
            bool Open(int x,int y)
            {
                if (x<3 || y<3 || x>=Zone.Width-3 || y>=Zone.Height-3) return false;
                for (int i=x-2;i<=x+2;i++)
                for (int j=y-1;j<=y+1;j++)
                    if (!Empty(i,j)) return false;
                return true;
            }
            var site=zone.Cells.Cast<Cell>().First(c=>Open(c.X,c.Y));
            int x=site.X,y=site.Y;
            var pos=new Vector3Int(x,Zone.Height-y,0);
            var map=paint.Renderer.BgTilemap;
            var tint=map.GetColor(pos);
            var dirty=new System.Collections.Generic.HashSet<int>{y*Zone.Width+x};
            void Draw()
            {
                using (env.ShareWorksPaint(zone,tintOnly:new System.Collections.Generic.HashSet<int>()))
                {
                    Assert.True(env.TryResolveFlatPresentation(paint.Renderer,zone,x,y,out _,out _));
                    env.PostRender(zone,Zone.Width,Zone.Height,dirty);
                }
            }
            Draw();
            var near=tint;
            near.g-=.00000226f;
            map.SetColor(pos,near);
            Draw();
            Assert.True(map.GetColor(pos).Equals(tint));
            var tree=Add("Tree",x,y);
            Draw();
            Assert.NotNull(paint.BranchAt(x,y-1),"New crown");
            Draw();
            Assert.NotNull(paint.BranchAt(x,y-1),"Living crown");
            zone.RemoveEntity(tree);
            Draw();
            Assert.IsNull(paint.BranchAt(x,y-1),"Lost crown");
            SameAfterRepaint(paint,x,y);
        }

        [Test]
        public void GroveSecondWalkPreservesSubbyteColorStepsOnALiveBackground()
        {
            using var paint=SecondWalk("Overworld.3.9.0");
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TracksGrove(zone));
            const int x=66,y=19;
            var pos=new Vector3Int(x,Zone.Height-1-y,0);
            var map=paint.Renderer.BgTilemap;
            Assert.NotNull(map.GetTile(pos));
            var submitted=map.GetColor(pos);
            // Replay the old delta from the nocturnal return at tick 9160.
            // Unity's approximate comparison considers these the same.
            var near=submitted;
            near.g-=.00000226f;
            Assert.True(near==submitted);
            map.SetColor(pos,near);
            Assert.False(submitted.Equals(map.GetColor(pos)));
            var dirty=new System.Collections.Generic.HashSet<int>{y*Zone.Width+x};
            using (env.ShareWorksPaint(zone,tintOnly:dirty))
                env.PostRender(zone,Zone.Width,Zone.Height,dirty);
            Assert.True(submitted.Equals(map.GetColor(pos)), "A retained tile still needs its exact tint");
        }

        [TestCase("Shambler",FlatPixelGrovelandsActorsCatalog.ShamblerResourcePath, PeatWorksPalette.Lasher)]
        [TestCase("Mosshulk",FlatPixelGrovelandsActorsCatalog.MosshulkResourcePath, PeatWorksPalette.MossHulk)]
        public void GroveSecondWalkLivingBodiesNeedTheOriginalIdentityAndMarkedFloor(
            string blueprint,string path,int frame)
        {
            var src=Resources.Load<Texture2D>(path);
            using var paint=SecondWalk("Overworld.7.3.0");
            paint.Step();
            var relief=(PeatWorksRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_peatWorks");
            var actor=content.Factory.CreateEntity(blueprint);
            var tile=ScriptableObject.CreateInstance<Tile>();
            tile.sprite=Sprite.Create(src,new Rect(0,0,16,src.height),new Vector2(.5f,.5f),16);
            try
            {
                var raised=relief.GroveCreature(zone,actor,tile);
                Assert.AreNotSame(tile,raised);
                Assert.AreEqual(frame,PeatWorksPalette.LocalFrame(raised.sprite.rect));
                Assert.AreSame(raised,relief.GroveCreature(zone,actor,tile));
                Assert.AreSame(tile,relief.GroveCreature(new Zone(Crossing),actor,tile));
                var other=content.Factory.CreateEntity(blueprint=="Mosshulk" ? "Shambler" : "Mosshulk");
                Assert.AreSame(tile,relief.GroveCreature(zone,other,tile));
                using var lids=new FlatBlinkAtlas(false);
                int a=lids.Identify(tile.sprite), b=lids.Identify(raised.sprite);
                Assert.GreaterOrEqual(a,0);
                Assert.GreaterOrEqual(b,0);
                Assert.AreNotEqual(a,b);
                Assert.AreEqual(new Vector2(8,12),raised.sprite.pivot);
                Assert.AreEqual(16,raised.sprite.pixelsPerUnit);
                Assert.AreEqual(FilterMode.Point,raised.sprite.texture.filterMode);
            }
            finally
            {
                Object.DestroyImmediate(tile.sprite);
                Object.DestroyImmediate(tile);
            }
        }

        [TestCase("Overworld.6.2.0")]
        [TestCase("Overworld.7.3.0")]
        public void GroveSecondWalkTracksTheTwoStairEndsInBothDirections(string id)
        {
            using var paint=SecondWalk(id);
            Assert.NotNull(zone.UpperLayout);
            var foot=zone.Cells.Cast<Cell>().First(c=>!c.IsFoundation && !c.BlocksMovement()
                && zone.UpperLayout.TryStair(c.X,c.Y,out var there)
                && !zone.GetCell(there.x,there.y,WalkLevel.Upper).BlocksMovement());
            zone.UpperLayout.TryStair(foot.X,foot.Y,out var at);
            var top=zone.GetCell(at.x,at.y,WalkLevel.Upper);
            var player=Add("Player",foot.X,foot.Y);
            paint.Renderer.PlayerEntity=player;
            paint.Renderer.FovRadius=7;
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TracksGrove(zone));
            var objects=(Tilemap)Read(env,"upperObjects");
            var pos=new Vector3Int(top.X,Zone.Height-1-top.Y,0);
            object View() => (paint.At(foot.X,foot.Y),paint.GroundAt(foot.X,foot.Y),
                paint.At(top.X,top.Y),paint.GroundAt(top.X,top.Y),
                objects.GetSprite(pos),objects.GetColor(pos),objects.GetTransformMatrix(pos));

            foreach (var target in new[]{top,foot})
            {
                long count=EnvironmentSpriteRenderer.Perf.FullPasses;
                long steps=EnvironmentSpriteRenderer.Perf.IncrementalPasses;
                var here=zone.GetEntityCell(player);
                Assert.True(MovementSystem.TryMove(player,zone,target.X-here.X,target.Y-here.Y));
                Assert.AreSame(target,zone.GetEntityCell(player));
                paint.Step();
                Assert.AreEqual(count,EnvironmentSpriteRenderer.Perf.FullPasses);
                Assert.AreEqual(steps+1,EnvironmentSpriteRenderer.Perf.IncrementalPasses);
                var prior=View();
                paint.Renderer.MarkDirty("Compare the two stair landings");
                paint.Step();
                Assert.AreEqual(count+1,EnvironmentSpriteRenderer.Perf.FullPasses);
                Assert.AreEqual(prior,View());
            }
        }

        [TestCase("Overworld.0.5.0",1)]
        [TestCase("Overworld.7.3.0",2)]
        [TestCase("Overworld.3.9.0",3)]
        [TestCase("Overworld.1.1.0",4)]
        public void GroveSecondWalkUsesOnlyTheRecordedFloor(string id,int formation)
        {
            using var imprint=new GroveImprint();
            var first=manager.GetZone(id);
            var plan=GrovelandsCompositionPlan.ForFloor(first,65);
            Assert.True(plan.Site.Current);
            imprint.Prepare(plan,-1);
            Assert.AreEqual(formation,imprint.Clearing.z);
            var score=imprint.Clearing;
            Assert.NotNull(imprint.Roof);
            Assert.AreEqual(TextureFormat.R8,imprint.Roof.format);
            Assert.AreEqual(FilterMode.Point,imprint.Roof.filterMode);
            var sheet=imprint.Roof;
            var bytes=sheet.GetRawTextureData<byte>().ToArray();
            Assert.AreEqual(1280*600,bytes.Length);
            Assert.That(bytes.Count(b=>b>=128),Is.InRange(200,bytes.Length/2),
                "Wood overhead and open sky must both survive");
            var other=manager.GetZone(formation==2 ? "Overworld.1.1.0" : "Overworld.7.3.0");
            imprint.Prepare(GrovelandsCompositionPlan.ForFloor(other,65),-1);
            Assert.AreSame(sheet,imprint.Roof);
            Assert.False(bytes.SequenceEqual(sheet.GetRawTextureData<byte>().ToArray()));
            var legacy=GrovelandsCompositionPlan.ForFloor(new Zone(id),65);
            Assert.False(legacy.Site.Current);
            imprint.Prepare(legacy,-1);
            Assert.AreEqual(Vector4.zero,imprint.Clearing);
            Assert.IsNull(imprint.Roof);
            imprint.Prepare(null,0);
            Assert.AreEqual(Vector4.zero,imprint.Clearing);
            imprint.Prepare(plan,-1);
            Assert.AreEqual(score,imprint.Clearing);
            Assert.AreSame(sheet,imprint.Roof);
            CollectionAssert.AreEqual(bytes,imprint.Roof.GetRawTextureData<byte>().ToArray());
        }
    }
}
