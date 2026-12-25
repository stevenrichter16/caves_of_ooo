using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        static int MarshOffset(int width, int frame, int x, int y)
        {
            int columns = width / 16;
            return (frame / columns * 24 + 23 - y) * width + frame % columns * 16 + x;
        }

        [Test] public void BothMarshLightLevelsFitAn8192Texture()
        {
            Assert.LessOrEqual(MarshIndex("Width"), 8192);
            Assert.LessOrEqual(MarshIndex("Height"), 8192);
            Assert.AreEqual(2 * MarshIndex("Count") * 16 * 24,
                MarshIndex("Width") * MarshIndex("Height"));
        }

        internal static int MarshFrame(Tile tile)
        {
            Assert.True(PeatArt(tile));
            var type=typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksPalette");
            var count=(int)type.GetField("Count",Static).GetRawConstantValue();
            var rect=tile.sprite.rect;
            return ((int)rect.y/24*(tile.sprite.texture.width/16)+(int)rect.x/16)%count;
        }

        internal static int MarshIndex(string key)
            => (int)typeof(ZoneRenderer).Assembly.GetType("CavesOfOoo.Rendering.PeatWorksPalette")
                .GetField(key,Static).GetRawConstantValue();

        [Test] public void CausewayRepeatPassReusesBothLayersAndReleasesHiddenOrRemovedTiles()
        {
            UseOrdinaryTravelAtlas();
            for(int x=3;x<37;x++) { Add("Grass",x,Y);Add("Duckboard",x,Y); }
            var cover=Add("Dagger");cover.GetPart<RenderPart>().RenderLayer=100;
            using var paint=new Paint(world,zone);
            long writes=EnvironmentSpriteRenderer.Perf.TilemapWrites;
            paint.Step();
            var first=EnvironmentSpriteRenderer.Perf.TilemapWrites-writes;
            var board=paint.At(X+1,Y);var deck=paint.DecorationAt(X,Y);var item=paint.At(X,Y);
            Assert.NotNull(board);Assert.NotNull(deck);Assert.NotNull(item);
            writes=EnvironmentSpriteRenderer.Perf.TilemapWrites;
            paint.Renderer.MarkDirty();paint.Step();
            long next=EnvironmentSpriteRenderer.Perf.TilemapWrites-writes;
            Assert.LessOrEqual(next,first-3*34,"Unchanged art was submitted again.");
            Assert.AreSame(board,paint.At(X+1,Y));Assert.AreSame(deck,paint.DecorationAt(X,Y));
            Assert.AreSame(item,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            zone.GetCell(X+1,Y).Explored=zone.GetCell(X+1,Y).IsVisible=false;
            paint.Renderer.MarkDirty();paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));Assert.AreNotSame(item,paint.At(X,Y));
            Assert.IsNull(paint.At(X+1,Y));
            zone.GetCell(X,Y).IsVisible=true;paint.Renderer.MarkDirty();paint.Step();
            Assert.AreSame(item,paint.At(X,Y));Assert.True(PeatArt(paint.DecorationAt(X,Y)));
            Assert.True(zone.RemoveEntity(cover));paint.Renderer.MarkDirty();paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));Assert.AreNotSame(item,paint.At(X,Y));
            zone=Attach("Overworld.10.10.0");paint.Renderer.SetZone(zone);paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));Assert.False(PeatArt(paint.At(X,Y)));
        }

        [Test] public void CausewayKeepsSixteenVisibleJoinsAndReleasesTheBoards()
        {
            UseOrdinaryTravelAtlas();
            Add("Grass");var center=Add("Duckboard");
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            for(int i=0;i<4;i++) Add("Duckboard",X+dx[i],Y+dy[i]);
            using var paint=new Paint(world,zone);paint.Step();
            Assert.True(PeatArt(paint.GroundAt(X,Y)));
            for(int mask=15;mask>=0;mask--)
            {
                for(int i=0;i<4;i++)
                {
                    int x=X+dx[i],y=Y+dy[i];
                    zone.GetCell(x,y).IsVisible=(mask&(1<<i))!=0;
                    paint.Dirty(x,y);
                }
                paint.Step();
                BoardFrame(mask);
                BoardTile(paint.At(X,Y),mask);
            }
            Assert.True(zone.RemoveEntity(center));paint.Dirty(X,Y);paint.Step();
            Assert.IsNull(paint.At(X,Y));
        }

        [TestCase(true)] [TestCase(false)]
        public void VineWallSurvivesReedOverlapAndReleasesThoseReedsWhenCut(bool reed)
        {
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));
            Add("Grass");var wall=Add("VineWall");
            var rush=reed ? Add("Reeds") : null;
            var hp=wall.GetPart<DestructiblePart>();
            Assert.AreEqual(14,hp.MaxHP);
            var previous=View().Owner;
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.At(X,Y)));
            Assert.That(MarshFrame(paint.At(X,Y)),Is.GreaterThan(MarshIndex("Rush")+15),"A solid wall must read differently from passable reeds.");
            int first=MarshIndex("Hurdle");
            Assert.AreEqual(first,MarshFrame(paint.At(X,Y)));
            var full=EnvironmentSpriteRenderer.Perf.FullPasses;
            for(int health=13;health>=1;health--)
            {
                DestructionSystem.Damage(wall,1,null,zone);paint.Step();
                Assert.AreEqual(health,hp.HP);
                int stage=health>10 ? 1 : health>7 ? 2 : health>3 ? 3 : health>1 ? 4 : 5;
                Assert.AreEqual(first+stage*16,MarshFrame(paint.At(X,Y)),health.ToString());
                Assert.AreSame(previous,View().Owner);
                if(!reed)
                {
                    var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                    Assert.True(env.TryGetFlatSubjectSprite(zone,wall,X,Y,out var sprite,out _));
                    Assert.AreSame(paint.At(X,Y).sprite,sprite);
                }
            }
            Assert.AreEqual(full,EnvironmentSpriteRenderer.Perf.FullPasses);
            Assert.AreEqual(DestroyVerdict.Destroyed,DestructionSystem.Damage(wall,1,null,zone));paint.Step();
            Assert.IsNull(zone.GetEntityCell(wall));
            if(reed)
            {
                Assert.AreSame(rush,View().Owner);
                Assert.That(MarshFrame(paint.At(X,Y)),Is.InRange(MarshIndex("Rush"),MarshIndex("Rush")+15));
            }
            else Assert.IsFalse(PeatArt(paint.At(X,Y)));
        }

        [TestCase(true)] [TestCase(false)]
        public void VineRunBraidsMeetAtEveryJoin(bool horizontal)
        {
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));
            int dx=horizontal ? 1 : 0, dy=1-dx;
            for(int k=0;k<9;k++)
            {
                Add("Grass",X+k*dx,Y+k*dy);
                Add("VineWall",X+k*dx,Y+k*dy);
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var sheet=Read(Read(env,"_peatWorks"),"atlas");
            var pixels=(UnityEngine.Color32[])Read(sheet,"endpoints");
            var seen=new System.Collections.Generic.HashSet<int>();
            int width = paint.At(X,Y).sprite.texture.width;
            int Pixel(int frame,int x,int y) => MarshOffset(width, frame, x, y);
            int prior=MarshFrame(paint.At(X,Y));
            for(int k=1;k<9;k++)
            {
                int frame=MarshFrame(paint.At(X+k*dx,Y+k*dy));
                if(k<8) seen.Add(frame);
                for(int p=0;p<(horizontal?24:16);p++)
                {
                    int last=Pixel(prior,horizontal?15:p,horizontal?p:23);
                    int next=Pixel(frame,horizontal?0:p,horizontal?p:0);
                    Assert.AreEqual(pixels[last],pixels[next],"seam "+k+" pixel "+p);
                    Assert.AreEqual(pixels[last+pixels.Length/2],pixels[next+pixels.Length/2],"dusk");
                }
                prior=frame;
            }
            Assert.GreaterOrEqual(seen.Count,4,"Stop repeating a single fence panel.");
        }

        [Test] public void VineWeaveUsesDisclosedNeighborsAndLeavesActorsAlone()
        {
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));
            Add("Grass");Add("VineWall");
            int[] dx={0,1,0,-1},dy={-1,0,1,0};
            for(int i=0;i<4;i++)
            {
                int x=X+dx[i],y=Y+dy[i];
                Add("Grass",x,y);Add("VineWall",x,y);Add("Reeds",x,y);
            }
            using var paint=new Paint(world,zone);paint.Step();
            for(int mask=15;mask>=0;mask--)
            {
                for(int i=0;i<4;i++)
                {
                    int x=X+dx[i],y=Y+dy[i];
                    zone.GetCell(x,y).IsVisible=(mask&(1<<i))!=0;
                    paint.Dirty(x,y);
                }
                paint.Step();
                Assert.True(PeatArt(paint.At(X,Y)));
                Assert.AreEqual(MarshIndex("Hurdle")+mask,MarshFrame(paint.At(X,Y)));
            }
            var standalone=paint.At(X,Y);
            var frog=Add("Bandfrog");paint.Dirty(X,Y);paint.Step();
            Assert.AreEqual(MarshIndex("Banded"),MarshFrame(paint.At(X,Y)));
            Assert.True(zone.RemoveEntity(frog));paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(standalone,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible=false;paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(standalone,paint.At(X,Y));
        }

        [TestCase("variant")] [TestCase("carried")] [TestCase("gone")] [TestCase("object")]
        public void VineWeaveRefusesIneligibleWallsBehindReeds(string kind)
        {
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));Add("Grass");
            var wall=Add("VineWall");Add("Reeds");
            if(kind=="variant") wall.GetPart<RenderPart>().VisualVariant="other";
            if(kind=="carried") wall.GetPart<PhysicsPart>().InInventory=new Entity();
            if(kind=="gone") wall.GetPart<DestructiblePart>().HP=0;
            if(kind=="object") wall.AddPart(new ContainerPart());
            using var paint=new Paint(world,zone);paint.Step();
            Assert.That(MarshFrame(paint.At(X,Y)),Is.InRange(MarshIndex("Rush"),MarshIndex("Rush")+15));
        }

        [Test] public void VineHerbalistHasOwnPortraitAndRespectsExplicitArt()
        {
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));Add("Grass");Add("Reeds");
            var npc=Add("JungleHermit");
            using var paint=new Paint(world,zone);paint.Step();
            var pose=paint.At(X,Y);Assert.True(PeatArt(pose));
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,npc,X,Y,out var portrait,out _));
            Assert.AreSame(pose.sprite,portrait);
            npc.GetPart<RenderPart>().VisualID="custom";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(pose,paint.At(X,Y));
        }
    }
}
