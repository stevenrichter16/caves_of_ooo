using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CavesOfOoo.Tests
{
    public sealed class MyceliumSteelTests
    {
        GameObject front,back;
        ToolFieldGuide.MeleeStudyCanvas canvas;
        SpellFxMode mode;

        [SetUp]
        public void Start()
        {
            mode=SpellFxSettings.Mode;
            back=new GameObject("Blade back");
            front=new GameObject("Blade front");
            canvas=new ToolFieldGuide.MeleeStudyCanvas(back.AddComponent<SpriteRenderer>(),
                front.AddComponent<SpriteRenderer>());
        }

        [TearDown]
        public void Dispose()
        {
            SpellFxSettings.Mode=mode;
            canvas?.Dispose();
            if (front) Object.DestroyImmediate(front);
            if (back) Object.DestroyImmediate(back);
        }

        Color32[] Render(ToolFieldGuide.MeleeWeaponVisual sword,float progress,SpellFxMode fx)
        {
            SpellFxSettings.Mode=fx;
            canvas.RenderFrame(92,55,sword,progress);
            return canvas.FrontTexture.GetPixels32();
        }

        [Test]
        public void TheFourGraftsHaveDistinctWindupSilhouettesOnTheSameBlade()
        {
            using var scope=new DensityLootTestScope();
            var blade=scope.Factory.CreateEntity("LongSword");
            var masks=new HashSet<string>();
            foreach (MyceliumKind kind in Enum.GetValues(typeof(MyceliumKind)))
            {
                Assert.True(MyceliumGraft.TryApply(blade,kind));
                var sword=ToolFieldGuide.ResolveMeleeWeapon(blade);
                Assert.AreEqual(kind,sword.Mycelium);
                var pixels=Render(sword,.61f*sword.Contact,SpellFxMode.Full);
                // Deliberately discard colour. A palette swap alone would fail.
                var mask=new string(pixels.Select(p=>p.a>0 ? '#' : '.').ToArray());
                Assert.True(masks.Add(mask),kind.ToString());
            }
        }

        [TestCase("ShortSword",MyceliumKind.Bloodroot)]
        [TestCase("Greatsword",MyceliumKind.FairyRing)]
        [TestCase("TemperedLongSword",MyceliumKind.ChoirCrown)]
        [TestCase("Sporeblade",MyceliumKind.Sporefan)]
        public void TheGrowthFoldsAwayBeforeTheBladeEntersTheTarget(string id,MyceliumKind kind)
        {
            using var scope=new DensityLootTestScope();
            var blade=scope.Factory.CreateEntity(id);
            var original=ToolFieldGuide.ResolveMeleeWeapon(blade);
            if (id!="Sporeblade") Assert.True(MyceliumGraft.TryApply(blade,kind));
            var sword=ToolFieldGuide.ResolveMeleeWeapon(blade);
            Assert.AreEqual(kind,sword.Mycelium);
            Assert.AreEqual(original.Motion,sword.Motion);
            Assert.AreEqual(original.Duration,sword.Duration);
            Assert.AreEqual(original.Contact,sword.Contact);
            float load=.61f*sword.Contact;
            var bare=Render(sword,load,SpellFxMode.Off);
            var grown=Render(sword,load,SpellFxMode.Full);
            Assert.Greater(grown.Count(p=>p.a>0),bare.Count(p=>p.a>0));
            CollectionAssert.AreEqual(Render(sword,sword.Contact+.04f,SpellFxMode.Off),
                Render(sword,sword.Contact+.04f,SpellFxMode.Full));
        }
    }
}
