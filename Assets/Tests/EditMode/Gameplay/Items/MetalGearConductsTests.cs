using System.IO;
using System.Linq;
using CavesOfOoo.Core;
using CavesOfOoo.Skills;
using CavesOfOoo.Data;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests
{
    /// <summary>
    /// S27 (Docs/SYSTEMIC-DEPTH.md): a dropped long sword bridges a charge from one puddle to the next.
    /// So does everything else that is plainly a piece of metal, including the sword you forged.
    /// </summary>
    public sealed class MetalGearConductsTests : FiftyWorldFixture
    {
        [TearDown] public void Clear() => TileReactionSystem.ResetForTests();

        // Water at 12 and 14; the gear lies on dry ground at 13 between them.
        bool Bridges(Entity gear)
        {
            TileReactionSystem.Initialize(File.ReadAllText(Path.Combine(Application.dataPath, "Resources/Content/Data/TileReactions/Reactions.json")));
            Zone.TileState.WriteCoating(12, 10, "water", 8); Zone.TileState.WriteCoating(14, 10, "water", 8);
            if (gear != null) Assert.True(Zone.AddEntity(gear, 13, 10));
            var victim = Place("Villager", 14); victim.RemovePart(victim.GetPart<BrainPart>());
            int before = victim.GetStatValue("Hitpoints");
            ZoneTileStateSystem.AddCharge(Zone, 12, 10, 3, Actor, "test"); ZoneTileStateSystem.ResolveAfterAbility(Zone, Actor);
            return victim.GetStatValue("Hitpoints") < before || victim.HasEffect<ElectrifiedEffect>();
        }

        [TestCase("LongSword")] [TestCase("Hatchet")] [TestCase("Claymore")] [TestCase("Warhammer")] [TestCase("LoanerDagger")]
        [TestCase("LoanerSpear")] [TestCase("LoanerLongsword")] [TestCase("SeveranceEdge")] [TestCase("BreacherCleaver")]
        [TestCase("IronHelmet")] [TestCase("IronBuckler")] [TestCase("PlateArmor")] [TestCase("RivetedPlate")]
        [TestCase("SteelBladeComponent")] [TestCase("IronSpikeComponent")]
        public void AMetalThingCarriesTheCharge(string blueprint) => Assert.True(Bridges(Factory.CreateEntity(blueprint)));

        [TestCase("")] [TestCase("Cudgel")] [TestCase("LeatherCap")] [TestCase("Cloak")] [TestCase("OakHaftComponent")] [TestCase("EchoKnife")]
        public void DryGroundWoodAndClothStillStopIt_Counter(string blueprint)
            => Assert.False(Bridges(blueprint == "" ? null : Factory.CreateEntity(blueprint)));

        [TestCase("SteelBladeComponent", true)] [TestCase("IronSpikeComponent", true)] [TestCase("CinderhookAxeHeadComponent", true)]
        [TestCase("TepuiboneHeadComponent", false)]
        public void AForgedWeaponIsWhatItsHeadIs(string head, bool carries)
        {
            Assert.True(WeaponForgingService.TryForge(Actor, Factory, Carry(head), Carry("OakHaftComponent"), Carry("LeatherBindingComponent"), out var weapon, out string reason), reason);
            Assert.AreEqual(carries ? "carries electricity" : null, MaterialBehaviour.Describe(weapon));
            Pack.RemoveObject(weapon); Assert.AreEqual(carries, Bridges(weapon));
        }

        [Test] public void ItSaysSoWhenExamined()
        {
            string At(string blueprint) => MaterialBehaviour.Describe(Factory.CreateEntity(blueprint));
            Assert.AreEqual(At("LongSword"), At("Claymore")); Assert.IsNotEmpty(At("Claymore"));
        }

        // S36: a hammer blow breaks what can be damaged and mended, and nothing else.
        [TestCase("LongSword", true)] [TestCase("LeatherArmor", true)] [TestCase("Claymore", false)] [TestCase("Torch", false)]
        public void AHammerBlowBreaksOnlyWhatCanBeMended(string gear, bool breaks)
        {
            var foe = Factory.CreateEntity("Player"); Assert.True(Zone.AddEntity(foe, 12, 10));
            var worn = Factory.CreateEntity(gear); foe.GetPart<InventoryPart>().AddObject(worn);
            foreach (var part in foe.GetPart<Body>().GetParts()) if (part.Equipped != null) InventorySystem.UnequipItem(foe, part.Equipped);
            Assert.True(InventorySystem.Equip(foe, worn), gear);
            var skill = new Cudgel_Hammer(); var damage = new Damage(5); damage.AddAttribute("Cudgel");
            for (int seed = 0; seed < 1500 && !worn.HasEffect<BrokenEffect>(); seed++)
                skill.OnAttackerAfterAttack(new SkillEventContext { Attacker = Actor, Defender = foe, Damage = damage,
                    ActualDamage = 5, Zone = Zone, Rng = new System.Random(seed) });
            Assert.AreEqual(breaks, worn.HasEffect<BrokenEffect>());
        }
    }
}
