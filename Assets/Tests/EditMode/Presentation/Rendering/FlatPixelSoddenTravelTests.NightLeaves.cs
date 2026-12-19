using System.Collections.Generic;
using CavesOfOoo.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [Test] public void WetPeatCrownKeepsItsUpperBandAndLosesItWithTheRoot()
        {
            zone=Attach(WorldMap.ToZoneID(19,1));
            const int tx=33,ty=11;
            for (int x=tx-1;x<=tx+1;x++)
            {
                for (int y=ty-2;y<=ty;y++) Add("Grass",x,y);
                zone.TileState.WriteCoating(x,ty-2,"water",ZoneTileState.Permanent);
            }
            var trunk=Add("DeadTree",tx,ty);
            using var p=new Paint(world,zone);
            p.Step();
            var crown=p.BranchAt(tx,ty-2);
            Assert.True(PeatArt(crown));
            Assert.IsNull(p.BranchAt(tx,ty));
            var player=Add("Player",tx,ty-1);
            p.Dirty(tx,ty-1);p.Step();
            Assert.AreSame(crown,p.BranchAt(tx,ty-2));
            Assert.AreSame(player,View(tx,ty-1).Owner);
            Assert.True(zone.RemoveEntity(trunk));
            p.Dirty(tx,ty);p.Step();
            for (int x=tx-1;x<=tx+1;x++)
            for (int y=ty-2;y<=ty;y++)
                Assert.IsNull(p.BranchAt(x,y));
        }

        [TestCase(1,1,"Grass","Tree")]
        [TestCase(9,9,"Grass","Tree")]
        [TestCase(19,1,"Grass","DeadTree")]
        [TestCase(2,3,"Grass","Tree")]
        [TestCase(14,17,"Sand","DryBrush")]
        [TestCase(1,11,"Grass","OverwritNewGrowth")]
        public void NightLeavesStayInDisclosedFoliage(int wx,int wy,string floor,string plant)
        {
            zone=Attach(WorldMap.ToZoneID(wx,wy));
            var stand=new List<Entity>();
            for (int y=3;y<24;y+=4)
            for (int x=2;x<79;x+=3)
            {
                Add(floor,x,y);Add(floor,x,y-1);Add(floor,x,y-2);
                stand.Add(Add(plant,x,y));
            }
            using var p=new Paint(world,zone);
            var prior=TurnManager.Active;
            try
            {
                var clock=new TurnManager();
                var ticks=typeof(TurnManager).GetProperty(nameof(TurnManager.TickCount));
                Tilemap Layer()=>p.Renderer.transform.parent.Find("Night foliage")?.GetComponent<Tilemap>();
                int Count()=>Layer()?.GetUsedTilesCount() ?? 0;
                ticks.SetValue(clock,WorldClock.BandLengthTicks);p.Step();
                Assert.Zero(Count());
                ticks.SetValue(clock,3*WorldClock.BandLengthTicks+80);p.Step();
                Assert.Greater(Count(),0,plant+" at night");
                var marks=Layer();
                var locations=new List<Vector3Int>();
                foreach(var pos in marks.cellBounds.allPositionsWithin)
                    if (marks.HasTile(pos)) locations.Add(pos);
                Assert.That(locations.Count,Is.InRange(1,stand.Count/2));
                var first=locations[0];
                int cx=first.x,cy=Zone.Height-1-first.y;
                var sprite=marks.GetTile(first);
                var data=new TileAnimationData();
                Assert.True(sprite.GetTileAnimationData(first,null,ref data));
                Assert.AreEqual(308,data.animatedSprites.Length);
                Assert.GreaterOrEqual(data.animationSpeed,40f);
                Assert.AreSame(data.animatedSprites[^4],data.animatedSprites[^1]);
                Assert.AreNotSame(data.animatedSprites[0],data.animatedSprites[^4]);
                Assert.AreNotSame(data.animatedSprites[^4],data.animatedSprites[^3]);
                Assert.AreNotSame(data.animatedSprites[0],data.animatedSprites[^3]);
                zone.GetCell(cx,cy).IsVisible=false;
                p.Dirty(cx,cy);p.Step();
                Assert.False(marks.HasTile(first));
                zone.GetCell(cx,cy).IsVisible=true;
                p.Dirty(cx,cy);p.Step();
                Assert.AreSame(sprite,marks.GetTile(first));
                ticks.SetValue(clock,WorldClock.DayLengthTicks);p.Step();
                Assert.Zero(Count(),"dawn");
                ticks.SetValue(clock,WorldClock.BandLengthTicks*7+80);p.Step();
                Assert.AreSame(sprite,marks.GetTile(first));
                foreach(var e in stand) Assert.True(zone.RemoveEntity(e));
                p.Renderer.MarkDirty();p.Step();
                Assert.Zero(Count(),"cleared stand");
            }
            finally {typeof(TurnManager).GetProperty(nameof(TurnManager.Active)).SetValue(null,prior);}
        }
    }
}
