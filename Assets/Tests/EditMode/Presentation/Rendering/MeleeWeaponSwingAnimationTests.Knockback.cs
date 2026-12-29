using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Rendering;
using CavesOfOoo.Skills;
using NUnit.Framework;
using UnityEngine;

namespace CavesOfOoo.Tests.Presentation.Rendering
{
    public sealed partial class MeleeWeaponSwingAnimationTests
    {
        static bool UseCudgelAction(MeleeFixture f, BaseSkillPart skill, int dx, int dy)
        {
            var spec = skill.DeclareActivatedAbility(f.Player);
            var skills = f.Player.GetPart<SkillsPart>();
            Assert.True(skills.AddSkill(skill, "test"));
            var from = f.Zone.GetEntityCell(f.Player);
            Cell target = skill is Cudgel_Slam ? f.Zone.GetCell(from.X + dx, from.Y + dy) : null;
            return skills.TryRouteSkillCommand(spec.Command, f.Zone, new System.Random(6), dx, dy,
                from, target, spec.Range, out _);
        }

        static Entity KnockbackGuard(MeleeFixture f, int x, int y)
        {
            var foe = f.SpawnFoe(x, y);
            foe.AddPart(new StatusEffectsPart());
            foe.GetStat("Hitpoints").Max = foe.GetStat("Hitpoints").BaseValue = 100;
            return foe;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SlamAnimatesOnlyCommittedDistanceAndCollision(int steps)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Mace");
            var target = KnockbackGuard(f, 9, 9);
            var obstacle = steps < 3 ? KnockbackGuard(f, 10 + steps, 9) : null;
            Assert.True(UseCudgelAction(f, new Cudgel_Slam(), 1, 0));
            var action = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            Assert.AreEqual(MeleeAbility.Slam, action.Ability);
            Assert.AreEqual(steps < 3 ? 2 : 1, action.Pushes.Count);
            var thrown = action.Pushes[0];
            Assert.AreSame(target, thrown.Target);
            Assert.AreEqual(steps, thrown.Distance);
            Assert.AreSame(f.Zone.GetCell(9 + steps, 9), thrown.To);
            Assert.AreSame(thrown.To, f.Zone.GetEntityCell(target));
            Assert.AreEqual(steps < 3, thrown.Collision);
            Assert.AreEqual(steps < 3, thrown.Damaged);
            Assert.True(thrown.Stunned && target.HasEffect<StunnedEffect>());
            int hp = target.GetStatValue("Hitpoints");
            Assert.AreEqual(steps < 3, hp < 100);
            float land = MeleeBeat.LandingTime(action, thrown);
            if (obstacle != null)
            {
                var other = action.Pushes[1];
                Assert.True(other.Secondary && other.Damaged);
                Assert.AreSame(obstacle, other.Target);
                Assert.AreSame(other.From, other.To);
                Assert.AreEqual(land, MeleeBeat.LandingTime(action, other));
                Assert.True(f.Actors.WaitingForMeleeContact(obstacle, other.To));
            }
            f.Frame();
            var terrain = ReadField<EnvironmentSpriteRenderer>(f.Renderer, "_envSpriteRenderer");
            Vector3 Offset() => terrain.TileActorOffset(target, thrown.To, out _, out _);
            Assert.AreEqual(new Vector3(-steps, 0, 0), Offset(), "No frame-zero teleport");
            f.Tick(.35f);
            Assert.AreEqual(new Vector3(-steps, 0, 0), Offset());
            f.Tick(land - .36f);
            Assert.True(f.Actors.WaitingForMeleeContact(target, thrown.To));
            f.Tick(.02f);
            Assert.False(f.Actors.WaitingForMeleeContact(target, thrown.To));
            Assert.AreEqual(steps > 0 || thrown.Collision, ReadField<SpriteRenderer>(f.Actors, "_slamLanding").enabled);
            // Flight ends sooner against a near wall, but recovery ends
            // on the same animation frame at every distance.
            f.Tick(1.095f - land);
            Assert.True(f.Actors.IsMeleeSwingActive);
            f.Tick(.02f);
            Assert.AreEqual(Vector3.zero, Offset());
            Assert.AreEqual(hp, target.GetStatValue("Hitpoints"));
            Assert.AreSame(thrown.To, f.Zone.GetEntityCell(target));
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.False(ReadField<SpriteRenderer>(f.Actors, "_slamLanding").enabled);
        }

