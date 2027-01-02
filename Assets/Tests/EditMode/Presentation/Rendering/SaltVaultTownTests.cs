using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine.Tilemaps;
using Paint = CavesOfOoo.Tests.FlatPixelBeatingWallShadowTests.Paint;

namespace CavesOfOoo.Tests
{
    public sealed class SaltVaultTownTests
    {
        const string Town = "Overworld.15.15.0";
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

        static bool TownTile(Tile t) => t && t.sprite && t.sprite.texture.name=="The Salt-Vault · index";

        [TestCase(65)]
        [TestCase(3)]
        [TestCase(234)]
        public void ArchiveKeepsTheFileAndKeeperOnTheirActualFootprints(int seed)
        {
            var map=OverworldZoneManager.CreateDetached(content.Factory,seed,true);
            var site=map.GetZone(Town);
            map.SetActiveZone(site);
            foreach(var c in site.Cells)c.IsVisible=c.Explored=true;
            using var p=new Paint(world,site);
            p.Step();
            var keeper=site.GetAllEntities().Single(t=>t.ID==StillleafSaltVault.IndexerId);
            var head=site.GetEntityCell(keeper);
            var file=StillleafSaltVault.FindCabinet(site);
            var desk=site.GetEntityCell(file);
            Assert.True(TownTile(p.At(head.X,head.Y)),keeper.ID);
            Assert.Greater(PeatWorksFigures.LocalBody(site,keeper),0);
            var drawer=file.GetPart<ContainerPart>();
            var locked=p.At(desk.X,desk.Y);
            Assert.True(drawer.IsLocked);
            Assert.AreEqual("The Beating",locked.sprite.texture.name);
            Assert.True(desk.BlocksMovement());
            Assert.True(drawer.Contents.Any(e=>e.ID==StillleafSaltVault.KeyId));
            drawer.Locked=false;
            p.Dirty(desk.X,desk.Y);p.Step();
            var opened=p.At(desk.X,desk.Y);
            Assert.True(TownTile(opened));
            Assert.True(desk.BlocksMovement());
            Assert.AreNotSame(locked,opened);
            Assert.True(drawer.Contents.Any(e=>e.ID==StillleafSaltVault.KeyId));
            p.Renderer.MarkDirty("compare opened file");p.Step();
            Assert.AreSame(opened,p.At(desk.X,desk.Y));
            drawer.Locked=true;
            desk.IsVisible=false;
            p.Dirty(desk.X,desk.Y);p.Step();
            Assert.AreNotSame(locked,p.At(desk.X,desk.Y));
            Assert.AreNotSame(opened,p.At(desk.X,desk.Y));
            desk.IsVisible=true;
            p.Dirty(desk.X,desk.Y);p.Step();
            Assert.AreSame(locked,p.At(desk.X,desk.Y));
            file.GetPart<RenderPart>().VisualVariant="gift";
            p.Dirty(desk.X,desk.Y);p.Step();
            Assert.AreNotSame(locked,p.At(desk.X,desk.Y));
            Assert.AreNotSame(opened,p.At(desk.X,desk.Y));
        }

        [Test] public void SandDoesNotOverwriteAFilmAndReturnsAfterRemoval()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var yard=p.GroundAt(39,12);
            Assert.True(TownTile(yard));
            Assert.AreEqual(UnityEngine.FilterMode.Point,yard.sprite.texture.filterMode);
            Assert.True(TownTile(p.GroundAt(39,4)));
            // An archive approach is conditional. Check each real stone
            // independently of how much open sand the room got.
            int stones=0;
            foreach(var e in zone.GetReadOnlyEntities())
            {
                if(e.BlueprintName!="StoneFloor")continue;
                var c=zone.GetEntityCell(e);
                if(!c.IsVisible || c.Objects.Any(o=>o.BlueprintName=="WaterPuddle"))continue;
                stones++;
                Assert.False(TownTile(p.GroundAt(c.X,c.Y)));
                Assert.AreEqual(SeenTerrain.ArchiveFloor,zone.LastSeenTerrain[c.X+80*c.Y],$"stone {c.X},{c.Y}");
            }
            Assert.Greater(stones,10);
            Assert.AreEqual(SeenTerrain.Sand,zone.LastSeenTerrain[39+80*12]);
            zone.TileState.WriteCoating(39,12,"oil",4);p.Dirty(39,12);p.Step();
            Assert.AreNotSame(yard,p.GroundAt(39,12));
            zone.TileState.RemoveCoating(39,12,"oil");p.Dirty(39,12);p.Step();
            Assert.AreSame(yard,p.GroundAt(39,12));
        }

        [Test] public void FloodedWorkshopKeepsItsRiverAndLamp()
        {
            using var p=new Paint(world,zone);
            p.Step();
            var sky=p.Renderer.transform.Find("Passing sky");
            var mat=sky.Find("Open sunlight").GetComponent<UnityEngine.SpriteRenderer>().sharedMaterial;
            Assert.AreEqual(2,mat.GetFloat("_ShelterLighting"));
            foreach(int x in new[]{58,60,63})
            {
                Assert.True(zone.GetCell(x,20).Objects.Any(e=>e.BlueprintName=="WaterPuddle"));
                Assert.AreEqual(SeenTerrain.VaultRiver,zone.LastSeenTerrain[x+80*20],$"beneath {x},20");
                Assert.AreEqual("The Beating",p.GroundAt(x,20).sprite.texture.name);
                Assert.True(TownTile(p.At(x,20)),$"above {x},20");
            }
            Assert.True(zone.GetCell(63,20).Objects.Any(e=>e.BlueprintName=="WatchLantern"));
            var lamp=mat.GetVector("_FireAndLamp");
            Assert.Greater(lamp.z,0);
            zone.GetCell(63,20).IsVisible=false;p.Dirty(63,20);p.Step();
            Assert.Less(mat.GetVector("_FireAndLamp").z,0);
        }

        [TestCase("StillleafIndexer")]
        [TestCase("Tinker")]
        [TestCase("Scribe")]
        [TestCase("Elder")]
        [TestCase("Merchant")]
        [TestCase("Innkeeper")]
        [TestCase("VillageChild")]
        [TestCase("Villager")]
        [TestCase("Quartermaster")]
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
