using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Storylets;
using NUnit.Framework;
using static CavesOfOoo.Tests.VillageChecks;

namespace CavesOfOoo.Tests
{
    public class LooseEndTests
    {
        const string Site = "Overworld.4.8.0";

        [TestCase(65)][TestCase(42)][TestCase(777)][TestCase(234)]
        public void LooseEndFourWorkroomsFourRacksAndFourFlatSeams(int seed)
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,seed,true);
            var z = world.GetZone(Site);
            var plan = GroveVillage.Weavers;
            Assert.AreSame(plan,GroveVillage.Current(z));
            Assert.AreEqual("Loose End",world.WorldMap.GetPOI(4,8).Name);
            Assert.True(GroveLaw.IsGroveGround(z));
            Assert.Null(z.UpperLayout);
            var all = z.GetAllEntities();
            Assert.AreEqual(10,all.Count(e=>e.HasTag("Creature")));
            Assert.False(all.Any(e=>e.HasPart<ConversationPart>() || e.HasPart<TraderPart>() || e.HasPart<QuestBeaconPart>()));
            Assert.AreEqual(4,all.Count(e=>e.HasPart<WellPart>()));
            Assert.AreEqual(4,all.Count(e=>e.HasPart<LightSourcePart>() && e.BlueprintName==plan.FixtureID));
            var points = Walk(z,(40,12));
            var wide = Walk(z,(40,12),1);
            var wood = GrovelandsCompositionPlan.ForFloor(z,seed);
            foreach (var mouth in new[] { (1,wood.WestY),(wood.NorthX,1),(78,wood.EastY),(wood.SouthX,23) })
                Assert.True(wide.Contains(mouth),mouth.ToString());
            bool Approach(int x,int y) => Steps.Any(d=>points.Contains((x+d.x,y+d.y)));
            for(int y=0;y<Zone.Height;y++)
            for(int x=0;x<Zone.Width;x++)
            {
                var c = z.GetCell(x,y);
                var key = plan.Mark(x,y);
                string at = $"{x},{y}";
                if (x==0 || y==0 || x==79 || y==24 || Dry(z,x,y))
                    Assert.True(points.Contains((x,y)),at);
                if (plan.Fixture(x,y)!=null)
                {
                    Assert.True(c.BlocksMovement(),at);
                    Assert.AreEqual(plan.Fixture(x,y),c.Objects.Single(e=>e.BlueprintName==plan.FixtureID)
                        .GetPart<RenderPart>().DisplayName,at);
                }
                if (plan.Resident(key)!=null || key=='~') Assert.True(Approach(x,y),at);
                if (key is 't' or 's' or '=') Assert.True(points.Contains((x,y)),at);
                if (key=='~') Assert.AreEqual("water",c.Objects.Single(e=>e.HasPart<WellPart>()).GetPart<LiquidPoolPart>().LiquidId);
            }
            foreach (int y in new[]{5,10,15,20})
            {
                string row = new string(Enumerable.Range(0,80).Select(x=>plan.Mark(x,y)).ToArray());
                StringAssert.IsMatch(@".*~.*ps{24,}t{4}\..*r{10,}",row);
                Assert.True(points.Contains((40,y)));
            }
        }

        [Test]
        public void LooseEndPeopleLastAndRemovedEquipmentStaysGone()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            var z = world.GetZone(Site);
            world.SetActiveZone(z);
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,40,12));
            Silent(GroveVillage.Weavers,z,player);
            var before = z.GetAllEntities().Where(e=>GroveVillage.Home(e)!=null).Select(e=>e.ID).ToArray();
            var fixture = z.GetCell(46,8).Objects.Single(e=>e.BlueprintName=="LooseEndFixture");
            Assert.True(z.RemoveEntity(fixture));
            z.GetCell(11,5).Objects.Single(e=>e.HasPart<WellPart>()).GetPart<LiquidPoolPart>().Volume=0;
            var loaded = RoundTrip(world,player,scope.Factory);
            var saved = loaded.GetZone(Site);
            Silent(GroveVillage.Weavers,saved,saved.GetAllEntities().Single(e=>e.HasTag("Player")));
            Assert.False(saved.GetCell(46,8).BlocksMovement());
            Assert.AreEqual(0,saved.GetCell(11,5).Objects.Single(e=>e.HasPart<WellPart>()).GetPart<LiquidPoolPart>().Volume);
            CollectionAssert.AreEquivalent(before,saved.GetAllEntities().Where(e=>GroveVillage.Home(e)!=null).Select(e=>e.ID));
        }

        [Test]
        public void LooseEndIsAbsentFromLegacyFieldsIncludingTheirRaisedPlots()
        {
            using var scope = new DensityLootTestScope();
            var world = OverworldZoneManager.CreateDetached(scope.Factory,65,true);
            world.WorldMap.SetPOI(4,8,null);
            var z = world.GetZone(Site);
            Assert.NotNull(z.UpperLayout);
            world.SetActiveZone(z);
            var player = scope.Factory.CreateEntity("Player");
            Assert.True(z.AddEntity(player,40,12));
            var loaded = RoundTrip(world,player,scope.Factory);
            var saved = loaded.GetZone(Site);
            Assert.Null(loaded.WorldMap.GetPOI(4,8));
            Assert.Null(GroveVillage.Current(saved));
            Assert.NotNull(saved.UpperLayout);
            Assert.True(saved.GetAllEntities().Any(e=>e.BlueprintName=="CompostRow"));
        }
    }
}
