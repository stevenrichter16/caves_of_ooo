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
