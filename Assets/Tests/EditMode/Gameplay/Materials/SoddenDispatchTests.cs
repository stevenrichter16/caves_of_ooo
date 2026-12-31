using System.Collections.Generic;
using System.Linq;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class SoddenDispatchTests
    {
        private sealed class Recorder : Part
        {
            internal List<Entity> Ended;
            internal System.Action OnEnd;
            public override bool HandleEvent(GameEvent e)
            {
                if (e.ID == "EndTurn")
                {
                    Ended.Add(ParentEntity);
                    OnEnd?.Invoke();
                }
                return true;
            }
        }

        // Fetch in a deliberately different order from both scan lines.
        // The old dispatch order is X, then Y, then collection order.
        static Entity[] Scatter(Zone zone, int count, List<Entity> ended, bool shared)
        {
            var owners = new Entity[count];
            for (int i = 0; i < count; i++)
            {
                int k = shared && i == count-1 ? 0 : (i * 191) % (Zone.Width * Zone.Height);
                var e = owners[i] = new Entity();
                e.AddPart(new Recorder { Ended = ended });
                e.AddPart(new ThermalPart { Temperature = 100f, AmbientDecayRate = .1f });
                Assert.True(zone.AddEntity(e, k % Zone.Width, k / Zone.Width));
            }
            return owners;
        }

        static List<Entity> Sequence(Zone zone, IEnumerable<Entity> owners)
            => owners.OrderBy(e => zone.GetEntityCell(e).X)
                .ThenBy(e => zone.GetEntityCell(e).Y)
                .ThenBy(e => zone.GetEntityCell(e).Objects.IndexOf(e)).ToList();

        [TestCase(63, false)]
        [TestCase(64, false)]
        [TestCase(817, false)]
        [TestCase(817, true)]
        [TestCase(2000, false)]
        public void CoolingKeepsEveryEndTurnInCellOrder(int count, bool shared)
        {
            var zone = new Zone("long-mire");
            var ended = new List<Entity>();
            var owners = Scatter(zone, count, ended, shared);
            var expected = Sequence(zone, owners);
            MaterialSimSystem.TickMaterialEntities(zone);
            CollectionAssert.AreEqual(expected, ended);
            Assert.True(owners.All(e => e.GetPart<ThermalPart>().Temperature < 100f));
        }

        [Test]
        public void MireRenewalKeepsTheOriginalOrderWhenAReceiverReplacesItself()
        {
            var zone = new Zone("mire-renewal");
            var owners = new List<Entity>();
            for (int i = 0; i < 817; ++i)
            {
                var owner = new Entity();
                if (i != 812)
                    owner.AddPart(new TileStateSourcePart { Coating = "bog-mire", CoatingTurns = 3 });
                Assert.True(zone.AddEntity(owner, i % Zone.Width, i / Zone.Width));
                owners.Add(owner);
            }
            var visited = new List<int>();
            zone.TileState.OnCellChanged = (x, y) =>
            {
                int k = y * Zone.Width + x;
                visited.Add(k);
                if (k == 220)
                {
                    Assert.True(zone.RemoveEntity(owners[k]));
                    owners[812].AddPart(new TileStateSourcePart { Coating = "water", CoatingTurns = 3 });
                    var replacement = new Entity();
                    replacement.AddPart(new TileStateSourcePart { Coating = "oil", CoatingTurns = 2 });
                    Assert.True(zone.AddEntity(replacement, 0, 20));
                }
                else if (k == 780 && owners[811].HasPart<TileStateSourcePart>())
                {
                    Assert.True(owners[811].RemovePart(owners[811].GetPart<TileStateSourcePart>()));
                }
            };
            ZoneTileStateSystem.SeedTerrainSources(zone);
            CollectionAssert.AreEqual(Enumerable.Range(0, 817).Where(k => k != 811), visited);
            Assert.False(zone.TileState.HasCoating(0, 20, "oil"));
            Assert.True(zone.TileState.HasCoating(812 % Zone.Width, 812 / Zone.Width, "water"));
            visited.Clear();
            ZoneTileStateSystem.SeedTerrainSources(zone);
            Assert.AreEqual(1, visited.Count(k => k == 20 * Zone.Width));
            Assert.AreEqual(816, visited.Count);
        }

        [Test]
        public void RebuildRanksAfterCallbacksMoveAndUnseatSources()
        {
            var zone = new Zone("shifted-mire");
            var ended = new List<Entity>();
            var owners = Scatter(zone, 657, ended, false);
            var expected = Sequence(zone, owners);
            var first = expected[0].GetPart<Recorder>();
            var late = expected[601];
            var removed = expected[321];
            first.OnEnd = () =>
            {
                Assert.True(zone.MoveEntity(late, 0, 0));
                zone.RemoveEntity(removed);
                first.OnEnd = null;
            };
            expected.Remove(removed);
            MaterialSimSystem.TickMaterialEntities(zone);
            CollectionAssert.AreEqual(expected, ended);
            ended.Clear();
            MaterialSimSystem.TickMaterialEntities(zone);
            CollectionAssert.AreEqual(Sequence(zone, expected), ended);
            Assert.AreSame(late, ended[1]);
        }
    }
}
