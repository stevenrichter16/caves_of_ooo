using System;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public class MarrowstyeCompositionTests
    {
        public const string Id="Overworld.12.12.0";
        [Test] public void PlanIsExactDeterministicAndChangesFunctionalArchitectureAcrossSeeds()
        {
            Assert.IsTrue(MarrowstyeCompositionPlan.IsSupportedZone(Id));Assert.AreEqual(MarrowstyeCompositionPlan.Create(Id,64).Signature(),MarrowstyeCompositionPlan.Create(Id,64).Signature());
            Assert.AreNotEqual(MarrowstyeCompositionPlan.Create(Id,64).Signature(),MarrowstyeCompositionPlan.Create(Id,1729).Signature());
            Assert.AreEqual(BiomeType.Spread,WorldMapAuthoring.BiomeAt(12,12));Assert.IsTrue(WorldMapAuthoring.IsRoad(12,12));Assert.IsFalse(WorldMapAuthoring.IsRiver(12,12));
        }
        [TestCase(null)] [TestCase("")] [TestCase("Overworld.12.12.1")] [TestCase("Overworld.12.012.0")]
        [TestCase("Overworld.17.5.0")] [TestCase("Overworld.15.6.0")]
        public void ForeignSitesAndDepthsCannotUseIntakePlan(string id)
        {Assert.IsFalse(MarrowstyeCompositionPlan.IsSupportedZone(id));Assert.Throws<ArgumentException>(()=>MarrowstyeCompositionPlan.Create(id,64));}
        [TestCase(1)] [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void IntakeHasFourDistinctWingsAndDryAccessibleHaulAisles(int seed)
        {
            var z=new Zone(Id);var b=new MarrowstyeCompositionBuilder(seed);Assert.IsTrue(b.BuildZone(z,GrovelandsCompositionTests.Factory(),new Random(1)));var p=b.Plan;
            CollectionAssert.IsSubsetOf(new[]{"IntakeHall","SupplyWing","DomesticWing","DisusedWing"},p.Rooms.Select(r=>r.Role));
            Assert.GreaterOrEqual(p.Rooms.Select(r=>r.Width*r.Height).Distinct().Count(),3);
            Assert.AreEqual(2,z.GetAllEntities().Count(e=>e.BlueprintName=="SaltCuredBody"));Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));
            var reached=FormationReachability.FloodFromWest(z);
            foreach(var r in p.Rooms){Assert.IsTrue(reached[r.DoorX,r.DoorY]);Assert.IsTrue(p.IsApproach(r.DoorX,r.DoorY));}
            for(int y=0;y<25;y++)for(int x=0;x<80;x++)
            {
                Assert.AreEqual(1,z.GetCell(x,y).Objects.Count(e=>e.BlueprintName==p.GroundAt(x,y)));
                if(p.IsApproach(x,y)){Assert.IsFalse(z.GetCell(x,y).BlocksMovement());Assert.IsTrue(z.GenReservedCells.Contains((x,y)));}
                if(p.IsInterior(x,y))Assert.AreEqual("StoneFloor",p.GroundAt(x,y));
            }
            Assert.IsTrue(FormationReachability.FullyReached(z,reached));Assert.IsFalse(z.GetCell(40,12).BlocksMovement());Assert.IsFalse(p.IsInterior(40,12));
        }
        [Test] public void LateNativeIntakeHasTwoCoffersOneClerkAndNoInventedStorageOrCuringParts()
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone(Id);var b=new MarrowstyeCompositionBuilder(64);Assert.IsTrue(b.BuildZone(z,f,new Random(1)));var late=new MarrowstyeProfileBuilder(b);
            Assert.AreEqual(3860,late.Priority);Assert.IsTrue(late.BuildZone(z,f,new Random(1)));
            Assert.AreEqual(2,z.GetAllEntities().Count(e=>e.BlueprintName=="StoneCoffer"));Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName=="FilerClerk"));
            foreach(var e in z.GetAllEntities().Where(e=>e.BlueprintName=="StoneCoffer"||e.BlueprintName=="SaltCuredBody"))
            {Assert.IsNull(e.GetPart<ContainerPart>());Assert.IsNull(e.GetPart<DestructiblePart>());Assert.IsFalse(HandlingService.IsCarryable(e));Assert.IsFalse(HandlingService.IsThrowable(e));}
            Assert.IsFalse(z.GetAllEntities().Any(e=>e.BlueprintName=="PaleCurator"));var before=z.GetAllEntities().ToArray();Assert.IsFalse(late.BuildZone(z,f,new Random(1)));CollectionAssert.AreEquivalent(before,z.GetAllEntities());
        }
        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void ActualManagerPreservesIntakeAndGenericServiceFrontagesAfterPopulation(int seed)
        {
            var z=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed).GetZone(Id);var p=MarrowstyeCompositionPlan.Create(Id,seed);
            foreach(var bp in new[]{"FilerClerk","Merchant","Quartermaster","Elder"})Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName==bp),bp);
            Assert.AreEqual(2,z.GetAllEntities().Count(e=>e.BlueprintName=="StoneCoffer"));Assert.AreEqual(2,z.GetAllEntities().Count(e=>e.BlueprintName=="SaltCuredBody"));
            Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));Assert.IsTrue(z.GetCell(40,12).Objects.Any(e=>e.BlueprintName=="Well"));
            var services=z.GetAllEntities().Where(e=>new[]{"FilerClerk","Merchant","Quartermaster","Well","Shrine","StoneCoffer","SaltCuredBody"}.Contains(e.BlueprintName)).Select(e=>z.GetEntityPosition(e)).ToArray();
            foreach(var e in z.GetAllEntities().Where(e=>e.HasPart<BrainPart>()||e.HasTag("Creature")).ToArray())z.RemoveEntity(e);
            var reach=FormationReachability.FloodFromWest(z);foreach(var room in p.Rooms)Assert.IsTrue(reach[room.DoorX,room.DoorY]);
            Assert.IsTrue(FormationReachability.FullyReached(z,reach));
            foreach(var c in services)Assert.IsTrue(new[]{(-1,0),(1,0),(0,-1),(0,1)}.Any(d=>z.InBounds(c.x+d.Item1,c.y+d.Item2)&&reach[c.x+d.Item1,c.y+d.Item2]),"Service frontage "+c);
        }
    }
}
