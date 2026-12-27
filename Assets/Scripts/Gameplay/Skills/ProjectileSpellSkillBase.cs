using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Skills
{
    /// <summary>Opt in only when the first elemental contact stops the spell.
    /// Piercing lines, ground effects and chains have different rules.</summary>
    public interface IFirstContactSpell
    {
        string FirstContactHint { get; }
    }

    /// <summary>
    /// Shared base for straight-line projectile spells — the skill-side
    /// port of <c>DirectionalProjectileMutationBase</c>
    /// (Docs/MUTATIONS-TO-SKILLS-MIGRATION.md M1; per-power details in
    /// Docs/MUTATIONS-PORT-DOSSIERS.md).
    ///
    /// <para><b>What changed in the port, deliberately:</b></para>
    /// <list type="bullet">
    /// <item><b>Targeting uses <see cref="SkillLine.Collect"/>,</b> not
    /// <c>LineTargeting.TraceFirstImpact</c> — so bolts can hit breakable
    /// Walls, pools, bushes and campfires that the mutation path skipped
    /// via its Wall/Terrain tag filter (audit F11). Single-target
    /// semantics are preserved: the FIRST collected entity is the target
    /// (creature-priority within its cell), exactly like Ember Spit.</item>
    /// <item><b>A refused cast is free</b> (no direction, no zone, empty
    /// trace): OnCommand returns false, so no cooldown and no turn. A
    /// FIRED bolt that hits nothing ("dissipates harmlessly") still
    /// consumes the cast — the projectile flew.</item>
    /// <item><b>The damage diag kind is <c>SpellDamage</c></b> (was
    /// <c>MutationDamage</c>); payload shape unchanged except
    /// <c>powerClass</c> replaces <c>mutationClass</c>.</item>
    /// </list>
    /// </summary>
    public abstract class ProjectileSpellSkillBase : SpellSkillPart, IFirstContactSpell
    {
        public string FirstContactHint => "Misses cost a turn.";
        protected abstract string CommandName { get; }
        protected abstract AsciiFxTheme FxTheme { get; }
        protected abstract int CooldownTurns { get; }
        protected abstract int AbilityRange { get; }
        protected abstract string DamageDice { get; }
        protected abstract string ImpactVerb { get; }

        /// <summary>"Heat" / "Cold" / "Electric" / "Acid" — feeds the
        /// resistance pipeline and the element-gated skill hooks. Empty =
        /// untyped magic damage.</summary>
        protected virtual string ElementAttribute => "";

        /// <summary>Ability-manager grouping. The tree name, so the
        /// manager's class column groups meaningfully.</summary>
        protected virtual string AbilityClass => "Skills";

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = DisplayName,
                Command = CommandName,
                Class = AbilityClass,
                TargetingMode = AbilityTargetingMode.DirectionLine,
                Range = AbilityRange,
                Cooldown = CooldownTurns,
            };
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx == null || ctx.Attacker == null) return false;
            var actor = ctx.Attacker;
            if (ctx.Zone == null) { EmitSkillRejectedDiag(ctx, "no_zone"); return false; }

            int dx = ctx.DirectionX, dy = ctx.DirectionY;
            if (dx == 0 && dy == 0) { EmitSkillRejectedDiag(ctx, "no_direction"); return false; }

            var actorPos = ctx.Zone.GetEntityPosition(actor);
            if (actorPos.x < 0) { EmitSkillRejectedDiag(ctx, "actor_not_in_zone"); return false; }

            // Nearest occupied cell wins; creature-first within it. Solid
            // cells stop the walk AFTER being collected, so a tree is hit
            // and THEN stops the bolt.
            var path = new System.Collections.Generic.List<Point>();
            var targets = SkillLine.Collect(
                ctx.Zone, actor, actorPos.x, actorPos.y, dx, dy, AbilityRange,
                out bool blockedByWall, visitedCells: path, aimAtCoals: this is Pyromancy_Kindle);
            Entity target = targets.Count > 0 ? targets[0] : null;

            // FX path: source-exclusive cells along the line, ending at
            // the impact cell (the target's cell, or the blocking solid,
            // or max range).
            if (target != null)
            {
                var level = ctx.Zone.LevelOf(actor);
                int last = path.FindIndex(p => ctx.Zone.GetCell(p.X,p.Y,level)?.Occupants.Contains(target) == true);
                if (last >= 0 && last + 1 < path.Count)
                    path.RemoveRange(last + 1, path.Count - last - 1);
            }
            if (path.Count == 0) { EmitSkillRejectedDiag(ctx, "no_path"); return false; }

            SpellFxCapture.SetPath(ctx.Zone, path);
            ctx.BlocksTurnAdvance = true;

            if (target != null)
            {
                SpellFxCapture.TargetOnPath(ctx.Zone, target);
                bool seen = CombatHistory.Seen(target);
                bool seenActor = CombatHistory.Seen(actor);
                if (seen) CombatHistory.SpellTarget(actor, target);
                else if (seenActor) CombatHistory.Add(CombatChange.Contact, "Lost sight of the projectile");

                string outcome = ResolveFixture(actor, target, ctx.Zone);
                if (outcome == null)
                    Strike(ctx, target, seen, seenActor);
                else if (seen)
                {
                    CombatHistory.Add(CombatChange.Contact, outcome, CombatHistory.Name(target, actor));
                    MessageLog.AddObserved(target, DisplayName + " strikes the " + target.GetDisplayName() + ". " + outcome);
                }
            }
            else if (blockedByWall)
            {
                if (CombatHistory.Seen(actor))
                {
                    var end = path[path.Count - 1];
                    var barrier = ctx.Zone.GetCell(end.X, end.Y, ctx.Zone.LevelOf(actor))?.VisibleLineBlocker();
                    if (CombatHistory.Seen(barrier))
                    {
                        CombatHistory.SpellTarget(actor, barrier);
                        CombatHistory.Add(CombatChange.Block, "Spell blocked");
                        MessageLog.Add(actor.GetDisplayName() + "'s " + DisplayName + " stops at the " + barrier.GetDisplayName() + ".");
                    }
                    else
                    {
                        CombatHistory.Add(CombatChange.Block, "Stopped by an obstacle");
                        MessageLog.Add(actor.GetDisplayName() + "'s " + DisplayName + " splashes against an obstacle!");
                    }
                }
            }
            else
            {
                if (CombatHistory.Seen(actor))
                {
                    CombatHistory.Add(CombatChange.Miss, "Dissipated without a hit");
                    MessageLog.Add(actor.GetDisplayName() + "'s " + DisplayName + " dissipates harmlessly.");
                }
            }

            // The bolt ends somewhere: under what it struck, against what
            // stopped it, or on the last tile of its reach. Tile state
            // belongs to the lower floor only.
            if (ctx.Zone.LevelOf(actor) == WalkLevel.Ground)
                OnLanded(ctx.Zone, path[path.Count - 1], hit: target != null);

            // A fired bolt is a real cast whether or not it found a body —
            // the dispatcher applies the cooldown off this true.
            return true;
        }

        // Fixtures can take the spell directly without a damage roll.
        // Return the outcome to report, or null for an ordinary strike.
        // In both cases the ground also receives the impact.
        protected virtual string ResolveFixture(Entity actor, Entity target, Zone zone) => null;

        private void Strike(SkillEventContext ctx, Entity target, bool seen, bool seenActor)
        {
            var actor = ctx.Attacker;
            if (seen)
            {
                CombatHistory.Add(CombatChange.Contact, "Hit", CombatHistory.Name(target, actor));
                ReportContact(actor, target);
            }
            int damage = DiceRoller.Roll(DamageDice, ctx.Rng);
            if (damage > 0)
            {
                int actualDamage = SpellDamageHelpers.ApplySpellDamage(
                    target, damage, ElementAttribute, actor, ctx.Zone, out ElementAside felt);

                string subject = actor.HasTag("Player") ? "Your " + DisplayName : actor.GetDisplayName();
                if (seen)
                {
                    // Inert scenery has no damage pool. Keep a real zero
                    // against a resistant creature or a breakable object.
                    string loss = actualDamage == 0 && target.GetStat("Hitpoints") == null
                        && !target.HasPart<DestructiblePart>() ? "." : " for " + actualDamage + " damage!";
                    felt.Tell((seenActor ? subject : "Something") + " " + ImpactVerb + " " +
                        target.GetDisplayName() + loss);
                }
                else if (seenActor) MessageLog.Add(subject + " disappears from sight.");

                if (Diag.IsChannelEnabled("damage"))
                {
                    Diag.Record(
                        category: "damage",
                        kind: "SpellDamage",
                        actor: actor,
                        target: target,
                        payload: new
                        {
                            powerClass = GetType().Name,
                            diceRolled = DamageDice,
                            rawRoll = damage,
                            elementAttribute = ElementAttribute,
                            actualDamage = actualDamage
                        });
                }
            }

            // Alive targets get the on-hit while still alive; a
            // breakable object that survived the hit is equally
            // valid — what the effect MEANS for its material is
            // ObjectStatusMatrix's decision, not this gate's.
            var structural = target.GetPart<DestructiblePart>();
            bool objectStillStanding = !target.HasTag("Creature")
                && structural != null && !structural.IsDestroyed;
            if (target.GetStatValue("Hitpoints", 0) > 0 || objectStillStanding ||
                (structural == null && !target.HasTag("Creature") && AffectsLooseMaterial(target, ctx.Zone)))
                ApplyOnHitEffect(target, ctx.Zone, ctx.Rng);
        }

        // Loose objects have no health pool. Opt in only to a material
        // interaction on the actual target, never another object in its cell.
        protected virtual bool AffectsLooseMaterial(Entity target, Zone zone) => false;

        // Contact includes inert objects that never qualify for an on-hit effect.
        protected virtual void ReportContact(Entity actor, Entity target) { }

        /// <summary>Element-specific on-hit (ignite, chill, charge…).
        /// Only called while the target is still standing.</summary>
        protected virtual void ApplyOnHitEffect(Entity target, Zone zone, System.Random rng) { }

        /// <summary>
        /// What the bolt does to the GROUND where it ends, after everything
        /// it does to a body. Runs on a hit, a miss and a wall. The cast only
        /// writes energy; TileReactionSystem decides what that means there.
        /// </summary>
        protected virtual void OnLanded(Zone zone, Point impact, bool hit) { }

    }
}
