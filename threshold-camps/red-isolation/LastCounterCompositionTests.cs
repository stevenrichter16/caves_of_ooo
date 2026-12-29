using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public class LastCounterCompositionTests
    {
        public const string Id="Overworld.18.18.0";
        [SetUp] public void LoadLoot()=>CinderholdCompositionTests.LoadLoot();
        [TearDown] public void ClearLoot()=>LootTableRegistry.ResetForTests();
        [Test] public void ExactFrontierIsDeterministicButNotAnAuthoredRoadOrRiver()
        {
            Assert.IsTrue(LastCounterCompositionPlan.IsSupportedZone(Id));
            Assert.AreEqual(LastCounterCompositionPlan.Create(Id,64).Signature(),LastCounterCompositionPlan.Create(Id,64).Signature());
            Assert.AreNotEqual(LastCounterCompositionPlan.Create(Id,64).Signature(),LastCounterCompositionPlan.Create(Id,1729).Signature());
            Assert.AreEqual(BiomeType.Beating,WorldMapAuthoring.BiomeAt(18,18));Assert.AreEqual(3,WorldMapAuthoring.TierAt(18,18));
            Assert.IsFalse(WorldMapAuthoring.IsRoad(18,18));Assert.IsFalse(WorldMapAuthoring.IsRiver(18,18));
        }
        [TestCase(null)] [TestCase("")] [TestCase("Overworld.18.18.1")] [TestCase("Overworld.018.18.0")]
        [TestCase("Overworld.19.18.0")] [TestCase("Overworld.19.19.0")] [TestCase("Overworld.5.17.0")]
        public void NeighboringAbandonedPostsNeverAcquireTheOccupiedProfile(string id)
        {Assert.IsFalse(LastCounterCompositionPlan.IsSupportedZone(id));Assert.Throws<ArgumentException>(()=>LastCounterCompositionPlan.Create(id,64));}
        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void WorkingWestAndQuietEastHaveDryConnectedFrontages(int seed)
        {
            var z=new Zone(Id);var b=new LastCounterCompositionBuilder(seed);Assert.AreEqual(1000,b.Priority);Assert.IsTrue(b.BuildZone(z,GrovelandsCompositionTests.Factory(),new Random(1)));var p=b.Plan;
            CollectionAssert.IsSubsetOf(new[]{"SupplyPost","RestShelter","WorkersHouse"},p.Rooms.Select(r=>r.Role));
            Assert.GreaterOrEqual(p.Rooms.Select(r=>r.Width*r.Height).Distinct().Count(),3);
            Assert.IsTrue(p.Rooms.All(r=>r.X+r.Width<58));
            var seen=FormationReachability.FloodFromWest(z);Assert.IsTrue(FormationReachability.FullyReached(z,seen));
            foreach(var r in p.Rooms)Assert.IsTrue(seen[r.DoorX,r.DoorY],r.Role);
            for(int y=0;y<25;y++)for(int x=0;x<80;x++)
            {
                Assert.AreEqual(1,z.GetCell(x,y).Objects.Count(e=>e.BlueprintName==p.GroundAt(x,y)));
                Assert.AreNotEqual("RoadStone",p.GroundAt(x,y));
                if(p.IsApproach(x,y)){Assert.IsFalse(z.GetCell(x,y).BlocksMovement());Assert.IsTrue(z.GenReservedCells.Contains((x,y)));}
                if(x>=62){Assert.IsFalse(p.IsInterior(x,y));Assert.IsTrue(p.IsReserved(x,y),"Eastern quiet field excludes initial population.");}
            }
            Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));Assert.IsFalse(z.GetCell(40,12).BlocksMovement());
        }
        [Test] public void NativeProfileHasOneRealEnvoyStockedChestFireAndExaminableSign()
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone(Id);var b=new LastCounterCompositionBuilder(64);Assert.IsTrue(b.BuildZone(z,f,new Random(1)));
            var late=new LastCounterProfileBuilder(b);Assert.AreEqual(3860,late.Priority);Assert.IsTrue(late.BuildZone(z,f,new Random(1)));
            foreach(string bp in new[]{"SaccharineEnvoy","LastCounterSign","Campfire","Chest"})Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName==bp),bp);
            var envoy=z.GetAllEntities().Single(e=>e.BlueprintName=="SaccharineEnvoy");Assert.AreEqual("SaccharineEnvoy_1",envoy.GetPart<ConversationPart>().ConversationID);Assert.AreEqual("EnvoyStock",envoy.GetPart<TraderPart>().StockTable);
            var sign=z.GetAllEntities().Single(e=>e.BlueprintName=="LastCounterSign");Assert.IsTrue(sign.GetPart<PhysicsPart>().Solid);Assert.NotNull(sign.GetPart<ExaminablePart>());Assert.IsNull(sign.GetPart<DestructiblePart>());
            var chest=z.GetAllEntities().Single(e=>e.BlueprintName=="Chest");var items=chest.GetPart<ContainerPart>().Contents;
            Assert.IsTrue(items.Any(e=>e.BlueprintName=="HealingTonic"));Assert.IsTrue(items.Any(e=>e.BlueprintName=="DriedMeat"));
            Assert.NotNull(z.GetAllEntities().Single(e=>e.BlueprintName=="Campfire").GetPart<CampfirePart>());
            var before=z.GetAllEntities().ToArray();Assert.IsFalse(late.BuildZone(z,f,new Random(2)));CollectionAssert.AreEquivalent(before,z.GetAllEntities());
        }
        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void FinalVillageRetainsNativeServicesButLeavesEasternApproachEmpty(int seed)
        {
            var z=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed).GetZone(Id);
            foreach(string bp in new[]{"SaccharineEnvoy","LastCounterSign","Merchant","Quartermaster","Elder"})Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName==bp),bp);
            Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));Assert.IsTrue(z.GetCell(40,12).Objects.Any(e=>e.BlueprintName=="Well"));
            foreach(var e in z.GetAllEntities().Where(e=>e.HasPart<BrainPart>()))Assert.Less(z.GetEntityCell(e).X,62);
            var places=z.GetAllEntities().Where(e=>new[]{"SaccharineEnvoy","LastCounterSign","Campfire","Chest","Well","Merchant"}.Contains(e.BlueprintName)).Select(z.GetEntityPosition).ToArray();
            foreach(var e in z.GetAllEntities().Where(e=>e.HasPart<BrainPart>()||e.HasTag("Creature")).ToArray())z.RemoveEntity(e);
            var seen=FormationReachability.FloodFromWest(z);Assert.IsTrue(FormationReachability.FullyReached(z,seen));
            foreach(var c in places)Assert.IsTrue(CinderholdCompositionTests.Neighbors(c.x,c.y).Any(n=>z.InBounds(n.x,n.y)&&seen[n.x,n.y]));
        }
    }
}
