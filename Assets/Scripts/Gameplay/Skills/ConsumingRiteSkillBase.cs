using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// A player's warning uses only the same visible shape as Preview. The
    /// actual cast still gathers its own contacts, including unseen hazards.
    /// Remember each exposed bystander and square until the skill dispatch.
    /// </summary>
    internal sealed class RiteAttackIntent
    {
        readonly ConsumingRiteSkillBase rite;
        readonly Entity actor;
        readonly Zone zone;
        readonly string command;
        readonly List<(Entity person, Cell at)> bystanders;
        readonly bool inked;
        bool confirmed;

        public readonly ActivatedAbility Ability;
        public readonly Cell Source;
        public readonly int DX, DY;
        public bool NeedsConfirmation => inked && bystanders.Count > 0 && !confirmed;
        public int Count => bystanders.Count;
        public Entity First => Count == 0 ? null : bystanders[0].person;

        public RiteAttackIntent(ConsumingRiteSkillBase rite, ActivatedAbility ability,
            Entity actor, Zone zone, Cell source, int dx, int dy)
        {
            this.rite = rite;
            this.actor = actor;
            this.zone = zone;
            Source = source;
            Ability = ability;
            command = ability.Command;
            DX = dx;
            DY = dy;
            inked = GrimoireInk.FindInked(actor) != null;
            bystanders = InReach();
        }

        List<(Entity person, Cell at)> InReach()
        {
            var people = new List<(Entity, Cell)>();
            foreach (var target in rite.GetVisiblePreviewTargets(zone, actor, DX, DY))
                if (target != actor && (!FactionManager.IsHostile(actor, target) || CompanionCombat.UnderCalm(target)))
                    people.Add((target, zone.GetEntityCell(target)));
            return people;
        }

        public void Confirm() => confirmed = true;

        public bool IsCurrent(Entity caster, Zone current, string id, Cell source, int dx, int dy)
        {
            if (caster != actor || current != zone || source != Source || zone.GetEntityCell(actor) != Source
                || id != command || Ability.Command != command || dx != DX || dy != DY || !Ability.IsUsable
                || (GrimoireInk.FindInked(actor) != null) != inked) return false;
            var skills = actor.GetPart<SkillsPart>();
            if (skills == null || skills.FindCommandSkill(command, out var registered) != rite
                || registered != Ability) return false;
            var now = InReach();
            if (now.Count != bystanders.Count) return false;
            for (int i = 0; i < now.Count; i++)
                if (now[i] != bystanders[i]) return false;
            return true;
        }
    }

    /// <summary>
    /// Shared spine for the consuming rites — skill-side port of
    /// <c>ConsumingRiteBase</c>, converged so that ALL eleven rites ride
    /// it (the mutation era had five hand-rolling the ink/target/spend
    /// spine, four of them subtly differently).
    ///
    /// <para><b>The two invariants, unchanged:</b> ink is never spent on
    /// a cast that finds nothing, and a rite cast cold is deliberately
    /// weak (multiplier 1.0, small base numbers — the power lives in
    /// what you fed it). Every refusal is FREE: no ink, no cooldown, no
    /// turn.</para>
    ///
    /// <para><b>What convergence added</b> (each hook exists because one
    /// of the five hand-rolled rites needed it):</para>
    /// <list type="bullet">
    /// <item><see cref="DamageAttributes"/> — StormAnvil/HangingBolt/
    /// Fulmination stack "Electric"+"Lightning"; RenderedSteam stacks
    /// "Fire"+"Heat".</item>
    /// <item><see cref="ComputeDamage"/> — HangingBolt's damage is FLAT
    /// (marks buy paralysis, not damage), RenderedSteam adds a pair
    /// bonus, Fulmination double-rounds a hybrid. Overriding the whole
    /// computation preserves each rite's exact arithmetic.</item>
    /// <item><see cref="RiteShape.Self"/> + <see cref="ValidateBeforeInk"/>
    /// — ScaldingVeil targets the caster and refuses (free) unless the
    /// caster is Wet, checked by Preview BEFORE ink.</item>
    /// <item><see cref="OnTargetResolved"/> — Fulmination writes tile
    /// charge at the victim's cell whether or not the victim survived;
    /// <see cref="ApplyPayoff"/> stays survivor-gated for riders.</item>
    /// <item><see cref="CastMessage"/> now receives the target list —
    /// HangingBolt and StillHeart name their single victim.</item>
    /// </list>
    /// </summary>
    public abstract class ConsumingRiteSkillBase : SpellSkillPart
    {
        /// <summary>Shape of the cast. <c>Self</c> spends from and
        /// applies to the caster (ScaldingVeil).</summary>
        public enum RiteShape { SingleTarget, Cone, Radius, Self }

        // ── What a concrete rite declares ────────────────────────

        public abstract string CommandName { get; }
        public abstract string Element { get; }
        public abstract RiteShape Shape { get; }
        public abstract int Range { get; }
        public abstract int Cooldown { get; }

        /// <summary>Statuses this rite may spend per target.</summary>
        public virtual int Slots => 2;

        /// <summary>Damage before the resonance multiplier. Small on
        /// purpose — see the class docstring.</summary>
        public virtual int BaseDamage => 4;

        /// <summary>Attributes stacked onto the damage. Empty = untyped.</summary>
        public virtual string[] DamageAttributes => System.Array.Empty<string>();

        /// <summary>The rite's damage for one target. Default is the
        /// spine's <c>round(BaseDamage × Multiplier)</c>; override to
        /// keep a hand-rolled rite's exact arithmetic.</summary>
        protected virtual int ComputeDamage(ResonanceSystem.Result res)
            => (int)Math.Round(BaseDamage * res.Multiplier);

        /// <summary>Pre-ink gate on the gathered targets. Return false
        /// (with a reject reason and optional player-facing message) to
        /// refuse the cast for FREE. ScaldingVeil checks the caster is
        /// Wet here.</summary>
        protected virtual bool ValidateBeforeInk(
            Entity caster, List<Entity> targets, out string reason, out string message)
        {
            reason = null; message = null;
            return true;
        }

        /// <summary>
        /// What this rite does with what it consumed. Called once per
        /// target, AFTER damage, and only on survivors — riders never
        /// land on the dead.
        /// </summary>
        protected abstract void ApplyPayoff(
            Entity target, ResonanceSystem.Result res, Zone zone);

        /// <summary>Per-target world side effects that must run whether
        /// or not the target survived (Fulmination's tile charge).</summary>
        protected virtual void OnTargetResolved(
            Entity target, ResonanceSystem.Result res, Zone zone) { }

        /// <summary>
        /// CASTER-side reward, called once after every target resolves,
        /// unconditionally — including when the rite killed everything
        /// it hit. Riders are survivor-gated; earnings are not
        /// (Bloodletter's heal must pay out over a corpse).
        /// </summary>
        protected virtual void OnCastResolved(int totalMarks, Zone zone) { }

        /// <summary>Line the player sees. Return null to skip.</summary>
        protected abstract string CastMessage(
            Entity caster, List<Entity> targets, int marks);

        // ── The spine ────────────────────────────────────────────

        public override ActivatedAbilitySpec DeclareActivatedAbility(Entity actor)
        {
            return new ActivatedAbilitySpec
            {
                DisplayName = DisplayName,
                Command = CommandName,
                Class = "Rites",
                TargetingMode = Shape == RiteShape.Radius || Shape == RiteShape.Self
                    ? AbilityTargetingMode.SelfCentered
                    : AbilityTargetingMode.DirectionLine,
                Range = Range,
                Cooldown = Cooldown,
            };
        }

        protected override bool ResolveSpell(SkillEventContext ctx)
        {
            if (ctx == null || ctx.Attacker == null) return false;
            var caster = ctx.Attacker;
            if (ctx.Zone == null) { Reject(caster, "no_zone"); return false; }
            var zone = ctx.Zone;

            var pos = zone.GetEntityPosition(caster);
            if (pos.x < 0) { Reject(caster, "actor_not_in_zone"); return false; }

            int dx = ctx.DirectionX, dy = ctx.DirectionY;
            if (Shape != RiteShape.Radius && Shape != RiteShape.Self && dx == 0 && dy == 0)
            {
                Reject(caster, "no_direction");
                return false;
            }

            List<Entity> targets = GatherTargets(zone, caster, pos.x, pos.y, dx, dy);
            if (targets.Count == 0)
            {
                Reject(caster, "no_target");
                MessageLog.Add(caster.GetDisplayName() + "'s rite finds no target.");
                return false;
            }

            if (!ValidateBeforeInk(caster, targets, out string gateReason, out string gateMessage))
            {
                Reject(caster, gateReason ?? "gate_refused");
                if (!string.IsNullOrEmpty(gateMessage)) MessageLog.Add(gateMessage);
                return false;
            }

            // Ink is checked AFTER targets: a rite that can do nothing
            // must never take a charge for it.
            var grimoire = GrimoireInk.FindInked(caster, out var shortage);
            if (grimoire == null)
            {
                Reject(caster, "no_ink");
                MessageLog.Add(caster.HasTag("Player") ? shortage : "The pages are dry — no ink to spend.");
                return false;
            }
            grimoire.TrySpend();

            int marks = 0;
            int directDamage = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                SpellFxCapture.Target(zone, target);
                var res = ResonanceSystem.Spend(target, Element, Slots, caster, zone);
                SpellFxCapture.ConsumeMarks(zone, target, res.Consumed.Count, (float)res.Multiplier, res.Consumed);
                marks += res.Consumed.Count;

                int amount = ComputeDamage(res);
                if (amount > 0)
                {
                    // The resonance school is not necessarily the damage type:
                    // Shattered Rime remains untyped. Conditional mastery sees
                    // only marks left AFTER this rite spent its chosen statuses.
                    // Name a witnessed ally at contact. Only this hit's committed
                    // HP loss can speak, even if a reaction damages the same body.
                    var loss = (Shape is RiteShape.Radius or RiteShape.Cone)
                        && caster.HasTag("Player") && target != caster && BrainPart.ArePartyAligned(caster, target)
                        && zone.GetEntityCell(caster) != null && MessageLog.CanObserve(target)
                        ? CombatSystem.DamageLossText.ForSkill(caster, target, zone, "rite", "ally")
                        : default;
                    directDamage += SpellDamageHelpers.ApplySpellDamageWithAttributes(
                        target, amount, Element, caster, zone, DamageAttributes, loss);
                }

                OnTargetResolved(target, res, zone);

                // Riders never land on the dead.
                if (target.GetStatValue("Hitpoints", 0) > 0)
                    ApplyPayoff(target, res, zone);
            }

            OnCastResolved(marks, zone);

            // A SingleTarget rite files its record under the VICTIM so
            // "which rites were cast at this creature?" is a
            // `diag_query target=<id>`. AoE shapes file under the caster.
            Entity diagTarget = Shape == RiteShape.SingleTarget ? targets[0] : caster;

            Diag.Record("spell", "RiteCast", caster, diagTarget,
                new
                {
                    rite = Name, element = Element, shape = Shape.ToString(),
                    targets = targets.Count, statusesConsumed = marks,
                    inkLeft = grimoire.Charges,
                });

            string msg = CastMessage(caster, targets, marks);
            if (!string.IsNullOrEmpty(msg))
            {
                // Report the resolved blow separately from marks and delayed effects.
                if (directDamage > 0 && caster.HasTag("Player"))
                    msg += " " + directDamage + " damage.";
                MessageLog.Add(msg);
            }

            ctx.BlocksTurnAdvance = true;
            return true;
        }

        /// <summary>Visible candidates for an explicit player reading. Uses the cast's shape
        /// with no FX recording and no access through unknown cells or invisible occupants.
        /// A real cast may meet unseen interception; this never predicts final damage.</summary>
        public List<Entity> GetVisiblePreviewTargets(Zone zone, Entity caster, int dx, int dy)
        {
            if (!CombatIntentReadout.IsVisibleActor(caster, zone)) return new List<Entity>();
            if ((Shape == RiteShape.SingleTarget || Shape == RiteShape.Cone)
                && (dx < -1 || dx > 1 || dy < -1 || dy > 1 || (dx == 0 && dy == 0))) return new List<Entity>();
            var at = zone.GetEntityPosition(caster);
            return GatherTargets(zone, caster, at.x, at.y, dx, dy, false, true);
        }

        private List<Entity> GatherTargets(
            Zone zone, Entity caster, int x, int y, int dx, int dy, bool recordFx = true, bool visibleOnly = false)
        {
            switch (Shape)
            {
                case RiteShape.Self:
                    return new List<Entity>(1) { caster };

                case RiteShape.Radius:
                    return SpellTargeting.GetCreaturesInRadius(
                        zone, x, y, Range, exclude: caster, recordFx: recordFx, visibleOnly: visibleOnly);

                case RiteShape.Cone:
                    return SpellTargeting.GetCreaturesInCone(
                        zone, caster, x, y, dx, dy, Range, recordFx, visibleOnly);

                default:
                    var one = new List<Entity>(1);
                    var t = RiteTargeting.FirstCreatureInLine(
                        zone, caster, x, y, dx, dy, Range, recordFx, visibleOnly);
                    if (t != null) one.Add(t);
                    return one;
            }
        }

        private void Reject(Entity caster, string reason)
            => Diag.Record("spell", "RiteRejected", caster, caster,
                new { rite = Name, reason });
    }
}
