using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [Test]
        public void FrontDuneFlightShowsItsTreadsAboveBothRowsOfSolidBacking()
        {
            var prior=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                zone=manager.GetZone("Overworld.19.14.0");
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach(var c in zone.UpperCells)c.IsVisible=c.Explored=true;
                var plan=zone.UpperLayout;
                var top=zone.UpperCells.First(c=>plan.TryStair(c.X,c.Y,out var f) && f.y>c.Y);
                using var paint=new Paint(world,zone);
                paint.Step();
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                var steps=(Tilemap)Read(env,"upperCrowns");
                Assert.NotNull(steps.GetTile(new Vector3Int(top.X,Zone.Height-1-top.Y,0)));
                for(int y=top.Y;y>=top.Y-1;y--)
                {
                    if(!plan.TrySupport(top.X,y,out _))continue;
                    Assert.AreEqual(SeenTerrain.Dune,zone.LastSeenTerrain[y*Zone.Width+top.X]);
                    Assert.NotNull(paint.GroundAt(top.X,y));
                    Assert.IsNull(paint.At(top.X,y),"Backing covers the steps on the actor layer");
                }
            }
            finally { ArchwayArt.PlatformSetting=prior; }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void VisibleFootBodyCrossesTheRealStairWithOneContinuousAnchor(bool side)
        {
            var prior=ArchwayArt.PlatformSetting;
            try
            {
                ArchwayArt.PlatformSetting=PlatformArtMode.Original;
                zone=manager.GetZone("Overworld.18.15.0");
                manager.SetActiveZone(zone);
                Reveal(zone);
                foreach(var c in zone.UpperCells)c.IsVisible=c.Explored=true;
                var plan=zone.UpperLayout;
                var top=zone.UpperCells.First(c=>plan.TryStair(c.X,c.Y,out var p) && (p.y==c.Y)==side);
                Assert.True(plan.TryStair(top.X,top.Y,out var foot));
                var low=zone.GetCell(foot.x,foot.y);
                var hunter=content.Factory.CreateEntity("SunStriker");
                Assert.True(zone.AddEntity(hunter,low.X,low.Y));
                using var paint=new Paint(world,zone);
                paint.Step();
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                var ground=(Tilemap)Read(env,"_overlayTilemap");
                var deck=(Tilemap)Read(env,"upperObjects");
                var riser=(Tilemap)Read(env,"upperCrowns");
                var bank=(Tilemap)Read(env,"masonry");
                Vector3Int At(Cell c)=>new(c.X,Zone.Height-1-c.Y,0);
                Vector3 Anchor(Cell c)
                {
                    var map=c.Level==WalkLevel.Upper ? deck : ground;
                    var k=At(c);
                    Assert.NotNull(map.GetTile(k));
                    return map.CellToLocal(k)+map.transform.localPosition+
                        map.GetTransformMatrix(k).MultiplyPoint3x4(Vector3.zero);
                }
                void Step(Cell from,Cell to)
                {
                    Assert.True(zone.CommitStep(hunter,from,to));
                    env.MoveTileActor(hunter,zone,from.X,from.Y,to.X,to.Y,false);
                    paint.Dirty(from.X,from.Y);
                    paint.Dirty(to.X,to.Y);
                    paint.Step();
                }
                void Settle()
                {
                    Write(env,"_walkClock",(float)Read(env,"_walkClock")+.6f);
                    Write(env,"_bodyFrame",-1);
                    typeof(EnvironmentSpriteRenderer).GetMethod("SubmitBodyFrame",I).Invoke(env,null);
                }
                var baseSpot=Anchor(low);
                var groundInk=ground.GetColor(At(low));
                Assert.Less(riser.GetComponent<TilemapRenderer>().sortingOrder,
                    ground.GetComponent<TilemapRenderer>().sortingOrder);
                Assert.NotNull(riser.GetTile(At(side?low:top)));
                Step(low,top);
                Assert.Less(Vector3.Distance(baseSpot,Anchor(top)),.01f,"jump on first frame");
                Assert.AreEqual(groundInk,deck.GetColor(At(top)),"second night tint");
                Settle();
                Assert.AreEqual(ArchwayArt.Lift+ArchwayArt.FootInset,
                    Mathf.RoundToInt(16*(Anchor(top)-deck.CellToLocal(At(top))).y));
                var highSpot=Anchor(top);
                Step(top,low);
                Assert.Less(Vector3.Distance(highSpot,Anchor(low)),.01f,"jump on descent");
                Settle();
                Assert.Less(Vector3.Distance(baseSpot,Anchor(low)),.01f);

                // Both commits precede the next paint. The second one must
                // still travel over the top of the stair, even at a bend.
                var next=zone.UpperCells.Where(c=>
                    c!=top && Mathf.Abs(c.X-top.X)<=1 && Mathf.Abs(c.Y-top.Y)<=1 &&
                    zone.StepDestination(top,c.X,c.Y)==c &&
                    zone.CanPlaceOnLevel(hunter,c.X,c.Y,WalkLevel.Upper))
                    .OrderByDescending(c=>side ? c.X==top.X : c.Y==top.Y).First();
                Assert.True(zone.CommitStep(hunter,low,top));
                env.MoveTileActor(hunter,zone,low.X,low.Y,top.X,top.Y,false);
                Step(top,next);
                Assert.Less(Vector3.Distance(baseSpot,Anchor(next)),.01f,"lost first stride");
                Write(env,"_walkClock",(float)Read(env,"_walkClock")+.083f);
                Write(env,"_bodyFrame",-1);
                typeof(EnvironmentSpriteRenderer).GetMethod("SubmitBodyFrame",I).Invoke(env,null);
                Assert.Less(Vector3.Distance(highSpot,Anchor(next)),.01f,"missed intermediate tread");
                top.IsVisible=false;
                Write(env,"_bodyFrame",-1);
                typeof(EnvironmentSpriteRenderer).GetMethod("SubmitBodyFrame",I).Invoke(env,null);
                Assert.AreEqual(Vector3.zero,env.TileActorOffset(hunter,next,out _,out _));
                Assert.AreEqual(ArchwayArt.Lift+ArchwayArt.FootInset,
                    Mathf.RoundToInt(16*(Anchor(next)-deck.CellToLocal(At(next))).y));
                top.IsVisible=true;
                Step(next,top); Settle();
                Step(top,low); Settle();
                low.IsVisible=top.IsVisible=zone.GetCell(top.X,top.Y).IsVisible=false;
                paint.Dirty(low.X,low.Y);paint.Dirty(top.X,top.Y);paint.Step();
                Assert.IsNull(riser.GetTile(At(side?low:top)));
                Assert.NotNull(bank.GetTile(At(top)));
                Assert.IsNull(deck.GetTile(At(top)));
                Assert.IsNull(ground.GetTile(At(low)));
            }
            finally { ArchwayArt.PlatformSetting=prior; }
        }
    }
}
