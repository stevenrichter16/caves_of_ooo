using System;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class GladeInterventionTests
    {
        [TestCase(1)]
        [TestCase(64)]
        [TestCase(1729)]
        public void ARealThreatIsVisibleAndWithinReachBeforeTheWorkerTakesDamage(int seed)
        {
            using var content = new DensityLootTestScope();
            content.Seed(seed);
            FactionManager.Initialize(UnityEngine.Resources.Load<UnityEngine.TextAsset>("Content/Data/Factions").text);
            try
            {
                TurnManager.World = null;
                var zone = new Zone(ReferenceGladePlan.ZoneID);
                Assert.True(new ReferenceGladeBuilder(seed, true).BuildZone(zone, content.Factory, new Random(seed)));
                var player = content.Factory.CreateEntity("Player");
                if (player.GetPart<BrainPart>() is BrainPart unused) player.RemovePart(unused);
                Assert.True(zone.AddEntity(player, 40, 12));
                var clock = new TurnManager();
                var creatures = zone.GetEntitiesWithTag("Creature");
                var worker = creatures.Single(e => e.BlueprintName == "Villager");
                int hp = worker.GetStatValue("Hitpoints");
                int index = 0;
                foreach (var actor in creatures)
                {
                    clock.AddEntity(actor);
                    if (actor.GetPart<BrainPart>() is not BrainPart brain) continue;
                    brain.CurrentZone = zone;
                    brain.Rng = new Random(seed * 8179 + index++ * 607);
                    var home = zone.GetEntityCell(actor);
                    brain.StartingCellX = home.X;
                    brain.StartingCellY = home.Y;
                }
                Assert.AreSame(player, clock.ProcessUntilPlayerTurn());
                var caller = zone.GetEntityCell(worker);
                Assert.AreEqual((37, 17), (caller.X, caller.Y));
                Assert.IsNull(worker.GetPart<BrainPart>().Target);
                var pursuers = creatures.Where(e => e.GetPart<BrainPart>()?.Target == worker).ToList();
                Assert.AreEqual(2, pursuers.Count);

                // Control observation separately from the encounter itself.
                zone.ForEachCell((c, x, y) => { c.IsVisible = false; c.Explored = true; });
                caller.IsVisible = true;
                Assert.IsNull(FirstHourGuidance.GladeAlarm(player, zone));
                foreach (var e in pursuers) zone.GetEntityCell(e).IsVisible = true;
                Assert.That(FirstHourGuidance.GladeAlarm(player, zone), Does.Contain("southwest"));
                caller.IsVisible = false;
                Assert.IsNull(FirstHourGuidance.GladeAlarm(player, zone));
                caller.IsVisible = true;
                worker.GetPart<RenderPart>().Visible = false;
                Assert.IsNull(FirstHourGuidance.GladeAlarm(player, zone));
                worker.GetPart<RenderPart>().Visible = true;
                Assert.AreEqual(10, clock.TickCount);

                // Spend the first action elsewhere. The actual projectile query
                // still has a clean line. A player can also leave or do nothing.
                clock.EndTurn(player, zone);
                Assert.AreSame(player, clock.ProcessUntilPlayerTurn());
                var target = SkillLine.Collect(zone, player, 40, 12, 0, 1, 5).FirstOrDefault();
                CollectionAssert.Contains(pursuers, target);
                Assert.AreEqual(hp, worker.GetStatValue("Hitpoints"));
                Assert.AreSame(worker, target.GetPart<BrainPart>().Target);
            }
            finally { FactionManager.Reset(); }
        }

        [TestCase(27)]
        [TestCase(51)]
        public void AnOccupiedApproachKeepsItsReedAndHasARoomyFallback(int seed)
        {
            var plan = ReferenceGladePlan.Create(seed, true);
            var resident = plan.Placements.Single(p => p.Blueprint == "Villager");
            Assert.AreEqual((37, 18), (resident.X, resident.Y));
            Assert.True(plan.Placements.Any(p => p.X == 37 && p.Y == 17 && p.Blueprint == "Reeds"));
            Assert.AreEqual(2, plan.Placements.Count(p => p.X == 37 && p.Y == 18));
        }
    }
}
