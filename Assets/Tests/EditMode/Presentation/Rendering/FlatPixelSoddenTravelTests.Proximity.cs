using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Crate")]
        [TestCase("CopperPipe")]
        [TestCase("PeatBog")]
        [TestCase("MirePool")]
        [TestCase("Greatdew")]
        [TestCase("PeatCutter")]
        [TestCase("Sack")]
        [TestCase("RawMeat")]
        [TestCase("VillageDoor")]
        [TestCase("Reeds")]
        [TestCase("BrinePool")]
        [TestCase("DeadTree")]
        public void NearbyCueTracksEveryDirectionAtTwoStepsAndClearsOnExit(string bp)
        {
            var player=Add("Player");
            using var cues=new NearbyInteractionCues(null,null,0);
            for(int dy=-2;dy<=2;dy++) for(int dx=-2;dx<=2;dx++)
            {
                if (Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))!=2) continue;
                var item=Add(bp,X+dx,Y+dy);
                cues.Refresh(player,zone,null);
                Assert.AreEqual(1,cues.Count,bp);
                Assert.True(zone.RemoveEntity(item));
                cues.Refresh(player,zone,null);
                Assert.AreEqual(0,cues.Count);
            }
            Add(bp,X+3,Y);
            cues.Refresh(player,zone,null);
            Assert.Zero(cues.Count);
            Assert.True(zone.MoveEntity(player,X+1,Y));
            cues.Refresh(player,zone,null);
            Assert.AreEqual(1,cues.Count);
            Assert.True(zone.MoveEntity(player,X,Y));
            cues.Refresh(player,zone,null);
            Assert.Zero(cues.Count);
        }

        [Test] public void NearbyCueMarksAllVisibleTargetsOnceIncludingUnderfootWithoutClaimingGrass()
        {
            var player=Add("Player");
            Add("Grass",X+1,Y);Add("StoneFloor",X+2,Y);Add("Floor",X-1,Y);Add("RoadStone",X-2,Y);
            using var cues=new NearbyInteractionCues(null,null,0);
            cues.Refresh(player,zone,null);
            Assert.Zero(cues.Count);
            Add("RawMeat");Add("FireMoss");
            var box=Add("Crate",X+1,Y+1);var door=Add("DeadTree",X-2,Y+1);
            var cell=zone.GetEntityCell(box);
            var tick=WorldClock.CurrentTick;
            cues.Refresh(player,zone,null);
            Assert.AreEqual(3,cues.Count);
            cues.Refresh(player,zone,cell);
            Assert.AreEqual(2,cues.Count,"The existing action brackets already mark the box.");
            cues.Refresh(player,zone,null);
            Assert.AreEqual(3,cues.Count);
            box.GetPart<RenderPart>().Visible=false;
            cues.Refresh(player,zone,null);Assert.AreEqual(2,cues.Count);
            box.GetPart<RenderPart>().Visible=true;
            cell.IsVisible=false;zone.GetEntityCell(door).Explored=false;
            cues.Refresh(player,zone,null);Assert.AreEqual(1,cues.Count);
            cell.IsVisible=true;
            box.SetTag(WorldInteractionSystem.WorldMetadataTag);
            cues.Refresh(player,zone,null);Assert.AreEqual(1,cues.Count);
            cues.Clear();Assert.Zero(cues.Count);
            cues.Refresh(player,null,null);Assert.Zero(cues.Count);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [Test] public void NearbyCueHandlesAFullPatchAndDropsExpiredSlotsWithoutColliders()
        {
            var root=new GameObject("Proximity fixture");
            try
            {
                var player=Add("Player");
                var things=new Entity[25];
                for(int i=0;i<25;i++) things[i]=Add("RawMeat",X-2+i%5,Y-2+i/5);
                using(var cues=new NearbyInteractionCues(root.transform,null,0))
                {
                    cues.Refresh(player,zone,null);
                    Assert.AreEqual(25,cues.Count);
                    var marks=root.GetComponentsInChildren<SpriteRenderer>();
                    Assert.AreEqual(25,marks.Length);
                    Assert.IsNull(root.GetComponentInChildren<Collider2D>());
                    Assert.IsNull(root.GetComponentInChildren<Collider>());
                    foreach(var item in things) Assert.True(zone.RemoveEntity(item));
                    cues.Refresh(player,zone,null);
                    Assert.Zero(cues.Count);
                    foreach(var mark in marks) Assert.False(mark.enabled);
                    var replacement=Add("RawMeat",X-1,Y);
                    cues.Refresh(player,zone,null);
                    Assert.AreEqual(1,cues.Count);
                    Assert.AreEqual(25,root.transform.childCount,"Reuse the existing pool");
                    replacement.GetPart<PhysicsPart>().InInventory=player;
                    cues.Refresh(player,zone,null);Assert.Zero(cues.Count);
                    replacement.GetPart<PhysicsPart>().InInventory=null;
                    cues.Refresh(player,zone,null);Assert.AreEqual(1,cues.Count);
                    Assert.True(zone.RemoveEntity(player));
                    cues.Refresh(player,zone,null);Assert.Zero(cues.Count);
                }
                Assert.Zero(root.transform.childCount);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
