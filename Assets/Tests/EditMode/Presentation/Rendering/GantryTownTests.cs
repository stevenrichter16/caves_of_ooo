using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class GantryTownTests
    {
        const string Town = "Overworld.7.8.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Gantry";

        [Test] public void ASignCanNeverFloatOverTheShouldersOfAPasserBy()
        {
            Assert.AreEqual(TownStyle.Gantry,PeatWorksRelief.TownAt(zone));
            using var paint=new Paint(world,zone);
            paint.Step();
            var top=paint.At(34,9);
            Assert.True(TownTile(top));
            var walker=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(walker,34,9));
            paint.Dirty(34,9);paint.Step();
            Assert.False(TownTile(paint.At(34,9)));
            Assert.False(TownTile(paint.At(35,9)));
            Assert.True(zone.RemoveEntity(walker));
            paint.Dirty(34,9);paint.Step();
            Assert.AreSame(top,paint.At(34,9));
            var foot=zone.GetCell(34,10);
            foot.IsVisible=false;
            paint.Dirty(34,10);paint.Step();
            Assert.False(TownTile(paint.At(34,9)));
            foot.IsVisible=true;
            paint.Dirty(34,10);paint.Step();
            Assert.AreSame(top,paint.At(34,9));
            Assert.True(zone.RemoveEntity(foot.GetTopVisibleObject()));
            paint.Dirty(34,10);paint.Step();
            Assert.False(TownTile(paint.At(34,9)));
        }

        [Test] public void GoodsAndWaterBelongToTheirActualSource()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var source=zone.GetCell(40,12).GetTopVisibleObject().GetPart<WellPart>();
            var endless=paint.At(40,12);
            Assert.True(TownTile(endless));
            source.Stock=0;
            paint.Dirty(40,12);paint.Step();
            Assert.AreNotSame(endless,paint.At(40,12));
            source.Stock=1;
            paint.Dirty(40,12);paint.Step();
            Assert.AreSame(endless,paint.At(40,12));
            foreach(var test in new[]{(12,4),(58,4),(59,4),(40,9),(66,15)})
                Assert.True(TownTile(paint.At(test.Item1,test.Item2)),test.ToString());
            Assert.AreNotSame(paint.At(59,4),paint.At(58,4));
            Assert.True(TownTile(paint.GroundAt(39,14)));
        }

        [Test] public void AChangedWallDropsItsJoinImmediately()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            var before=paint.At(64,2);
            Assert.True(TownTile(before));
            Assert.True(zone.RemoveEntity(zone.GetCell(65,2).GetTopVisibleObject()));
            paint.Dirty(65,2);paint.Step();
            var broken=paint.At(64,2);
            Assert.AreNotSame(before,broken);
            Assert.False(TownTile(paint.At(65,2)));
            paint.Renderer.MarkDirty("control");paint.Step();
            Assert.AreSame(broken,paint.At(64,2));
        }

        [Test] public void RegisteredClothAndItsTornRemnantHaveDifferentOutlines()
        {
            var pole=zone.GetCell(66,15).GetTopVisibleObject();
            Assert.True(pole.HasPart<RestoredPlaceRestPart>());
            Assert.AreEqual("GuestPole",pole.GetPart<PlaceSiteObjectPart>().SiteId);
            var mark=pole.GetPart<RenderPart>();
            using var paint=new Paint(world,zone);
            var previous=SettlementManager.Current;
            try
            {
                // PlaceSiteObjectPart owns the colour. Painting reads the
                // registered state and will overwrite a synthetic tint.
                manager.SettlementManager.Activate();
                var actual=manager.SettlementManager.GetSite(Town,"GuestPole");
                Assert.NotNull(actual);
                actual.Stage=RepairStage.StableRepair;
                paint.Step();
                var hung=paint.At(66,15);
                Assert.AreEqual("&Y",mark.ColorString);
                Assert.True(TownTile(hung));
                actual.Stage=RepairStage.Fouled;
                paint.Dirty(66,15);paint.Step();
                var torn=paint.At(66,15);
                Assert.AreEqual("&y",mark.ColorString);
                Assert.True(TownTile(torn));
                Assert.AreNotSame(hung,torn);
                actual.Stage=RepairStage.StableRepair;
                paint.Dirty(66,15);paint.Step();
                Assert.AreSame(hung,paint.At(66,15));
            }
            finally
            {
                if(previous==null)SettlementManager.ResetCurrent();
                else previous.Activate();
            }
        }

        [Test] public void InventoryOfTheBroadOpening()
        {
            using var paint=new Paint(world,zone);
            paint.Step();
            for(int x=56;x<=71;x++)
            {
                Assert.False(zone.GetCell(x,8).BlocksMovement());
                var ground=paint.GroundAt(x,8);
                Assert.True(TownTile(ground));
                Assert.AreEqual("Town · Gantry "+(PeatWorksPalette.GEntries+x-56),ground.sprite.name);
            }
            var old=paint.GroundAt(64,8);
            zone.GetCell(64,7).IsVisible=false;
            paint.Dirty(64,7);paint.Step();
            Assert.AreNotSame(old,paint.GroundAt(64,8));
            zone.GetCell(64,7).IsVisible=true;
            paint.Dirty(64,7);paint.Step();
            Assert.AreSame(old,paint.GroundAt(64,8));
        }

        [Test] public void RealVisitorsUseCivilianSpritesAndKeepTheirOwnRoles()
        {
            var visitors=zone.GetAllEntities().Where(e=>e.BlueprintName=="Villager" &&
                e.GetPart<ConversationPart>()?.ConversationID=="CandyCitizen").ToArray();
            Assert.AreEqual(4,visitors.Length);
            foreach(var visitor in visitors)
                Assert.AreNotEqual(0,PeatWorksFigures.LocalBody(zone,visitor));
            var person=visitors.First();
            person.GetPart<RenderPart>().VisualVariant="personal";
            Assert.AreEqual(0,PeatWorksFigures.LocalBody(zone,person));
        }

        [TestCase("GantryRegistrar")]
        [TestCase("TentRightHost")]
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
