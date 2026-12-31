using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(Ledger)] [TestCase("Overworld.16.4.0")] [TestCase("Overworld.16.1.0")]
        [TestCase("Overworld.16.6.0")] [TestCase("Overworld.15.6.0")]
        [TestCase("Overworld.15.7.0")] [TestCase("Overworld.16.7.0")] [TestCase("Overworld.17.7.0")]
        [TestCase("Overworld.16.5.1")] [TestCase("Overworld.16.5.2")] [TestCase("Overworld.16.5.3")]
        [TestCase("Overworld.16.5.4")] [TestCase("Overworld.16.5.5")] [TestCase("Overworld.16.5.6")]
        [TestCase("OpenMire")] [TestCase("ReedMaze")] [TestCase("BogFace")]
        [TestCase("DrownedCopse")] [TestCase("PeatCuts")] [TestCase("Causeway")]
        public void BackdropsUnderGeneratedArt(string site)
        {
            if (System.Enum.TryParse<Formation>(site,out var form)) GenerateOrdinary(form);
            else
            {
                // Setup registers an empty Crossing. Generate the actual site
                // on a fresh map so its roads, reeds and buildings are included.
                manager=OverworldZoneManager.CreateDetached(content.Factory,site==OilCut ? 2 : 65,true);
                zone=manager.GetZone(site);
                Assert.NotNull(zone);
                manager.SetActiveZone(zone);
                Reveal(zone);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var background=(Tilemap)Read(paint.Renderer,"_bgTilemap");
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var details=(Tilemap)Read(env,"_flatGroundDecorationTilemap");
            Assert.NotNull(Read(env,"_activeFog"),"Expected the relief renderer for "+site);
            var glyphBackdrop=(Tile)typeof(FlatPixelGreyboxCatalog)
                .GetProperty("PresentationBackgroundTile",I).GetValue(world);
            Assert.NotNull(glyphBackdrop);
            var missing=new SortedDictionary<string,int>();
            var subjects=new HashSet<string>();
            int examined=0;
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                var pos=new Vector3Int(x,Zone.Height-1-y,0);
                if (!paint.At(x,y) && !details.HasTile(pos)) continue;
                var owner=zone.GetCell(x,y).GetTopVisibleObject();
                var name=owner?.BlueprintName??"empty";
                subjects.Add(name);
                examined++;
                if (background.HasTile(pos) && paint.GroundAt(x,y)!=glyphBackdrop
                    && background.GetColor(pos).maxColorComponent>.02f) continue;
                if (!missing.ContainsKey(name))
                {
                    var sel=View(x,y);
                    TestContext.Out.WriteLine($"{x},{y} {name} {sel.Owner?.BlueprintName} tile={paint.GroundAt(x,y)?.name} color={sel.GroundColor}");
                }
                missing.TryGetValue(name,out int count);
                missing[name]=count+1;
            }
            TestContext.Out.WriteLine($"Audited {examined} occupied or decorated cells in {zone.ZoneID}: "+string.Join(",",subjects));
            Assert.Greater(examined,0);
            Assert.IsEmpty(missing,string.Join(", ",missing));
        }

        [TestCase("VineWall")] [TestCase("SinkholeLip")]
        [TestCase("Duckboard")] [TestCase("Reeds")] [TestCase("Tree")]
        [TestCase("WovenBasket")] [TestCase("Player")] [TestCase("Reedfrog")]
        public void BackdropsAgainstVisibleAndHiddenBareGround(string kind)
        {
            zone=Attach(SpireSite);
            Add(kind);
            var phase=zone.TileState.ToSaveString();
            var owner=View().Owner;
            using var paint=new Paint(world,zone);
            paint.Step();
            var bg=(Tilemap)Read(paint.Renderer,"_bgTilemap");
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            var bed=paint.GroundAt(X,Y);
            Assert.True(PeatArt(bed));
            Assert.Greater(bg.GetColor(pos).maxColorComponent,.15f);
            Assert.AreSame(owner,View().Owner);
            Assert.AreEqual(phase,zone.TileState.ToSaveString());
            var cell=zone.GetCell(X,Y);
            cell.IsVisible=false;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(bed,paint.GroundAt(X,Y));
            cell.IsVisible=true;paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(bed,paint.GroundAt(X,Y));
            var grass=Add("Grass");paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(bed,paint.GroundAt(X,Y));
            Assert.True(zone.RemoveEntity(grass));paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(bed,paint.GroundAt(X,Y));
        }

        [TestCase("^k")] [TestCase("^r")]
        public void BackdropsRespectAuthoredColorEvenBehindAnotherObject(string color)
        {
            zone=Attach(SpireSite);
            var prop=Add("VineWall");
            prop.GetPart<RenderPart>().BackgroundColor=color;
            Add("Player");
            var selected=View();
            Assert.AreNotSame(prop,selected.Owner);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.AreSame(selected.GroundTile,paint.GroundAt(X,Y));
            prop.GetPart<RenderPart>().BackgroundColor="";
            paint.Dirty(X,Y);paint.Step();
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
        }

        [Test] public void BackdropsAvoidRepaintingAnUnchangedRunAndReleaseTheLatestBase()
        {
            zone=Attach(SpireSite);
            const int cells=36;
            for (int x=3;x<3+cells;x++) Add("VineWall",x,Y);
            var vine=zone.GetCell(X,Y).GetTopVisibleObject();
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            using var paint=new Paint(world,zone);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var ground=(Tilemap)Read(env,"_bgTilemap");
            void Refresh()
            {
                for (int x=3;x<3+cells;x++) paint.Dirty(x,Y);
                paint.Step();
            }
            paint.Step();
            var soil=paint.GroundAt(X,Y);
            var writes=EnvironmentSpriteRenderer.Perf.TilemapWrites;
            long passes=EnvironmentSpriteRenderer.Perf.IncrementalPasses;
            Refresh();
            Assert.AreEqual(passes+1,EnvironmentSpriteRenderer.Perf.IncrementalPasses);
            Assert.AreSame(soil,paint.GroundAt(X,Y));
            // One glyph clear per foreground is enough. The floor is unchanged.
            Assert.LessOrEqual(EnvironmentSpriteRenderer.Perf.TilemapWrites-writes,cells);
            ground.SetColor(pos,Color.magenta);
            Refresh();
            Assert.AreNotEqual(Color.magenta,ground.GetColor(pos));
            vine.GetPart<RenderPart>().BackgroundColor="^r";
            Refresh();
            var changed=paint.GroundAt(X,Y);
            var red=ground.GetColor(pos);
            Assert.AreNotSame(soil,changed);
            Assert.Greater(red.r,red.g);
            vine.GetPart<RenderPart>().BackgroundColor="^b";
            Refresh();
            var blue=ground.GetColor(pos);
            Assert.Greater(blue.b,blue.r);
            Refresh();
            env.ReleaseAllClaims();
            Assert.AreSame(changed,paint.GroundAt(X,Y));
            Assert.AreEqual(blue,ground.GetColor(pos));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BackdropsMatchFaintChangesOnClaimedTiles(bool foreground)
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            Add("Reeds");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var layer=foreground ? (Tilemap)Read(env,"_overlayTilemap") : paint.Renderer.BgTilemap;
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            Assert.True(layer.HasTile(pos));
            var target=layer.GetColor(pos);
            var stale=target;
            stale.g+=target.g>.5f ? -0.00000954f : 0.00000954f;
            Assert.True(stale==target && !stale.Equals(target));
            layer.SetColor(pos,stale);
            Assert.True(layer.GetColor(pos).Equals(stale));
            long before=EnvironmentSpriteRenderer.Perf.IncrementalPasses;
            var dirty=new HashSet<int> {Y*Zone.Width+X};
            using (env.ShareWorksPaint(zone,null,new HashSet<int>()))
                env.PostRender(zone,Zone.Width,Zone.Height,dirty);
            Assert.AreEqual(before+1,EnvironmentSpriteRenderer.Perf.IncrementalPasses);
            var incremental=layer.GetColor(pos);
            Assert.True(incremental.Equals(target),$"Incremental {incremental.g:R}, initial {target.g:R}");
            paint.Renderer.RenderZone();
            Assert.True(incremental.Equals(layer.GetColor(pos)));
        }

        [Test] public void BackdropsReleaseEvenAFaintChangeToTheDisplacedBase()
        {
            zone=Attach("Overworld.14.2.0");
            Add("Grass");
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var layer=paint.Renderer.BgTilemap;
            var pos=new Vector3Int(X,Zone.Height-1-Y,0);
            var tile=paint.GroundAt(X,Y);
            Assert.NotNull(tile);
            // The pair observed on the remembered shore at (79,9) on step 17.
            var first=new Color(0,0.027063055f,0,1);
            var next=new Color(0,0.0270535145f,0,1);
            Assert.True(first==next && !first.Equals(next));
            using (env.ShareWorksPaint(zone,null,new HashSet<int>()))
            {
                Assert.True(env.RetainGround(zone,layer,pos,tile,first));
                Assert.True(env.RetainGround(zone,layer,pos,tile,next));
            }
            env.ReleaseAllClaims();
            Assert.AreSame(tile,layer.GetTile(pos));
            Assert.True(layer.GetColor(pos).Equals(next),$"Restored {layer.GetColor(pos).g:R}");
        }

        [Test] public void BackdropsPreserveMireMarksBehindTheRim()
        {
            zone=Attach(SpireSite);
            Add("Grass");Add("MirePool");var lip=Add("SinkholeLip");
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.AreSame(lip,View().Owner);
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
            Assert.NotNull(paint.Mark);
            Assert.True(zone.RemoveEntity(lip));
            paint.Dirty(X,Y);paint.Step();
            Assert.True(View().RepresentedMire);
            Assert.IsNull(paint.Mark);
        }
    }
}
