using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Cudgel-class active ability: charge up to
    /// <see cref="CHARGE_DISTANCE"/> cells in a chosen direction, then
    /// strike the first creature in the path with
    /// <see cref="CHARGE_DAMAGE_BONUS_PERCENT"/>% bonus damage on top
    /// of the swing's natural damage. Distinct from Slam (single-
    /// adjacent push), Conk (single-adjacent stun) — ChargingStrike
    /// is the only ability that MOVES THE ACTOR before attacking.
    ///
    /// <para><b>Mechanic:</b> requires a Cudgel-class weapon equipped.
    /// Reads ctx.DirectionX/DirectionY, walks open cells one at a
    /// time up to CHARGE_DISTANCE cells. If a creature is encountered
    /// (in path or at endpoint), the actor stops one cell SHORT of
    /// the creature and swings into them with bonus damage. If only
    /// open cells were traversed (no creature found), the actor ends
    /// up at the max-distance cell and the cooldown is consumed
    /// without a strike. If a wall blocks the path, the actor stops
    /// at the last open cell and pays if it moved. No movement and no
    /// strike is a free refusal. Entry reactions cannot refund a
    /// committed move by removing or relocating the actor.</para>
    ///
    /// <para>Per the WSP8.2 brainstorm
    /// (<c>Docs/SKILL-ACTIVES-BRAINSTORM.md §Cudgel_ChargingStrike</c>):
    /// mirrors Qud's <c>Cudgel_ChargingStrike</c>. The "charge then
    /// swing" is distinct from Slam (push at distance 1) and Lunge
    /// (extend reach without moving).</para>
    ///
    /// <para>Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM8/B2: the base
    /// swing routes through <see cref="CombatSystem.PerformSingleAttack"/>
    /// (full on-hit dispatch chain), and the +50% momentum bonus damage
    /// routes through <see cref="SkillCombatHelpers.DealGuaranteedHitDamage"/>
    /// so it gets its own on-hit proc roll too -- same fix already applied
    /// to <see cref="Cudgel_Slam"/> / <see cref="Cudgel_GroundPound"/>.</para>
    /// </summary>
    public class Cudgel_ChargingStrike : BaseSkillPart, IApproachAttackSkill
    {
        public override string Name => nameof(Cudgel_ChargingStrike);

        public const int COOLDOWN = 30;
        public const int CHARGE_DISTANCE = 3;
        public const int CHARGE_DAMAGE_BONUS_PERCENT = 50;

        public int ApproachDistance => CHARGE_DISTANCE;
        public MeleeWeaponPart ApproachWeapon(Entity actor) => SkillCombatHelpers.FindEquippedWeaponOfClass(actor,"Cudgel");
        public bool CanAttemptAttack(Entity actor, Entity target) => ApproachWeapon(actor) != null;

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = "Charging Strike",
                Command = "CommandChargingStrike",
                Class = "Skills",
                TargetingMode = AbilityTargetingMode.DirectionLine,
                Range = CHARGE_DISTANCE,
                Cooldown = COOLDOWN,
            };
        }

        public override bool OnCommand(SkillEventContext ctx)
        {
            using var actionScope=MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.ActiveAbility);
            if (ctx == null || ctx.Attacker == null || ctx.Rng == null) return false;
            var actor = ctx.Attacker;

            if (actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true)
            {
                EmitSkillRejectedDiag(ctx, "action_blocked");
                if (actor.HasTag("Player")) MessageLog.Add("You cannot charge while unable to act.");
                return false;
            }

            var weapon = ApproachWeapon(actor);
            if (weapon == null)
            {
                MessageLog.Add(actor.HasTag("Player") ? "Equip a cudgel-class weapon to use Charging Strike."
                    : actor.GetDisplayName() + " needs a cudgel-class weapon to charge.");
                EmitSkillRejectedDiag(ctx, "no_weapon");
                return false;
            }
            if (ctx.Zone == null) { EmitSkillRejectedDiag(ctx, "no_zone"); return false; }

            int dx = ctx.DirectionX, dy = ctx.DirectionY;
            if (dx == 0 && dy == 0)
            {
                EmitSkillRejectedDiag(ctx, "no_direction");
                return false;
            }

            var actorPos = ctx.Zone.GetEntityPosition(actor);
            if (actorPos.x < 0)
            {
                EmitSkillRejectedDiag(ctx, "actor_not_in_zone");
                return false;
            }

            // Walk up to CHARGE_DISTANCE cells. Stop on first creature
            // encountered (one cell SHORT of them, so we can swing).
            // Stop on first solid wall (one cell short, so we don't
            // walk into it). Otherwise advance.
            var origin = ctx.Zone.GetEntityCell(actor);
            int x = actorPos.x;
            int y = actorPos.y;
            Entity hitTarget = null;
            Cell contact = null;
            bool moved = false;
            long beforeMove = MessageLog.Revision;
            for (int step = 0; step < CHARGE_DISTANCE; step++)
            {
                int nx = x + dx, ny = y + dy;
                if (!ctx.Zone.InBounds(nx, ny)) break;
                var cell = ctx.Zone.GetCell(nx, ny);
                if (cell == null) break;

                // Creature in path? Stop one short, set as target.
                var creature = MultiCellAbilityQueries.CreatureAtPlacement(ctx.Zone, actor, nx, ny, out var edge);
                if (creature != null)
                {
                    // The real first contact can differ from what was visible.
                    // In that case stop just as for an obstruction, without naming it.
                    if (ctx.AttackIntent == null || ctx.AttackIntent.AllowsContact(creature,edge))
                    {
                        hitTarget = creature;
                        contact = edge;
                    }
                    break;
                }

                if (cell.IsSolid()) break; // wall — actor stops here

                // Open cell — advance.
                if (!ctx.Zone.CanPlaceFootprint(actor, nx, ny) || !MovementSystem.TryMoveTo(actor, ctx.Zone, nx, ny)) break;
                // Entry reactions can remove, kill or return the actor to its
                // origin. The committed move still costs this action.
                moved = true;
                x = nx; y = ny;
                // Recheck now. A creature on the next tile is considered before the
                // next BeforeMove. A full lock cancels that swing, a root alone does not.
                if (!SkillCombatHelpers.IsPlacedSkillOwner(actor, ctx.Zone)) return true;
                if (ctx.Zone.GetEntityPosition(actor) != (nx, ny)
                    || actor.GetPart<StatusEffectsPart>()?.IsActionBlocked() == true
                    || ctx.AttackIntent?.CanContinueApproach(cell,CHARGE_DISTANCE-step-1) == false)
                {
                    if (actor.HasTag("Player")) MessageLog.Add("Your charge stops before you can strike.");
                    return true;
                }
            }

            if (hitTarget == null)
            {
                if (!moved) EmitSkillRejectedDiag(ctx, "no_target");
                // Movement vetoes (for example, Rooted) can already say why.
                if (actor.HasTag("Player"))
                {
                    if (moved) MessageLog.Add("You finish the charge without a strike.");
                    else if (MessageLog.Revision == beforeMove) MessageLog.Add("You cannot charge that way.");
                }
                else if (moved) MessageLog.Add(actor.GetDisplayName() + " finishes charging.");
                if (moved)
                    EntityVisualHooks.BeginMeleeSequence(actor, actor, weapon.ParentEntity, ctx.Zone.GetEntityCell(actor),
                        MeleeAbility.ChargingStrike, origin);
                return moved;
            }

            // Swing with bonus damage. Snapshot HP, fire normal attack,
            // measure damage dealt, apply bonus = +50% of dealt damage.
            var animation = EntityVisualHooks.BeginMeleeSequence(actor, hitTarget, weapon.ParentEntity, contact,
                MeleeAbility.ChargingStrike, origin);
            var strike = CombatSystem.PerformSingleAttack(
                attacker: actor, defender: hitTarget,
                weapon: weapon, isPrimary: true,
                zone: ctx.Zone, rng: ctx.Rng,
                attackSourceDesc: "(Charging Strike)",
                emitAttackVisual: actor.HasTag("Player") && contact.ShowsOccupant(hitTarget));
            animation?.Record(strike);

            if (hitTarget.GetStatValue("Hitpoints") > 0 && actor.GetStatValue("Hitpoints")>0 && actor.SpatialZone==ctx.Zone)
            {
                int dmg = strike.ActualDamage;
                int bonus = (dmg * CHARGE_DAMAGE_BONUS_PERCENT) / 100;
                if (bonus >= 1)
                {
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM8/B2 -- routes
                    // through the on-hit dispatch chain instead of the raw
                    // ApplyDamage(int) overload, which skipped it entirely (the
                    // momentum bonus is a second hit-sized chunk of damage and
                    // deserves its own on-hit proc roll, same as the base swing).
                    SkillCombatHelpers.DealGuaranteedHitDamage(
                        actor, hitTarget, weapon, bonus, ctx.Zone, ctx.Rng, strike.Provenance, impact: "momentum");
                }
            }
        
            return true;
        }
    }
}
