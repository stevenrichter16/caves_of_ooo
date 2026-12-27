using System;
using System.Linq;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class MachineMaterialProcessContentTests
    {
        const string ReleasedCrate = "released salvage crate";

        [TestCase(64)] [TestCase(65)] [TestCase(1729)]
        public void FreshWorkshopLetsTheTravelerTakeTheSpikeWithoutSpendingTheClay(int seed)
        {
            using var scope = new DensityLootTestScope();
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, seed, true);
            var zone = manager.GetZone(CinderholdCompositionPlan.ZoneID);
            var crate = zone.GetReadOnlyEntities().SingleOrDefault(item => item.GetPart<RenderPart>()?.DisplayName == ReleasedCrate);
            Assert.NotNull(crate);
            var cell = zone.GetEntityCell(crate);
            var plan = CinderholdCompositionPlan.Create(zone.ZoneID, seed);
            Assert.That((cell.X, cell.Y), Is.EqualTo((seed & 1) != 0 ? (44, 8) : (50, 15)));
            Assert.That(plan.WorkshopCrate, Is.EqualTo((cell.X, cell.Y)));
            Assert.That(cell.IsInterior, Is.False);
            var office = plan.Rooms.Single(room => room.Role == "LedgerOffice");
            var other = zone.GetCell(office.X + office.Width - 3, office.Y + office.Height - 3)
                .Objects.Single(e => e.BlueprintName == "Crate");
            Assert.That(other.GetPart<ContainerPart>().Contents, Is.Empty);
            Assert.That(plan.IsApproach(cell.X, cell.Y), Is.False);
            Assert.That(cell.Objects.Select(item => item.BlueprintName), Is.EquivalentTo(new[] { "Grass", "Crate" }));
            var container = crate.GetPart<ContainerPart>();
            Assert.That(container.IsLocked, Is.False);
            Assert.That(container.Contents.Select(item => item.BlueprintName), Is.EquivalentTo(new[] { "IronSpikeComponent", "DryClaySpoil" }));
            var spike = container.Contents.Single(item => item.BlueprintName == "IronSpikeComponent");
            var packet = container.Contents.Single(item => item.BlueprintName == "DryClaySpoil");
            Assert.That(packet.GetPart<PhysicsPart>().Weight, Is.EqualTo(3));
            Assert.That(packet.GetPart<SiftableStockPart>().Contents, Is.EqualTo("FireClay:2:0;CoarseGrit:1:2"));
            StringAssert.Contains("sieve", crate.GetPart<ExaminablePart>().Text);
            var smith = zone.GetReadOnlyEntities().Single(item => item.BlueprintName == "Weaponsmith");
            Assert.That(smith.GetPart<InventoryPart>().Objects.Any(item => item.BlueprintName == "CinderhookAxeHeadComponent"), Is.True);
            Assert.That(container.RemoveItem(spike), Is.True);
            Assert.That(container.Contents.Single(), Is.SameAs(packet));
            Assert.That(container.RemoveItem(packet), Is.True);
            Assert.That(manager.GetZone(zone.ZoneID).GetEntityCell(crate), Is.SameAs(cell));
            Assert.That(container.Contents, Is.Empty);
        }

        [Test]
        public void MissingWorkshopClayDoesNotPreventExistingTownWork()
        {
            using var scope = new DensityLootTestScope();
            scope.Factory.Blueprints.Remove("DryClaySpoil");
            var manager = OverworldZoneManager.CreateDetached(scope.Factory, 65, true);
            var zone = manager.GetZone(CinderholdCompositionPlan.ZoneID);
            Assert.That(zone.GetReadOnlyEntities().Select(item => item.BlueprintName), Does.Contain("TinkersForge").And.Contain("ReleasedExtractionTool"));
            Assert.That(zone.GetReadOnlyEntities().Any(item => item.GetPart<RenderPart>()?.DisplayName == ReleasedCrate), Is.False);
        }

        [TestCase(64)] [TestCase(704860946)] [TestCase(1729)]
        public void FreshDiscardIsIndependentOfAcceptedServicesAndKeepsRoutes(int seed)
        {
            using(var scope=new DensityLootTestScope())
            {
                var manager=OverworldZoneManager.CreateDetached(scope.Factory,seed,true);var zone=manager.GetZone(CinderholdCompositionPlan.ZoneID);
                var find=zone.GetReadOnlyEntities().SingleOrDefault(e=>e.BlueprintName=="ReleasedExtractionTool");Assert.NotNull(find);
                var work=CinderholdCompositionPlan.Create(zone.ZoneID,seed).Rooms.Single(r=>r.Role=="ForgeWorkshop");
                Assert.AreEqual((work.X+12,work.Y+6),zone.GetEntityPosition(find));Assert.True(zone.GenReservedCells.Contains((work.X+12,work.Y+6)));
                Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="CinderholdOilRecoveryTray"));
                Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="TinkersForge"));
                var actors=zone.GetReadOnlyEntities().Where(e=>e.HasTag("Creature")&&e.GetPart<PhysicsPart>()?.Solid==true).ToArray();foreach(var a in actors)a.GetPart<PhysicsPart>().Solid=false;
                try{CinderholdCompositionTests.AssertConnected(zone);}finally{foreach(var a in actors)a.GetPart<PhysicsPart>().Solid=true;}
                string text=find.GetPart<ExaminablePart>().Text;StringAssert.Contains("released",text);StringAssert.Contains("binding",text);
            }
        }
        [Test] public void InvalidOptionalFindDoesNotRemoveTheTrayOrRetrofitAnExistingTown()
        {
            using(var scope=new DensityLootTestScope())
            {
                scope.Factory.Blueprints.Remove("ReleasedExtractionTool");var manager=OverworldZoneManager.CreateDetached(scope.Factory,64,true);var zone=manager.GetZone(CinderholdCompositionPlan.ZoneID);
                Assert.False(zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="ReleasedExtractionTool"));
                Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="CinderholdOilRecoveryTray"));int before=zone.EntityCount;
                Assert.False(new CinderholdCompositionBuilder(64).BuildZone(zone,scope.Factory,new Random(64)));Assert.AreEqual(before,zone.EntityCount);
            }
        }
        [TestCase("CinderhookAxeHeadComponent")] [TestCase("FieldHaftComponent")] [TestCase("SalvagedTimber")] [TestCase("IronSpikeComponent")]
        public void MissingProcessDependencyOmitsOnlyTheOptionalFind(string missing)
        {
            using(var scope=new DensityLootTestScope())
            {
                // Regional head is mandatory smith stock; preserve that service
                // while making only its processing creation contract unavailable.
                scope.Factory.Blueprints[missing].Parts["UnsupportedProcessingBehavior"]=new System.Collections.Generic.Dictionary<string,string>();
                var manager=OverworldZoneManager.CreateDetached(scope.Factory,64,true);var zone=manager.GetZone(CinderholdCompositionPlan.ZoneID);
                Assert.False(zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="ReleasedExtractionTool"));
                Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="CinderholdOilRecoveryTray"));Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="TinkersForge"));
            }
        }
        [Test] public void NonPortableDeclaredProductOmitsOnlyTheOptionalFind()
        {
            using(var scope=new DensityLootTestScope())
            {
                scope.Factory.Blueprints["IronSpikeComponent"].Parts["Physics"]["Takeable"]="false";
                var manager=OverworldZoneManager.CreateDetached(scope.Factory,64,true);var zone=manager.GetZone(CinderholdCompositionPlan.ZoneID);
                Assert.False(zone.GetReadOnlyEntities().Any(e=>e.BlueprintName=="ReleasedExtractionTool"));
                Assert.AreEqual(1,zone.GetReadOnlyEntities().Count(e=>e.BlueprintName=="CinderholdOilRecoveryTray"));
            }
        }
        [Test] public void DefaultDefinitionsAreValidRealPortableContent()
        {
            using(var scope=new DensityLootTestScope())
            {
                var reset=typeof(MaterialProcessRegistry).GetMethod("ResetForTests",BindingFlags.Public|BindingFlags.Static);Assert.NotNull(reset);reset.Invoke(null,null);
                try{Assert.NotNull(MaterialProcessRegistry.Get("reclaim"));Assert.AreEqual(0,MaterialProcessRegistry.Validate(scope.Factory).Count);}
                finally{reset.Invoke(null,null);}
            }
        }
    }
}
