using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class CinderholdApproachTests
    {
        [Test]
        public void TheNewApproachesDoNotRewriteAnyFirstEditionTile()
        {
            var wetDepartures = new HashSet<(bool west,bool north)>();
            for (int i=0; i<32; i++)
            {
                var map = WorldGenerator.Generate(4103 + 113*i);
                var first = new SpreadRegionalGeography(map, 1);
                var extended = new SpreadRegionalGeography(map, 2);
                for (int y=8; y<=11; y++)
                for (int x=7; x<=10; x++)
                {
                    var a=first.At(x,y);
                    var b=extended.At(x,y);
                    Assert.AreEqual(a==null,b==null);
                    if (a==null) continue;
                    for (int j=0;j<Zone.Height;j++)
                    for (int k=0;k<Zone.Width;k++)
                        if (a.TileAt(k,j)!=b.TileAt(k,j))
                            Assert.Fail($"Seed {map.Seed}, first-edition tile {x},{y} / {k},{j} changed.");
                    Assert.AreEqual(a.Features,b.Features);
                }
                Assert.Null(first.At(7,7));
                Assert.Null(first.At(6,6));
                bool Wet(int x,int y) => (extended.At(x,y).Features & SpreadTerrainFeature.River)!=0;
                wetDepartures.Add((Wet(6,8),Wet(7,7)));
            }
            CollectionAssert.AreEquivalent(new[]{(true,false),(false,true)},wetDepartures);
        }

        [TestCase(2, 137, 7, 7, false)] // Two paving tiles brush the tip of the water.
        [TestCase(2, 84, 6, 8, false)]
        [TestCase(2, 84, 6, 7, true)]  // The western approach crosses one chunk farther north.
        [TestCase(2, 625, 7, 7, true)]
        [TestCase(1, 84, 9, 10, false)]
        [TestCase(1, 625, 9, 10, true)]
        public void LookNamesOnlyBankToBankFords(int version, int seed, int wx, int wy, bool genuineFord)
        {
            var manager = OverworldZoneManager.CreateDetached(null, seed, true);
            SetDetachedEdition(manager, version);
            var cell = manager.WorldMap.SpreadGeography.At(wx, wy);
            const SpreadTerrainFeature roadsAtWater = SpreadTerrainFeature.Road | SpreadTerrainFeature.River;
            Assert.AreEqual(roadsAtWater | SpreadTerrainFeature.Crossing,
                cell.Features & (roadsAtWater | SpreadTerrainFeature.Crossing));
            Assert.AreEqual(genuineFord ? cell.Features : cell.Features & ~SpreadTerrainFeature.Crossing,
                cell.MapFeatures);
            Assert.Zero(manager.CachedZoneCount);

            var chart = new Zone(WorldMap.WorldMapZoneID);
            manager.SetActiveZone(chart);
            var (x, y) = WorldMap.WorldCellToZoneCell(wx, wy);
            var tile = chart.GetCell(x, y);
            tile.Explored = tile.IsVisible = true;
            var lines = new List<string>();
            SpreadMapReadout.Append(null, chart, tile, lines);
            var terrain = lines.Single(s => s.StartsWith("Terrain:"));
            StringAssert.Contains("road", terrain);
            StringAssert.Contains("river", terrain);
            Assert.AreEqual(genuineFord, terrain.Contains("stone ford"));
        }

        [Test]
        public void AForeignSiteOrSettlementDoesNotGainAnInventedApproach()
        {
            var map=WorldGenerator.Generate(122);
            map.SetPOI(6,7,new PointOfInterest(POIType.MerchantCamp,"Camp","Villagers",1));
            var plan=new SpreadRegionalGeography(map,2);
            Assert.Null(plan.At(6,7));
            for(int x=0;x<Zone.Width;x++)
                Assert.AreEqual(SpreadTerrainFeature.None,
                    plan.At(6,8).TileAt(x,0)&(SpreadTerrainFeature.River|SpreadTerrainFeature.Road));
            map.SetPOI(6,6,new PointOfInterest(POIType.Village,"Another settlement","Villagers",1));
            plan=new SpreadRegionalGeography(map,2);
            Assert.Null(plan.At(6,6));
            Assert.Null(plan.At(7,7));
            Assert.NotNull(plan.At(7,8));
        }

        [TestCase(11)] [TestCase(64)] [TestCase(83)] [TestCase(101)]
        [TestCase(107)] [TestCase(119)] [TestCase(317)] [TestCase(2057)]
        [TestCase(1276)] [TestCase(1432)] [TestCase(2212)] [TestCase(2875)]
        public void BothGatesMatchActualGroundAndTheGrainSupplyRemainsReachable(int seed)
        {
            using var scope=new HotbarSaveFixture(false,false);
            var manager=OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(),seed,true);
            var plan=manager.WorldMap.SpreadGeography;
            Assert.Zero(manager.CachedZoneCount);
            Zone Ground(int x,int y)=>manager.GetZone(WorldMap.ToZoneID(x,y));
            for(int y=6;y<=8;y++)
            for(int x=6;x<=7;x++)
            {
                var region=plan.At(x,y);
                var ground=Ground(x,y);
                Assert.NotNull(ground);
                SpreadGeographyPilotTests.AssertGroundFactors(ground,region);
                for(int edge=0;edge<2;edge++)
                {
                    int dx=edge==0?1:0,dy=1-dx;
                    if (x+dx>7||y+dy>8) continue;
                    var next=plan.At(x+dx,y+dy);
                    var neighbor=Ground(x+dx,y+dy);
                    Assert.NotNull(neighbor,$"Generating adjoining ground {x+dx},{y+dy} for seed {seed}");
                    for(int i=0;i<(dx==1?Zone.Height:Zone.Width);i++)
                    {
                        int ax=dx==1?79:i, ay=dx==1?i:24, bx=dx==1?0:i, by=dx==1?i:0;
                        const SpreadTerrainFeature edges=SpreadTerrainFeature.River|SpreadTerrainFeature.Road;
                        var flags=region.TileAt(ax,ay)&edges;
                        Assert.AreEqual(flags,next.TileAt(bx,by)&edges,$"{ground.ZoneID} {ax},{ay}");
                        bool road=(flags&SpreadTerrainFeature.Road)!=0;
                        bool water=(flags&SpreadTerrainFeature.River)!=0&&!road;
                        foreach(var tile in new[]{(z:ground,x:ax,y:ay),(z:neighbor,x:bx,y:by)})
                        {
                            Assert.AreEqual(water,tile.z.TileState.HasCoating(tile.x,tile.y,"water"));
                            Assert.AreEqual(road,tile.z.GetCell(tile.x,tile.y).Objects.Any(e=>e.BlueprintName=="RoadStone"));
                            if(road) Assert.False(tile.z.GetCell(tile.x,tile.y).Occupants.Any(e=>
                                !e.HasTag("Creature")&&(e.HasTag("Solid")||e.GetPart<PhysicsPart>()?.Solid==true)));
                        }
                    }
                }
            }
            var field=Ground(7,7);
            string source=RegionalSituations.SourceId(RegionalSituations.Find("gantry-grain"),seed);
            var approach=ConnectivityBuilder.FloodFill(field,0,0);
            foreach(string id in new[]{source,source+":1"})
            {
                var row=field.GetAllEntities().Single(e=>e.ID==id);
                var pos=field.GetEntityCell(row);
                Assert.AreEqual("Emberwheat",row.GetPart<FieldHarvestPart>().YieldBlueprint);
                Assert.False(row.GetPart<FieldHarvestPart>().Harvested);
                Assert.True(approach[pos.X,pos.Y]);
                Assert.False(field.TileState.HasCoating(pos.X,pos.Y,"water"));
            }
        }

        [TestCase(17,true)] [TestCase(17,false)] [TestCase(59,true)] [TestCase(59,false)]
        public void PlayerCanWalkFromTheGantryWayboardToThePruningPost(int seed,bool north)
        {
            using var scope=new HotbarSaveFixture(false,false);
            var manager=OverworldZoneManager.CreateDetached(GrovelandsCompositionTests.Factory(),seed,true);
            var exchange=manager.GetZone(GantryCompositionPlan.ZoneID);
            var board=exchange.GetEntityCell(exchange.GetReadOnlyEntities().Single(e=>e.BlueprintName=="GantryWayboard"));
            var stand=new[]{(1,0),(0,1),(-1,0),(0,-1)}.Select(d=>exchange.GetCell(board.X+d.Item1,board.Y+d.Item2))
                .First(c=>!c.BlocksMovement()
                && c.Objects.Any(e=>e.BlueprintName=="RoadStone"));
            bool Allowed(int x,int y)=> x==7&&y==8 || x==6&&y==6
                || (north? x==7&&(y==7||y==6) : x==6&&(y==8||y==7));
            SpreadTradeRoadTests.WalkPaving(manager,(7,8),(stand.X,stand.Y),(6,6),"CinderholdNoticeBoard",Allowed);
        }

        private static void SetDetachedEdition(OverworldZoneManager manager,int version)
        {
            var setEdition=typeof(WorldMap).GetMethod("SetSpreadGeographyVersion",
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            Assert.NotNull(setEdition);
            setEdition.Invoke(manager.WorldMap,new object[]{version});
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void ContinueKeepsTheEditionForVisitedAndUnvisitedApproaches(int version)
        {
            using var scope=new HotbarSaveFixture(false,false);
            var factory=GrovelandsCompositionTests.Factory();
            var manager=OverworldZoneManager.CreateDetached(factory,73,true);
            SetDetachedEdition(manager,version);
            var reverse=OverworldZoneManager.CreateDetached(factory,73,true);
            SetDetachedEdition(reverse,version);
            string south=WorldMap.ToZoneID(6,8),north=WorldMap.ToZoneID(7,6);
            var remembered=manager.GetZone(south);
            var actor=new Entity{ID="approach-traveler",BlueprintName="Player"};
            actor.SetTag("Player");Assert.True(remembered.AddEntity(actor,0,0));
            manager.SetActiveZone(remembered);
            var expectedNorth=reverse.GetZone(north);
            var expectedSouth=reverse.GetZone(south);
            using var stream=new MemoryStream();
            GameSessionState.Capture("approach","test",manager,null,actor).Save(new SaveWriter(stream));
            stream.Position=0;
            var loaded=GameSessionState.Load(new SaveReader(stream,factory));
            var resumed=loaded.ZoneManager;
            Assert.AreEqual(version,loaded.World?.GetIntProperty("SpreadRegionalGeographyVersion")??0);
            Assert.AreEqual(version>=2,resumed.WorldMap.SpreadGeography?.At(7,6)!=null);
            Assert.AreEqual(1,resumed.CachedZoneCount);
            SpreadGeographyPilotTests.AssertSameTerrain(expectedSouth,resumed.GetZone(south),"cached approach");
            SpreadGeographyPilotTests.AssertSameTerrain(expectedNorth,resumed.GetZone(north),"new approach after Continue");
        }
    }
}
