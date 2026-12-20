using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class RaisedPlatformPreviewTests
    {
        bool previous;

        [SetUp]
        public void SetUp()
        {
            previous = ArchwayArt.PreviewEnabled;
            ArchwayArt.PreviewEnabled = false;
        }

        [TearDown]
        public void Restore() => ArchwayArt.PreviewEnabled = previous;

        [TestCase("HasBellflower")]
        [TestCase("HasLoamyard")]
        [TestCase("HasPeatRim")]
        [TestCase("HasSaltShelf")]
        public void BothOrientationsKeepEverySupportStairAndFogCut(string property)
        {
            foreach (var shape in UpperPlatformShapes.Catalog)
            foreach (var flip in new[]{false,true})
            {
                var zone = new Zone("Overworld.7.3.0");
                var plan = new UpperLevelLayout();
                Assert.True(UpperPlatformShapes.TryStamp(plan,15,6,shape.Kind,flip),shape.Id);
                Assert.True(zone.TryInstallUpperLevel(plan));
                typeof(Zone).GetProperty(property).SetValue(zone,true);

                ArchwayArt.PreviewEnabled = false;
                using var original = new ArchwayArt(zone);
                ArchwayArt.PreviewEnabled = true;
                using var preview = new ArchwayArt(zone);
                CollectionAssert.AreEquivalent(original.Floor.Keys,preview.Floor.Keys);
                CollectionAssert.AreEquivalent(original.Cuts.Keys,preview.Cuts.Keys);
                foreach (var pair in original.Cuts)
                {
                    var cut = preview.Cuts[pair.Key];
                    Assert.AreEqual(pair.Value.stairX,cut.stairX);
                    Assert.AreSame(preview.Floor[pair.Key].sprite.texture,cut.tile.sprite.texture);
                    Assert.AreNotEqual(preview.Floor[pair.Key].sprite.rect,cut.tile.sprite.rect);
                }
                foreach (var pair in plan.Supports)
                {
                    var (x,y) = pair.Key;
                    var sprite = preview.Floor[pair.Key].sprite;
                    Assert.AreEqual(32,sprite.pixelsPerUnit,shape.Id);
                    Assert.AreEqual(16,original.Floor[pair.Key].sprite.pixelsPerUnit);
                    Assert.AreEqual(new Vector2(16,24),sprite.pivot);
                    Assert.AreEqual(original.Floor[pair.Key].sprite.bounds,sprite.bounds);
                    Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                    if (!plan.TryStair(x,y,out var foot)) continue;
                    Assert.AreEqual(foot.y==y ? 32 : 16,preview.Floor[foot].sprite.pixelsPerUnit);
                }
            }
        }

        [Test]
        public void GraphicsRoundTripKeepsAPlayerOnTheBridgeAndReleasesThePreview()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone("Overworld.8.7.0");
            world.SetActiveZone(zone);
            var actor = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor,39,20));
            var menu = new PauseMenuController();
            menu.Open();
            menu.ClickSelect(PauseMenuController.GraphicsIndex,null,null);
            int row = PauseMenuController.PlatformArtIndex;
            Assert.AreEqual("Platforms: Original",menu.GetItemLabel(row));
            menu.ClickSelect(row,null,null);
            Assert.AreEqual("Platforms: Polished",menu.GetItemLabel(row));
            Sprite sprite;
            using var bytes = new System.IO.MemoryStream();
            using (var art = new ArchwayArt(zone))
            {
                sprite = art.Floor[(43,18)].sprite;
                Assert.AreEqual(32,sprite.pixelsPerUnit);
                Assert.True(MovementSystem.TryMove(actor,zone,0,-1));
                Assert.True(MovementSystem.TryMove(actor,zone,0,-1));
                for(int i=0;i<4;i++) Assert.True(MovementSystem.TryMove(actor,zone,1,0));
                Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(actor));
                GameSessionState.Capture("bridge","test",world,null,actor).Save(new SaveWriter(bytes));
                menu.ClickSelect(row,null,null);
            }
            Assert.True(sprite==null);
            Assert.False(ArchwayArt.PreviewEnabled);
            bytes.Position=0;
            var saved = GameSessionState.Load(new SaveReader(bytes,scope.Factory));
            zone = saved.ZoneManager.ActiveZone;
            actor = saved.Player;
            Assert.AreSame(zone.GetCell(43,18,WalkLevel.Upper),zone.GetEntityCell(actor));
            using var restored = new ArchwayArt(zone);
            Assert.AreEqual(16,restored.Floor[(43,18)].sprite.pixelsPerUnit);
            for(int i=0;i<4;i++) Assert.True(MovementSystem.TryMove(actor,zone,1,0));
            for(int i=0;i<2;i++) Assert.True(MovementSystem.TryMove(actor,zone,0,1));
            Assert.AreEqual(WalkLevel.Ground,zone.LevelOf(actor));
            Assert.AreEqual((47,20),zone.GetEntityPosition(actor));
        }

        [TestCase("Overworld.2.2.0")]
        [TestCase("Overworld.8.6.0")]
        [TestCase("Overworld.19.12.0")]
        [TestCase("Overworld.10.2.0")]
        public void CampaignSitesKeepBoundsAndReadFromThePreviewSheet(string id)
        {
            using var scope = new DensityLootTestScope();
            var zone = OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone(id);
            using var original = new ArchwayArt(zone);
            ArchwayArt.PreviewEnabled = true;
            using var preview = new ArchwayArt(zone);
            foreach (var p in zone.UpperLayout.Supports)
            {
                var sprite = preview.Floor[p.Key].sprite;
                Assert.AreEqual(32,sprite.pixelsPerUnit);
                Assert.AreEqual(original.Floor[p.Key].sprite.bounds,sprite.bounds);
            }
        }

        [Test]
        public void ExistingHoneyBankArtIsIndependent()
        {
            using var scope = new DensityLootTestScope();
            var zone = OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone("Overworld.11.2.0");
            ArchwayArt.PreviewEnabled = true;
            using var art = new ArchwayArt(zone);
            Assert.True(zone.UpperLayout.Supports.All(p=>art.Floor[p.Key].sprite.texture.name=="honey-bank-terraces"));
        }
    }
}
