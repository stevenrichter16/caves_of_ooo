using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class FirstTentTownTests
    {
        const string Town = "Overworld.5.17.0";
        DensityLootTestScope content;
        OverworldZoneManager manager;
        Zone zone;
        FlatPixelGreyboxCatalog world;

        [SetUp] public void SetUp()
        {
            content = new DensityLootTestScope();
            manager = OverworldZoneManager.CreateDetached(content.Factory,65,true);
            zone = manager.GetZone(Town);
            manager.SetActiveZone(zone);
            foreach (var c in zone.Cells) c.IsVisible = c.Explored = true;
            world = new FlatPixelGreyboxCatalog();
        }

        [TearDown] public void Dispose() { world?.Dispose(); content?.Dispose(); }

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="First Tent · the oath";

        [Test]
        public void ClayDoesNotReplaceTheShoulderOfTheRoad()
        {
            using var p=new Paint(world,zone);
            p.Step();
            foreach(int j in new[]{10,14})
            for(int i=38;i<=42;i++)
            {
                var lane=p.GroundAt(i,j);
                Assert.AreEqual("The Beating",lane.sprite.texture.name);
                Assert.IsTrue(zone.GetCell(i,j).Objects.Any(o=>o.BlueprintName=="RoadStone"));
            }
            Assert.True(TownTile(p.GroundAt(40,11)));
        }

        [TestCase(65)]
        [TestCase(3)]
        [TestCase(234)]
        public void FourAwningFacesMatchTheActualShapeAndLeaveAllEntrancesOpen(int seed)
        {
            var host=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var place=host.GetZone(Town);
            host.SetActiveZone(place);
            foreach(var c in place.Cells)c.IsVisible=c.Explored=true;
            using var p=new Paint(world,place);
            p.Step();
            var court=FirstTentCompositionPlan.Create(Town,seed);
            var top=p.GroundAt(court.OathX,court.OathY);
            Assert.True(TownTile(top),court.FormationName);
            Assert.AreEqual(UnityEngine.FilterMode.Point,top.sprite.texture.filterMode);
            int count=0,openings=0;
            foreach(var room in court.Rooms)
            {
                for(int j=0;j<room.Height;j++)
                for(int i=0;i<room.Width;i++)
                {
                    int x=room.X+i,y=room.Y+j;
                    var c=place.GetCell(x,y);
                    if(i>0 && i<room.Width-1 && j>0 && j<room.Height-1)
                    {
                        Assert.True(c.IsInterior);
                        Assert.True(TownTile(p.GroundAt(x,y)),$"floor at {x},{y} in {room.Role}");
                        continue;
                    }
                    bool entry=y==room.DoorY && System.Math.Abs(x-room.DoorX)<=(room.Role=="GuestThreshold"?2:1);
                    Assert.AreEqual(!entry,c.Objects.Any(e=>e.BlueprintName=="TentWall"));
                    if(entry)
                    {
                        Assert.False(c.IsInterior);
                        Assert.False(c.BlocksMovement(),$"exit blocked at {x},{y}");
                        openings++;
                        continue;
                    }
                    var wall=p.At(x,y);
                    Assert.True(TownTile(wall),$"wall at {x},{y}");
                    Assert.AreEqual(SeenTerrain.OathWall,place.LastSeenTerrain[Zone.Width*y+x]);
                    Assert.AreEqual(Tile.ColliderType.None,wall.colliderType);
                    Assert.AreEqual(16,wall.sprite.rect.width);
                    Assert.AreEqual(24,wall.sprite.rect.height);
                    count++;
                }
            }
            Assert.AreEqual(14,openings);
            Assert.AreEqual(place.GetAllEntities().Count(e=>e.BlueprintName=="TentWall"),count);
            for(int j=-4;j<=4;j++)for(int i=-5;i<=5;i++)
                Assert.True(TownTile(p.GroundAt(court.OathX+i,court.OathY+j)),$"oath {i},{j}");
            p.Renderer.MarkDirty("redraw warm atlas");p.Step();
            Assert.AreSame(top,p.GroundAt(court.OathX,court.OathY));
        }

        [Test] public void AStepAcrossTheFlagOnlyCoversThePixelsBehindTheBody()
        {
            var host=zone.GetCell(30,14).Objects.Single(e=>e.BlueprintName=="TentRightHost");
            var corner=zone.GetCell(36,8);
            var flag=corner.Objects.Single(e=>e.BlueprintName=="GuestClothPole");
            using var p=new Paint(world,zone);
            var where=Paint.Position(36,8);
            p.Step();
            var pole=p.At(36,8);
            Assert.IsInstanceOf<SeasonalStandTile>(pole);
            Assert.True(zone.MoveEntity(host,36,8));
            p.Dirty(36,8);p.Step();
            Assert.AreSame(pole,p.Decoration.GetTile(where));
            Assert.AreNotSame(pole,p.At(36,8));
            corner.IsVisible=false;p.Dirty(36,8);p.Step();
            Assert.AreNotSame(pole,p.Decoration.GetTile(where));
            corner.IsVisible=true;
            p.Renderer.MarkDirty("standing over a pole");p.Step();
            Assert.AreSame(pole,p.Decoration.GetTile(where));
            Assert.True(zone.RemoveEntity(flag));
            p.Dirty(36,8);p.Step();
            Assert.AreNotSame(pole,p.Decoration.GetTile(where));
        }

        [Test] public void FiveLiveFlagsFourOfThemOnTheOpenCourt()
        {
            var pins=zone.GetAllEntities().Where(e=>e.BlueprintName=="GuestClothPole").ToArray();
            Assert.AreEqual(5,pins.Length);
            using var p=new Paint(world,zone);
            p.Step();
            var cloths=new System.Collections.Generic.HashSet<Tile>();
            foreach(var flag in pins)
            {
                var c=zone.GetEntityCell(flag);
                Assert.False(c.BlocksMovement());
                var t=p.At(c.X,c.Y);
                Assert.True(TownTile(t));
                Assert.True(cloths.Add(t));
                var loop=t as SeasonalStandTile;
                Assert.NotNull(loop);
                Assert.AreEqual(4,loop.breeze.Length);
                foreach(var frame in loop.breeze)
                {
                    Assert.AreEqual(t.sprite.pivot,frame.pivot);
                    Assert.AreEqual(t.sprite.texture,frame.texture);
                }
                c.IsVisible=false;p.Dirty(c.X,c.Y);p.Step();
                Assert.AreNotSame(t,p.At(c.X,c.Y));
                Assert.True(zone.RemoveEntity(flag));
                p.Renderer.MarkDirty("pole removed behind veil");p.Step();
                Assert.AreNotSame(t,p.At(c.X,c.Y));
                c.IsVisible=true;p.Dirty(c.X,c.Y);p.Step();
                Assert.AreNotSame(t,p.At(c.X,c.Y));
            }
        }

        [Test] public void TheWelcomeBelongsToALivingHostOnTheMat()
        {
            var inside=zone.GetCell(30,14).Objects.Single(q=>q.BlueprintName=="TentRightHost");
            var outside=zone.GetCell(19,14).Objects.Single(q=>q.BlueprintName=="TentRightHost");
            var greeting=PeatWorksFigures.LocalBody(zone,inside);
            var folded=PeatWorksFigures.LocalBody(zone,outside);
            Assert.Positive(greeting);
            Assert.Positive(folded);
            Assert.AreNotEqual(greeting,folded);
            Assert.True(zone.MoveEntity(inside,38,13));
            Assert.AreEqual(folded,PeatWorksFigures.LocalBody(zone,inside));
            Assert.True(zone.MoveEntity(inside,31,14));
            Assert.AreEqual(greeting,PeatWorksFigures.LocalBody(zone,inside));
            inside.GetPart<RenderPart>().VisualVariant="foreign";
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,inside));
        }

        [Test] public void TheTwoFiresLeaveTheNightIndependently()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var sky=p.Renderer.transform.Find("Passing sky");
            var mat=sky.Find("Open sunlight").GetComponent<UnityEngine.SpriteRenderer>().sharedMaterial;
            Assert.AreEqual(1,mat.GetFloat("_ShelterLighting"));
            bool Lit(int x,int y)
            {
                var a=mat.GetVector("_FireAndLamp");
                var b=mat.GetVector("_OtherFire");
                return a.x==x*16+8 && a.y==y*24+15 || b.x==x*16+8 && b.y==y*24+15;
            }
            Assert.True(Lit(37,5));Assert.True(Lit(48,18));
            var hearth=zone.GetCell(37,5);
            hearth.IsVisible=false;p.Dirty(37,5);p.Step();
            Assert.False(Lit(37,5));Assert.True(Lit(48,18));
            var old=zone.GetCell(48,18).Objects.Single(q=>q.BlueprintName=="Campfire");
            Assert.True(zone.RemoveEntity(old));p.Dirty(48,18);p.Step();
            Assert.False(Lit(37,5));Assert.False(Lit(48,18));
            hearth.IsVisible=true;
            p.Renderer.MarkDirty("fire in sight");p.Step();
            Assert.True(Lit(37,5));Assert.False(Lit(48,18));
        }

        [TestCase("TentRightHost")]
        [TestCase("SaltMaster")]
        public void SilhouettesLeaveWithTheRealBody(string blueprint)
        {
            var worker=zone.GetAllEntities().First(e=>e.BlueprintName==blueprint);
            int body=PeatWorksFigures.LocalBody(zone,worker);
            Assert.AreNotEqual(0,body);
            using var figures=new PeatWorksFigures();
            Assert.NotNull(figures.LocalAsset(body)?.Definition);
            Assert.NotNull(figures.LocalAsset(body).GetFrame(EntityVisualState.Walk,EntityVisualFacing.East,0));
            Assert.True(zone.RemoveEntity(worker));
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,worker));
        }
    }
}
