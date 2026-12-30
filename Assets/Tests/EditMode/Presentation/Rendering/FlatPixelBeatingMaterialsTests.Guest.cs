using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Linq;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        Entity Piece(string name,int x,int y) => zone.GetCell(x,y).Occupants.First(o=>o.BlueprintName==name);

        void Pitch()
        {
            for(int y=0;y<6;y++)
            for(int x=0;x<8;x++)
                Add("Sand",X+x,Y+y);
            var stamp=StampCatalog.For(BiomeType.Beating).Single(StampCatalog.IsGuestCamp);
            LandmarkBuilder.ApplyRecorded(zone,content.Factory,new System.Random(8),stamp,X,Y);
        }

        [Test]
        public void GuestPoleShowsItsActualPieceWithoutChangingOtherPoles()
        {
            Pitch();
            var pole=Piece("GuestClothPole",X+5,Y+4);
            Assert.AreEqual(38,pole.GetIntProperty(StampCatalog.GuestPiece));
            Add("GuestClothPole",X-1,Y+4);
            using var p=new Paint(world,zone);p.Step();
            var cloth=p.At(X+5,Y+4);
            Assert.AreEqual("The Beating",cloth.sprite.texture.name);
            Assert.AreNotSame(cloth,p.At(X-1,Y+4));
            Assert.AreSame(p.At(X,Y).sprite.texture,cloth.sprite.texture);
            pole.GetPart<RenderPart>().VisualVariant="replacement";
            p.Dirty(X+5,Y+4);p.Step();
            Assert.AreNotSame(cloth,p.At(X+5,Y+4));
        }

        [Test]
        public void GuestWellShowsWaterOnlyOnAnOrdinaryUsableWell()
        {
            Pitch();
            var well=Piece("Well",X+2,Y+4);
            Assert.AreEqual(35,well.GetIntProperty(StampCatalog.GuestPiece));
            var water=well.GetPart<WellPart>();
            using var p=new Paint(world,zone);p.Step();
            var source=p.At(X+2,Y+4);
            Assert.AreEqual("The Beating",source.sprite.texture.name);
            foreach(int stock in new[]{0,2,-1})
            {
                water.Stock=stock;p.Dirty(X+2,Y+4);p.Step();
                Assert.AreEqual(stock==-1,p.At(X+2,Y+4)==source);
                Assert.AreEqual(stock,water.Stock);
            }
            water.MeteredHydration=true;p.Dirty(X+2,Y+4);p.Step();
            Assert.AreNotSame(source,p.At(X+2,Y+4));
        }

        [Test]
        public void GuestHostKeepsRealHeadAndConversation()
        {
            Pitch();
            var host=Piece("TentRightHost",X+4,Y+5);
            Assert.AreEqual(45,host.GetIntProperty(StampCatalog.GuestPiece));
            Assert.AreEqual("TentRightHost_1",host.GetPart<ConversationPart>().ConversationID);
            using var p=new Paint(world,zone);p.Step();
            var body=p.At(X+4,Y+5);
            Assert.NotNull(body);
            Assert.AreEqual("The Beating",body.sprite.texture.name);
            Assert.AreEqual(0,BeatingRelief.FaceOf(body.sprite));
            host.GetPart<RenderPart>().VisualVariant="other";
            p.Dirty(X+4,Y+5);p.Step();
            Assert.AreNotSame(body,p.At(X+4,Y+5));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void GuestFloorRequiresAnInteriorAndVisibleCloth(int surface)
        {
            var sand = Add("Sand");
            sand.SetIntProperty(BeatingPassageBuilder.Surface,surface);
            Add("Sand",X-1,Y);
            var wall=Add("TentWall",X-1,Y);
            wall.SetIntProperty(StampCatalog.GuestPiece,9);
            using var p=new Paint(world,zone);
            var room=zone.GetCell(X,Y);
            var support=zone.GetCell(X-1,Y);
            p.Step();
            var sunny=p.GroundAt(X,Y);
            room.IsInterior=true;p.Dirty(X,Y);p.Step();
            var textile=p.GroundAt(X,Y);
            Assert.NotNull(textile);
            Assert.AreNotSame(sunny,textile);
            Assert.AreEqual(FilterMode.Point,textile.sprite.texture.filterMode);
            Assert.LessOrEqual(textile.sprite.rect.yMax,textile.sprite.texture.height);
            Assert.AreEqual("The Beating",textile.sprite.texture.name);
            Assert.AreEqual(new Vector2(16,24),textile.sprite.rect.size);
            Assert.AreEqual(new Vector2(8,12),textile.sprite.pivot);
            var index=Y*Zone.Width+X;
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index-1]);
            var before=zone.LastSeenTerrain[index];
            support.IsVisible=false;p.Dirty(X-1,Y);p.Step();
            var shade=p.GroundAt(X,Y);
            Assert.AreNotSame(textile,shade);
            Assert.AreNotSame(sunny,shade);
            Assert.AreEqual(before,zone.LastSeenTerrain[index]);
            zone.RemoveEntity(wall);
            p.Dirty(X,Y);p.Step();
            Assert.AreSame(shade,p.GroundAt(X,Y));
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index-1]);
            support.IsVisible=true;p.Dirty(X-1,Y);p.Step();
            Assert.AreNotEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index-1]);
            room.IsInterior=false;p.Dirty(X,Y);p.Step();
            Assert.AreSame(sunny,p.GroundAt(X,Y));
            Assert.AreEqual(surface,sand.GetIntProperty(BeatingPassageBuilder.Surface));
        }

        [TestCase(1,false)]
        [TestCase(6,false)]
        [TestCase(1,true)]
        [TestCase(6,true)]
        public void GuestCuesAgreeWithSunAndOverheadAdmission(int column,bool headCover)
        {
            Pitch();
            var actor=Add("Player",X+column,Y+2);
            var outside=zone.GetEntityCell(actor);
            var inside=zone.GetCell(X+column,Y+1);
            Assert.False(outside.IsInterior);
            Assert.True(inside.IsInterior);
            Assert.False(ShadePart.Covers(zone,inside));
            Assert.False(ShadePart.CoversFromAbove(zone,outside));
            Assert.True(ShadePart.CoversFromAbove(zone,inside));
            if(headCover)
            {
                var cap=content.Factory.CreateEntity("LeatherCap");
                Assert.True(actor.GetPart<InventoryPart>().AddObject(cap));
                Assert.True(InventorySystem.Equip(actor,cap));
            }
            Assert.AreEqual(headCover,BeatingGlareSystem.HasHeadCover(actor));
            const int tick=3010;
            Assert.True(BeatingGlareSystem.IsGlareHours(zone,tick));
            int threshold=BeatingGlareSystem.ExposureTurnsPerStack;
            void Wait(int turns)
            {
                for(int n=0;n<turns;n++) BeatingGlareSystem.OnPlayerTurnEnd(actor,zone,tick+n);
            }
            BeatingGlareSystem.ResetForTests();
            try
            {
                Wait(threshold-1);
                Assert.True(zone.MoveEntity(actor,inside.X,inside.Y));Wait(threshold*2);
                Assert.False(actor.HasEffect<ParchedEffect>());
                Assert.True(zone.MoveEntity(actor,outside.X,outside.Y));Wait(threshold-1);
                Assert.False(actor.HasEffect<ParchedEffect>());
                Wait(1);
                Assert.AreEqual(!headCover,actor.HasEffect<ParchedEffect>());
            }
            finally { BeatingGlareSystem.ResetForTests(); }
        }

        [Test]
        public void CampMaskBelongsToTheDisclosedPoleAlone()
        {
            Pitch();
            int x=X+5,y=Y+4;
            var pole=Piece("GuestClothPole",x,y);
            var here=zone.GetCell(x,y);
            using var p=new Paint(world,zone);
            p.Step();
            var art=(Color32[])Read(Read(p.Renderer,"_envSpriteRenderer"),"windArt");
            int at=(Zone.Height-1-y)*Zone.Width+x;
            Assert.AreEqual(30,art[at].g);
            Assert.AreEqual(1,art.Count(a=>a.g==30));
            here.IsVisible=false;p.Dirty(x,y);p.Step();
            Assert.AreEqual(0,art[at].g);
            here.IsVisible=true;p.Dirty(x,y);p.Step();
            Assert.AreEqual(30,art[at].g);
            zone.RemoveEntity(pole);p.Dirty(x,y);p.Step();
            Assert.AreEqual(0,art[at].g);
            Assert.False(ShadePart.Covers(zone,here));
        }

        [Test]
        public void GuestWallReconnectsAndCachesOnlyTheLastDisclosedMaterial()
        {
            Add("Sand");Add("Sand",X+1,Y);
            var first=Add("TentWall");
            var other=Add("TentWall",X+1,Y);
            first.SetIntProperty(StampCatalog.GuestPiece,1);
            other.SetIntProperty(StampCatalog.GuestPiece,2);
            var cell=zone.GetCell(X+1,Y);
            int index=Y*Zone.Width+X;
            using(var p=new Paint(world,zone))
            {
                p.Step();
                var whole=p.At(X,Y);
                Assert.NotNull(whole);
                Assert.AreEqual("The Beating",whole.sprite.texture.name);
                Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index]);
                first.GetPart<DestructiblePart>().HP=4;
                p.Dirty(X,Y);p.Step();
                var split=p.At(X,Y);
                Assert.AreNotSame(whole,split);
                Assert.AreSame(whole.sprite.texture,split.sprite.texture);
                Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index]);
                cell.IsVisible=false;p.Dirty(X+1,Y);p.Step();
                var partial=p.At(X,Y);
                Assert.AreNotSame(split,partial);
                zone.RemoveEntity(other);p.Dirty(X+1,Y);p.Step();
                Assert.AreSame(partial,p.At(X,Y));
                Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index+1]);
                first.GetPart<RenderPart>().VisualID="other";
                p.Dirty(X,Y);p.Step();
                Assert.AreNotSame(partial,p.At(X,Y));
                Assert.AreNotEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index]);
            }
            var saved=PeatWorksMap.BindForSave(manager,null);
            zone.LastSeenTerrain=null;
            PeatWorksMap.Restore(manager,saved);
            Assert.NotNull(zone.LastSeenTerrain);
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index+1]);
            Assert.AreNotEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[index]);
        }
    }
}
