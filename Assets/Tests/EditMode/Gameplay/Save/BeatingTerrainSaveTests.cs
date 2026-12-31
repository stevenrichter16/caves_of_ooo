using System;
using System.IO;
using System.Reflection;
using CavesOfOoo.Core;
using NUnit.Framework;

namespace CavesOfOoo.Tests
{
    public sealed class BeatingTerrainSaveTests
    {
        sealed class InspectedFloor : ExaminablePart
        {
            internal int Before, After;
            public override void OnBeforeSave(SaveWriter writer) { ++Before; Text = "Fresh clue"; }
            public override void OnAfterSave(SaveWriter writer) { ++After; Text = ""; }
        }

        static Entity Floor(string id)
        {
            var entity = new Entity { ID = id, BlueprintName = "Sand" };
            entity.SetTag("Terrain");
            entity.AddPart(new RenderPart());
            entity.AddPart(new PhysicsPart());
            entity.AddPart(new ExaminablePart());
            return entity;
        }

        static byte[] Pair(Entity first, Entity second, bool reuse)
        {
            using var stream = new MemoryStream();
            var writer = new SaveWriter(stream, reuse) { UseLegacyFieldWriters = !reuse };
            writer.WriteEntityReference(first);
            writer.WriteEntityReference(second);
            writer.WriteQueuedEntityBodies();
            return stream.ToArray();
        }

        [Test]
        public void EveryValueStillBelongsToItsOwnFloor()
        {
            var first = Floor("first");
            var second = Floor("second");
            foreach (var part in second.Parts)
            {
                var sample = new SaveGraphSerializer.TerrainBodies();
                var sink = new SaveWriter(Stream.Null);
                Assert.True(sample.TryWrite(second, sink));
                Assert.True(sample.TryWrite(second, sink));
                foreach (var field in part.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (field.Name == nameof(Part.ParentEntity) || field.IsInitOnly || field.IsNotSerialized) continue;
                    object old = field.GetValue(part);
                    object next = field.FieldType == typeof(string) ? (object)(old == null ? "" : null)
                        : field.FieldType == typeof(bool) ? !(bool)old
                        : field.FieldType == typeof(int) ? 79
                        : field.FieldType == typeof(float) ? BitConverter.Int32BitsToSingle(int.MinValue)
                        : field.FieldType.IsEnum ? Enum.ToObject(field.FieldType, -7) : first;
                    field.SetValue(part, next);
                    Assert.False(sample.TryWrite(second, sink), field.Name);
                    CollectionAssert.AreEqual(Pair(first, second, false), Pair(first, second, true), field.Name);
                    field.SetValue(part, old);
                }
            }
            first.GetPart<ExaminablePart>().Text = second.GetPart<ExaminablePart>().Text = "⛺ 𐐀";
            first.GetPart<PhysicsPart>().ThrowHeight = BitConverter.Int32BitsToSingle(0x7fc00001);
            second.GetPart<PhysicsPart>().ThrowHeight = BitConverter.Int32BitsToSingle(0x7fc00002);
            CollectionAssert.AreEqual(Pair(first, second, false), Pair(first, second, true));
            first.GetPart<PhysicsPart>().Equipped = second;
            second.GetPart<PhysicsPart>().InInventory = first;
            CollectionAssert.AreEqual(Pair(first, second, false), Pair(first, second, true));
        }

