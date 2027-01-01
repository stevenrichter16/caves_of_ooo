using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Storylets;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class EarfoldTests
    {
        const string Site = "Overworld.7.5.0";
        static readonly (int x, int y)[] Steps = { (1,0), (-1,0), (0,-1), (0,1) };
        static readonly (string id, int x, int y)[] Cast =
        {
            ("Dema",37,10), ("Pell",26,17), ("Orrel",26,13), ("Ilt",49,4),
            ("Tav",60,8), ("Vett",10,10), ("DrumMaker",22,5), ("Copyist",12,21),
            ("Cook",60,20), ("Warden",38,21), ("Patron",46,14)
        };

        sealed class Probe : OverworldZoneManager
        {
            internal Probe(EntityFactory factory) : base(factory, 65, activate:false) {}
            internal bool Selected(string id) => GetPipelineForZone(id).Builders.Any(b => b is EarfoldBuilder);
        }

        [Test]
        public void OnlyTheAuthoredSurfaceAndProfileCanSelectTheShelf()
        {
            using var scope = new DensityLootTestScope();
            var world = new Probe(scope.Factory);
            var map = world.WorldMap;
            var fold = map.GetPOI(7,5);
            Assert.True(world.Selected(Site));
            Assert.False(world.Selected("Overworld.7.5.1"));
            map.SetPOI(7,4,fold);
            Assert.False(world.Selected("Overworld.7.4.0"));
            map.Tiles[7,5] = BiomeType.Spread;
            Assert.False(world.Selected(Site));
            map.Tiles[7,5] = BiomeType.Grovelands;
            map.SetPOI(7,5,new PointOfInterest(POIType.Village,"Earfold","Villagers",3,profile:"Other"));
            Assert.False(world.Selected(Site));
            map.SetPOI(7,5,new PointOfInterest(POIType.MerchantCamp,"Earfold","Villagers",3,profile:"Earfold"));
            Assert.False(world.Selected(Site));
            map.SetPOI(7,5,null);
            Assert.False(world.Selected(Site));
        }

        // Exact random sites on the design branch, in row order. Independently
        // compare every other wood to a world still containing the old plot.
        [TestCase(65,"1.0 7.0 17.9 19.10 8.11 6.12 15.19")]
        [TestCase(42,"10.0 14.2 7.3 9.7 6.11 18.13 5.14 0.16")]
        [TestCase(777,"8.0 11.0 18.3 18.8 1.15 3.16 16.17")]
        public void TheVillageDoesNotReseedTheRegion(int seed, string randomSites)
        {
            var map = WorldGenerator.Generate(seed);
            var old = WorldGenerator.Generate(seed);
            old.SetPOI(7,5,null);
            var atlas = new GrovelandsAtlas(map);
            var before = new GrovelandsAtlas(old);
            var rolled = new List<string>();
            int villages = 0;
            for (int y=0; y<WorldMap.Height; y++)
            for (int x=0; x<WorldMap.Width; x++)
            {
                var p = map.GetPOI(x,y);
                if (p?.Profile == "Earfold") villages++;
                if (p?.Type is POIType.MerchantCamp or POIType.Lair) rolled.Add($"{x}.{y}");
                if (x==7 && y==5) continue;
                Assert.AreEqual(before.At(x,y),atlas.At(x,y),$"{x}.{y}");
            }
            Assert.AreEqual(1,villages);
            Assert.AreEqual(randomSites,string.Join(" ",rolled));
            Assert.True(before.At(7,5).Current);
            Assert.False(atlas.At(7,5).Current);
            var fold = map.GetPOI(7,5);
            Assert.AreEqual((POIType.Village,"Earfold","Villagers",3,"Earfold"),
                (fold.Type,fold.Name,fold.Faction,fold.Tier,fold.Profile));
            Assert.True(EarfoldPlan.Present(map));
        }

        [TestCase(4,true)]
        [TestCase(65,false)]
        public void RetiringOnePlotKeepsEveryOtherCropSpecies(int seed, bool planted)
        {
            using var scope = new DensityLootTestScope();
            var old = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            old.WorldMap.SetPOI(7,5,null);
            var fresh = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var before = BiomeCropPlan.SurfaceSites(old);
            var after = BiomeCropPlan.SurfaceSites(fresh);
            Assert.AreEqual(planted,before.Any(p=>p.ZoneID==Site));
            Assert.False(after.Any(p=>p.ZoneID==Site));
            Assert.AreEqual(before.Count,after.Count);
            foreach (var site in before.Where(p=>p.ZoneID!=Site))
                Assert.True(after.Any(p=>p.Key==site.Key),site.Key);
            Assert.True(BiomeCropPlan.IsOrdinaryCave(old,"Overworld.7.5.1"));
            Assert.False(BiomeCropPlan.IsOrdinaryCave(fresh,"Overworld.7.5.1"));
        }

        static bool Dry(Zone z, int x, int y) => z.GetCell(x,y) is Cell c &&
            !c.BlocksMovement() && !c.HasObjectWithPart<LiquidPoolPart>();

        static HashSet<(int,int)> Walk(Zone z, (int,int) start, int radius=0)
        {
            bool Fits(int x,int y)
            {
                for (int i=x-radius;i<=x+radius;i++)
                for (int j=y-radius;j<=y+radius;j++)
                    if (!Dry(z,i,j)) return false;
                return true;
            }
            Assert.True(Fits(start.Item1,start.Item2));
            var reached = new HashSet<(int,int)> { start };
            var queue = new List<(int,int)> { start };
            for (int i=0;i<queue.Count;i++)
            {
                var (x,y) = queue[i];
                foreach (var (dx,dy) in Steps)
                    if (Fits(x+dx,y+dy) && reached.Add((x+dx,y+dy))) queue.Add((x+dx,y+dy));
            }
            return reached;
        }

        [TestCase(65)]
        [TestCase(42)]
        [TestCase(777)]
        public void CompleteCastAndEquipmentLeaveBothWalksOpen(int seed)
        {
            using var scope = new DensityLootTestScope();
            var manager = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var z = manager.GetZone(Site);
            Assert.True(EarfoldPlan.Built(z));
            Assert.True(GroveLaw.IsGroveGround(z));
            Assert.Null(z.UpperLayout);
            var all = z.GetAllEntities();
            Assert.AreEqual(11,all.Count(e=>e.HasTag("Creature")));
            Assert.False(all.Any(e=>e.HasPart<ConversationPart>() || e.HasPart<TraderPart>() || e.HasPart<QuestBeaconPart>()));
            Assert.False(all.Any(e=>e.HasPart<CampfirePart>() || e.HasPart<ContainerPart>()));
            var seep = all.Single(e=>e.HasPart<WellPart>());
            Assert.AreEqual("water",seep.GetPart<LiquidPoolPart>().LiquidId);
            Assert.IsEmpty(seep.GetPart<ExaminablePart>().Text);
            var points = Walk(z,(40,12));
            var wide = Walk(z,(40,12),1);
            bool Adjacent(int x,int y) => Steps.Any(s=>points.Contains((x+s.x,y+s.y)));
            for (int y=0;y<Zone.Height;y++)
            for (int x=0;x<Zone.Width;x++)
            {
                if (x==0 || y==0 || x==79 || y==24)
                    Assert.True(points.Contains((x,y)), $"Edge {x},{y}");
                var cell = z.GetCell(x,y);
                var mark = EarfoldPlan.Mark(x,y);
                Assert.AreEqual(mark=='#',cell.Objects.Any(e=>e.BlueprintName=="EarfoldShelf"),$"Wall {x},{y}");
                if (mark=='#' || EarfoldPlan.Fixture(x,y)!=null)
                    Assert.True(cell.BlocksMovement(),$"Fixture {x},{y}");
                if (mark is '=' or 'm' or 'o' or 'g') Assert.True(points.Contains((x,y)),$"Floor {x},{y}");
                if (Dry(z,x,y)) Assert.True(points.Contains((x,y)),$"Isolated dry pocket {x},{y}");
            }
            Assert.AreEqual(1,z.GetCell(40,12).Objects.Count);
            Assert.AreEqual(2,z.GetCell(20,13).Objects.Count);
            Assert.True(Adjacent(8,19) && points.Contains((8,20)) && points.Contains((9,19)));
            Assert.True(Adjacent(40,10));
            Assert.True(z.GetCell(40,10).Objects.Any(e=>e.GetPart<RenderPart>()?.DisplayName=="ivory drum"));
            Assert.True(z.GetCell(41,10).Objects.Any(e=>e.GetPart<RenderPart>()?.DisplayName=="ivory drum"));
            for(int x=35;x<=42;x++) Assert.True(points.Contains((x,11)),"Full width of front step");
            foreach (var p in Cast) Assert.True(Adjacent(p.x,p.y),p.id);
            var wood = GrovelandsCompositionPlan.ForFloor(z,seed);
            if (seed==65) Assert.AreEqual((7,61,18,47),(wood.WestY,wood.NorthX,wood.EastY,wood.SouthX));
            foreach (var p in new[] { (1,wood.WestY),(wood.NorthX,1),(78,wood.EastY),(wood.SouthX,23) })
                Assert.True(wide.Contains(p),$"Approach {p}");
            // Each straight segment must fit a moving 3x3 square. A detour
            // around the outside or through the other door cannot pass.
            void Corridor(params (int x,int y)[] way)
            {
                var (x,y)=way[0];
                foreach (var p in way)
                {
                    Assert.True(x==p.x || y==p.y);
                    while (x!=p.x || y!=p.y)
                    {
                        x+=Math.Sign(p.x-x); y+=Math.Sign(p.y-y);
                        Assert.True(wide.Contains((x,y)),$"Narrow at {x},{y}");
                    }
                }
            }
            Corridor((78,11),(56,11),(56,10),(55,10),(55,7),(47,7),(47,6),(26,6),(26,7),
                (15,7),(15,16),(17,16),(17,17),(19,17),(19,18),(21,18),(21,19),
                (30,19),(30,14),(31,14),(31,13),(40,13),(40,12));
            Corridor((33,23),(33,19),(30,19));
        }

        [Test]
        public void AllElevenHomesAreHumanPassiveAndSilentInPlayAndAfterLoad()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone(Site);
            world.SetActiveZone(zone);
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,40,12));
            void Inspect(Zone z, Entity actor)
            {
                Assert.AreEqual(11,z.GetAllEntities().Count(EarfoldPlan.IsResident));
                foreach (var (suffix,x,y) in Cast)
                {
                    var person = z.GetCell(x,y).Objects.Single(EarfoldPlan.IsResident);
                    var step = Steps.First(d=>Dry(z,x+d.x,y+d.y));
                    Assert.True(z.MoveEntity(actor,x+step.x,y+step.y));
                    Assert.AreSame(person,WorldInteractionSystem.ResolveTarget(z.GetCell(x,y),actor));
                    Assert.AreEqual("Earfold"+suffix,person.BlueprintName);
                    Assert.True(person.HasPart<Body>());
                    Assert.AreEqual("Villagers",person.GetTag("Faction"));
                    Assert.False(person.HasTag("AllowIdleBehavior"));
                    Assert.AreEqual(person.BlueprintName,person.GetPart<RenderPart>().VisualID);
                    var brain = person.GetPart<BrainPart>();
                    Assert.True(brain.Staying && brain.Passive && !brain.Wanders && !brain.WandersRandomly,suffix);
                    Assert.AreEqual((x,y),(brain.StartingCellX,brain.StartingCellY));
                    Assert.False(person.HasPart<ConversationPart>() || person.HasPart<TraderPart>() ||
                        person.HasPart<QuestBeaconPart>());
                    Assert.IsEmpty(person.GetPart<InventoryPart>().Objects);
                    foreach (var action in WorldInteractionSystem.GatherActions(person,actor))
                        StringAssert.DoesNotMatch("(?i)talk|convers|trad(e|ing)|quest|hire|recruit|rent|shop",
                            action.Command+" "+action.Display);
                    Assert.IsEmpty(RegionalGuidance.Build(z,person,actor));
                }
                Assert.True(z.MoveEntity(actor,40,12));
            }
            Inspect(zone,player);
            var loaded = RoundTrip(world,player,scope.Factory);
            Assert.True(EarfoldPlan.Present(loaded.WorldMap));
            var saved = loaded.GetZone(Site);
            Inspect(saved,saved.GetAllEntities().Single(e=>e.HasTag("Player")));
        }

        static OverworldZoneManager RoundTrip(OverworldZoneManager world, Entity player, EntityFactory factory)
        {
            var turns = new TurnManager();
            turns.AddEntity(player);
            var state = GameSessionState.Capture("earfold-test","Earfold",world,turns,player);
            using var stream = new MemoryStream();
            state.Save(new SaveWriter(stream));
            stream.Position = 0;
            return GameSessionState.Load(new SaveReader(stream,factory)).ZoneManager;
        }

        [Test]
        public void NoGenericArrivalsRegrowthOrResurrectionOnReturnEvictionAndReload()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            int turn = 0;
            world.SetTurnProvider(()=>turn);
            var z = world.GetZone(Site);
            world.SetActiveZone(z);
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,40,12));
            var lost = z.GetCell(46,14).Objects.Single(EarfoldPlan.IsResident);
            CombatSystem.HandleDeath(lost,null,z);
            var wall = z.GetCell(28,8);
            Assert.True(z.RemoveEntity(wall.Objects.Single(e=>e.BlueprintName=="EarfoldShelf")));
            var water = z.GetCell(8,19).Objects.Single(e=>e.HasPart<WellPart>()).GetPart<LiquidPoolPart>();
            water.Volume -= 2;
            var ids = z.GetAllEntities().Where(EarfoldPlan.IsResident).Select(e=>e.ID).ToArray();
            Assert.AreEqual(10,ids.Length);
            Assert.True(z.RemoveEntity(player));
            var neighbor = world.GetZone("Overworld.7.4.0");
            Assert.True(neighbor.AddEntity(player,61,24));
            world.SetActiveZone(neighbor);
            turn = 50000;
            world.UnloadZone(Site);
            Assert.True(world.CachedZones.ContainsKey(Site));
            Assert.AreSame(z,world.GetZone(Site));
            var saved = RoundTrip(world,player,scope.Factory);
            saved.SetTurnProvider(()=>turn+50000);
            saved.UnloadZone(Site);
            var visited = saved.GetZone(Site);
            Assert.True(EarfoldPlan.Built(visited));
            CollectionAssert.AreEquivalent(ids,visited.GetAllEntities().Where(EarfoldPlan.IsResident).Select(e=>e.ID));
            Assert.False(visited.GetCell(28,8).BlocksMovement());
            var source=visited.GetCell(8,19).Objects.Single(e=>e.HasPart<WellPart>());
            Assert.AreEqual(water.Volume,source.GetPart<LiquidPoolPart>().Volume);
            Assert.IsEmpty(source.GetPart<ExaminablePart>().Text);
            var lamps=visited.GetReadOnlyEntitiesWithPart<LightSourcePart>();
            Assert.AreEqual(10,lamps.Count(e=>e.BlueprintName=="EarfoldShelf"));
            Assert.AreEqual(2,lamps.Count(e=>e.BlueprintName=="EarfoldFloor"));
            Assert.AreEqual((60,19),visited.GetEntityPosition(lamps.Single(e=>e.BlueprintName=="EarfoldFixture")));
            Assert.AreEqual(2,visited.GetCell(20,13).Objects.Count);
            Assert.False(visited.GetAllEntities().Any(e=>e.HasPart<ConversationPart>()));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OlderVisitedGroundRetainsItsOwnMapAndOccupants(bool camp)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            world.WorldMap.SetPOI(7,5,camp ? new PointOfInterest(POIType.MerchantCamp,"Old camp","Villagers",3) : null);
            var before = world.GetZone(Site);
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(before.AddEntity(player,40,12));
            world.SetActiveZone(before);
            var loaded = RoundTrip(world,player,scope.Factory);
            var after = loaded.GetZone(Site);
            Assert.AreEqual(camp?"Old camp":null,loaded.WorldMap.GetPOI(7,5)?.Name);
            Assert.False(EarfoldPlan.Built(after));
            Assert.False(after.GetAllEntities().Any(EarfoldPlan.IsResident));
            CollectionAssert.AreEquivalent(before.GetAllEntities().Select(e=>e.ID),after.GetAllEntities().Select(e=>e.ID));
            if (!camp) Assert.NotNull(after.UpperLayout);
        }

        [Test]
        public void GeographicDirectionsRemainStableBeforeAndAfterAVisitWithoutOfferingWork()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone("Overworld.7.4.0");
            var sign = zone.GetCell(40,12).Objects.First();
            var guide = scope.Factory.CreateEntity("Scribe");
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(guide,40,12));
            Assert.True(zone.AddEntity(player,41,12));
            string[] Spoken() => RegionalGuidance.Build(zone,guide,player).Select(l=>l.DestinationZoneID).ToArray();
            string[] Signs()
            {
                var leads = RegionalGuidance.BuildGeographicDirections(sign);
                var fold = leads.Single(l=>l.DestinationZoneID==Site);
                Assert.IsNull(fold.QuestID);
                return leads.Select(l=>l.DestinationZoneID).ToArray();
            }
            var spoken = Spoken();
            Assert.IsNotEmpty(spoken);
            CollectionAssert.DoesNotContain(spoken,Site);
            var original = Signs();
            Assert.False(world.CachedZones.ContainsKey(Site));
            world.GetZone(Site);
            CollectionAssert.AreEqual(original,Signs());
            CollectionAssert.AreEqual(spoken,Spoken());
        }
    }
}
