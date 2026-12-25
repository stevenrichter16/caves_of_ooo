using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    public sealed class IronSeepTests
    {
        static EntityFactory factory;
        [OneTimeSetUp] public void LoadOnce()
        {
            factory = new EntityFactory();
            factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        static Zone Open(int n)
        {
            var z = new Zone("Overworld." + n + ".3.0");
            for (int y = 0; y < Zone.Height; y++) for (int x = 0; x < Zone.Width; x++) z.AddEntity(factory.CreateEntity("Grass"), x, y);
            return z;
        }
        static Entity[] Seeps(Zone zone) => zone.GetAllEntities().Where(e => e.BlueprintName == "IronSeep").ToArray();

        [Test] public void ASeamLiesAgainstRockIsWalkableAndIsTheSameEveryTime()
        {
            (int, int) Build()
            {
                var zone = Open(4); zone.AddEntity(factory.CreateEntity("StoneWall"), 30, 12);
                var rng = new System.Random(5); new IronSeepBuilder(64, 100, byWater: false).BuildZone(zone, factory, rng);
                Assert.AreEqual(new System.Random(5).Next(), rng.Next(), "other content keeps its own dice");
                var seep = Seeps(zone).Single(); var (x, y) = zone.GetEntityPosition(seep);
                Assert.True(System.Math.Abs(x - 30) <= 1 && System.Math.Abs(y - 12) <= 1); Assert.True(zone.GetCell(x, y).IsPassable());
                return (x, y);
            }
            Assert.AreEqual(Build(), Build());
        }

        [Test] public void NoRockNoWaterNoSeam()
        {
            foreach (bool water in new[] { true, false })
            { var zone = Open(4); new IronSeepBuilder(64, 100, water).BuildZone(zone, factory, new System.Random(1)); Assert.IsEmpty(Seeps(zone)); }
        }

        [TestCase(BiomeType.Sodden)] [TestCase(BiomeType.Stump)]
        public void WildCountryHoldsSomeSeams(BiomeType biome)
        {
            var manager = new OverworldZoneManager(factory, 64); int zones = 0, seams = 0;
            for (int y = 0; y < WorldMap.Height && zones < 8; y++)
                for (int x = 0; x < WorldMap.Width && zones < 8; x++)
                {
                    string id = WorldMap.ToZoneID(x, y, 0);
                    if (manager.WorldMap.GetBiome(x, y) != biome || !WaysitePlan.IsEligible(manager, id)) continue;
                    zones++; seams += Seeps(manager.GetZone(id)).Length;
                }
            TestContext.WriteLine(biome + " " + seams + "/" + zones);
            Assert.That(seams, Is.InRange(2, 7));
        }

        [Test] public void OrdinaryCavesHoldSomeSeams()
        {
            var manager = new OverworldZoneManager(factory, 64); int zones = 0, seams = 0;
            for (int x = 1; x < WorldMap.Width && zones < 8; x++)
            {
                if (!WaysitePlan.IsEligible(manager, WorldMap.ToZoneID(x, 9, 0))) continue;
                zones++; seams += Seeps(manager.GetZone(WorldMap.ToZoneID(x, 9, 1))).Length;
            }
            TestContext.WriteLine("caves " + seams + "/" + zones);
            Assert.That(seams, Is.InRange(1, 7));
        }
    }
}
