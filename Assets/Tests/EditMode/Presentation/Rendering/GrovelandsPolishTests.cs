using System.Linq;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed class GrovelandsPolishTests
    {
        bool previous;

        [SetUp]
        public void Begin()
        {
            previous = PeatWorksPalette.PolishedGrove;
            PeatWorksPalette.PolishedGrove = false;
        }

        [TearDown]
        public void End() => PeatWorksPalette.PolishedGrove = previous;

        [Test]
        public void GraphicsSwitchReusesTheSameOriginalAndReleasesOnlyOwnedArt()
        {
            var menu = new PauseMenuController();
            menu.Open();
            menu.ClickSelect(PauseMenuController.GraphicsIndex,null,null);
            int row = PauseMenuController.GrovelandsIndex;
            int id = PeatWorksPalette.MossFrame(40,3);
            var source = Resources.Load<Texture2D>("Sprites/Live16x24/grovelands-polish");
            Assert.True(source && source.isReadable && source.format == TextureFormat.RGBA32);
            Sprite frame;
            using (var atlas = new PeatWorksPalette())
            {
                var original = atlas.Get(id);
                Assert.AreEqual("Grovelands: Original", menu.GetItemLabel(row));
                Assert.AreSame(original, atlas.GroveTile(id,0));
                menu.ClickSelect(row,null,null);
                Assert.AreEqual("Grovelands: Polished", menu.GetItemLabel(row));
                var tile = atlas.GroveTile(id,0);
                frame = tile.sprite;
                Assert.AreEqual(32, frame.pixelsPerUnit);
                Assert.AreEqual(original.sprite.bounds.size,frame.bounds.size);
                Assert.AreEqual(original.colliderType,tile.colliderType);
                Assert.AreSame(atlas.Get(PeatWorksPalette.Meadow),atlas.GroveTile(PeatWorksPalette.Meadow,0));
                var daylight = frame.texture.GetPixel((int)frame.rect.x,(int)frame.rect.y);
                Assert.AreSame(tile,atlas.GroveTile(id,PeatWorksRelief.DuskSteps));
                Assert.AreNotEqual(daylight,frame.texture.GetPixel((int)frame.rect.x,(int)frame.rect.y));
                menu.ClickSelect(row,null,null);
                Assert.AreSame(original,atlas.GroveTile(id,0));
            }
            Assert.True(frame == null);
            Assert.True(source);
        }

        [Test]
        public void ReusesWindWaterAndPulseTimingIncludingClippedBranches()
        {
            PeatWorksPalette.PolishedGrove = true;
            using var atlas = new PeatWorksPalette();
            atlas.SetLight(5);
            foreach (int index in new[] { PeatWorksPalette.GroveFrame(12,8)+1,
                PeatWorksPalette.RoundedCrown(15,12,false,true), PeatWorksPalette.Woodland+3,
                PeatWorksPalette.Pillar, PeatWorksPalette.Seep, PeatWorksPalette.Voice,
                PeatWorksPalette.Sundew, PeatWorksPalette.HealingLeaf+7, PeatWorksPalette.Fern })
            {
                var original = (SeasonalStandTile)atlas.Get(index);
                var next = (SeasonalStandTile)atlas.GroveTile(index,5);
                Assert.AreEqual(original.speed,next.speed);
                Assert.AreEqual(original.breeze.Length,next.breeze.Length);
                Assert.AreEqual(original.breeze.Distinct().Count(),next.breeze.Distinct().Count());
                Assert.True(next.breeze.All(s => s.pixelsPerUnit == 32 && s.texture == next.sprite.texture));
            }
        }
    }

    public sealed partial class FlatPixelGrovelandsMaterialsTests
    {
        [Test]
        public void PolishedCacheHarvestRevealsItsOwnRow()
        {
            bool prior = PeatWorksPalette.PolishedGrove;
            try
            {
                PeatWorksPalette.PolishedGrove = true;
                Add("Grass",X,Y);
                Add("CompostRow",X,Y);
                var row = View().Owner;
                var pouch = Add("CompostCache");
                var actor = Add("Player",X,Y-1);
                using var paint = new Paint(world,zone);
                paint.Step();
                var before = paint.At(X,Y);
                Assert.AreEqual(32,before.sprite.pixelsPerUnit);
                Assert.True(Act(pouch,actor,"Harvest",new FixedRoll(99)));
                paint.Dirty(X,Y);
                paint.Step();
                Assert.AreSame(row,View().Owner);
                Assert.AreNotSame(before,paint.At(X,Y));
                Assert.AreEqual(32,paint.At(X,Y).sprite.pixelsPerUnit);
            }
            finally { PeatWorksPalette.PolishedGrove = prior; }
        }
    }
}
