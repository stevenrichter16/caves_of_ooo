using System;
using System.Collections.Generic;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Skills
{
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

        /// <summary>The one condition this rite cannot work without, if any.
        /// It is spent before others when slots are short.</summary>
        protected virtual string NeededStatus => null;

        /// <summary>What this rite would spend on a target now. The reader and
        /// the cast share it, so the preview cannot promise another choice.</summary>
        public ResonanceSystem.Result Read(Entity target)
            => ResonanceSystem.Preview(target, Element, Slots, NeededStatus);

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

        // Count only visible outcomes for the cast line. Some rites report
        // combinations instead of the number of individual marks.
        protected virtual int VisibleTally(ResonanceSystem.Result result) => result.Removed.Count;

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
            var grimoire = GrimoireInk.FindInked(caster, out var need);
            if (grimoire == null)
            {
                Reject(caster, "no_ink");
                if (caster.HasTag("Player"))
                {
                    string guide = GrimoireInk.Hint(need);
                    MessageLog.Add((need == GrimoireNeed.DryBook ? "The pages are dry. " : "No ink for this rite. ") + guide);
                    CombatHistory.Add(CombatChange.Block, guide);
                }
                else MessageLog.Add("The pages are dry — no ink to spend.");
                return false;
            }
            grimoire.TrySpend();
            if (caster.HasTag("Player"))
                CombatHistory.Add(CombatChange.Cost, "1 ink spent  (" + grimoire.Charges + " left)");
            var disclosed = new List<Entity>();
            int tally = 0;
            List<(string Name, int Loss, List<string> Marks)> contacts = null;

            int marks = 0;
            int directDamage = 0;
            ElementAside felt = default;
            List<string> spent = null;
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                SpellFxCapture.Target(zone, target);
                // Only the player's own rite reads out what it took, and only
                // from a body they can see. Everyone else keeps the exit lines.
                bool visible = CombatHistory.Seen(target);
                bool named = caster.HasTag("Player") && visible;
                if (visible)
                {
                    CombatHistory.SpellTarget(caster, target);
                    disclosed.Add(target);
                }
                // Preserve the contact name before removal, knockback or death.
                string contact = named && targets.Count > 1 ? CombatHistory.Name(target) : null;
                var res = ResonanceSystem.Spend(target, Element, Slots, caster, zone, NeededStatus, named);
                if (visible) tally += VisibleTally(res);
                if (named)
                    foreach (var status in res.Removed)
                        if (spent?.Contains(status) != true) (spent ??= new List<string>()).Add(status);
                SpellFxCapture.ConsumeMarks(zone, target, res.Consumed.Count, (float)res.Multiplier, res.Consumed);
                marks += res.Consumed.Count;

                int amount = ComputeDamage(res);
                if (visible && res.Removed.Count > 0 && amount > 0 && this is not Rites_HangingBolt)
                {
                    var change = "Resonance  x" + res.Multiplier.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)
                        + "   " + BaseDamage + " -> " + amount + " before modifiers";
                    CombatHistory.Add(CombatChange.Payoff, change, CombatHistory.Name(target));
                }
                int hitLoss = 0;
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
                    hitLoss = SpellDamageHelpers.ApplySpellDamageWithAttributes(
                        target, amount, Element, caster, zone, DamageAttributes, loss, out var took);
                    if (visible) directDamage += hitLoss;
                    if (targets.Count == 1 && visible) felt = took; else if (visible) took.Tell(null);
                }

                if (contact != null)
                    (contacts ??= new List<(string, int, List<string>)>()).Add((contact, hitLoss, res.Removed));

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

            string msg = !CombatHistory.Seen(caster) ? null
                : disclosed.Count == 0 ? caster.GetDisplayName() + " casts " + DisplayName + "."
                : CastMessage(caster, disclosed, tally);
            // A short breakdown shows which body actually contributed a mark.
            // Keep the single-target wording and bound the length for crowds.
            bool breakdown = spent != null && contacts?.Count is 2 or 3;
            if (!string.IsNullOrEmpty(msg))
            {
                // Report the resolved blow separately from marks and delayed effects.
                if (directDamage > 0 && caster.HasTag("Player"))
                    msg += (disclosed.Count > 1 ? " Total " : " ") + directDamage + " damage.";
                felt.Tell(msg);
            }
            else felt.Tell(null);
            if (breakdown)
            {
                foreach (var row in contacts)
                {
                    string loss = row.Loss > 0 ? " -" + row.Loss + " HP" : " lost no HP";
                    string marksUsed = row.Marks.Count == 0 ? "" : ", " + string.Join(" + ", row.Marks) + " spent";
                    MessageLog.Add(row.Name + loss + marksUsed + ".");
                }
            }
            else if (spent != null)
                MessageLog.Add("Spent: " + string.Join(", ", spent).ToLowerInvariant() + ".");

            ctx.BlocksTurnAdvance = true;
            return true;
        }

        /// <summary>Visible candidates for an explicit player reading. Uses the cast's shape
        /// with no FX recording and no access through unknown cells or invisible occupants.
        /// A real cast may meet unseen interception; this never predicts final damage.</summary>
        public List<Entity> GetVisiblePreviewTargets(Zone zone, Entity caster, int dx, int dy)
        {
            if (!CombatIntentReadout.IsVisibleActor(caster, zone)
                || (RequiresGroundLevel && zone.LevelOf(caster) == WalkLevel.Upper)) return new List<Entity>();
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
