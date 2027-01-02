using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class DrownedLedgerTownTests
    {
        const string Town = "Overworld.17.5.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Town · DrownedLedger";

        [TestCase(65)]
        [TestCase(234)]
        [TestCase(3)]
        public void ThreeWitnessesTwoBankCutsAndOneActualTent(int seed)
        {
            var map=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var site=map.GetZone(Town);
            map.SetActiveZone(site);
            foreach(var c in site.Cells)c.IsVisible=c.Explored=true;
            Assert.AreEqual(TownStyle.DrownedLedger,PeatWorksRelief.TownAt(site));
            using var paint=new Paint(world,site);
            paint.Step();
            var plan=DrownedLedgerCompositionPlan.Create(Town,seed);
            var witnesses=new System.Collections.Generic.HashSet<Tile>();
            foreach(var mark in plan.Profile)
            {
                var cell=site.GetCell(mark.X,mark.Y);
                Assert.True(cell.Objects.Any(o=>o.BlueprintName==mark.Blueprint));
                if(mark.Blueprint is "RecensionScribe" or "CurationSorter")continue;
                var tile=paint.At(mark.X,mark.Y);
                Assert.True(TownTile(tile),mark.Blueprint+" "+tile?.name);
                Assert.AreEqual(UnityEngine.FilterMode.Point,tile.sprite.texture.filterMode);
                if(mark.Blueprint=="PreFellingBody")
                {
                    Assert.True(witnesses.Add(tile));
                    Assert.False(cell.BlocksMovement());
                    Assert.True(TownTile(paint.GroundAt(mark.X,mark.Y)));
                }
            }
            Assert.AreEqual(3,witnesses.Count);
            foreach(var cut in plan.Bays)
                Assert.True(TownTile(paint.GroundAt(cut.X+3,cut.Y+2)));
            foreach(var house in plan.Rooms)
            {
                Assert.True(TownTile(paint.At(house.DoorX,house.Y)),house.Role);
                for(int x=house.DoorX-1;x<=house.DoorX+1;x++)
                    Assert.False(site.GetCell(x,house.DoorY).Objects.Any(o=>o.BlueprintName is "TentWall" or "SandstoneWall"));
                var room=paint.GroundAt(house.DoorX,house.Y+3);
                Assert.True(TownTile(room),house.Role);
            }
        }

        [Test] public void ARealRipThenAnOpeningAtTheSouthernTie()
        {
            var cloth=zone.GetCell(16,9).Objects.Single(t=>t.BlueprintName=="TentWall");
            var near=zone.GetCell(15,9);
            using var p=new Paint(world,zone);
            p.Step();
            var end=p.At(16,9);
            Assert.True(TownTile(end));
            var middle=p.At(15,9);
            cloth.GetPart<DestructiblePart>().HP=2;
            p.Dirty(16,9);p.Step();
            var tear=p.At(16,9);
            Assert.True(TownTile(tear));Assert.AreNotSame(end,tear);
            Assert.AreSame(middle,p.At(15,9));
            Assert.True(zone.RemoveEntity(cloth));
            p.Dirty(16,9);p.Step();
            Assert.False(zone.GetCell(16,9).BlocksMovement());
            var next=p.At(15,9);
            Assert.AreNotSame(middle,next);
            Assert.AreNotSame(tear,p.At(16,9));
            Assert.True(TownTile(p.GroundAt(16,9)));
            near.IsVisible=false;
            p.Dirty(15,9);p.Step();
            var lost=p.At(16,9);
            p.Renderer.MarkDirty("replay");p.Step();
            Assert.AreSame(lost,p.At(16,9));
            near.IsVisible=true;
            p.Dirty(15,9);p.Step();
            Assert.AreSame(next,p.At(15,9));
        }

        [Test] public void ABoardUnderTheTravelerHasTheSameEndsAndDoesNotComeBack()
        {
            var deck=zone.GetCell(30,20).Objects.Single(o=>o.BlueprintName=="Duckboard");
            using var p=new Paint(world,zone);
            p.Step();
            var tile=p.At(30,20);
            Assert.True(TownTile(tile));
            var traveler=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(traveler,30,20));
            Tile Deck()=>p.Decoration.GetTile<Tile>(Paint.Position(30,20));
            p.Dirty(30,20);p.Step();
            Assert.AreSame(tile,Deck());
            Assert.True(zone.RemoveEntity(deck));
            p.Dirty(30,20);p.Step();
            var ground=p.GroundAt(30,20);
            Assert.AreNotSame(tile,Deck());
            Assert.True(TownTile(ground));
            Assert.True(zone.RemoveEntity(traveler));
            p.Dirty(30,20);p.Step();
            Assert.AreSame(ground,p.GroundAt(30,20));
            Assert.AreNotSame(tile,p.At(30,20));
            p.Renderer.MarkDirty("compare");p.Step();
            Assert.AreSame(ground,p.GroundAt(30,20));
        }

        [Test] public void OnlyThePublishedConditionCanRaiseTheCord()
        {
            var e=zone.GetCell(40,15).Objects.Single(o=>o.BlueprintName=="SurveyLine");
            var render=e.GetPart<RenderPart>();
            using var p=new Paint(world,zone);
            var conditions=new System.Collections.Generic.HashSet<Tile>();
            // Render publishes from the active game's settlement manager.
            // Bind this isolated fixture and put the prior graph back even
            // when an assertion about one of the three frames fails.
            var previous=SettlementManager.Current;
            manager.SettlementManager.Activate();
            try
            {
                var site=manager.SettlementManager.GetSite(Town,e.GetPart<PlaceSiteObjectPart>().SiteId);
                Assert.NotNull(site);
                foreach(var stage in new[]{RepairStage.Fouled,RepairStage.TemporarilyPurified,RepairStage.StableRepair})
                {
                    site.Stage=stage;
                    var look=GameEvent.New("Render");
                    look.SetParameter("ColorString","&K");
                    e.FireEvent(look);
                    p.Dirty(40,15);p.Step();
                    var t=p.At(40,15);
                    Assert.True(TownTile(t),stage.ToString());
                    Assert.True(conditions.Add(t),stage+" "+render.ColorString+" "+t.name);
                    p.Renderer.MarkDirty("compare");p.Step();
                    Assert.AreSame(t,p.At(40,15));
                }
                render.VisualID="not-the-line";
                p.Dirty(40,15);p.Step();
                Assert.False(conditions.Contains(p.At(40,15)));
            }
            finally
            {
                if(previous==null)SettlementManager.ResetCurrent();
                else previous.Activate();
            }
        }

        [TestCase(15,15,"PreFellingBody")]
        [TestCase(16,6,"PreFellingBody")]
        [TestCase(34,17,"SurveyStake")]
        [TestCase(40,15,"SurveyLine")]
        public void TheLowObjectRemainsAtTheFeetThroughoutTheStep(int x,int y,string kind)
        {
            var cell=zone.GetCell(x,y);
            var thing=cell.Objects.Single(o=>o.BlueprintName==kind);
            using var p=new Paint(world,zone);
            p.Step();
            var exposed=p.At(x,y);
            Assert.True(TownTile(exposed));
            var visitor=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(visitor,x,y));
            Tile Below()=>p.Decoration.GetTile<Tile>(Paint.Position(x,y));
            p.Dirty(x,y);p.Step();
            Assert.AreSame(exposed,Below());
            p.Renderer.MarkDirty("replay");p.Step();
            Assert.AreSame(exposed,Below());
            thing.GetPart<RenderPart>().Visible=false;
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(exposed,Below());
            thing.GetPart<RenderPart>().Visible=true;
            p.Dirty(x,y);p.Step();
            Assert.AreSame(exposed,Below());
            Assert.True(zone.RemoveEntity(thing));
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(exposed,Below());
        }

        [Test] public void TentLightStaysUnderTheRoofWithoutSeedingReflectionsOrLeakingSight()
        {
            const int x=16,y=7;
            var cell=zone.GetCell(x,y);
            Assert.True(cell.IsInterior);
            using var p=new Paint(world,zone);p.Step();
            var sky=p.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            UnityEngine.Color At()=>sky.sprite.texture.GetPixel(x,24-y);
            Assert.AreEqual(5,sky.sharedMaterial.GetVector("_Air").x);
            Assert.AreEqual(320,sky.sharedMaterial.GetVector("_FenRoom").w);
            Assert.AreEqual(0,At().a);
            Assert.That(At().r,Is.InRange(.01f,.07f));
            Assert.Greater(sky.sprite.texture.GetPixel(11,24-20).r,.9f);
            cell.IsVisible=false;
            p.Dirty(x,y);p.Step();
            Assert.AreEqual(0,At().r);
            p.Renderer.MarkDirty("replay");p.Step();
            Assert.AreEqual(0,At().r);
            cell.IsVisible=true;
            p.Dirty(x,y);p.Step();
            Assert.That(At().r,Is.InRange(.01f,.07f));
        }

        [Test] public void OpenSkyLetsTheMarkerTravelWithTheHead()
        {
            var speaker=zone.GetAllEntities().Single(e=>e.BlueprintName=="CurationSorter");
            var root=new UnityEngine.GameObject("over the fen");
            try
            {
                var layer=root.AddComponent<FlatQuestCueLayer>();
                Assert.True(zone.MoveEntity(speaker,26,13));
                var feet=new UnityEngine.Vector3(26.5f,16.5f,0);
                var half=new UnityEngine.Vector3(.25f,5/16f,0);
                for(int frame=0;frame<=16;frame++)
                {
                    var at=feet+new UnityEngine.Vector3((frame-16)/16f,0,0);
                    Assert.True(layer.OpenPin(zone,speaker,26,13,feet,1.5f,half,at));
                }
                zone.GetCell(25,12).IsVisible=false;
                Assert.False(layer.OpenPin(zone,speaker,26,13,feet,1.5f,half,
                    feet-new UnityEngine.Vector3(.45f,0,0)));
                Assert.True(layer.OpenPin(zone,speaker,26,13,feet,1.5f,half,feet));
            }
            finally {UnityEngine.Object.DestroyImmediate(root);}
        }

        [Test] public void TheUpperProngNeedsBothTheVisibleRootAndAClearCell()
        {
            const int x=50,y=20;
            var root=zone.GetCell(x,y);
            var tree=root.Objects.Single(e=>e.BlueprintName=="DeadTree");
            var p0=zone.GetCell(x,y-1);
            using var p=new Paint(world,zone);p.Step();
            Tile Prong()=>p.Decoration.GetTile<Tile>(Paint.Position(x,y-1));
            var top=Prong();
            Assert.True(TownTile(top));
            Assert.True(TownTile(p.At(x,y)));
            Assert.False(p0.BlocksMovement());
            var visitor=content.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(visitor,x,y-1));
            p.Dirty(x,y-1);p.Step();Assert.AreNotSame(top,Prong());
            Assert.True(zone.RemoveEntity(visitor));
            p.Dirty(x,y-1);p.Step();Assert.AreSame(top,Prong());
            root.IsVisible=false;
            p.Dirty(x,y);p.Step();Assert.AreNotSame(top,Prong());
            root.IsVisible=true;
            p.Dirty(x,y);p.Step();Assert.AreSame(top,Prong());
            Assert.True(zone.RemoveEntity(tree));
            p.Dirty(x,y);p.Step();Assert.AreNotSame(top,Prong());
            p.Renderer.MarkDirty("replay");p.Step();Assert.AreNotSame(top,Prong());
        }

        [TestCase("RecensionScribe")]
        [TestCase("CurationSorter")]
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
