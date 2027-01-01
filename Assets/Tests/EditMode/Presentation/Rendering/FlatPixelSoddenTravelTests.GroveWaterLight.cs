using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Overworld.7.3.0", false)]
        [TestCase("Overworld.6.2.0", true)]
        public void GroveJadeCameraTracksOneMapStepEvenWhenTheFlightReverses(string place, bool side)
        {
            using var paint = SecondWalk(place);
            var foot = zone.Cells.Cast<Cell>().First(c => !c.IsFoundation && !c.BlocksMovement()
                && zone.UpperLayout.TryStair(c.X,c.Y,out var there)
                && (there.y == c.Y) == side && !zone.GetCell(there.x,there.y,WalkLevel.Upper).BlocksMovement());
            zone.UpperLayout.TryStair(foot.X,foot.Y,out var at);
            int dx = at.x - foot.X, dy = at.y - foot.Y;
            var player = Add("Player",foot.X,foot.Y);
            var actors = new GameObject("Stair traveler").AddComponent<AnimatedEntityRenderer>();
            try
            {
                var map = paint.Renderer.BgTilemap;
                map.GetComponentInParent<Grid>().cellSize = new Vector3(1,1.5f,1);
                actors.Init(null, map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                Assert.True(actors.ObserveFlatCell(zone,player,foot.X,foot.Y));
                Vector3 Offset() => actors.CameraOffset(zone,player);
                Vector3 step = new Vector3(dx, -1.5f * dy);
                Assert.True(MovementSystem.TryMove(player,zone,dx,dy));
                Assert.AreEqual(WalkLevel.Upper, zone.LevelOf(player));
                Assert.AreEqual(-step,Offset());
                actors.AdvancePresentation(.12f);
                Assert.Less((Offset()+step*.5f).magnitude,.0001f,"Only half the planar distance");
                Assert.AreEqual(Vector3.zero,actors.CameraOffset(new Zone("Elsewhere"),player));
                var displayed = step + Offset();
                Assert.True(MovementSystem.TryMove(player,zone,-dx,-dy));
                Assert.AreEqual(WalkLevel.Ground, zone.LevelOf(player));
                Assert.Less((Offset()-displayed).magnitude,.0001f,"No discontinuity on interruption");
                actors.AdvancePresentation(.12f);
                Assert.Less((Offset()-displayed*.5f).magnitude,.0001f);
                actors.AdvancePresentation(.2f);
                Assert.AreEqual(Vector3.zero, Offset());
                Assert.True(MovementSystem.TryMove(player,zone,dx,dy));
                actors.AdvancePresentation(.06f);
                Assert.Greater(Offset().magnitude,0);
                actors.ClearViews();
                Assert.AreEqual(Vector3.zero, Offset());
            }
            finally { Object.DestroyImmediate(actors.gameObject); }
        }

        [TestCase("Player",0)]
        [TestCase("Shambler",2)]
        [TestCase("PetDog",1)]
        public void GroveJadeWaterFollowsEachFootAndOutlivesTheWake(string blueprint, int build)
        {
            using var paint = SecondWalk("Overworld.7.3.0");
            const int x=32, y=18;
            var walker=Add(blueprint,x,y);
            var map=paint.Renderer.BgTilemap;
            map.GetComponentInParent<Grid>().cellSize=new Vector3(1,1.5f,1);
            var ground=map.gameObject.AddComponent<TilemapRenderer>();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            // The EditMode tile fixture is intentionally inactive. A wader
            // needs a live, visible body just as in the standalone player.
            var actors=new GameObject("Wader").AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init(null,map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                actors.WorkTerrain=env;
                actors.TileActorMoved=env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                var pool=ground.sharedMaterial;
                int row=(Zone.Height-1-y)*24+1;
                var now=Mathf.Floor(Time.unscaledTime*24)/24;
                Vector4[] ReadFeet()
                {
                    env.GroveWaterShadows(zone,actors,now,false);
                    return pool.GetVectorArray("_Waders").Take((int)pool.GetFloat("_WaderCount"))
                        .Where(f => f.y == row && f.x >= x*16+8 && f.x <= x*16+24).ToArray();
                }
                var first=ReadFeet().Single();
                Assert.AreEqual(build,first.w);
                Assert.AreEqual(x*16+8,first.x);
                Assert.True(MovementSystem.TryMove(walker,zone,1,0));
                paint.Step();
                Assert.AreEqual(first,ReadFeet().Single(),"Never teleport to the logical destination");
                actors.AdvancePresentation(.066f);
                Write(env,"_walkClock",.066f);
                var mid=ReadFeet().Single();
                Assert.That(mid.x, Is.GreaterThan(first.x).And.LessThan(first.x+16));
                actors.AdvancePresentation(.2f);
                Write(env,"_walkClock",.266f);
                long writes=EnvironmentSpriteRenderer.Perf.TilemapWrites;
                var last=ReadFeet().Single();
                Assert.AreEqual(first.x+16,last.x);
                Assert.Greater(pool.GetFloat("_StepCount"),0,"Foot plants between samples of the sky");
                env.WindFrame(now+2);
                Assert.Zero(pool.GetFloat("_StepCount"));
                Assert.AreEqual(last,ReadFeet().Single());
                Assert.AreEqual(writes,EnvironmentSpriteRenderer.Perf.TilemapWrites);
                var here=zone.GetEntityCell(walker);
                here.IsVisible=false;
                Assert.IsEmpty(ReadFeet(),"A hidden foot cannot keep a live patch on visible water");
                here.IsVisible=true;
                Assert.AreEqual(last,ReadFeet().Single());
                zone.TileState.AddCold(x+1,y,5);
                paint.Dirty(x+1,y);
                paint.Step();
                Assert.IsEmpty(ReadFeet(),"Frozen water cannot carry a moving silhouette");
                env.HideWind();
                Assert.Zero(pool.GetFloat("_WaderCount"));
            }
            finally { Object.DestroyImmediate(actors.gameObject); }
        }

        [Test]
        public void GroveJadeOnlyOpensTheFarPlanksForAVisibleLowerFoot()
        {
            using var paint = SecondWalk("Overworld.7.3.0");
            var map = paint.Renderer.BgTilemap;
            map.GetComponentInParent<Grid>().cellSize = new Vector3(1,1.5f,1);
            map.gameObject.AddComponent<TilemapRenderer>();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var walker = Add("Player",23,8);
            var actors = new GameObject("Behind the planks").AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init(null,map);
                actors.SetFlatPixelMode(true);
                actors.SetZone(zone);
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                var boards = (Material)Read(env,"groveBank");
                Vector2 AtWater()
                {
                    env.GroveWaterShadows(zone,actors,0,true);
                    env.FocusGrove(zone,walker,actors);
                    var feet = boards.GetVector("_Feet");
                    return new Vector2(feet.z,feet.w);
                }
                var water = new Vector2(23*16+8,(Zone.Height-1-8)*24);
                Assert.AreEqual(water,AtWater());
                var near = zone.GetCell(23,9);
                near.IsVisible = false;
                Assert.AreEqual(Vector2.zero,AtWater());
                near.IsVisible = true;
                Assert.AreEqual(water,AtWater());
                var higher = zone.GetCell(23,9,WalkLevel.Upper);
                higher.IsVisible = false;
                Assert.AreEqual(Vector2.zero,AtWater());
                higher.IsVisible = true;
                Assert.AreEqual(water,AtWater());
                Assert.True(zone.RemoveEntity(walker));
                Assert.AreEqual(Vector2.zero,AtWater());
                Assert.True(zone.AddEntity(walker,23,9,WalkLevel.Upper));
                paint.Dirty(23,8);
                paint.Dirty(23,9);
                paint.Step();
                Assert.AreEqual(Vector2.zero,AtWater());
            }
            finally { Object.DestroyImmediate(actors.gameObject); }
        }

        [TestCase("Overworld.7.3.0")]
        [TestCase("Overworld.6.2.0")]
        [TestCase("Overworld.3.9.0")]
        public void GroveRaisedTurfAndBridgeFollowOneSkyThroughPauseAndRelighting(string id)
        {
            using var paint = SecondWalk(id);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            var layer = paint.Renderer.transform.Find("Passing sky").GetComponent<SpriteRenderer>();
            var sky = layer.sharedMaterial;
            var bank = env.GroveMasonry(zone);
            Assert.IsNotNull(bank);
            Assert.IsNull(env.DesertMasonry(zone));
            Assert.IsNull(env.GroveMasonry(null));
            void SameLight()
            {
                Assert.AreSame(layer.sprite.texture, bank.GetTexture("_Exposure"));
                Assert.AreSame(sky.GetTexture("_Grain"), bank.GetTexture("_Grain"));
                Assert.AreSame(sky.GetTexture("_GroveDepth"), bank.GetTexture("_GroveDepth"));
                Assert.AreSame(env.GroveProfiles, sky.GetTexture("_TreeProfiles"));
                Assert.AreSame(env.GroveProfiles, bank.GetTexture("_TreeProfiles"));
                Assert.AreEqual(env.WindAt(sky.GetFloat("_Seconds")), sky.GetVector("_TreeWind"));
                Assert.AreEqual(sky.GetVector("_TreeWind"), bank.GetVector("_TreeWind"));
                Assert.AreEqual(sky.GetFloat("_Seconds"), bank.GetFloat("_Seconds"));
                Assert.AreSame(env.GroveFloor.Roof, bank.GetTexture("_GroveRoof"));
                Assert.AreEqual(env.GroveFloor.Clearing, bank.GetVector("_GroveRoom"));
                Assert.AreEqual(sky.GetVector("_GroveDrift"), bank.GetVector("_GroveDrift"));
                Assert.AreEqual(sky.GetVector("_GroveLight"), bank.GetVector("_GroveLight"));
            }
            air.Present(zone, 610, 3.25, true);
            SameLight();
            var depth = bank.GetTexture("_GroveDepth");
            var version = depth.updateCount;
            var light = bank.GetVector("_GroveLight");
            air.Present(zone, 610, 4.25, false);
            SameLight();
            Assert.AreNotEqual(light.w, bank.GetVector("_GroveLight").w);
            Assert.AreEqual(version, depth.updateCount);
            air.Suspend();
            Assert.AreEqual(Vector4.zero, bank.GetVector("_GroveRoom"));
            air.Present(zone, 9010, 5.25, true);
            SameLight();
            Assert.AreEqual(1, bank.GetVector("_GroveLight").x);
        }

        [Test]
        public void GroveJadeOnlyTheWetSpeakerCastsAndTheUpperSpeakerSharesTheSky()
        {
            using var paint=SecondWalk("Overworld.7.3.0");
            var ground=paint.Renderer.BgTilemap.gameObject.AddComponent<TilemapRenderer>();
            var env=paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var seats=zone.GetReadOnlyEntities().Where(e=>e.BlueprintName=="ChoirTendril")
                .Select(e=>zone.GetEntityCell(e)).ToArray();
            var wet=seats.Single(c=>c.Level==WalkLevel.Ground);
            var high=seats.Single(c=>c.Level==WalkLevel.Upper);
            paint.Step();
            var pool=ground.sharedMaterial;
            var deck=env.GroveDeckLight;
            Assert.True(deck && deck.IsKeywordEnabled("COO_GROVE_DECK"));
            Assert.AreSame(env.GroveFloor.Roof,deck.GetTexture("_GroveRoof"));
            var tags=(Color32[])Read(env,"windArt");
            Assert.AreEqual(27,tags[(Zone.Height-1-high.Y)*Zone.Width+high.X].a);
            int Singers() => pool.GetVectorArray("_Waders").Take((int)pool.GetFloat("_WaderCount")).Count(v=>v.w==3);
            Assert.AreEqual(1,Singers());
            wet.IsVisible=false;
            paint.Dirty(wet.X,wet.Y);
            paint.Step();
            Assert.Zero(Singers());
            wet.IsVisible=true;
            paint.Dirty(wet.X,wet.Y);
            paint.Step();
            Assert.AreEqual(1,Singers());
            Assert.True(zone.RemoveEntity(wet.GetTopVisibleObject()));
            paint.Dirty(wet.X,wet.Y);
            paint.Step();
            Assert.Zero(Singers());
            ((RegionalAtmosphere)Read(paint.Renderer,"_atmosphere")).Suspend();
            Assert.False(deck.IsKeywordEnabled("COO_GROVE_DECK"));
            Assert.Zero(pool.GetFloat("_WaderCount"));
        }
    }
}
