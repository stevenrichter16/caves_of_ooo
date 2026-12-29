using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        [TestCase(MyceliumKind.Sporefan, "FernLung", "RunningStitch")]
        [TestCase(MyceliumKind.Bloodroot, "Taproot", "BriarSnare")]
        [TestCase(MyceliumKind.ChoirCrown, "Reliquary", "Bellwether")]
        [TestCase(MyceliumKind.FairyRing, "WidowsVeil", "PuffballLitter")]
        public void FruitingReadsLiveHostAndKillingHand(MyceliumKind kind,string biped,string beast)
        {
            using var f=new MeleeFixture();
            var sword=f.EquipWeapon("LongSword");
            Assert.True(MyceliumGraft.TryApply(sword,kind));
            var host=f.SpawnResident();
            FinalBloom Select(Entity e,Entity weapon) =>
                DeathArt.Fruiting(e,DeathArt.Choose(e,null,weapon,null),weapon,false,false);
            Assert.AreEqual(FinalBloom.None,Select(host,sword));
            Assert.True(host.ApplyEffect(new BloomedEffect()));
            Assert.AreEqual(biped,Select(host,sword).ToString());
            Assert.AreEqual(FinalBloom.None,Select(host,f.Factory.CreateEntity("ShortSword")));
            host.Properties["Anatomy"]="Quadruped";
            Assert.AreEqual(beast,Select(host,sword).ToString());
            Assert.True(host.RemoveEffect<BloomedEffect>());
            Assert.AreEqual(FinalBloom.None,Select(host,sword));
            Assert.AreEqual(biped,Select(f.Factory.CreateEntity("SporeShambler"),sword).ToString());
            var hound=f.Factory.CreateEntity("BloomedHound");
            Assert.AreEqual(beast,Select(hound,sword).ToString());
            foreach (var style in new[] { DeathStyle.Freeze,DeathStyle.Burn,DeathStyle.Dissolve,DeathStyle.Shock })
                Assert.AreEqual(FinalBloom.None,DeathArt.Fruiting(hound,style,sword,true,true));
        }

        [TestCase("FernLung")]
        [TestCase("BurialShroud")]
        [TestCase("Heartstrings")]
        public void FruitingFollowsTheKillingEventAndLeavesRealSpores(string expected)
        {
            using var f=new MeleeFixture();
            using var gas=new MortalGasScope();
            var sword=f.EquipWeapon("Sporeblade");
            bool viaLink=expected=="Heartstrings";
            var host=f.Factory.CreateEntity("BloomedWarden");
            host.SetTag("NoXP");
            host.GetStat("Hitpoints").BaseValue=1;
            int x=viaLink ? 11 : 9;
            Assert.True(f.Zone.AddEntity(host,x,9));
            f.Renderer.MarkCellDirty(x,9,"fruit");
            f.Frame();
            var hit=viaLink ? f.SpawnFoe(9,9) : host;
            f.Tick(.01f);
            if (viaLink) Assert.True(SharedWoundEffect.TryLink(f.Player,hit,f.Zone));
            if (expected=="BurialShroud") Assert.True(host.ApplyEffect(new SaintsLaceEffect(),host,f.Zone));
            f.Tick(1.12f);
            int tick=WorldClock.CurrentTick;
            var previous=SettlementRuntime.ActiveZone;
            try
            {
                SettlementRuntime.ActiveZone=f.Zone;
                EntityVisualHooks.EmitAttack(f.Player,hit,f.Zone);
                CombatSystem.ApplyDamageAndGetAmount(hit,new Damage(15),f.Player,f.Zone,strikingWeapon:sword);
            }
            finally { SettlementRuntime.ActiveZone=previous; }
            Assert.IsNull(f.Zone.GetEntityCell(host));
            Assert.AreEqual(1,f.Zone.GetReadOnlyEntitiesWithPart<GasPoolPart>().Count);
            var cell=f.Zone.GetCell(x,9);
            f.Tick(.06f);
            Assert.True(f.Actors.WaitingForVisibleContact(host,cell));
            Assert.Zero(GroundCount(f,"Blood pool"));
            if (viaLink)
            {
                f.Tick(.29f);
                Assert.True(f.Actors.WaitingForVisibleContact(host,cell));
            }
            for (int i=0;i<35;++i) f.Tick(.03f);
            Assert.NotNull(FallingBody(f));
            Assert.AreEqual("Falling body "+expected,FallingBody(f).sprite.texture.name);
            f.Tick(2.1f);
            Assert.Null(FallingBody(f));
            Assert.AreEqual(1,f.Zone.GetReadOnlyEntitiesWithPart<GasPoolPart>().Count);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [Test]
        public void FruitingPreservesOffAndDoesNotAdvanceTheOrdinaryShuffle()
        {
            using var f=new MeleeFixture();
            var mode=SpellFxSettings.Mode;
            try
            {
                SpellFxSettings.Mode=SpellFxMode.Off;
                var victim=f.Factory.CreateEntity("BloomedWarden");
                Assert.AreEqual(FinalBloom.None,DeathArt.Fruiting(victim,DeathStyle.BloomWarden,
                    f.Factory.CreateEntity("Sporeblade"),true,true));
            }
            finally { SpellFxSettings.Mode=mode; }
            var view=new GameObject("Reuse",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var source=DeathTestAnimal(1);
            try
            {
                using var art=new DeathArt(view);
                var choices=new DeathVariants(52);
                var plain=new DeathVariants(52);
                for (int n=0;n<6;n++)
                {
                    Assert.True(art.Prepare(source,false,DeathStyle.BloomWarden,1,0,choices:choices,bloom:FinalBloom.Taproot));
                    Assert.True(art.Prepare(source,false,DeathStyle.BloomWarden,1,0,choices:choices));
                    Assert.AreEqual(plain.Next(DeathStyle.BloomWarden),art.Variant);
                    Assert.AreEqual(1.66f,art.Duration);
                }
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(source.texture);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void FruitingHasTenDistinctSilhouettesAndPersistentPosesAtBothDensities()
        {
            var source=DeathTestAnimal(1);
            var twice=DeathTestAnimal(2);
            var view=new GameObject("Fruit",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            try
            {
                using var art=new DeathArt(view);
                var motions=new List<HashSet<int>>();
                var remains=new HashSet<string>();
                foreach (FinalBloom kind in System.Enum.GetValues(typeof(FinalBloom)))
                {
                    if (kind==FinalBloom.None) continue;
                    Assert.True(art.Prepare(source,true,DeathStyle.BloomHound,-1,0,bloom:kind));
                    var shape=DeathSilhouettes(art,view);
                    foreach (var other in motions) Assert.False(other.SetEquals(shape),kind.ToString());
                    motions.Add(shape);
                    string pose=art.RestingPixels();
                    Assert.NotNull(DeathArt.RestingFrame(pose),kind.ToString());
                    Assert.True(remains.Add(pose),kind.ToString());
                    Assert.True(art.Prepare(twice,true,DeathStyle.BloomHound,-1,0,bloom:kind));
                    Assert.True(shape.SetEquals(DeathSilhouettes(art,view)),kind.ToString());
                    Assert.AreEqual(pose,art.RestingPixels(),kind.ToString());
                }
                Assert.AreEqual(10,motions.Count);
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
                Object.DestroyImmediate(source.texture);
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(twice.texture);
                Object.DestroyImmediate(twice);
            }
        }
    }
}