        [Test]
        public void GroundPoundSeparatesBlockedAndMovingOwners()
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Warhammer");
            var east = KnockbackGuard(f, 9, 9);
            var north = KnockbackGuard(f, 8, 8);
            var west = KnockbackGuard(f, 7, 9);
            var blocker = KnockbackGuard(f, 6, 9);
            Assert.True(UseCudgelAction(f, new Cudgel_GroundPound(), 0, 0));
            var action = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            Assert.AreEqual(MeleeAbility.GroundPound, action.Ability);
            Assert.AreEqual(3, action.Pushes.Count);
            Assert.AreSame(f.Zone.GetCell(10, 9), f.Zone.GetEntityCell(east));
            Assert.AreSame(f.Zone.GetCell(8, 7), f.Zone.GetEntityCell(north));
            Assert.AreSame(f.Zone.GetCell(7, 9), f.Zone.GetEntityCell(west));
            Assert.AreEqual(100, blocker.GetStatValue("Hitpoints"));
            f.Frame();
            f.Tick(.46f);
            foreach (var push in action.Pushes)
            {
                Assert.True(push.Damaged && push.Stunned && !push.Cancelled);
                Assert.True(f.Actors.WaitingForMeleeContact(push.Target, push.From));
                Assert.AreEqual(push.Target == west ? 0 : 1, push.Distance);
            }
            f.Tick(.12f);
            foreach (var push in action.Pushes)
            {
                Assert.False(f.Actors.WaitingForMeleeContact(push.Target, push.From));
                var pose = new KnockbackPose(action, push, .58f);
                if (push.Target == west) Assert.AreEqual(Vector3.zero, pose.Feet);
                else Assert.Greater(pose.Feet.y, pose.Shadow.y);
            }
            f.Tick(.70f);
            Assert.False(f.Actors.IsMeleeSwingActive);
            Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void KnockbackReleasesOnInterruptionOrFog(bool ground, bool fog)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Cudgel");
            var target = KnockbackGuard(f, 9, 9);
            Assert.True(UseCudgelAction(f, ground ? new Cudgel_GroundPound() : new Cudgel_Slam(), 1, 0));
            var action = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            var push = action.Pushes[0];
            var terrain = ReadField<EnvironmentSpriteRenderer>(f.Renderer, "_envSpriteRenderer");
            Vector3 Offset() => terrain.TileActorOffset(target, push.To, out _, out _);
            f.Tick(.10f);
            Assert.AreNotEqual(Vector3.zero, Offset());
            if (fog) push.To.IsVisible = false;
            else EntityVisualHooks.EmitDamage(f.Player, target, f.Zone, 3, false);
            f.Tick(.02f);
            Assert.True(push.Cancelled);
            Assert.AreEqual(Vector3.zero, Offset());
            Assert.False(f.Actors.WaitingForMeleeContact(target, push.From));
            Assert.AreSame(push.To, f.Zone.GetEntityCell(target));
            f.Tick(1.25f);
            Assert.False(f.Actors.IsMeleeSwingActive);
        }

