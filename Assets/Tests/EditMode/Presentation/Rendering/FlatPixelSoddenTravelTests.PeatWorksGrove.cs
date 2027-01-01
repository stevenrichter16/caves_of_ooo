using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test] public void PeatGroveCrownTracksTheRootTwoRowsBelowIt()
        {
            PeatHome();
            for (int x=X-1;x<=X+1;x++)
            for (int y=Y-2;y<=Y;y++) Add("Grass",x,y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var tree = Add("DeadTree");
            paint.Dirty(X,Y); paint.Step();
            var crown = paint.BranchAt(X,Y-2);
            Assert.True(PeatArt(crown));
            Assert.True(View().BlocksMovement);
            Assert.False(View(X,Y-2).BlocksMovement);
            var traveler = Add("Player",X,Y-2);
            paint.Dirty(X,Y-2); paint.Step();
            var grid=paint.Renderer.transform.parent;
            var decor=grid.Find("Foreground branches").GetComponent<Tilemap>();
            Assert.Greater(decor.GetComponent<TilemapRenderer>().sortingOrder,AnimatedEntityRenderer.BodySortingOrder);
            var wood=grid.Find("Rear wood").GetComponent<Tilemap>();
            Assert.Less(wood.GetComponent<TilemapRenderer>().sortingOrder,AnimatedEntityRenderer.BodySortingOrder);
            Assert.True(wood.HasTile(new Vector3Int(X,Zone.Height-Y,0)));
            Assert.AreSame(crown,paint.BranchAt(X,Y-2));
            Assert.IsNull(paint.BranchAt(X,Y));
            Assert.AreSame(traveler,View(X,Y-2).Owner);
            Assert.That(decor.GetColor(new Vector3Int(X,Zone.Height-1-Y+2,0)).a,Is.EqualTo(.84f).Within(.005f));
            Assert.True(zone.RemoveEntity(traveler));
            paint.Dirty(X,Y-2); paint.Step();
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.BranchAt(X,Y-2));
            zone.GetCell(X,Y).IsVisible = true;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(crown,paint.BranchAt(X,Y-2));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y); paint.Step();
            for (int x=X-1;x<=X+1;x++)
            for (int y=Y-2;y<=Y;y++) Assert.IsNull(paint.BranchAt(x,y));
            Assert.Zero(wood.GetUsedTilesCount());
        }

        [Test] public void PeatGroveLowSedgesComeOnlyFromVisibleReedsAndNeverCoverBoards()
        {
            PeatHome();
            Add("Grass"); Add("Grass",X+1,Y);
            var reed = Add("Reeds");
            using var paint = new Paint(world,zone);
            var prior=TurnManager.Active;
            try
            {
                var clock=new TurnManager();
                typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount)).SetValue(clock,WorldClock.DayLengthTicks/4);
                paint.Step();
                var fringe=paint.DecorationAt(X+1,Y);
                Assert.True(PeatArt(fringe));
                zone.GetCell(X,Y).IsVisible=false;
                paint.Dirty(X,Y); paint.Step();
                Assert.IsNull(paint.DecorationAt(X+1,Y));
                zone.GetCell(X,Y).IsVisible=true;
                paint.Dirty(X,Y); paint.Step();
                Assert.AreSame(fringe,paint.DecorationAt(X+1,Y));
                var board=Add("Duckboard",X+1,Y);
                paint.Dirty(X+1,Y); paint.Step();
                Assert.AreSame(board,View(X+1,Y).Owner);
                Assert.IsNull(paint.DecorationAt(X+1,Y));
                Assert.True(zone.RemoveEntity(board));
                Assert.True(zone.RemoveEntity(reed));
                paint.Dirty(X,Y); paint.Step();
                Assert.IsNull(paint.DecorationAt(X+1,Y));
            }
            finally { typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior); }
        }

        [Test] public void PeatGroveCastsShadeOnlyFromAnObservedStandingTree()
        {
            PeatHome();
            Add("Grass"); Add("Grass",X,Y+1);
            var tree = Add("DeadTree");
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var layer = (Tilemap)Read(env,"_flatGroundShadowTilemap");
            var below = new Vector3Int(X,Zone.Height-2-Y,0);
            var shade = layer.GetTile<Tile>(below);
            Assert.True(PeatArt(shade));
            var view = layer.GetComponent<TilemapRenderer>();
            var still = (Material)Read(env,"_flatGroundShadowMaterial");
            env.ObserveWind(zone,Vector2.left,true,17,4);
            var moving = view.sharedMaterial;
            Assert.AreEqual("Hidden/CavesOfOoo/SnagShade",moving.shader.name);
            Assert.AreEqual(PeatWorksPalette.SnagShadePage,moving.GetVector("_ShadePage"));
            var writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
            env.WindFrame(6);
            Assert.AreEqual(env.WindAt(6),moving.GetVector("_Wind"));
            Assert.AreEqual(6,moving.GetFloat("_Seconds"));
            Assert.AreEqual(writes,EnvironmentSpriteRenderer.Perf.TilemapWrites);
            env.HideWind();
            Assert.AreSame(still,view.sharedMaterial);
            env.ObserveWind(zone,Vector2.right,false,17,7);
            Assert.AreSame(moving,view.sharedMaterial);
            Write(env,"_flatTreeContactShadowEnabled",false);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(layer.HasTile(below));
            Write(env,"_flatTreeContactShadowEnabled",true);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(shade,layer.GetTile(below));
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            Assert.False(layer.HasTile(below));
            zone.GetCell(X,Y).IsVisible = true;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(shade,layer.GetTile(below));
            Assert.True(zone.RemoveEntity(tree));
            paint.Dirty(X,Y); paint.Step();
            Assert.False(layer.HasTile(below));
        }
    }
}
