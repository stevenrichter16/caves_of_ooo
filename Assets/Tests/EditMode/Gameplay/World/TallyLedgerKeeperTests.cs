using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Tally is the Concord's seat (map 10,14) and until now kept no ledger, so the carriage and the Factor's credit stopped short of it. A fresh Tally now gets one living Concord Factor
    /// in its Exchange Hall, placed by <see cref="TallyLedgerKeeperBuilder"/> after the profile owners and before population. The plan names the cell (so layout stays one authority); the
    /// builder places the real blueprint, validates it, and omits the keeper (never the town) when anything about it is wrong. A town already cached in a save is never edited.
    /// </summary>
    public sealed class TallyLedgerKeeperTests
    {
        static readonly int[] Seeds = Enumerable.Range(0, 32).Concat(new[] { 64, 1729, 729490642, int.MinValue, int.MaxValue }).ToArray();

        [SetUp] public void Setup() { CinderholdCompositionTests.LoadLoot(); Diag.ResetAll(); FactionManager.Initialize(); PlayerReputation.Reset(); MessageLog.Clear(); }
        [TearDown] public void Teardown() { LootTableRegistry.ResetForTests(); Diag.ResetAll(); FactionManager.Reset(); PlayerReputation.Reset(); MessageLog.Clear(); }

        /// <summary>The native base and the profile owners, as the pipeline has them just before the keeper is due.</summary>
        static Zone Town(EntityFactory f, int seed, out TallyCompositionBuilder terrain)
        {
            var z = new Zone(TallyCompositionPlan.ZoneID); terrain = new TallyCompositionBuilder(seed);
            Assert.IsTrue(terrain.BuildZone(z, f, new Random(1)), "fixture: the base builds");
            Assert.IsTrue(new TallyProfileBuilder(terrain).BuildZone(z, f, new Random(1)), "fixture: the profile owners place");
            return z;
        }
        static Entity[] Factors(Zone z) => z.GetAllEntities().Where(e => e.BlueprintName == "ConcordFactor").ToArray();
        static string[] Omissions() => Diag.Snapshot(200).Where(r => r.Kind == "TallyLedgerKeeperOmitted").Select(r => r.PayloadJson).ToArray();
        static readonly (int, int)[] Steps = { (0, 1), (0, -1), (1, 0), (-1, 0) };

        // ── the plan names one cell ──

        [Test] public void EveryLayoutNamesOneHallCellClearOfEveryRouteFixtureAndService()
        {
            foreach (int seed in Seeds)
            {
                var p = TallyCompositionPlan.Create(TallyCompositionPlan.ZoneID, seed);
                Assert.IsTrue(p.TryGetLedgerCell(out int x, out int y), "seed " + seed);
                var hall = p.Rooms.Single(r => r.Role == "ExchangeHall");
                Assert.IsTrue(x > hall.X && x < hall.X + hall.Width - 1 && y > hall.Y && y < hall.Y + hall.Height - 1, "inside the hall, seed " + seed);
                Assert.IsTrue(p.IsInterior(x, y)); Assert.IsFalse(p.IsReserved(x, y), "a desk is not a reserved route or fixture"); Assert.IsFalse(p.IsApproach(x, y)); Assert.IsNull(p.ObjectAt(x, y));
                foreach (string bp in new[] { "Merchant", "Quartermaster", "Innkeeper" })
                    if (p.TryGetServiceCell(bp, out int sx, out int sy)) Assert.AreNotEqual((sx, sy), (x, y), bp + " keeps its own cell, seed " + seed);
                foreach (var owner in p.Profile) Assert.AreNotEqual((owner.X, owner.Y), (x, y));
                Assert.IsTrue(Steps.Any(d => p.IsApproach(x + d.Item1, y + d.Item2)), "a walkway runs beside the desk, seed " + seed);
                Assert.IsTrue(TallyCompositionPlan.Create(TallyCompositionPlan.ZoneID, seed).TryGetLedgerCell(out int x2, out int y2) && (x2, y2) == (x, y), "the same seed names the same cell");
            }
        }

        [Test] public void TheKeeperIsNotAPopulationServiceAndTheSignatureIsUnchanged()
        {
            var p = TallyCompositionPlan.Create(TallyCompositionPlan.ZoneID, 64);
            Assert.IsFalse(p.TryGetServiceCell("ConcordFactor", out _, out _), "population never places the keeper");
            Assert.IsFalse(p.Signature().Contains("ConcordFactor"), "the base layout record is the one that was already published");
        }

        // ── the builder ──

        [Test] public void TheBuilderRunsAfterTheArrivalReservationAndBeforePopulation()
        {
            var b = new TallyLedgerKeeperBuilder(new TallyCompositionBuilder(64));
            Assert.That(b.Priority, Is.GreaterThan(new TallyArrivalReservationBuilder(null).Priority).And.LessThan(4000));
            Assert.AreEqual("TallyLedgerKeeper", b.Name);
        }

        [Test] public void ItPlacesExactlyOneValidFactorOnThePlannedCellAndRefusesReplayAndForeignZones()
        {
            var f = GrovelandsCompositionTests.Factory(); var z = Town(f, 64, out var terrain); int before = z.EntityCount; var keeper = new TallyLedgerKeeperBuilder(terrain);
            Assert.IsTrue(keeper.BuildZone(z, f, new Random(1)));
            var factors = Factors(z); Assert.AreEqual(1, factors.Length); Assert.AreEqual(before + 1, z.EntityCount, "one owner added and nothing else touched");
            Assert.IsTrue(terrain.Plan.TryGetLedgerCell(out int x, out int y)); Assert.AreEqual((x, y), z.GetEntityPosition(factors[0]));
            Assert.IsTrue(TallyCompositionBuilder.ValidKeeper(factors[0])); Assert.AreEqual(z.ZoneID, factors[0].Properties["SettlementId"]);
            Assert.IsFalse(keeper.BuildZone(z, f, new Random(1)), "a replay is refused"); Assert.AreEqual(1, Factors(z).Length); Assert.AreEqual(before + 1, z.EntityCount);
            Assert.IsFalse(keeper.BuildZone(new Zone(z.ZoneID), f, new Random(1)), "a different graph at the same address is not the realized town");
        }

        [Test] public void ItNeedsTheBaseAndTheProfileFirst()
        {
            var f = GrovelandsCompositionTests.Factory();
            var bare = new TallyCompositionBuilder(64); var zBare = new Zone(TallyCompositionPlan.ZoneID);
            Assert.IsFalse(new TallyLedgerKeeperBuilder(bare).BuildZone(zBare, f, new Random(1)), "no base built"); Assert.AreEqual(0, zBare.EntityCount);
            var based = new TallyCompositionBuilder(64); var zBased = new Zone(TallyCompositionPlan.ZoneID); Assert.IsTrue(based.BuildZone(zBased, f, new Random(1))); int n = zBased.EntityCount;
            Assert.IsFalse(new TallyLedgerKeeperBuilder(based).BuildZone(zBased, f, new Random(1)), "profile owners not placed yet"); Assert.AreEqual(n, zBased.EntityCount);
            Assert.IsFalse(new TallyLedgerKeeperBuilder(null).BuildZone(zBased, f, new Random(1)));
            Assert.IsFalse(new TallyLedgerKeeperBuilder(based).BuildZone(null, f, new Random(1)));
        }

        [Test] public void ARebuiltBaseOnTheSameBuilderMayPlaceItsKeeperAgain()
        {
            var f = GrovelandsCompositionTests.Factory(); var terrain = new TallyCompositionBuilder(64); var z = new Zone(TallyCompositionPlan.ZoneID);
            Assert.IsTrue(terrain.BuildZone(z, f, new Random(1))); Assert.IsTrue(new TallyProfileBuilder(terrain).BuildZone(z, f, new Random(1))); var keeper = new TallyLedgerKeeperBuilder(terrain);
            Assert.IsTrue(keeper.BuildZone(z, f, new Random(1)));
            foreach (var e in z.GetAllEntities()) z.RemoveEntity(e); // the pipeline's retry: clear the zone and run every builder again
            Assert.IsTrue(terrain.BuildZone(z, f, new Random(1))); Assert.IsTrue(new TallyProfileBuilder(terrain).BuildZone(z, f, new Random(1)));
            Assert.IsTrue(keeper.BuildZone(z, f, new Random(1)), "a retry is not a replay"); Assert.AreEqual(1, Factors(z).Length);
        }

        // ── the validator ──

        [Test] public void TheValidatorAcceptsTheShippedFactorAndRejectsEveryCounterfeit()
        {
            var f = GrovelandsCompositionTests.Factory();
            Entity Fresh() => f.CreateEntity("ConcordFactor");
            Assert.IsTrue(TallyCompositionBuilder.ValidKeeper(Fresh()), "counter-check: the shipped blueprint is accepted");
            Assert.IsFalse(TallyCompositionBuilder.ValidKeeper(null));
            Assert.IsFalse(TallyCompositionBuilder.ValidKeeper(f.CreateEntity("Villager")), "another person is not the keeper");
            Assert.IsFalse(TallyCompositionBuilder.ValidKeeper(f.CreateEntity("SaccharineEnvoy")), "the Envoy is the Last Counter's clerk, not a Factor");
            var cases = new (string what, Action<Entity> spoil)[]
            {
                ("no credit tag", e => e.Tags.Remove(ConcordAccount.CreditTag)),
                ("no ledger tag", e => e.Tags.Remove(ConcordAccount.LedgerTag)),
                ("another faction", e => e.SetTag("Faction", "Villagers")),
                ("another conversation", e => e.GetPart<ConversationPart>().ConversationID = "Villager_1"),
                ("dead", e => e.GetStat("Hitpoints").BaseValue = 0),
                ("wanders from the desk", e => e.GetPart<BrainPart>().Wanders = true),
                ("hidden", e => e.GetPart<RenderPart>().Visible = false),
                ("another glyph", e => e.GetPart<RenderPart>().RenderString = "g"),
                ("not solid", e => e.GetPart<PhysicsPart>().Solid = false),
                ("takeable", e => e.GetPart<PhysicsPart>().Takeable = true),
                ("no brain", e => e.RemovePart(e.GetPart<BrainPart>())),
            };
            foreach (var c in cases) { var e = Fresh(); c.spoil(e); Assert.IsFalse(TallyCompositionBuilder.ValidKeeper(e), c.what); }
        }

        // ── anything wrong omits the keeper and never touches the town ──

        [Test] public void AMissingOrSpoiledBlueprintOmitsTheKeeperAndLeavesTheTownAlone()
        {
            foreach (var spoil in new Action<EntityFactory>[] { f => f.Blueprints.Remove("ConcordFactor"), f => f.Blueprints["ConcordFactor"].Tags.Remove(ConcordAccount.CreditTag), f => f.Blueprints["ConcordFactor"].Tags["Faction"] = "Villagers" })
            {
                var f = GrovelandsCompositionTests.Factory(); var z = Town(f, 64, out var terrain); int before = z.EntityCount; spoil(f); Diag.ResetAll();
                Assert.IsTrue(new TallyLedgerKeeperBuilder(terrain).BuildZone(z, f, new Random(1)), "the town stands without its keeper: the pipeline is not asked to regenerate it");
                Assert.AreEqual(0, Factors(z).Length); Assert.AreEqual(before, z.EntityCount);
                Assert.That(Omissions().Single(), Does.Contain("invalid-keeper"));
            }
        }

        [Test] public void ABlockedOrOccupiedDeskOmitsTheKeeperAndRemovesNothing()
        {
            var f = GrovelandsCompositionTests.Factory();
            foreach (string blocker in new[] { "TentWall", "Crate", "Villager", "Well" })
            {
                var z = Town(f, 64, out var terrain); Assert.IsTrue(terrain.Plan.TryGetLedgerCell(out int x, out int y));
                var other = f.CreateEntity(blocker); Assert.IsTrue(z.AddEntity(other, x, y), "fixture: " + blocker); int before = z.EntityCount; Diag.ResetAll();
                Assert.IsTrue(new TallyLedgerKeeperBuilder(terrain).BuildZone(z, f, new Random(1)), blocker);
                Assert.AreEqual(0, Factors(z).Length, blocker); Assert.AreEqual(before, z.EntityCount, blocker); Assert.IsTrue(z.GetCell(x, y).Objects.Contains(other), "what stood there still stands");
                Assert.That(Omissions().Single(), Does.Contain("ledger-cell"), blocker);
            }
        }

        [Test] public void StairsOnTheDeskOmitTheKeeperToo()
        {
            var f = GrovelandsCompositionTests.Factory(); var z = Town(f, 64, out var terrain); Assert.IsTrue(terrain.Plan.TryGetLedgerCell(out int x, out int y));
            var stairs = f.CreateEntity("StairsDown"); Assert.IsTrue(z.AddEntity(stairs, x, y)); Diag.ResetAll();
            Assert.IsTrue(new TallyLedgerKeeperBuilder(terrain).BuildZone(z, f, new Random(1))); Assert.AreEqual(0, Factors(z).Length); Assert.That(Omissions().Single(), Does.Contain("ledger-cell"));
        }

        [Test] public void AReservedDeskCellOmitsTheKeeper()
        {
            var f = GrovelandsCompositionTests.Factory(); var z = Town(f, 64, out var terrain); Assert.IsTrue(terrain.Plan.TryGetLedgerCell(out int x, out int y));
            z.GenReservedCells.Add((x, y)); Diag.ResetAll();
            Assert.IsTrue(new TallyLedgerKeeperBuilder(terrain).BuildZone(z, f, new Random(1))); Assert.AreEqual(0, Factors(z).Length); Assert.That(Omissions().Single(), Does.Contain("ledger-cell"));
        }

        // ── the real pipeline ──

        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)] [TestCase(1)]
        public void AFreshTallyHasExactlyOneKeeperOnItsPlannedCellKeepingTheLedgerAndExtendingCredit(int seed)
        {
            var z = new OverworldZoneManager(GrovelandsCompositionTests.Factory(), seed).GetZone(TallyCompositionPlan.ZoneID); var p = TallyCompositionPlan.Create(TallyCompositionPlan.ZoneID, seed);
            var factor = Factors(z).Single(); Assert.IsTrue(p.TryGetLedgerCell(out int x, out int y)); Assert.AreEqual((x, y), z.GetEntityPosition(factor));
            Assert.AreEqual(ConcordAccount.Faction, factor.GetTag("Faction")); Assert.IsTrue(ConcordAccount.KeepsLedger(factor)); Assert.IsTrue(ConcordAccount.ExtendsCredit(factor));
            Assert.IsTrue(factor.GetStatValue("Hitpoints") > 0); Assert.IsFalse(factor.GetPart<BrainPart>().Wanders, "the keeper stays at the desk");
            Assert.IsTrue(ConcordCarriage.AtPost(factor, out var post) && post.ZoneId == TallyCompositionPlan.ZoneID && post.Profile == TallyCompositionPlan.ProfileID, "the seat is a post");
            foreach (string bp in new[] { "Merchant", "Quartermaster", "Innkeeper" })
            { var e = z.GetAllEntities().Single(v => v.BlueprintName == bp); Assert.IsTrue(p.TryGetServiceCell(bp, out int sx, out int sy)); Assert.AreEqual((sx, sy), z.GetEntityPosition(e), bp + " still keeps its planned frontage"); }
        }

        [TestCase(64)] [TestCase(1729)] [TestCase(729490642)]
        public void TheKeeperNeverCutsTheTownApart(int seed)
        {
            var z = new OverworldZoneManager(GrovelandsCompositionTests.Factory(), seed).GetZone(TallyCompositionPlan.ZoneID);
            Assert.AreEqual(1, Factors(z).Length, "fixture: the keeper stands");
            var seen = LastCounterCompositionTests.FloodAllCells(z); Assert.IsTrue(LastCounterCompositionTests.AllOpenCellsReached(z, seen), "with the keeper (and every other resident) in place");
            var factor = Factors(z).Single(); var at = z.GetEntityPosition(factor);
            Assert.IsTrue(Steps.Any(d => z.InBounds(at.x + d.Item1, at.y + d.Item2) && seen[at.x + d.Item1, at.y + d.Item2]), "a visitor can walk up to the desk");
        }

        [Test] public void ACreditLineIsExtendedAtTheSeatAndSettledThere()
        {
            var factor = Factors(new OverworldZoneManager(GrovelandsCompositionTests.Factory(), 64).GetZone(TallyCompositionPlan.ZoneID)).Single();
            var player = GrovelandsCompositionTests.Factory().CreateEntity("Player"); TradeSystem.SetDrams(player, 0);
            Assert.IsNull(ConcordAccount.Borrow(factor, player, 10, 100)); Assert.AreEqual(10, TradeSystem.GetDrams(player)); Assert.AreEqual(12, ConcordAccount.Debt(player), "ten and the Concord's fee");
            TradeSystem.SetDrams(player, 12); Assert.IsNull(ConcordAccount.Repay(factor, player, 12, 200)); Assert.AreEqual(0, ConcordAccount.Debt(player)); Assert.AreEqual(0, TradeSystem.GetDrams(player), "the fee was a sink, nothing came back");
        }

        // ── saves ──

        [Test] public void ATownAlreadyCachedInASaveIsNeverGivenAKeeper()
        {
            var f = GrovelandsCompositionTests.Factory(); var manager = new OverworldZoneManager(f, 64);
            var old = new Zone(TallyCompositionPlan.ZoneID); var floor = f.CreateEntity("StoneFloor"); Assert.IsTrue(old.AddEntity(floor, 10, 10)); int version = old.EntityVersion;
            manager.ReplaceLoadedState(new Dictionary<string, Zone> { { TallyCompositionPlan.ZoneID, old } }, TallyCompositionPlan.ZoneID, new Dictionary<string, List<ZoneConnection>>());
            Assert.AreSame(old, manager.GetZone(TallyCompositionPlan.ZoneID)); Assert.AreEqual(0, Factors(old).Length); Assert.AreEqual(1, old.EntityCount); Assert.AreEqual(version, old.EntityVersion);
        }

        [Test] public void TheNativeBlueprintStillOpensTheSameConversationAndWorksInAnotherTown()
        {
            // counter-check: the Factor is the shipped Cinderhold blueprint, not a Tally-only copy, so one ledger and one conversation serve every post
            var f = GrovelandsCompositionTests.Factory(); var factor = f.CreateEntity("ConcordFactor");
            Assert.AreEqual("ConcordFactor_1", factor.GetPart<ConversationPart>().ConversationID); Assert.IsTrue(TallyCompositionBuilder.ValidKeeper(factor));
        }
    }
}