        [TestCase("Mace", false)]
        [TestCase("Warhammer", false)]
        [TestCase("Cudgel", false)]
        [TestCase("Mace", true)]
        [TestCase("Warhammer", true)]
        [TestCase("Cudgel", true)]
        public void KnockbackGripAndImpactFollowAllBearings(string weapon, bool ground)
        {
            using var f = new MeleeFixture();
            var item = f.EquipWeapon(weapon);
            var ability = ground ? MeleeAbility.GroundPound : MeleeAbility.Slam;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var target = ground ? f.Player : f.SpawnFoe(8 + dx, 9 + dy);
                f.Player.GetPart<RenderPart>().VisualFacing = dx < 0 ? EntityVisualFacing.West :
                    dx > 0 ? EntityVisualFacing.East : dy < 0 ? EntityVisualFacing.North : EntityVisualFacing.South;
                var action = EntityVisualHooks.BeginMeleeSequence(f.Player, target, item,
                    f.Zone.GetEntityCell(target), ability);
                Assert.NotNull(action);
                var art = ReadField<object>(f.Actors, "_work");
                var poses = new HashSet<Sprite>();
                bool hit = false;
                for (int frame = 1; frame <= 78; frame++)
                {
                    f.Tick(1f/60);
                    if (!f.Actors.IsMeleeSwingActive) break;
                    AssertArticulatedArms(art);
                    poses.Add(f.Body.sprite);
                    if (hit || frame/60f < MeleeBeat.ImpactTime(ability, 0)) continue;
                    var edge = ReadField<Vector2>(art, "meleeEdge");
                    var mark = ground ? dx == 0 && dy < 0 ? new Vector2(86,49) : new Vector2(85,46)
                        : new Vector2(ReadField<int>(f.Actors, "_meleeX"), ReadField<int>(f.Actors, "_meleeY"));
                    Assert.Less(Vector2.Distance(edge, mark), 2.3f, $"{weapon} {dx},{dy} at {edge} vs {mark}");
                    hit = true;
                }
                Assert.True(hit);
                Assert.GreaterOrEqual(poses.Count, 9);
                Assert.False(f.Actors.IsMeleeSwingActive);
                Assert.AreEqual(Vector3.zero, f.Body.transform.localPosition);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnockbackRevealsBloodOnlyAtTheKillingBlow(bool ground)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Warhammer");
            var foe = KnockbackGuard(f, 9, 9);
            foe.GetStat("Hitpoints").BaseValue = 1;
            if (!ground) KnockbackGuard(f, 11, 9);
            Assert.True(UseCudgelAction(f, ground ? new Cudgel_GroundPound() : new Cudgel_Slam(), 1, 0));
            var action = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            var push = action.Pushes[0];
            Assert.True(push.Lethal);
            Assert.True(f.Zone.Bloodstains.ContainsKey(push.To));
            float hit = ground ? MeleeBeat.ImpactTime(action.Ability, 0) : MeleeBeat.LandingTime(action, push);
            f.Frame();
            f.Tick(hit - .01f);
            Assert.Zero(GroundCount(f, "Blood pool"));
            f.Tick(.02f);
            Assert.AreEqual(1, GroundCount(f, "Blood pool"));
            f.Tick(2);
            Assert.AreEqual(1, GroundCount(f, "Blood pool"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnockbackHoldsOnlyTheNewLootUntilImpact(bool ground)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Warhammer");
            var foe = KnockbackGuard(f, 9, 9);
            foe.GetStat("Hitpoints").BaseValue = 1;
            if (!ground) KnockbackGuard(f, 11, 9);
            var floor = f.Zone.GetCell(ground ? 9 : 10, 9);
            var old = new Entity { ID = "previous" };
            var drop = new Entity { ID = "carried" };
            foreach (var item in new[] { old, drop })
            {
                item.Tags["Item"] = "true";
                item.AddPart(new PhysicsPart { Takeable = true });
                item.AddPart(new RenderPart { RenderString = "%", RenderLayer = 3 });
            }
            Assert.True(f.Zone.AddEntity(old, floor.X, floor.Y));
            var pack = new InventoryPart { MaxWeight = 100 };
            foe.AddPart(pack);
            Assert.True(pack.AddObject(drop));
            Assert.True(UseCudgelAction(f, ground ? new Cudgel_GroundPound() : new Cudgel_Slam(), 1, 0));
            Assert.AreSame(floor, f.Zone.GetEntityCell(drop));
            Assert.False(f.Actors.WaitingForPushRemains(floor, old));
            Assert.True(f.Actors.WaitingForPushRemains(floor, drop));
            Assert.False(f.Actors.WaitingForPushRemains(f.Zone.GetCell(9, 8), drop));
            f.Tick(.54f);
            Assert.True(f.Actors.WaitingForPushRemains(floor, drop));
            f.Tick(.13f);
            Assert.False(f.Actors.WaitingForPushRemains(floor, drop));
            Assert.AreSame(floor, f.Zone.GetEntityCell(drop));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnockbackLethalReceiptDoesNotMoveAReplacement(bool ground)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Warhammer");
            var foe = KnockbackGuard(f, 9, 9);
            foe.GetStat("Hitpoints").BaseValue = 1;
            if (!ground) KnockbackGuard(f, 11, 9);
            Assert.True(UseCudgelAction(f, ground ? new Cudgel_GroundPound() : new Cudgel_Slam(), 1, 0));
            var action = ReadField<MeleeSequence>(f.Actors, "_meleeSequence");
            var push = action.Pushes[0];
            Assert.True(push.Lethal);
            Assert.AreEqual(ground ? 0 : 1, push.Distance);
            Assert.Null(f.Zone.GetEntityCell(foe));
            f.Tick(.12f);
            Assert.True(f.Actors.WaitingForMeleeContact(foe, push.To));
            var replacement = KnockbackGuard(f, push.To.X, push.To.Y);
            f.Tick(.10f);
            Assert.True(push.Cancelled);
            Assert.False(f.Actors.WaitingForMeleeContact(replacement, push.To));
            Assert.False(f.Actors.WaitingForMeleeContact(foe, push.To));
            f.Tick(1.2f);
            Assert.AreSame(push.To, f.Zone.GetEntityCell(replacement));
            Assert.AreEqual(100, replacement.GetStatValue("Hitpoints"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KnockbackRejectedWithoutATargetDoesNotAnimate(bool ground)
        {
            using var f = new MeleeFixture();
            f.EquipWeapon("Cudgel");
            Assert.False(UseCudgelAction(f, ground ? new Cudgel_GroundPound() : new Cudgel_Slam(), 1, 0));
            Assert.False(f.Actors.IsMeleeSwingActive);
        }
    }
}
