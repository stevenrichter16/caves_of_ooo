using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed partial class ColdFeedingSiteBuilderTests
    {
        void GalleryFixture(bool enabled=true)
        {
            zone=new Zone("Overworld.4.4.12");
            for(int y=8;y<=12;y++)for(int x=30;x<=48;x++)Place(x==32&&y==10?"ObsidianFloor":"ObsidianWall",x,y);
            Place("ObsidianFloor",29,10);stairs=Place("StairsUp",29,10);zone.GenReservedCells.Add((29,10));
            Place("ObsidianFloor",10,5);hunter=Place("PaleStalker",10,5);
            Place("ObsidianFloor",65,20);source=Place("IceSheet",65,20);
            source.AddPart(new SourceStockPart{Capacity=4,Available=2,LastTick=17});
            builder=new ColdFeedingSiteBuilder(Factory,enabled);Capture();
        }
        [Test] public void GalleryAddsOneFiniteDepositAndBoneWhilePreservingExistingOwnersAndTheRealExit()
        {
            GalleryFixture();var before=zone.GetReadOnlyEntities().ToDictionary(e=>e,e=>zone.GetEntityCell(e));
            var floor=zone.GetCell(32,10).Objects.Single();var brain=hunter.GetPart<BrainPart>();var hearing=hunter.GetPart<HuntsBySoundPart>();
            int hp=hunter.GetStatValue("Hitpoints");Build();var site=builder.Placement;Assert.NotNull(site,builder.LastReason);
            Assert.AreEqual("gallery-placed",builder.LastReason);Assert.AreEqual(before.Count+2,zone.EntityCount);
            Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="PaleStalker"));
            foreach(var old in before.Where(p=>p.Key!=hunter&&p.Key.BlueprintName!="ObsidianWall"))
                Assert.AreSame(old.Value,zone.GetEntityCell(old.Key),old.Key.BlueprintName);
            Assert.AreSame(floor,zone.GetCell(32,10).Objects.Single());Assert.AreSame(brain,hunter.GetPart<BrainPart>());
            Assert.AreSame(hearing,hunter.GetPart<HuntsBySoundPart>());Assert.AreEqual(hp,hunter.GetStatValue("Hitpoints"));Assert.Zero(brain.GoalCount);
            Assert.AreNotSame(source,site.Source);Assert.AreEqual("IceSheet",site.Source.BlueprintName);Assert.Null(site.Source.GetPart<SourceStockPart>());
            Assert.That(SourceStockPart.CapacityFor(zone,site.Source),Is.InRange(3,5));
            var stock=source.GetPart<SourceStockPart>();Assert.AreEqual((4,2,17),(stock.Capacity,stock.Available,stock.LastTick));
            Assert.AreEqual(1,site.Bone.GetPart<StackerPart>()?.StackCount??1);Assert.AreSame(site.Staging,zone.GetEntityCell(site.Bone));
            Assert.AreSame(stairs,site.Exit.Last().Objects.Single(e=>e.HasPart<StairsUpPart>()));Assert.LessOrEqual(site.Exit.Count,18);
            Assert.True(site.Exit.All(c=>!c.BlocksMovement(hunter)));Assert.AreEqual(7,site.Withdrawal.Count);
            Assert.AreEqual(2,site.Approach.Count);Assert.AreEqual(2,Distance(site.Staging,site.Work));
            Assert.AreEqual(1,Distance(site.Work,zone.GetEntityCell(site.Source)));
            Assert.AreEqual(11,Distance(site.Staging,site.Perch));Assert.AreEqual(9,Distance(site.Work,site.Perch));
            Assert.AreEqual(18,Distance(site.Staging,site.Landing));Assert.AreEqual(16,Distance(site.Work,site.Landing));
            Assert.AreSame(site.Work,site.Approach.Last(),"The shortened approach ends at the actual work cell.");
            for(int y=8;y<=12;y++)for(int x=30;x<=48;x++)Assert.True(zone.GenReservedCells.Contains((x,y)));
            Assert.True(zone.GenReservedCells.Contains((29,10)));
            var once=State();Build();CollectionAssert.AreEqual(once,State(),"At most one site; no repeat reward.");
        }
        [TestCase("reserved")][TestCase("mixed")][TestCase("no-exit")]
        public void IncompleteGalleryAdmissionMakesNoTerrainActorOrReservationChanges(string fault)
        {
            GalleryFixture();
            if(fault=="reserved")zone.GenReservedCells.Add((39,10));
            if(fault=="mixed")Place("Bone",39,10);
            if(fault=="no-exit")Assert.True(zone.RemoveEntity(stairs));
            var before=State();Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());
        }
        [Test] public void GalleryRechecksEveryOriginalOwnerAfterCreationCallbacks()
        {
            GalleryFixture();Factory.RegisterPartType<SpreadGenerationReceiptTests.ReceiptCreatedPart>("ReceiptCreated");
            Factory.Blueprints["Bone"].Parts["ReceiptCreated"]=new Dictionary<string,string>();
            var original=zone.GetCell(30,8).Objects.Single();string[] changed=null;
            SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback=e=>
            {Assert.True(zone.MoveEntity(original,2,2));zone.GenReservedCells.Add((70,20));changed=State();};
            try
            {Build();Assert.NotNull(changed);Assert.Null(builder.Placement);CollectionAssert.AreEqual(changed,State());Assert.AreEqual("gallery-changed-before-placement",builder.LastReason);}
            finally{SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback=null;}
        }
        [Test] public void GalleryDoesNotPlaceAFactoryCreatedBoneAlreadyClaimedByInventory()
        {
            GalleryFixture();Factory.RegisterPartType<SpreadGenerationReceiptTests.ReceiptCreatedPart>("ReceiptCreated");
            Factory.Blueprints["Bone"].Parts["ReceiptCreated"]=new Dictionary<string,string>();
            SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback=e=>e.GetPart<PhysicsPart>().InInventory=hunter;
            var before=State();
            try{Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());Assert.AreEqual("invalid-gallery-content",builder.LastReason);}
            finally{SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback=null;}
        }
        [Test] public void ASecondActualRadiusSixteenListenerPreventsTheGalleryWithoutMovingIt()
        {
            GalleryFixture();Place("ObsidianFloor",39,14);var other=Place("PaleMatriarch",39,14);var at=zone.GetEntityCell(other);
            Assert.AreEqual(16,other.GetPart<BrainPart>().SightRadius);var before=State();Build();
            Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());Assert.AreSame(at,zone.GetEntityCell(other));
        }

        [TestCase("IceSheet", "extended")]
        [TestCase("IceSheet", "offset-anchor")]
        [TestCase("Bone", "extended")]
        [TestCase("Bone", "offset-anchor")]
        [TestCase("IceSheet", "missing-physics")]
        [TestCase("IceSheet", "detached-physics")]
        [TestCase("IceSheet", "carried")]
        [TestCase("IceSheet", "equipped")]
        public void GalleryRejectsContentThatDoesNotFitItsPhysicalPlan(string blueprint, string fault)
        {
            GalleryFixture();
            Factory.RegisterPartType<SpreadGenerationReceiptTests.ReceiptCreatedPart>("ReceiptCreated");
            Factory.Blueprints[blueprint].Parts["ReceiptCreated"] = new Dictionary<string, string>();
            Entity created = null;
            SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback = owner =>
            {
                created = owner;
                var physics = owner.GetPart<PhysicsPart>();
                if (fault == "extended") owner.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;0,-1" });
                if (fault == "offset-anchor") owner.AddPart(new SpatialFootprintPart { CellsRaw = "0,-1" });
                if (fault == "missing-physics") owner.RemovePart(physics);
                if (fault == "detached-physics") physics.ParentEntity = new Entity();
                if (fault == "carried") physics.InInventory = hunter;
                if (fault == "equipped") physics.Equipped = hunter;
            };
            var before = State();
            try
            {
                Build();
                Assert.NotNull(created, "The production factory must reach the altered content.");
                Assert.Null(builder.Placement, "The single-cell plan must not admit a different physical body.");
                CollectionAssert.AreEqual(before, State());
                Assert.AreEqual("invalid-gallery-content", builder.LastReason);
                Assert.Null(created.SpatialZone);
                Assert.AreEqual((4, 2, 17), (source.GetPart<SourceStockPart>().Capacity,
                    source.GetPart<SourceStockPart>().Available, source.GetPart<SourceStockPart>().LastTick));
            }
            finally { SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback = null; }
        }

        [TestCase("IceSheet")]
        [TestCase("Bone")]
        public void GalleryAllowsAnExplicitSingleAnchorBody(string blueprint)
        {
            GalleryFixture();
            Factory.RegisterPartType<SpreadGenerationReceiptTests.ReceiptCreatedPart>("ReceiptCreated");
            Factory.Blueprints[blueprint].Parts["ReceiptCreated"] = new Dictionary<string, string>();
            SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback = owner =>
                owner.AddPart(new SpatialFootprintPart { CellsRaw = "0,0" });
            try
            {
                Build();
                Assert.NotNull(builder.Placement, builder.LastReason);
                var owner = blueprint == "IceSheet" ? builder.Placement.Source : builder.Placement.Bone;
                Assert.AreEqual(1, Enumerable.Range(0, Zone.Width).SelectMany(x =>
                    Enumerable.Range(0, Zone.Height).Select(y => zone.GetCell(x, y)))
                    .Count(cell => cell.Occupants.Contains(owner)));
            }
            finally { SpreadGenerationReceiptTests.ReceiptCreatedPart.Callback = null; }
        }
        [Test] public void GalleryNeedsExplicitDepthTwelveOptInAndItsOrdinaryContent()
        {
            GalleryFixture(false);var before=State();Build();Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());
            var manager=OverworldZoneManager.CreateDetached(Factory,64,true);
            foreach(int depth in new[]{9,12,13,14})
            {
                var layout=UndergroundLayoutPlan.Select(64,"Overworld.4.4."+depth,BiomeType.Spread,null,Factory);
                var pipeline=(ZoneGenerationPipeline)typeof(OverworldZoneManager).GetMethod("CreateUndergroundPipeline",All).Invoke(manager,new object[]{depth,layout,depth==9?4:5});
                var feeding=pipeline.Builders.OfType<ColdFeedingSiteBuilder>().Single();
                Assert.AreEqual(depth==12,(bool)typeof(ColdFeedingSiteBuilder).GetField("allowGallery",All).GetValue(feeding));
            }
            GalleryFixture();Assert.True(Factory.Blueprints.Remove("IceSheet"));before=State();Build();
            Assert.Null(builder.Placement);CollectionAssert.AreEqual(before,State());Assert.AreEqual("missing-gallery-content",builder.LastReason);
        }
    }
}
