using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class CivicQuartetRenderingTests
    {
        // These manager-level checks need the shipped stock registry, just as
        // runtime bootstrap does. Other suites deliberately install partial
        // loot tables; importing their leftover tables is not a native town.
        [SetUp] public void LoadNativeStock()=>CinderholdCompositionTests.LoadLoot();
        [TearDown] public void ResetNativeStock()=>CavesOfOoo.Data.LootTableRegistry.ResetForTests();
        [TestCase("Overworld.7.8.0")] [TestCase("Overworld.13.7.0")] [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.14.0")]
        public void TheFourNativeChunksBindVoxelPresentationWithoutUnmappedSources(string id)
        {
            Assert.IsTrue(VoxelWorldPresentation.IsSupported(id), id);
            using(var f=new SpawnRing3DIntegrationFixture(id))
            {
                f.Set("FullReveal",true);f.Refresh();
                Assert.IsTrue(f.Get<bool>("VoxelPresentationActive"),f.Get<string>("Failure"));
                Assert.AreEqual(0,f.Get<int>("VoxelMissingMeshCount"));
                var camera=f.Get<Camera>("WorldCamera");int builds=f.Get<int>("GroundBuildCount");
                f.Refresh(new HashSet<int>());
                Assert.AreSame(camera,f.Get<Camera>("WorldCamera"));
                Assert.AreEqual(builds,f.Get<int>("GroundBuildCount"));
            }
        }

        [TestCase("Overworld.7.8.1")][TestCase("Overworld.13.7.1")][TestCase("Overworld.14.9.1")][TestCase("Overworld.10.14.1")]
        [TestCase("Overworld.005.17.0")] [TestCase("Overworld.18.018.0")]
        public void OtherDepthsAndNoncanonicalAddressesRemainUnclaimed(string id)
            =>Assert.IsFalse(VoxelWorldPresentation.IsSupported(id));

        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)] [TestCase(1)]
        public void EveryVisibleNativeOwnerAcrossFourChunksHasAReadOnlyModel(int seed)
        {
            var manager=new OverworldZoneManager(GrovelandsCompositionTests.Factory(),seed);
            var library=Resources.Load<SpawnRing3DLibrary>(SpawnRing3DLibrary.ResourcePath);
            var missing=new SortedSet<string>();int count=0;
            foreach(var id in Addresses())
            {
                var zone=manager.GetZone(id);int version=zone.EntityVersion;count++;
                foreach(var owner in zone.GetAllEntities())
                {
                    var recipe=SpawnRing3DRecipes.Resolve(zone,owner,library.Definition);
                    if(owner.GetPart<RenderPart>()?.Visible!=true){Assert.IsNull(recipe.ModelId);continue;}
                    if(recipe.ModelId==null){missing.Add(id+" "+owner.BlueprintName+": "+recipe.Failure);continue;}
                    Assert.AreSame(owner,recipe.Owner);
                    Assert.NotNull(library.FindModel(recipe.ModelId),recipe.ModelId);
                    Assert.NotNull(library.Definition.FindModel(recipe.ModelId),recipe.ModelId);
                }
                Assert.AreEqual(version,zone.EntityVersion);
            }
            Assert.AreEqual(4,count);Assert.IsEmpty(missing,string.Join("\n",missing));
        }

        [TestCase("Overworld.7.8.0","GantryRegistryDesk")][TestCase("Overworld.7.8.0","GantryRegistrar")]
        [TestCase("Overworld.13.7.0","BoatFrame")][TestCase("Overworld.13.7.0","WaterPuddle")]
        [TestCase("Overworld.14.9.0","QuillholdArchiveShelf")][TestCase("Overworld.14.9.0","QuillholdArchiveWall")]
        [TestCase("Overworld.10.14.0","TentWall")][TestCase("Overworld.10.14.0","Crate")][TestCase("Overworld.10.14.0","ConcordFactor")]
        public void DefiningOwnersKeepCurrentVisibilityAndNativeMechanics(string id,string blueprint)
        {
            var factory=GrovelandsCompositionTests.Factory();var zone=new Zone(id);
            var owner=factory.CreateEntity(blueprint);Assert.IsTrue(zone.AddEntity(owner,20,10));
            int parts=owner.Parts.Count,version=zone.EntityVersion;
            var catalog=Resources.Load<SpawnRing3DLibrary>(SpawnRing3DLibrary.ResourcePath).Definition;
            var recipe=SpawnRing3DRecipes.Resolve(zone,owner,catalog);
            Assert.NotNull(recipe.ModelId,recipe.Failure);Assert.AreSame(owner,recipe.Owner);
            Assert.AreEqual(owner.HasTag("Creature")||owner.GetPart<PhysicsPart>()?.Takeable==true,recipe.Transient);
            Assert.AreEqual(parts,owner.Parts.Count);Assert.AreEqual(version,zone.EntityVersion);
            owner.GetPart<RenderPart>().Visible=false;
            Assert.IsNull(SpawnRing3DRecipes.Resolve(zone,owner,catalog).ModelId);
            owner.GetPart<RenderPart>().Visible=true;zone.RemoveEntity(owner);
            Assert.IsNull(SpawnRing3DRecipes.Resolve(zone,owner,catalog).ModelId);
        }

        /// <summary>The Concord's seat keeps the shipped Factor, who already has a native body at Cinderhold. The seat reuses that exact body (no new art), only for the exact
        /// shipped identity: a person who looks different from the shipped Factor is refused rather than drawn as one, and the body is a moving actor like every other person.</summary>
        [Test] public void TheSeatsFactorUsesTheShippedFactorBodyAndNothingElseDoes()
        {
            var factory=GrovelandsCompositionTests.Factory();var zone=new Zone(TallyCompositionPlan.ZoneID);
            var catalog=Resources.Load<SpawnRing3DLibrary>(SpawnRing3DLibrary.ResourcePath).Definition;
            var factor=factory.CreateEntity("ConcordFactor");Assert.IsTrue(zone.AddEntity(factor,20,10));
            var recipe=SpawnRing3DRecipes.Resolve(zone,factor,catalog);
            Assert.NotNull(recipe.ModelId,recipe.Failure);Assert.IsTrue(recipe.Transient);
            CollectionAssert.Contains(Enumerable.Range(0,4).Select(v=>CinderholdVoxelKitLibrary.ModelId("factor",v)).ToArray(),recipe.ModelId,"the Cinderhold Factor's own four variants");
            Assert.AreEqual(recipe.ModelId,SpawnRing3DRecipes.Resolve(zone,factor,catalog).ModelId,"the same person is drawn the same way every time");
            factor.GetPart<RenderPart>().RenderString="g";
            var reskinned=SpawnRing3DRecipes.Resolve(zone,factor,catalog);Assert.IsNull(reskinned.ModelId);Assert.AreEqual("reskinned-native-actor",reskinned.Failure);
            // counter-check: nobody else in the town borrows the body
            var villager=factory.CreateEntity("Villager");Assert.IsTrue(zone.AddEntity(villager,22,10));
            var other=SpawnRing3DRecipes.Resolve(zone,villager,catalog);
            if(other.ModelId!=null)CollectionAssert.DoesNotContain(Enumerable.Range(0,4).Select(v=>CinderholdVoxelKitLibrary.ModelId("factor",v)).ToArray(),other.ModelId);
        }

        [TestCase("Overworld.7.8.0")] [TestCase("Overworld.13.7.0")] [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.14.0")]
        public void CurrentMapPlaceAuthorityVetoesTheFiniteAddressAndSurvivesRestore(string id)
        {
            var factory=GrovelandsCompositionTests.Factory();var at=WorldMap.FromZoneID(id);
            var own=new OverworldZoneManager(factory,64);var home=own.GetZone(id);
            var other=new OverworldZoneManager(factory,1729);
            other.WorldMap.SetPOI(at.x,at.y,new PointOfInterest(POIType.Village,"different place",tier:3));
            var loaded=new Zone(id);var owner=factory.CreateEntity("StoneFloor");loaded.AddEntity(owner,10,10);
            int version=loaded.EntityVersion;
            other.ReplaceLoadedState(new Dictionary<string,Zone>{{id,loaded}},id,new Dictionary<string,List<ZoneConnection>>());
            Assert.IsTrue(AreaCompositionScope.Allows(home));Assert.IsFalse(AreaCompositionScope.Allows(loaded));
            var catalog=Resources.Load<SpawnRing3DLibrary>(SpawnRing3DLibrary.ResourcePath).Definition;
            Assert.IsNull(SpawnRing3DRecipes.Resolve(loaded,owner,catalog).ModelId);
            Assert.AreEqual(version,loaded.EntityVersion);Assert.AreEqual(1,loaded.EntityCount);
        }

        [TestCase("Overworld.7.8.0")] [TestCase("Overworld.13.7.0")] [TestCase("Overworld.14.9.0")] [TestCase("Overworld.10.14.0")]
        public void RemovingNativeGroundNeverPaintsItBackFromAProceduralPlan(string id)
        {
            using(var f=new SpawnRing3DIntegrationFixture(id))
            {
                f.Zone=new Zone(id);f.Bind(f.Zone);f.Set("FullReveal",true);f.Refresh();
                Assert.IsTrue(f.Get<bool>("IsReady"),f.Get<string>("Failure"));
                Assert.AreEqual(0,PatchVertices(f));
                var floor=f.Add("StoneFloor",40,12);f.Refresh();Assert.Greater(PatchVertices(f),0);
                f.Zone.RemoveEntity(floor);f.Refresh(new HashSet<int>());Assert.AreEqual(0,PatchVertices(f));
            }
        }

        private static int PatchVertices(SpawnRing3DIntegrationFixture f)=>f.Root.GetComponentsInChildren<MeshFilter>(true)
            .Where(x=>x.sharedMesh!=null&&x.sharedMesh.name.StartsWith("Ring patch",StringComparison.Ordinal)).Sum(x=>x.sharedMesh.vertexCount);
        internal static IEnumerable<string> Addresses()
        { yield return "Overworld.7.8.0";yield return "Overworld.13.7.0";yield return "Overworld.14.9.0";yield return "Overworld.10.14.0"; }
    }
}
