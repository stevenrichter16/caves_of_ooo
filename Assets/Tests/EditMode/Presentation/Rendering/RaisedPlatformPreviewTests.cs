using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class RaisedPlatformPreviewTests
    {
        PlatformArtMode previous;

        [SetUp]
        public void SetUp()
        {
            previous = ArchwayArt.PlatformSetting;
            ArchwayArt.PlatformSetting = PlatformArtMode.Original;
        }

        [TearDown]
        public void Restore() => ArchwayArt.PlatformSetting = previous;

        [Test]
        public void BothOrientationsKeepEverySupportStairAndFogCut(
            [Values("HasBellflower","HasLoamyard","HasPeatRim","HasSaltShelf")] string property,
            [Values(16,32)] int ppu)
        {
            foreach (var shape in UpperPlatformShapes.Catalog)
            foreach (var flip in new[]{false,true})
            {
                var zone = new Zone("Overworld.7.3.0");
                var plan = new UpperLevelLayout();
                Assert.True(UpperPlatformShapes.TryStamp(plan,15,6,shape.Kind,flip),shape.Id);
                Assert.True(zone.TryInstallUpperLevel(plan));
                typeof(Zone).GetProperty(property).SetValue(zone,true);

                ArchwayArt.PlatformSetting = PlatformArtMode.Original;
                using var original = new ArchwayArt(zone);
                ArchwayArt.PlatformSetting = ppu==16 ? PlatformArtMode.Native : PlatformArtMode.Polished;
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
                    Assert.AreEqual(ppu,sprite.pixelsPerUnit,shape.Id);
                    Assert.AreEqual(new Vector2(ppu,3*ppu),sprite.rect.size,shape.Id);
                    Assert.AreEqual(16,original.Floor[pair.Key].sprite.pixelsPerUnit);
                    Assert.AreEqual(new Vector2(ppu*.5f,ppu*.75f),sprite.pivot);
                    Assert.AreEqual(original.Floor[pair.Key].sprite.bounds,sprite.bounds);
                    Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                    if (!plan.TryStair(x,y,out var foot)) continue;
                    Assert.AreEqual(foot.y==y ? ppu : 16,preview.Floor[foot].sprite.pixelsPerUnit);
                }
            }
        }

        [TestCase(16)]
        [TestCase(32)]
        public void GraphicsRoundTripKeepsAPlayerOnTheBridgeAndReleasesThePreview(int ppu)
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
            if (ppu==16)
            {
                menu.ClickSelect(row,null,null);
                Assert.AreEqual("Platforms: Native 16x48",menu.GetItemLabel(row));
            }
            Sprite sprite;
            using var bytes = new System.IO.MemoryStream();
            using (var art = new ArchwayArt(zone))
            {
                sprite = art.Floor[(43,18)].sprite;
                Assert.AreEqual(ppu,sprite.pixelsPerUnit);
                Assert.True(MovementSystem.TryMove(actor,zone,0,-1));
                Assert.True(MovementSystem.TryMove(actor,zone,0,-1));
                for(int i=0;i<4;i++) Assert.True(MovementSystem.TryMove(actor,zone,1,0));
                Assert.AreEqual(WalkLevel.Upper,zone.LevelOf(actor));
                GameSessionState.Capture("bridge","test",world,null,actor).Save(new SaveWriter(bytes));
                if (ppu==32) menu.ClickSelect(row,null,null);
                menu.ClickSelect(row,null,null);
                Assert.AreEqual("Platforms: Pastoral",menu.GetItemLabel(row));
                menu.ClickSelect(row,null,null);
                Assert.AreEqual("Platforms: Pastoral II",menu.GetItemLabel(row));
                menu.ClickSelect(row,null,null);
            }
            Assert.True(sprite==null);
            Assert.AreEqual(PlatformArtMode.Original,ArchwayArt.PlatformSetting);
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
            ArchwayArt.PlatformSetting = PlatformArtMode.Polished;
            using var preview = new ArchwayArt(zone);
            foreach (var p in zone.UpperLayout.Supports)
            {
                var sprite = preview.Floor[p.Key].sprite;
                Assert.AreEqual(32,sprite.pixelsPerUnit);
                Assert.AreEqual(original.Floor[p.Key].sprite.bounds,sprite.bounds);
            }
        }

        [TestCase(9,1,BiomeType.Spread,nameof(Zone.HasMeadowBank))]
        [TestCase(8,1,BiomeType.Spread,nameof(Zone.HasFallowBank))]
        [TestCase(7,4,BiomeType.Grovelands,nameof(Zone.HasSporewalk))]
        [TestCase(6,2,BiomeType.Grovelands,nameof(Zone.HasLoamyard))]
        [TestCase(18,2,BiomeType.Sodden,nameof(Zone.HasCauseway))]
        [TestCase(15,13,BiomeType.Beating,nameof(Zone.HasSaltShelf))]
        [TestCase(18,15,BiomeType.Beating,nameof(Zone.HasFirebreak))]
        [TestCase(3,1,BiomeType.Stump,nameof(Zone.HasSprayfall))]
        [TestCase(3,2,BiomeType.Stump,nameof(Zone.HasSkycup))]
        [TestCase(4,11,BiomeType.Overwrit,nameof(Zone.HasWayside))]
        public void PastoralStudyKeepsTheMapAndItsStairConnections(int wx,int wy,BiomeType biome,string marker)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            Assert.AreEqual(biome,world.WorldMap.GetBiome(wx,wy));
            var zone = world.GetZone($"Overworld.{wx}.{wy}.0");
            Assert.AreEqual(true,typeof(Zone).GetProperty(marker).GetValue(zone));
            var plan = zone.UpperLayout;
            using var original = new ArchwayArt(zone);
            ArchwayArt.CyclePlatforms(-1);
            Assert.AreEqual(PlatformArtMode.PastoralForms,ArchwayArt.PlatformSetting);
            using var forms = new ArchwayArt(zone);
            ArchwayArt.CyclePlatforms(-1);
            Assert.AreEqual(PlatformArtMode.Pastoral,ArchwayArt.PlatformSetting);
            using var borders = new ArchwayArt(zone);
            Assert.IsEmpty(borders.Crowns);
            foreach (var pair in forms.Crowns)
            {
                Assert.IsTrue(plan.TrySupport(pair.Key.Item1,pair.Key.Item2,out _));
                Assert.IsFalse(plan.TrySupport(pair.Key.Item1,pair.Key.Item2-1,out _));
                Assert.AreSame(forms.Floor[pair.Key].sprite.texture,pair.Value.sprite.texture);
            }
            foreach (var study in new[]{borders,forms})
            {
                Assert.AreSame(plan,zone.UpperLayout);
                CollectionAssert.AreEquivalent(original.Floor.Keys,study.Floor.Keys);
                CollectionAssert.AreEquivalent(original.Cuts.Keys,study.Cuts.Keys);
                foreach (var pair in plan.Supports)
                {
                    var sprite = study.Floor[pair.Key].sprite;
                    StringAssert.StartsWith(study==forms ? "Pastoral II " : "Pastoral ",sprite.texture.name);
                    Assert.AreEqual(new Vector2(32,96),sprite.rect.size);
                    Assert.AreEqual(new Vector2(16,24),sprite.pivot);
                    Assert.AreEqual(32,sprite.pixelsPerUnit);
                    Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                    Assert.AreEqual(original.Floor[pair.Key].sprite.bounds,sprite.bounds);
                    if (!plan.TryStair(pair.Key.x,pair.Key.y,out var foot)) continue;
                    Assert.AreEqual(foot.y==pair.Key.y ? 32 : 16,study.Floor[foot].sprite.pixelsPerUnit);
                    Assert.AreEqual(original.Floor[foot].sprite.bounds,study.Floor[foot].sprite.bounds);
                }
            }
        }

        [Test]
        public void PastoralLeavesOtherPlatformsAndHoneyBankAlone([Values(false,true)] bool whole)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            ArchwayArt.PlatformSetting = whole ? PlatformArtMode.PastoralForms : PlatformArtMode.Pastoral;
            using var bridge = new ArchwayArt(world.GetZone("Overworld.8.7.0"));
            Assert.AreEqual(16,bridge.Floor[(43,18)].sprite.pixelsPerUnit);
            using var bank = new ArchwayArt(world.GetZone("Overworld.11.2.0"));
            Assert.AreEqual("honey-bank-terraces",bank.Floor[(27,6)].sprite.texture.name);
        }

        [Test]
        public void ExistingHoneyBankArtIsIndependent()
        {
            using var scope = new DensityLootTestScope();
            var zone = OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone("Overworld.11.2.0");
            ArchwayArt.PlatformSetting = PlatformArtMode.Polished;
            using var art = new ArchwayArt(zone);
            Assert.True(zone.UpperLayout.Supports.All(p=>art.Floor[p.Key].sprite.texture.name=="honey-bank-terraces"));
            ArchwayArt.PlatformSetting = PlatformArtMode.Native;
            using var small = new ArchwayArt(zone);
            CollectionAssert.AreEquivalent(art.Floor.Keys,small.Floor.Keys);
            foreach (var p in small.Floor)
            {
                var s = p.Value.sprite;
                Assert.AreEqual(new Vector2(16,48),s.rect.size);
                Assert.AreEqual(16,s.pixelsPerUnit);
                Assert.AreEqual(new Vector2(8,12),s.pivot);
                if (zone.UpperLayout.TrySupport(p.Key.x,p.Key.y,out _))
                    Assert.AreEqual("honey-bank-terraces-native",s.texture.name);
            }
            var hive = zone.GetCell(24,6,WalkLevel.Upper).Objects.Single(o=>o.BlueprintName=="Beehive");
            Assert.AreSame(art.Item(hive).sprite.texture,small.Item(hive).sprite.texture);
        }
    }
}
