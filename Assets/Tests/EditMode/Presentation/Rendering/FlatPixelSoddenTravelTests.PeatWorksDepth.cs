using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("AbandonedFieldWorkRig"),TestCase("PeatWorksStillCase")]
        public void PeatYardBoltedFurnitureHasDepthOnlyWhileInSight(string name)
        {
            PeatHome();
            Add("StoneFloor");
            var item = Add(name);
            using var paint = new Paint(world,zone);
            paint.Step();
            Assert.AreSame(item,View().Owner);
            Assert.True(PeatArt(paint.At(X,Y)));
            var before = paint.At(X,Y);
            item.GetPart<RepairablePart>().Repaired = true;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreNotSame(before,paint.At(X,Y));
            Assert.True(PeatArt(paint.At(X,Y)));
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
            var hidden = FogCell(paint);
            Assert.True(zone.RemoveEntity(item));
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(hidden,FogCell(paint));
        }

        [TestCase("AbandonedFieldWorkRig"),TestCase("PeatWorksStillCase")]
        public void PeatYardDoesNotHideAnExplicitNewFixtureAppearance(string name)
        {
            PeatHome();
            Add("StoneFloor");
            var item = Add(name);
            using var paint = new Paint(world,zone);
            paint.Step();
            var art = paint.At(X,Y);
            var render = item.GetPart<RenderPart>();
            string previous = render.RenderString;
            render.RenderString = "?";
            paint.Dirty(X,Y); paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
            render.RenderString = previous;
            paint.Dirty(X,Y); paint.Step();
            Assert.AreSame(art,paint.At(X,Y));
        }

        [Test] public void PeatYardFootingFollowsTheActorOffTheFlagstones()
        {
            PeatHome();
            Add("StoneFloor");
            var player = Add("Player");
            using var paint = new Paint(world,zone);
            paint.Step();
            Assert.True(PeatArt(paint.DecorationAt(X,Y)));
            var floor = paint.GroundAt(X,Y);
            Assert.True(zone.RemoveEntity(player));
            paint.Dirty(X,Y); paint.Step();
            Assert.IsNull(paint.DecorationAt(X,Y));
            Assert.AreSame(floor,paint.GroundAt(X,Y));
        }

        [Test] public void PeatYardShadowToggleLeavesWallAndFloorAlone()
        {
            PeatHome();
            Add("StoneFloor"); Add("StoneWall",X-1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var layer = (Tilemap)Read(env,"_flatGroundShadowTilemap");
            var pos = new Vector3Int(X,Zone.Height-1-Y,0);
            Assert.True(PeatArt(layer.GetTile<Tile>(pos)));
            var front = paint.At(X-1,Y);
            var ground = paint.GroundAt(X,Y);
            Write(env,"_flatWallShadowEnabled",false);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.False(layer.HasTile(pos));
            Assert.AreSame(ground,paint.GroundAt(X,Y));
            Assert.AreSame(front,paint.At(X-1,Y));
        }

        [Test] public void PeatYardWallsTurnAndTerminateOnlyAgainstVisibleMasonry()
        {
            PeatHome();
            var wall = Add("StoneWall");
            Add("StoneWall",X-1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var end = paint.At(X,Y);
            Assert.True(PeatArt(end));
            var south = Add("StoneWall",X,Y+1);
            paint.Dirty(X,Y+1); paint.Step();
            var bend = paint.At(X,Y);
            Assert.AreNotSame(end,bend);
            zone.GetCell(X,Y+1).IsVisible = false;
            paint.Dirty(X,Y+1); paint.Step();
            Assert.AreSame(end,paint.At(X,Y));
            zone.GetCell(X,Y).IsVisible = false;
            paint.Dirty(X,Y); paint.Step();
            var memory = FogCell(paint);
            Assert.True(zone.RemoveEntity(south));
            paint.Renderer.MarkDirty(); paint.Step();
            CollectionAssert.AreEqual(memory,FogCell(paint));
            zone.GetCell(X,Y).IsVisible = zone.GetCell(X,Y+1).IsVisible = true;
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(end,paint.At(X,Y));
            Assert.AreSame(wall,View().Owner);
            Assert.True(View().BlocksMovement);
        }

        [TestCase("StoneFloor"), TestCase("Grass")]
        public void PeatYardCastShadeFollowsVisibleWallsWithoutReplacingGround(string ground)
        {
            PeatHome();
            Add(ground);
            var wall = Add("StoneWall",X,Y-1);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var layer = (Tilemap)Read(env,"_flatGroundShadowTilemap");
            var pos = new Vector3Int(X,Zone.Height-1-Y,0);
            var shade = layer.GetTile<Tile>(pos);
            Assert.True(PeatArt(shade));
            var floor = paint.GroundAt(X,Y);
            Assert.True(PeatArt(floor));
            zone.GetCell(X,Y-1).IsVisible = false;
            paint.Dirty(X,Y-1); paint.Step();
            Assert.False(layer.HasTile(pos));
            Assert.AreSame(floor,paint.GroundAt(X,Y));
            zone.GetCell(X,Y-1).IsVisible = true;
            paint.Dirty(X,Y-1); paint.Step();
            Assert.AreSame(shade,layer.GetTile(pos));
            Assert.True(zone.RemoveEntity(wall));
            paint.Dirty(X,Y-1); paint.Step();
            Assert.False(layer.HasTile(pos));
            Assert.False(View().BlocksMovement);
        }

        [Test] public void PeatYardPlantShapesVaryAcrossTheBankAndStayPutOnRepaint()
        {
            PeatHome();
            for (int x=0;x<24;x++)
            {
                for (int y=0;y<9;y++) Add("Grass",x,y);
                Add("Reeds",x,4);
            }
            using var paint = new Paint(world,zone);
            paint.Step();
            var grasses = new HashSet<Tile>();
            var rushes = new HashSet<Tile>();
            for (int x=0;x<24;x++)
            {
                for (int y=0;y<9;y++) grasses.Add(paint.GroundAt(x,y));
                rushes.Add(paint.At(x,4));
            }
            Assert.That(rushes.Count,Is.GreaterThan(6));
            Assert.That(grasses.Count,Is.GreaterThan(40));
            Assert.That(grasses,Has.All.Matches<Tile>(PeatArt));
            Assert.That(rushes,Has.All.Matches<Tile>(PeatArt));
            var reed = paint.At(5,4);
            var grass = paint.GroundAt(6,3);
            paint.Renderer.MarkDirty(); paint.Step();
            Assert.AreSame(reed,paint.At(5,4));
            Assert.AreSame(grass,paint.GroundAt(6,3));
        }
    }
}
