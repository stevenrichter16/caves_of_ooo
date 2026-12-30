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
            owner.ID = "predator-" + name + "-" + x;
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
            if (name == "OldSkySari")
                Assert.AreEqual(-1,FlatThreatCueLayer.Wing(bird,zone.GetEntityCell(bird),out _));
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
            if (name == "OldSkySari")
                Assert.AreEqual(-1,FlatThreatCueLayer.Wing(bird,zone.GetEntityCell(bird),out _));
            Assert.Greater(Details().vertexCount,0);
            layer.Present(now+.65,false);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.False(layer.GetComponentInChildren<MeshRenderer>().enabled);
        }

        // Resolve a real committed strike. A ten on the penetration die would
        // reroll indefinitely, so use the same nine as UpperBestiaryTests.
        sealed class DiveRolls : System.Random
        {
            public bool Miss;
            public override int Next(int maxValue) => maxValue - 1;
            public override int Next(int minValue, int maxValue) =>
                Miss && maxValue == 21 ? 1 : maxValue == 11 ? 9 : maxValue - 1;
        }

        // The original tile owns the entire bird, including its talons. Check
        // native translation in screen pixels, with positive Y toward the feet.
        static Vector2 WingOffset(Entity bird, Cell owner, int side, int expected = -1)
        {
            int cel = FlatThreatCueLayer.Wing(bird,owner,out int facing);
            if (expected < 0) Assert.That(cel,Is.InRange(0,1),"Hover");
            else Assert.AreEqual(expected,cel);
            Assert.AreEqual(side,facing);
            Assert.True(FlatThreatCueLayer.TryPose(bird,owner,out var pose));
            var pixels = new Vector2(Mathf.Round(pose.m03*16),-Mathf.Round(pose.m13*16));
            Assert.AreEqual(Matrix4x4.Translate(new Vector3(pixels.x,-pixels.y,0)/16),pose,
                "Use the native drawing without stretching or rotating its feet");
            Assert.AreEqual(Time.frameCount,FlatThreatCueLayer.FlightFrame);
            return pixels;
        }

        [TestCase(-3, 0,false,false,EntityVisualFacing.East)]
        [TestCase( 3, 0,false,false,EntityVisualFacing.West)]
        [TestCase( 0,-2,false,false,EntityVisualFacing.South)]
        [TestCase( 0, 3,false,false,EntityVisualFacing.South)]
        [TestCase( 0,-2,false,false,EntityVisualFacing.West)]
        [TestCase( 0, 3,false,false,EntityVisualFacing.West)]
        [TestCase(-3, 0,true, false,EntityVisualFacing.East)]
        [TestCase( 3, 0,false,true, EntityVisualFacing.West)]
        public void FinalWarningApproachesAndResolutionReachesOnlyThePaidMark(int dx, int dy,
            bool miss, bool dodge, EntityVisualFacing heading)
        {
            var bird = Predator("SkySari",12);
            var origin = zone.GetEntityCell(bird);
            var player = fixture.Target(12+dx,10+dy);
            var mark = zone.GetEntityCell(player);
            var stoop = bird.GetPart<StoopPart>();
            var rng = new DiveRolls { Miss = miss };
            bird.GetPart<RenderPart>().VisualFacing = heading;
            int side = dx < 0 || dx == 0 && heading == EntityVisualFacing.West ? -1 : 1;
            Assert.True(stoop.TryAct(player,zone,rng,true));
            layer.Present(.05,true);
            Assert.Zero(WingOffset(bird,origin,side).x);
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(.1,true);
            layer.Present(.21,true);
            WingOffset(bird,origin,side,2);
            layer.Present(.36,true);
            var crest = WingOffset(bird,origin,side) - new Vector2(16*dx,24*dy);
            Assert.AreEqual(-6*side,crest.x);
            Assert.That(crest.y,Is.InRange(-26f,-24f));
            Assert.AreEqual(1,layer.ShownCount);
            Assert.Greater(Details().vertexCount,0,"The ground shadow still identifies the source");
            Assert.AreSame(origin,zone.GetEntityCell(bird));
            Assert.AreEqual(1,stoop.Countdown);
            int hp = player.GetStatValue("Hitpoints");
            if (dodge) Assert.True(zone.MoveEntity(player,16,10));
            Assert.True(stoop.AdvancePending(zone,rng));
            var now = Time.unscaledTimeAsDouble;
            var landing = zone.GetEntityCell(bird);
            bool hit = !miss && !dodge;
            int after = player.GetStatValue("Hitpoints");
            if (hit) Assert.Less(after,hp);
            else Assert.AreEqual(hp,after);
            if (miss)
            {
                // Noise from another attack in the same frame cannot upgrade a miss.
                var other = Predator("OldSkySari",16);
                EntityVisualHooks.EmitDamage(player,other,zone,3,false);
                EntityVisualHooks.EmitDamage(other,bird,zone,3,false);
                EntityVisualHooks.EmitDamage(player,bird,zone,0,false);
            }
            layer.Present(now,true);
            Assert.Zero(layer.ShownCount);
            Assert.AreEqual(-1,FlatThreatCueLayer.Wing(bird,origin,out _));
            var contact = WingOffset(bird,landing,side,dodge ? 6 : hit ? 3 : 4);
            contact += new Vector2(16*(landing.X-mark.X),24*(landing.Y-mark.Y));
            Assert.AreEqual(dodge ? 0 : -4*side,contact.x,"Keep the launch side even after crossing the mark");
            Assert.AreEqual(hit ? -14 : dodge ? 0 : -21,contact.y,
                "Distinguish the hood, bare ground and an occupied miss");
            layer.Present(now+.12,true);
            WingOffset(bird,landing,side,dodge ? 7 : 1);
            layer.Present(now+.32,true);
            WingOffset(bird,landing,side,dodge ? 9 : 5);
            layer.Present(now+.41,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.AreEqual(-1,FlatThreatCueLayer.Wing(bird,landing,out _));
            var pending = typeof(FlatThreatCueLayer).GetField("actions",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsEmpty((System.Collections.IList)pending.GetValue(layer),
                "A visible return to rest must release the flight record in that same sample");
            Assert.AreSame(landing,zone.GetEntityCell(bird));
            Assert.AreEqual(after,player.GetStatValue("Hitpoints"));
        }

        [TestCase(-1,-1)] [TestCase(0,-1)] [TestCase(1,-1)]
        [TestCase(-1, 0)]                  [TestCase(1, 0)]
        [TestCase(-1, 1)] [TestCase(0, 1)] [TestCase(1, 1)]
        public void EmptyStoopClearsTheQuarryAndTwoNeighbors(int dx, int dy)
        {
            var bird = Predator("SkySari",10);
            var player = fixture.Target(14,10);
            var mark = zone.GetEntityCell(player);
            var stoop = bird.GetPart<StoopPart>();
            var rng = new DiveRolls();
            Assert.True(stoop.TryAct(player,zone,rng,true));
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(.1,true);
            layer.Present(.35,true);
            int hp = player.GetStatValue("Hitpoints");
            Assert.True(zone.MoveEntity(player,14+dx,10+dy));
            var first = fixture.Factory.CreateEntity("SariSnake");
            var other = fixture.Factory.CreateEntity("SariSnake");
            first.ID = "near-snake";
            other.ID = "second-snake";
            // Close both flanks on the west step. On north the bird must
            // cross the clear west tile before rising to the northwest.
            bool west = dx == -1 && dy == 0;
            Assert.True(zone.AddEntity(first,west ? 14 : 15,dx == 1 && dy == -1 ? 10 : 9));
            Assert.True(zone.AddEntity(other,dx == 1 && dy == 1 ? 14 : 15,11));
            Assert.True(stoop.AdvancePending(zone,rng));
            var now = Time.unscaledTimeAsDouble;
            var landing = zone.GetEntityCell(bird);
            Assert.AreEqual(hp,player.GetStatValue("Hitpoints"));
            Assert.AreNotSame(mark,landing);
            var neighbors = new[] { player, first, other };
            foreach (var neighbor in neighbors)
                Assert.AreSame(neighbor,zone.GetEntityCell(neighbor).GetTopVisibleObject());
            for (int ms = 0; ms < 380; ms += 5)
            {
                layer.Present(now + ms/1000.0,true);
                int cel = ms < 94 ? 6 : ms < 176 ? 7 : ms < 297 ? 8 : 9;
                var p = WingOffset(bird,landing,1,cel);
                foreach (var neighbor in neighbors)
                {
                    var cell = zone.GetEntityCell(neighbor);
                    float x = p.x + (landing.X-cell.X)*16;
                    float y = p.y + (landing.Y-cell.Y)*24;
                    // The 12 by 18 ink envelope must leave a background
                    // pixel even against a completely opaque neighboring tile.
                    Assert.True(Mathf.Abs(x) >= 15 || Mathf.Abs(y) >= 23,
                        $"Crowded pose {cel} at {ms} ms versus {neighbor.ID}");
                }
            }
            layer.Present(now+.40,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.AreSame(landing,zone.GetEntityCell(bird));
            Assert.AreEqual(hp,player.GetStatValue("Hitpoints"));
        }

        [Test]
        public void EmptyStoopEndsIfAnotherAnimalTakesTheMark()
        {
            var bird = Predator("SkySari",13);
            var mark = zone.GetCell(14,10);
            WildAttackHooks.Emit(bird,mark,WildAttack.Miss);
            var now = Time.unscaledTimeAsDouble;
            layer.Present(now,true);
            WingOffset(bird,zone.GetEntityCell(bird),1,6);
            var replacement = Predator("SariSnake",14);
            layer.Present(now+.035,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.True(zone.RemoveEntity(replacement));
            layer.Present(now+.10,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TalonsMayCloseOverAFallenQuarryButNeverOverItsReplacement(bool lethal)
        {
            var bird = Predator("SkySari",13);
            var player = fixture.Target(14);
            var mark = zone.GetEntityCell(player);
            // Isolate the renderer callback sequence from player death handling.
            bird.GetPart<StoopPart>().Quarry = player;
            WildAttackHooks.Emit(bird,mark,WildAttack.Dive);
            EntityVisualHooks.EmitDamage(player,bird,zone,lethal ? 500 : 1,lethal);
            var now = Time.unscaledTimeAsDouble;
            layer.Present(now,true);
            WingOffset(bird,zone.GetEntityCell(bird),1,3);
            if (lethal)
            {
                Assert.True(zone.RemoveEntity(player));
                layer.Present(now+.025,true);
                WingOffset(bird,zone.GetEntityCell(bird),1,3);
            }
            else Assert.True(zone.MoveEntity(player,16,10));
            var replacement = Predator("OldSkySari",14);
            layer.Present(now+.045,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.True(zone.RemoveEntity(replacement));
            layer.Present(now+.075,true);
            Assert.False(FlatThreatCueLayer.HasPoses,"The canceled attack cannot resume");
        }

        [TestCase(12,10)] // Between the source and the shadow.
        [TestCase(14, 9)] // The crest one row above the shadow.
        public void ApproachStopsAtHiddenGroundAndRestartsAtTheSource(int x, int y)
        {
            var bird = Predator("SkySari",10);
            var origin = zone.GetEntityCell(bird);
            var stoop = bird.GetPart<StoopPart>();
            var rng = new DiveRolls();
            Assert.True(stoop.TryAct(fixture.Target(14),zone,rng,true));
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(.1,true);
            layer.Present(.35,true);
            Assert.Greater(WingOffset(bird,origin,1).x,48);
            zone.GetCell(x,y).IsVisible = false;
            layer.Present(.41,true);
            Assert.AreEqual(1,layer.ShownCount,"The visible ground mark remains dangerous");
            Assert.Zero(WingOffset(bird,origin,1).x);
            zone.GetCell(x,y).IsVisible = true;
            layer.Present(.7,true);
            Assert.Zero(WingOffset(bird,origin,1).x);
            layer.Present(.96,true);
            Assert.Greater(WingOffset(bird,origin,1).x,48);
            Assert.AreEqual(1,stoop.Countdown);
        }

        [Test]
        public void OneVisibleBirdCannotPreserveAnotherBirdsHiddenApproach()
        {
            var left = Predator("SkySari",9);
            var right = Predator("SkySari",15);
            var player = fixture.Target(12);
            var rng = new DiveRolls();
            foreach (var bird in new[] { left, right })
            {
                var stoop = bird.GetPart<StoopPart>();
                Assert.True(stoop.TryAct(player,zone,rng,true));
                Assert.True(stoop.AdvancePending(zone,rng));
            }
            var a = zone.GetEntityCell(left);
            var b = zone.GetEntityCell(right);
            layer.Present(.1,true);
            layer.Present(.36,true);
            Assert.Greater(WingOffset(left,a,1).x,32);
            a.IsVisible = false;
            layer.Present(.44,true);
            Assert.AreEqual(-1,FlatThreatCueLayer.Wing(left,a,out _));
            Assert.Less(WingOffset(right,b,-1).x,-32);
            a.IsVisible = true;
            layer.Present(.6,true);
            Assert.Zero(WingOffset(left,a,1).x);
            Assert.Less(WingOffset(right,b,-1).x,-32);
            visible = false;
            layer.Present(.7,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.Zero(layer.ShownCount);
            visible = true;
            layer.Present(.8,true);
            Assert.Zero(WingOffset(right,b,-1).x);
        }

        [Test]
        public void CoverCancelsTheApproachAndPullsUpAtTheTrueSource()
        {
            var bird = Predator("SkySari",10);
            var player = fixture.Target(14);
            var origin = zone.GetEntityCell(bird);
            var stoop = bird.GetPart<StoopPart>();
            var rng = new DiveRolls();
            int hp = player.GetStatValue("Hitpoints");
            Assert.True(stoop.TryAct(player,zone,rng,true));
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(.1,true);
            layer.Present(.36,true);
            Assert.Greater(WingOffset(bird,origin,1).x,48);
            zone.GetEntityCell(player).IsInterior = true;
            layer.Present(.42,true);
            Assert.Zero(layer.ShownCount);
            Assert.False(FlatThreatCueLayer.HasPoses);
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(Time.unscaledTimeAsDouble+.2,true);
            Assert.AreEqual(new Vector2(0,-6),WingOffset(bird,origin,1,5));
            Assert.AreSame(origin,zone.GetEntityCell(bird));
            Assert.AreEqual(hp,player.GetStatValue("Hitpoints"));
        }

        [Test]
        public void AnInterruptedLateDodgeCannotReplayWhenSightReturns()
        {
            var bird = Predator("SkySari",10);
            var player = fixture.Target(14);
            var stoop = bird.GetPart<StoopPart>();
            var rng = new DiveRolls();
            Assert.True(stoop.TryAct(player,zone,rng,true));
            Assert.True(stoop.AdvancePending(zone,rng));
            layer.Present(.1,true);
            Assert.True(zone.MoveEntity(player,16,10));
            Assert.True(stoop.AdvancePending(zone,rng));
            var now = Time.unscaledTimeAsDouble;
            layer.Present(now+.02,true);
            WingOffset(bird,zone.GetEntityCell(bird),1,2);
            zone.GetCell(12,10).Explored = false;
            layer.Present(now+.06,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
            zone.GetCell(12,10).Explored = true;
            layer.Present(now+.15,true);
            Assert.False(FlatThreatCueLayer.HasPoses);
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
