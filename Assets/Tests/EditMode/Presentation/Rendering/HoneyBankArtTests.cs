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
