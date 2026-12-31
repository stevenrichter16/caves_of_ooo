using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Overworld.14.2.0")]
        [TestCase("Overworld.13.1.0")]
        [TestCase("Overworld.16.2.0")]
        public void ReedMazeLeavesRoomBetweenMatchingPlumes(string id)
        {
            int drift=FormationSelector.StableIndex(id,10);
            for (int form=1; form<=2; form++)
            {
                int At(int x,int y) => PeatWorksPalette.ReedFrame(form,PeatWorksRelief.ReedPattern(drift,x,y));
                var shapes = new System.Collections.Generic.HashSet<int>();
                for (int y=0;y<Zone.Height;y++)
                for (int x=0;x<Zone.Width;x++)
                {
                    int shape=At(x,y);
                    shapes.Add(shape);
                    if (x>0) Assert.AreNotEqual(shape,At(x-1,y));
                    if (y==0) continue;
                    Assert.AreNotEqual(shape,At(x,y-1));
                    if (x>0) Assert.AreNotEqual(shape,At(x-1,y-1));
                    if (x+1<Zone.Width) Assert.AreNotEqual(shape,At(x+1,y-1));
                }
                Assert.AreEqual(10,shapes.Count);
            }
        }

        [TestCase("Overworld.14.2.0",true)]
        [TestCase("Overworld.13.1.0",true)]
        [TestCase("Overworld.16.2.0",true)]
        [TestCase("Overworld.19.2.0",false)]
        [TestCase(Crossing,false)]
        public void ReedMazeKeepsTheMatUnderItsOwnVisiblePlant(string id,bool bed)
        {
            zone=Attach(id);
            Add("Grass");
            var rush=Add("Reeds");
            var at=zone.GetCell(X,Y);
            using var paint=new Paint(world,zone);
            foreach (int form in new[] {0,1,2,1})
            {
                rush.SetIntProperty(SoddenCompositionPlan.ReedFormKey,form);
                paint.Dirty(X,Y);
                paint.Step();
                var mat=paint.DecorationAt(X,Y);
                Assert.NotNull(mat);
                if (bed)
                {
                    int drift=FormationSelector.StableIndex(id,10);
                    int stem=PeatWorksRelief.ReedPattern(drift,X,Y);
                    Assert.AreEqual(PeatWorksPalette.ReedMat(form,stem),MarshFrame(mat));
                }
                else Assert.Less(MarshFrame(mat),MarshIndex("FenEnd"));
                at.IsVisible=false;
                paint.Dirty(X,Y);
                paint.Step();
                Assert.IsNull(paint.DecorationAt(X,Y));
                at.IsVisible=true;
                paint.Dirty(X,Y);
                paint.Step();
                Assert.AreSame(mat,paint.DecorationAt(X,Y));
            }
            Assert.True(zone.RemoveEntity(rush));
            paint.Dirty(X,Y);
            paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));
        }

        [Test] public void ReedMazeShadowAndFollowingMarshBandsFitBothPages()
        {
            int afterWetWood=PeatWorksPalette.WetWood+3*PeatWorksPalette.TreeCount;
            Assert.AreEqual(afterWetWood,MarshIndex("FenEnd"));
            Assert.AreEqual(afterWetWood,PeatWorksPalette.ReedMat(1,0));
            Assert.AreEqual(afterWetWood+19,PeatWorksPalette.ReedMat(2,9));
            int snags=afterWetWood+20;
            Assert.AreEqual(snags,PeatWorksPalette.MossSnag);
            Assert.AreEqual(snags+6*9,PeatWorksPalette.MossBack);
            Assert.AreEqual(snags+6*12,PeatWorksPalette.MossWet);
            int beds=snags+6*15;
            Assert.AreEqual(beds,PeatWorksPalette.MineralBed);
            Assert.AreEqual(beds+64,PeatWorksPalette.LastBrine);
            Assert.AreEqual(beds+80,PeatWorksPalette.DrySalt);
            Assert.AreEqual(beds+96,PeatWorksPalette.DampSalt);
            int count=(beds+112+31)/32*32;
            Assert.AreEqual(count,MarshIndex("Count"));
            using var palette=new PeatWorksPalette();
            foreach(int step in new[]{0,PeatWorksRelief.DuskSteps})
            {
                palette.SetLight(step);
                UnityEngine.Color32[] Pixels(int k)
                {
                    var tile=palette.Get(beds+k);
                    Assert.AreEqual(beds+k,MarshFrame(tile));
                    var sprite=tile.sprite;
                    var pixels=new UnityEngine.Color32[16*24];
                    Assert.AreEqual(count/32*48,sprite.texture.height);
                    Assert.True(PeatWorksPalette.CopyBody(sprite.texture,sprite.rect,16,24,pixels));
                    if (k<64) foreach(var pixel in pixels)
                        if (pixel.a!=255) Assert.Fail($"Clear ground in {k}, step {step}");
                    return pixels;
                }
                for(int mask=0;mask<16;mask++)
                {
                    var dry=Pixels(mask);
                    var low=Pixels(mask+16);
                    var full=Pixels(mask+32);
                    var trace=Pixels(mask+48);
                    var open=Pixels(mask+64);
                    var clay=Pixels(mask+80);
                    var damp=Pixels(mask+96);
                    int wet=0,beads=0;
                    for(int p=0;p<low.Length;p++)
                    {
                        if ((open[p].a==255 && !open[p].Equals(low[p])) ||
                            (clay[p].a==255 && !clay[p].Equals(dry[p])) ||
                            (damp[p].a==255 && !damp[p].Equals(trace[p])))
                            Assert.Fail($"Bank moved under a visitor at {mask}/{p} in step {step}");
                        if (p%16<3 || p%16>12) continue;
                        if (!trace[p].Equals(dry[p])) beads++;
                        if (!trace[p].Equals(low[p]) && low[p].b>low[p].r+30 &&
                            low[p].g>low[p].r+20) wet++;
                    }
                    if (mask==0)
                    {
                        // A standing traveler can cover columns 2 through
                        // 13. Keep a little sky to either side of that pose.
                        foreach (int edge in new[]{1,14})
                        {
                            bool flash=false;
                            for(int y=0;y<24;y++)
                            {
                                int k=16*y+edge;
                                var color=low[k];
                                if (color.b>color.r+30 && color.g>color.r+20 &&
                                    color.g>trace[k].g+40 && color.g>dry[k].g+40)
                                    flash=true;
                            }
                            Assert.True(flash,$"Last brine hidden at {edge} in step {step}");
                        }
                        // Either the sleeve or the dipping flask can
                        // cover one end of the low reflection.
                        foreach(int start in new[]{1,12})
                        Assert.True(Enumerable.Range(0,4).Any(y=>Enumerable.Range(start,3).All(x=>
                        {
                            int k=16*y+x;
                            return low[k].b>low[k].r+30 && low[k].g>trace[k].g+40 &&
                                low[k].g>dry[k].g+40;
                        })),$"The last water needs a visible heel by column {start}");
                        foreach (var pixels in new[]{open,clay,damp})
                        for (int y=0;y<24;y++)
                        {
                            Assert.Zero(pixels[16*y].a,"Unconnected west bank");
                            Assert.Zero(pixels[16*y+15].a,"Unconnected east bank");
                        }
                    }
                    Assert.Greater(beads,0,"A spent film must differ from dry mud.");
                    Assert.GreaterOrEqual(wet,48,"The last liquid must reach the low bank on both pages.");
                    CollectionAssert.AreNotEqual(full,low);
                }
            }
        }

        [Test] public void ReedMazeKeepsEachBladeAndRootStillAtDusk()
        {
            using var palette=new PeatWorksPalette();
            var day=new UnityEngine.Color32[16*24];
            var night=new UnityEngine.Color32[16*24];
            var shapes=new System.Collections.Generic.HashSet<string>();
            for (int form=1; form<=2; form++)
            for (int pattern=0; pattern<10; pattern++)
            foreach (bool under in new[] {false,true})
            {
                int index=under ? PeatWorksPalette.ReedMat(form,pattern)
                    : PeatWorksPalette.ReedFrame(form,pattern);
                void Frame(int step,UnityEngine.Color32[] into)
                {
                    palette.SetLight(step);
                    var sprite=palette.Get(index).sprite;
                    Assert.True(PeatWorksPalette.CopyBody(sprite.texture,sprite.rect,16,24,into));
                }
                Frame(0,day);
                Frame(PeatWorksRelief.DuskSteps,night);
                var silhouette=new char[day.Length];
                for (int p=0;p<day.Length;p++)
                {
                    // A translucent pool of light can appear behind a head.
                    // The actual dry stems should never dissolve or regrow.
                    bool stroke=day[p].a>=128;
                    if (stroke!=(night[p].a>=128)) Assert.Fail($"Shifted blade in {index} at {p}");
                    silhouette[p]=stroke ? '#' : '.';
                }
                if (!under) Assert.True(shapes.Add(new string(silhouette)),"Repeated rush");
            }
            Assert.AreEqual(20,shapes.Count);
        }

        [Test] public void ReedMazePlumesReuseTilesAndReleaseTheBank()
        {
            int previousRows=(MarshIndex("FootpathEnd")+31)/32;
            Assert.LessOrEqual(MarshIndex("ReedEnd"),previousRows*32,"Keep the existing sheet size.");
            zone=Attach(OrdinaryAddress(Formation.ReedMaze));
            Add("Grass");
            var rush=Add("Reeds");
            using var paint=new Paint(world,zone);
            paint.Step();
            var old=paint.At(X,Y);
            rush.SetIntProperty(SoddenCompositionPlan.ReedFormKey,1);
            paint.Dirty(X,Y); paint.Step();
            var tall=paint.At(X,Y);
            Assert.AreNotSame(old,tall);
            Assert.True(PeatArt(tall));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(tall,paint.At(X,Y));
            rush.SetIntProperty(SoddenCompositionPlan.ReedFormKey,2);
            paint.Dirty(X,Y); paint.Step();
            var low=paint.At(X,Y);
            Assert.AreNotSame(old,low);
            Assert.AreNotSame(tall,low);
            Assert.True(PeatArt(low));
            zone.GetCell(X,Y).IsVisible=false;
            zone.GetCell(X,Y).Explored=false;
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
            zone.GetCell(X,Y).Explored=zone.GetCell(X,Y).IsVisible=true;
            Assert.True(zone.RemoveEntity(rush));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.At(X,Y));
        }
    }
}