        [Test]
        public void SiteArtDoesNotMaskPlainOrWornGroundInTheSameSave()
        {
            var a = Floor("a");
            var b = Floor("b");
            var samples = new SaveGraphSerializer.TerrainBodies();
            var sink = new SaveWriter(Stream.Null);
            a.GetPart<RenderPart>().VisualID = "local";
            Assert.False(samples.TryWrite(a, sink));
            Assert.True(samples.TryWrite(b, sink));
            CollectionAssert.AreEqual(Pair(a, b, false), Pair(a, b, true));
            a.GetPart<RenderPart>().VisualID = b.GetPart<RenderPart>().VisualID;
            foreach (int surface in new[] { 0, 1, 3, -1, int.MaxValue })
            {
                b.IntProperties[BeatingPassageBuilder.Surface] = surface;
                Assert.True(samples.TryWrite(b, sink));
                CollectionAssert.AreEqual(Pair(a, b, false), Pair(a, b, true));
                a.IntProperties[BeatingPassageBuilder.Surface] = surface;
                CollectionAssert.AreEqual(Pair(a, b, false), Pair(a, b, true));
            }
            b.IntProperties["state"] = 0;
            Assert.False(samples.TryWrite(b, sink));
            CollectionAssert.AreEqual(Pair(a, b, false), Pair(a, b, true));
        }

        [Test]
        public void OrderedTagsPropertiesFieldChangesAndHooksKeepTheirOwnBytes()
        {
            var a = Floor("a");
            var b = Floor("b");
            a.SetTag("Vegetation");
            b.SetTag("Vegetation");
            var samples = new SaveGraphSerializer.TerrainBodies();
            var sink = new SaveWriter(Stream.Null);
            Assert.True(samples.TryWrite(a, sink));
            Assert.True(samples.TryWrite(b, sink));
            void Check()
            {
                Assert.False(samples.TryWrite(b, sink));
                CollectionAssert.AreEqual(Pair(a, b, false), Pair(a, b, true));
            }
            b.Tags.Clear();
            b.SetTag("Vegetation");
            b.SetTag("Terrain");
            Check();
            b.Tags.Clear();
            b.SetTag("Terrain", "other");
            b.SetTag("Vegetation");
            Check();
            b.SetTag("Terrain");
            Assert.True(samples.TryWrite(b, sink));
            b.IntProperties.Add("state", 8);
            Check();
            b.IntProperties.Clear();
            b.Properties.Add("state", "spent");
            Check();
            b.Properties.Clear();
            b.GetPart<ExaminablePart>().Text = "Updated after first use";
            Check();
            b.RemovePart(b.GetPart<ExaminablePart>());
            var probe = new InspectedFloor();
            b.AddPart(probe);
            Check();
            Assert.AreEqual(2, probe.Before);
            Assert.AreEqual(2, probe.After);
        }

        [Test]
        public void SixVisitedFormationsSaveExactlyTheOriginalBytesAndReload()
        {
            using var content = new DensityLootTestScope();
            using var fixture = new NewGameSaveFixture();
            var manager = OverworldZoneManager.CreateDetached(content.Factory, 65, true);
            string last = null;
            foreach (var pair in new[] { (19,12), (19,13), (19,14), (18,14), (17,14), (16,14) })
            {
                last = WorldMap.ToZoneID(pair.Item1, pair.Item2, 0);
                content.Seed(65 ^ FormationSelector.StableIndex(last, int.MaxValue));
                Assert.NotNull(manager.GetZone(last));
            }
            manager.SetActiveZone(last);
            var state = fixture.Fresh;
            state.ZoneManager = manager;
            state.ActiveZoneID = last;
            state.WorldSeed = 65;
            byte[] Snapshot(bool reuse)
            {
                using var stream = new MemoryStream();
                state.Save(new SaveWriter(stream, reuse) { UseLegacyFieldWriters = !reuse });
                return stream.ToArray();
            }
            var before = Snapshot(false);
            var after = Snapshot(true);
            Assert.Greater(before.Length, 1000000);
            Assert.True(before.AsSpan().SequenceEqual(after), "Full uncompressed save has changed.");
            using var input = new MemoryStream(after);
            var loaded = GameSessionState.Load(new SaveReader(input, content.Factory));
            Assert.AreEqual(6, loaded.ZoneManager.CachedZones.Count);
            Assert.AreEqual(last, loaded.ActiveZoneID);
            foreach (var entry in manager.CachedZones)
                Assert.AreEqual(entry.Value.EntityCount, loaded.ZoneManager.CachedZones[entry.Key].EntityCount);
            TestContext.WriteLine("Identical bytes " + after.Length);
        }
    }
}
