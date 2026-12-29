using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class SharedWoundArtTests
    {
        DensityCombatFixture scene;
        Zone zone;
        Entity root, west, east, caster;
        SharedWoundArt art;
        GameObject grid;
        SpellFxMode mode;
        float speed;

        [SetUp]
        public void Bind()
        {
            mode=SpellFxSettings.Mode;
            speed=SpellFxSettings.AnimationSpeed;
            SpellFxSettings.Mode=SpellFxMode.Full;
            SpellFxSettings.AnimationSpeed=1;
            scene = new DensityCombatFixture();
            zone = scene.Zone;
            foreach (var c in zone.Cells) c.IsVisible=c.Explored=true;
            caster = scene.Target(8,10);
            west = scene.Actor(9,10);
            root = scene.Actor(11,10);
            east = scene.Actor(14,11);
            grid = new GameObject("Shared wound test");
            art = new SharedWoundArt(grid.transform,null);
            art.Advance(zone,0);
            Assert.True(SharedWoundEffect.TryLink(caster,root,zone));
        }

        Mesh Layer(string name) => grid.transform.Find("Shared Wound • "+name).GetComponent<MeshFilter>().sharedMesh;

        [TearDown]
        public void Dispose()
        {
            art?.Dispose();
            SpellFxSettings.Mode=mode;
            SpellFxSettings.AnimationSpeed=speed;
            if (grid) Object.DestroyImmediate(grid);
            scene.Dispose();
        }

        [Test]
        public void SeedBranchesAndBreathesWhileWorldTimeStandsStill()
        {
            int tick=WorldClock.CurrentTick;
            art.Advance(zone,.12f);
            var roots=Layer("mycelium");
            var spores=Layer("spores");
            Assert.Zero(roots.vertexCount);
            Assert.Greater(spores.vertexCount,0);
            art.Advance(zone,.42f);
            int partial=roots.vertexCount;
            Assert.Greater(partial,0);
            art.Advance(zone,1.15f);
            Assert.Greater(roots.vertexCount,partial);
            var drift=spores.vertices;
            var vein=roots.colors32;
            art.Advance(zone,.21f);
            CollectionAssert.AreNotEqual(drift,spores.vertices);
            CollectionAssert.AreNotEqual(vein,roots.colors32);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
        }

        [Test]
        public void PulseReachesAnchorBeforeOppositeLeafAndNeverRepeatsDamage()
        {
            art.Advance(zone,1.7f);
            CombatSystem.ApplyDamage(west,20,caster,zone);
            var center=zone.GetEntityCell(root);
            var far=zone.GetEntityCell(east);
            Assert.True(art.Pending(root,center));
            Assert.True(art.Pending(east,far));
            art.Advance(zone,.04f);
            art.Advance(zone,.11f);
            Assert.True(Layer("mycelium").colors32.Any(c=>c.r>218 && c.g<40 && c.b<70));
            art.Advance(zone,.21f);
            Assert.False(art.Pending(root,center));
            Assert.True(art.Recoil(root,center,out var pose));
            Assert.AreNotEqual(Matrix4x4.identity,pose);
            Assert.True(art.Pending(east,far));
            // The two spokes span 32 and ~54 native pixels, about 0.69 s total.
            art.Advance(zone,.42f);
            Assert.False(art.Pending(east,far));
            Assert.True(art.Recoil(east,far,out _));
            art.Advance(zone,1);
            Assert.False(art.Reacting);
            Assert.AreEqual(494,east.GetStatValue("Hitpoints"));
            Assert.AreEqual(494,root.GetStatValue("Hitpoints"));
        }

        [Test]
        public void ReducedKeepsTheLinksAndOffReleasesTheReadouts()
        {
            art.Advance(zone,1.8f);
            int full=Layer("mycelium").vertexCount;
            SpellFxSettings.Mode=SpellFxMode.Reduced;
            art.Advance(zone,.1f);
            Assert.That(Layer("mycelium").vertexCount,Is.InRange(1,full-1));
            CombatSystem.ApplyDamage(west,20,caster,zone);
            Assert.True(art.Reacting);
            SpellFxSettings.Mode=SpellFxMode.Off;
            art.Advance(zone,.1f);
            Assert.False(art.Reacting);
            Assert.False(grid.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled));
            Assert.True(east.HasEffect<SharedWoundEffect>());
        }

        [Test]
        public void LostSightClipsTheRootsAndASeveredLinkWithers()
        {
            art.Advance(zone,1.6f);
            var roots=Layer("mycelium");
            zone.GetEntityCell(east).IsVisible=false;
            art.Advance(zone,.08f);
            Assert.Greater(roots.vertexCount,0);
            Assert.Less(roots.vertices.Max(v=>v.x),13);
            root.RemoveEffect<SharedWoundEffect>();
            art.Advance(zone,.08f);
            Assert.Greater(roots.vertexCount,0);
            art.Advance(zone,.9f);
            Assert.Zero(roots.vertexCount);
            Assert.Zero(Layer("spores").vertexCount);
        }
    }
}
