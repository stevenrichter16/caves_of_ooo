using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase(true)] [TestCase(false)]
        public void FerryBasketIsWickerInTheCopseAndAtTheCrossing(bool inWood)
        {
            if (inWood) EnterWoodland();
            Add("Grass"); Add("Grass",X+1,Y);
            var basket=Add("WovenBasket");
            Assert.True(basket.GetPart<PhysicsPart>().Takeable);
            var view=View();
            Assert.AreSame(basket,view.Owner);
            Assert.True(view.NativeForeground);
            Assert.False(view.BlocksMovement);
            using var paint=new Paint(world,zone);
            paint.Step();
            var frame=paint.At(X,Y);
            Assert.AreSame(view.ForegroundTile,frame);
            Assert.True(world.TryGetPresentationSubjectSprite(zone,basket,X,Y,out var sprite,out _));
            Assert.AreSame(frame.sprite,sprite);
            var bin=basket.GetPart<ContainerPart>();
            var parcel=content.Factory.CreateEntity("Sack");
            Assert.True(bin.AddItem(parcel));
            bin.Locked=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(frame,paint.At(X,Y));
            Assert.AreSame(parcel,bin.Contents[0]);
            Assert.True(zone.MoveEntity(basket,X+1,Y));
            paint.Dirty(X,Y);paint.Dirty(X+1,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X,Y));
            Assert.AreSame(frame,paint.At(X+1,Y));
            // The sprite catalog is a lookup. A live reader, like the map,
            // must reject a retained document after the subject leaves sight.
            var doc=ExamineDocumentBuilder.BuildWorld(basket,zone,zone.GetEntityCell(basket),null);
            using var portraits=new ExaminePortraitRenderer();
            Assert.AreSame(sprite.texture,portraits.GetPortrait(doc,paint.Renderer).Texture);
            zone.GetCell(X+1,Y).IsVisible=false;
            paint.Dirty(X+1,Y);paint.Step();
            Assert.AreNotSame(frame,paint.At(X+1,Y));
            Assert.IsNull(portraits.GetPortrait(doc,paint.Renderer).Texture);
        }

        [Test] public void FerryFireDoesNotLightColdCoals()
        {
            EnterWoodland();Add("Grass");
            var fire=Add("Campfire");
            using var paint=new Paint(world,zone);paint.Step();
            var flames=paint.At(X,Y);
            Assert.True(PeatArt(flames));
            fire.GetPart<CampfirePart>().FiniteCooking=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(flames,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(fire));
            var cold=Add("FieldCampfire");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(cold,View().Owner);
            Assert.AreNotSame(flames,paint.At(X,Y));
        }

        [Test] public void FerryBasketFramesArePrivateAndOtherContainersStayFixed()
        {
            var basket=Add("WovenBasket");
            var other=Add("Crate",X+1,Y);
            using var storage=new FlatPixelSharedStorageCatalog();
            Assert.True(storage.TryResolve(basket,out var frame));
            var sprite=frame.sprite;var sheet=sprite.texture;
            Assert.True(storage.TryResolve(other,out var crate));
            other.GetPart<PhysicsPart>().Takeable=true;
            Assert.False(storage.TryResolve(other,out _));
            var body=basket.GetPart<PhysicsPart>();
            body.Takeable=false;
            Assert.True(storage.TryResolve(basket,out var fixedFrame));
            Assert.AreSame(frame,fixedFrame);
            body.Takeable=true;
            body.InInventory=other;
            Assert.False(storage.TryResolve(basket,out _));
            body.InInventory=null;
            basket.GetPart<RenderPart>().VisualID="alternate";
            Assert.False(storage.TryResolve(basket,out _));
            storage.Dispose();
            Assert.IsTrue(frame==null && sprite==null && sheet==null);
        }

        [TestCase("BoatHookPost",true)]
        [TestCase("WaysiteNoteFerrySlate1",false)]
        [TestCase("WaysiteNoteFerrySlate2",false)]
        [TestCase("Bedroll",false)]
        [TestCase("Campfire",false)]
        [TestCase("StairsDown",false)]
        public void FerryEquipmentKeepsItsShapeInTheReaderAndYieldsToThePlayer(string name,bool solid)
        {
            EnterWoodland();Add("Grass");
            var prop=Add(name);
            if (name=="StairsDown") zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            using var paint=new Paint(world,zone);paint.Step();
            var shown=paint.At(X,Y);
            Assert.True(PeatArt(shown),name);
            Assert.AreSame(prop,View().Owner);
            Assert.AreEqual(solid,View().BlocksMovement);
            var env=(EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            Assert.True(env.TryGetFlatSubjectSprite(zone,prop,X,Y,out var sprite,out _));
            Assert.AreSame(shown.sprite,sprite);
            var actor=Add("Player");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(actor,View().Owner);
            Assert.AreNotSame(shown,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(actor));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(shown,paint.At(X,Y));
            prop.GetPart<RenderPart>().VisualID="alternate";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(shown,paint.At(X,Y));
        }

        [Test] public void FerryStairsDoNotDrainTheWaterOrObscureItsCharge()
        {
            EnterWoodland();Add("Grass");
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            using var paint=new Paint(world,zone);paint.Step();
            var water=paint.GroundAt(X,Y);
            var down=Add("StairsDown");
            zone.TileState.AddCharge(X,Y,2);
            var before=zone.TileState.ToSaveString();
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(water,paint.GroundAt(X,Y));
            Assert.True(PeatArt(paint.At(X,Y)));
            Assert.NotNull(paint.MarkAt(X,Y));
            Assert.AreEqual(before,zone.TileState.ToSaveString());
            zone.GetCell(X,Y).IsVisible=false;paint.Dirty(X,Y);paint.Step();
            Assert.False(PeatArt(paint.At(X,Y)));
        }

        [TestCase("BoatHookPost")] [TestCase("Campfire")]
        public void FerryWearFollowsDisclosedWoodAndLeavesWaterAlone(string name)
        {
            EnterWoodland();
            Add("Grass"); Add("Grass",X+1,Y); Add("Grass",X-1,Y);
            zone.TileState.WriteCoating(X-1,Y,"water",ZoneTileState.Permanent);
            using var paint=new Paint(world,zone);paint.Step();
            var untouched=paint.GroundAt(X+1,Y); var water=paint.GroundAt(X-1,Y);
            var anchor=Add(name);
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(untouched,paint.GroundAt(X+1,Y));
            Assert.AreSame(water,paint.GroundAt(X-1,Y));
            zone.GetCell(X,Y).IsVisible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(untouched,paint.GroundAt(X+1,Y));
            zone.GetCell(X,Y).IsVisible=true;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(untouched,paint.GroundAt(X+1,Y));
            Assert.True(zone.RemoveEntity(anchor));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(untouched,paint.GroundAt(X+1,Y));
        }

        [TestCase("Bandfrog")] [TestCase("Reedfrog")] [TestCase("MawToad")] [TestCase("GinFrog")]
        public void FerryFrogRemainsFollowTheBodyAndLeaveThePool(string species)
        {
            EnterWoodland();Add("Grass");
            zone.TileState.WriteCoating(X,Y,"water",ZoneTileState.Permanent);
            var remains=Add("CreatureCorpse");
            remains.Properties["SourceID"]="123";
            remains.Properties["SourceBlueprint"]=species;
            using var paint=new Paint(world,zone);paint.Step();
            var body=paint.At(X,Y);var water=paint.GroundAt(X,Y);
            Assert.True(PeatArt(body));
            Assert.AreSame(remains,View().Owner);
            remains.Properties["SourceBlueprint"]="Viper";
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            remains.Properties["SourceBlueprint"]=species;
            remains.Properties.Remove("SourceID");
            paint.Dirty(X,Y);paint.Step();
            Assert.AreNotSame(body,paint.At(X,Y));
            Assert.True(zone.RemoveEntity(remains));
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(water,paint.GroundAt(X,Y));
        }

        [Test] public void FerryLogOnlyBorrowsTheMarshStyleOnDisclosedMarshGround()
        {
            EnterWoodland();
            var log=Add("HollowLog");
            using var paint=new Paint(world,zone);paint.Step();
            var shared=View().ForegroundTile;
            Assert.AreSame(shared,paint.At(X,Y));
            var turf=Add("Grass");paint.Dirty(X,Y);paint.Step();
            Assert.True(PeatArt(paint.At(X,Y)));
            Assert.AreSame(log,View().Owner);
            turf.GetPart<RenderPart>().Visible=false;
            paint.Dirty(X,Y);paint.Step();
            Assert.AreSame(shared,paint.At(X,Y));
        }
    }
}
