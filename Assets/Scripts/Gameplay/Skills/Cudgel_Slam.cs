using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Cudgel-class active ability: slam an adjacent creature in a
    /// straight line, knocking them back up to <see cref="SLAM_DISTANCE"/>
    /// cells. Cells blocked by solid terrain (wall, creature, closed
    /// door) stop the push and count as a "wall hit." The target takes
    /// a damage roll per wall hit (rolled from the cudgel's
    /// <c>BaseDamage</c>) and is Stunned for a duration that scales with
    /// cells crossed + wall hits.
    ///
    /// <para>Per Qud's <c>Cudgel_Slam</c> mechanic — Qud's version can
    /// also slam THROUGH walls if Strength × 5 ≥ wall AV (destroying the
    /// wall) and chains the slam through other creatures. CoO v1
    /// stops at walls and creatures. Its first physical collision partner
    /// now takes one base-weapon impact through normal damage/destruction
    /// routing, but the push never chains or continues through a broken wall.
    /// This collision extension is CoO-original.</para>
    ///
    /// <para><b>Mechanic (CoO):</b> requires a Cudgel-attribute weapon
    /// equipped and a chosen adjacent creature. The chosen physical
    /// contact determines the slam direction. Callers without a chosen
    /// cell retain deterministic first-adjacent selection. Per cell pushed:
    /// <c>Cell.IsSolid()</c> check; if solid OR off-map, push stops and
    /// wallHits++; if clear, <c>Zone.MoveEntity</c> succeeds and
    /// cellsPushed++. After pushing: target takes
    /// <c>weaponBaseDamage × wallHits</c> damage rolled via
    /// <see cref="DiceRoller"/>. Apply
    /// <see cref="StunnedEffect"/> for
    /// <c>min(MAX_STUN_DURATION, max(1, cellsPushed + wallHits))</c>
    /// turns. Cooldown <see cref="COOLDOWN"/> turns.</para>
    /// </summary>
    public class Cudgel_Slam : AdjacentWeaponSkill
    {
        protected override string WeaponAttribute => "Cudgel";
        public override string Name => nameof(Cudgel_Slam);

        public const int COOLDOWN = 50;
        public const int SLAM_DISTANCE = 3;
        public const int MAX_STUN_DURATION = 4;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Slam",
                Command = "CommandSlam",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.AdjacentCell,
                Range = 1,
                Cooldown = COOLDOWN,
            };
        }

        public override bool OnCommand(SkillEventContext ctx)
        {
            // Determinism: bail on null Rng instead of falling back to a
            // wall-clock-seeded one — mirrors Cudgel_Conk's WSP4.4 fix.
            if (ctx == null || ctx.Attacker == null || ctx.Rng == null) return false;
            var actor = ctx.Attacker;

            // Require a Cudgel-class weapon equipped (mirrors Conk).
            var weapon = EquippedWeapon(actor);
            if (weapon == null)
            {
                MessageLog.Add(actor.GetDisplayName() + " needs a cudgel-class weapon to slam.");
                EmitSkillRejectedDiag(ctx, "no_weapon");
                return false;
            }

            // Slam needs Zone for adjacency lookup + push movement.
            if (ctx.Zone == null)
            {
                EmitSkillRejectedDiag(ctx, "no_zone");
                return false;
            }
            var actorPos = ctx.Zone.GetEntityPosition(actor);
            if (actorPos.x < 0)
            {
                EmitSkillRejectedDiag(ctx, "actor_not_in_zone");
                return false;
            }

            // The chosen physical contact determines which way to push.
            var target = SkillCombatHelpers.FindAdjacentSkillTarget(actor, ctx.Zone, ctx.TargetCell, out var contact);
            int slamDir = MultiCellAbilityQueries.ContactDirection(ctx.Zone, actor, contact);

            if (target == null)
            {
                MessageLog.Add(actor.GetDisplayName() + " has nothing to slam.");
                EmitSkillRejectedDiag(ctx, "no_target");
                return false;
            }

            var animation = EntityVisualHooks.BeginMeleeSequence(actor, target, weapon.ParentEntity,
                contact, MeleeAbility.Slam);
            var push = animation?.WatchPush(target);
            if (push != null) push.Moving = true;

            // Push target up to SLAM_DISTANCE cells in slamDir.
            // Stop early if blocked by solid terrain or another creature.
            int cellsPushed = 0;
            int wallHits = 0;
            Entity collisionOwner = null;
            for (int step = 0; step < SLAM_DISTANCE; step++)
            {
                var targetPos = ctx.Zone.GetEntityPosition(target);
                if (targetPos.x < 0) break; // target left the zone (defense-in-depth)
                var nextCell = ctx.Zone.GetCellInDirection(targetPos.x, targetPos.y, slamDir);
                if (nextCell == null || !ctx.Zone.CanPlaceFootprint(target, nextCell.X, nextCell.Y)
                    || MultiCellAbilityQueries.CreatureAtPlacement(ctx.Zone, target, nextCell.X, nextCell.Y) != null)
                {
                    // Blocked by edge-of-map, by Solid-tagged terrain
                    // (wall/closed door), or by another creature in the
                    // path → counts as a wall hit, push stops. The
                    // creature check is needed because creatures use
                    // PhysicsPart.Solid (not the "Solid" tag) — same
                    // discrepancy that PhysicsPart.cs:69-71 papers over
                    // for normal movement.
                    if (nextCell != null) collisionOwner = CollisionOwner(ctx.Zone, target, nextCell.X, nextCell.Y);
                    wallHits++;
                    break;
                }
                if (EquipmentBraceEffect.TryAbsorb(target, ctx.Zone)) break;
                if (!MovementSystem.ForceMoveTo(target, ctx.Zone, nextCell.X, nextCell.Y))
                {
                    // MoveEntity refused for some other reason. Treat as
                    // a wall hit (defense-in-depth — IsSolid() may not
                    // catch every move-blocking condition).
                    wallHits++;
                    break;
                }
                cellsPushed++;
            }

            if (push != null)
            {
                push.Moving = false;
                push.Collision = wallHits != 0;
            }
            // Entry reactions may remove or kill the pushed owner.
            if (ctx.Zone.GetEntityCell(target) == null || target.GetStatValue("Hitpoints", 1) <= 0)
                return true;

            // Describe the push before either impact can remove a participant.
            // A creature, terrain or the zone edge can all stop the push.
            var view = new MessageLog.CombatView(actor, target, ctx.Zone);
            bool sameName = false;
            if (!view.HiddenTarget && !view.HiddenSource)
            {
                string verb = actor.HasTag("Player") ? "You slam " : view.Source + " slams ";
                string obstacle = "an obstacle";
                if (collisionOwner != null && collisionOwner.HasTag("Creature"))
                {
                    var other = new MessageLog.CombatView(actor, collisionOwner, ctx.Zone);
                    if (!other.HiddenTarget && !other.HiddenSource)
                    {
                        // Both can lie along the same bearing. Remember their roles
                        // here, before a reaction moves or removes either creature.
                        sameName = string.Equals(target.GetDisplayName(), collisionOwner.GetDisplayName(),
                            System.StringComparison.OrdinalIgnoreCase);
                        obstacle = sameName ? "another " + other.Target : other.Target;
                    }
                }
                string result = wallHits > 0 ? " into " + obstacle
                    : cellsPushed > 0 ? " back " + cellsPushed + (cellsPushed == 1 ? " cell" : " cells")
                    : " in place";
                MessageLog.Add(verb + view.Target + result + "!");
            }

            // The obstruction suffers one physical impact, not a second melee swing or recursive launch.
            if (collisionOwner != null && collisionOwner.SpatialZone == ctx.Zone && !string.IsNullOrEmpty(weapon.BaseDamage))
            {
                if (push is { Cancelled: false } && collisionOwner.HasTag("Creature"))
                    animation.WatchPush(collisionOwner, secondary: true);
                var impact = new Damage(DiceRoller.Roll(weapon.BaseDamage, ctx.Rng));
                impact.AddAttribute("Bludgeoning");
                var loss = CombatSystem.DamageLossText.ForSkill(actor, collisionOwner, ctx.Zone, "collision",
                    sameName ? "in the way" : null);
                DestructionSystem.RouteDamage(collisionOwner, impact, actor, ctx.Zone, narrateStrike: true, lossText: loss);
            }

            // Bonus damage per wall hit, rolled from weapon BaseDamage.
            // Rolling fresh per wall keeps RNG-seeded tests deterministic
            // and lets a "two-wall slam" actually feel different from a
            // single-wall slam.
            if (wallHits >= 1 && !string.IsNullOrEmpty(weapon.BaseDamage))
            {
                int dmgRoll = 0;
                for (int w = 0; w < wallHits; w++)
                {
                    dmgRoll += DiceRoller.Roll(weapon.BaseDamage, ctx.Rng);
                }
                if (dmgRoll > 0)
                {
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM8/B2 --
                    // routes through the on-hit dispatch chain instead of
                    // the raw ApplyDamage(int) overload, which skipped it
                    // entirely.
                    SkillCombatHelpers.DealGuaranteedHitDamage(
                        actor, target, weapon, dmgRoll, ctx.Zone, ctx.Rng, impact: "impact",
                        impactRole: sameName ? "slammed" : null);
                }
            }

            // Stun duration: floor 1, ceiling MAX_STUN_DURATION.
            // Mirrors Qud's `Math.Min(4, (num5 == 1) ? 1 : (num5 + 1))`
            // shape — at least 1 turn even on a "no movement" slam,
            // capped at 4 turns even on a chain-of-walls slam.
            int stunDuration = System.Math.Max(1,
                System.Math.Min(MAX_STUN_DURATION, cellsPushed + wallHits));
            bool stunned = target.ApplyEffect(new StunnedEffect(stunDuration), actor, ctx.Zone);
            if (push != null) push.Stunned = stunned;

            return true;
        }


        private static Entity CollisionOwner(Zone zone, Entity pushed, int x, int y)
        {
            foreach (var cell in zone.GetOccupiedCells(pushed,x,y))
                if (cell != null)
                    foreach (var owner in cell.Occupants)
                        if (owner != null && owner != pushed && owner.SpatialZone == zone
                            && (owner.HasTag("Creature") || owner.HasTag("Solid") || owner.GetPart<PhysicsPart>()?.Solid == true))
                            return owner;
            return null;
        }
    }
}
