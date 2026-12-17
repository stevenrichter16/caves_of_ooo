using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Merchant")]
        [TestCase("Villager")]
        [TestCase("Scribe")]
        [TestCase("Elder")]
        [TestCase("VillageChild")]
        public void HouseholdSameJobDifferentCoatsStayWithTheirOwners(string bp)
        {
            zone=Attach(Quay);
            var actors=new List<Entity>();
            for (int i=0;i<16;i++)
            {
                Add("Floor",X+i,Y);
                actors.Add(Add(bp,X+i,Y));
            }
            using var paint=new Paint(world,zone);
            paint.Step();
            var coats=new HashSet<Tile>();
            var originals=new List<Tile>();
            for(int i=0;i<actors.Count;i++)
            {
                var tile=paint.At(X+i,Y);
                originals.Add(tile); coats.Add(tile);
                actors[i].GetPart<RenderPart>().DisplayName="same name";
                Assert.True(zone.MoveEntity(actors[i],X+i,Y+1));
                paint.Dirty(X+i,Y); paint.Dirty(X+i,Y+1);
            }
            paint.Step();
            Assert.AreEqual(bp=="Villager"?3:2,coats.Count);
            for(int i=0;i<actors.Count;i++)
            {
                Assert.AreSame(originals[i],paint.At(X+i,Y+1));
                Assert.AreNotSame(originals[i],paint.At(X+i,Y));
            }
        }

        [TestCase("Bed")]
        [TestCase("Chair")]
        public void HouseholdShelterFurnitureAndExamineTrackTheStoneInterior(string bp)
        {
            zone=Attach(SoddenDistrictPlan.StopZoneID);
            var floor=Add("StoneFloor");var seat=Add(bp);
            using var paint=new Paint(world,zone);
            paint.Step();
            var inside=paint.At(X,Y);
            Assert.True(PeatArt(inside));
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,seat,X,Y,out var sprite,out _));
            Assert.AreSame(inside.sprite,sprite);
            Assert.True(zone.RemoveEntity(floor));
            paint.Dirty(X,Y);paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
            Assert.True(env.TryGetFlatSubjectSprite(zone,seat,X,Y,out sprite,out _));
            Assert.AreSame(paint.At(X,Y).sprite,sprite);
        }

        [Test] public void HouseholdQuestAppearanceRequiresItsOwnVisibleRole()
        {
            zone=Attach(Quay);
            Add("Floor"); var actor=Add("Villager");
            var r=actor.GetPart<RenderPart>(); r.RenderString="p"; r.ColorString="&R";
            r.DisplayName="panicked villager";
            using var paint=new Paint(world,zone); paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
            actor.GetPart<ConversationPart>().ConversationID="Strongman_Quest";
            actor.AddPart(new QuestBeaconPart {Quest="StrongestInOoo"});
            paint.Dirty(X,Y);paint.Step();
            var pose=paint.At(X,Y); Assert.True(PeatArt(pose));
            r.DisplayName="Renamed";paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(pose,paint.At(X,Y));
            r.VisualID="bespoke";paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(pose,paint.At(X,Y));
        }

        [Test] public void HouseholdLightAndStorageUseVisibleFactsOnly()
        {
            zone=Attach(Quay);
            Add("Floor");Add("Floor",X+1,Y);
            var lamp=Add("WatchLantern"); var box=Add("Crate",X+1,Y);
            using var paint=new Paint(world,zone);paint.Step();
            var lit=paint.At(X,Y); var closed=paint.At(X+1,Y);
            var cargo=box.GetPart<ContainerPart>();
            cargo.Contents.Add(content.Factory.CreateEntity("Dagger"));
            cargo.Locked=true;
            lamp.GetPart<LightSourcePart>().Enabled=false;
            paint.Dirty(X,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreNotSame(lit,paint.At(X,Y));
            Assert.AreSame(closed,paint.At(X+1,Y));
            Assert.IsTrue(cargo.Locked);
            Assert.AreEqual(1,cargo.Contents.Count);
            lamp.GetPart<LightSourcePart>().Enabled=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(lit,paint.At(X,Y));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void HouseholdDoorTrimFollowsTheExistingWallAndDisappearsWithIt(int side)
        {
            zone=Attach(Quay);
            var plan=SumpholdCompositionPlan.Create(Quay,WorldLocationContext.For(zone).WorldSeed);
            Entity End(int x,int y)
            {
                Add("Floor",x,y);Add("Floor",x+side,y);
                Add("SandstoneWall",x+side,y);
                return Add("SandstoneWall",x,y);
            }
            for(int i=0;i<4;i++) End(3*i+2,20);
            var ends=new List<Entity>();
            foreach(var room in plan.Rooms) ends.Add(End(room.DoorX+side*2,room.DoorY));
            using var paint=new Paint(world,zone);paint.Step();
            var plain=new HashSet<Tile>();
            for(int i=0;i<4;i++) plain.Add(paint.At(3*i+2,20));
            var trim=new HashSet<Tile>();
            for(int i=0;i<plan.Rooms.Count;i++)
            {
                var room=plan.Rooms[i];
                int x=room.DoorX+side*2,y=room.DoorY;
                var shown=paint.At(x,y);
                Assert.True(PeatArt(shown));
                Assert.False(plain.Contains(shown),room.Role);
                Assert.True(trim.Add(shown),room.Role);
                // At the threshold you can still see the end brick while
                // the next brick around the corner drops out of view.
                zone.GetCell(x+side,y).IsVisible=false;
                paint.Dirty(x+side,y);paint.Dirty(x,y);paint.Step();
                Assert.AreSame(shown,paint.At(x,y),room.Role);
                zone.GetCell(x,y).IsVisible=false;
                paint.Dirty(x,y);paint.Step();
                var before=FogCell(paint,x,y);
                Assert.True(zone.RemoveEntity(ends[i]));
                paint.Dirty(x,y);paint.Step();
                CollectionAssert.AreEqual(before,FogCell(paint,x,y));
                zone.GetCell(x,y).IsVisible=true;
                paint.Dirty(x,y);paint.Step();
                Assert.AreNotSame(shown,paint.At(x,y));
            }
        }

        [Test] public void HouseholdHitsFollowTheRecipientEvenWhenAQueueSlotIsReused()
        {
            zone=Attach(Quay);var you=Add("Player",1,12);var snake=Add("SariSnake",0,11);
            var grid=new GameObject("Edge",typeof(Grid));
            var go=new GameObject("FX",typeof(Tilemap),typeof(TilemapRenderer));
            go.transform.SetParent(grid.transform);
            var map=go.GetComponent<Tilemap>();
            var fx=new AsciiFxRenderer(map){CompactReadouts=true};
            try
            {
                AsciiFxBus.Clear();fx.SetZone(zone);
                Color[] Mark(Entity owner)
                {
                    AsciiFxBus.EmitFloatingNumber(zone,owner,4,"&R");
                    fx.Update(0);
                    Assert.AreEqual(1,map.GetUsedTilesCount());
                    var cell=zone.GetEntityCell(owner);
                    var tile=map.GetTile<Tile>(new Vector3Int(cell.X,Zone.Height-cell.Y,0));
                    Assert.AreEqual("4",tile.name);
                    var r=tile.sprite.rect;
                    var strip=tile.sprite.texture.GetPixels((int)r.x,(int)r.y,(int)r.width,(int)r.height);
                    fx.Update(10);
                    Assert.Zero(map.GetUsedTilesCount());
                    return strip;
                }
                var original=Mark(snake);
                CollectionAssert.AreNotEqual(original,Mark(you));
                CollectionAssert.AreEqual(original,Mark(snake));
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
