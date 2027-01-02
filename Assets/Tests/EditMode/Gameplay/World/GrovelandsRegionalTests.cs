using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public class GrovelandsRegionalTests
    {
        static IEnumerable<GrovelandsCompositionPlan> Plans(int seed)
        {
            var map = WorldGenerator.Generate(seed);
            var atlas = new GrovelandsAtlas(map);
            for (int y = 0; y < WorldMap.Height; y++)
            for (int x = 0; x < WorldMap.Width; x++)
            {
                string id = WorldMap.ToZoneID(x, y);
                if (GrovelandsCompositionPlan.IsWildernessZone(id) && map.GetPOI(x, y) == null)
                    yield return GrovelandsCompositionPlan.Create(id, seed, Formation.None, atlas);
            }
        }

        // Independent of the name of a layout. A renamed straight road
        // or a tiny movement inside the old three-cell stroke won't pass.
        static int Departure(GrovelandsCompositionPlan p, int x, int y)
        {
            int length = Math.Max(Math.Abs(p.FocalX-x), Math.Abs(p.FocalY-y));
            int off = 0;
            for (int i = 0; i < length; i++)
            {
                double t = (double)i / length;
                if (!p.IsApproach((int)Math.Round(x + (p.FocalX-x)*t),
                                  (int)Math.Round(y + (p.FocalY-y)*t))) off++;
            }
            return off;
        }

        [TestCase(65), TestCase(17), TestCase(-123)]
        public void MostCrossingsLeaveTheOldFourSpokesOnMultipleArms(int seed)
        {
            var sites = Plans(seed).ToList();
            int varied = 0;
            foreach (var p in sites)
            {
                var changes = new[] { Departure(p, 0, p.WestY), Departure(p, Zone.Width-1, p.EastY),
                    Departure(p, p.NorthX, 0), Departure(p, p.SouthX, Zone.Height-1) };
                if (changes.Count(n => n >= 3) >= 2) varied++;
            }
            Assert.Greater(3 * varied, 2 * sites.Count, "The four-way crossroads is dominating the region.");
        }

        [Test]
        public void AtlasSeparatesLandmarksAndNeverAssignsAnOccupiedSite()
        {
            var pairs = new HashSet<(Formation,GroveLayout)>();
            for (int seed = 0; seed < 128; seed++)
            {
                var map = WorldGenerator.Generate(seed);
                var atlas = new GrovelandsAtlas(map);
                // Villages occupy pre-existing draws. Check both
                // the original distribution and every surviving assignment.
                var prior = WorldGenerator.Generate(seed);
                foreach (var village in GroveVillage.InOrder) prior.SetPOI(village.X,village.Y,null);
                var oldWood = new GrovelandsAtlas(prior);
                var market = GroveVillage.Market;
                var lost = oldWood.At(market.X,market.Y).Layout;
                int moved = 0, otherExamples = 0;
                var counts = new int[5];
                var shapes = new HashSet<GroveLayout>();
                var large = new List<(int x,int y)>();
                for (int y = 0; y < WorldMap.Height; y++)
                for (int x = 0; x < WorldMap.Width; x++)
                {
                    var id = WorldMap.ToZoneID(x,y);
                    var site = atlas.At(x,y);
                    bool wilderness = GrovelandsCompositionPlan.IsWildernessZone(id) && map.GetPOI(x,y)==null;
                    if (site.Current != wilderness) Assert.Fail($"Wrong site at {id} in seed {seed}");
                    if (!GroveVillage.At(x,y))
                    {
                        var original = oldWood.At(x,y);
                        if (original.Layout == lost) otherExamples++;
                        if (!original.Equals(site))
                        {
                            Assert.True(original.Current && site.Current && map.GetPOI(x,y)==null,id);
                            Assert.AreEqual(original.Prominence,site.Prominence,id);
                            Assert.AreEqual(lost,site.Layout,id);
                            moved++;
                        }
                    }
                    if (!site.Current) continue;
                    counts[(int)site.Prominence]++;
                    shapes.Add(site.Layout);
                    pairs.Add((FormationSelector.For(BiomeType.Grovelands,id),site.Layout));
                    if (x>0 && atlas.At(x-1,y).Layout == site.Layout ||
                        y>0 && atlas.At(x,y-1).Layout == site.Layout)
                        Assert.Fail($"Repeated {site.Layout} at {id} in seed {seed}");
                    if (site.Prominence<GroveProminence.Major) continue;
                    if (large.Any(p => Math.Abs(p.x-x)+Math.Abs(p.y-y)<3))
                        Assert.Fail($"Crowded landmarks at {id} in seed {seed}");
                    large.Add((x,y));
                }
                Assert.AreEqual(otherExamples==0 ? 1 : 0,moved,"last example in seed "+seed);
                Assert.AreEqual(12,shapes.Count,"seed "+seed);
                foreach (var village in GroveVillage.InOrder)
                {
                    var was = oldWood.At(village.X,village.Y);
                    Assert.True(was.Current,village.Id);
                    Assert.True(village.Present(map),village.Id);
                    counts[(int)was.Prominence]++;
                }
                int n = counts.Sum();
                for (int i = 0; i < counts.Length; i++)
                    Assert.AreEqual(new[]{.35,.30,.20,.10,.05}[i]*n,counts[i],1.1,"seed "+seed);
            }
            Assert.AreEqual(48,pairs.Count,"Every formation can express each of the twelve layouts.");
        }

        [TestCase(65), TestCase(-123)]
        public void BothSidesOfEveryBoundaryAgreeOnDaylightAndTheThreeCellMouth(int seed)
        {
            var sites = Plans(seed).ToDictionary(p => (p.WorldX,p.WorldY));
            foreach (var p in sites.Values)
            {
                if (sites.TryGetValue((p.WorldX+1,p.WorldY),out var east))
                {
                    Assert.AreEqual(p.East.Use,east.West.Use,p.ZoneID);
                    for (int y=0;y<=Zone.Height;y++)
                        Assert.AreEqual(p.Canopy(Zone.Width,y),east.Canopy(0,y),p.ZoneID);
                    for (int y=0;y<Zone.Height;y++)
                    {
                        Assert.AreEqual(Math.Abs(y-p.EastY)<=1,p.IsApproach(Zone.Width-1,y),p.ZoneID);
                        Assert.AreEqual(p.IsApproach(Zone.Width-1,y),east.IsApproach(0,y),p.ZoneID);
                    }
                }
                if (sites.TryGetValue((p.WorldX,p.WorldY+1),out var south))
                {
                    Assert.AreEqual(p.South.Use,south.North.Use,p.ZoneID);
                    for (int x=0;x<=Zone.Width;x++)
                        Assert.AreEqual(p.Canopy(x,Zone.Height),south.Canopy(x,0),p.ZoneID);
                    for (int x=0;x<Zone.Width;x++)
                    {
                        Assert.AreEqual(Math.Abs(x-p.SouthX)<=1,p.IsApproach(x,Zone.Height-1),p.ZoneID);
                        Assert.AreEqual(p.IsApproach(x,Zone.Height-1),south.IsApproach(x,0),p.ZoneID);
                    }
                }
            }
        }

        [Test]
        public void WildernessIncludesUnmarkedGroundAndMoreFootpathsThanCartWays()
        {
            int count=0, clear=0, through=0, faint=0, cart=0;
            for(int seed=1;seed<=24;seed++)
            foreach(var p in Plans(seed))
            {
                int used=0;
                foreach(var entry in new[] { p.West,p.North,p.East,p.South })
                {
                    Assert.True(p.IsApproach(entry.X,entry.Y),p.ZoneID);
                    Assert.True(p.IsApproach(entry.BendX,entry.BendY),p.ZoneID);
                    if(entry.Use==GrovelandsCompositionPlan.Traffic.None) continue;
                    if(entry.Use<=GrovelandsCompositionPlan.Traffic.Foot) faint++;
                    if(entry.Use==GrovelandsCompositionPlan.Traffic.Cart) cart++;
                    used++;
                }
                if (used==0) clear++;
                if (used==2) through++;
                count++;
            }
            Assert.Greater(clear,count/6);
            Assert.Greater(through,count/7);
            Assert.Greater(cart,0);
            Assert.Greater(faint,cart*2);
        }

        [Test]
        public void EverySharedRoadCarriesThePlayerAcrossAndBackWithoutMovingTheArrival()
        {
            const int seed=65;
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var player = scope.Factory.CreateEntity("Player");
            var sites = Plans(seed).ToDictionary(p => (p.WorldX,p.WorldY));
            // Include every former wilderness edge with the real cast present.
            foreach (var village in GroveVillage.InOrder)
            {
                var floor = world.GetZone(village.Id);
                Assert.AreSame(village,GroveVillage.Current(floor));
                sites.Add((village.X,village.Y),GrovelandsCompositionPlan.ForFloor(floor,seed));
            }
            int crossings=0;
            foreach (var p in sites.Values)
            {
                if (sites.TryGetValue((p.WorldX+1,p.WorldY),out var east))
                    Cross(p,east,TransitionDirection.East,TransitionDirection.West,Zone.Width-1,p.EastY,0,east.WestY);
                if (sites.TryGetValue((p.WorldX,p.WorldY+1),out var south))
                    Cross(p,south,TransitionDirection.South,TransitionDirection.North,p.SouthX,Zone.Height-1,south.NorthX,0);
            }
            Assert.Greater(crossings,sites.Count);

            void Cross(GrovelandsCompositionPlan a, GrovelandsCompositionPlan b, TransitionDirection to,
                TransitionDirection back, int ax, int ay, int bx, int by)
            {
                var from=world.GetZone(a.ZoneID);
                Assert.True(from.AddEntity(player,ax,ay),a.ZoneID);
                var away=ZoneTransitionSystem.TransitionPlayer(player,from,to,ax,ay,world,world.WorldMap);
                Assert.True(away.Success,away.ErrorReason);
                Assert.AreEqual((b.ZoneID,bx,by),(away.NewZone.ZoneID,away.NewPlayerX,away.NewPlayerY));
                var home=ZoneTransitionSystem.TransitionPlayer(player,away.NewZone,back,bx,by,world,world.WorldMap);
                Assert.True(home.Success,home.ErrorReason);
                Assert.AreEqual((a.ZoneID,ax,ay),(home.NewZone.ZoneID,home.NewPlayerX,home.NewPlayerY));
                home.NewZone.RemoveEntity(player);
                crossings++;
            }
        }

        [TestCase(65), TestCase(17), TestCase(-123)]
        public void EldersAreRareAndLeaveTheEntireBackdropClear(int seed)
        {
            int count = 0;
            foreach (var p in Plans(seed))
            {
                if (p.Elder is not { } root) continue;
                count++;
                Assert.AreEqual(GroveLayout.Monument,p.Site.Layout);
                Assert.AreNotEqual("young fringe",p.Character,p.ZoneID);
                Assert.AreEqual("Tree",p.PlantingAt(root.x,root.y));
                for (int y=0;y<=root.y;y++)
                for (int x=root.x-4;x<=root.x+4;x++)
                {
                    if ((x,y)!=root) Assert.AreNotEqual("Tree",p.PlantingAt(x,y),p.ZoneID);
                    if (Math.Abs(x-root.x)<=1) Assert.False(p.IsApproach(x,y),p.ZoneID);
                }
            }
            Assert.That(count, Is.InRange(1,3));
        }

        [Test]
        public void CrowdedInsideBendStillHasAStockedShelfAndTwoWaysDown()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,90,true);
            var z = world.GetZone("Overworld.3.9.0");
            Assert.True(z.HasSporewalk);
            var feet = GroveRoutes.Feet(z);
            Assert.That(feet.Length, Is.EqualTo(2).Or.EqualTo(4));
            var low = GroveRoutes.Dry(z,z.GetCell(0,GrovelandsCompositionPlan.ForFloor(z,90).WestY),true);
            Assert.True(feet.All(low.Contains));
            Assert.True(z.GetReadOnlyEntities().Any(e => z.LevelOf(e)==WalkLevel.Upper &&
                                                          e.GetPart<ContainerPart>()?.Contents.Count>0));
        }

        [TestCase(9,1,5), TestCase(18,0,8), TestCase(30,0,0), TestCase(45,5,0)]
        [TestCase(51,0,1), TestCase(90,1,5), TestCase(36,1,5)]
        [TestCase(35,2,6), TestCase(50,2,6), TestCase(59,1,1)]
        [TestCase(21,0,3), TestCase(31,2,0)]
        [TestCase(13,6,5), TestCase(32,0,3)]
        // A cave and a gatherer's camp at the end of a one-cell dry neck.
        [TestCase(221768993,5,0), TestCase(-2143202395,1,5), TestCase(371702347,0,8)]
        // A solid log behind another log, or behind a resident.
        [TestCase(-1567022294,0,1), TestCase(-886066374,1,7)]
        [TestCase(80,5,6)] // The west edge of a shelf can surround a speaker.
        [TestCase(-239601976,0,6), TestCase(1699381778,0,3)]
        // The western shoulder is inside a fork or against a trapper wall.
        [TestCase(-1773655701,6,3), TestCase(1122686553,7,0), TestCase(1327304196,0,5)]
        [TestCase(1327304196,1,0)]
        // The working row needs both stairs behind it. The eastern repair
        // allotment and the populated bay in front must remain untouched.
        [TestCase(-1214136503,2,6), TestCase(-1863348163,2,6)]
        [TestCase(1186821415,2,6), TestCase(1418338879,2,6)]
        [TestCase(-1302807709,0,4), TestCase(536615170,0,4)]
        [TestCase(1053986363,4,0), TestCase(384739193,1,1)]
        public void TightBanksKeepTheStairsCampAndHarvestInDryReach(int seed,int x,int y)
        {
            using var scope=new DensityLootTestScope();
            var world=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            if (x==1 && y==7) world.WorldMap.SetPOI(x,y,null); // Legacy wilderness stair fit.
            var z=world.GetZone(WorldMap.ToZoneID(x,y));
            var p=GrovelandsCompositionPlan.ForFloor(z,seed);
            Assert.True(p.Site.Current);
            Assert.NotNull(z.UpperLayout);
            var origin=z.GetCell(0,p.WestY);
            var low=GroveRoutes.Dry(z,origin,true);
            var all=GroveRoutes.Dry(z,origin,false);
            var feet=GroveRoutes.Feet(z);
            Assert.That(feet.Length,Is.EqualTo(2).Or.EqualTo(4));
            Assert.True(feet.All(low.Contains));
            Assert.True(low.Contains(z.GetCell(79,p.EastY)));
            Assert.True(low.Contains(z.GetCell(p.NorthX,0)));
            Assert.True(low.Contains(z.GetCell(p.SouthX,24)));
            var owners=z.GetReadOnlyEntities();
            foreach(var e in owners)
            {
                var c=z.GetEntityCell(e);
                if(e.HasPart<StairsDownPart>()) Assert.True(low.Contains(c));
                if(e.BlueprintName is not ("HollowLog" or "Sack" or "WovenBasket" or "ChoirTendril" or
                    "Bedroll" or "GroveRedGrowth" or "GroveSeep" or "GroveSign" or "CompostCache" or
                    "SmithAnvil" or "Warhammer")) continue;
                Assert.True(GroveRoutes.Steps.Any(d=>all.Contains(z.GetCell(c.X+d.dx,c.Y+d.dy,c.Level))),
                    $"{e.BlueprintName} at {c.X},{c.Y} on {c.Level}");
            }
            if(p.Fen!=null)
                Assert.AreEqual(p.Fen.Harvest.Count,owners.Count(e=>e.BlueprintName=="GroveRedGrowth"));
        }

        [Test]
        public void ReplacingTheMapReplansOnlyGroundNotYetVisited()
        {
            const int seed=65;
            using var scope=new DensityLootTestScope();
            var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var home=manager.GetZone("Overworld.6.5.0");
            var earlier=GroveSite.Read(home);
            var replacement=WorldGenerator.Generate(seed);
            replacement.Tiles[0,0]=BiomeType.Beating;
            var fresh=new GrovelandsAtlas(replacement);
            var changed=Plans(seed).First(p=>p.ZoneID!=home.ZoneID &&
                fresh.At(p.WorldX,p.WorldY).Current && fresh.At(p.WorldX,p.WorldY).Layout!=p.Site.Layout);
            manager.ReplaceLoadedOverworldState(replacement,null,null);
            var discovered=manager.GetZone(changed.ZoneID);
            Assert.AreEqual(fresh.At(changed.WorldX,changed.WorldY).Layout,GroveSite.Read(discovered).Layout);
            Assert.AreEqual(earlier.Layout,GroveSite.Read(manager.GetZone(home.ZoneID)).Layout);
        }

        [Test]
        public void FreshSiteSurvivesContinueAndMissingMarkKeepsTheOldCrossing()
        {
            const string id = "Overworld.6.5.0";
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var zone = world.GetZone(id);
            world.SetActiveZone(zone);
            var p = GrovelandsCompositionPlan.ForFloor(zone,65);
            Assert.True(p.Site.Current);
            Assert.AreEqual(GrovelandsCompositionPlan.Create(id,65).Signature(),p.Signature());
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(zone.AddEntity(player,0,p.WestY));
            using var stream = new System.IO.MemoryStream();
            GameSessionState.Capture("grove","test",world,null,player).Save(new SaveWriter(stream));
            stream.Position=0;
            var loaded = GameSessionState.Load(new SaveReader(stream,scope.Factory)).ZoneManager.GetZone(id);
            var restored = GrovelandsCompositionPlan.ForFloor(loaded,65);
            Assert.AreEqual(p.Site.Layout,restored.Site.Layout);
            Assert.AreEqual(p.Site.Prominence,restored.Site.Prominence);
            Assert.AreEqual(p.West,restored.West);
            Assert.AreEqual(p.East,restored.East);
            Assert.AreEqual(p.North,restored.North);
            Assert.AreEqual(p.South,restored.South);
            Assert.AreEqual(p.Signature(),restored.Signature());
            var previous = GrovelandsCompositionPlan.ForFloor(new Zone(id),65);
            Assert.False(previous.Site.Current);
            Assert.AreEqual(0,Departure(previous,0,previous.WestY));
            Assert.AreEqual(0,Departure(previous,previous.NorthX,0));
            Assert.AreNotEqual(p.Signature(),previous.Signature());
        }
    }
}
