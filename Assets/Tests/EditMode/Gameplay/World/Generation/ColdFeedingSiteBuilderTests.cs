using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class ColdFeedingSiteBuilderTests
    {
        const BindingFlags All=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        HaulingContentScope scope;
        List<ProofingElement> elements;
        ProofingElement[] oldElements;
        bool oldLoaded;
        Zone zone;
        Entity source,hunter,stairs;
        ColdFeedingSiteBuilder builder;
        EntityFactory Factory=>scope.Factory;
        static readonly FieldInfo Loaded=typeof(ProofingRegistry).GetField("loaded",All);
        sealed class NoDraw:Random
        {
            public override int Next()=>throw new AssertionException("Feeding placement consumed shared RNG.");
            public override int Next(int max)=>throw new AssertionException("Feeding placement consumed shared RNG.");
            public override int Next(int min,int max)=>throw new AssertionException("Feeding placement consumed shared RNG.");
            public override double NextDouble()=>throw new AssertionException("Feeding placement consumed shared RNG.");
        }
        [SetUp] public void Setup()
        {
            scope=new HaulingContentScope();scope.Seed(64);
            elements=(List<ProofingElement>)typeof(ProofingRegistry).GetField("Elements",All).GetValue(null);
            oldElements=elements.ToArray();oldLoaded=(bool)Loaded.GetValue(null);
            ProofingRegistry.InitializeFromJson(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,"Resources/Content/Data/Alchemy/Proofing.json")));
            zone=new Zone("Overworld.4.4.9");
            for(int y=3;y<=21;y++)for(int x=16;x<=60;x++)Place("ShaleFloor",x,y);
            source=Place("IceSheet",40,12);hunter=Place("PaleStalker",20,5);stairs=Place("StairsUp",20,11);
            zone.GenReservedCells.Add((20,11));zone.GenReservedCells.Add((21,11));
            builder=new ColdFeedingSiteBuilder(Factory);
        }
        [TearDown] public void Cleanup()
        {elements.Clear();elements.AddRange(oldElements);Loaded.SetValue(null,oldLoaded);scope.Dispose();}
        Entity Place(string bp,int x,int y)
        {var e=Factory.CreateEntity(bp);Assert.NotNull(e,bp);Assert.True(zone.AddEntity(e,x,y));return e;}
        void Capture(Entity owner=null)
        {
            owner=owner??hunter;var at=zone.GetEntityCell(owner);
            typeof(ColdFeedingSiteBuilder).GetMethod("RecordNativePlacement",All).Invoke(builder,new object[]{zone,owner,at.X,at.Y});
        }
        static int Distance(Cell a,Cell b)=>Math.Max(Math.Abs(a.X-b.X),Math.Abs(a.Y-b.Y));
        string[] State()=>zone.GetReadOnlyEntities().OrderBy(e=>e.ID,StringComparer.Ordinal)
            .Select(e=>e.ID+"|"+e.BlueprintName+"|"+zone.GetEntityPosition(e)+"|"+e.GetStatValue("Hitpoints")+"|"+(e.GetPart<StackerPart>()?.StackCount??1))
            .Concat(zone.GenReservedCells.OrderBy(p=>p.y).ThenBy(p=>p.x).Select(p=>"reserved:"+p)).ToArray();
        void Build()=>Assert.True(builder.BuildZone(zone,Factory,new NoDraw()),"An optional no-fit must never retry the cave.");

        [Test] public void ReusesExactNativeHunterAndDepositWithoutChangingPopulationStockOrAi()
        {
            var stock=new SourceStockPart{Capacity=4,Available=2,LastTick=17};source.AddPart(stock);
            var before=zone.GetReadOnlyEntities().ToDictionary(e=>e,e=>zone.GetEntityCell(e));
            var brain=hunter.GetPart<BrainPart>();var rng=brain.Rng;var hearing=hunter.GetPart<HuntsBySoundPart>();
            int hp=hunter.GetStatValue("Hitpoints"),speed=hunter.GetStatValue("Speed"),goals=brain.GoalCount;
            Capture();Build();var site=builder.Placement;Assert.NotNull(site,builder.LastReason);
            Assert.AreSame(hunter,site.Hunter);Assert.AreSame(source,site.Source);
            Assert.AreEqual(before.Count+1,zone.EntityCount);Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="PaleStalker"));
            foreach(var old in before)if(old.Key!=hunter)Assert.AreSame(old.Value,zone.GetEntityCell(old.Key),old.Key.BlueprintName);
            Assert.AreSame(brain,hunter.GetPart<BrainPart>());Assert.AreSame(rng,brain.Rng);Assert.AreSame(hearing,hunter.GetPart<HuntsBySoundPart>());
            Assert.AreEqual(hp,hunter.GetStatValue("Hitpoints"));Assert.AreEqual(speed,hunter.GetStatValue("Speed"));Assert.AreEqual(goals,brain.GoalCount);Assert.Null(brain.Target);
            Assert.AreSame(stock,source.GetPart<SourceStockPart>());Assert.AreEqual((4,2,17),(stock.Capacity,stock.Available,stock.LastTick));
            Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.HasPart<SourceStockPart>()));
            Assert.AreEqual("Bone",site.Bone.BlueprintName);Assert.AreEqual(1,site.Bone.GetPart<StackerPart>()?.StackCount??1);
            Assert.AreSame(site.Staging,zone.GetEntityCell(site.Bone));Assert.AreSame(site.Perch,zone.GetEntityCell(hunter));
            Assert.Null(site.Bone.GetPart<PhysicsPart>().InInventory);Assert.Null(site.Bone.GetPart<PhysicsPart>().Equipped);
            Assert.Greater(Distance(site.Staging,site.Perch),10);Assert.GreaterOrEqual(Distance(site.Work,site.Landing),12);
            Assert.LessOrEqual(Distance(site.Staging,site.Landing),18);Assert.LessOrEqual(site.Withdrawal.Count,8);
            for(int i=0;i<=site.Approach.Count;i++)
                Assert.Greater(Distance(i==0?site.Staging:site.Approach[i-1],site.Withdrawal[Math.Min(i,site.Withdrawal.Count-1)]),10);
            Assert.True(site.Exit.Last().Objects.Contains(stairs));Assert.False(site.Exit.Contains(site.Perch));
            var once=State();Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(once,State(),"A receipt is consumed once.");
        }

        [Test] public void ExistingReservationsAndExitSurviveTheFollowingRealContainerStage()
        {
            var reserved=zone.GenReservedCells.ToArray();Capture();Build();var site=builder.Placement;Assert.NotNull(site,builder.LastReason);
            foreach(var p in reserved)Assert.True(zone.GenReservedCells.Contains(p));
            var protectedCells=site.Approach.Concat(site.Withdrawal).Concat(site.Exit).Concat(new[]{site.Work,site.Staging,site.Perch,site.Landing}).Distinct().ToArray();
            foreach(var c in protectedCells)Assert.True(zone.GenReservedCells.Contains((c.X,c.Y)));
            var before=new HashSet<Entity>(zone.GetReadOnlyEntities());
            Assert.True(new ContainerBuilder(BiomeType.Cave,4,ContainerPlacementService.ZoneKind.Underground).BuildZone(zone,Factory,new Random(64)));
            foreach(var e in zone.GetReadOnlyEntities().Where(e=>!before.Contains(e)))Assert.False(protectedCells.Contains(zone.GetEntityCell(e)),e.BlueprintName);
            Assert.True(site.Exit.All(c=>!c.BlocksMovement()));Assert.AreSame(site.Perch,zone.GetEntityCell(hunter));
        }

        [TestCase("0,0;0,-1", false)]
        [TestCase("0,-1", false)]
        [TestCase("0,0", true)]
        public void ExistingSourcePlacementRequiresTheBonesBodyToMatchItsSingleCellPlan(string cells, bool accepted)
        {
            Capture();
            Factory.RegisterPartType<SpreadGenerationReceiptTests.ReceiptCreatedPart>("ReceiptCreated");
            Factory.Blueprints["Bone"].Parts["ReceiptCreated"] = new Dictionary<string, string>();
            SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback = owner =>
                owner.AddPart(new SpatialFootprintPart { CellsRaw = cells });
            var before = State();
            try
            {
                Build();
                Assert.AreEqual(accepted, builder.Placement != null, builder.LastReason);
                if (!accepted)
                {
                    CollectionAssert.AreEqual(before, State());
                    Assert.AreEqual("invalid-bone-content", builder.LastReason);
                }
            }
            finally { SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback = null; }
        }

        [TestCase("uncaptured")][TestCase("moved")][TestCase("missing-bone")][TestCase("missing-source")]
        [TestCase("reserved-source")][TestCase("reserved-space")][TestCase("no-exit")][TestCase("empty-proofing")]
        public void IneligibleOrIncompleteSiteLeavesEveryExistingOwnerAndReservationUnchanged(string fault)
        {
            if(fault!="uncaptured")Capture();
            if(fault=="moved")Assert.True(zone.MoveEntity(hunter,21,5));
            if(fault=="missing-bone")Assert.True(Factory.Blueprints.Remove("Bone"));
            if(fault=="missing-source")Assert.True(zone.RemoveEntity(source));
            if(fault=="reserved-source")zone.GenReservedCells.Add((40,12));
            if(fault=="reserved-space")for(int y=0;y<Zone.Height;y++)for(int x=0;x<Zone.Width;x++)zone.GenReservedCells.Add((x,y));
            if(fault=="no-exit")Assert.True(zone.RemoveEntity(stairs));
            if(fault=="empty-proofing")ProofingRegistry.InitializeFromJson("{\"Elements\":[]}");
            var before=State();Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());
            Assert.False(zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="Bone"));Assert.Null(source.GetPart<SourceStockPart>());
        }

        [Test] public void SameBlueprintBystanderIsNeverRepositionedOrUsedWithoutItsOwnCapture()
        {
            var bystander=Place("PaleStalker",22,5);var at=zone.GetEntityCell(bystander);Capture();Build();
            Assert.NotNull(builder.Placement,builder.LastReason);Assert.AreSame(hunter,builder.Placement.Hunter);Assert.AreSame(at,zone.GetEntityCell(bystander));
            Assert.AreEqual(2,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="PaleStalker"));
        }

        [Test] public void DistantSecondNativePackMemberRetainsItsExactOwnerAndAi()
        {
            var other=Place("PaleStalker",22,5);var at=zone.GetEntityCell(other);var brain=other.GetPart<BrainPart>();
            var hearing=other.GetPart<HuntsBySoundPart>();int count=zone.EntityCount,hp=other.GetStatValue("Hitpoints");
            Capture();Capture(other);Build();Assert.NotNull(builder.Placement,builder.LastReason);
            Assert.AreSame(hunter,builder.Placement.Hunter);Assert.AreSame(at,zone.GetEntityCell(other));
            Assert.AreSame(brain,other.GetPart<BrainPart>());Assert.AreSame(hearing,other.GetPart<HuntsBySoundPart>());
            Assert.AreEqual(hp,other.GetStatValue("Hitpoints"));Assert.Zero(brain.GoalCount);Assert.Null(brain.Target);
            Assert.AreEqual(2,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="PaleStalker"));Assert.AreEqual(count+1,zone.EntityCount);
        }

        [TestCase("PaleStalker",false)][TestCase("PaleStalker",true)][TestCase("PaleMatriarch",false)]
        public void ASecondNearbyListenerRefusesTheSiteWithoutMovingEitherHunter(string blueprint,bool capturedToo)
        {
            // The native matriarch is outside the ordinary ten-cell radius of
            // every adjacent work cell, but inside her actual sixteen cells.
            var other=Place(blueprint,blueprint=="PaleMatriarch"?26:42,12);
            if(capturedToo)Assert.True(zone.MoveEntity(hunter,40,15));
            Capture();if(capturedToo)Capture(other);
            if(blueprint=="PaleMatriarch")Assert.AreEqual(16,other.GetPart<BrainPart>().SightRadius);
            var before=State();Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());
            Assert.AreEqual("no-complete-geometry",builder.LastReason);
        }

        [Test] public void LandingMayAttractAnotherUnchangedListenerOutsideThePlayerApproach()
        {
            var other=Place("PaleStalker",56,9);var at=zone.GetEntityCell(other);Capture();Build();
            var site=builder.Placement;Assert.NotNull(site,builder.LastReason);Assert.AreSame(at,zone.GetEntityCell(other));
            int radius=other.GetPart<BrainPart>().SightRadius;
            Assert.LessOrEqual(Distance(at,site.Landing),radius,"The landing need not be exclusive to the selected hunter.");
            Assert.Greater(Distance(at,site.Staging),radius);Assert.True(site.Approach.All(c=>Distance(at,c)>radius));
        }

        [Test] public void AListenerNearOnlyTheMiddleOfTheApproachUsesItsActualRadius()
        {
            var other=Place("PaleStalker",37,12);var brain=other.GetPart<BrainPart>();brain.SightRadius=1;
            var staging=zone.GetCell(35,11);var approach=Enumerable.Range(36,5).Select(x=>zone.GetCell(x,11)).ToArray();
            Assert.Greater(Distance(zone.GetEntityCell(other),staging),brain.SightRadius);
            Assert.Greater(Distance(zone.GetEntityCell(other),approach.Last()),brain.SightRadius);
            var check=typeof(ColdFeedingSiteBuilder).GetMethod("OtherSoundHuntersClear",All);
            var before=State();Assert.False((bool)check.Invoke(null,new object[]{zone,hunter,staging,approach}));
            CollectionAssert.AreEqual(before,State(),"The exclusion is read-only, even for an uncaptured matching hunter.");
            brain.SightRadius=0;Assert.True((bool)check.Invoke(null,new object[]{zone,hunter,staging,approach}),"No fixed ten-cell substitute for the listener's actual radius.");
        }

        [TestCase(5,2,BiomeType.Spread,false)][TestCase(6,3,BiomeType.Spread,true)]
        [TestCase(8,3,BiomeType.Spread,true)][TestCase(9,4,BiomeType.Spread,true)]
        [TestCase(11,4,BiomeType.Spread,true)][TestCase(12,4,BiomeType.Spread,true)]
        [TestCase(12,5,BiomeType.Spread,true)][TestCase(14,5,BiomeType.Spread,true)]
        [TestCase(12,6,BiomeType.Spread,false)][TestCase(11,5,BiomeType.Spread,false)][TestCase(15,5,BiomeType.Spread,false)]
        [TestCase(9,5,BiomeType.Spread,false)][TestCase(9,4,BiomeType.Sodden,false)]
        public void PipelineUsesOnlyOrdinarySpreadMatchingTierAndDepthBands(int depth,int tier,BiomeType biome,bool expected)
        {
            var manager=OverworldZoneManager.CreateDetached(Factory,64,true);
            var layout=UndergroundLayoutPlan.Select(64,"Overworld.4.4."+depth,biome,null,Factory);Assert.True(layout.IsOrdinaryColumn);
            var method=typeof(OverworldZoneManager).GetMethod("CreateUndergroundPipeline",All);
            var pipeline=(ZoneGenerationPipeline)method.Invoke(manager,new object[]{depth,layout,tier});
            Assert.AreEqual(expected,pipeline.Builders.OfType<ColdFeedingSiteBuilder>().Any());
            if(expected)
            {
                var population=pipeline.Builders.OfType<PopulationBuilder>().Single();var feeding=pipeline.Builders.OfType<ColdFeedingSiteBuilder>().Single();
                Assert.Less(population.Priority,feeding.Priority);Assert.Less(feeding.Priority,pipeline.Builders.OfType<ContainerBuilder>().Single().Priority);
                Assert.NotNull(typeof(PopulationBuilder).GetField("RecordNativePlacement",All).GetValue(population),"Fresh population owns the exact capture callback.");
            }
        }
        [Test] public void AuthoredColumnsAndNullCaptureCannotGrantPlacementAuthority()
        {
            var manager=OverworldZoneManager.CreateDetached(Factory,64,true);
            var layout=UndergroundLayoutPlan.Select(64,"Overworld.4.4.9",BiomeType.Spread,new PointOfInterest(POIType.Village,"control",tier:3),Factory);
            var pipeline=(ZoneGenerationPipeline)typeof(OverworldZoneManager).GetMethod("CreateUndergroundPipeline",All).Invoke(manager,new object[]{9,layout,4});
            Assert.False(pipeline.Builders.OfType<ColdFeedingSiteBuilder>().Any());
            Assert.DoesNotThrow(()=>typeof(ColdFeedingSiteBuilder).GetMethod("RecordNativePlacement",All).Invoke(builder,new object[]{null,hunter,20,5}));
            var before=State();Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());
        }
    }
}
