using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class SlipTownTests
    {
        const string Town = "Overworld.16.11.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · Slip";

        [Test] public void TwoPostsCannotBorrowLightFromANameOrAChangedOwner()
        {
            Assert.AreEqual(TownStyle.Slip,PeatWorksRelief.TownAt(zone));
            using var p=new Paint(world,zone);
            var a=zone.GetCell(44,10);
            var b=zone.GetCell(49,10);
            var lamp=a.Objects.Single(e=>e.BlueprintName==SlipEastLighting.Blueprint);
            var light=lamp.GetPart<LightSourcePart>();
            bool Active() => PeatWorksRelief.EastLamp(zone,a,lamp,out bool lit) && lit;
            void Refresh(){p.Dirty(44,10);p.Dirty(49,10);p.Step();}
            var graph=manager.SettlementManager;
            p.Step();
            var cold=p.At(44,10);
            Assert.True(TownTile(cold),cold?.name);
            Assert.AreSame(cold,p.At(49,10));
            Assert.True(PeatWorksRelief.EastLamp(zone,a,lamp,out bool initial));
            Assert.False(initial);
            graph.SetCondition(Town,"Slip.NamesSaid",true);Refresh();
            Assert.AreSame(cold,p.At(44,10));Assert.False(Active());
            graph.SetCondition(Town,"Slip.NamesSaid",false);
            graph.SetCondition(Town,SlipEastLighting.Condition,true);Refresh();
            var lit=p.At(44,10);
            Assert.True(TownTile(lit));Assert.AreNotSame(cold,lit);Assert.True(Active());
            Assert.AreSame(lit,p.At(49,10));
            a.IsVisible=false;Refresh();
            Assert.False(Active());Assert.AreNotSame(lit,p.At(44,10));
            Assert.AreSame(lit,p.At(49,10));
            a.IsVisible=true;
            light.Enabled=false;Refresh();Assert.False(Active());
            Assert.AreSame(cold,p.At(44,10));
            light.Enabled=true;
            var binding=lamp.GetPart<PlaceConditionLightPart>();
            binding.SiteX++;Refresh();
            Assert.False(Active());Assert.AreNotSame(lit,p.At(44,10));Assert.AreSame(lit,p.At(49,10));
            binding.SiteX--;Refresh();
            Assert.True(Active());Assert.AreSame(lit,p.At(44,10));
            Assert.True(zone.RemoveEntity(lamp));Refresh();
            Assert.False(Active());Assert.AreNotSame(lit,p.At(44,10));
            Assert.AreSame(lit,p.At(b.X,b.Y));
        }

        [Test] public void StandingOnThePostKeepsTheWickButDoesNotLightAnEmptyBowl()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var cold=p.At(44,10);
            var person=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(person,44,10));
            Tile AtFeet()=>p.Decoration.GetTile<Tile>(Paint.Position(44,10));
            void Draw(){p.Dirty(44,10);p.Dirty(49,10);p.Step();}
            Draw();
            Assert.True(TownTile(cold));Assert.AreSame(cold,AtFeet());
            manager.SettlementManager.SetCondition(Town,SlipEastLighting.Condition,true);
            Draw();
            var lit=p.At(49,10);
            Assert.AreNotSame(cold,lit);Assert.AreSame(lit,AtFeet());
            p.Renderer.MarkDirty("forced");p.Step();
            Assert.AreSame(lit,AtFeet());
            var post=zone.GetCell(44,10).Objects.Single(e=>e.BlueprintName==SlipEastLighting.Blueprint);
            post.GetPart<RenderPart>().Visible=false;Draw();
            Assert.AreNotSame(lit,AtFeet());
        }

        [Test] public void ChalkNeedsARealDocumentAndNewMarksNeverReturnFromMemory()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var old=p.GroundAt(39,11);
            Assert.True(TownTile(old));
            Assert.False(zone.GetAllEntities().Any(e=>e.BlueprintName=="SlipNameWall"));
            var wall=content.Factory.CreateEntity("SlipNameWall");
            Assert.True(zone.AddEntity(wall,39,11));
            void Draw(){p.Dirty(39,11);p.Step();}
            Draw();
            var sign=p.At(39,11);
            Assert.True(TownTile(sign),sign?.name);
            var page=wall.GetPart<ReadableDocumentPart>();
            page.DocumentId="something-else";Draw();
            Assert.AreNotSame(sign,p.At(39,11));
            page.DocumentId="slip-eastwall";Draw();
            Assert.AreSame(sign,p.At(39,11));
            zone.GetCell(39,11).IsVisible=false;Draw();
            Assert.AreNotSame(sign,p.At(39,11));
            Assert.True(zone.RemoveEntity(wall));Draw();
            zone.GetCell(39,11).IsVisible=true;Draw();
            Assert.AreSame(old,p.GroundAt(39,11));Assert.AreNotSame(sign,p.At(39,11));
        }

        [TestCase(18,11,0)]
        [TestCase(27,14,0)]
        [TestCase(70,10,1)]
        public void TheHingeRespectsTheActualAxisAndTheAperture(int x,int y,int turn)
        {
            using var p=new Paint(world,zone);p.Step();
            var cell=zone.GetCell(x,y);
            var owner=cell.Objects.Single(e=>e.BlueprintName=="VillageDoor");
            var part=owner.GetPart<DoorPart>();
            Assert.AreEqual(turn,part.QuarterTurns);Assert.False(part.IsClosed);
            var open=p.At(x,y);Assert.True(TownTile(open),open?.name);
            void Draw(){p.Dirty(x,y);p.Step();}
            part.IsOpen=false;part.Initialize();Draw();
            var shut=p.At(x,y);
            Assert.True(TownTile(shut));Assert.AreNotSame(open,shut);
            part.IsOpen=true;part.Initialize();Draw();
            Assert.AreSame(open,p.At(x,y));
            Assert.True(zone.RemoveEntity(owner));Draw();
            Assert.AreNotSame(open,p.At(x,y));
        }

        [Test] public void MaterialAndWorkRemainDistinctAtTheWellAndScorchedBank()
        {
            using var p=new Paint(world,zone);p.Step();
            var well=p.At(40,12);
            var forge=p.At(40,10);
            var stairs=p.At(51,7);
            Assert.True(TownTile(well),well?.name);
            Assert.True(TownTile(forge),forge?.name);
            Assert.True(TownTile(stairs),stairs?.name);
            Assert.AreNotSame(well,forge);Assert.AreNotSame(stairs,forge);
            Assert.True(TownTile(p.GroundAt(47,23)));
            Assert.AreEqual(SeenTerrain.Canal,zone.LastSeenTerrain[23*Zone.Width+47]);
            Assert.AreNotSame(p.GroundAt(30,9),p.GroundAt(61,9));
            Assert.AreNotSame(p.At(70,11),p.At(18,11));
        }

        [Test] public void AHiddenRiverCannotGrowReedsIntoTheLastDryStep()
        {
            using var p=new Paint(world,zone);p.Step();
            var rim=p.GroundAt(62,19);
            Assert.True(TownTile(rim));
            var river=zone.GetCell(62,20);
            river.IsVisible=false;
            p.Dirty(62,20);p.Step();
            var quiet=p.GroundAt(62,19);
            Assert.AreNotSame(rim,quiet);
            p.Renderer.MarkDirty("forced");p.Step();
            Assert.AreSame(quiet,p.GroundAt(62,19));
            river.IsVisible=true;p.Dirty(62,20);p.Step();
            Assert.AreSame(rim,p.GroundAt(62,19));
        }

        [TestCase("Warden")]
        [TestCase("Tinker")]
        [TestCase("Merchant")]
        [TestCase("Villager")]
        [TestCase("Scribe")]
        [TestCase("Elder")]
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
