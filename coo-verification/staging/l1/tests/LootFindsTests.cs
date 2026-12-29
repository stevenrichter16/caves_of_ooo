using System.Collections.Generic;
using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Data;
using CavesOfOoo.Diagnostics;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// Loot finds (Docs/LOOT-FINDS.md): the census. Every figure here is the exact
    /// expected number of items of a category that one roll of a table yields, computed
    /// from the shipped JSON (independent rows: chance x mean count; pick tables: picks x
    /// weight share; table references recursed). The targets are the plan's; the
    /// counter-checks keep the two shipped rules — Choir country's natural containers and
    /// animals yield nothing manufactured, and humanoid death tables yield no weapons or
    /// armor (those come from the gear a creature visibly carries).
    /// </summary>
    public sealed class LootFindsTests
    {
        public enum Cat { Weapon, Armor, Offense, Other }
        private static EntityFactory factory; private static readonly Dictionary<string, Cat> cats = new Dictionary<string, Cat>();
        private static readonly HashSet<string> HarmfulTonics = new HashSet<string> { "Fire", "Frost", "Acid", "Lightning", "Poison", "Bleeding" };

        [OneTimeSetUp] public void Load()
        {
            factory = new EntityFactory(); factory.LoadBlueprints(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Blueprints/Objects.json")));
        }
        [SetUp] public void SetUp() { LootTableRegistry.ResetForTests(); LootTableRegistry.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/Loot/LootTables.json"))); Diag.ResetAll(); }
        [TearDown] public void TearDown() => LootTableRegistry.ResetForTests();

        public static Cat Classify(string blueprint)
        {
            if (cats.TryGetValue(blueprint, out var c)) return c;
            var e = factory.CreateEntity(blueprint);
            if (e == null) c = Cat.Other;
            else if (e.GetPart<MeleeWeaponPart>() != null) c = Cat.Weapon;
            else if (e.GetPart<ArmorPart>() != null) c = Cat.Armor;
            else if (e.GetPart<GasGrenadePart>() != null) c = Cat.Offense;
            else if (e.GetPart<StatusTonicPart>() is StatusTonicPart t && HarmfulTonics.Contains(t.EffectName)) c = Cat.Offense;
            else c = Cat.Other;
            cats[blueprint] = c; return c;
        }

        /// <summary>Exact expected count of <paramref name="cat"/> items from one roll of a table.</summary>
        public static double Expected(string table, Cat cat, int depth = 0)
        {
            var t = LootTableRegistry.Get(table); Assert.IsNotNull(t, "table " + table); Assert.Less(depth, 8, "no cycles");
            double Value(LootEntryData e) => (e.MinCount + e.MaxCount) / 2.0 * (string.IsNullOrEmpty(e.TableRef) ? (Classify(e.Blueprint) == cat ? 1 : 0) : Expected(e.TableRef, cat, depth + 1));
            if (!t.PickOne) return t.Entries.Sum(e => e.Chance / 100.0 * Value(e));
            double w = t.Entries.Sum(e => (double)e.Weight); double picks = (t.MinPicks + t.MaxPicks) / 2.0;
            return picks * t.Entries.Sum(e => e.Weight / w * Value(e));
        }

        // ════════════════ the classifier is honest ════════════════

        [TestCase("Dagger", Cat.Weapon)] [TestCase("Claymore", Cat.Weapon)] [TestCase("LeatherCap", Cat.Armor)] [TestCase("PlateArmor", Cat.Armor)]
        [TestCase("FireTonic", Cat.Offense)] [TestCase("StunGasGrenade", Cat.Offense)] [TestCase("HealingTonic", Cat.Other)] [TestCase("FireMoss", Cat.Other)] [TestCase("GoldCoin", Cat.Other)]
        public void TheClassifier_ReadsTheItemsOwnParts(string bp, Cat expected) => Assert.AreEqual(expected, Classify(bp));

        // ════════════════ the new pools ════════════════

        [TestCase("FindWeaponT1", Cat.Weapon)] [TestCase("FindWeaponT2", Cat.Weapon)] [TestCase("FindWeaponT3", Cat.Weapon)]
        [TestCase("FindArmorT1", Cat.Armor)] [TestCase("FindArmorT2", Cat.Armor)] [TestCase("FindArmorT3", Cat.Armor)]
        [TestCase("FindOffenseT1", Cat.Offense)] [TestCase("FindOffenseT2", Cat.Offense)] [TestCase("FindOffenseT3", Cat.Offense)]
        public void EachFindPool_YieldsExactlyOneItemOfItsKind(string pool, Cat cat)
        {
            var t = LootTableRegistry.Get(pool); Assert.IsNotNull(t, pool + " exists"); Assert.IsTrue(t.PickOne); Assert.AreEqual(1, t.MinPicks); Assert.AreEqual(1, t.MaxPicks);
            Assert.AreEqual(1.0, Expected(pool, cat), 1e-9, "every entry is of the pool's kind");
            Assert.IsFalse(t.Entries.Any(e => e.Blueprint != null && (e.Blueprint.StartsWith("Loaner") || e.Blueprint == "ForgedWeapon")), "no rentals or crafted outputs");
        }

        [Test]
        public void HigherTierPools_HoldBetterWeaponsAndArmor()
        {
            double MeanValue(string pool) { var t = LootTableRegistry.Get(pool); double w = t.Entries.Sum(e => (double)e.Weight); return t.Entries.Sum(e => e.Weight / w * (factory.CreateEntity(e.Blueprint).GetPart<CommercePart>()?.Value ?? 0)); }
            Assert.Less(MeanValue("FindWeaponT1"), MeanValue("FindWeaponT2")); Assert.Less(MeanValue("FindWeaponT2"), MeanValue("FindWeaponT3"));
            Assert.Less(MeanValue("FindArmorT1"), MeanValue("FindArmorT2")); Assert.Less(MeanValue("FindArmorT2"), MeanValue("FindArmorT3"));
        }

        // ════════════════ the targets ════════════════

        [TestCase("CrateT", 1, 0.25, 0.20, 0.20)] [TestCase("CrateT", 2, 0.30, 0.25, 0.25)] [TestCase("CrateT", 3, 0.35, 0.30, 0.30)]
        [TestCase("UrnT", 1, 0.15, 0.10, 0.0)] [TestCase("UrnT", 2, 0.20, 0.15, 0.0)] [TestCase("UrnT", 3, 0.25, 0.20, 0.0)]
        [TestCase("BoneCacheT", 1, 0.25, 0.20, 0.0)] [TestCase("BoneCacheT", 2, 0.30, 0.25, 0.0)] [TestCase("BoneCacheT", 3, 0.35, 0.30, 0.0)]
        [TestCase("StrongBoxT", 1, 0.20, 0.25, 0.20)] [TestCase("StrongBoxT", 2, 0.25, 0.30, 0.25)] [TestCase("StrongBoxT", 3, 0.30, 0.35, 0.30)]
        [TestCase("ReliquaryT", 1, 0.15, 0.15, 0.10)] [TestCase("ReliquaryT", 2, 0.20, 0.20, 0.15)] [TestCase("ReliquaryT", 3, 0.25, 0.25, 0.20)]
        [TestCase("AlchemyShelfT", 1, 0.0, 0.0, 0.30)] [TestCase("AlchemyShelfT", 2, 0.0, 0.0, 0.35)] [TestCase("AlchemyShelfT", 3, 0.0, 0.0, 0.40)]
        public void AManufacturedContainer_OftenHoldsMadeThings(string prefix, int tier, double weapon, double armor, double offense)
        {
            string table = prefix + tier;
            Assert.GreaterOrEqual(Expected(table, Cat.Weapon), weapon - 1e-9, table + " weapons");
            Assert.GreaterOrEqual(Expected(table, Cat.Armor), armor - 1e-9, table + " armor");
            Assert.GreaterOrEqual(Expected(table, Cat.Offense), offense - 1e-9, table + " offense");
        }

        [TestCase(1, 0.20)] [TestCase(2, 0.25)] [TestCase(3, 0.30)]
        public void AHumanoidsPockets_OftenHoldAThrowable_ButNeverAWeaponOrArmor(int tier, double offense)
        {
            string table = "DeathHumanoidT" + tier;
            Assert.GreaterOrEqual(Expected(table, Cat.Offense), offense - 1e-9);
            Assert.AreEqual(0.0, Expected(table, Cat.Weapon), 1e-9, "weapons come from the gear it visibly carries");
            Assert.AreEqual(0.0, Expected(table, Cat.Armor), 1e-9);
        }

        // ════════════════ what stays as it was ════════════════

        [TestCase("SackT")] [TestCase("BasketT")] [TestCase("HollowLogT")]
        public void NaturalContainers_StayNatural(string prefix)
        {
            // Choir country's pool is sacks, baskets and hollow logs; nothing manufactured is added to them.
            for (int tier = 1; tier <= 3; tier++)
                foreach (var cat in new[] { Cat.Weapon, Cat.Armor, Cat.Offense })
                    Assert.AreEqual(0.0, Expected(prefix + tier, cat), 1e-9, prefix + tier + " " + cat);
        }

        [Test]
        public void TheChoirCountryPool_StillHoldsOnlyNaturalContainers()
        {
            foreach (var kind in ContainerPlacementService.PoolFor(BiomeType.Grovelands, ContainerPlacementService.ZoneKind.Wilderness))
                for (int tier = 1; tier <= 3; tier++)
                    Assert.AreEqual(0.0, Expected(kind.TablePrefix + tier, Cat.Weapon) + Expected(kind.TablePrefix + tier, Cat.Armor) + Expected(kind.TablePrefix + tier, Cat.Offense), 1e-9, kind.Blueprint);
        }

        [TestCase("DeathBeastT1")] [TestCase("DeathBeastT2")] [TestCase("DeathBeastT3")] [TestCase("DeathConstructT2")] [TestCase("DeathConstructT3")]
        public void AnimalsAndConstructs_DropNoMadeThings(string table)
        {
            foreach (var cat in new[] { Cat.Weapon, Cat.Armor, Cat.Offense }) Assert.AreEqual(0.0, Expected(table, cat), 1e-9, table + " " + cat);
        }

        [Test]
        public void TheShippedTables_StillValidate()
        {
            var problems = LootTableRegistry.Validate(bp => factory.Blueprints.ContainsKey(bp));
            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        // ════════════════ the census record ════════════════

        [Test]
        public void TheCensus_RecordsEveryManufacturedPool_PerTier()
        {
            // One loot/Census record per (pool, tier): expected finds per container opened in that
            // biome's wilderness, by category. The audit is a query, not a log read.
            var pools = new (string name, BiomeType biome, ContainerPlacementService.ZoneKind kind)[]
            {
                ("Spread", BiomeType.Spread, ContainerPlacementService.ZoneKind.Wilderness), ("Beating", BiomeType.Beating, ContainerPlacementService.ZoneKind.Wilderness),
                ("Overwrit", BiomeType.Overwrit, ContainerPlacementService.ZoneKind.Wilderness), ("Sodden", BiomeType.Sodden, ContainerPlacementService.ZoneKind.Wilderness),
                ("Grovelands", BiomeType.Grovelands, ContainerPlacementService.ZoneKind.Wilderness), ("Underground", BiomeType.Cave, ContainerPlacementService.ZoneKind.Underground),
                ("Settlement", BiomeType.Spread, ContainerPlacementService.ZoneKind.Village),
            };
            int records = 0;
            foreach (var p in pools)
            {
                var pool = ContainerPlacementService.PoolFor(p.biome, p.kind); double w = pool.Sum(k => (double)k.Weight);
                for (int tier = 1; tier <= 3; tier++)
                {
                    double Per(Cat cat) => pool.Sum(k => k.Weight / w * (LootTableRegistry.Get(k.TablePrefix + tier) == null ? 0 : Expected(k.TablePrefix + tier, cat)));
                    Diag.Record("loot", "Census", payload: new { pool = p.name, tier, weapons = Per(Cat.Weapon), armor = Per(Cat.Armor), offense = Per(Cat.Offense) });
                    records++;
                    if (p.name == "Grovelands") Assert.AreEqual(0.0, Per(Cat.Weapon) + Per(Cat.Armor) + Per(Cat.Offense), 1e-9, "Choir country");
                    if (p.name == "Spread" || p.name == "Beating" || p.name == "Overwrit" || p.name == "Underground")
                        Assert.GreaterOrEqual(Per(Cat.Weapon) + Per(Cat.Armor) + Per(Cat.Offense), 0.35, p.name + " T" + tier + ": a made thing in at least one container in three");
                }
            }
            Assert.AreEqual(records, DiagQuery.Apply(new DiagQuery.Filter { Category = "loot", Kind = "Census", Limit = 100 }).Records.Count);
        }
    }
}
