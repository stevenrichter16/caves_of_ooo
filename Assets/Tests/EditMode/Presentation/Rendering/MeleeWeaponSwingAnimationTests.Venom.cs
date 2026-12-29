using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using NUnit.Framework;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static Entity VenomTarget(MeleeFixture f, int take)
        {
            var target = f.SpawnResident();
            target.SetTag("NoXP");
            target.SetIntProperty("DeathAnimationTake", take);
            target.GetStat("Hitpoints").BaseValue = 1;
            return target;
        }

        static void AssertDirectPoisonDeath(MeleeFixture f, Entity target)
        {
            // No turn-start event runs here. Only the killing hit and its
            // presentation (including the dagger's withdrawal) can contribute.
            Assert.Null(f.Zone.GetEntityCell(target), "The initial exposure must be lethal");
            for (int i = 0; i < 60 && !FallingBody(f); i++) f.Tick(1f / 60);
            var plane = FallingBody(f);
            Assert.NotNull(plane);
            int variant = target.GetIntProperty("DeathAnimationTake") - 1;
            Assert.AreEqual($"Falling body Poison {variant}", plane.sprite.texture.name);
        }

        [TestCase("RuneOfPoison", "Falling body Poison 4")]
        [TestCase("RuneOfFlame", "Falling body AshSweep")]
        public void ADisclosedResidentCanDieBetweenTheStepAndTheTileRedraw(string blueprint, string expected)
        {
            using var f = new MeleeFixture();
            var target = VenomTarget(f, 5);
            var here = f.Zone.GetEntityCell(target);
            var rune = f.Factory.CreateEntity(blueprint);
            Assert.True(f.Zone.AddEntity(rune, here.X + 1, here.Y));
            Assert.True(MovementSystem.TryMove(target, f.Zone, 1, 0));
            Assert.Null(f.Zone.GetEntityCell(target));
            f.Tick(0);
            Assert.NotNull(FallingBody(f));
            Assert.AreEqual(expected, FallingBody(f).sprite.texture.name);
        }

        [Test]
        public void PoisonMustBeInTheKillingHitAndDoesNotOverrideOtherElements()
        {
            using var f = new MeleeFixture();
            var target = f.SpawnResident();
            Assert.True(target.ApplyEffect(new PoisonedEffect()));
            var sword = f.EquipWeapon("LongSword");
            DeathStyle Select(string tags)
            {
                var hit = new Damage(10);
                hit.AddAttributes(tags);
                return DeathArt.Choose(target, hit, sword, null);
            }
            Assert.AreEqual(DeathStyle.Slash, Select("Cutting"));
            Assert.AreEqual(DeathStyle.Slash, Select("Gas"));
            Assert.AreEqual(DeathStyle.Poison, Select("Poison Gas"));
            Assert.AreEqual(DeathStyle.Burn, Select("Poison Fire"));
            Assert.AreEqual(DeathStyle.Dissolve, Select("Poison Acid"));
            Assert.AreEqual(DeathStyle.Freeze, Select("Poison Cold"));
            Assert.AreEqual(DeathStyle.Shock, Select("Poison Electric"));
        }

        [Test]
        public void RuneOfPoisonFirstHitPlaysPoisonDeathBeforeAnyAilmentTick()
        {
            using var f = new MeleeFixture();
            var target = VenomTarget(f, 2);
            var rune = f.Factory.CreateEntity("RuneOfPoison");
            var cell = f.Zone.GetEntityCell(target);
            Assert.True(f.Zone.AddEntity(rune, cell.X, cell.Y));
            var entry = GameEvent.New("EntityEnteredCell");
            entry.SetParameter("Actor", (object)target);
            entry.SetParameter("Cell", (object)cell);
            entry.SetParameter("Zone", (object)f.Zone);
            rune.FireEventAndRelease(entry);
            Assert.Null(f.Zone.GetEntityCell(rune));
            AssertDirectPoisonDeath(f, target);
        }

        [Test]
        public void PoisonCloudFirstDosePlaysPoisonDeathInsideTheCloud()
        {
            using var f = new MeleeFixture();
            var target = VenomTarget(f, 6);
            var cell = f.Zone.GetEntityCell(target);
            var cloud = new Entity { ID = "vapor", BlueprintName = "poison-vaporCloud" };
            cloud.SetTag("Gas");
            cloud.AddPart(new GasPoolPart { GasId = "poison-vapor", GasType = "Poison", Density = 100 });
            cloud.AddPart(new GasPoisonPart());
            Assert.True(f.Zone.AddEntity(cloud, cell.X, cell.Y));
            cloud.GetPart<GasPoisonPart>().ApplyToCell(cell, f.Zone);
            AssertDirectPoisonDeath(f, target);
        }

        [Test]
        public void LethalVenomDaggerHitSelectsPoisonOverPiercing()
        {
            using var f = new MeleeFixture();
            var target = VenomTarget(f, 10);
            var dagger = f.EquipWeapon("VenomDagger").GetPart<MeleeWeaponPart>();
            dagger.HitBonus = 40;
            dagger.PenBonus = 8;
            Assert.True(CombatSystem.PerformMeleeAttack(f.Player, target, f.Zone, new System.Random(6)));
            AssertDirectPoisonDeath(f, target);
        }
    }
}
