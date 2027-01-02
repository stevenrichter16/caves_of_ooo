using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class WellmeetTownTests
    {
        const string Town = "Overworld.8.16.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="Wellmeet · woven walls";

        [Test] public void CoveredAndOpenLightLeaveWithTheirDisclosedSources()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var sky=p.Renderer.transform.Find("Passing sky").GetComponent<UnityEngine.SpriteRenderer>();
            var light=sky.transform.Find("Open sunlight").GetComponent<UnityEngine.SpriteRenderer>();
            Assert.AreEqual(1,light.sharedMaterial.GetFloat("_ShelterLighting"));
            var mask=sky.sprite.texture;
            UnityEngine.Color32 At(int x,int y)=>mask.GetPixel(x,Zone.Height-1-y);
            Assert.True(zone.GetCell(14,5).IsInterior);
            Assert.AreEqual(255,At(14,5).r);
            Assert.AreEqual(0,At(14,5).a);
            Assert.AreEqual(255,At(15,8).a);
            Assert.AreEqual(2,At(11,3).g);
            Assert.AreEqual(6,At(40,12).g);
            var changes=mask.updateCount;
            p.Dirty(11,3);p.Step();
            Assert.AreEqual(changes,mask.updateCount);
            foreach(var (x,y) in new[]{(14,5),(11,3),(40,12)})
            {
                zone.GetCell(x,y).IsVisible=false;
                p.Dirty(x,y);
            }
            p.Step();
            foreach(var (x,y) in new[]{(14,5),(11,3),(40,12)})
                Assert.AreEqual(default(UnityEngine.Color32),At(x,y));
            p.Renderer.MarkDirty("well in fog");p.Step();
            Assert.Zero(At(40,12).g);
            zone.GetCell(40,12).IsVisible=true;
            p.Dirty(40,12);p.Step();
            Assert.AreEqual(6,At(40,12).g);
        }

        [TestCase(65)]
        [TestCase(3)]
        [TestCase(234)]
        public void EveryPanelFollowsTheGeneratedTentAndKeepsItsThreeCellGap(int seed)
        {
            var other=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var town=other.GetZone(Town);
            other.SetActiveZone(town);
            foreach(var c in town.Cells)c.IsVisible=c.Explored=true;
            using var p=new Paint(world,town);
            p.Step();
            foreach(var tent in WellmeetCompositionPlan.Create(Town,seed).Tents)
            {
                for(int i=0;i<tent.Width;i++)
                for(int j=0;j<tent.Height;j++)
                {
                    var cell=town.GetCell(tent.X+i,tent.Y+j);
                    if(j==0 || i==0 || i==tent.Width-1 || j==tent.Height-1)
                    {
                        bool gap=cell.Y==tent.DoorY && System.Math.Abs(cell.X-tent.DoorX)<=1;
                        bool wall=cell.Objects.Any(q=>q.BlueprintName=="TentWall");
                        Assert.AreEqual(!gap,wall);
                        if(wall)
                        {
                            var t=p.At(cell.X,cell.Y);
                            Assert.True(TownTile(t),$"wall {cell.X},{cell.Y}");
                            Assert.True(cell.BlocksMovement());
                            Assert.AreEqual(UnityEngine.FilterMode.Point,t.sprite.texture.filterMode);
                            Assert.AreEqual(16,t.sprite.rect.width);
                            Assert.AreEqual(24,t.sprite.rect.height);
                            Assert.AreEqual(Tile.ColliderType.None,t.colliderType);
                        }
                    }
                    else
                    {
                        Assert.True(cell.IsInterior);
                        Assert.True(TownTile(p.GroundAt(cell.X,cell.Y)),$"mat {cell.X},{cell.Y}");
                    }
                }
            }
        }

        [Test] public void TheTwoWellsAndTheCoopersHoopsStayDistinct()
        {
            var barrel=content.Factory.CreateEntity("WoodenBarrel");
            Assert.True(zone.AddEntity(barrel,7,23));
            using var p=new Paint(world,zone);
            p.Step();
            var cask=p.At(7,23);
            Assert.True(TownTile(cask));
            Assert.AreNotSame(p.At(31,4),cask);
            var fresh=p.At(20,11);
            Assert.True(TownTile(fresh));
            Assert.AreNotSame(p.At(40,12),fresh);
            zone.GetCell(20,11).Objects.First(e=>e.BlueprintName=="Well").GetPart<WellPart>().Stock=0;
            p.Dirty(20,11);p.Step();
            Assert.AreNotSame(fresh,p.At(20,11));
            Assert.AreSame(cask,p.At(7,23));
        }

        [Test] public void WalkingOfferHugsTheHeadWithoutCoveringTheScales()
        {
            var host=zone.GetAllEntities().First(e=>e.BlueprintName=="TentRightHost");
            var root=new UnityEngine.GameObject("offer at work");
            try
            {
                var cues=root.AddComponent<FlatQuestCueLayer>();
                var above=zone.GetCell(19,9);
                if(!above.Objects.Any(e=>e.BlueprintName=="PanScales"))
                    Assert.True(zone.AddEntity(content.Factory.CreateEntity("Crate"),19,9));
                Assert.True(zone.MoveEntity(host,19,10));
                host.GetPart<RenderPart>().VisualFacing=EntityVisualFacing.East;
                var feet=new UnityEngine.Vector3(19.5f,21,0);
                var half=new UnityEngine.Vector3(.25f,5/16f,0);
                float last=18.5f;
                for(int frame=0;frame<=16;frame++)
                {
                    var anchor=feet;
                    anchor.x+=(frame-16)/16f;
                    Assert.True(cues.CampPin(zone,host,19,10,feet,1.5f,half,ref anchor));
                    Assert.LessOrEqual(anchor.x+half.x,19);
                    Assert.That(anchor.x-last,Is.InRange(0f,1/16f));
                    Assert.Greater(anchor.y,feet.y+1.5f);
                    last=anchor.x;
                }
                zone.GetCell(18,9).IsVisible=false;
                var moving=feet;
                moving.x-=.5f;
                Assert.False(cues.CampPin(zone,host,19,10,feet,1.5f,half,ref moving));
                Assert.AreEqual(19,moving.x);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test] public void NoHemFollowsTheTravelersSight()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var rug=p.GroundAt(14,5);
            Assert.True(TownTile(rug));
            zone.GetCell(15,5).IsVisible=false;
            p.Dirty(15,5);p.Step();
            Assert.AreSame(rug,p.GroundAt(14,5));
            p.Renderer.MarkDirty("same weave");p.Step();
            Assert.AreSame(rug,p.GroundAt(14,5));
        }

        [Test] public void BrokenClothKeepsTheLastObservedSeamUntilReentry()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var wall=zone.GetCell(12,3);
            var live=p.At(11,3);
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[Zone.Width*3+12]);
            wall.IsVisible=false;
            p.Dirty(12,3);p.Step();
            var hidden=p.At(11,3);
            Assert.True(zone.RemoveEntity(wall.Objects.First(e=>e.BlueprintName=="TentWall")));
            p.Dirty(12,3);p.Step();
            Assert.AreEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[Zone.Width*3+12]);
            Assert.AreSame(hidden,p.At(11,3));
            wall.IsVisible=true;
            p.Dirty(12,3);p.Step();
            Assert.AreNotSame(live,p.At(11,3));
            Assert.False(wall.BlocksMovement());
            Assert.AreNotEqual(SeenTerrain.GuestWall,zone.LastSeenTerrain[Zone.Width*3+12]);
            var cut=p.At(11,3);
            p.Renderer.MarkDirty("cut");p.Step();
            Assert.AreSame(cut,p.At(11,3));
        }

        [Test] public void MainWellKeepsStockAndRepairSeparate()
        {
            var well=zone.GetCell(40,12).Objects.First(o=>o.BlueprintName=="Well");
            var site=manager.SettlementManager.GetSite(Town,SettlementSiteDefinitions.MainWellSiteId);
            var w=well.GetPart<WellPart>();
            var images=new System.Collections.Generic.HashSet<Tile>();
            using var p=new Paint(world,zone);
            // Render events in WellSitePart consult the active settlement.
            var previous=SettlementManager.Current;
            try
            {
                manager.SettlementManager.Activate();
                foreach(var s in new[]{RepairStage.Fouled,RepairStage.TemporarilyPurified,
                    RepairStage.StableRepair,RepairStage.ImprovedWithCaretaker})
                {
                    site.Stage=s;
                    SettlementSiteVisuals.ApplyToEntity(well,site);
                    foreach(var units in new[]{1,0})
                    {
                        w.Stock=units;
                        p.Dirty(40,12);p.Step();
                        var t=p.At(40,12);
                        world.TryResolvePresentation(zone,40,12,out var actual);
                        var part=well.GetPart<WellSitePart>();
                        Assert.True(TownTile(t),$"{s} stock {units} submitted {t?.sprite?.name} " +
                            $"native {actual.NativeForeground} visual {part.VisualStage} published {site.Stage} " +
                            $"color {well.GetPart<RenderPart>().ColorString} owner {actual.Owner?.BlueprintName} " +
                            $"receipt {PeatWorksRelief.Repair(zone,well,site.SiteId)}");
                        Assert.True(images.Add(t),s.ToString());
                        Assert.AreEqual(units,w.Stock);
                        p.Renderer.MarkDirty("ring");p.Step();
                        Assert.AreSame(t,p.At(40,12));
                    }
                }
                well.GetPart<RenderPart>().VisualID="foreign";
                p.Dirty(40,12);p.Step();
                Assert.False(TownTile(p.At(40,12)));
            }
            finally
            {
                if(previous==null)SettlementManager.ResetCurrent();
                else previous.Activate();
            }
        }

        [Test] public void FingerprintsStayWithTheQuestOwners()
        {
            var f=zone.GetAllEntities().First(o=>o.GetPart<CavesOfOoo.Storylets.QuestBeaconPart>()?.Quest=="ClearTheWarren");
            var grub=zone.GetAllEntities().First(o=>o.BlueprintName=="DirtGnome");
            foreach(var e in new[]{f,grub})
            {
                int pose=PeatWorksFigures.LocalBody(zone,e);
                Assert.Positive(pose);
                var render=e.GetPart<RenderPart>();
                render.VisualVariant="outsider";
                Assert.Zero(PeatWorksFigures.LocalBody(zone,e));
                render.VisualVariant=null;
                Assert.AreEqual(pose,PeatWorksFigures.LocalBody(zone,e));
            }
        }

        [TestCase("TentRightHost")]
        [TestCase("SaltMaster")]
        [TestCase("WellKeeper")]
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

    // Follow a real inhabited saltworks through a high sun and the removal
    // of its rim. No synthetic network, replacement caster or world event.
    public sealed partial class TradeFoundingTests
    {
        [Test] public void WellmeetPanRedrawsFromTheSavedBodyWithoutCreatingASpill()
        {
            Open(64,true,50,true,renewable:true);
            Reload();
            var z=SaltPan.SpatialZone;
            map.SetActiveZone(z);
            foreach(var cell in z.Cells)cell.IsVisible=cell.Explored=true;
            int x=SaltBed.X,y=SaltBed.Y;
            Assert.AreEqual(4,PanBrine.Volume);
            var coating=z.TileState.HasCoating(x,y,"brine");
            using var art=new FlatPixelGreyboxCatalog();
            using var p=new Paint(art,z);
            p.Step();
            var filled=p.At(x,y);
            Assert.AreEqual("Wellmeet · woven walls",filled.sprite.texture.name);
            Assert.IsInstanceOf<SeasonalStandTile>(filled);
            Assert.AreEqual(coating,z.TileState.HasCoating(x,y,"brine"));
            z.TileState.WriteCoating(x,y,"oil",3);
            p.Dirty(x,y);p.Step();
            Assert.AreNotSame(filled,p.At(x,y));
            Assert.True(z.TileState.HasCoating(x,y,"oil"));
            Assert.AreEqual(4,PanBrine.Volume);
        }

        [Test] public void WellmeetPanRedrawsOnDryingAndLosesOnlyTheMissingLip()
        {
            Open(64,true,50,true,renewable:true);
            var z=SaltPan.SpatialZone;
            map.SetActiveZone(z);
            foreach(var c in z.Cells)c.IsVisible=c.Explored=true;
            using var art=new FlatPixelGreyboxCatalog();
            using var p=new Paint(art,z);
            p.Step();
            int x=SaltBed.X,y=SaltBed.Y;
            var worker=SaltShift.Worker;
            Assert.Positive(PeatWorksFigures.LocalBody(z,worker));
            var live=p.At(x,y);
            Assert.AreEqual("Wellmeet · woven walls",live.sprite.texture.name);
            Assert.IsInstanceOf<SeasonalStandTile>(live);
            var lip=p.GroundAt(x-1,y);
            Assert.AreEqual(live.sprite.texture,lip.sprite.texture);
            SaltBed.Review(false);
            Assert.True(SaltBed.Crusted);
            Assert.Zero(PanBrine.Volume);
            p.Dirty(x,y);p.Step();
            var crust=p.At(x,y);
            Assert.AreNotSame(live,crust);
            Assert.AreEqual(live.sprite.texture,crust.sprite.texture);
            Assert.AreSame(lip,p.GroundAt(x-1,y));
            p.Renderer.MarkDirty("crust");p.Step();
            Assert.AreSame(crust,p.At(x,y));
            var cell=z.GetCell(x-1,y);
            Assert.True(z.RemoveEntity(cell.Objects.Single(e=>e.HasTag("PanRim"))));
            p.Dirty(x-1,y);p.Step();
            Assert.AreNotSame(lip,p.GroundAt(x-1,y));
            Assert.AreSame(crust,p.At(x,y));
            Assert.True(SaltBed.Crusted);
        }
    }
}
