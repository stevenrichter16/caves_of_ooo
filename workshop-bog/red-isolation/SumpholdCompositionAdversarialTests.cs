using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
namespace CavesOfOoo.Tests
{
    public class SumpholdCompositionAdversarialTests
    {
        [TestCase("Floor")] [TestCase("StoneFloor")] [TestCase("SandstoneWall")] [TestCase("WaterPuddle")]
        [TestCase("PeatBank")] [TestCase("Duckboard")] [TestCase("BoatFrame")] [TestCase("PeatCutter")] [TestCase("TollRolls")]
        public void MissingRequiredContentRejectsAtomically(string bp)
        {
            var f=GrovelandsCompositionTests.Factory();Assert.IsTrue(f.Blueprints.Remove(bp));var z=new Zone(SumpholdCompositionTests.Id);z.GenReservedCells.Add((79,24));
            Assert.IsFalse(new SumpholdCompositionBuilder(64).BuildZone(z,f,new Random(1)));Assert.AreEqual(0,z.EntityCount);CollectionAssert.AreEquivalent(new[]{(79,24)},z.GenReservedCells);
        }
        [TestCase("WaterPuddle","LiquidPool")] [TestCase("PeatBank","Destructible")] [TestCase("Duckboard","Material")]
        [TestCase("BoatFrame","Physics")] [TestCase("TollRolls","Render")] [TestCase("PeatCutter","Conversation")]
        public void MalformedNativePartCannotSilentlyShipAPartialSettlement(string bp,string part)
        {
            var f=GrovelandsCompositionTests.Factory();Assert.IsTrue(f.Blueprints[bp].Parts.Remove(part));var z=new Zone(SumpholdCompositionTests.Id);
            Assert.IsFalse(new SumpholdCompositionBuilder(64).BuildZone(z,f,new Random(1)));Assert.AreEqual(0,z.EntityCount);Assert.AreEqual(0,z.GenReservedCells.Count);
        }
        [Test] public void PopulatedGraphRejectsButClearedNativeGenerationCanRetry()
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone(SumpholdCompositionTests.Id);var b=new SumpholdCompositionBuilder(64);var late=new SumpholdProfileBuilder(b);
            Assert.IsTrue(b.BuildZone(z,f,new Random(1)));Assert.IsTrue(late.BuildZone(z,f,new Random(1)));var old=z.GetAllEntities().ToArray();
            Assert.IsFalse(b.BuildZone(z,f,new Random(2)));CollectionAssert.AreEquivalent(old,z.GetAllEntities());
            foreach(var e in old)z.RemoveEntity(e);Assert.IsTrue(b.BuildZone(z,f,new Random(2)));Assert.IsTrue(late.BuildZone(z,f,new Random(2)));
            Assert.IsFalse(z.GetAllEntities().Any(old.Contains));
        }
        [Test] public void BlockedLateOwnerRejectsWholeProfileWithoutMutatingTerrain()
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone(SumpholdCompositionTests.Id);var b=new SumpholdCompositionBuilder(64);Assert.IsTrue(b.BuildZone(z,f,new Random(1)));
            var p=b.Plan.Profile[0];Assert.IsTrue(z.AddEntity(f.CreateEntity("SandstoneWall"),p.X,p.Y));var before=z.GetAllEntities().ToArray();
            Assert.IsFalse(new SumpholdProfileBuilder(b).BuildZone(z,f,new Random(1)));CollectionAssert.AreEquivalent(before,z.GetAllEntities());
        }
        [TestCase("PeatBank")] [TestCase("Duckboard")]
        public void NativeWorkMaterialsReallyBreakWithoutCreatingAHiddenWaterTrap(string bp)
        {
            var f=GrovelandsCompositionTests.Factory();var z=new Zone(SumpholdCompositionTests.Id);var b=new SumpholdCompositionBuilder(64);Assert.IsTrue(b.BuildZone(z,f,new Random(1)));
            var owner=z.GetAllEntities().First(e=>e.BlueprintName==bp);var c=z.GetEntityCell(owner);Assert.IsTrue(DestructionSystem.IsBreakable(owner));
            Assert.IsNotNull(owner.GetPart<MaterialPart>());DestructionSystem.Damage(owner,10000,null,z);Assert.IsNull(z.GetEntityCell(owner));
            Assert.IsFalse(c.Objects.Any(e=>e.HasPart<LiquidPoolPart>()));Assert.IsTrue(c.Objects.Any(e=>e.BlueprintName==b.Plan.GroundAt(c.X,c.Y)));
        }
        [Test] public void ActualRolledStairsAreDryAndReservedBeforeServices()
        {
            int n=0;var f=GrovelandsCompositionTests.Factory();
            foreach(int seed in new[]{1,2,3,4,64,1729,729490642})
            {
                var z=new OverworldZoneManager(f,seed).GetZone(SumpholdCompositionTests.Id);
                foreach(var e in z.GetAllEntities().Where(e=>e.HasPart<StairsDownPart>()))
                {n++;var c=z.GetEntityCell(e);Assert.IsTrue(z.GenReservedCells.Contains((c.X,c.Y)));Assert.IsFalse(c.BlocksMovement());Assert.IsFalse(c.Objects.Any(o=>o.HasPart<LiquidPoolPart>()));}
            }
            Assert.Greater(n,0);
        }
        [Test] public void BaseAndArrivalReportSuccessAndReferenceIdentityRejection()
        {
            Diag.ResetAll();var f=GrovelandsCompositionTests.Factory();var z=new Zone(SumpholdCompositionTests.Id);var b=new SumpholdCompositionBuilder(64);
            Assert.IsTrue(b.BuildZone(z,f,new Random(1)));var arrivals=new SumpholdArrivalReservationBuilder(b);
            Assert.IsTrue(arrivals.BuildZone(z,f,new Random(1)));Assert.IsFalse(arrivals.BuildZone(new Zone(z.ZoneID),f,new Random(1)));
            foreach(var kind in new[]{"SumpholdCompositionPlanned","SumpholdArrivalsReserved","SumpholdArrivalsRejected"})
                Assert.Greater(DiagQuery.Apply(new DiagQuery.Filter{Category="worldgen",Kind=kind,Limit=10}).Records.Count,0,kind);
            Diag.ResetAll();
        }
    }
}
