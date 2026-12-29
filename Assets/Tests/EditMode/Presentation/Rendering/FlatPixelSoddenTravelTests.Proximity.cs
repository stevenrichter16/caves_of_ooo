using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("CopperPipe")]
        [TestCase("PeatBog")]
        [TestCase("MirePool")]
        [TestCase("AcidPool")]
        [TestCase("Greatdew")]
        [TestCase("RawMeat")]
        [TestCase("VillageDoor")]
        [TestCase("Reeds")]
        [TestCase("BrinePool")]
        [TestCase("DeadTree")]
        [TestCase("Campfire")]
        [TestCase("FireMoss")]
        [TestCase("Duckboard")]
        public void NearbyCueLeavesSceneryHazardsAndOrdinaryItemsUnmarked(string bp)
        {
            var player=Add("Player");
            var item=Add(bp,X+1,Y);
            using var cues=new NearbyInteractionCues(null,null,0);
            cues.Refresh(player,zone);
            Assert.Zero(cues.Count,bp);
            Assert.AreSame(item,WorldInteractionSystem.ResolveTarget(zone.GetEntityCell(item),player));
        }

        [TestCase("Crate")]
        [TestCase("Sack")]
        [TestCase("HollowLog")]
        [TestCase("LiquidFlask")]
        [TestCase("PeatCutter")]
        [TestCase("PetDog")]
        [TestCase("MawToad")]
        [TestCase("Viper")]
        [TestCase("ChoirTendril")]
        [TestCase("ShortSword")]
        [TestCase("Buckler")]
        [TestCase("LeatherArmor")]
        [TestCase("Torch")]
        [TestCase("RainwardBeadTrinket")]
        public void NearbyCueTracksEveryDirectionAtTwoStepsAndClearsOnExit(string bp)
        {
            var player=Add("Player");
            using var cues=new NearbyInteractionCues(null,null,0);
            for(int dy=-2;dy<=2;dy++) for(int dx=-2;dx<=2;dx++)
            {
                if (Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))!=2) continue;
                var item=Add(bp,X+dx,Y+dy);
                cues.Refresh(player,zone);
                Assert.AreEqual(1,cues.Count,bp);
                Assert.True(zone.RemoveEntity(item));
                cues.Refresh(player,zone);
                Assert.AreEqual(0,cues.Count);
            }
            Add(bp,X+3,Y);
            cues.Refresh(player,zone);
            Assert.Zero(cues.Count);
            Assert.True(zone.MoveEntity(player,X+1,Y));
            cues.Refresh(player,zone);
            Assert.AreEqual(1,cues.Count);
            Assert.True(zone.MoveEntity(player,X,Y));
            cues.Refresh(player,zone);
            Assert.Zero(cues.Count);
        }

        [Test] public void NearbyCueMarksAllVisibleTargetsOnceIncludingUnderfootWithoutClaimingGrass()
        {
            var player=Add("Player");
            Add("Grass",X+1,Y);Add("StoneFloor",X+2,Y);Add("Floor",X-1,Y);Add("RoadStone",X-2,Y);
            using var cues=new NearbyInteractionCues(null,null,0);
            cues.Refresh(player,zone);
            Assert.Zero(cues.Count);
            Add("ShortSword");Add("Buckler");
            var box=Add("Crate",X+1,Y+1);var frog=Add("Bandfrog",X-2,Y+1);
            var cell=zone.GetEntityCell(box);
            var tick=WorldClock.CurrentTick;
            cues.Refresh(player,zone);
            Assert.AreEqual(3,cues.Count);
            box.GetPart<RenderPart>().Visible=false;
            cues.Refresh(player,zone);Assert.AreEqual(2,cues.Count);
            box.GetPart<RenderPart>().Visible=true;
            cell.IsVisible=false;zone.GetEntityCell(frog).Explored=false;
            cues.Refresh(player,zone);Assert.AreEqual(1,cues.Count);
            cell.IsVisible=true;
            box.SetTag(WorldInteractionSystem.WorldMetadataTag);
            cues.Refresh(player,zone);Assert.AreEqual(1,cues.Count);
            cues.Clear();Assert.Zero(cues.Count);
            cues.Refresh(player,null);Assert.Zero(cues.Count);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [TestCase("GroveLanternMoth","6.5",8)]
        [TestCase("GroveLanternMoth","6.5",6)]
        [TestCase("CaveBat","2.3",4)]
        [TestCase("BrittleHound","16.13",9)]
        [TestCase("GiantSpider","6.5",1)]
        [TestCase("GiantSpider","6.5",5)]
        public void NearbyCueUsesTheNewWildlifePoseWhenItRefreshesFirst(string id,string region,int gesture)
        {
            var root=new GameObject("Outline transition");
            try
            {
                zone=Attach("Overworld."+region+".0");
                Add("Grass"); Add("Grass",X+1,Y);
                var player=Add("Player",X+1,Y);
                var animal=Add(id);
                using var paint=new Paint(world,zone); paint.Step();
                var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
                using var cues=new NearbyInteractionCues(root.transform,null,0,env);
                int tick=WorldClock.CurrentTick, now=AfflictionPose.ClockStep;
                animal.SetIntProperty("WildlifeStudy",gesture);
                var advance=typeof(EnvironmentSpriteRenderer).GetMethod("AdvanceStaticAfflictions",I);
                // Leave pose 17 on the actual map, with pose 18 due this frame.
                Write(env,"_lastAfflictionStep",int.MinValue);
                foreach(int age in new[]{18,9,1}) advance.Invoke(env,new object[]{now-age});
                int start=(gesture-1)*FieldBehaviorArt.Frames;
                StringAssert.EndsWith(" "+(start+17),paint.At(X,Y).name);
                cues.Refresh(player,zone);
                var rim=root.GetComponentInChildren<SpriteRenderer>();
                StringAssert.EndsWith(" "+(start+18),paint.At(X,Y).name);
                Assert.AreSame(paint.At(X,Y).sprite,rim.sprite);

                var props=new MaterialPropertyBlock();
                rim.GetPropertyBlock(props);
                bool wheel=id=="GiantSpider" && gesture==1;
                Assert.AreEqual(wheel ? .99f : .74f,props.GetFloat("_ContourAlpha"));
                Assert.True(rim.sharedMaterial.HasProperty("_ContourAlpha"));
                if(wheel)
                {
                    // The same renderer will serve all following gestures.
                    // Test one slice from each of the two rows and its successor.
                    animal.SetIntProperty("WildlifeStudy",5);
                    advance.Invoke(env,new object[]{now+1});
                    cues.Refresh(player,zone);
                    rim.GetPropertyBlock(props);
                    Assert.AreEqual(.74f,props.GetFloat("_ContourAlpha"));
                    animal.SetIntProperty("WildlifeStudy",1);
                    advance.Invoke(env,new object[]{now+2});
                    cues.Refresh(player,zone);
                    rim.GetPropertyBlock(props);
                    Assert.AreEqual(.99f,props.GetFloat("_ContourAlpha"));
                }

                // The renderer's own callback must leave the submitted pose intact.
                typeof(EnvironmentSpriteRenderer).GetMethod("LateUpdate",I).Invoke(env,null);
                Assert.AreSame(paint.At(X,Y).sprite,rim.sprite);
                for(int i=0;i<10;i++) env.PrepareNearbyBodies(zone);
                long before=System.GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<100;i++) env.PrepareNearbyBodies(zone);
                long bytes=System.GC.GetAllocatedBytesForCurrentThread()-before;
                Assert.Zero(bytes);
                Assert.AreEqual(tick,WorldClock.CurrentTick);
                zone.GetCell(X,Y).IsVisible=false;
                cues.Refresh(player,zone);
                Assert.False(rim.enabled);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void NearbyCueBorrowsActualBodyAndReleasesItAfterPickup()
        {
            var root=new GameObject("Outline fixture");
            try
            {
                var player=Add("Player");Add("Grass",X+1,Y);
                var crate=Add("Crate",X+1,Y);
                using var paint=new Paint(world,zone);paint.Step();
                var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
                using var cues=new NearbyInteractionCues(root.transform,null,0,env);
                cues.Refresh(player,zone);
                var cue=root.GetComponentInChildren<SpriteRenderer>();
                Assert.AreSame(paint.At(X+1,Y).sprite,cue.sprite);
                Assert.AreEqual("Hidden/CavesOfOoo/NearbyOutline",cue.sharedMaterial.shader.name);
                Assert.True(zone.RemoveEntity(crate));
                var blade=Add("ShortSword");
                paint.Dirty(X+1,Y);paint.Dirty(X,Y);paint.Step();
                cues.Refresh(player,zone);
                Assert.AreEqual(1,cues.Count);
                Assert.AreEqual("Nearby interaction",cue.sprite.name,"No false outline on the player");
                Assert.True(zone.RemoveEntity(blade));
                cues.Refresh(player,zone);Assert.False(cue.enabled);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void NearbyCueHandlesAFullPatchAndDropsExpiredSlotsWithoutColliders()
        {
            var root=new GameObject("Proximity fixture");
            try
            {
                var player=Add("Player");
                var things=new Entity[25];
                for(int i=0;i<25;i++) things[i]=Add("Dagger",X-2+i%5,Y-2+i/5);
                using(var cues=new NearbyInteractionCues(root.transform,null,0))
                {
                    cues.Refresh(player,zone);
                    Assert.AreEqual(25,cues.Count);
                    var marks=root.GetComponentsInChildren<SpriteRenderer>();
                    Assert.AreEqual(25,marks.Length);
                    Assert.IsNull(root.GetComponentInChildren<Collider2D>());
                    Assert.IsNull(root.GetComponentInChildren<Collider>());
                    foreach(var item in things) Assert.True(zone.RemoveEntity(item));
                    cues.Refresh(player,zone);
                    Assert.Zero(cues.Count);
                    foreach(var mark in marks) Assert.False(mark.enabled);
                    var replacement=Add("Dagger",X-1,Y);
                    cues.Refresh(player,zone);
                    Assert.AreEqual(1,cues.Count);
                    Assert.AreEqual(25,root.transform.childCount,"Reuse the existing pool");
                    replacement.GetPart<PhysicsPart>().InInventory=player;
                    cues.Refresh(player,zone);Assert.Zero(cues.Count);
                    replacement.GetPart<PhysicsPart>().InInventory=null;
                    cues.Refresh(player,zone);Assert.AreEqual(1,cues.Count);
                    Assert.True(zone.RemoveEntity(player));
                    cues.Refresh(player,zone);Assert.Zero(cues.Count);
                }
                Assert.Zero(root.transform.childCount);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
