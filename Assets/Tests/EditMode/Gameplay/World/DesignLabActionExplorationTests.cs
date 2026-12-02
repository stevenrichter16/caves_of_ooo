using System;
using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    // Development instrument: replay actual offered commands from clean fixtures.
    // This is not a shipping planner, UI playtest, or model of human preferences.
    public sealed class DesignLabActionExplorationTests
    {
        internal sealed class Trial : FiftyWorldFixture, IDisposable
        {
            readonly EntityFactory oldForge;
            public int DeclaredActions { get; private set; }
            public Trial(string station = "forge", int timber = 1, int cord = 2)
            {
                SetUpWorld(); oldForge = ForgePart.Factory; ForgePart.Factory = Factory;
                MaterialProcessRegistry.ResetForTests();
                foreach (var cell in Zone.Cells) { cell.IsVisible = true; cell.Explored = true; }
                Actor.GetStat("Strength").BaseValue = 18; Actor.GetStat("Speed").BaseValue = 100;
                if (station == "forge") Place("TinkersForge");
                Carry("ReleasedExtractionTool");
                if (timber > 0) Carry("SalvagedTimber").GetPart<StackerPart>().StackCount = timber;
                if (cord > 0) Carry("KnotflaxCord").GetPart<StackerPart>().StackCount = cord;
                Carry("DryClaySpoil");
            }
            public void Dispose()
            {
                DragSystem.Release(Actor); ForgePart.Factory = oldForge;
                MaterialProcessRegistry.ResetForTests(); TearDownWorld();
            }
            public string State => "mass=" + Pack.GetCarriedWeight() + ";pack=" + string.Join(",",
                Pack.Objects.GroupBy(e => e.BlueprintName).OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => g.Key + ":" + g.Sum(e => e.GetPart<StackerPart>()?.StackCount ?? 1)));
            public Entity Item(string name) => Pack.Objects.Single(e => e.BlueprintName == name);
            public string[] Offers() => Pack.Objects.ToArray().SelectMany(item => Actions(item)
                .Where(a => !a.IsDisabled && a.Command?.StartsWith("MaterialProcess|", StringComparison.Ordinal) == true)
                .Select(a => item.BlueprintName + ":" + a.Command.Split('|')[1]))
                .Distinct().OrderBy(s => s, StringComparer.Ordinal).ToArray();
            public void Step(string key)
            {
                var parts = key.Split(':'); var item = Item(parts[0]);
                var row = Actions(item).Single(a => !a.IsDisabled && a.Command.StartsWith("MaterialProcess|" + parts[1] + "|", StringComparison.Ordinal));
                string before = State;
                Assert.True(Act(item, row.Command), key);
                DeclaredActions += (int)row.Time;
                TestContext.WriteLine("DL002 step=" + key + " command=" + row.Command + " display=" + row.Display
                    + " before=" + before + " after=" + State + " declaredActions=" + DeclaredActions);
            }
            public void ReclaimPoint()
            { Step("ReleasedExtractionTool:reclaim"); Step("RecoveredIronBlank:point"); }
            public void ReloadPoint()
            {
                var point = Item("IronSpikeComponent"); var loaded = PartRoundTripHelper.RoundTripEntityViaTokenGraph(point);
                Assert.True(Pack.RemoveObject(point)); Assert.True(Pack.AddObject(loaded));
                Assert.AreEqual(point.ID, loaded.ID);
            }
            public void UseSieve()
            {
                Step("DryClaySpoil:screen_size_grades");
                Assert.AreEqual(2, Count("FireClay")); Assert.AreEqual(1, Count("CoarseGrit"));
                Assert.AreEqual(1, Count("HandSieve")); Assert.AreEqual(0, Count("DryClaySpoil"));
            }
            public void UseSled()
            {
                var load = Place("FallenBeam", 10, 11); var sled = Item("CargoSled");
                int before = DragSystem.PenaltyFor(load);
                var fit = Actions(sled).Single(row => row.Command.StartsWith("FitCargoSled|", StringComparison.Ordinal));
                Assert.True(Act(sled, fit.Command));
                DeclaredActions += (int)fit.Time;
                TestContext.WriteLine("DL002 downstream=fit-sled;command=" + fit.Command + ";declaredActions=" + DeclaredActions);
                var haul = Actions(load).Single(row => row.Command == HandlingPart.HaulCommand);
                Assert.AreEqual(ActionTime.Unspecified, haul.Time);
                // InputHandler's legacy world-action route dispatches directly.
                // PerformInventoryActionCommand is used only by declared-time rows.
                var action = GameEvent.New("InventoryAction");
                action.SetParameter("Actor", Actor); action.SetParameter("Zone", Zone);
                action.SetParameter("Command", haul.Command); load.FireEventAndRelease(action);
                Assert.AreSame(load, DragSystem.GetDragged(Actor));
                Assert.AreSame(Actor, DragSystem.GetDragger(load));
                int after = DragSystem.PenaltyFor(load);
                Assert.Less(after, before);
                Assert.True(MovementSystem.TryMove(Actor, Zone, -1, 0));
                Assert.AreSame(Zone.GetCell(10, 10), Zone.GetEntityCell(load));
                Assert.AreSame(Zone.GetEntityCell(load), Zone.GetEntityCell(sled));
                TestContext.WriteLine("DL002 sled penalty=" + before + "->" + after + ";load=10,10;sled=10,10;route=legacy world event;movement=TryMove");
            }
            public void TightenCapacity() => Pack.MaxWeight = Pack.GetCarriedWeight() - 1;
            public int Total(string bp) => Count(bp);
            public int Mass => Pack.GetCarriedWeight();
        }

        [Test]
        public void NineSupplyCachesSelectTheLeastMassWithTwoDistinctToolChoices()
        {
            var winners = new List<(int timber, int cord, int mass)>();
            for (int timber = 0; timber <= 2; timber++)
                for (int cord = 0; cord <= 2; cord++)
                {
                    bool both = true; int initial = 0;
                    foreach (string goal in new[] { "make_hand_sieve", "make_cargo_sled" })
                    {
                        using var trial = new Trial("forge", timber, cord);
                        initial = trial.Mass; trial.ReclaimPoint();
                        string key = "IronSpikeComponent:" + goal;
                        bool feasible = trial.Offers().Contains(key);
                        if (feasible) trial.Step(key);
                        both &= feasible;
                        TestContext.WriteLine("DL005 timber=" + timber + ";cord=" + cord + ";mass=" + initial
                            + ";goal=" + goal + ";feasible=" + feasible + ";final=" + trial.State);
                    }
                    if (both) winners.Add((timber, cord, initial));
                }
            Assert.AreEqual(2, winners.Count); // (1,2) and the heavier (2,2).
            int minimum = winners.Min(w => w.mass);
            var selected = winners.Where(w => w.mass == minimum).ToArray();
            Assert.AreEqual(1, selected.Length); Assert.AreEqual(1, selected[0].timber); Assert.AreEqual(2, selected[0].cord);
            TestContext.WriteLine("DL005 selected=1,2;mass=" + minimum + ";candidates=9;goalReplays=18");
        }

        [TestCase("forge")]
        [TestCase("none")]
        public void EnumerateActualProcessPrefixesWithinThreeSteps(string station)
        {
            var queue = new Queue<string[]>(); queue.Enqueue(Array.Empty<string>());
            var endpoints = new HashSet<string>(); int attempted = 0;
            while (queue.Count != 0)
            {
                Assert.Less(attempted++, 64, "Registered replay budget exceeded.");
                var path = queue.Dequeue();
                using var trial = new Trial(station);
                foreach (var step in path) trial.Step(step);
                var offers = trial.Offers();
                TestContext.WriteLine("DL002 node=" + string.Join("/", path) + ";station=" + station
                    + ";" + trial.State + ";offers=" + string.Join(",", offers));
                if (path.Length == 3)
                {
                    if (trial.Total("HandSieve") == 1) endpoints.Add("sieve");
                    if (trial.Total("CargoSled") == 1) endpoints.Add("sled");
                    if (trial.Total("DischargeRod") == 1) endpoints.Add("rod");
                }
                else foreach (var offer in offers) queue.Enqueue(path.Append(offer).ToArray());
            }
            TestContext.WriteLine("DL002 explored=" + attempted + ";depth=3;endpoints=" + string.Join(",", endpoints.OrderBy(s => s)));
            CollectionAssert.AreEquivalent(station == "forge" ? new[] { "sieve", "sled", "rod" } : Array.Empty<string>(), endpoints);
            if (station == "none") Assert.AreEqual(1, attempted);
        }

        [TestCase(false, false)] [TestCase(true, false)]
        [TestCase(false, true)] [TestCase(true, true)]
        public void FiniteStockSupportsDifferentActualUsesAfterSavingPoint(bool sled, bool overweight)
        {
            using var trial = new Trial();
            if (overweight) trial.TightenCapacity();
            trial.ReclaimPoint(); trial.ReloadPoint();
            trial.Step("IronSpikeComponent:" + (sled ? "make_cargo_sled" : "make_hand_sieve"));
            Assert.AreEqual(0, trial.Total("ReleasedExtractionTool"));
            Assert.AreEqual(0, trial.Total("IronSpikeComponent"));
            Assert.AreEqual(0, trial.Total("SalvagedTimber"));
            Assert.AreEqual(0, trial.Total("KnotflaxCord"));
            Assert.AreEqual(3, trial.DeclaredActions);
            Assert.False(trial.Offers().Any(s => s.Contains(sled ? "make_hand_sieve" : "make_cargo_sled")));
            if (sled) trial.UseSled(); else trial.UseSieve();
        }
    }
}
