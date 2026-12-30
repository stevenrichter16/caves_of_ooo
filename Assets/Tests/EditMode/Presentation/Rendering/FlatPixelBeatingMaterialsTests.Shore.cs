using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void BrineMarginTracksStockJoinsAndTheDisclosedVisitor()
        {
            Add("Sand");
            Add("Sand",X+1,Y);
            var pool=Add("BrinePool");
            var other=Add("BrinePool",X+1,Y);
            var traveler=Add("Player",X-1,Y);
            using var paint=new Paint(world,zone);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            using var cues=new NearbyInteractionCues(null,null,0,env);
            int slot=(Zone.Height-1-Y)*Zone.Width+X;
            Color32 Mark()
            {
                paint.Dirty(X,Y);
                paint.Dirty(X+1,Y);
                paint.Step();
                cues.Refresh(traveler,zone);
                return ((Color32[])Read(env,"windArt"))[slot];
            }
            var first=Mark();
            Assert.True(env.ShowsWater(zone,slot));
            Assert.AreEqual(128,first.b);
            Assert.AreEqual(2,((BrineEdgeTile)paint.At(X,Y)).Joins);
            Assert.AreEqual(1,cues.Count);
            Assert.AreEqual((float)NearbyInteractionCues.Shape.Brine,((Vector4[])Read(cues,"profiles"))[0].x);
            zone.GetCell(X+1,Y).IsVisible=false;
            Mark();
            Assert.AreEqual(0,((BrineEdgeTile)paint.At(X,Y)).Joins);
            zone.GetCell(X+1,Y).IsVisible=true;
            Mark();
            var edge=paint.At(X,Y);
            Assert.AreEqual(2,((BrineEdgeTile)edge).Joins);
            Assert.True(zone.MoveEntity(traveler,X,Y));
            var covered=Mark();
            Assert.AreSame(edge,paint.GroundAt(X,Y));
            Assert.AreEqual(144,covered.b);
            var layer=(UnityEngine.Tilemaps.Tilemap)Read(env,"lowLeaves");
            var at=new Vector3Int(X,Zone.Height-1-Y);
            Assert.AreSame(edge,layer.GetTile(at));
            Assert.AreEqual(first.g,covered.r);
            Assert.AreEqual(0,covered.g);
            Assert.True(zone.MoveEntity(traveler,X-1,Y));
            Mark();
            Assert.AreSame(edge,paint.At(X,Y));
            Assert.IsNull(layer.GetTile(at));
            Assert.True(zone.RemoveEntity(other));
            Mark();
            Assert.AreEqual(0,((BrineEdgeTile)paint.At(X,Y)).Joins);
            pool.GetPart<LiquidPoolPart>().Volume=0;
            Assert.AreEqual(0,Mark().b);
            Assert.False(env.ShowsWater(zone,slot));
            Assert.False(paint.At(X,Y) is BrineEdgeTile);
            pool.GetPart<LiquidPoolPart>().Volume=1;
            Assert.AreEqual(128,Mark().b);
            zone.GetCell(X,Y).IsVisible=false;
            Assert.AreEqual(0,Mark().b);
            Assert.Zero(cues.Count);
            zone.GetCell(X,Y).IsVisible=true;
            pool.GetPart<RenderPart>().VisualVariant="alternate shore";
            Assert.AreEqual(0,Mark().b);
        }

        [Test]
        public void AnkleWaterWaitsForTheCommittedFootThenClearsWithThePool()
        {
            Add("Sand");
            Add("Sand",X-1,Y);
            var brine=Add("BrinePool").GetPart<LiquidPoolPart>();
            var walker=Add("Player",X-1,Y);
            using var paint=new Paint(world,zone);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var actors=paint.Renderer.gameObject.AddComponent<AnimatedEntityRenderer>();
            var at=zone.GetCell(X,Y);
            try
            {
                actors.Init(null);
                actors.SetZone(zone);
                actors.SetFlatPixelMode(true);
                actors.WorkTerrain=env;
                actors.TileActorMoved=env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                Assert.False(env.WaitingForWaterStep(walker,at,actors));
                Assert.True(MovementSystem.TryMove(walker,zone,1,0));
                Assert.True(env.WaitingForWaterStep(walker,at,actors),"The status queue drains before the new tile is submitted.");
                paint.Step();
                float now=Time.unscaledTime;
                env.WindFrame(now);
                Assert.True(env.WaitingForWaterStep(walker,at,actors));
                Assert.False(env.WaitingForWaterStep(walker,zone.GetCell(X-1,Y),actors));
                var tips=(UnityEngine.Tilemaps.Tilemap)Read(env,"lowLeaves");
                var material=tips.GetComponent<UnityEngine.Tilemaps.TilemapRenderer>().sharedMaterial;
                var foot=new Vector3Int(X,Zone.Height-1-Y);
                Assert.AreSame(paint.GroundAt(X,Y),tips.GetTile(foot));
                Assert.AreEqual(1,material.GetFloat("_StepCount"));
                Assert.Less(material.GetVectorArray("_StepRings")[0].y,0);
                actors.AdvancePresentation(.18f);
                env.WindFrame(now+.18f);
                Assert.False(env.WaitingForWaterStep(walker,at,actors));
                Assert.AreEqual(0,material.GetVectorArray("_StepRings")[0].y);
                env.WindFrame(now+1);
                Assert.Zero(material.GetFloat("_StepCount"));
                Assert.IsNotNull(tips.GetTile(foot));
                brine.Volume=0;
                paint.Dirty(X,Y);
                paint.Step();
                Assert.IsNull(tips.GetTile(foot));
            }
            finally
            {
                env.SetFlatActorObserver(null);
                // The EditMode rig never activates this component. Release the static visual hooks.
                typeof(AnimatedEntityRenderer).GetMethod("OnDestroy",I).Invoke(actors,null);
            }
        }

        [Test]
        public void WadingLeavesNoRectangularObjectOutlineAcrossTheInterior()
        {
            for (int y=Y-2;y<=Y+2;y++)
            for (int x=X-2;x<=X+2;x++)
            {
                Add("Sand",x,y);
                Add("BrinePool",x,y);
            }
            var traveler=Add("Player");
            using var paint=new Paint(world,zone);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            using var cues=new NearbyInteractionCues(null,null,0,env);
            paint.Step();
            cues.Refresh(traveler,zone);
            var profiles=(Vector4[])Read(cues,"profiles");
            var joins=(Vector4[])Read(cues,"joins");
            int neighbors=0;
            for(int i=0;i<cues.Count;i++)
            {
                if(profiles[i].x==(float)NearbyInteractionCues.Shape.Underfoot) continue;
                Assert.AreEqual((float)NearbyInteractionCues.Shape.Brine,profiles[i].x);
                Assert.AreEqual(Vector4.one,joins[i]);
                neighbors++;
            }
            Assert.AreEqual(8,neighbors);
            Assert.AreEqual(15,((BrineEdgeTile)paint.At(X+1,Y)).Joins);
            zone.GetCell(X+2,Y).IsVisible=false;
            paint.Dirty(X+2,Y);
            paint.Step();
            cues.Refresh(traveler,zone);
            Assert.AreEqual(13,((BrineEdgeTile)paint.At(X+1,Y)).Joins);
        }

        [Test]
        public void DrySaltNeverWrapsToTheCyanOfBrine()
        {
            var root=new GameObject("Salt study");
            try
            {
                using var relief=new BeatingRelief(root.transform);
                typeof(BeatingRelief).GetMethod("DrawCrossings",I).Invoke(relief,null);
                var pixels=(Color32[])Read(relief,"pixels");
                int Slot(string name)=>(int)typeof(BeatingRelief).GetField(name,S).GetRawConstantValue();
                void Check(int start,int end)
                {
                    for(int slot=start;slot<end;slot++)
                    {
                        int pale=0;
                        for(int y=0;y<24;y++)
                        for(int x=0;x<16;x++)
                        {
                            var t=pixels[(slot/32*24+y)*512+slot%32*16+x];
                            if (t.a!=255 || t.r<t.g || t.g<t.b)
                                Assert.Fail($"False liquid edge at {slot}, {x},{y} = {t}");
                            if (t.g>180) pale++;
                        }
                        Assert.Greater(pale,40,$"No visible flake on {slot}");
                        if (slot%16==0) Assert.Less(pale,265,$"Full-height bar on {slot}");
                    }
                }
                Check(Slot("Plate"),Slot("Pool"));
                Check(Slot("ChalkBed"),Slot("Road"));
            }
            finally { Object.DestroyImmediate(root); }
        }

        // Inspect the actual CPU copy used for remembered land. The displayed
        // sheet is no longer readable after its one upload. Each bit means
        // live water continues through that edge, in N E S W order.
        [Test]
        public void OpenBrineKeepsEverySharedEdgeAndNeverFillsADryCorner()
        {
            var root = new GameObject("Shore study");
            try
            {
                using var relief = new BeatingRelief(root.transform);
                var pixels = (Color32[])Read(relief,"pixels");
                int Slot(string id) => (int)typeof(BeatingRelief).GetField(id,S).GetRawConstantValue();
                bool Water(int slot,int x,int y)
                {
                    var texel=pixels[(slot/32*24+23-y)*512+slot%32*16+x];
                    Assert.AreEqual(255,texel.a);
                    return texel.b>texel.r && texel.g>texel.r;
                }
                for(int v=0;v<4;v++)
                for(int mask=1;mask<=15;mask++)
                {
                    int slot=mask==15 ? Slot("Ripples")+v : Slot("Pool")+16*v+mask;
                    string where=$"Variation {v}, mask {mask}";
                    for(int y=9;y<=14;y++)
                    for(int x=6;x<=9;x++)
                        Assert.IsTrue(Water(slot,x,y),where);
                    for(int x=5;x<=10;x++)
                    {
                        Assert.AreEqual((mask&1)!=0,Water(slot,x,0),where);
                        Assert.AreEqual((mask&4)!=0,Water(slot,x,23),where);
                    }
                    for(int y=8;y<=15;y++)
                    {
                        Assert.AreEqual((mask&8)!=0,Water(slot,0,y),where);
                        Assert.AreEqual((mask&2)!=0,Water(slot,15,y),where);
                    }
                    // The sky shader admits a glint only inside this
                    // envelope, with continuing wet neighbors disclosed.
                    bool Inside(int ax,int ay) => ax+ay>=10 && 2*ax+ay>=15;
                    for(int y=0;y<24;y++)
                    for(int x=0;x<16;x++)
                    {
                        int ax=System.Math.Min((mask&8)==0?x:50,(mask&2)==0?15-x:50);
                        int ay=System.Math.Min((mask&1)==0?y:50,(mask&4)==0?23-y:50);
                        bool horizontal=ay>=2 && ay<10 && (mask&10)!=0;
                        bool vertical=ax>=2 && ax<7 && (mask&5)!=0;
                        if((horizontal || vertical) && Inside(ax,ay))
                            Assert.IsTrue(Water(slot,x,y),$"Reflection at {x},{y}. {where}");
                    }
                    if ((mask&9)==0) Assert.IsFalse(Water(slot,2,2),where);
                    if ((mask&3)==0) Assert.IsFalse(Water(slot,13,2),where);
                    if ((mask&6)==0) Assert.IsFalse(Water(slot,13,21),where);
                    if ((mask&12)==0) Assert.IsFalse(Water(slot,2,21),where);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
