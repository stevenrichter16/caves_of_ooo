using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class HoneyBankArtTests
    {
        [Test]
        public void SixStylesUse32By96CellsWithoutMovingTheHeroOrReplacingTheHarvest()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone("Overworld.11.2.0");
            world.SetActiveZone(zone);
            var actor = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(actor,23,12));
            for (int i=0; i<5; i++) Assert.True(MovementSystem.TryMove(actor,zone,0,-1));
            Assert.True(MovementSystem.TryMove(actor,zone,1,0));
            var cell = zone.GetCell(24,7,WalkLevel.Upper);
            Assert.AreSame(cell,zone.GetEntityCell(actor));
            var hive = zone.GetCell(24,6,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName=="Beehive");
            var menu = new PauseMenuController();
            menu.Open();
            menu.ClickSelect(PauseMenuController.GraphicsIndex,null,null);
            int row = PauseMenuController.HoneyBankIndex;
            var previous = ArchwayArt.PlatformSetting;
            var initial = ArchwayArt.HoneySetting;
            try
            {
                ArchwayArt.CycleHoneyStyle(-initial);
                ArchwayArt.PlatformSetting = PlatformArtMode.Native;
                using var original = new ArchwayArt(zone);
                var goods = original.Item(hive).sprite.texture;
                string[] names = {"woodcut","folklore","pastoral","miniatures","fossil","hybrid"};
                foreach (string name in names)
                {
                    menu.ClickSelect(row,null,null);
                    using var study = new ArchwayArt(zone);
                    Assert.AreEqual("Honey Bank: " + ArchwayArt.HoneyLabel,menu.GetItemLabel(row));
                    CollectionAssert.AreEquivalent(original.Floor.Keys,study.Floor.Keys);
                    Assert.AreSame(goods,study.Item(hive).sprite.texture);
                    Assert.AreSame(cell,zone.GetEntityCell(actor));
                    foreach (var item in original.Floor)
                    {
                        var sprite = study.Floor[item.Key].sprite;
                        // Keep the unobtrusive street threshold in its own layer.
                        if (item.Key == (23,11)) continue;
                        Assert.AreEqual("honey-bank-terraces-"+name,sprite.texture.name);
                        Assert.AreEqual(new Vector2(32,96),sprite.rect.size);
                        Assert.AreEqual(32,sprite.pixelsPerUnit);
                        Assert.AreEqual(new Vector2(16,24),sprite.pivot);
                        Assert.AreEqual(FilterMode.Point,sprite.texture.filterMode);
                        Assert.AreEqual(item.Value.sprite.bounds,sprite.bounds);
                    }
                }
                menu.ClickSelect(row,null,null);
                Assert.AreEqual(0,ArchwayArt.HoneySetting);
                using var restored = new ArchwayArt(zone);
                Assert.AreSame(original.Floor[(27,6)].sprite.texture,restored.Floor[(27,6)].sprite.texture);
                Assert.AreEqual(PlatformArtMode.Native,ArchwayArt.PlatformSetting);
            }
            finally
            {
                ArchwayArt.CycleHoneyStyle(initial-ArchwayArt.HoneySetting);
                ArchwayArt.PlatformSetting = previous;
            }
        }

        [Test]
        public void RaisedArtStaysOnItsOwnCellsAfterRemovingTheWildHive()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone("Overworld.11.2.0");
            Assert.True(zone.HasHoneyBank);
            var hive = zone.GetCell(23,3).Objects.Single(e=>e.BlueprintName=="Beehive");
            var wild = zone.GetCell(23,3);
            wild.Explored = wild.IsVisible = true;
            using var catalog = new FlatPixelGreyboxCatalog();
            Assert.True(catalog.TryResolvePresentation(zone,23,3,out var fruit));
            Assert.AreSame(hive,fruit.Owner);
            Assert.AreEqual("honey-bank-harvest",fruit.ForegroundTile.sprite.texture.name);
            Assert.True(zone.RemoveEntity(hive));
            var atlas = Resources.Load<Texture2D>("Sprites/Live16x24/honey-bank-terraces");
            Assert.AreEqual(FilterMode.Point,atlas.filterMode);
            Sprite bridge;
            using (var art = new ArchwayArt(zone))
            {
                Assert.AreEqual(58,art.Floor.Count);
                foreach (var pair in zone.UpperLayout.Supports)
                {
                    var sprite = art.Floor[pair.Key].sprite;
                    Assert.AreSame(atlas,sprite.texture);
                    Assert.AreEqual(32,sprite.pixelsPerUnit);
                }
                bridge = art.Floor[(27,6)].sprite;
                Assert.AreNotEqual(bridge.rect, art.Floor[(27,7)].sprite.rect);
                Assert.AreSame(atlas,art.Floor[(18,3)].sprite.texture);
                Assert.AreSame(atlas,art.Floor[(35,7)].sprite.texture);
            }
            Assert.True(bridge == null);
            Assert.True(atlas != null);
        }

        [Test]
        public void BasketArtTracksRealStockAndDoesNotInventHoney()
        {
            using var scope = new DensityLootTestScope();
            var zone = OverworldZoneManager.CreateDetached(scope.Factory,65,true).GetZone("Overworld.11.2.0");
            using var art = new ArchwayArt(zone);
            Entity At(int x,int y,string name) => zone.GetCell(x,y,WalkLevel.Upper).Objects.Single(e=>e.BlueprintName==name);
            var basket = At(22,7,"WovenBasket");
            var stock = basket.GetPart<ContainerPart>();
            var comb = stock.Contents.Single();
            var filled = art.Item(basket);
            Assert.AreEqual("honey-bank-harvest",filled.sprite.texture.name);
            Assert.True(stock.RemoveItem(comb));
            var empty = art.Item(basket);
            Assert.AreNotSame(filled,empty);
            Assert.AreSame(empty,art.Item(At(29,6,"WovenBasket")));
            Assert.AreSame(filled.sprite.texture,art.Item(comb).sprite.texture);
            var other = scope.Factory.CreateEntity("WildBerries");
            Assert.True(stock.AddItem(other));
            Assert.AreNotSame(filled,art.Item(basket));
            Assert.AreNotSame(empty,art.Item(basket));
            Assert.True(stock.RemoveItem(other));
            Assert.True(stock.AddItem(comb));
            Assert.AreSame(filled,art.Item(basket));
            var bush = At(21,9,"BerryBush");
            var ripe = art.Item(bush);
            bush.GetPart<HarvestablePart>().Harvested = true;
            Assert.AreNotSame(ripe,art.Item(bush));
            Assert.AreSame(filled.sprite.texture,art.Item(At(21,2,"WickrushCandle")).sprite.texture);
            Assert.AreSame(filled.sprite.texture,art.Item(At(24,6,"Beehive")).sprite.texture);
        }
    }
}
