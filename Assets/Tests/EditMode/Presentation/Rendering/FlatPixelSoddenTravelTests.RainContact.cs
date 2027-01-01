using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Linq;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test]
        public void RainContactReadsOpaqueInkAndIgnoresSoftGroundShadows()
        {
            var pixels=new Color32[32*48];
            pixels[47*32+16]=new Color32(0,0,0,255);
            pixels[24*32+23]=new Color32(0,0,0,255);
            pixels[32*32+24]=new Color32(0,0,0,255);
            pixels[44*32+31]=new Color32(0,0,0,255);
            pixels[45*32+31]=new Color32(0,0,0,51);
            pixels[47*32+15]=new Color32(0,0,0,255);
            var rim=RainRim.Read(pixels,32,16,24);
            CollectionAssert.AreEqual(new[]{24,0,0,0,0,0,0,1,9,0,0,0,0,0,0,21},
                Enumerable.Range(0,16).Select(rim.Height).ToArray());
        }

        int GroveShowerTick() => RegionalWeather.NextRainWindow(manager.WorldSeed,BiomeType.Grovelands,0)
            * RegionalWeather.WindowTicks;

        // Probe the native air column just as a falling head would.
        static bool RainBody(RegionalRain rain,int x,int y)
            => rain.Receiver(x+y/5,y,out int top)==RegionalRain.Catch.Body && top==y;

        static int RainHeads(RegionalRain rain,int left,int bottom)
        {
            int count=0;
            for (int x=left; x<left+16; x++)
            for (int y=bottom-24; y<bottom; y++)
                if (RainBody(rain,x,y)) count++;
            return count;
        }

        [Test]
        public void RainContactFollowsTheDrawnHoodWhileWalkingAndBreaksAtRestWithoutTakingATurn()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            const int x=32,y=18;
            var traveler=Add("Player",x,y);
            var map=paint.Renderer.BgTilemap;
            map.GetComponentInParent<Grid>().cellSize=new Vector3(1,1.5f,1);
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors=new GameObject("Moving hood").AddComponent<AnimatedEntityRenderer>();
            var root=new GameObject("Rain projection");
            root.transform.position=map.transform.position;
            try
            {
                actors.Init(null,map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                using var rain=new RegionalRain(root.transform) { Actors=actors, Scenery=env };
                int wet=GroveShowerTick(), tick=WorldClock.CurrentTick;
                rain.Present(zone,wet,0,true);
                int y0=y*24, x0=x*16;
                Assert.True(RainBody(rain,x0+7,y0),"Visible top of the hood");
                Assert.False(RainBody(rain,x0,y0),"Transparent corner of the same frame");
                int flashes=0, first=-1, last=-1;
                var columns=new System.Collections.Generic.HashSet<int>();
                for(int i=1;i<=360;i++)
                {
                    rain.Present(zone,wet,i/60d,false);
                    var split=root.transform.Find("Rain on silhouettes");
                    if (!split || !split.GetComponent<MeshRenderer>().enabled) continue;
                    var mesh=split.GetComponent<MeshFilter>().sharedMesh;
                    var v=mesh.vertices;
                    var ink=mesh.colors32;
                    for(int n=0;n<v.Length;n+=4)
                    {
                        int px=Mathf.RoundToInt(v[n].x*16), py=Zone.Height*24-Mathf.RoundToInt(v[n].y*16);
                        if (ink[n].a<170 || px<x0 || px>=x0+16 || py<y0 || py>=y0+8 || !RainBody(rain,px,py)) continue;
                        if (first<0) first=i;
                        if (last!=i) flashes++;
                        columns.Add(px);
                        last=i;
                    }
                }
                Assert.That(flashes,Is.InRange(8,90),"Visible impacts over six seconds, without continuous sparkle.");
                Assert.GreaterOrEqual(columns.Count,4,"Catch both sides of the hood.");
                Assert.Greater(last-first,180,"The rain must continue while the player waits.");
                Assert.AreEqual(tick,WorldClock.CurrentTick);
                Assert.True(MovementSystem.TryMove(traveler,zone,1,0));
                paint.Step();
                rain.Present(zone,wet,6.02,true);
                Assert.Greater(RainHeads(rain,x0,y0+24),0,"The simulation has moved, the drawing has not");
                actors.AdvancePresentation(.25f);
                rain.Present(zone,wet,6.28,false);
                Assert.Zero(RainHeads(rain,x0,y0+24));
                Assert.Greater(RainHeads(rain,x0+16,y0+24),0);
                zone.GetCell(x+1,y).IsVisible=false;
                rain.Present(zone,wet,6.28,true);
                Assert.Zero(RainHeads(rain,x0+16,y0+24));
                rain.Hide();
                Assert.False(root.transform.Find("Rain on silhouettes").GetComponent<MeshRenderer>().enabled);
            }
            finally { Object.DestroyImmediate(actors.gameObject); Object.DestroyImmediate(root); }
        }

        [TestCase("WovenBasket")]
        [TestCase("Chest")]
        [TestCase("MimicChest")]
        [TestCase("Crate")]
        [TestCase("StrongBox")]
        [TestCase("OreCache")]
        [TestCase("HollowLog")]
        public void RainContactUsesTheDisplayedLidAndStopsWhenStorageLeavesSight(string kind)
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            const int x=40,y=12;
            var box=Add(kind,x,y);
            var cell=zone.GetEntityCell(box);
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            using var rain=new RegionalRain(paint.Renderer.BgTilemap.transform) { Scenery=env };
            int wet=GroveShowerTick();
            int Width()
            {
                int count=0;
                for (int u=x*16;u<x*16+16;u++)
                for (int v=y*24;v<y*24+24;v++)
                    if (rain.Receiver(u+v/5,v,out int top)==RegionalRain.Catch.Lid && top==v)
                    { count++; break; }
                return count;
            }
            rain.Present(zone,wet,1,true);
            Assert.Greater(Width(),4,kind);
            Assert.Zero(RainHeads(rain,x*16,(y+1)*24),"No different spray on a disguised chest.");
            cell.IsVisible=false;
            rain.Present(zone,wet,1,true);
            Assert.Zero(Width());
            cell.IsVisible=true;
            rain.Present(zone,wet,1,true);
            Assert.Greater(Width(),4);
            Assert.True(zone.RemoveEntity(box));
            paint.Dirty(x,y);
            paint.Step();
            rain.Present(zone,wet,1,true);
            Assert.Zero(Width());
        }

        [TestCase("PetDog")]
        [TestCase("Shambler")]
        public void RainContactRespondsToDifferentBodiesAndTheirRemoval(string species)
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            const int x=32,y=18;
            var owner=Add(species,x,y);
            var map=paint.Renderer.BgTilemap;
            map.GetComponentInParent<Grid>().cellSize=new Vector3(1,1.5f,1);
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors=new GameObject("Two rain profiles").AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init(null,map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                using var rain=new RegionalRain(map.transform) { Actors=actors, Scenery=env };
                int wet=GroveShowerTick();
                rain.Present(zone,wet,1,true);
                int count=RainHeads(rain,x*16,(y+1)*24);
                Assert.Greater(count,3);
                int first=Enumerable.Range(0,24).First(d=>Enumerable.Range(x*16,16).Any(i=>RainBody(rain,i,y*24+d)));
                if (species=="PetDog") Assert.AreEqual(12,first,"The ears end halfway up the frame.");
                else Assert.Less(first,12);
                rain.Present(zone,wet,1,true);
                Assert.AreEqual(count,RainHeads(rain,x*16,(y+1)*24));
                Assert.True(zone.RemoveEntity(owner));
                paint.Dirty(x,y);
                paint.Step();
                rain.Present(zone,wet,1,true);
                Assert.Zero(RainHeads(rain,x*16,(y+1)*24));
            }
            finally { Object.DestroyImmediate(actors.gameObject); }
        }

        [Test]
        public void RainContactClearsCutVegetationAndNeverSendsRingsAcrossFrozenWater()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            using var rain=new RegionalRain(paint.Renderer.BgTilemap.transform) { Scenery=env };
            int wet=GroveShowerTick();
            rain.Present(zone,wet,2,true);
            bool LeafAt(Cell c)
            {
                for (int x=c.X*16;x<(c.X+1)*16;x++)
                for (int y=c.Y*24;y<(c.Y+1)*24;y++)
                    if (rain.Receiver(x+y/5,y,out int edge)==RegionalRain.Catch.Leaf && y==edge)
                        return true;
                return false;
            }
            var plants=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="FruitingBody")
                .Select(e=>zone.GetEntityCell(e)).Where(c=>c.Level==WalkLevel.Ground).ToArray();
            Assert.IsNotEmpty(plants);
            var cap=plants.FirstOrDefault(LeafAt);
            Assert.NotNull(cap,"The large visible mushroom caps catch rain.");
            string AirAt(int x,int y)=>((System.Array)Read(rain,"surfaces")).GetValue(y*Zone.Width+x).ToString();
            Assert.AreEqual("Water",AirAt(32,18));
            Assert.True(zone.RemoveEntity(cap.GetTopVisibleObject()));
            zone.TileState.AddCold(32,18,5);
            paint.Dirty(cap.X,cap.Y);
            paint.Dirty(32,18);
            paint.Step();
            rain.Present(zone,wet,2,true);
            Assert.False(LeafAt(cap));
            Assert.AreEqual("Hard",AirAt(32,18));
            Assert.AreEqual("Water",AirAt(33,18));
        }

        [TestCase("BrittleHound","16.13",9)]
        [TestCase("GroveLanternMoth","6.5",8)]
        [TestCase("GiantSpider","6.5",1)]
        public void RainContactSharesTheNewWildlifeFrameWithTheOutline(string id,string region,int gesture)
        {
            zone=Attach("Overworld."+region+".0");
            Add("Grass"); Add("Grass",X+1,Y);
            var player=Add("Player",X+1,Y);
            var animal=Add(id);
            using var paint=new Paint(world,zone);
            paint.Step();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            using var rain=new RegionalRain(paint.Renderer.BgTilemap.transform) {Scenery=env};
            var (wx,wy,_)=WorldMap.FromZoneID(zone.ZoneID);
            int wet=RegionalWeather.NextRainWindow(manager.WorldSeed,manager.WorldMap.GetBiome(wx,wy),0)
                * RegionalWeather.WindowTicks;
            rain.Present(zone,wet,1,true);
            int tick=WorldClock.CurrentTick, now=AfflictionPose.ClockStep;
            var advance=typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions",I);
            animal.SetIntProperty("WildlifeStudy",gesture);
            foreach(int age in new[]{18,9,1}) advance.Invoke(env,new object[]{now-age});
            int start=(gesture-1)*FieldBehaviorArt.Frames;
            StringAssert.EndsWith(" "+(start+17),paint.At(X,Y).name);

            // The sky has already advanced this display frame. A resubmitted
            // older pose still needs to catch up before either consumer reads it.
            rain.Present(zone,wet,1,false);
            var tile=paint.At(X,Y);
            StringAssert.EndsWith(" "+(start+18),tile.name);
            var sprite=tile.sprite;
            Assert.AreEqual(32,sprite.rect.height);
            int expected=int.MaxValue;
            for(int x=8;x<24;x++)
            for(int y=31;y>=4;y--)
                if(sprite.texture.GetPixel((int)sprite.rect.x+x,(int)sprite.rect.y+y).a>=.65f)
                    expected=Mathf.Min(expected,Y*24+27-y);
            Assert.Less(expected,int.MaxValue,"The wildlife frame has no visible body.");
            int actual=int.MaxValue;
            for(int x=X*16;x<(X+1)*16;x++)
            for(int y=Y*24-4;y<(Y+1)*24;y++)
                if(RainBody(rain,x,y)) actual=Mathf.Min(actual,y);
            Assert.AreEqual(expected,actual,"Use the drawn silhouette including motion above the cell.");

            using var cues=new NearbyInteractionCues(paint.Renderer.transform,null,0,env);
            cues.Refresh(player,zone);
            rain.Present(zone,wet,1,true);
            Assert.AreSame(tile,paint.At(X,Y));
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [Test]
        public void RainContactFollowsTheSpeakersTileBetweenGroundPaints()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            var seat=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril")
                .Select(e=>zone.GetEntityCell(e)).Single(c=>c.Level==WalkLevel.Ground);
            var map=(UnityEngine.Tilemaps.Tilemap)Read(env,"_overlayTilemap");
            var pos=new Vector3Int(seat.X, Zone.Height-1-seat.Y, 0);
            using var rain=new RegionalRain(paint.Renderer.BgTilemap.transform) { Scenery=env };
            int wet=GroveShowerTick();
            int Top()=>Enumerable.Range(seat.Y*24,24).First(y=>
                Enumerable.Range(seat.X*16,16).Any(x=>RainBody(rain,x,y)));
            rain.Present(zone,wet,1,true);
            int atRest=Top();
            var original=map.GetTransformMatrix(pos);
            map.RemoveTileFlags(pos,UnityEngine.Tilemaps.TileFlags.LockTransform);
            map.SetTransformMatrix(pos,Matrix4x4.Translate(Vector3.down*(3/16f))*original);
            rain.Present(zone,wet,1,false);
            Assert.AreEqual(atRest+3,Top(),"The moving body is no longer at the old painted height.");
            rain.Present(zone,wet,1,true);
            Assert.AreEqual(atRest+3,Top(),"A forced paint should land the same drop.");
            map.SetTransformMatrix(pos,original);
            rain.Present(zone,wet,1.2,false);
            Assert.AreEqual(atRest,Top());
        }

        [Test]
        public void RainContactOnlyOnDisclosedStaticSpeakersAndExposedDecks()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            paint.Step();
            using var rain=new RegionalRain(paint.Renderer.BgTilemap.transform) { Scenery=env };
            int wet=GroveShowerTick();
            var seats=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril")
                .Select(e=>zone.GetEntityCell(e)).ToArray();
            Assert.AreEqual(2,seats.Length);
            foreach (var seat in seats)
            {
                int bottom=(seat.Y+1)*24-ArchwayArt.FootHeight(seat);
                int Heads()=>RainHeads(rain,seat.X*16,bottom);
                rain.Present(zone,wet,3,true);
                Assert.Greater(Heads(),0,seat.Level.ToString());
                seat.IsVisible=false;
                rain.Present(zone,wet,3,true);
                Assert.Zero(Heads());
                seat.IsVisible=true;
                rain.Present(zone,wet,3,true);
                Assert.Greater(Heads(),0);
            }
            var bridge=zone.UpperCells.First(c=>zone.UpperLayout.TrySupport(c.X,c.Y,out var s)
                && s==UpperSupport.Span && !c.BlocksMovement() && !zone.GetCell(c.X,c.Y).BlocksMovement());
            var walker=Add("Player",bridge.X,bridge.Y);
            rain.Present(zone,wet,4,true);
            Assert.False(rain.ExposedBody(zone.GetEntityCell(walker),walker),"The boards shelter the lower road.");
            zone.RemoveEntity(walker);
            Assert.True(zone.AddEntity(walker,bridge.X,bridge.Y,WalkLevel.Upper));
            rain.Present(zone,wet,4,true);
            Assert.True(rain.ExposedBody(zone.GetEntityCell(walker),walker));
        }
    }
}
