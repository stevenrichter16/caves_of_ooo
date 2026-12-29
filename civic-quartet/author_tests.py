from pathlib import Path
import uuid,shutil
r=Path('/Users/steven/caves-of-ooo')
def write(rel,content,meta):
 p=r/rel;p.write_text(content)
 s=(r/meta).read_text();import re
 p.with_suffix(p.suffix+'.meta').write_text(re.sub(r'guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,s))
write('Assets/Tests/EditMode/Gameplay/World/GantryCompositionTests.cs',r'''using System;
using System.Linq;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public class GantryCompositionTests
    {
        public const string Id="Overworld.7.8.0";
        public static EntityFactory Factory()=>GrovelandsCompositionTests.Factory();
        [SetUp] public void Load()=>CinderholdCompositionTests.LoadLoot();
        [TearDown] public void Reset()=>LootTableRegistry.ResetForTests();
        [Test] public void NativeRoadCrossingKeepsItsActualMapAndExplicitProfile()
        {
            var m=new OverworldZoneManager(Factory(),64);var poi=m.WorldMap.GetPOI(7,8);
            Assert.AreEqual("CrossroadsExchange",GantryCompositionPlan.ProfileID);Assert.AreEqual(GantryCompositionPlan.ProfileID,poi.Profile);
            Assert.AreEqual(POIType.Village,poi.Type);Assert.AreEqual(BiomeType.Spread,WorldMapAuthoring.BiomeAt(7,8));Assert.AreEqual(1,WorldMapAuthoring.TierAt(7,8));
            Assert.IsTrue(WorldMapAuthoring.IsRoad(7,8));Assert.IsFalse(WorldMapAuthoring.IsRiver(7,8));
            Assert.AreEqual(GantryCompositionPlan.Create(Id,64).Signature(),GantryCompositionPlan.Create(Id,64).Signature());
            Assert.AreNotEqual(GantryCompositionPlan.Create(Id,64).Signature(),GantryCompositionPlan.Create(Id,1729).Signature());
        }
        [TestCase(null)][TestCase("")][TestCase("Overworld.7.8.1")][TestCase("Overworld.07.8.0")]
        [TestCase("Overworld.7.08.0")][TestCase("Overworld.7.8.00")][TestCase("overworld.7.8.0")][TestCase("Overworld.7.8.0 ")][TestCase("Overworld.8.8.0")]
        public void OnlyTheExactFreshSurfaceAddressIsClaimed(string id)
        {Assert.IsFalse(GantryCompositionPlan.IsSupportedZone(id));Assert.Throws<ArgumentException>(()=>GantryCompositionPlan.Create(id,64));}
        [TestCase(64)][TestCase(1729)][TestCase(729490642)]
        public void CrossingConnectsFourUnequalWorkingRoomsAndLeavesPublicSpace(int seed)
        {
            var z=new Zone(Id);var b=new GantryCompositionBuilder(seed);Assert.IsTrue(b.BuildZone(z,Factory(),new Random(1)));Assert.AreEqual(1000,b.Priority);
            var p=b.Plan;Assert.AreSame(z,b.RealizedZone);CollectionAssert.AreEquivalent(new[]{"ExchangeFloor","RegistryOffice","CaravanRest","Household"},p.Rooms.Select(r=>r.Role));
            Assert.GreaterOrEqual(p.Rooms.Select(r=>r.Width*r.Height).Distinct().Count(),3);
            var reach=DrownedLedgerCompositionTests.DryReach(z);DrownedLedgerCompositionTests.AssertFourDirections(reach);int open=0;
            for(int y=0;y<25;y++)for(int x=0;x<80;x++)
            {
                Assert.AreEqual(1,z.GetCell(x,y).Objects.Count(e=>e.BlueprintName==p.GroundAt(x,y)));
                Assert.AreEqual(p.IsInterior(x,y),z.GetCell(x,y).IsInterior);
                if(p.IsApproach(x,y)){Assert.IsTrue(reach.Contains((x,y)));Assert.IsFalse(z.GetCell(x,y).BlocksMovement());Assert.IsTrue(z.GenReservedCells.Contains((x,y)));}
                if(!p.IsInterior(x,y)&&p.ObjectAt(x,y)==null)open++;
            }
            Assert.Greater(open,800);Assert.IsTrue(p.IsReserved(40,12));Assert.IsNull(p.ObjectAt(40,12));
            foreach(var room in p.Rooms){Assert.IsTrue(reach.Contains((room.DoorX,room.DoorY)));Assert.IsTrue(p.IsApproach(room.DoorX,room.DoorY));}
            Assert.IsTrue(z.GetAllEntities().Any(e=>e.BlueprintName=="GantryRegistryDesk"));Assert.IsTrue(z.GetAllEntities().Any(e=>e.BlueprintName=="GantryExchangeCounter"));
            Assert.IsTrue(z.GetAllEntities().Any(e=>e.BlueprintName=="Bed"));Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));
        }
        [Test] public void DifferentFormationNamesChangeActualRoleRelationships()
        {
            var names=new HashSet<string>();var pairs=new HashSet<string>();
            foreach(int seed in Enumerable.Range(0,64))
            {
                var p=GantryCompositionPlan.Create(Id,seed);names.Add(p.FormationName);
                var ex=p.Rooms.Single(r=>r.Role=="ExchangeFloor");var rest=p.Rooms.Single(r=>r.Role=="CaravanRest");
                pairs.Add((ex.X<40)+":"+(ex.Y<12)+":"+(rest.Y<12));
            }
            Assert.AreEqual(3,names.Count);Assert.AreEqual(3,pairs.Count,"Formation labels must represent different useful adjacencies, not wall jitter.");
        }
        [Test] public void ProfilePublishesRealOrdinaryClerkAndHospitalityOnlyOnce()
        {
            var f=Factory();var z=new Zone(Id);var b=new GantryCompositionBuilder(64);Assert.IsTrue(b.BuildZone(z,f,new Random(1)));
            Assert.IsFalse(z.GetAllEntities().Any(e=>e.BlueprintName=="GantryRegistrar"));var profile=new GantryProfileBuilder(b);Assert.AreEqual(3860,profile.Priority);Assert.IsTrue(profile.BuildZone(z,f,new Random(1)));
            var clerk=z.GetAllEntities().Single(e=>e.BlueprintName=="GantryRegistrar");Assert.AreEqual("GantryRegistrar_1",clerk.GetPart<ConversationPart>().ConversationID);Assert.AreEqual("PaleCuration",clerk.GetTag("Faction"));Assert.AreEqual(Id,clerk.GetProperty("SettlementId"));
            Assert.IsFalse(clerk.HasPart<TraderPart>());Assert.IsFalse(clerk.HasPart<WantsMineralPart>());Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName=="TentRightHost"));
            Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName=="GuestClothPole"));Assert.IsFalse(z.GetAllEntities().Any(e=>e.BlueprintName=="FilerClerk"||e.BlueprintName=="ConcordFactor"));
            var before=z.GetAllEntities().ToArray();Assert.IsFalse(profile.BuildZone(z,f,new Random(1)));CollectionAssert.AreEquivalent(before,z.GetAllEntities());
        }
        [TestCase(64)][TestCase(1729)][TestCase(729490642)]
        public void FullVillagePreservesServicesAndEveryDryStandingAreaAfterLatePopulation(int seed)
        {
            var m=new OverworldZoneManager(Factory(),seed);var pipeline=CinderholdCompositionTests.Pipeline(m,Id);
            Assert.AreEqual(1,pipeline.Builders.OfType<GantryCompositionBuilder>().Count());Assert.AreEqual(1,pipeline.Builders.OfType<GantryProfileBuilder>().Count());Assert.AreEqual(1,pipeline.Builders.OfType<GantryArrivalReservationBuilder>().Count());
            Assert.IsFalse(pipeline.Builders.OfType<RiverChunkBuilder>().Any());Assert.IsTrue(pipeline.Builders.OfType<VillagePopulationBuilder>().Single().RespectInteriorReservations);
            var z=m.GetZone(Id);foreach(var bp in new[]{"Merchant","Quartermaster","Scribe","Innkeeper","GantryRegistrar","TentRightHost"})Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName==bp),bp);
            Assert.AreEqual(1,z.GetCell(40,12).Objects.Count(e=>e.BlueprintName=="Well"));Assert.IsFalse(z.GetAllEntities().Any(e=>e.HasPart<LiquidPoolPart>()));
            foreach(var actor in z.GetAllEntities().Where(e=>e.HasPart<BrainPart>()||e.HasTag("Creature")).ToArray())z.RemoveEntity(actor);
            var seen=DrownedLedgerCompositionTests.DryReach(z);DrownedLedgerCompositionTests.AssertFourDirections(seen);
            for(int y=0;y<25;y++)for(int x=0;x<80;x++)if(!z.GetCell(x,y).BlocksMovement())Assert.IsTrue(seen.Contains((x,y)),"Late pocket "+x+","+y);
        }
        [TestCase("GantryTimberWall","Wood",false)][TestCase("GantryRegistryDesk","Wood",false)]
        [TestCase("GantryExchangeCounter","Wood",true)][TestCase("GantryWayboard","Wood",false)]
        public void NewFixturesAreNativeDestructibleOwnersWithHonestMaterials(string bp,string material,bool storage)
        {
            var e=Factory().CreateEntity(bp);Assert.NotNull(e);Assert.AreEqual(material,e.GetPart<MaterialPart>().MaterialID);var d=e.GetPart<DestructiblePart>();Assert.NotNull(d);Assert.Greater(d.HP,0);Assert.IsFalse(d.Indestructible);Assert.IsFalse(d.Gone);
            Assert.AreEqual(storage,e.HasPart<ContainerPart>());Assert.IsFalse(e.HasPart<SealedLibraryBarrierPart>());Assert.IsFalse(e.GetPart<PhysicsPart>().Takeable);Assert.IsTrue(e.GetPart<PhysicsPart>().Solid);
        }
    }
}
''','Assets/Tests/EditMode/Gameplay/World/FirstTentCompositionTests.cs.meta')
# Reuse established adversarial hypotheses that are invariant for fresh native village builders; omit FirstTent-specific oath/glare/monument cases.
s=(r/'Assets/Tests/EditMode/Gameplay/World/FirstTentCompositionAdversarialTests.cs').read_text()
a=s.index('        [Test] public void ShadeStopsActualGlare')
z=s.index('        [Test] public void FailedArrivalOwnershipReportsRejection')
s=s[:a]+s[z:]
s=s.replace('FirstTent','Gantry').replace('First Tent','Gantry').replace('FirstOath','Crossroads').replace('5,17','7,8').replace('6,17','8,8').replace('Overworld.6.17.0','Overworld.8.8.0').replace('TentCampFirst','CrossroadsExchange').replace('tentcampfirst','crossroadsexchange')
s=s.replace('"Sand"','"Grass"').replace('"TentWall"','"GantryTimberWall"').replace('"SaltMaster"','"GantryRegistrar"').replace('"DryBrush"','"Bush"')
s=s.replace('[TestCase("GantryRegistrar","WantsMineral","Minerals","ChoirIron")] [TestCase("GantryRegistrar","WantsMineral","Faction","Villagers")]','[TestCase("GantryRegistrar","Conversation","ConversationID","FilerClerk_1")]')
s=s.replace('[TestCase("GantryRegistrar","WantsMineral","RepReward","500")]','[TestCase("GantryRegistryDesk","Destructible","Indestructible","true")]')
s=s.replace('[TestCase("Bush","Destructible",null,null)]','[TestCase("GantryExchangeCounter","Container",null,null)]')
s=s.replace('Assert.IsFalse(p.IsOathCourt(x,y));','')
s=s.replace('Assert.AreEqual(2,z.GetAllEntities().Count(e=>e.BlueprintName=="TentRightHost"))','Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName=="TentRightHost"))')
s=s.replace('[TestCase("Well","Well",null,null)]','[TestCase("GantryWayboard","Destructible",null,null)]')
s=s.replace('[TestCase("GuestClothPole")] [TestCase("Well")]','[TestCase("GuestClothPole")] [TestCase("GantryRegistryDesk")] [TestCase("GantryExchangeCounter")] [TestCase("GantryWayboard")]')
# No separate well profile; central native well stays under population ownership.
write('Assets/Tests/EditMode/Gameplay/World/GantryCompositionAdversarialTests.cs',s,'Assets/Tests/EditMode/Gameplay/World/FirstTentCompositionAdversarialTests.cs.meta')
s=(r/'Assets/Tests/EditMode/Presentation/Rendering/FirstTentVoxelKitTests.cs').read_text()
# Keep shape/reference checks and corruption gate; use explicit new semantic aliases.
a=s.index('        [Test]\n        public void GroundAndApproach')
b=s.index('        [TestCase("duplicate")]')
s=s[:a]+s[b:]
s=s.replace('FirstTent','Gantry').replace('firsttent','gantry').replace('24, kit.Entries.Length','28, kit.Entries.Length')
s=s.replace('{ "ground", "path", "tent", "corner", "cloth", "host" }','{ "ground", "path", "wall", "desk", "counter", "registrar", "wayboard" }')
a=s.index('        [TestCase("Sand", "ground")]');b=s.index('        public void FamilyClaims',a)
s=s[:a]+'''        [TestCase("Grass", "ground")][TestCase("Floor", "ground")][TestCase("RoadStone", "path")]
        [TestCase("GantryTimberWall", "wall")][TestCase("GantryRegistryDesk", "desk")]
        [TestCase("GantryExchangeCounter", "counter")][TestCase("GantryRegistrar", "registrar")]
        [TestCase("GantryWayboard", "wayboard")][TestCase("FilerClerk", null)]
        [TestCase("StoneFloor", null)][TestCase("TentRightHost", null)][TestCase(null, null)]
'''+s[b:]
write('Assets/Tests/EditMode/Presentation/Rendering/GantryVoxelKitTests.cs',s,'Assets/Tests/EditMode/Presentation/Rendering/FirstTentVoxelKitTests.cs.meta')
# Broad four-site integration tests use current actual assets and owners, not isolated model tests.
s=(r/'Assets/Tests/EditMode/Presentation/Rendering/ThresholdCampsRenderingTests.cs').read_text()
s=s.replace('ThresholdCamps','CivicQuartet')
s=s.replace('[TestCase("Overworld.5.17.0")] [TestCase("Overworld.18.18.0")]', '[TestCase("Overworld.7.8.0")] [TestCase("Overworld.13.7.0")] [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.14.0")]')
s=s.replace('Assert.AreEqual(2,count)','Assert.AreEqual(4,count)').replace('AcrossTwoChunks','AcrossFourChunks').replace('TheTwoNativeChunks','TheFourNativeChunks')
a=s.index('        [TestCase("Overworld.5.17.0","GuestClothPole")]');b=s.index('        public void DefiningOwners',a)
s=s[:a]+'''        [TestCase("Overworld.7.8.0","GantryRegistryDesk")][TestCase("Overworld.7.8.0","GantryRegistrar")]
        [TestCase("Overworld.13.7.0","BoatFrame")][TestCase("Overworld.13.7.0","WaterPuddle")]
        [TestCase("Overworld.14.9.0","QuillholdArchiveShelf")][TestCase("Overworld.14.9.0","QuillholdArchiveWall")]
        [TestCase("Overworld.10.14.0","TentWall")][TestCase("Overworld.10.14.0","Crate")]
'''+s[b:]
a=s.index('        [TestCase("Overworld.5.17.0","GuestClothPole","firsttent-cloth-")]');b=s.index('        private static int PatchVertices',a)
s=s[:a]+s[b:]
s=s.replace('yield return "Overworld.5.17.0";yield return "Overworld.18.18.0";', 'yield return "Overworld.7.8.0";yield return "Overworld.13.7.0";yield return "Overworld.14.9.0";yield return "Overworld.10.14.0";')
write('Assets/Tests/EditMode/Presentation/Rendering/CivicQuartetRenderingTests.cs',s,'Assets/Tests/EditMode/Presentation/Rendering/ThresholdCampsRenderingTests.cs.meta')
write('Assets/Tests/EditMode/Gameplay/World/CivicQuartetServicePlacementTests.cs',r'''using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public class CivicQuartetServicePlacementTests
    {
        [SetUp] public void Load()=>CinderholdCompositionTests.LoadLoot();
        [TearDown] public void Reset()=>LootTableRegistry.ResetForTests();
        [TestCase(false)][TestCase(true)]
        public void OptInServiceAnchorSurvivesEarlierDecorAndResidentRolls(bool useAnchor)
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone("Overworld.1.1.0");
            for(int y=0;y<25;y++)for(int x=0;x<80;x++){z.AddEntity(f.CreateEntity("StoneFloor"),x,y);z.GetCell(x,y).IsInterior=true;}
            var anchor=z.GetCell(7,5);var builder=new VillagePopulationBuilder(new PointOfInterest(POIType.Village,"test"));
            if(useAnchor)builder.PreferredServiceCell=(zone,bp)=>bp=="Scribe"?anchor:null;
            Assert.IsTrue(builder.BuildZone(z,f,new Random(64)));var actor=z.GetAllEntities().Single(e=>e.BlueprintName=="Scribe");
            Assert.AreEqual(useAnchor,ReferenceEquals(z.GetEntityCell(actor),anchor));Assert.Greater(actor.GetPart<InventoryPart>().Objects.Count,0);
            Assert.AreEqual("Scribe_1",actor.GetPart<ConversationPart>().ConversationID);Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName=="Quartermaster"));
        }
        [TestCase("foreign")][TestCase("blocked")][TestCase("reserved")][TestCase("water")][TestCase("furniture")]
        public void InvalidPreferredCellNeverTeleportsStacksOrDeletesAService(string invalid)
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone("Overworld.1.1.0");
            for(int y=0;y<25;y++)for(int x=0;x<80;x++){z.AddEntity(f.CreateEntity("StoneFloor"),x,y);z.GetCell(x,y).IsInterior=true;}
            var anchor=z.GetCell(7,5);if(invalid=="blocked")z.AddEntity(f.CreateEntity("SandstoneWall"),7,5);
            if(invalid=="reserved")z.GenReservedCells.Add((7,5));if(invalid=="water")z.AddEntity(f.CreateEntity("WaterPuddle"),7,5);if(invalid=="furniture")z.AddEntity(f.CreateEntity("Chair"),7,5);
            var supplied=invalid=="foreign"?new Zone(z.ZoneID).GetCell(7,5):anchor;
            var b=new VillagePopulationBuilder(new PointOfInterest(POIType.Village,"test")){RespectInteriorReservations=true,PreferredServiceCell=(zone,bp)=>bp=="Scribe"?supplied:null};
            Assert.IsTrue(b.BuildZone(z,f,new Random(64)));var actor=z.GetAllEntities().Single(e=>e.BlueprintName=="Scribe");Assert.AreNotSame(anchor,z.GetEntityCell(actor));Assert.AreNotSame(supplied,z.GetEntityCell(actor));
            Assert.AreEqual(1,z.GetAllEntities().Count(e=>e.BlueprintName=="Merchant"));
        }
    }
}
''','Assets/Tests/EditMode/Gameplay/World/FirstTentCompositionTests.cs.meta')
