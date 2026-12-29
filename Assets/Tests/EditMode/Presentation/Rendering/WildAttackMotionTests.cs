using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class WildAttackMotionTests
    {
        DensityCombatFixture fixture;
        FlatThreatCueLayer layer;
        Zone zone;
        bool visible;

        [SetUp]
        public void Setup()
        {
            fixture = new DensityCombatFixture();
            zone = fixture.Zone;
            for (int y = 7; y <= 13; y++)
            for (int x = 7; x <= 17; x++)
                zone.GetCell(x,y).Explored = zone.GetCell(x,y).IsVisible = true;
            visible = true;
            layer = new GameObject("Threat test").AddComponent<FlatThreatCueLayer>();
            layer.Init(null,()=>zone,()=>visible);
        }

        [TearDown]
        public void TearDown()
        {
            if (layer)
            {
                // This scene never entered Play Mode, so explicitly unbind.
                layer.Dispose();
                Object.DestroyImmediate(layer.gameObject);
            }
            fixture?.Dispose();
        }

        Entity Predator(string name, int x)
        {
            var owner = fixture.Factory.CreateEntity(name);
            owner.ID = "predator-" + name;
            Assert.True(zone.AddEntity(owner,x,10));
            owner.GetPart<BrainPart>().CurrentZone = zone;
            return owner;
        }

        Mesh Details()
        {
            var filter = layer.GetComponentInChildren<MeshFilter>();
            Assert.NotNull(filter);
            return filter.sharedMesh;
        }

        [TestCase("SkySari",true)]
        [TestCase("OldSkySari",false)]
        public void WingsMoveBetweenTurnsAndOnlyTheActualDiveClosesTheShadow(string name, bool flee)
        {
            var bird = Predator(name,10);
            var player = fixture.Target(14,10);
            var stoop = bird.GetPart<StoopPart>();
            var rng = new System.Random(321);
            Assert.True(stoop.TryAct(player,zone,rng,true));
            var mark = zone.GetCell(14,10);
            layer.Present(.05,true);
            Assert.AreEqual(1,layer.ShownCount);
            var shadow = layer.GetComponentInChildren<SpriteRenderer>();
            var angle = shadow.transform.localRotation;
            float opacity = shadow.color.a;
            layer.Present(.25,false);
            Assert.AreNotEqual(angle,shadow.transform.localRotation);
            Assert.AreEqual(2,stoop.Countdown);
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(.3,false);
            Assert.Greater(shadow.color.a,opacity);
            mark.IsVisible = false;
            layer.Present(.4,false);
            Assert.Zero(layer.ShownCount);
            Assert.False(FlatThreatCueLayer.HasPoses);
            mark.IsVisible = true;
            if (flee) layer.Present(.45,false);
            if (flee) Assert.True(zone.MoveEntity(player,16,10));
            Assert.True(stoop.AdvancePending(zone,rng));
            var now = Time.unscaledTimeAsDouble;
            if (flee)
            {
                // The landing is already committed. The first image should
                // still be at the previously visible hover, ahead of the arc.
                layer.Present(now,true);
                var landing = zone.GetEntityCell(bird);
                Assert.True(FlatThreatCueLayer.TryPose(bird,landing,out var start));
                Assert.AreEqual(10,landing.X+start.m03,.35);
            }
            layer.Present(now+.145,true);
            Assert.Zero(layer.ShownCount);
            Assert.True(FlatThreatCueLayer.TryPose(bird,zone.GetEntityCell(bird),out var pose));
            Assert.AreNotEqual(Matrix4x4.identity,pose);
            Assert.Greater(Details().vertexCount,0);
            layer.Present(now+.65,false);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.False(layer.GetComponentInChildren<MeshRenderer>().enabled);
        }

        [Test]
        public void CoilsTightenAtTheSqueezeAndDisappearOnSeparation()
        {
            var holder = Predator("CanopyStrangler",12);
            var target = fixture.Target(13,10);
            var hold = new GrappledEffect(holder,4);
            Assert.True(target.ApplyEffect(hold,holder,zone));
            hold.OnTurnStart(target);
            int hp = target.GetStatValue("Hitpoints");
            var now = Time.unscaledTimeAsDouble;
            layer.Present(now+.13,true);
            var wrapped = Details().vertices;
            Assert.Greater(wrapped.Length,0);
            layer.Present(now+.75,false);
            CollectionAssert.AreNotEqual(wrapped,Details().vertices);
            Assert.AreEqual(hp,target.GetStatValue("Hitpoints"),"Visual tightening never repeats damage.");
            zone.GetEntityCell(target).IsVisible = false;
            layer.Present(now+.85,false);
            Assert.False(layer.GetComponentInChildren<MeshRenderer>().enabled);
            zone.GetEntityCell(target).IsVisible = true;
            layer.Present(now+.95,false);
            Assert.True(layer.GetComponentInChildren<MeshRenderer>().enabled);
            Assert.True(zone.MoveEntity(holder,8,10));
            layer.Present(now+1.1,false);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.False(layer.GetComponentInChildren<MeshRenderer>().enabled);
        }

        [TestCase("Riverwarden")]
        [TestCase("OldRiverwarden")]
        public void AHaulIntoWaterKicksUpSprayAndEachDrowningCanRenewIt(string name)
        {
            var holder = Predator(name,12);
            var target = fixture.Target(13,10);
            var grip = holder.GetPart<GrapplePart>();
            Assert.True(target.ApplyEffect(new GrappledEffect(holder,0),holder,zone));
            var pool = new Entity { ID = "pool" };
            pool.SetTag("Terrain");
            pool.AddPart(new LiquidPoolPart { LiquidId = "water", Volume = 20 });
            Assert.True(zone.AddEntity(pool,14,10));
            var rng = new System.Random(11);
            Assert.True(grip.TryAct(target,zone,rng,true));
            var now = Time.unscaledTimeAsDouble;
            layer.Present(now+.12,true);
            int splash = Details().vertexCount;
            layer.Present(now+.7,true);
            int jaw = Details().vertexCount;
            Assert.Greater(splash,jaw);
            Assert.Greater(jaw,0);
            Assert.False(grip.TryAct(target,zone,rng,true));
            layer.Present(Time.unscaledTimeAsDouble+.12,true);
            Assert.Greater(Details().vertexCount,jaw);
            visible = false;
            layer.Sync(true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.False(layer.GetComponentInChildren<MeshRenderer>().enabled);
        }
    }
}
