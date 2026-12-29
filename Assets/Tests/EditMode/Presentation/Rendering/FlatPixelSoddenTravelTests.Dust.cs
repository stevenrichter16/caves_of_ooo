using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed partial class FlatPixelSoddenTravelTests
    {
        [TestCase("Player", false)]
        [TestCase("PetDog", false)]
        [TestCase("Shambler", false)]
        [TestCase("Player", true)]
        [TestCase("PetDog", true)]
        [TestCase("Player", false, true)]
        [TestCase("PetDog", false, true)]
        [TestCase("Shambler", false, true)]
        [TestCase("Player", true, true)]
        public void DustStepsFollowRealWalkersAndSettleWhileTheClockWaits(string name, bool entering, bool sand = false)
        {
            zone = Attach(sand ? "Overworld.16.13.0" : "Overworld.11.3.0");
            int tick = sand ? 3010 : 3610;
            string floor = sand ? "Sand" : "RoadStone";
            Add(entering ? (sand ? "StoneFloor" : "Grass") : floor);
            Add(floor,X+1,Y);
            var walker = Add(name);
            using var paint = new Paint(world,zone);
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var actors = paint.Renderer.gameObject.AddComponent<AnimatedEntityRenderer>();
            try
            {
                actors.Init(null);
                actors.SetZone(zone);
                actors.SetFlatPixelMode(true);
                actors.WorkTerrain = env;
                actors.TileActorMoved = env.MoveTileActor;
                env.SetFlatActorObserver(actors.ObserveFlatCell);
                paint.Step();
                var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
                air.Present(zone,tick,1,true);
                var mesh = (Mesh)Read(Read(air,"pixels"),"mesh");
                int before = mesh.vertexCount;
                int foot = X+1;
                Assert.AreEqual(sand ? DustSurface.Sand : DustSurface.Path,env.Dust.Ground[(Zone.Height-1-Y)*Zone.Width+foot]);
                Assert.True(MovementSystem.TryMove(walker,zone,1,0));
                Assert.AreEqual(1,Read(env.Dust,"count"));
                air.Present(zone,tick,1,true);
                if (sand && !entering)
                {
                    Assert.Greater(mesh.vertexCount,before,"Sand should move on the first frame of push-off.");
                    var toe = new Vector2(X*16+8,(Zone.Height-1-Y)*24+2);
                    Assert.True(mesh.vertices.Skip(before).All(p=>p.x*16 < toe.x-2 && p.x*16 >= toe.x-8
                        && Mathf.Abs(p.y*16-toe.y) <= 2),"Only the planted rear foot should disturb the sand.");
                }
                else Assert.AreEqual(before,mesh.vertexCount,"No early flick off firm ground.");
                void Advance(float age, float delta)
                {
                    actors.AdvancePresentation(delta);
                    Write(env,"_walkClock",age);
                    env.TileActorOffset(walker,zone.GetEntityCell(walker),out _,out _);
                }
                // The bounding gait lands 40 ms later than the walking gait.
                float approach = name == "PetDog" ? .115f : .075f;
                Advance(approach,approach);
                air.Present(zone,tick,1.98,true);
                var steps = (System.Array)Read(env.Dust,"steps");
                Assert.Less((float)Read(steps.GetValue(0),"Start"),0,"The landing puff should wait for the leading foot.");
                Advance(approach+.02f,.02f);
                Assert.True(env.BeforePlant(walker,actors,(Zone.Height-1-Y)*Zone.Width+foot),
                    "Water should still be waiting for the full plant.");
                int clock = WorldClock.CurrentTick, version = zone.EntityVersion;
                var rng = Random.state;
                long writes = EnvironmentSpriteRenderer.Perf.TilemapWrites;
                air.Present(zone,tick,2,true);
                Assert.AreEqual(2f,Read(steps.GetValue(0),"Start"),"Dust should be visible as the heel comes down.");
                air.Present(zone,tick,2.13,false);
                var puff = mesh.vertices;
                var tones = mesh.colors32;
                air.Present(zone,tick,3,false);
                Assert.AreEqual(0,Read(env.Dust,"count"));
                air.Present(zone,tick,2.13,true);
                int start = mesh.vertexCount;
                Assert.Greater(puff.Length,start);
                Assert.LessOrEqual(puff.Length-start,24);
                Assert.LessOrEqual(tones.Skip(start).Max(c=>c.a),150);
                Assert.True(puff.Skip(start).All(p => Mathf.Abs(p.x-foot-.5f)<1
                    && Mathf.Abs(p.y-1.5f*(Zone.Height-1-Y))<.85f));
                Assert.AreEqual(writes,EnvironmentSpriteRenderer.Perf.TilemapWrites);
                Assert.AreEqual(clock,WorldClock.CurrentTick);
                Assert.AreEqual(version,zone.EntityVersion);
                Assert.AreEqual(rng,Random.state);
            }
            finally { typeof(AnimatedEntityRenderer).GetMethod("OnDestroy", I).Invoke(actors,null); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DustStepsCrossingOnePatchLeaveOneScuff(bool justPlanted)
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass");
            Add("RoadStone",X+1,Y);
            Add("Grass",X+2,Y);
            var walker = Add("Player");
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            air.Present(zone,3610,1,true);
            Assert.True(zone.MoveEntity(walker,X+1,Y));
            env.TerrainStep(walker,zone,X,Y,X+1,Y);
            if (justPlanted) air.Present(zone,3610,1.05,true);
            Assert.True(zone.MoveEntity(walker,X+2,Y));
            env.TerrainStep(walker,zone,X+1,Y,X+2,Y);
            air.Present(zone,3610,1.1,true);
            Assert.AreEqual(1,Read(env.Dust,"count"));
            air.Present(zone,3610,1.2,false);
            Assert.AreEqual(1,Read(env.Dust,"count"));
            air.Present(zone,4210,1.25,true);
            Assert.AreEqual(0,Read(env.Dust,"count"),"Rain clears airborne dust.");
        }

        [TestCase(WellmeetCompositionPlan.ZoneID)]
        [TestCase(FirstTentCompositionPlan.ZoneID)]
        public void DustStepsStayOffCampCourtsButCatchTheLanes(string id)
        {
            zone = Attach(id);
            int x = 40, y = 12;
            if (id == FirstTentCompositionPlan.ZoneID)
            {
                var plan = FirstTentCompositionPlan.Create(id,manager.WorldSeed);
                x = plan.OathX;
                y = plan.OathY;
            }
            Add("Sand",x,y);
            Add("RoadStone",x+5,y);
            Add("RoadStone",x+6,y);
            Add("Sand",x+7,y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var ground = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>().Dust.Ground;
            int middle = (Zone.Height-1-y)*Zone.Width + x;
            Assert.AreEqual(DustSurface.None,ground[middle]);
            Assert.AreEqual(DustSurface.None,ground[middle+5]);
            Assert.AreEqual(DustSurface.Path,ground[middle+6]);
            Assert.AreEqual(DustSurface.Sand,ground[middle+7]);
        }

        [TestCase("Player","RoadStone",false)]
        [TestCase("Player","RoadStone",true)]
        [TestCase("Player","Sand",true)]
        [TestCase("PetDog","RoadStone",true)]
        public void DustStepsStayAtSoleHeightInEveryDirection(string actor, string floor, bool landing)
        {
            bool sand = floor=="Sand";
            zone = Attach(sand ? "Overworld.16.13.0" : "Overworld.11.3.0");
            int tick = sand ? 3010 : 3610;
            for (int dx=-1; dx<=1; dx++)
            for (int dy=-1; dy<=1; dy++)
                if (landing || dx==0 && dy==0) Add(floor,X+dx,Y+dy);
            var walker = Add(actor);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            air.Present(zone,tick,1,true);
            var mesh = (Mesh)Read(Read(air,"pixels"),"mesh");
            int start = mesh.vertexCount;
            // Check the first pose and the scatter at 3/24 s.
            air.Present(zone,tick,1.13,true);
            int later = mesh.vertexCount;
            for (int dx=-1; dx<=1; dx++)
            for (int dy=-1; dy<=1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                Assert.True(zone.MoveEntity(walker,X+dx,Y+dy));
                env.TerrainStep(walker,zone,X,Y,X+dx,Y+dy);
                air.Present(zone,tick,1,true);
                if (landing)
                {
                    Assert.Greater(mesh.vertexCount-start,8,"The contact frame needs loose grit as well as the scrape.");
                    Assert.True(mesh.vertices.Skip(start+8).Any(v=>Mathf.Abs(v.x-(X+dx+.5f))*16 >= 4),
                        "A grain should already be visible beside the foot.");
                }
                else
                {
                    Assert.That(mesh.vertexCount-start,Is.InRange(4,12));
                    Assert.Less(mesh.colors32.Skip(start).Max(c=>c.a),40);
                }
                air.Present(zone,tick,1.13,false);
                Assert.GreaterOrEqual(mesh.vertexCount-later,16);
                var vertices = mesh.vertices.Skip(later).ToArray();
                int fx = landing ? X+dx : X, fy = landing ? Y+dy : Y;
                var toe = new Vector2(fx*16+8,(Zone.Height-1-fy)*24+2);
                Assert.True(vertices.All(v => Mathf.Abs(v.y*16-toe.y) <= 3));
                Assert.True(vertices.Any(v => v.x*16 < toe.x-2));
                Assert.True(vertices.Any(v => v.x*16 > toe.x+2));
                Assert.True(zone.MoveEntity(walker,X,Y));
                env.Dust.Clear();
            }
        }

        [Test]
        public void DustStepsKeepTheirLaunchWindWhenTheNextGustTurns()
        {
            zone = Attach("Overworld.11.3.0");
            Add("RoadStone");
            Add("RoadStone",X+1,Y);
            var walker = Add("Player",X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            zone.CurrentWindSpeed = 95;
            zone.CurrentWindDirection = "E";
            air.Present(zone,3610,1.17,true);
            var mesh = (Mesh)Read(Read(air,"pixels"),"mesh");
            int start = mesh.vertexCount;
            env.TerrainStep(walker,zone,X,Y,X+1,Y);
            air.Present(zone,3610,1,true);
            air.Present(zone,3610,1.17,false);
            var airborne = mesh.vertices.Skip(start).ToArray();
            Assert.IsNotEmpty(airborne);
            zone.CurrentWindSpeed = 20;
            zone.CurrentWindDirection = "W";
            air.Present(zone,3610,1.17,true);
            // Changing the wind also moves ambient chaff across the viewport.
            // Count only the vertices contributed by this particular step.
            var turned = mesh.vertices;
            env.Dust.Clear();
            air.Present(zone,3610,1.17,true);
            CollectionAssert.AreEqual(airborne,turned.Skip(mesh.vertexCount).ToArray());
        }

        [Test]
        public void DustStepsRespectWateredPlotsAndSpillsUnderWalkers()
        {
            zone = Attach("Overworld.11.3.0");
            Add("Grass").AddPart(new CultivatedSoilPart());
            var crop = Add("PitchpodCrop").GetPart<CropPart>();
            crop.MoistureTicks = 0;
            Add("RoadStone",X+1,Y);
            Add("Player",X+1,Y);
            Add("StoneFloor",X+2,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var ground = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>().Dust.Ground;
            int slot = (Zone.Height-1-Y)*Zone.Width+X;
            Assert.AreEqual(DustSurface.Soil,ground[slot]);
            Assert.AreEqual(DustSurface.Path,ground[slot+1]);
            Assert.AreEqual(DustSurface.None,ground[slot+2]);
            crop.MoistureTicks = 5;
            var spill = Add("PouredLiquidPool",X+1,Y).GetPart<LiquidPoolPart>();
            spill.LiquidId = "water";
            spill.Volume = 8;
            paint.Dirty(X,Y);
            paint.Dirty(X+1,Y);
            paint.Step();
            Assert.AreEqual(DustSurface.None,ground[slot]);
            Assert.AreEqual(DustSurface.None,ground[slot+1]);
        }

        [Test]
        public void DustStepsReadTheWornTrackUnderThePlayer()
        {
            zone = manager.GetZone("Overworld.11.3.0");
            manager.SetActiveZone(zone);
            Reveal(zone);
            Add("Player",8,12);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            int track = (Zone.Height-1-12)*Zone.Width;
            Assert.AreEqual(DustSurface.Path,env.Dust.Ground[track+8]);
            Assert.AreEqual(DustSurface.Path,env.Dust.Ground[track+7]);
            Assert.AreEqual(DustSurface.None,env.Dust.Ground[track+8-Zone.Width]);
        }

        [Test]
        public void DustStepsReachBareSandEvenWithoutPlants()
        {
            zone = Attach("Overworld.16.13.0");
            Add("Sand");
            Add("Sand",X+1,Y);
            var walker = Add("Player");
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            air.Present(zone,3010,1,true);
            Assert.AreEqual(DustSurface.Sand,env.Dust.Ground[(Zone.Height-1-Y)*Zone.Width+X]);
            Assert.True(zone.MoveEntity(walker,X+1,Y));
            env.TerrainStep(walker,zone,X,Y,X+1,Y);
            air.Present(zone,3010,1.1,true);
            Assert.AreEqual(1,Read(env.Dust,"count"));
            air.Hide();
            Assert.AreEqual(0,Read(env.Dust,"count"));
        }

        [Test]
        public void DustStepsDriftDownwindAndStayFaintAfterRain()
        {
            zone = Attach("Overworld.11.3.0");
            Add("RoadStone");
            Add("RoadStone",X+1,Y);
            var walker = Add("Player",X+1,Y);
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            (float x,int alpha) Sample(int tick,string direction)
            {
                zone.CurrentWindDirection = direction;
                zone.CurrentWindSpeed = 95;
                env.Dust.Clear();
                air.Present(zone,tick,1.14,true);
                var mesh = (Mesh)Read(Read(air,"pixels"),"mesh");
                int start = mesh.vertexCount;
                env.TerrainStep(walker,zone,X,Y,X+1,Y);
                air.Present(zone,tick,1,true);
                air.Present(zone,tick,1.14,false);
                Assert.Greater(mesh.vertexCount,start);
                // Two ground marks stay under the sole. Only the loose grit moves.
                return (mesh.vertices[start+8].x,mesh.colors32.Skip(start).Sum(c=>c.a));
            }
            var east = Sample(3610,"E");
            var west = Sample(3610,"W");
            Assert.Greater(east.x,west.x);
            var damp = Sample(3010,"E");
            Assert.Greater(damp.alpha,0);
            Assert.Less(damp.alpha,east.alpha);
        }

        [TestCase("rain")]
        [TestCase("fog")]
        [TestCase("frost")]
        [TestCase("water")]
        [TestCase("flying")]
        [TestCase("teleport")]
        public void DustStepsRespectWeatherVisibilityAndFooting(string reason)
        {
            zone = Attach("Overworld.11.3.0");
            Add("RoadStone");
            Add("RoadStone",X+1,Y);
            var walker = Add("Player");
            using var paint = new Paint(world,zone);
            paint.Step();
            var env = paint.Renderer.GetComponent<EnvironmentSpriteRenderer>();
            var air = (RegionalAtmosphere)Read(paint.Renderer,"_atmosphere");
            air.Present(zone,3610,1,true);
            Assert.True(zone.MoveEntity(walker,X+1,Y));
            if (reason=="flying") walker.SetTag("Flying");
            env.TerrainStep(walker,zone,reason=="teleport" ? X-2 : X,Y,X+1,Y);
            if (reason=="fog") zone.GetCell(X+1,Y).IsVisible=false;
            if (reason=="water") zone.TileState.WriteCoating(X+1,Y,"water",5);
            if (reason=="frost") zone.TileState.AddCold(X+1,Y,5);
            air.Present(zone,reason=="rain" ? 4210 : 3610,1.1,true);
            Assert.AreEqual(0,Read(env.Dust,"count"));
        }
    }
}
