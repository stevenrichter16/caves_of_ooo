using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        sealed class SlipRolls : System.Random
        {
            internal int Rolls, Directions;
            public override int Next(int max)
            {
                if (max == 100) { Rolls++; return 0; }
                Assert.AreEqual(8,max);
                // East, south, west. A straight-line interpolation would
                // completely miss the two cells on the outside of the turn.
                return Directions++ switch { 0 => 0, 1 => 2, _ => 1 };
            }
        }

        [TestCase("Player","ice",false)]
        [TestCase("Player","oil",true)]
        [TestCase("PetDog","gel",false)]
        [TestCase("Shambler","pebble-sundew-dew",false)]
        [TestCase("Shambler","ice",true)]
        public void SlipMotionCatchesTheBodyOnceWithoutMovingItAgain(string name,string liquid,bool blocked)
        {
            for (int x=X-1; x<=X+1; x++) Add("Grass",x,Y);
            var actor = Add(name,X-1,Y);
            if (blocked) Add("PetDog",X+1,Y);
            using var paint = new Paint(world,zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors = paint.Renderer.gameObject.AddComponent<AnimatedEntityRenderer>();
            var prior = LiquidSlipSystem.TestRng;
            var rolls = new SlipRolls();
            try
            {
                actors.Init(null);
                actors.SetZone(zone);
                actors.SetFlatPixelMode(true);
                actors.WorkTerrain = env;
                actors.TileActorMoved = env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                zone.TileState.WriteCoating(X,Y,liquid,4);
                LiquidSlipSystem.TestRng = rolls;
                Assert.True(MovementSystem.TryMove(actor,zone,1,0));
                var landed = zone.GetEntityCell(actor);
                Assert.AreEqual(zone.GetCell(blocked ? X : X+1,Y),landed);
                int tick = WorldClock.CurrentTick, version = zone.EntityVersion;
                paint.Step();
                Transform body = actors.transform.Find("Visual_" + name + "/Body");
                Quaternion Turn(float age, float delta)
                {
                    actors.AdvancePresentation(delta);
                    Write(env,"_walkClock",age);
                    env.TileActorOffset(actor,landed,out var rotation,out _);
                    return body ? body.localRotation : rotation;
                }
                var bent = Turn(.15f,.15f);
                Assert.Greater(Quaternion.Angle(Quaternion.identity,bent),1f);
                Assert.AreEqual(Quaternion.identity,Turn(1,.85f));
                Assert.AreEqual(tick,WorldClock.CurrentTick);
                Assert.AreEqual(version,zone.EntityVersion);
                Assert.AreEqual(1,rolls.Rolls);
                Assert.AreEqual(1,rolls.Directions);
            }
            finally
            {
                LiquidSlipSystem.TestRng = prior;
                typeof(AnimatedEntityRenderer).GetMethod("OnDestroy",I).Invoke(actors,null);
            }
        }

        [Test]
        public void SlipMotionFollowsCornersAndCancelsOnLostVisibility()
        {
            var actor = Add("Player");
            zone.TileState.WriteCoating(X,Y,"ice",4);
            zone.TileState.WriteCoating(X+1,Y,"ice",4);
            zone.TileState.WriteCoating(X+1,Y+1,"ice",4);
            int count = 0;
            SlipTrail path = null;
            void Watch(Entity mover, SlipTrail trail) { if (actor == mover) { path = trail; count++; } }
            var prior = LiquidSlipSystem.TestRng;
            try
            {
                EntityVisualHooks.SlipCallback += Watch;
                LiquidSlipSystem.TestRng = new SlipRolls();
                Assert.True(LiquidSlipSystem.ResolveAfterMove(actor,zone,zone.GetEntityCell(actor)));
            }
            finally
            {
                EntityVisualHooks.SlipCallback -= Watch;
                LiquidSlipSystem.TestRng = prior;
            }
            Assert.AreEqual(1,count);
            Assert.AreEqual(3,path.Steps);
            Assert.AreEqual(zone.GetEntityCell(actor),path.End);
            var stride = new CellStride();
            stride.StartSlip(path,false,new Vector2(1,1.5f),Vector3.up*1.5f);
            stride.Offset(.117f);
            var lean = stride.Rotation;
            var corner = stride.Offset(.118f);
            Assert.AreEqual(1f,corner.x,.01f);
            Assert.AreEqual(1.5f,corner.y,.01f);
            stride.Offset(.119f);
            Assert.Less(Quaternion.Angle(lean,stride.Rotation),1f,"The shoulders should carry through a corner.");
            Assert.AreEqual(0,stride.Offset(.236f).y,.01f);
            Assert.AreEqual(Vector3.zero,stride.Offset(1f));
            Assert.False(stride.Active);
            stride.StartSlip(path,true,new Vector2(1,1.5f),Vector3.up*1.5f);
            path.Cells[1].IsVisible = false;
            Assert.AreEqual(Vector3.zero,stride.Offset(.1f));
            Assert.False(stride.Active);
        }
    }
}
