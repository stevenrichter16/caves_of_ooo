using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using static CavesOfOoo.Tests.VillageChecks;

namespace CavesOfOoo.Tests
{
    public sealed class BroadstepTests
    {
        const string Site = "Overworld.1.7.0";

        [TestCase(65)][TestCase(18)][TestCase(234)][TestCase(777)]
        public void BroadstepKeepsBothBanksAndAnEmptyDiagonal(int seed)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var z = world.GetZone(Site);
            var plan = GroveVillage.Market;
            Assert.AreSame(plan,GroveVillage.Current(z));
            Assert.AreEqual("Broadstep",world.WorldMap.GetPOI(1,7).Name);
            Assert.True(GroveLaw.IsGroveGround(z));
            Assert.True(z.HasSpringwell);
            var objects = z.GetAllEntities();
            Assert.AreEqual(10,objects.Count(e=>e.HasTag("Creature")));
            Assert.AreEqual(1,objects.Count(e=>e.HasPart<WellPart>()));
            Assert.False(objects.Any(e=>e.HasPart<ConversationPart>() || e.HasPart<TraderPart>() || e.HasPart<QuestBeaconPart>()));
            var low = GroveRoutes.Dry(z,z.GetCell(40,12),true);
            var all = GroveRoutes.Dry(z,z.GetCell(40,12),false);
            Assert.AreEqual(4,GroveRoutes.Feet(z).Length);
            foreach (var foot in GroveRoutes.Feet(z))
            {
                Assert.True(low.Contains(foot));
                Assert.True(z.UpperLayout.TryStair(foot.X,foot.Y,out var at));
                var top = z.GetCell(at.x,at.y,WalkLevel.Upper);
                Assert.AreSame(top,z.StepDestination(foot,at.x,at.y));
                Assert.AreSame(foot,z.StepDestination(top,foot.X,foot.Y));
                Assert.True(all.Contains(top));
            }
            for (int x=0;x<80;x++)
            {
                int width=0;
                for (int y=0;y<25;y++)
                {
                    string at=$"{x},{y}";
                    var lower=z.GetCell(x,y);
                    var deck=z.GetCell(x,y,WalkLevel.Upper);
                    Cell c=deck??lower;
                    // The slope is one in four. Allow eight cells measured
                    // across the strip, even between integer centre lines.
                    if (Math.Abs(4*(y-12)+Math.Clamp(x,7,73)-40) <= 16)
                    {
                        Assert.Null(deck,at);
                        Assert.True(low.Contains(c),at);
                        Assert.AreEqual(1,c.Objects.Count,at);
                        Assert.AreEqual("Grass",c.Objects[0].BlueprintName,at);
                        width++;
                    }
                    if (x<2 || x>=78 || y<2 || y>=23) Assert.True(low.Contains(c),at);
                    if (plan.Fixture(x,y)!=null)
                    {
                        Assert.True(c.BlocksMovement(),at);
                        Assert.AreEqual(plan.Fixture(x,y),c.Objects.Single(e=>e.BlueprintName==plan.FixtureID)
                            .GetPart<RenderPart>().DisplayName,at);
                    }
                    if (plan.Resident(plan.Mark(x,y))!=null || plan.Mark(x,y)=='~')
                        Assert.True(Steps.Any(d=>all.Contains(z.GetCell(x+d.x,y+d.y,c.Level))),at);
                    if (deck != null && !deck.BlocksMovement()) Assert.True(all.Contains(deck),at);
                }
                Assert.GreaterOrEqual(width,8,$"column {x}");
            }
        }

        [Test]
        public void TheMarketKeepsItsUpperOwnersAndBothFlightsAfterLoad()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z = world.GetZone(Site);
            world.SetActiveZone(z);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,40,12));
            Silent(GroveVillage.Market,z,player);
            var pitch=z.GetCell(48,18,WalkLevel.Upper);
            Assert.True(z.RemoveEntity(pitch.Objects.Single(e=>e.BlueprintName=="BroadstepFixture")));
            Assert.True(z.MoveEntity(player,33,9));
            Assert.True(MovementSystem.TryMove(player,z,0,-1));
            Assert.AreEqual(WalkLevel.Upper,z.LevelOf(player));
            var homes=z.GetAllEntities().Where(e=>GroveVillage.Home(e)!=null).Select(e=>(e.ID,z.LevelOf(e))).ToArray();
            var saved=RoundTrip(world,player,scope.Factory).GetZone(Site);
            var you=saved.GetAllEntities().Single(e=>e.HasTag("Player"));
            Assert.True(saved.HasSpringwell);
            Assert.AreEqual(4,GroveRoutes.Feet(saved).Length);
            Assert.AreEqual(WalkLevel.Upper,saved.LevelOf(you));
            Assert.True(MovementSystem.TryMove(you,saved,0,1));
            Assert.AreEqual(WalkLevel.Ground,saved.LevelOf(you));
            Assert.False(saved.GetCell(48,18,WalkLevel.Upper).BlocksMovement());
            CollectionAssert.AreEquivalent(homes,saved.GetAllEntities().Where(e=>GroveVillage.Home(e)!=null)
                .Select(e=>(e.ID,saved.LevelOf(e))));
            Silent(GroveVillage.Market,saved,you);
        }

        [Test]
        public void PreMarketSpringRemainsAnOrdinarySpringBank()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            world.WorldMap.SetPOI(1,7,null);
            var z = world.GetZone(Site);
            Assert.True(z.HasSpringwell);
            world.SetActiveZone(z);
            var player=scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,40,12));
            var saved=RoundTrip(world,player,scope.Factory).GetZone(Site);
            Assert.Null(GroveVillage.Current(saved));
            Assert.True(saved.HasSpringwell);
            Assert.AreEqual(2,GroveRoutes.Feet(saved).Length);
            Assert.False(saved.GetAllEntities().Any(e=>GroveVillage.Home(e)!=null));
        }
    }
}
