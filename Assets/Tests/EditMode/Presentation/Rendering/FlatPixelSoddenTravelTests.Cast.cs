using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(Quay,"Elder")]
        [TestCase(Quay,"Quartermaster")]
        [TestCase(Quay,"Innkeeper")]
        [TestCase(Quay,"VillageChild")]
        [TestCase(Quay,"Villager")]
        [TestCase(Quay,"Scribe")]
        [TestCase(Quay,"PeatCutter")]
        [TestCase(Quay,"Merchant")]
        [TestCase(Crossing,"SoddenPassageGuard")]
        [TestCase(SoddenDistrictPlan.StopZoneID,"PeatCutter")]
        public void LocalFigurePaintTracksTheVisibleOwner(string id,string bp)
        {
            zone=Attach(id); Add(id==Quay ? "Floor" : "Grass"); var local=Add(bp);
            using var paint=new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.At(X,Y)),bp);
            var body=paint.At(X,Y);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,local,X,Y,out var portrait,out _));
            Assert.AreSame(body.sprite,portrait);
            local.GetPart<RenderPart>().DisplayName="A changed name";
            local.SetTag("AtWork");
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(body,paint.At(X,Y));
            var render=local.GetPart<RenderPart>();
            render.VisualVariant="custom";
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            render.VisualVariant=null;
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y); paint.Step();
            var rememberedGround=paint.At(X,Y);
            Assert.AreNotSame(body,rememberedGround);
            Assert.True(zone.RemoveEntity(local));
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(rememberedGround,paint.At(X,Y),"Only remembered terrain should remain.");
        }

        [TestCase(Quay,"Elder")]
        [TestCase(Quay,"Quartermaster")]
        [TestCase(Quay,"Innkeeper")]
        [TestCase(Quay,"VillageChild")]
        [TestCase(Quay,"Villager")]
        [TestCase(Quay,"Scribe")]
        [TestCase(Quay,"PeatCutter")]
        [TestCase(Quay,"Merchant")]
        [TestCase(Crossing,"SoddenPassageGuard")]
        [TestCase(SoddenDistrictPlan.StopZoneID,"PeatCutter")]
        public void LocalFigureMotionOwnsOneBodyAndReleasesOnFog(string id,string bp)
        {
            zone=Attach(id); Add(id==Quay ? "Floor" : "Grass"); var actor=Add(bp);
            using var paint=new Paint(world,zone);
            // The saved HUD fixture is deliberately inactive. Use its live grid
            // so Unity runs the motion component's normal teardown and unhooks it.
            var motion=paint.Renderer.transform.parent.gameObject.AddComponent<AnimatedEntityRenderer>();
            motion.Init((_,__,___)=>Color.white);
            motion.SetFlatPixelMode(true); motion.SetZone(zone);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            env.SetFlatActorObserver(motion.ObserveFlatCell);
            paint.Step();
            Assert.True(motion.CanRender(actor));
            Assert.IsNull(paint.At(X,Y),"Animated body replaces the static one.");
            Assert.True(motion.ObserveFlatCell(zone,actor,X,Y));
            zone.GetCell(X,Y).IsVisible=false;
            motion.ReconcileFlatViews();
            Assert.False(motion.ObserveFlatCell(zone,actor,X,Y));
            zone.GetCell(X,Y).IsVisible=true;
            actor.GetPart<RenderPart>().RenderString="?";
            Assert.False(motion.CanRender(actor));
        }

        [Test] public void LocalFigureMerchantPackNeedsAnActualJourney()
        {
            zone=Attach(Crossing);
            Add("Grass"); var merchant=Add("Merchant");
            using var paint=new Paint(world,zone); paint.Step();
            var ordinary=paint.At(X,Y);
            merchant.GetPart<RenderPart>().DisplayName="wayfaring merchant";
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(ordinary,paint.At(X,Y));
            merchant.Properties[WorldTravellers.OriginProperty]="the fen";
            paint.Dirty(X,Y); paint.Step();
            Assert.True(PeatArt(paint.At(X,Y)));
            merchant.Properties.Remove(WorldTravellers.OriginProperty);
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(ordinary,paint.At(X,Y));
        }

        [TestCase(0,0)]
        [TestCase(79,24)]
        public void FieldLabelEdgesKeepTheEntireNumberAndLongestWord(int x,int y)
        {
            zone=Attach(Crossing);
            var owner=Add("SoddenPassageGuard",x,y);
            var grid=new GameObject("Border",typeof(Grid));
            var go=new GameObject("FX",typeof(Tilemap),typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform);
            var map=go.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map){ CompactReadouts=true };
            try
            {
                AsciiFxBus.Clear(); fx.SetZone(zone);
                string label=new string('W',AsciiFxBus.MaxEventTextLength);
                AsciiFxBus.EmitFloatingNumber(zone,owner,int.MaxValue,"&R");
                AsciiFxBus.EmitEventText(zone,owner,label,"&C");
                fx.Update(0);
                var receipts=new System.Collections.Generic.HashSet<string>();
                foreach(var position in map.cellBounds.allPositionsWithin)
                {
                    var tile=map.GetTile<Tile>(position);
                    if (tile==null) continue;
                    receipts.Add(tile.name);
                    var sprite=tile.sprite;
                    var r=sprite.rect;
                    var strip=sprite.texture.GetPixels((int)r.x,(int)r.y,(int)r.width,(int)r.height);
                    int ink=0;
                    for(int pixel=0;pixel<strip.Length;pixel++)
                    {
                        if (strip[pixel].a==0) continue;
                        int worldX=position.x*16+8+pixel%(int)r.width-(int)r.width/2;
                        Assert.That(worldX,Is.InRange(0,Zone.Width*16-1));
                        if (strip[pixel].g>.45f) ink++;
                    }
                    Assert.Greater(ink,100);
                }
                CollectionAssert.AreEquivalent(new[]{"2147483647",label},receipts);
                Assert.Zero(fx.ActiveBurstCount);
                fx.Update(10);
                Assert.Zero(map.GetUsedTilesCount());
            }
            finally
            {
                fx.CompactReadouts=false;
                AsciiFxBus.Clear();
                Object.DestroyImmediate(grid);
            }
        }

        [TestCase(35,2)]
        [TestCase(36,3)]
        [TestCase(0,0)]
        [TestCase(79,24)]
        public void FieldLabelsShareSpaceAndDisappearOnLostSight(int x,int y)
        {
            zone=Attach(Crossing);
            var watcher=Add("SoddenPassageGuard",x,y);
            if(x==35 || x==36) Add("SoddenPassagePost",36,2);
            var grid=new GameObject("Labels",typeof(Grid));
            var go=new GameObject("FX",typeof(Tilemap),typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform);
            var map=go.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map);
            try
            {
                AsciiFxBus.Clear();
                fx.CompactReadouts=true;
                fx.SetZone(zone);
                AsciiFxBus.EmitFloatingNumber(zone,watcher,4,"&R");
                AsciiFxBus.EmitEventText(zone,watcher,"Bleeding","&R");
                fx.Update(0);
                Assert.AreEqual(1,fx.ActiveNumberCount);
                Assert.AreEqual(1,fx.ActiveEventTextCount);
                Assert.False(fx.HasBlockingFx);
                Assert.AreEqual(2,map.GetUsedTilesCount());
                Assert.IsNull(map.GetTile(new Vector3Int(x,Zone.Height-1-y,0)));
                if(x==35)
                {
                    Assert.IsTrue(map.HasTile(new Vector3Int(35,Zone.Height-2,0)));
                    Assert.IsTrue(map.HasTile(new Vector3Int(35,Zone.Height-1,0)));
                }
                if (x==36)
                {
                    Assert.IsTrue(map.HasTile(new Vector3Int(36,Zone.Height-5,0)));
                    Assert.IsTrue(map.HasTile(new Vector3Int(36,Zone.Height-6,0)));
                }
                zone.GetCell(x,y).IsVisible=false;
                fx.Update(.01f);
                Assert.Zero(fx.ActiveNumberCount); Assert.Zero(fx.ActiveEventTextCount);
                Assert.Zero(map.GetUsedTilesCount());
            }
            finally
            {
                fx.CompactReadouts=false;
                AsciiFxBus.Clear();
                Object.DestroyImmediate(grid);
            }
        }
    }
}
