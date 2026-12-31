using System.Collections.Generic;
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
        [Test] public void CrossingCountryDuneLipsRiseByOnlyOnePixelOverBroadSpans()
        {
            zone=Attach("Overworld.19.14.0");
            for(int x=20;x<34;x++)
            for(int y=8;y<=9;y++)
            {
                Add("Sand",x,y);
                Add("DuneCrest",x,y);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            // The same CPU copy supplies remembered terrain. Read it at the
            // rectangles actually submitted for the front and interior rows.
            var page=Read(Read(paint.Renderer,"_envSpriteRenderer"),"_beating");
            var pixels=(Color32[])Read(page,"pixels");
            var tiles=(UnityEngine.Tilemaps.Tile[])Read(page,"tiles");
            // Sprite rectangles are relative to their own texture page.
            int slot=System.Array.IndexOf(tiles,paint.At(21,9));
            int origin=(int)page.GetType().GetMethod("PageRow",Static).Invoke(null,new object[]{slot})*24;
            int low=0,high=0,crossings=0;
            bool? first=null,previous=null;
            for(int x=21;x<33;x++)
            {
                var front=paint.At(x,9);
                var back=paint.At(x,8);
                Assert.True(DryArt(front) && DryArt(back));
                int width=front.sprite.texture.width;
                var lip=front.sprite.rect;
                var top=back.sprite.rect;
                for(int i=0;i<16;i++)
                {
                    int start=(origin+(int)lip.y)*width+(int)lip.x+i;
                    Assert.Less(pixels[start+10*width].g,150,$"Face at {x}.{i}");
                    Assert.Greater(pixels[start+12*width].g,190,$"Lip at {x}.{i}");
                    int boundary=pixels[start+11*width].g;
                    if(boundary>190)low++;
                    if(boundary<110)high++;
                    bool raised=boundary<145;
                    first??=raised;
                    if(previous.HasValue && previous!=raised)crossings++;
                    previous=raised;
                    // The darkest wind stroke is 0x9a minus four levels of grain.
                    Assert.GreaterOrEqual(pixels[(origin+(int)top.y)*width+(int)top.x+i].g,150,"Internal seam");
                }
            }
            Assert.Greater(low,48,"Broad low stretches");
            Assert.Greater(high,48,"Broad high stretches");
            Assert.AreEqual(4,crossings+(first!=previous?1:0),"Two rises and falls, including the wrap");
        }

        [Test] public void CrossingCountryRevealsShingleOnlyAfterSeeingTheDryBankAgain()
        {
            const int x=66,y=3,at=y*Zone.Width+x;
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone("Overworld.9.16.0"); manager.SetActiveZone(zone); Reveal(zone);
            var bed=zone.GetCell(x,y);
            var source=bed.Objects.Single(o=>BeatingOasis.At(o,bed));
            var sand=bed.Objects.Single(o=>o.BlueprintName=="Sand");
            Assert.AreEqual((int)BeatingSurface.Shingle,sand.GetIntProperty(BeatingPassageBuilder.Surface));
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.IsInstanceOf<OasisWaterTile>(paint.GroundAt(x,y));
            Assert.AreEqual(SeenTerrain.OasisPool,zone.LastSeenTerrain[at]);
            bed.IsVisible=false;
            Assert.True(zone.RemoveEntity(source));
            zone.TileState.Clear(x,y);
            paint.Dirty(x,y); paint.Step();
            Assert.AreEqual(SeenTerrain.OasisPool,zone.LastSeenTerrain[at]);
            bed.IsVisible=true;
            paint.Dirty(x,y); paint.Step();
            Assert.AreEqual(SeenTerrain.Shingle,zone.LastSeenTerrain[at]);
            var dry=paint.GroundAt(x,y);
            Assert.IsInstanceOf<BeatingFloorTile>(dry);
            Assert.AreEqual(BeatingFloorTile.Shingle,((BeatingFloorTile)dry).Profile);
            paint.Renderer.MarkDirty("Recheck dry bank"); paint.Step();
            Assert.AreSame(dry,paint.GroundAt(x,y));
        }

        [TestCase("Overworld.8.17.0")] [TestCase("Overworld.9.16.0")]
        [TestCase("Overworld.19.12.0")] [TestCase("Overworld.19.13.0")]
        [TestCase("Overworld.19.14.0")] [TestCase(Lens)]
        [TestCase("Overworld.4.15.0")] [TestCase("Overworld.16.14.0")]
        public void CrossingCountryHasRealTracesAndPaintedGround(string id)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(id); manager.SetActiveZone(zone); Reveal(zone);
            foreach(var c in zone.Cells)
                if(zone.GetCell(c.X,c.Y,WalkLevel.Upper) is Cell top) top.IsVisible=top.Explored=true;
            var plan=BeatingCompositionPlan.Create(id,65);
            var surfaces=new HashSet<int>();
            int paths=0, sites=0, cover=0;
            var missing=new HashSet<string>();
            using var paint=new Paint(world,zone);
            paint.Step();
            bool PaintedBed(int x,int y)
            {
                var tile=paint.GroundAt(x,y);
                var bed=zone.GetCell(x,y);
                // The old shingle or clay flag survives beneath actual oasis
                // water. Require its wet page here and the dry art elsewhere.
                var source=bed.Objects.FirstOrDefault(o=>BeatingOasis.At(o,bed));
                if(source==null) return DryArt(tile);
                Assert.False(plan.IsApproach(x,y));
                Assert.AreSame(source,BeatingRelief.OasisAt(zone,x,y));
                Assert.AreEqual(SeenTerrain.OasisPool,zone.LastSeenTerrain[y*Zone.Width+x]);
                Assert.IsInstanceOf<OasisWaterTile>(tile);
                Assert.False(((OasisWaterTile)tile).Spent);
                Assert.AreEqual(FilterMode.Point,tile.sprite.texture.filterMode);
                Assert.AreEqual(new Vector2(16,24),tile.sprite.rect.size);
                return tile.sprite.texture.name=="Oasis banks";
            }
            foreach(var e in zone.GetReadOnlyEntities())
            {
                var cell=zone.GetEntityCell(e); int x=cell.X,y=cell.Y;
                int land=e.GetIntProperty("BeatingSurface");
                int trace=e.GetIntProperty("BeatingTrace");
                if(land!=0)
                {
                    Assert.AreEqual("Sand",e.BlueprintName);
                    surfaces.Add(land);
                    if (land==1) paths++;
                    else cover++;
                    Assert.False(plan.IsWater(x,y));
                    Assert.True(PaintedBed(x,y),x+","+y);
                }
                if(trace>0)
                {
                    sites++;
                    Assert.False(plan.IsApproach(x,y));
                    Assert.False(plan.IsWater(x,y));
                    Assert.False(e.GetPart<PhysicsPart>().Solid);
                    Assert.IsNotEmpty(e.GetPart<ExaminablePart>().Text);
                    Assert.False(e.HasPart<WellPart>()||e.HasPart<CampfirePart>());
                }
                if (cell.GetTopVisibleObject()!=e) continue;
                if (trace!=0 || e.BlueprintName is "Signpost" or "DuneCrest" or "PaleSaltVein" or "BrokenColumn")
                {
                    if(cell.Level==WalkLevel.Upper)
                    {
                        // A real upper mine or sorting bed is on the raised sheet.
                        // The ordinary foreground at the same x,y is the floor below.
                        var env=Read(paint.Renderer,"_envSpriteRenderer");
                        var layer=(Tilemap)Read(env,"upperObjects");
                        var above=layer.GetTile<Tile>(new Vector3Int(x,Zone.Height-1-y,0));
                        Assert.True(above && above.sprite,e.BlueprintName+" at "+id);
                        Assert.AreEqual(zone.HasStrandline ? "Brine Lens high water mark" : "Pale salt outcrops",
                            above.sprite.texture.name,e.BlueprintName+" at "+id);
                        Assert.False(DryArt(paint.At(x,y)),"duplicate upper work at "+id);
                    }
                    else if(e.BlueprintName=="DuneCrest" && zone.HasDunePass &&
                        ArchwayArt.PlatformSetting==PlatformArtMode.Original &&
                        zone.UpperLayout is { } layout && layout.TrySupport(x,y,out var support) &&
                        support==UpperSupport.Solid &&
                        (layout.TryStair(x,y,out var foot) && foot.y>y ||
                         layout.TryStair(x,y+1,out var next) && next.y>y+1))
                    {
                        // The stair or its projected landing must cover the
                        // crest. Check the actual dune slice, not bare sand
                        // from the same sheet, and reject a second front.
                        var page=(BeatingRelief)Read(Read(paint.Renderer,"_envSpriteRenderer"),"_beating");
                        var tile=paint.GroundAt(x,y);
                        var slot=System.Array.IndexOf((Tile[])Read(page,"tiles"),tile);
                        Assert.True(DryArt(tile),$"missing underlay {x},{y}");
                        Assert.That(slot-page.MemoryFrame(SeenTerrain.Dune,x,y,0),Is.InRange(0,15));
                        Assert.AreEqual(SeenTerrain.Dune,zone.LastSeenTerrain[y*Zone.Width+x]);
                        Assert.False(DryArt(paint.At(x,y)),$"crest over flight {x},{y}");
                    }
                    else if (!DryArt(paint.At(x,y))) missing.Add(e.BlueprintName+" "+trace);
                }
                if (!PaintedBed(x,y)) missing.Add("under "+e.BlueprintName);
            }
            TestContext.Out.WriteLine($"Audited {Zone.Width*Zone.Height} occupied cells in {id}, {paths} tracks, {cover} local surfaces, {sites} traces.");
            Assert.Greater(paths,15);
            Assert.Greater(cover,60);
            Assert.GreaterOrEqual(surfaces.Count,2);
            Assert.GreaterOrEqual(sites,3);
            Assert.Less(sites,40);
            Assert.IsEmpty(missing,string.Join(", ",missing));
        }

        [TestCase("Overworld.4.15.0")] [TestCase("Overworld.16.14.0")]
        public void SnakeClimbsOntoItsShadowAndLeavesNoBodyInFog(string id)
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(id); manager.SetActiveZone(zone); Reveal(zone);
            var foot=zone.Cells.Cast<Cell>().First(c=>!c.IsFoundation && zone.UpperLayout.TryStair(c.X,c.Y,out _));
            zone.UpperLayout.TryStair(foot.X,foot.Y,out var t);
            var spot=zone.GetCell(t.x,t.y,WalkLevel.Upper);
            spot.Explored=spot.IsVisible=true;
            var snake=content.Factory.CreateEntity("SariSnake");
            Assert.True(zone.AddEntity(snake,foot.X,foot.Y));
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=Read(paint.Renderer,"_envSpriteRenderer");
            var bodies=(Tilemap)Read(env,"upperObjects");
            var pos=new Vector3Int(t.x,Zone.Height-1-t.y,0);
            Assert.IsNull(bodies.GetTile(pos));
            int dx=t.x-foot.X,dy=t.y-foot.Y;
            Assert.True(MovementSystem.TryMove(snake,zone,dx,dy));
            paint.Dirty(t.x,t.y); paint.Dirty(foot.X,foot.Y); paint.Step();
            Assert.True(bodies.GetSprite(pos));
            var shadows=(Tilemap)Read(env,"upperShadows");
            Assert.True(shadows.GetTile(pos));
            Assert.AreEqual(8f/16f,bodies.GetTransformMatrix(pos).m13);
            spot.IsVisible=false;paint.Dirty(t.x,t.y);paint.Step();
            Assert.IsNull(bodies.GetTile(pos));
            Assert.IsNull(shadows.GetTile(pos));
            spot.IsVisible=true;paint.Dirty(t.x,t.y);paint.Step();
            Assert.True(bodies.GetSprite(pos));
            Assert.True(MovementSystem.TryMove(snake,zone,-dx,-dy));
            paint.Dirty(t.x,t.y);paint.Dirty(foot.X,foot.Y);paint.Step();
            Assert.IsNull(bodies.GetTile(pos));
            Assert.IsNull(shadows.GetTile(pos));
        }

        [TestCase(65)] [TestCase(3)] [TestCase(29)]
        public void PassageIsRepeatableAndKeepsExistingAccessAndSupplies(int seed)
        {
            var owner=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            string id=null;
            for(int x=0;x<WorldMap.Width && id==null;x++)
            for(int y=0;y<WorldMap.Height;y++)
            {
                string candidate=WorldMap.ToZoneID(x,y);
                if(!BeatingCompositionPlan.IsWildernessZone(candidate) || owner.WorldMap.GetPOI(x,y)!=null
                    || owner.WorldMap.GetBiome(x,y)!=BiomeType.Beating)continue;
                id=candidate;
                break;
            }
            Assert.IsNotNull(id);
            string Generate(int randomSeed)
            {
                var z=new Zone(id);
                var layout=new BeatingCompositionBuilder(seed);
                Assert.True(layout.BuildZone(z,content.Factory,new System.Random(5)));
                var existing=new HashSet<Entity>(z.GetReadOnlyEntities());
                var pass=new BeatingPassageBuilder(owner,layout,id);
                var rng=new System.Random(randomSeed);
                Assert.True(pass.BuildZone(z,content.Factory,rng));
                Assert.AreEqual(new System.Random(randomSeed).Next(),rng.Next(),"Do not consume the encounter stream.");
                var signature=new System.Text.StringBuilder();
                int tracks=0,traces=0;
                foreach(var e in z.GetReadOnlyEntities())
                {
                    var c=z.GetEntityCell(e);
                    int a=e.GetIntProperty(BeatingPassageBuilder.Surface);
                    int b=e.GetIntProperty(BeatingPassageBuilder.Trace);
                    if(!existing.Remove(e))
                    {
                        Assert.True(e.BlueprintName is "Rubble" or "Saltbriar" or "DryBrush");
                        Assert.False(c.BlocksMovement());
                        Assert.False(z.GenReservedCells.Contains((c.X,c.Y)));
                        Assert.False(layout.Plan.IsApproach(c.X,c.Y));
                        Assert.False(layout.Plan.IsWater(c.X,c.Y));
                        Assert.AreEqual(2,c.Objects.Count);
                        if(e.BlueprintName!="Rubble")Assert.True(e.HasPart<HarvestablePart>());
                        else { Assert.Greater(b,0);traces++; }
                    }
                    else if(a==0)continue;
                    if(a>0)
                    {
                        Assert.AreEqual("Sand",e.BlueprintName);
                        Assert.AreNotEqual("sand",e.GetPart<RenderPart>().DisplayName);
                        if(a==(int)BeatingSurface.Track)tracks++;
                    }
                    signature.Append($"{c.X},{c.Y}-{e.BlueprintName}/{a}/{b}|");
                }
                Assert.IsEmpty(existing);
                Assert.Positive(traces);
                Assert.Positive(tracks);
                int count=z.EntityCount;
                Assert.True(pass.BuildZone(z,content.Factory,rng));
                Assert.AreEqual(count,z.EntityCount);
                return signature.ToString();
            }
            Assert.AreEqual(Generate(223),Generate(549));
        }

        [Test] public void CrossingCountryDoesNotRepopulateAnOldSite()
        {
            manager=OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone=manager.GetZone(Lens); manager.SetActiveZone(zone); Reveal(zone);
            var marker=zone.GetReadOnlyEntities().First(e=>e.GetIntProperty("BeatingTrace")!=0);
            var c=zone.GetEntityCell(marker);
            using var paint=new Paint(world,zone);paint.Step();
            Assert.True(DryArt(paint.At(c.X,c.Y)));
            var before=paint.GroundAt(c.X,c.Y);
            Assert.True(zone.RemoveEntity(marker));
            paint.Dirty(c.X,c.Y);paint.Step();
            Assert.AreSame(before,paint.GroundAt(c.X,c.Y));
            Assert.IsNull(paint.At(c.X,c.Y));
            Assert.AreSame(zone,manager.GetZone(Lens));
            Assert.False(c.Objects.Any(e=>e.GetIntProperty("BeatingTrace")!=0));
        }
    }
}
