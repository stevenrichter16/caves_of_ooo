using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class SaintsLaceArtTests
    {
        DensityCombatFixture scene;
        GameObject grid;
        SaintsLaceArt art;
        SpellFxMode mode;
        float speed;
        Zone zone;
        Entity owner,attacker;
        Mesh Fans => grid.transform.Find("Saint's Lace • fans").GetComponent<MeshFilter>().sharedMesh;
        Mesh Stitches => grid.transform.Find("Saint's Lace • stitches").GetComponent<MeshFilter>().sharedMesh;

        [SetUp]
        public void Start()
        {
            mode=SpellFxSettings.Mode;
            speed=SpellFxSettings.AnimationSpeed;
            SpellFxSettings.Mode=SpellFxMode.Full;
            SpellFxSettings.AnimationSpeed=1;
            scene=new DensityCombatFixture();
            zone=scene.Zone;
            foreach (var c in zone.Cells) c.IsVisible=c.Explored=true;
            owner=scene.Target(10,10);
            attacker=scene.Actor(11,10);
            grid=new GameObject("Lace test");
            art=new SaintsLaceArt(grid.transform,null);
            art.Advance(zone,0);
            Assert.True(owner.ApplyEffect(new SaintsLaceEffect(),owner,zone));
        }

        [TearDown]
        public void Finish()
        {
            art?.Dispose();
            if (grid) Object.DestroyImmediate(grid);
            SpellFxSettings.Mode=mode;
            SpellFxSettings.AnimationSpeed=speed;
            scene?.Dispose();
        }

        [Test]
        public void GrowthAndSporesMoveBetweenTurnsButHolesNeedAQuietTurn()
        {
            int tick=WorldClock.CurrentTick;
            art.Advance(zone,.28f);
            int opening=Fans.vertexCount;
            Assert.Greater(opening,0);
            art.Advance(zone,1);
            int full=Fans.vertexCount;
            Assert.Greater(full,opening);
            var dust=Stitches.vertices;
            art.Advance(zone,.26f);
            CollectionAssert.AreNotEqual(dust,Stitches.vertices);
            Assert.AreEqual(tick,WorldClock.CurrentTick);
            CombatSystem.ApplyDamage(owner,3,attacker,zone);
            art.Advance(zone,.01f);
            art.Advance(zone,.14f);
            Assert.Greater(Stitches.vertexCount,dust.Length);
            art.Advance(zone,2);
            int torn=Fans.vertexCount;
            Assert.That(torn,Is.InRange(1,full-1));
            Assert.Less(Fans.vertices.Max(p=>p.x),11.8f);
            owner.FireEventAndRelease(GameEvent.New("EndTurn"));
            art.Advance(zone,4);
            Assert.AreEqual(torn,Fans.vertexCount);
            owner.FireEventAndRelease(GameEvent.New("EndTurn"));
            art.Advance(zone,.36f);
            Assert.That(Fans.vertexCount,Is.InRange(torn+1,full-1));
            art.Advance(zone,.9f);
            Assert.AreEqual(full,Fans.vertexCount);
            Assert.AreEqual(500,owner.GetStatValue("Hitpoints"));
        }

        [Test]
        public void ReopeningWithMissingFansDoesNotRecastOrRevealHiddenCells()
        {
            CombatSystem.ApplyDamage(owner,4,attacker,zone);
            art.Clear();
            art.Advance(zone,0);
            Assert.Less(Fans.vertices.Max(p=>p.x),11.8f);
            int restored=Fans.vertexCount;
            zone.GetEntityCell(owner).IsVisible=false;
            art.Advance(zone,.1f);
            Assert.Zero(Fans.vertexCount);
            Assert.Zero(Stitches.vertexCount);
            zone.GetEntityCell(owner).IsVisible=true;
            art.Advance(zone,.1f);
            Assert.AreEqual(restored,Fans.vertexCount);
            SpellFxSettings.Mode=SpellFxMode.Reduced;
            art.Advance(zone,.15f);
            Assert.That(Fans.vertexCount,Is.InRange(1,restored-1));
            SpellFxSettings.Mode=SpellFxMode.Off;
            art.Advance(zone,.1f);
            Assert.False(grid.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled));
            Assert.AreEqual(3,owner.GetEffect<SaintsLaceEffect>().Remaining);
        }

        [Test]
        public void FourBlowsInOneTurnShatterAllFansAndClearTheLastMotes()
        {
            art.Advance(zone,1.5f);
            for (int i=0; i<4; i++) CombatSystem.ApplyDamage(owner,1,attacker,zone);
            art.Advance(zone,.02f);
            art.Advance(zone,.2f);
            Assert.Greater(Stitches.vertexCount,0);
            art.Advance(zone,.75f);
            Assert.False(owner.HasEffect<SaintsLaceEffect>());
            Assert.Zero(Fans.vertexCount);
            Assert.Zero(Stitches.vertexCount);
        }
    }
}
