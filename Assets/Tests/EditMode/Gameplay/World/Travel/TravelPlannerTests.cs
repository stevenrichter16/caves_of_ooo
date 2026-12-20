using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Tests.TestSupport;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class TravelPlannerTests
    {
        const string A = "Overworld.10.10.0", B = "Overworld.11.10.0", C = "Overworld.12.10.0";
        ScenarioTestHarness harness;
        OverworldZoneManager world;
        Entity walker;

        [OneTimeSetUp] public void Start() => harness = new ScenarioTestHarness();
        [OneTimeTearDown] public void End() => harness.Dispose();

        [SetUp]
        public void SetUp()
        {
            world = OverworldZoneManager.CreateDetached(harness.Factory,64,true);
            foreach (var id in new[] { A,B,C }) world.CachedZones.Add(id,new Zone(id));
            walker = harness.Factory.CreateEntity("GleanersPorter");
            walker.SetTag("Faction","Villagers");
            Assert.True(world.CachedZones[A].AddEntity(walker,78,12));
        }

        static TravelPoint Here => new TravelPoint(A,78,12);
        WalkPlan Find(TravelPoint goal, WalkRules rules = null) =>
            TravelPlanner.Plan(world,walker,new[] { A,B,C },new[] { Here },new[] { goal },rules);

        void Barrier(string zone, int x)
        {
            for (int y=0; y<Zone.Height; y++)
                Assert.True(world.CachedZones[zone].AddEntity(harness.Factory.CreateEntity("Wall"),x,y));
        }

        [Test]
        public void SearcherCanPlanWithoutAnOrderOrAStandingBuyer()
        {
            var goal = new TravelPoint(B,1,12);
            var plan = Find(goal);
            Assert.True(plan.Success);
            CollectionAssert.AreEqual(new[] { Here,new TravelPoint(A,79,12),new TravelPoint(B,0,12),goal },plan.Steps);
            Assert.AreEqual(11,plan.Cost);
            Assert.AreEqual(1,plan.Crossings);
            Assert.AreEqual(0,plan.ExposedVisits);
            for (int i=1; i<plan.Steps.Count; i++)
                Assert.True(TravelPlanner.CanStep(world,walker,plan.Steps[i-1],plan.Steps[i]));
            Assert.AreSame(world.CachedZones[A],walker.SpatialZone);
            Assert.AreEqual((78,12),walker.SpatialZone.GetEntityPosition(walker));
            Assert.IsNull(world.ActiveZone);
            Assert.False(world.WorldMap.Visited.Cast<bool>().Any(x=>x));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExcludedOrOccupiedLandingNeverUsesSpiralFallback(bool source)
        {
            var left = new TravelPoint(A,79,12);
            var right = new TravelPoint(B,0,12);
            var rejected = source ? left : right;
            var marker = harness.Factory.CreateEntity("GoldCoin");
            marker.SetTag("ExcludeZoneArrival");
            Assert.True(world.CachedZones[rejected.ZoneID].AddEntity(marker,rejected.X,rejected.Y));
            Assert.False(TravelPlanner.CanStep(world,walker,left,right));
            Assert.False(TravelPlanner.CanStep(world,walker,left,new TravelPoint(B,0,13)));
            var plan = Find(new TravelPoint(B,2,12));
            Assert.True(plan.Success);
            var landing = plan.Steps.First(t=>t.ZoneID==B);
            Assert.AreNotEqual(12,landing.Y);
            Assert.True(world.CachedZones[B].AddEntity(harness.Factory.CreateEntity("Wall"),landing.X,landing.Y));
            Assert.False(TravelPlanner.CanStep(world,walker,new TravelPoint(A,79,landing.Y),landing));
        }

        [Test]
        public void TwoOpenBordersDoNotPromiseAWalk()
        {
            Barrier(B,40);
            Assert.AreEqual(WalkRefusal.NoPath,Find(new TravelPoint(C,0,12)).Refusal);
            Assert.True(Find(new TravelPoint(B,39,12)).Success);
        }

        [Test]
        public void RefuseUpperStairsAndFoundations()
        {
            var layout = new UpperLevelLayout();
            Assert.True(layout.TryAddSurface(4,10,UpperSupport.Solid));
            Assert.True(layout.TryAddStair(3,10,4,10));
            Assert.True(world.CachedZones[B].TryInstallUpperLevel(layout));
            var ground = new TravelPoint(B,4,10);
            var top = new TravelPoint(B,4,10,WalkLevel.Upper);
            Assert.AreEqual(WalkRefusal.UnsupportedFloor,Find(top).Refusal);
            Assert.AreEqual(WalkRefusal.NoGoal,Find(ground).Refusal);
            Assert.False(TravelPlanner.CanStep(world,walker,new TravelPoint(B,3,10),top));
            Assert.False(TravelPlanner.CanStep(world,walker,new TravelPoint(B,3,10),ground));
        }

        [Test]
        public void ConfirmedHostileAtDepartureStopsAnOtherwiseOpenWalk()
        {
            var enemy = harness.Factory.CreateEntity("GleanersPorter");
            enemy.SetTag("Faction","OutlandRaiders");
            Assert.True(world.CachedZones[A].AddEntity(enemy,74,12));
            Assert.True(FactionManager.IsHostile(enemy,walker));
            Assert.AreEqual(WalkRefusal.Danger,Find(new TravelPoint(B,4,12)).Refusal);
            Assert.True(world.CachedZones[A].AddEntity(harness.Factory.CreateEntity("Wall"),76,12));
            Assert.True(Find(new TravelPoint(B,4,12)).Success);
        }

        [Test]
        public void ExposureChangesTheApproachAndPermissionIsRechecked()
        {
            var to = new TravelPoint(B,4,12);
            bool open = true;
            var rules = new WalkRules
            {
                DangerAt = p => p.ZoneID==B && p.X==1 && p.Y==12 ? WalkRisk.Exposed : WalkRisk.Clear,
                MayTraverse = (a,b) => a.ZoneID==b.ZoneID || open
            };
            var plan = Find(to,rules);
            Assert.True(plan.Success);
            Assert.AreEqual(0,plan.ExposedVisits);
            Assert.Greater(plan.Steps.Count,Find(to).Steps.Count);
            open = false;
            Assert.AreEqual(WalkRefusal.NoPath,Find(to,rules).Refusal);
            Assert.False(TravelPlanner.CanStep(world,walker,new TravelPoint(A,79,12),new TravelPoint(B,0,12),rules));
        }

        sealed class Lane : ITravelSurvey
        {
            internal int Reads;
            public bool TryRead(int seed, Entity actor, int weight, TravelPoint p, out WalkSurface tile)
            {
                Assert.AreEqual(64,seed);
                Assert.AreEqual(B,p.ZoneID);
                Reads++;
                tile = new WalkSurface(GroundExits.East | GroundExits.West,true,WalkRisk.Clear);
                return p.Y==12 && weight==0;
            }
        }

        [Test]
        public void SurveyCanBridgeUnknownTerrainWithoutGenerationOrAuthorizationToMove()
        {
            world.CachedZones.Remove(B);
            var goal = new TravelPoint(C,1,12);
            Assert.False(Find(goal).Success);
            var lane = new Lane();
            var rules = new WalkRules { Survey = lane };
            var plan = Find(goal,rules);
            Assert.True(plan.Success);
            Assert.AreEqual(2,plan.Crossings);
            Assert.AreEqual(2,world.CachedZoneCount);
            Assert.Greater(lane.Reads,0);
            Assert.False(TravelPlanner.CanStep(world,walker,new TravelPoint(A,79,12),new TravelPoint(B,0,12),rules));
            rules.ExtraWeight = 1;
            Assert.False(Find(goal,rules).Success);
            rules.ExtraWeight = 0;
            world.CachedZones[B] = new Zone(B);
            Barrier(B,40);
            int reads = lane.Reads;
            Assert.False(Find(goal,rules).Success);
            Assert.AreEqual(reads,lane.Reads);
        }

        [Test]
        public void AddressValidationRejectsSkippedVisitsAndUnsupportedLevels()
        {
            Assert.True(TravelPlanner.AreNeighbors(new TravelPoint(A,79,2),new TravelPoint(B,0,2)));
            Assert.True(TravelPlanner.AreNeighbors(new TravelPoint(B,0,2),new TravelPoint(A,79,2)));
            Assert.False(TravelPlanner.AreNeighbors(new TravelPoint(A,79,2),new TravelPoint(C,0,2)));
            Assert.False(TravelPlanner.AreNeighbors(new TravelPoint(A,79,2),new TravelPoint(B,0,3)));
            Assert.False(TravelPlanner.AreNeighbors(Here,new TravelPoint(A,77,11)));
            Assert.False(TravelPlanner.AreNeighbors(Here,new TravelPoint(A,77,12,WalkLevel.Upper)));
            Assert.False(TravelPlanner.AreNeighbors(Here,Here));
            Assert.False(TravelPlanner.AreNeighbors(default,Here));
        }

        [Test]
        public void SpeculativeShrineCannotClaimPeopleOrSupplyTerrain()
        {
            const string shrine = "Overworld.6.5.0";
            var start = new TravelPoint(shrine,10,10);
            var goal = new TravelPoint(shrine,11,10);
            var lane = new Lane();
            var rules = new WalkRules { Survey = lane };
            WalkPlan Plan() => TravelPlanner.Plan(world,walker,new[] { shrine },new[] { start },new[] { goal },rules);
            Assert.False(TravelPlanner.CanSurveyTerrain(world.WorldMap,shrine));
            Assert.AreEqual(WalkRefusal.MissingTerrain,Plan().Refusal);
            world.CachedZones.Add(shrine,new Zone(shrine));
            Assert.True(Plan().Success);
            Assert.AreEqual(0,lane.Reads);
        }

        [Test]
        public void SparseSurveyHoldsUntilACompatibleAnswerArrives()
        {
            var goal = new[] { new TravelPoint(C,1,12) };
            var ids = new[] { A,B,C };
            var ordinary = TravelPlanner.Plan(world,walker,ids,new[] { Here },goal,new WalkRules { ExtraWeight = 1 });
            var sample = SparseTravelSurvey.Capture(world,B,walker,1);
            Assert.AreEqual(Zone.Width * Zone.Height,sample.Length);
            world.CachedZones.Remove(B);
            var sparse = new SparseTravelSurvey(world,walker,1);
            var held = sparse.Inspect(ids,new[] { Here },goal,out string need);
            Assert.AreEqual(B,need);
            Assert.AreEqual(WalkRefusal.MissingTerrain,held.Refusal);
            Assert.AreEqual(0,held.Steps.Count);
            Assert.False(sparse.Bind(65,WalkPlan.PolicyVersion,B,1,sample,false));
            Assert.False(sparse.Bind(64,WalkPlan.PolicyVersion+1,B,1,sample,false));
            Assert.False(sparse.Bind(64,WalkPlan.PolicyVersion,B,0,sample,false));
            Assert.False(sparse.Bind(64,WalkPlan.PolicyVersion,B,1,new byte[1],false));
            Assert.False(sparse.Bind(64,WalkPlan.PolicyVersion,B,1,null,false));
            Assert.True(sparse.Bind(64,WalkPlan.PolicyVersion,B,1,sample,false));
            Assert.False(sparse.Bind(64,WalkPlan.PolicyVersion,B,1,sample,false));
            System.Array.Clear(sample,0,sample.Length);
            var confirmed = sparse.Inspect(ids,new[] { Here },goal,out need);
            Assert.IsNull(need);
            Assert.True(confirmed.Success && ordinary.Success);
            CollectionAssert.AreEqual(ordinary.Steps,confirmed.Steps);
            Assert.AreEqual(2,world.CachedZoneCount);
            var at = new TravelPoint(B,1,12);
            Assert.False(sparse.TryRead(64,walker,0,at,out _));
            Assert.False(sparse.TryRead(64,harness.Factory.CreateEntity("GleanersPorter"),1,at,out _));
        }

        [Test]
        public void RejectedGenerationIsBlockedAndNeverRequeried()
        {
            world.CachedZones.Remove(B);
            var sparse = new SparseTravelSurvey(world,walker,0);
            Assert.True(sparse.Bind(64,WalkPlan.PolicyVersion,B,0,null,true));
            var plan = sparse.Inspect(new[] { A,B,C },new[] { Here },new[] { new TravelPoint(C,1,12) },
                out string need);
            Assert.AreEqual(WalkRefusal.NoPath,plan.Refusal);
            Assert.IsNull(need);
        }

        [Test]
        public void FoundingPublishesOnlyVerifiedWalksFromAnOccupiedStart()
        {
            var entity = new Entity { ID = "world", BlueprintName = "World" };
            entity.SetTag("WorldEntity");
            var destination = new TravelPoint(B,2,12);
            var job = new RoadFounding(world,walker,new[] { A,B },new[] { Here },new[] { destination },1,0,0);
            Assert.False(job.TryPublish(entity,"search"));
            Assert.AreEqual(RoadFoundingState.Ready,job.Advance());
            Assert.AreEqual(0,job.Requests);
            Assert.True(job.TryPublish(entity,"search"));
            Assert.False(job.TryPublish(entity,"search"));
            var roads = entity.GetPart<EstablishedRoadPart>();
            Assert.AreEqual(1,roads.Count);
            Assert.True(roads.TryGet("search",out var road));
            Assert.AreEqual(Here,road.Outward.First());
            Assert.AreEqual(destination,road.Outward.Last());
            Assert.AreEqual(destination,road.Home.First());
            Assert.AreEqual(Here,road.Home.Last());
            Assert.True(world.CachedZones[B].AddEntity(harness.Factory.CreateEntity("Wall"),0,12));
            Assert.False(job.TryPublish(entity,"stale"));
            Assert.AreEqual(RoadHold.Changed,job.Hold);
            Assert.AreEqual(1,roads.Count);
        }

        [Test]
        public void NoBudgetOrMissingCounterNeverMaterializesAnIntermediate()
        {
            world.CachedZones.Remove(B);
            var ids = new[] { A,B,C };
            var starts = new[] { Here };
            var job = new RoadFounding(world,walker,ids,starts,new[] { new TravelPoint(C,2,12) },1,0,0);
            Assert.AreEqual(RoadFoundingState.Held,job.Advance());
            Assert.AreEqual(RoadHold.Budget,job.Hold);
            Assert.AreEqual(0,job.Requests);
            Assert.IsNull(job.Outward);
            Assert.IsNull(job.Home);
            var absent = new RoadFounding(world,walker,ids,starts,new[] { new TravelPoint(B,2,12) },1,0);
            Assert.AreEqual(RoadFoundingState.Held,absent.Advance());
            Assert.AreEqual(RoadHold.MissingEndpoint,absent.Hold);
            Assert.AreEqual(2,world.CachedZoneCount);
        }

        [Test]
        public void ImmediateDangerAndInvalidFootprintsCannotBeOutweighed()
        {
            var goal = new TravelPoint(B,2,12);
            Assert.AreEqual(WalkRefusal.Danger,Find(goal,new WalkRules
                { DangerAt = p => p.Equals(goal) ? WalkRisk.Immediate : WalkRisk.Clear }).Refusal);
            Assert.AreEqual(WalkRefusal.InvalidTraveler,Find(goal,new WalkRules { ExtraWeight = -1 }).Refusal);
            var broad = harness.Factory.CreateEntity("GleanersPorter");
            broad.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;1,0" });
            var plan = TravelPlanner.Plan(world,broad,new[] { A,B },new[] { Here },new[] { goal });
            Assert.AreEqual(WalkRefusal.InvalidTraveler,plan.Refusal);
        }

        [Test]
        public void ReversedCandidatesChooseTheSameWalk()
        {
            var zones = new[] { A,B,C };
            var starts = new[] { new TravelPoint(A,78,11), new TravelPoint(A,78,13) };
            var goals = new[] { new TravelPoint(B,2,13), new TravelPoint(B,2,11) };
            var first = TravelPlanner.Plan(world,walker,zones,starts,goals);
            var second = TravelPlanner.Plan(world,walker,zones.Reverse(),starts.Reverse(),goals.Reverse());
            Assert.True(first.Success && second.Success);
            CollectionAssert.AreEqual(first.Steps,second.Steps);
        }
    }
}
