using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelBeatingMaterialsTests
    {
        [TestCase("Overworld.19.12.0", 24, 13, 25, 17)]
        [TestCase("Overworld.4.16.0", 23, 14, 17, 16)]
        public void VaultMemoryKeepsPavingAndTreadsWithoutAHiddenRation(string id,int x,int y,int sx,int sy)
        {
            zone = manager.GetZone(id);
            manager.SetActiveZone(zone);
            Assert.True(zone.HasPortico);
            Reveal(zone);
            foreach(var top in zone.UpperCells) top.IsVisible = top.Explored = true;
            var baseCell = zone.GetCell(x,y);
            var shelf = zone.GetCell(x,y,WalkLevel.Upper);
            var foot = zone.GetCell(sx,sy);
            var ration = shelf.Objects.Find(item=>item.BlueprintName=="DriedMeat");
            Assert.NotNull(ration);
            Assert.True(ShadePart.CoversFromAbove(zone,shelf));
            Assert.False(ShadePart.CoversFromAbove(zone,foot));
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = (EnvironmentSpriteRenderer)Read(paint.Renderer,"_envSpriteRenderer");
            var deck = (Tilemap)Read(env,"masonry");
            var lower = (Tilemap)Read(env,"streetSteps");
            var items = (Tilemap)Read(env,"upperObjects");
            var at = new Vector3Int(x,Zone.Height-1-y,0);
            var toe = new Vector3Int(sx,Zone.Height-1-sy,0);
            var arch = deck.GetTile(at);
            var tread = lower.GetTile(toe);
            Assert.NotNull(arch);
            Assert.NotNull(tread);
            Assert.NotNull(items.GetTile(at));
            var bank = env.DesertMasonry(zone);
            Assert.AreEqual(deck.GetSprite(at).rect.height,bank.GetFloat("_SliceHeight"));
            var fog = (PeatWorksFog)Read(env,"_activeFog");
            Assert.AreSame(fog.Veil,bank.GetTexture("_CourtFog"));
            Assert.That(deck.GetComponent<TilemapRenderer>().sortingOrder,
                Is.InRange(5,AnimatedEntityRenderer.BodySortingOrder-1));
            Assert.Less(lower.GetComponent<TilemapRenderer>().sortingOrder,4);

            void See(bool see,bool explored)
            {
                foreach(var c in new[]{baseCell,shelf,foot})
                {
                    c.IsVisible=see;
                    c.Explored=explored;
                    paint.Dirty(c.X,c.Y);
                }
                paint.Step();
            }
            See(false,true);
            Assert.AreSame(arch,deck.GetTile(at));
            Assert.AreSame(tread,deck.GetTile(toe));
            Assert.Null(lower.GetTile(toe));
            Assert.Null(items.GetTile(at));
            var tint = deck.GetColor(at);
            Assert.That(tint.b,Is.GreaterThan(tint.r));
            zone.RemoveEntity(ration);
            See(false,true);
            Assert.AreEqual(tint,deck.GetColor(at));
            Assert.AreSame(fog.Veil,bank.GetTexture("_CourtFog"));
            Assert.AreSame(arch,deck.GetTile(at));
            Assert.Null(items.GetTile(at));
            See(false,false);
            Assert.Null(deck.GetTile(at));
            Assert.Null(deck.GetTile(toe));
            Assert.Null(lower.GetTile(toe));
            See(true,true);
            Assert.AreSame(arch,deck.GetTile(at));
            Assert.AreSame(tread,lower.GetTile(toe));
            Assert.Null(deck.GetTile(toe));
            Assert.Null(items.GetTile(at));
            Assert.AreNotEqual(tint,deck.GetColor(at));
        }
    }
}
