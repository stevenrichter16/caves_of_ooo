using System;
using System.Collections.Generic;
using CavesOfOoo.Core.Anatomy;
using CavesOfOoo.Core.Inventory.Planning;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// Resolves melee combat between entities.
    /// Now body-part-aware: when the attacker has a Body, each hand with an equipped
    /// weapon gets a separate attack (mirroring Qud's multi-weapon combat).
    ///
    /// Attack flow (body-part-aware):
    /// 1. Fire BeforeMeleeAttack event (can cancel)
    /// 2. Gather all weapons from hand body parts
    /// 3. Off-hand weapons roll a per-turn chance to attack at all (Qud
    ///    parity, SM9/B3) — primary always attempts
    /// 4. For each attempted weapon: hit roll → penetration → damage, all
    ///    at full accuracy (no separate off-hand to-hit penalty)
    ///
    /// Defense: armor from Body body part + equipped armor items.
    /// </summary>
    public static class CombatSystem
    {
        /// <summary>
        /// Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM9/B3. Base percent
        /// chance an off-hand (non-primary) weapon attacks at all this turn.
        /// Mirrors Qud's real secondary-weapon mechanic
        /// (<c>RuleSettings.BASE_SECONDARY_ATTACK_CHANCE = 15</c>) — a
        /// per-turn roll for whether the off-hand swings, NOT a flat to-hit
        /// penalty applied to a guaranteed swing. CoO previously always
        /// swung the off-hand at a flat -2 to-hit, with a comment claiming
        /// this "mirrors Qud's secondary weapon hit penalty" — that
        /// overclaimed the parity; Qud's off-hand can attack MORE than once
        /// per turn's worth of primary swings with enough dual-wield
        /// investment (chance can exceed 100%), and once it does attack, no
        /// separate accuracy penalty applies.
        /// </summary>
        public const int BASE_SECONDARY_ATTACK_CHANCE_PERCENT = 15;

        /// <summary>
        /// Compute the percent chance the attacker's off-hand (non-primary)
        /// weapon attacks at all this turn. Mirrors Qud's pattern of letting
        /// skills modify per-weapon attack chance via <c>GetMeleeAttackChanceEvent</c>
        /// (Combat.cs:775); we approximate with a stat-driven hook since we don't
        /// have a skill system yet.
        ///
        /// Returns <see cref="BASE_SECONDARY_ATTACK_CHANCE_PERCENT"/> + the
        /// attacker's <c>MultiWeaponSkillBonus</c> stat (default 0), floored
        /// at 0. Deliberately NOT capped at 100 — matches Qud, where enough
        /// dual-wield investment can push the chance past 100% (an
        /// off-hand that always swings, same as the primary). A future
        /// skill system would set this stat per-skill-rank; equipment
        /// passives could also modify it via stat shifts.
        /// </summary>
        public static int GetOffHandAttackChancePercent(Entity attacker)
        {
            if (attacker == null) return BASE_SECONDARY_ATTACK_CHANCE_PERCENT;
            int chance = BASE_SECONDARY_ATTACK_CHANCE_PERCENT + attacker.GetStatValue("MultiWeaponSkillBonus", 0);
            return Math.Max(0, chance);
        }

        /// <summary>
        /// Marker substring inserted into the <see cref="MessageLog"/> hit line
        /// when a melee attack lands as a critical (nat-20). Tests pin this
        /// constant rather than the exact wording so future polish (color
        /// codes, particle FX) can change the line without breaking tests.
        /// </summary>
        public const string CRITICAL_HIT_TAG = "CRITICAL";

        /// <summary>
        /// Sentinel-substitute used when a weapon's <c>MaxStrengthBonus</c> is set to
        /// <c>-1</c> (legacy "uncapped" sentinel from pre-Phase-A code). Mapped to a
        /// large-but-not-overflow value so the bonus-decay loop in <see cref="RollPenetrations"/>
        /// terminates in bounded time. Qud weapons always have a real positive
        /// MaxStrengthBonus; CoO will migrate to that pattern in Phase B½. See
        /// <c>Docs/COMBAT-QUD-PARITY-PORT.md</c> Phase A divergence #1.
        /// </summary>
        public const int LEGACY_UNCAPPED_MAX_STR_BONUS = 50;

        /// <summary>
        /// Perform a melee attack. Body-part-aware: attacks with each equipped weapon.
        /// Returns true if the attack was attempted.
        /// </summary>
        public static bool PerformMeleeAttack(Entity attacker, Entity defender, Zone zone, Random rng)
            => PerformMeleeAttackCore(attacker, defender, zone, rng, singleStrike: false);

        /// <summary>One primary strike for an already committed physical ray.
        /// Shares normal attack veto, weapon selection, FX, rolls, damage and hooks.</summary>
        public static bool PerformCommittedMeleeAttack(Entity attacker, Entity defender, Zone zone, Random rng)
            => PerformCommittedMeleeAttack(attacker, defender, zone, rng, 100);

        /// <summary>P5: a telegraphed heavy swing lands at <paramref name="damagePercent"/>
        /// of its rolled damage (the wind-up is the warning that pays for it).</summary>
        public static bool PerformCommittedMeleeAttack(Entity attacker, Entity defender, Zone zone, Random rng, int damagePercent)
        {
            int previous = _heavyStrikePercent; Entity previousAttacker = _heavyStrikeAttacker;
            _heavyStrikePercent = Math.Max(1, damagePercent); _heavyStrikeAttacker = attacker;
            try { return PerformMeleeAttackCore(attacker, defender, zone, rng, singleStrike: true); }
            finally { _heavyStrikePercent = previous; _heavyStrikeAttacker = previousAttacker; }
        }

        // Scoped to one committed strike by one attacker (set and restored above); a
        // defender's counter inside the same swing is not that attacker's. 0 = ordinary.
        [ThreadStatic] static int _heavyStrikePercent;
        [ThreadStatic] static Entity _heavyStrikeAttacker;

        private static bool PerformMeleeAttackCore(Entity attacker, Entity defender, Zone zone, Random rng, bool singleStrike)
        {
            using (PerformanceMarkers.Combat.PerformMeleeAttack.Auto())
            {
                if (attacker == null || defender == null) return false;
                if (zone?.UpperLayout!=null && zone.LevelOf(attacker)!=zone.LevelOf(defender)) return false;
                Noise.Mark(attacker); // P5: a swing is heard

                // W2.5 — the oath breaks on the SWING, not the hit: a
                // guest under the cloth attacking any PERSON (the mirror
                // of the floor — whoever the cloth silences) loses the
                // cloth and the game's largest rep hit. Beasts and the
                // factionless wilds are daily life, not oathbreak — the
                // Break helper filters. Before the veto gate so even a
                // vetoed swing at your host is the betrayal it is.
                UnderTheClothEffect.Break(attacker, defender);

                // 1. Fire BeforeMeleeAttack on attacker
                var beforeAttack = GameEvent.New("BeforeMeleeAttack");
                beforeAttack.SetParameter("Attacker", (object)attacker);
                beforeAttack.SetParameter("Defender", (object)defender);
                if (!attacker.FireEventAndRelease(beforeAttack))
                {
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D1. The
                    // FIRST gate in the whole pipeline — a veto here means
                    // the entire downstream diag chain for this attack never
                    // exists, not even a stub, without this record.
                    if (Diag.IsChannelEnabled("damage"))
                    {
                        Diag.Record(
                            category: "damage",
                            kind: "MeleeAttackVetoed",
                            actor: attacker,
                            target: defender,
                            payload: new { });
                    }
                    return false;
                }

                using var history = CombatHistory.Attack(attacker, defender);
                using var actionScope=MeleeStrikeScope.BeginAction(MeleeStrikeOrigin.Ordinary);
                CompanionCombat.AfterPlayerMelee(attacker, defender, zone);
                FaceToward(attacker, defender, zone);
                EntityVisualHooks.EmitAttack(attacker, defender, zone);

                var body = attacker.GetPart<Body>();

                if (body != null)
                    return PerformBodyPartAwareAttack(attacker, defender, body, zone, rng, singleStrike);
                else
                    return PerformLegacyAttack(attacker, defender, zone, rng);
            }
        }

        /// <summary>
        /// Body-part-aware attack: each hand with a weapon gets an attack.
        /// Mirrors Qud's multi-weapon melee combat.
        /// </summary>
        private static bool PerformBodyPartAwareAttack(Entity attacker, Entity defender,
            Body body, Zone zone, Random rng, bool singleStrike = false)
        {
            var weapons = GatherMeleeWeapons(attacker, body);

            if (weapons.Count == 0)
            {
                // W6.3b: opt-in body weapons (beaks, bites, talons) do not
                // require fictitious hands. Equipped/default hand weapons
                // still take priority, and untagged creatures keep 1d2.
                var natural = attacker.HasTag("BodyNaturalAttack")
                    ? attacker.GetPart<MeleeWeaponPart>() : null;
                PerformSingleAttack(attacker, defender, natural, true, zone, rng);
                return true;
            }

            // A heavy weapon moves its target once every hand has struck, so it never costs the second blow.
            Entity heavy = null;

            // Attack with each weapon
            for (int i = 0; i < weapons.Count && (!singleStrike || i == 0); i++)
            {
                if (IsDeathHandled(defender) || defender.GetStatValue("Hitpoints", 0) <= 0)
                    break; // Target already dead

                // W3 re-review: retaliation (CausticSkin, ScaldingVeil)
                // can kill the ATTACKER mid-swing via the pre-decrement
                // TakeDamage dispatch. A dead attacker — corpse dropped,
                // removed from the zone by HandleDeath — must not roll
                // its off-hand and swing again.
                if (IsDeathHandled(attacker) || attacker.GetStatValue("Hitpoints", 0) <= 0)
                    break;

                if(i>0 && !BladeDefense.CanContinueStrike(attacker,defender,zone,weapons[i].Weapon))break;

                bool isPrimary = weapons[i].IsPrimary;

                // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM9/B3. Off-hand
                // weapons roll a per-turn chance to attack at all (Qud
                // parity), rather than always swinging at a flat to-hit
                // penalty. A failed roll means the hand simply never swung
                // this turn — no message, no attempt, distinct from a miss.
                if (!isPrimary)
                {
                    int chance = GetOffHandAttackChancePercent(attacker);
                    if (rng.Next(100) >= chance)
                        continue;
                }

                string weaponName = weapons[i].Weapon?.ParentEntity?.GetDisplayName()
                    ?? weapons[i].Weapon?.BaseDamage ?? "fist";
                // A natural weapon can use a hand slot internally. A body
                // part in the combat report always belongs to the target.
                string sourceDesc = $"[{weaponName}]";
                var strike = PerformSingleAttack(attacker, defender, weapons[i].Weapon, isPrimary, zone, rng, sourceDesc);
                if (strike.ActualDamage > 0 && MaterialTraits.Shoves(weapons[i].Weapon?.ParentEntity)) heavy = weapons[i].Weapon.ParentEntity;
            }
            if (heavy != null) MaterialTraits.Shove(heavy, attacker, defender, zone);

            return true;
        }

        /// <summary>
        /// Legacy attack (no Body part): single weapon from equipped or natural.
        /// </summary>
        private static bool PerformLegacyAttack(Entity attacker, Entity defender,
            Zone zone, Random rng)
        {
            MeleeWeaponPart weapon = null;
            var attackerInventory = attacker.GetPart<InventoryPart>();
            if (attackerInventory != null)
            {
                var equippedWeapon = attackerInventory.GetEquippedWithPart<MeleeWeaponPart>();
                if (equippedWeapon != null)
                    weapon = equippedWeapon.GetPart<MeleeWeaponPart>();
            }
            if (weapon == null)
                weapon = attacker.GetPart<MeleeWeaponPart>();

            if (PerformSingleAttack(attacker, defender, weapon, true, zone, rng).ActualDamage > 0)
                MaterialTraits.Shove(weapon?.ParentEntity, attacker, defender, zone);
            return true;
        }

        /// <summary>
        /// Perform a single melee attack with one weapon. Selected counter callers
        /// may opt into a facing/Attack cue before resolution. Ordinary melee keeps
        /// this false because its outer action already emits the shared cue.
        /// </summary>
        public static MeleeStrikeResult PerformSingleAttack(Entity attacker, Entity defender,
            MeleeWeaponPart weapon, bool isPrimary, Zone zone, Random rng,
            string attackSourceDesc = null, MeleeStrikeProvenance provenance = default, bool emitAttackVisual = false)
        {
            if(attacker==null || defender==null || zone==null || rng==null)
                return new MeleeStrikeResult(MeleeStrikeOutcome.Cancelled);
            if(provenance.IsEmpty)
            {
                var current=MeleeStrikeScope.Current;
                provenance=current.Child(current.IsEmpty?MeleeStrikeOrigin.Ordinary:current.Origin);
            }
            // Weapon skills such as Flurry go straight to a single strike.
            // Break the same bond as a deliberate bump even on a miss. A
            // passive counter or an extra strike is not a new player choice.
            if (provenance.Origin == MeleeStrikeOrigin.ActiveAbility)
                UnderTheClothEffect.Break(attacker, defender);
            using var history = CombatHistory.Attack(attacker, defender);
            using var strikeScope=new MeleeStrikeScope(provenance);
            // Per-attack correlation ID. WithCause sets the ambient
            // CauseTraceId for every Diag.Record fired during this method
            // — HitRoll → Penetration → DamageRoll → PreDamageMutation →
            // ResistanceApplied → DamageDealt all share this single ID.
            // Queries can filter by CauseTraceId to pull one attack's
            // full record set deterministically (no more
            // timestamp-window matcher noise).
            string attackId = provenance.StrikeId;
            using var _attackCause = Diag.WithCause(attackId);
            if(Diag.IsChannelEnabled("damage"))Diag.Record(category:"damage",kind:"StrikeStarted",actor:attacker,target:defender,
                payload:new{provenance.ActionId,provenance.RootStrikeId,provenance.ParentStrikeId,provenance.StrikeId,
                    origin=provenance.Origin.ToString(),provenance.Depth,provenance.CounterDepth,provenance.SuppressFollowups});

            // Selected counters can opt into the existing action cue. Ordinary
            // melee already emits once before gathering hands, so its individual
            // strikes keep the default false. Notify before resolution while the
            // counter scope and both contact cells still exist, even on a miss.
            if (emitAttackVisual)
            {
                try
                {
                    FaceToward(attacker, defender, zone);
                    EntityVisualHooks.EmitAttack(attacker, defender, zone);
                }
                catch (Exception) { /* Optional visuals cannot abort a committed strike. */ }
            }

            string damageDice = weapon?.BaseDamage ?? "1d2";
            int hitBonus = weapon?.HitBonus ?? 0;
            int penBonus = weapon?.PenBonus ?? 0;
            int maxStrBonus = weapon?.MaxStrengthBonus ?? -1;
            string statName = weapon?.Stat ?? "Strength";
            var audioAttempt = WorldAudioCombat.Begin(attacker, defender, weapon, zone);

            // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM9/B3. No separate
            // off-hand to-hit penalty — once the off-hand's per-turn
            // attack-chance roll (in PerformBodyPartAwareAttack) succeeds,
            // it swings at full accuracy, matching Qud's real mechanic.

            var view = new MessageLog.CombatView(attacker, defender, zone);
            string attackerName = view.Source;
            // The explicit subject survives weapon/hand qualifiers and critical
            // adverbs; the generic log normalizer only sees immediate verbs.
            bool playerSubject = string.Equals(attackerName, "you", StringComparison.OrdinalIgnoreCase);
            string baseHitVerb = playerSubject ? "hit" : "hits";
            string defenderName = view.Target;
            string srcTag = !view.HiddenSource && attackSourceDesc != null ? $" {attackSourceDesc}" : "";
            if (view.WithholdResult && !view.HiddenSource)
                MessageLog.Add($"{attackerName}{srcTag} attacks something.");

            // Hit roll: 1d20 + AgilityMod + HitBonus + SkillBonus vs DV
            // WSP3.2: Skill-driven hit modifier. Sums OnGetToHitModifier
            // across all of attacker's owned skills (Expertise contributes
            // here in WSP3.4). Default 0 for skills that don't override.
            int hitRoll = DiceRoller.Roll(20, rng);
            var momentum = CombatMomentum.Attack(attacker, defender, weapon, false, view.HiddenTarget);
            int agilityMod = StatUtils.GetModifier(attacker, "Agility");
            int skillHitBonus = CavesOfOoo.Skills.SkillEventDispatcher
                .GetSkillHitModifier(attacker, weapon) + VaultPoiseEffect.ConsumeHitBonus(attacker, defender, zone)
                + PackHunterPart.FlankHitBonus(attacker, defender, zone);
            int totalHit = hitRoll + agilityMod + hitBonus + skillHitBonus;
            int dv = GetDV(defender);

            bool naturalTwenty = hitRoll == 20;
            bool willMiss = !naturalTwenty && totalHit < dv;

            // HitRoll diag emission — surfaces the d20 + each bonus
            // summand so observability can answer "why did this attack
            // miss?" or "did my Agility help this connect?"
            if (Diag.IsChannelEnabled("damage"))
            {
                string weaponNameHit = weapon?.ParentEntity?.GetDisplayName() ?? "(natural)";
                Diag.Record(
                    category: "damage",
                    kind: "HitRoll",
                    actor: attacker,
                    target: defender,
                    payload: new
                    {
                        weapon = weaponNameHit,
                        hitRoll = hitRoll,
                        agilityMod = agilityMod,
                        weaponHitBonus = hitBonus,
                        skillHitBonus = skillHitBonus,
                        totalHit = totalHit,
                        dv = dv,
                        naturalTwenty = naturalTwenty,
                        landed = !willMiss
                    });
            }

            if (willMiss)
            {
                CombatHistory.Strike(attacker, defender, weapon, provenance.Origin, CombatChange.Miss, "Miss", attackSourceDesc);
                CombatHistory.Accuracy(attacker, defender, hitRoll, totalHit, dv);
                if (!view.WithholdResult) MessageLog.Add($"{attackerName}{srcTag} {(playerSubject ? "miss" : "misses")} {defenderName}!");

                // Miss indicator: brief gray dash at defender position
                Cell defenderCell = zone.GetEntityCell(defender);
                if (defenderCell != null)
                    AsciiFxBus.EmitParticle(zone, defenderCell.X, defenderCell.Y, '-', "&y", 0.15f);

                // WSP3.2: fire miss-side skill events. Backswing
                // (attacker-side) and Rejoinder (defender-side) override
                // the matching virtual.
                var missCtx = new CavesOfOoo.Skills.SkillEventContext
                {
                    Attacker = attacker, Defender = defender,
                    Weapon = weapon, WeaponEntity = weapon?.ParentEntity,
                    Damage = null, ActualDamage = 0,
                    Zone = zone, Rng = rng, Provenance=provenance,
                };
                CavesOfOoo.Skills.SkillEventDispatcher
                    .AttackerMeleeMiss(attacker, missCtx);
                CavesOfOoo.Skills.SkillEventDispatcher
                    .DefenderAfterAttackMissed(defender, missCtx);
                return new MeleeStrikeResult(MeleeStrikeOutcome.NaturalMiss,provenance:provenance);
            }

            bool parried=BladeDefense.TryParry(defender,attacker,zone,rng,out bool guarded,view);
            WorldAudioCombat.Defense(audioAttempt,parried,guarded);
            if(parried)
            {
                CombatHistory.Strike(attacker, defender, weapon, provenance.Origin, CombatChange.Parry, "Parried", attackSourceDesc);
                if (CombatHistory.Active && CombatHistory.Seen(defender))
                {
                    var blade = BladeDefense.FindLongBlade(defender)?.ParentEntity;
                    if (blade != null) CombatHistory.Add(CombatChange.Detail, "Parried with " + blade.GetDisplayName(), CombatHistory.Name(defender, attacker));
                }
                CavesOfOoo.Skills.LongBlades_Riposte.TryCounter(defender,attacker,zone,rng,provenance);
                return new MeleeStrikeResult(MeleeStrikeOutcome.FullParry,provenance:provenance);
            }

            // Select hit location on defender
            BodyPart hitPart = null;
            Body defenderBody = defender.GetPart<Body>();
            if (defenderBody != null)
                hitPart = SelectHitLocation(defenderBody, rng);

            string partDesc = view.HiddenTarget ? "" : DescribeHitLocation(defenderBody, hitPart);

            // Penetration — per-part AV when hit location is known.
            // The MaxBonus cap is now applied INSIDE RollPenetrations (Qud-parity).
            // Legacy weapons with MaxStrengthBonus = -1 (uncapped sentinel) get a
            // sane large value to avoid integer overflow in the bonus-decay loop.
            int strMod = StatUtils.GetModifier(attacker, statName);
            // WSP6.6 — Skill pen-bonus hook. Mirrors the to-hit hook
            // (line 172). Sums OnGetPenetrationModifier across all owned
            // skills; ShortBlades_Puncture returns +2 here when the
            // wielded weapon has the Piercing attribute.
            int skillPenBonus = CavesOfOoo.Skills.SkillEventDispatcher
                .GetSkillPenetrationModifier(attacker, weapon);
            int momentumPenBonus = momentum.Penetration(rng);
            int bonus = strMod + penBonus + skillPenBonus + momentumPenBonus;
            int effectiveMaxStrBonus = (maxStrBonus < 0) ? LEGACY_UNCAPPED_MAX_STR_BONUS : maxStrBonus;
            int maxBonus = effectiveMaxStrBonus + penBonus + skillPenBonus + momentumPenBonus;
            int av = hitPart != null ? GetPartAV(defender, hitPart) : GetAV(defender);

            // Phase D: critical hits (nat-20). Mirror Qud's Combat.cs:1106-1140 —
            // crit adds +1 to PenBonus and +1 to PenCapBonus, and sets the AutoPen
            // flag (which forces pens = 1 if rolls fail AND the attacker is the player).
            // We skip Qud's skill-based weaponCriticalModifier and the WeaponCriticalModifier
            // event chain for now (those land in later phases when skills exist).
            int critPenBonus = naturalTwenty ? 1 : 0;
            int critMaxBonus = naturalTwenty ? 1 : 0;
            bool autoPen = naturalTwenty;

            int penetrations = RollPenetrations(av, bonus + critPenBonus, maxBonus + critMaxBonus, rng);
            int penetrationsBeforeAutoPen = penetrations;

            // AutoPen: if penetration failed AND we're a critical AND attacker is the player,
            // force one penetration through. Mirrors Qud's `flag5 && Attacker.IsPlayer()` guard.
            if (penetrations == 0 && autoPen && attacker.HasTag("Player"))
                penetrations = 1;

            // Penetration diag emission — surfaces the per-attack roll
            // breakdown so observability tools can answer "did Sharp's
            // +1 PenBonus contribute on this hit?" The payload exposes
            // each summand independently (weapon PenBonus, strength
            // modifier, skill bonus, crit bonus) plus the final
            // penetration count + AutoPen-fired flag. Emitted per
            // attack, not per die roll — the granularity matches what
            // a debug query would ask for.
            if (Diag.IsChannelEnabled("damage"))
            {
                string weaponName = weapon?.ParentEntity?.GetDisplayName() ?? "(natural)";
                Diag.Record(
                    category: "damage",
                    kind: "Penetration",
                    actor: attacker,
                    target: defender,
                    payload: new
                    {
                        weapon = weaponName,
                        av = av,
                        weaponPenBonus = penBonus,
                        strMod = strMod,
                        skillPenBonus = skillPenBonus,
                        momentumPenBonus,
                        critPenBonus = critPenBonus,
                        totalBonus = bonus + critPenBonus,
                        maxBonus = maxBonus + critMaxBonus,
                        naturalTwenty = naturalTwenty,
                        penetrations = penetrations,
                        autoPenForced = (penetrationsBeforeAutoPen == 0 && penetrations == 1 && autoPen)
                    });
            }

            CombatHistory.Strike(attacker, defender, weapon, provenance.Origin,
                penetrations == 0 ? CombatChange.Block : CombatChange.Strike,
                (penetrations == 0 ? "Armor stopped hit" : naturalTwenty ? "Critical hit" : "Hit") + partDesc, attackSourceDesc);
            if (CombatHistory.Active && CombatHistory.Seen(attacker) && CombatHistory.Seen(defender))
            {
                CombatHistory.Add(CombatChange.Detail, penetrations + (penetrations == 1 ? " penetration" : " penetrations")
                    + (guarded && penetrations > 0 ? "   /   Guard halves damage" : ""), av + " AV");
                if (naturalTwenty)
                    CombatHistory.Add(CombatChange.Detail, penetrations > penetrationsBeforeAutoPen
                        ? "Guaranteed one penetration" : "+1 penetration bonus", "Critical hit");
            }
            if (penetrations == 0)
            {
                if (!view.WithholdResult) MessageLog.Add($"{attackerName}{srcTag} {baseHitVerb} {defenderName}{partDesc} but {(playerSubject ? "fail" : "fails")} to penetrate!");
                return new MeleeStrikeResult(MeleeStrikeOutcome.ArmorStopped,provenance:provenance);
            }

            // Damage — build a typed Damage with attributes from the weapon
            // (Phase C of the Qud-parity port). Attributes flow through ApplyDamage
            // and are observable by listeners (Phase E will use them for resistances).
            Damage damage = new Damage(0) { Provenance=provenance, MomentumClassPoints=momentum.ClassPoints };
            damage.AddAttribute("Melee");
            damage.AddAttribute(statName);                      // e.g. "Strength"
            if (weapon != null && !string.IsNullOrEmpty(weapon.Attributes))
                damage.AddAttributes(weapon.Attributes);        // e.g. "Cutting LongBlades"
            if (naturalTwenty)
                damage.AddAttribute("Critical");                // Phase D: crit attribute

            int totalDamage = 0;
            for (int i = 0; i < penetrations; i++)
                totalDamage += DiceRoller.Roll(damageDice, rng);
            if (_heavyStrikePercent > 0 && _heavyStrikePercent != 100 && ReferenceEquals(attacker, _heavyStrikeAttacker)) totalDamage = totalDamage * _heavyStrikePercent / 100;
            damage.Amount = guarded ? totalDamage / 2 + totalDamage % 2 : totalDamage;

            // DamageRoll diag emission — surfaces the base damage roll
            // (pre-resistance, pre-BeforeTakeDamage-mutation). The
            // delta between this and the final DamageDealt's amount
            // reveals exactly how much resistance + Stoneskin + other
            // mutators reduced the damage in-flight.
            if (Diag.IsChannelEnabled("damage"))
            {
                string weaponNameDmg = weapon?.ParentEntity?.GetDisplayName() ?? "(natural)";
                Diag.Record(
                    category: "damage",
                    kind: "DamageRoll",
                    actor: attacker,
                    target: defender,
                    payload: new
                    {
                        weapon = weaponNameDmg,
                        damageDice = damageDice,
                        penetrationsRolled = penetrations,
                        baseDamageTotal = totalDamage,
                        naturalTwenty = naturalTwenty,
                        attributes = string.Join(",", damage.Attributes ?? new System.Collections.Generic.List<string>())
                    });
            }

            if (damage.Amount <= 0)
            {
                if (!view.WithholdResult) MessageLog.Add($"{attackerName}{srcTag} {baseHitVerb} {defenderName}{partDesc} but {(playerSubject ? "deal" : "deals")} no damage!");
                return new MeleeStrikeResult(MeleeStrikeOutcome.Hit,provenance:provenance);
            }

            // Capture pre-damage HP. Phase F BeforeTakeDamage listeners
            // (Stoneskin, etc.), Phase E elemental resistance, and the
            // TakeDamage event can all mutate damage.Amount in-flight inside
            // ApplyDamage — so the actual landed amount is the HP delta,
            // NOT the pre-call damage.Amount we computed from dice rolls.
            //
            // Pre-fix this block emitted the hit log BEFORE ApplyDamage and
            // used `damage.Amount` (raw) and `hpBefore - damage.Amount`
            // (also raw). On a heat-resistant target hit by a Fire-tagged
            // weapon, the log claimed e.g. "12 damage / 188 HP remaining"
            // while the actual entity lost only 6 HP and sat at 194/200 —
            // the HP bar told the truth, the log lied.

            // Apply damage (typed overload — preferred path). Internally:
            //   Phase F BeforeTakeDamage event (listeners can veto/mutate)
            //   → Phase E ApplyResistances (HeatResistance etc.)
            //   → TakeDamage event (more in-flight mutations possible)
            //   → HP decrement (clamped to ≥ 0)
            //   → HandleDeath if HP <= 0 (which logs "X is killed by Y!").
            string hitVerb = naturalTwenty ? $"{CRITICAL_HIT_TAG}LY {baseHitVerb}" : baseHitVerb;
            var hitText = new DirectHitText(view.WithholdResult ? null : $"{attackerName}{srcTag} {hitVerb} {defenderName}{partDesc}", showHealth: !view.HiddenTarget);
            var committed = ApplyDamageCore(defender, damage, attacker, zone, audioAttempt, directHit: hitText);
            var result = new MeleeStrikeResult(MeleeStrikeOutcome.Hit, committed.ActualDamage, committed.Killed, provenance);

            // A reflection before HP loss suppresses the direct report. A later
            // reaction can kill the source after the report. Neither can leave
            // a dead attacker performing more actions.
            if (attacker != null && (IsDeathHandled(attacker) || attacker.GetStatValue("Hitpoints", 0) <= 0))
            {
                damage.Felt.Tell(null);
                return result;
            }

            int hpAfter = defender.GetStatValue("Hitpoints", 0);
            int actualDamage = committed.ActualDamage;
            CompanionCombat.AfterPlayerDirectDamage(attacker, defender, zone, actualDamage);

            // A veto or full mitigation can return before any HP change.
            if (actualDamage == 0) hitText.Report(0, hpAfter, damage.Felt);

            // Pass 4 §4A: hit-stop on big moments. Brief Time.timeScale=0
            // freeze + camera-shake combo so kills and crits feel weighty.
            // See Docs/GRAPHICS-PASS4.md §4A. The Light tier (every-hit
            // freeze) is deliberately NOT wired — adds up to 80ms × every
            // melee swing which becomes annoying. Medium fires on crits
            // (~150ms), Heavy on kills (~250ms). Tested in
            // HitStopControllerTests; integration via GameBootstrap.
            var hitStop = CavesOfOoo.Presentation.Effects.HitStopController.Instance;
            if (hitStop != null)
            {
                if (hpAfter <= 0)
                    hitStop.PunchHeavy();
                else if (naturalTwenty)
                    hitStop.PunchMedium();
            }

            // Floating damage number now emitted from inside ApplyDamage
            // (just above this method's call to ApplyDamage), so every damage
            // path — including traps, effect ticks, and any future content
            // that calls ApplyDamage directly — gets the same visual feedback.
            // Removed the per-attack emit here to avoid double-numbering on
            // melee swings; ApplyDamage uses min(amount, hpBefore) which
            // matches the actualDamage value this code previously computed
            // for melee, so the on-screen number is identical.

            // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM7/B1. Weapon-mod-style
            // effects (class/weapon/gas/enhancement) fire on ANY landed hit,
            // independent of whether the defender survived — matching Qud's
            // WeaponHit timing (Combat.cs:1175-1186, fires before Penetrations
            // is even finalized). The safely-portable subset here is "not
            // gated on hpAfter>0": OnHitClassEffects/OnHitWeaponEffects
            // already self-gate on actualDamage<=0 internally, and this
            // method's own earlier penetrations==0/damage.Amount<=0
            // early-returns already prevent reaching this point with zero
            // pre-resistance damage — so removing the survivor requirement
            // changes exactly one thing: these 4 dispatchers now also fire
            // on a killing blow, where previously a dead target could never
            // bleed, stun, emit gas, or proc an item enhancement.
            //
            // On-hit class effects (Tier-2: Bludgeoning→Stunned, Cutting→Bleeding,
            // Piercing→Confused). Reads damage attributes; rolls per-class
            // probabilities; applies via target.ApplyEffect.
            OnHitClassEffects.Apply(damage, actualDamage, defender, attacker, zone, rng);

            // Per-weapon on-hit overrides (FlamingSword→Burning, IceSword→Frozen, etc.).
            // Stacks ON TOP of class effects: a Bludgeoning ThunderHammer can both
            // stun AND electrify on the same hit, since the chance rolls are independent.
            OnHitWeaponEffects.Apply(weapon, damage, actualDamage, defender, attacker, zone, rng);

            // G.7b: per-weapon on-hit gas emission. Independent chance rolls
            // per spec parallel to OnHitWeaponEffects. Spawns a 3×3 gas
            // cloud centered on the defender's cell. Stacks with the above
            // (a poisonous-fang sword that's also FlamingSword could fire
            // Burning AND emit poison gas on the same hit). Now takes
            // damage/actualDamage and self-gates on actualDamage<=0, same
            // as OnHitClassEffects/OnHitWeaponEffects above — a fully
            // resisted hit no longer spawns gas. Docs/COMBAT-SYSTEM-AUDIT-2026-07.md.
            OnHitGasEmit.Apply(weapon, damage, actualDamage, defender, attacker, zone, rng);

            // Item-enhancement on-hit hook (E.2.1). Iterates the weapon Entity's
            // IItemEnhancement Parts (e.g. EnhancementSerrated → on-hit bleed)
            // and calls each one's OnAttackerHit. Parallel to OnHitWeaponEffects.Apply
            // above but distinct: per-weapon effects are blueprint-declared
            // (OnHitEffectsRaw), enhancements are player-applied at runtime via
            // ItemEnhancing.Apply. Mirrors Qud's IMeleeModification dispatch from
            // XRL.World.Combat.MeleeAttack.
            ItemEnhancementDispatch.DispatchOnHit(
                weapon?.ParentEntity, defender, attacker, damage, actualDamage, zone, rng);

            if (hpAfter > 0)
            {
                // Skill-driven on-hit effects (Cudgel_Bludgeon→Stun,
                // LongBlades_Lacerate→Bleed, etc.). WSP3.3 — the previous
                // OnHitSkillEffects.Apply central switch was deleted; each
                // skill now overrides BaseSkillPart virtuals
                // (OnAttackerAfterAttack / OnWeaponMadeCriticalHit) and
                // SkillEventDispatcher routes the events to all owned skills.
                // Tree-root WeaponMadeCriticalHit fires only on Critical hits.
                // Kept survival-gated (unlike the 4 dispatchers above),
                // matching Qud's actual split per the plan doc.
                var hitCtx = new CavesOfOoo.Skills.SkillEventContext
                {
                    Attacker = attacker, Defender = defender,
                    Weapon = weapon, WeaponEntity = weapon?.ParentEntity,
                    Damage = damage, ActualDamage = actualDamage,
                    Zone = zone, Rng = rng, Provenance=provenance,
                };
                CavesOfOoo.Skills.SkillEventDispatcher
                    .AttackerAfterAttack(attacker, hitCtx);
                if (damage.HasAttribute("Critical"))
                {
                    CavesOfOoo.Skills.SkillEventDispatcher
                        .WeaponMadeCriticalHit(attacker, hitCtx);
                }

                // Check for combat dismemberment (only on survivors). Use
                // actualDamage because the threshold formula is (damage / maxHP)
                // — pre-resistance values would over-trigger dismemberment on
                // heat-resistant creatures hit by Fire-tagged weapons (the
                // Glowmaw shouldn't lose a limb to half-absorbed Fire damage).
                if (hitPart != null)
                    CheckCombatDismemberment(defender, defenderBody, hitPart, actualDamage, zone, rng, attacker);
            }
            // This landed strike's contact chain can finish the victim (e.g. Charsplit).
            // Natural misses and full parries returned before reaching this chain.
            return new MeleeStrikeResult(MeleeStrikeOutcome.Hit, actualDamage,
                result.Killed || (actualDamage > 0 && IsDeathHandled(defender)), provenance);
        }

        /// <summary>
        /// Gather all melee weapons from hand body parts.
        /// Primary hand weapon attacks first, then off-hands.
        /// Also includes natural MeleeWeaponPart on any body part's equipped default.
        ///
        /// <para><b>Allocation note (Tier-B Fix #3 in PERF-COMBAT-INVESTIGATION.md).</b>
        /// Reuses a static scratch list to avoid allocating a fresh
        /// <c>List&lt;WeaponSlot&gt;</c> per attack. Safe because combat is
        /// turn-serial: one <see cref="PerformBodyPartAwareAttack"/> call
        /// completes before the next begins. Caller must consume the
        /// returned list before any nested full multiweapon attack. Existing
        /// selected-weapon counters call PerformSingleAttack without gathering
        /// weapons. If a future callback nests full weapon gathering, switch
        /// this to ArrayPool or gate re-entrance explicitly
        /// (mirrors the same pattern used by
        /// <c>MovementSystem._enteredCellScratch</c>).</para>
        /// </summary>
        private static readonly List<WeaponSlot> _gatherWeaponsScratch = new List<WeaponSlot>(8);
        private static readonly List<BodyPart> _gatherWeaponsBodyPartsScratch = new List<BodyPart>(16);

        private static List<WeaponSlot> GatherMeleeWeapons(Entity attacker, Body body)
        {
            _gatherWeaponsScratch.Clear();
            _gatherWeaponsBodyPartsScratch.Clear();
            CollectHandAttacks(body.GetParts(_gatherWeaponsBodyPartsScratch), _gatherWeaponsScratch, null);
            return _gatherWeaponsScratch;
        }

        // Preview owns its lists. An equipment reader invoked by an attack must not
        // clear or reorder the attack in progress. No rolls, events or temporary equips.
        internal static List<WeaponSlot> PreviewHandAttacks(Entity actor, EquipPlan placement = null)
        {
            var result = new List<WeaponSlot>(2);
            var body = actor?.GetPart<Body>();
            if (body == null || (placement != null && (!placement.IsValid || placement.Body != body)))
                return result;
            CollectHandAttacks(body.GetParts(), result, placement);
            return result;
        }

        // Reactions may resume an attached natural attack on a non-hand part.
        // Only the ordinary hand sequence below restricts its slots to hands.
        internal static MeleeWeaponPart CurrentNaturalAttack(BodyPart part)
        {
            var attack = SlotAttack(part, part.Equipped, part.FirstSlotForEquipped);
            return attack?.ParentEntity == part._DefaultBehavior ? attack : null;
        }

        private static MeleeWeaponPart SlotAttack(BodyPart part, Entity equipped, bool first)
        {
            if (equipped != null && !first) return null;
            // Holding a light or shield preserves the natural attack. A supporting
            // slot of a shared item cannot contribute a second weapon or a fist.
            return equipped?.GetPart<MeleeWeaponPart>()
                ?? (part.FirstSlotForDefaultBehavior ? part._DefaultBehavior?.GetPart<MeleeWeaponPart>() : null);
        }

        private static void CollectHandAttacks(List<BodyPart> parts, List<WeaponSlot> result, EquipPlan placement)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part.Type != "Hand") continue;
                var item = part.Equipped;
                bool first = part.FirstSlotForEquipped;
                if (placement != null)
                {
                    // EquipToBodyParts keeps the first claimed slot, even when
                    // a player starts with the right hand. A displaced item
                    // vacates every slot that held it, including its supports.
                    int claim = placement.ClaimedParts.IndexOf(part);
                    if (claim >= 0)
                    {
                        item = placement.Item;
                        first = claim == 0;
                    }
                    else foreach (var displaced in placement.Displacements)
                        if (displaced.BodyPart == part) { item = null; break; }
                }
                var attack = SlotAttack(part, item, first);
                if (attack == null) continue;
                result.Add(new WeaponSlot
                {
                    Weapon = attack,
                    BodyPart = part,
                    IsPrimary = part.Primary || part.DefaultPrimary
                });
            }

            // Sort: primary first
            result.Sort((a, b) =>
            {
                if (a.IsPrimary && !b.IsPrimary) return -1;
                if (!a.IsPrimary && b.IsPrimary) return 1;
                return 0;
            });

            // If we found weapons, ensure at least one is marked primary.
            // WeaponSlot is a struct (SM13/E3) -- list-indexer mutation isn't
            // a variable, so this is a read-modify-write instead of an
            // in-place field set.
            if (result.Count > 0 && !result[0].IsPrimary)
            {
                var forcedPrimary = result[0];
                forcedPrimary.IsPrimary = true;
                result[0] = forcedPrimary;
            }
        }

        /// <summary>
        /// Get defender's Dodge Value: base 6, agility modifier, armor and
        /// the DV stat's additive adjustment (skills and status effects).
        /// With a Body, natural armor and all worn armor contribute once;
        /// legacy entities retain their effective-armor fallback.
        /// </summary>
        private static readonly List<BodyPart> _getDVEquippedScratch = new List<BodyPart>(8);

        public static int GetDV(Entity entity)
        {
            int baseDV = 6;

            // Sum worn armor, then the creature's independent natural dodge.
            var body = entity.GetPart<Body>();
            if (body != null)
            {
                int armorDV = 0;
                _getDVEquippedScratch.Clear();
                var equipped = body.GetEquippedParts(_getDVEquippedScratch);
                for (int i = 0; i < equipped.Count; i++)
                {
                    var armor = equipped[i]._Equipped.GetPart<ArmorPart>();
                    if (armor != null && armor.DV != 0)
                        armorDV += armor.DV;
                }
                baseDV += armorDV;
                var naturalArmor = entity.GetPart<ArmorPart>();
                if (naturalArmor != null)
                    baseDV += naturalArmor.DV;
            }
            else
            {
                ArmorPart armor = GetEffectiveArmor(entity);
                if (armor != null)
                    baseDV += armor.DV;
            }

            baseDV += StatUtils.GetModifier(entity, "Agility");
            baseDV += entity.GetStatValue("DV", 0);
            if (entity.GetPart<CommittedMeleePart>()?.IsRecovering == true)
                baseDV -= CommittedMeleePart.RecoveryDVPenalty;
            return baseDV;
        }

        // The sidebar reads this every frame. Include real hit locations even when
        // the corresponding equipment slot is hidden (for example, no gloves owned).
        private static readonly List<BodyPart> ArmorParts = new List<BodyPart>(16);
        internal static (int low, int high) HitArmorRange(Entity actor)
        {
            var body = actor.GetPart<Body>();
            if (body == null)
            {
                int av = GetAV(actor);
                return (av, av);
            }

            int low = int.MaxValue, high = int.MinValue;
            ArmorParts.Clear();
            body.GetParts(ArmorParts);
            foreach (var part in ArmorParts)
            {
                if (!IsHitLocation(part)) continue;
                int av = GetPartAV(actor, part);
                low = Math.Min(low, av);
                high = Math.Max(high, av);
            }
            ArmorParts.Clear();
            if (low > high) low = high = GetAV(actor);
            return (low, high);
        }

        private static readonly List<BodyPart> _getAVEquippedScratch = new List<BodyPart>(8);

        /// <summary>Aggregate protection for attacks without a hit location.</summary>
        public static int GetAV(Entity entity)
        {
            int totalAV;
            var body = entity.GetPart<Body>();
            if (body != null)
            {
                totalAV = 0;
                _getAVEquippedScratch.Clear();
                var equipped = body.GetEquippedParts(_getAVEquippedScratch);
                for (int i = 0; i < equipped.Count; i++)
                {
                    var armor = equipped[i]._Equipped.GetPart<ArmorPart>();
                    if (armor != null)
                        totalAV += armor.AV;
                }

                // Also check natural armor on the entity itself
                var naturalArmor = entity.GetPart<ArmorPart>();
                if (naturalArmor != null)
                    totalAV += naturalArmor.AV;
            }
            else
            {
                ArmorPart legacyArmor = GetEffectiveArmor(entity);
                totalAV = legacyArmor?.AV ?? 0;
            }

            return ApplyShatterArmorReduction(entity, totalAV);
        }

        /// <summary>
        /// Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM5/A3. Shared by both
        /// GetAV and GetPartAV so ShatterArmorEffect applies regardless of
        /// which path a given attack takes -- GetPartAV (used for virtually
        /// all real combat, since SelectHitLocation returns non-null for any
        /// normal Body) previously never called this reduction at all, so
        /// Cudgel_ShatteringBlows procs had zero effect on ~all real combat
        /// despite the UI showing the effect active.
        ///
        /// WSP2.1: ShatterArmorEffect subtracts AV per stack while active.
        /// Each stack contributes AV_REDUCTION to the total reduction
        /// (Cudgel_ShatteringBlows applies one stack per proc). Clamp to
        /// non-negative — armor can be reduced to zero but not below.
        /// </summary>
        private static int ApplyShatterArmorReduction(Entity entity, int rawAV)
        {
            var statusEffects = entity.GetPart<StatusEffectsPart>();
            if (statusEffects != null)
            {
                var shatter = statusEffects.GetEffect<ShatterArmorEffect>();
                if (shatter != null)
                    rawAV -= ShatterArmorEffect.AV_REDUCTION * shatter.StackCount;
            }
            return System.Math.Max(0, rawAV);
        }

        /// <summary>
        /// Get the effective armor for legacy (non-body-part) entities.
        /// </summary>
        private static ArmorPart GetEffectiveArmor(Entity entity)
        {
            var inventory = entity.GetPart<InventoryPart>();
            if (inventory != null)
            {
                var equippedArmor = inventory.GetEquippedWithPart<ArmorPart>();
                if (equippedArmor != null)
                    return equippedArmor.GetPart<ArmorPart>();
            }
            return entity.GetPart<ArmorPart>();
        }

        /// <summary>
        /// Roll penetrations using Qud's algorithm
        /// (mirrors <c>XRL.Rules.Stat.RollDamagePenetrations</c>, lines 160-203).
        ///
        /// Per set of 3 rolls of (<c>1d10 − 2</c>, exploding on raw 10):
        ///   • Count successes (rolls with total &gt; <paramref name="targetInclusive"/>).
        ///   • A set with ≥1 success awards EXACTLY 1 penetration (not per-roll).
        ///   • Continue rolling new sets only if all 3 rolls in the set succeeded.
        ///   • Bonus decays by 2 every set, regardless of success count.
        ///
        /// Effective per-roll bonus: <c>Math.Min(bonus, maxBonus)</c>.
        ///
        /// See <c>Docs/COMBAT-QUD-PARITY-PORT.md</c> Phase A for the parity rationale.
        /// </summary>
        /// <param name="targetInclusive">AV (Armor Value). Rolls must STRICTLY exceed this.</param>
        /// <param name="bonus">Total pen bonus (e.g., StatMod + weapon PenBonus + crit bonus).</param>
        /// <param name="maxBonus">Cap on the bonus contribution per roll (mirrors weapon's MaxStrengthBonus).</param>
        /// <param name="rng">Seeded RNG for replay safety in tests.</param>
        public static int RollPenetrations(int targetInclusive, int bonus, int maxBonus, Random rng)
        {
            int totalPens = 0;
            int successesInSet = 3; // sentinel — enter the loop

            while (successesInSet == 3)
            {
                successesInSet = 0;
                for (int i = 0; i < 3; i++)
                {
                    // 1d10 − 2 (range −1 to 8). Raw 10 (post-mod 8) explodes:
                    // adds +8 to the running total and re-rolls. Explosions chain.
                    int rawRoll = DiceRoller.Roll(10, rng) - 2;
                    int explodeAccum = 0;
                    while (rawRoll == 8)
                    {
                        explodeAccum += 8;
                        rawRoll = DiceRoller.Roll(10, rng) - 2;
                    }
                    int dieResult = explodeAccum + rawRoll;
                    int totalRoll = dieResult + Math.Min(bonus, maxBonus);
                    if (totalRoll > targetInclusive)
                        successesInSet++;
                }
                if (successesInSet >= 1)
                    totalPens++;
                bonus -= 2;
            }

            return totalPens;
        }

        /// <summary>
        /// Apply typed damage to an entity. Fires TakeDamage / DamageDealt events
        /// (now carrying both <c>Amount</c> int and <c>Damage</c> object parameters),
        /// reduces HP, and checks for death.
        ///
        /// This is the PRIMARY overload; the legacy int overload below wraps it.
        /// Phase E will use <paramref name="damage"/>.Attributes here to apply
        /// resistance stats before the HP decrement.
        /// </summary>
        public static void ApplyDamage(Entity target, Damage damage, Entity source, Zone zone)
            => ApplyDamageCore(target, damage, source, zone, default);

        // Bind the witnessed tile reaction to this one loss. It is immediate
        // damage, so the rules for a periodic wound do not apply.
        internal static int ApplyReactionDamage(Entity target, Damage damage, Entity source, Zone zone, string impact)
            => ApplyDamageCore(target, damage, source, zone, default, historyCause: impact).ActualDamage;

        // A cause is presentation-only and belongs to this hit. A reaction can
        // commit a different death before the original call returns.
        internal static int ApplyDamageAndGetAmount(Entity target, Damage damage, Entity source, Zone zone,
            string periodicCause = null, DamageLossText lossText = default)
            => ApplyDamageCore(target, damage, source, zone, default, periodicCause, lossText: lossText).ActualDamage;

        // A visible subject can disappear during this hit. Keep the description
        // local to this HP change so nested damage and healing cannot inherit it.
        internal readonly struct DamageLossText
        {
            private readonly string _subject, _kind, _from, _lossRole;

            private readonly bool _enhancement;

            public DamageLossText(string subject, string kind, bool enhancement = false, string from = null, string lossRole = null)
            {
                _subject = subject;
                _kind = kind;
                _enhancement = enhancement;
                _lossRole = lossRole;
                _from = from;
            }

            public static DamageLossText ForSkill(Entity attacker, Entity target, Zone zone, string kind, string role = null)
            {
                if (string.IsNullOrEmpty(kind)) return default;
                var view = new MessageLog.CombatView(attacker, target, zone);
                if (view.HiddenTarget) return default;
                // A witnessed role can distinguish a pair without guessing a
                // location. Recheck visibility separately for each loss.
                if (view.HiddenSource) return new DamageLossText(view.Target, null);
                return new DamageLossText(role == null ? view.Target : target.GetDisplayName(), kind, lossRole: role);
            }

            public bool Speaks => _subject != null;

            /// <summary><paramref name="felt"/> is how the element in this hit took (<see cref="Damage.Felt"/>).</summary>
            public void Report(int amount, Entity target = null, ElementAside felt = default)
            {
                if (_subject == null) { felt.Tell(null); return; }
                if (_enhancement)
                {
                    int remaining = target?.GetStatValue("Hitpoints", 0) ?? 0;
                    string health = remaining > 0 ? $" ({remaining} HP remaining)" : "";
                    felt.Tell($"{_subject} adds {amount} extra damage{health}.");
                    return;
                }
                string kind = _kind == null ? "" : " " + _kind;
                string origin = _from == null ? "" : " from " + _from;
                // A resistance lesson may still name the target. Reserve the
                // ally warning for actual HP loss from this hit.
                string role = _lossRole == null || amount <= 0 ? "" : $" ({_lossRole})";
                felt.Tell($"{_subject}{role} takes {amount}{kind} damage{origin}.");
            }

            /// <summary>Nothing got through, and what the target is made of is why.</summary>
            public void ReportNothing(ElementBite bite, ElementAside felt)
            { felt.Tell(_subject == null || _enhancement || !felt.Known ? null : CreatureLessons.Sentence(bite, _subject), alone: true); }
        }

        // Only the direct strike owns this text. A reaction may deal damage of
        // its own before the strike returns, even within the same strike scope.
        // A launched object still gets its own impact even if the thrower dies in
        // a callback. No ambient message is available to nested damage events.
        internal static void ApplyThrownDamage(Entity target, Damage damage, Entity source, Zone zone, string contact)
        {
            var text = new DirectHitText(contact, showHealth: false, launched: true);
            var committed = ApplyDamageCore(target, damage, source, zone, default, directHit: text);
            if (committed.ActualDamage == 0) text.Report(0, 0, damage.Felt);
        }

        // Each learned retort responds independently to a miss. An earlier
        // response (including Rejoinder) may already have ended the exchange.
        internal static void ApplyElementalRetort(CavesOfOoo.Skills.SkillEventContext ctx,
            CavesOfOoo.Skills.BaseSkillPart skill, string element, int amount)
        {
            var source = ctx?.Defender;
            var target = ctx?.Attacker;
            if (source == null || target == null || IsDeathHandled(source) || IsDeathHandled(target)
                || source.GetStatValue("Hitpoints", 0) <= 0 || target.GetStatValue("Hitpoints", 0) <= 0)
                return;

            // Take the same snapshot as a normal strike, before lethal damage
            // removes the target or a reaction changes what the traveler sees.
            var view = new MessageLog.CombatView(source, target, ctx.Zone);
            string subject = null;
            if (!view.HiddenTarget)
            {
                if (view.HiddenSource) subject = "Something";
                else
                {
                    string owner = source.HasTag("Player") ? "Your" : view.Source + "'s";
                    subject = owner + " " + skill.DisplayName;
                }
            }

            var damage = new Damage(amount);
            damage.AddAttribute(element);
            using (var capture = new SpellFxCapture(skill.Name, ctx.Zone, source, blocking: false))
            {
                string contact = subject == null ? null : $"{subject} hits {view.Target}";
                var text = new DirectHitText(contact, showHealth: false, launched: true);
                var result = ApplyDamageCore(target, damage, source, ctx.Zone, default, directHit: text);
                if (result.ActualDamage == 0 && subject != null && !IsDeathHandled(target))
                    damage.Felt.Tell($"{subject} deals no damage to {view.Target}.");
                else if (result.ActualDamage == 0) damage.Felt.Tell(null);
                capture.Commit();
            }
        }

        private readonly struct DirectHitText
        {
            private readonly string _contact;
            private readonly bool _showHealth;
            public readonly bool Launched;

            public DirectHitText(string contact, bool showHealth, bool launched = false)
            {
                _contact = contact;
                _showHealth = showHealth;
                Launched = launched;
            }

            public void Report(int amount, int remaining, ElementAside felt = default)
            {
                if (_contact == null) { felt.Tell(null); return; }
                string health = _showHealth && remaining > 0 ? $" ({remaining} HP remaining)" : "";
                felt.Tell($"{_contact} for {amount} damage!{health}");
            }
        }

        private static (int ActualDamage, bool Killed) ApplyDamageCore(Entity target, Damage damage, Entity source,
            Zone zone, WorldAudioCombatAttempt audioAttempt, string periodicCause = null,
            DirectHitText? directHit = null, DamageLossText lossText = default, string historyCause = null)
        {
            using (PerformanceMarkers.Combat.ApplyDamage.Auto())
            {
                if (target == null || damage == null) return default;
                damage.Felt = default;
                using var observation = !target.HasTag("Player") && source?.HasTag("Player") != true
                    && MessageLog.AwayFromPlayer(zone) ? MessageLog.WithoutObserver() : null;
                if(damage.Provenance.IsEmpty && !MeleeStrikeScope.Current.IsEmpty)
                    damage.Provenance=MeleeStrikeScope.Current.Child(MeleeStrikeOrigin.BonusDamage);
                if (DebugInvincibility.Blocks(target, "damage", source)) return default;

                if (damage.Amount <= 0)
                {
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D3.
                    if (Diag.IsChannelEnabled("damage"))
                    {
                        Diag.Record(
                            category: "damage",
                            kind: "ApplyDamageRejected",
                            actor: source,
                            target: target,
                            payload: new { reason = "zero_or_negative_amount", amount = damage.Amount });
                    }
                    return default;
                }

                // Two guards rolled into one: targets without a Hitpoints
                // stat aren't damageable creatures (statues, props), and
                // targets whose Hitpoints stat is already ≤ 0 are already
                // dead — re-running the damage flow on them would re-fire
                // HandleDeath, which is NOT idempotent. Caught by the
                // adversarial cold-eye pass:
                //   ApplyDamage_NoHitpointsStat_DoesNotCrashOrKill
                //   ApplyDamage_OnAlreadyDeadTarget_DoesNotReFireDeath
                //
                // The double-HandleDeath consequences are concrete and
                // exploitable: duplicate XP award, duplicate equipment +
                // inventory drops (item duplication), duplicate Died event
                // → potential double corpse spawn, duplicate "killed"
                // message, duplicate witness broadcast. Worse than M6
                // CR-01 because it isn't gated on co-location — any
                // second damage call on a dying target trips it.
                var hpStat = target.GetStat("Hitpoints");
                if (hpStat == null || hpStat.BaseValue <= 0)
                {
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D3.
                    if (Diag.IsChannelEnabled("damage"))
                    {
                        Diag.Record(
                            category: "damage",
                            kind: "ApplyDamageRejected",
                            actor: source,
                            target: target,
                            payload: new { reason = hpStat == null ? "no_hitpoints_stat" : "already_dead" });
                    }
                    return default;
                }
                // Capture pre-decrement HP so the floating number we emit
                // post-decrement uses the real player-visible delta (clamped
                // at hpBefore so a 10-damage attack on a 3-HP target shows "3"
                // rather than "10"). This also serves DamageDealt-event
                // listeners that may need pre-decrement HP.
                bool witnessed = CombatHistory.Seen(target);
                using var history = witnessed && !CombatHistory.Active
                    ? CombatHistory.Begin(CombatHistory.Name(target, source) + "  /  " + (periodicCause ?? historyCause ?? "Impact"), target) : null;
                int hpBefore = hpStat.BaseValue;
                SpellFxCapture.Target(zone, target);

                // Phase F: BeforeTakeDamage event — fires BEFORE resistance.
                // Listeners can mutate damage (e.g., add/remove attributes,
                // reduce Amount) or VETO entirely by returning false from
                // their HandleEvent. Mirrors Qud's BeforeApplyDamageEvent
                // (Physics.cs:3418), which lets Part-side listeners modify
                // or cancel incoming damage.
                //
                // Vetoed damage fires DamageFullyResisted (so observers know
                // an attack was attempted) but does NOT fire TakeDamage and
                // does not decrement HP. Mutations to damage.Amount propagate
                // — the post-event re-read covers both this hook and the
                // TakeDamage event below.
                int amountBeforeMutation = damage.Amount;
                var beforeTakeDamage = GameEvent.New("BeforeTakeDamage");
                beforeTakeDamage.SetParameter("Target", (object)target);
                beforeTakeDamage.SetParameter("Source", (object)source);
                beforeTakeDamage.SetParameter("Damage", (object)damage);
                bool damageProceeded = target.FireEventAndRelease(beforeTakeDamage);

                // PreDamageMutation diag — surfaces the net delta from
                // BeforeTakeDamage event listeners (Stoneskin, etc.).
                // Fires whenever the Amount changed during the event
                // OR the event was vetoed. Lets observability answer
                // "did Stoneskin reduce this hit by N?" without grep.
                if (Diag.IsChannelEnabled("damage") &&
                    (amountBeforeMutation != damage.Amount || !damageProceeded))
                {
                    Diag.Record(
                        category: "damage",
                        kind: "PreDamageMutation",
                        target: target,
                        payload: new
                        {
                            amountBefore = amountBeforeMutation,
                            amountAfter = damage.Amount,
                            delta = damage.Amount - amountBeforeMutation,
                            vetoed = !damageProceeded
                        });
                }

                if (!damageProceeded)
                {
                    // Veto — surface as fully-resisted so observers see the attempt.
                    //
                    // Contract for the Damage object on a vetoed DamageFullyResisted:
                    //   • Amount is left unchanged (the value the attack WOULD have
                    //     dealt before resistance, with any pre-veto listener
                    //     mutations applied). Listeners that want to know "how
                    //     much was blocked" can read damage.Amount.
                    //   • Attributes reflect any pre-veto listener mutations.
                    //
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D2. A single
                    // kind answers "was this attack fully resisted" — the
                    // `reason` field distinguishes this veto case from the
                    // resistance-zeroed case below, without requiring a
                    // CauseTraceId correlation across two different records.
                    if (Diag.IsChannelEnabled("damage"))
                    {
                        Diag.Record(
                            category: "damage",
                            kind: "DamageFullyResisted",
                            actor: source,
                            target: target,
                            payload: new { reason = "vetoed", amount = damage.Amount });
                    }
                    var fullyResistedVeto = GameEvent.New("DamageFullyResisted");
                    fullyResistedVeto.SetParameter("Target", (object)target);
                    fullyResistedVeto.SetParameter("Source", (object)source);
                    fullyResistedVeto.SetParameter("Damage", (object)damage);
                    SpellFxCapture.RecordDamage(zone, target, 0, resisted: true);
                    target.FireEventAndRelease(fullyResistedVeto);
                    if (witnessed) CombatHistory.Add(CombatChange.Block, "Damage blocked", CombatHistory.Name(target, source));
                    AsciiFxBus.EmitEventText(zone,target,"Blocked","&Y");
                    return default;
                }

                // Phase E: apply elemental resistances based on damage attributes.
                // Mirrors XRL.World.Parts.Physics.cs:3351-3417. Damage with the
                // "IgnoreResist" attribute bypasses all resistance entirely.
                int amountBeforeResistance = damage.Amount;
                ElementBite bite = damage.HasAttribute("IgnoreResist") ? default : ApplyResistances(target, damage);
                if (witnessed && amountBeforeResistance != damage.Amount)
                    CombatHistory.Add(CombatChange.Resistance,
                        (damage.Amount == 0 ? "Resisted" : damage.Amount < amountBeforeResistance ? "Reduced" : "Amplified")
                        + " " + (bite.Stat ?? "").Replace("Resistance", "").ToLowerInvariant()
                        + " damage  " + amountBeforeResistance + " > " + damage.Amount,
                        CombatHistory.Name(target, source), amountBeforeResistance, damage.Amount);

                if (damage.Amount <= 0)
                {
                    // Resistance fully absorbed. Surface a "fully resisted" event so
                    // listeners (UI, AI retaliation, achievements) still see the attack
                    // attempt even though no HP was lost. (Self-review Finding 4.)
                    // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D2.
                    if (Diag.IsChannelEnabled("damage"))
                    {
                        Diag.Record(
                            category: "damage",
                            kind: "DamageFullyResisted",
                            actor: source,
                            target: target,
                            payload: new { reason = "resisted_to_zero", amountBeforeResistance = amountBeforeResistance });
                    }
                    var fullyResisted = GameEvent.New("DamageFullyResisted");
                    fullyResisted.SetParameter("Target", (object)target);
                    fullyResisted.SetParameter("Source", (object)source);
                    fullyResisted.SetParameter("Damage", (object)damage);
                    SpellFxCapture.RecordDamage(zone, target, 0, resisted: true);
                    target.FireEventAndRelease(fullyResisted);
                    // BeforeTakeDamage can already have zeroed the amount;
                    // only a positive input reduced by resistance earns that label.
                    AsciiFxBus.EmitEventText(zone,target,amountBeforeResistance>0?"Resisted":"Blocked",
                        amountBeforeResistance>0?"&C":"&Y");
                    damage.Felt = Feel(target, source, zone, bite, slow: periodicCause != null);
                    // A strike or a spell still has its own line to write, and tells this with it.
                    if (!directHit.HasValue && !damage.HasOwnLine) lossText.ReportNothing(bite, damage.Felt);
                    return default;
                }

                // Phase C/E: fire TakeDamage with the typed Damage object BEFORE
                // capturing amount, so listeners can mutate damage.Amount in-flight
                // (e.g., a "StoneSkin" effect that subtracts 2 from incoming damage).
                // The captured amount is read AFTER the event so listener mutations
                // propagate to the HP decrement. (Self-review Finding 1.)
                // (Listeners read damage.Amount via the Damage object directly,
                // not via event parameters, so the event itself can be released
                // immediately after firing.)
                var sleepBeforeHit = target.GetEffect<AsleepByGasEffect>();
                var takeDamage = GameEvent.New("TakeDamage");
                takeDamage.SetParameter("Target", (object)target);
                takeDamage.SetParameter("Source", (object)source);
                takeDamage.SetParameter("Amount", damage.Amount);
                takeDamage.SetParameter("Damage", (object)damage);
                target.FireEventAndRelease(takeDamage);

                // Re-read damage.Amount after listeners — it may have been mutated.
                // Clamp at 0 so over-mutation can't heal the target.
                int amount = Math.Max(0, damage.Amount);
                if (amount <= 0)
                {
                    if (witnessed) CombatHistory.Add(CombatChange.Block, "Damage blocked", CombatHistory.Name(target, source));
                    AsciiFxBus.EmitEventText(zone,target,"Blocked","&Y");
                    return default;
                }

                // Floor at hpStat.Min. .Value already clamps to [Min, Max] for
                // every existing "is it dead" read, so this doesn't change
                // shipped behavior today -- but any FUTURE code reading
                // .BaseValue directly (already true of several call sites,
                // e.g. LifestealPart.cs) would otherwise see a deeply
                // negative number on an overkill hit instead of a floored
                // one. Docs/COMBAT-SYSTEM-AUDIT-2026-07.md.
                int audioHpBeforeCommit = hpStat.BaseValue;
                hpStat.BaseValue = Math.Max(hpStat.Min, hpStat.BaseValue - amount);
                var committed = (ActualDamage: Math.Max(0, audioHpBeforeCommit - hpStat.BaseValue), Killed: hpStat.BaseValue <= 0);
                if (witnessed) CombatHistory.Lost(target, source, audioHpBeforeCommit, hpStat.BaseValue, historyCause ?? periodicCause, amount);
                // Report the clamped loss before waking, reactions, death or drops
                // can change the story. A pre-commit reflection may have killed the source.
                if (committed.ActualDamage > 0)
                {
                    var felt = Feel(target, source, zone, bite, slow: periodicCause != null);
                    if (damage.HasOwnLine) damage.Felt = felt;
                    else if (!directHit.HasValue)
                        lossText.Report(committed.ActualDamage, target, felt);
                    else if (directHit.Value.Launched || (source != null && !IsDeathHandled(source) && source.GetStatValue("Hitpoints", 0) > 0))
                        directHit.Value.Report(committed.ActualDamage, target.GetStatValue("Hitpoints", 0), felt);
                    else felt.Tell(null);
                }
                if (!committed.Killed && committed.ActualDamage > 0)
                    sleepBeforeHit?.WakeAfterDamage(target);
                WorldAudioCombat.Impact(audioAttempt, committed.ActualDamage);
                if (hpStat.BaseValue < hpBefore)
                {
                    target.GetPart<BrainPart>()?.BreakDamageSensitivePeace();
                    CompanionCombat.AfterHostileDamage(target, source, zone);
                }
                SpellFxCapture.RecordDamage(zone, target, Math.Max(0, hpBefore - hpStat.BaseValue),
                    resisted: damage.Amount < amountBeforeResistance);

                Stat hpAlias = target.GetStat("HP");
                if (hpAlias != null && !ReferenceEquals(hpAlias, hpStat))
                    hpAlias.BaseValue = Math.Max(hpAlias.Min, hpAlias.BaseValue - amount);

                EntityVisualHooks.EmitDamage(
                    target,
                    source,
                    zone,
                    Math.Min(amount, hpBefore),
                    hpStat.BaseValue <= 0);

                // D2.2 diag hook (Docs/D2-HOOKS-PLAN.md §4 D2.2).
                // Records damage AFTER it lands. Broader than the
                // DamageDealt event below — that event only fires when
                // source != null, but environmental damage (traps,
                // status DoT) also writes to the diag buffer. Payload
                // captures post-damage HP and the lethal flag for
                // turn-by-turn combat reconstruction.
                if (Diag.IsChannelEnabled("damage"))
                {
                    Diag.Record(
                        category: "damage",
                        kind: "DamageDealt",
                        actor: source,
                        target: target,
                        payload: new
                        {
                            amount = amount,
                            committed.ActualDamage,
                            hpAfter = hpStat.BaseValue,
                            lethal = hpStat.BaseValue <= 0,
                            attributes = damage.Attributes
                        });
                }

                // Docs/THROWN-MUTATION-COMBAT-PLAN.md SM5b/D13. Generic
                // retaliation hook — BrainPart.SetPersonallyHostile previously
                // had exactly one live call site (InputHandler's pre-swing
                // melee call, firing even on a miss), so thrown-weapon and
                // mutation damage never provoked hostility. This fires at
                // damage-landed time instead — complementary to, not a
                // replacement for, InputHandler's existing call, since
                // SetPersonallyHostile/HashSet.Add is idempotent.
                // V1-scoped to player-sourced damage only (mirrors today's
                // only live trigger); NPC-on-NPC incidental damage is
                // deliberately not covered yet.
                if (source != null && source != target && source.HasTag("Player"))
                {
                    target.GetPart<BrainPart>()?.SetPersonallyHostile(source);
                }

                // Notify the attacker that damage was dealt (for on-hit effects like poison)
                if (source != null)
                {
                    var damageDealt = GameEvent.New("DamageDealt");
                    damageDealt.SetParameter("Attacker", (object)source);
                    damageDealt.SetParameter("Defender", (object)target);
                    damageDealt.SetParameter("Amount", amount);
                    damageDealt.SetParameter("Damage", (object)damage); // Phase C
                    source.FireEventAndRelease(damageDealt);
                }

                // Floating damage number — emit at the target's cell so EVERY
                // damage path (melee swings, traps, effect ticks, mutations,
                // future content) produces consistent visual feedback. Uses
                // min(amount, hpBefore) so over-kill damage shows the actual
                // HP delta the player observes on the HUD. Centralizing this
                // here removes the duplicate emit that used to live in
                // PerformSingleAttack — every ApplyDamage call now emits once,
                // including the prior trap-damage path which silently dropped
                // numbers (PressurePlate / TripWire / SpikeTrap / FireTrap /
                // BearTrap, plus per-turn DOT ticks from BleedingEffect /
                // BurningEffect / etc.).
                if (zone != null)
                {
                    int displayedAmount = Math.Min(amount, hpBefore);
                    if (displayedAmount > 0)
                    {
                        AsciiFxBus.EmitFloatingNumber(zone, target, displayedAmount, "&R",
                            allowOriginOnly: hpStat.BaseValue <= 0);
                    }
                }

                if (hpStat.BaseValue <= 0)
                {
                    HandleDeath(target, source, zone,
                        announce: periodicCause == null || MessageLog.CanObserve(target),
                        periodicCause: periodicCause);
                }
                else if (zone != null)
                {
                    // Mark the target's cell dirty so on-hit visual effects
                    // (damage flash, color change from new status effect,
                    // etc.) render this frame without forcing a full redraw.
                    var targetCell = zone.GetEntityCell(target);
                    if (targetCell != null)
                        ZoneRenderHooks.MarkCellDirty(targetCell, "Combat.Damage");
                }
                return committed;
            }
        }

        /// <summary>
        /// Backward-compatible int overload. Wraps <paramref name="amount"/> in
        /// a <see cref="Damage"/> with no attributes and forwards to the typed
        /// overload. Existing call sites (status effects, mutations, traps, etc.)
        /// continue to work; new code should use the typed overload directly so
        /// damage attributes propagate.
        /// </summary>
        public static void ApplyDamage(Entity target, int amount, Entity source, Zone zone)
        {
            ApplyDamage(target, new Damage(amount), source, zone);
        }

        /// <summary>
        /// Canonical "deal N damage of type X" API. Wraps the amount in a
        /// <see cref="Damage"/> with the specified element attribute set,
        /// then forwards to the typed overload — so
        /// <see cref="ApplyResistances"/> sees the right
        /// HeatResistance / ColdResistance / ElectricResistance /
        /// AcidResistance stat and applies it correctly.
        ///
        /// <para>Added in WSP7.4 as the migration target for spell-side,
        /// effect-tick, and material-reaction damage that previously
        /// went through the int-overload (no attributes) and silently
        /// bypassed the resistance pipeline. Use this overload for any
        /// damage that "feels" elemental — fire spells, cold spells,
        /// electric DoT ticks, acid-effect ticks, fire+ice reactions,
        /// etc. Pass an empty string for non-elemental damage (effect-
        /// tick from Bleeding / Poisoned, internal damage from material
        /// shatter — these have no matching resistance system in CoO so
        /// the int-overload is the right choice).</para>
        ///
        /// <para>Mirrors the convention of the existing single-element
        /// resistance lookup in <see cref="ApplyResistances"/> (line
        /// 793): "Heat" / "Cold" / "Electric" / "Acid" map to the
        /// matching <c>DamageAttributeFlags</c> bit via
        /// <see cref="Damage.AddAttribute"/>'s alias-aware handling
        /// (Damage.cs:128-160). Aliases like "Fire" / "Ice" / "Freeze"
        /// / "Lightning" / "Shock" all map to the canonical flag —
        /// callers can use whichever string reads best at the call
        /// site.</para>
        /// </summary>
        public static void ApplyDamage(Entity target, int amount,
            string elementAttribute, Entity source, Zone zone)
        {
            var dmg = new Damage(amount);
            if (!string.IsNullOrEmpty(elementAttribute))
                dmg.AddAttribute(elementAttribute);
            ApplyDamage(target, dmg, source, zone);
        }

        /// <summary>
        /// Apply elemental resistances to a damage instance based on the target's
        /// resistance stats and the damage's type attributes. Mirrors
        /// <c>XRL.World.Parts.Physics</c>'s resistance loop (lines 3351-3417).
        ///
        /// For each elemental type (Acid/Heat/Cold/Electric):
        ///   • Positive resistance: damage *= (100 − resist) / 100, min 1 if not ≥100%
        ///   • Negative resistance: damage *= (1 + |resist|/100) — vulnerability
        ///   • 100% resistance fully absorbs (damage = 0)
        ///
        /// If a damage instance carries multiple type attributes (e.g., Cold AND Fire),
        /// each applicable resistance fires in sequence. The order is fixed (Acid →
        /// Heat → Cold → Electric) to match Qud's source.
        /// </summary>
        /// <summary>What the element in this hit adds to the telling. The first time the player sees it, a line of its own; after that a few words behind the hit, except for damage that
        /// comes back every turn. Nothing when whoever did it is out of sight: their line does not say what it was either.</summary>
        private static ElementAside Feel(Entity target, Entity source, Zone zone, ElementBite bite, bool slow)
        {
            if (bite.Stat == null || (!slow && source != null && new MessageLog.CombatView(source, target, zone).HiddenSource)) return default;
            CreatureLesson noticed = CreatureLessons.Learn(target, zone, bite);
            return noticed != null ? new ElementAside(null, noticed) : slow ? default : new ElementAside(" " + CreatureLessons.Sentence(bite), null);
        }

        /// <returns>How the element took, for the hit's own line and for what the player learns from it.</returns>
        private static ElementBite ApplyResistances(Entity target, Damage damage)
        {
            ElementBite bite = default;
            if (damage.IsAcidDamage())     bite = bite.Or(ApplyResistanceFor(target, damage, "AcidResistance"));
            if (damage.IsHeatDamage())     bite = bite.Or(ApplyResistanceFor(target, damage, "HeatResistance"));
            if (damage.IsColdDamage())     bite = bite.Or(ApplyResistanceFor(target, damage, "ColdResistance"));
            if (damage.IsElectricDamage()) bite = bite.Or(ApplyResistanceFor(target, damage, "ElectricResistance", -MaterialTraits.ShockPenalty(target)));
            return bite;
        }

        /// <summary>
        /// Apply a single resistance stat to a damage instance using Qud's formula.
        /// <paramref name="worn"/> is what the wearer's gear adds or takes away for being made of what it is made of.
        /// </summary>
        /// <returns>Empty when the amount came out the same: there was nothing to feel.</returns>
        private static ElementBite ApplyResistanceFor(Entity target, Damage damage, string resistanceStatName, int worn = 0)
        {
            if (damage.Amount <= 0) return default;
            int resist = target.GetStatValue(resistanceStatName, 0) + worn;
            if (resist == 0) return default;

            int amountBefore = damage.Amount;
            if (resist > 0)
            {
                // Positive resistance reduces damage proportionally.
                damage.Amount = (int)(damage.Amount * (100 - resist) / 100f);
                // Min 1 unless resist is 100%+ (full immunity).
                if (resist < 100 && damage.Amount < 1)
                    damage.Amount = 1;
            }
            else
            {
                // Negative resistance = vulnerability. -50 means +50% damage.
                int more = (int)(damage.Amount * (resist / -100f));
                // Rounded, or one worn piece would never be felt in an ordinary shock.
                if (worn < 0) more = (int)System.Math.Round(damage.Amount * (resist / -100.0), System.MidpointRounding.AwayFromZero);
                damage.Amount += more;
            }

            // ResistanceApplied diag — surfaces the per-resistance
            // mutation so observability can answer "did HeatResistance
            // halve this Fire hit?" or "how much did the Glowmaw's
            // resistance steal?" Fires once per resistance stat that
            // actually changed the amount.
            if (Diag.IsChannelEnabled("damage") && amountBefore != damage.Amount)
            {
                Diag.Record(
                    category: "damage",
                    kind: "ResistanceApplied",
                    target: target,
                    payload: new
                    {
                        resistanceStat = resistanceStatName,
                        resistancePercent = resist,
                        fromWornGear = worn,
                        amountBefore = amountBefore,
                        amountAfter = damage.Amount,
                        delta = damage.Amount - amountBefore
                    });
            }
            return amountBefore == damage.Amount ? default : new ElementBite(resistanceStatName, resist);
        }

        /// <summary>
        /// Sentinel tag marking an entity's death lifecycle as already
        /// processed. Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM6/A4 --
        /// re-entrancy guard mirroring ApplyDamage's already-dead guard.
        /// Body.Dismember can invoke HandleDeath a SECOND time on the same
        /// target: an on-hit item enhancement (EnhancementPaleSalt/
        /// EnhancementChoirIron's bonus damage, dispatched earlier in the
        /// same attack's on-hit block) can independently kill the defender;
        /// PerformSingleAttack's stale hpAfter>0 gate then still reaches
        /// CheckCombatDismemberment, whose chance roll can hit a Mortal part
        /// and unconditionally re-invoke HandleDeath via Body.Dismember --
        /// duplicate XP award, duplicate loot drop, duplicate Died event,
        /// duplicate witness broadcast. No resurrection mechanic exists in
        /// this codebase, so a permanent per-entity marker is safe.
        /// </summary>
        private const string DEATH_HANDLED_TAG = "_DeathHandled";

        /// <summary>
        /// True once death has committed, including while its callbacks are running.
        /// Stat modifiers can leave computed HP positive; they do not undo death.
        /// </summary>
        public static bool IsDeathHandled(Entity entity)
            => entity != null && entity.HasTag(DEATH_HANDLED_TAG);

        /// <summary>
        /// Handle entity death: drop loot, fire Died event, remove from zone.
        /// Mirrors Qud's BeforeDeathRemovalEvent: equipment and inventory drop
        /// to the ground before the entity is removed.
        /// </summary>
        public static void HandleDeath(Entity target, Entity killer, Zone zone)
            => HandleDeath(target, killer, zone, announce: true);

        internal static void HandleDeath(Entity target, Entity killer, Zone zone, bool announce,
            string periodicCause = null, string fatalInjury = null)
        {
            if (DebugInvincibility.Blocks(target, "death", killer)) return;
            if (IsDeathHandled(target)) return;
            using var observation = !target.HasTag("Player") && killer?.HasTag("Player") != true
                && MessageLog.AwayFromPlayer(zone) ? MessageLog.WithoutObserver() : null;
            bool witnessedDeath = CombatHistory.Seen(target);
            using var deathRecord = witnessedDeath && !CombatHistory.Active
                ? CombatHistory.Begin(CombatHistory.Name(target, killer) + "  /  Death") : null;
            if (witnessedDeath)
            {
                string by = CombatHistory.Seen(killer) && killer != target ? CombatHistory.Name(killer, target) : "";
                string cause = fatalInjury ?? periodicCause ?? by;
                CombatHistory.Add(CombatChange.Death, cause, CombatHistory.Name(target, killer));
                if (by.Length > 0 && cause != by) CombatHistory.Add(CombatChange.Detail, by, "Source");
            }
            target.Tags[DEATH_HANDLED_TAG] = "";
            var hp = target.GetStat("Hitpoints");
            if (hp != null)
                hp.BaseValue = Math.Min(hp.BaseValue, 0);

            Inventory.InventoryTransaction.BeforeWorkerLoss(target);
            KitchenBatchPart.BeforeOwnerInvalidated(target, zone);

            var deathView = new MessageLog.CombatView(killer, target, zone);
            if (announce && !deathView.WithholdResult)
            {
                // A delayed hit can outlive or outdistance its source. Keep the
                // actual killer for credit and events even when only the cause is known.
                bool nameSource = periodicCause == null || (killer != target && MessageLog.CanObserve(killer)
                    && killer.SpatialZone == target.SpatialZone && (zone == null || killer.SpatialZone == zone));
                string killerName = nameSource ? deathView.Source : periodicCause;
                MessageLog.Add($"{deathView.Target} is killed by {killerName}!");
            }

            // Award XP: the player as killer, or as leader of the killer's party
            // (Qud parity — a companion's kill pays its leader). AwardKillXP decides.
            if (killer != null)
                LevelingSystem.AwardKillXP(killer, target, zone);

            // Drop equipment from body parts.
            // LOOT OVERHAUL SM2 — Qud-parity guards. Qud gates the same
            // spill on `NoDropOnDeath` + `IsTemporary` (Body.cs:3163,
            // Inventory.cs:2634 in the decompile); CoO had NEITHER. It was
            // harmless while no creature owned anything — the moment
            // LoadoutPart shipped, a summoned or conjured creature would
            // have become an infinite gear fountain.
            bool suppressDrops = target.HasTag("NoDropOnDeath")
                || target.HasTag("Temporary");
            if (zone != null && !suppressDrops)
            {
                var body = target.GetPart<Body>();
                if (body != null)
                    body.DropAllEquipment(zone);

                // Drop carried inventory
                var inventory = target.GetPart<InventoryPart>();
                if (inventory != null)
                    DropInventoryOnDeath(target, inventory, zone);

                // LOOT OVERHAUL SM3 — the second half of the ask:
                // "random other loot calculated from a loot algorithm."
                // Rolls one (class x tier) table and scatters it beside
                // the creature's own gear. Feeds the crafting supply
                // line, which had no world source at all.
                LootDropSystem.RollDeathLoot(target, killer, zone);
            }

            // Death splatter FX (before entity removal so position is still valid)
            DeathSplatterFx.Emit(target, killer, zone);

            var died = GameEvent.New("Died");
            died.SetParameter("Target", (object)target);
            died.SetParameter("Killer", (object)killer);
            // Zone is threaded through so handlers that spawn entities at the
            // death cell (M5: CorpsePart) don't need to couple to BrainPart to
            // resolve the zone. Non-spawner handlers (StatusEffectsPart,
            // GivesRepPart) ignore the extra parameter.
            died.SetParameter("Zone", (object)zone);
            target.FireEventAndRelease(died);

            // P5: a mass death is one of Urqu's catastrophic conditions.
            UrquPressure.OnDeath(target, zone);

            // M2.3: broadcast the death to nearby Passive NPCs so they can
            // visibly react (wander-pace for 20 turns). Fires AFTER the Died
            // event so any handlers that mutate the zone have already run,
            // and BEFORE RemoveEntity so the death cell is still resolvable
            // via GetEntityCell(target).
            if (zone != null)
                BroadcastDeathWitnessed(target, killer, zone, WitnessRadius);

            // Capture the death cell BEFORE RemoveEntity so the renderer can
            // be told to repaint it (corpse/blood splatter glyph, or simply
            // "entity gone, show what's underneath"). Player death triggers
            // a full redraw — the death screen UI may stomp arbitrary cells.
            int? deathX = null, deathY = null;
            if (zone != null)
            {
                var deathCell = zone.GetEntityCell(target);
                if (deathCell != null)
                {
                    deathX = deathCell.X;
                    deathY = deathCell.Y;
                }
            }

            // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D4. HandleDeath's
            // whole kill lifecycle (XP award, loot drop, Died event, witness
            // broadcast) was previously silent — the only external signal was
            // DamageDealt.lethal=true, which tells you HP hit 0, not what
            // happened after.
            if (Diag.IsChannelEnabled("damage"))
            {
                Diag.Record(
                    category: "damage",
                    kind: "DeathHandled",
                    actor: killer,
                    target: target,
                    payload: new
                    {
                        killerIsPlayer = killer != null && killer.HasTag("Player"),
                        hadBody = target.GetPart<Body>() != null,
                        hadInventory = target.GetPart<InventoryPart>() != null,
                        deathX = deathX,
                        deathY = deathY
                    });
            }

            if (deathX.HasValue && deathY.HasValue)
                EntityVisualHooks.EmitDeath(target, killer, zone, deathX.Value, deathY.Value);

            if (zone != null)
                zone.RemoveEntity(target);

            // De-list the dead entity from the turn queue so it doesn't
            // get scheduled for another turn. Without this, dead actors
            // cycle through the turn loop with hp=0 (visible in the diag
            // stream as turn/Begin records on hp:0 entities — the May
            // 2026 live-run review surfaced this as Finding 3). The
            // subsequent BeginTakeAction event is wasted work and the
            // diag emission is noise.
            //
            // TurnManager.Active is null in tests + boot, so the ?.
            // guard makes this safe pre-game and in synthetic fixtures
            // that never set up a TurnManager. The instance method is
            // idempotent (no-op if entity isn't in the queue) so calling
            // it on entities that were never registered is fine.
            TurnManager.Active?.RemoveEntity(target);

            if (target != null && target.HasTag("Player"))
                ZoneRenderHooks.MarkFullDirty("Death.Player");
            else if (deathX.HasValue && deathY.HasValue)
                ZoneRenderHooks.MarkCellDirty(deathX.Value, deathY.Value, "Death");
        }

        private static void FaceToward(Entity attacker, Entity defender, Zone zone)
        {
            if (attacker == null || defender == null || zone == null) return;
            Cell source = zone.GetEntityCell(attacker);
            Cell target = zone.GetEntityCell(defender);
            RenderPart render = attacker.GetPart<RenderPart>();
            if (source == null || target == null || render == null) return;

            int dx = target.X - source.X;
            int dy = target.Y - source.Y;
            if (Math.Abs(dx) >= Math.Abs(dy) && dx != 0)
                render.VisualFacing = dx < 0 ? EntityVisualFacing.West : EntityVisualFacing.East;
            else if (dy != 0)
                render.VisualFacing = dy < 0 ? EntityVisualFacing.North : EntityVisualFacing.South;
        }

        /// <summary>Chebyshev radius for death-witness broadcast (M2.3).</summary>
        private const int WitnessRadius = 8;

        /// <summary>
        /// Apply a <see cref="WitnessedEffect"/> to every Passive, Creature-tagged
        /// entity in the zone that is within <paramref name="radius"/> Chebyshev
        /// cells of the death location AND has line-of-sight to it.
        /// Consumes M1.2's <see cref="BrainPart.Passive"/> flag as the filter.
        /// </summary>
        private static void BroadcastDeathWitnessed(Entity deceased, Entity killer, Zone zone, int radius)
        {
            if (zone == null || deceased == null) return;
            var deathCell = zone.GetEntityCell(deceased);
            if (deathCell == null) return;

            // Snapshot via GetAllEntities (already allocates) — do NOT iterate
            // GetReadOnlyEntities() directly because ApplyEffect below can run
            // side-effect chains that mutate _entityCells, invalidating the
            // live Dictionary.KeyCollection enumerator.
            var all = zone.GetAllEntities();
            for (int i = 0; i < all.Count; i++)
            {
                var witness = all[i];
                if (witness == deceased) continue;
                if (witness == killer) continue;                 // null killer (env death) is fine here
                if (!witness.HasTag("Creature")) continue;

                var brain = witness.GetPart<BrainPart>();
                if (brain == null || !brain.Passive) continue;   // only Passive NPCs witness

                var wCell = zone.GetEntityCell(witness);
                if (wCell == null) continue;

                int dist = AIHelpers.ChebyshevDistance(deathCell.X, deathCell.Y, wCell.X, wCell.Y);
                if (dist > radius) continue;

                // HasLineOfSight is symmetric (Bresenham on IsSolid cells).
                // Witness → death cell is the semantically natural order.
                if (!AIHelpers.HasLineOfSight(zone, wCell.X, wCell.Y, deathCell.X, deathCell.Y))
                    continue;

                witness.ApplyEffect(new WitnessedEffect(duration: 20) { Saw = deceased.GetDisplayName() });
            }
        }

        /// <summary>
        /// Drop all carried and equipped inventory items to the ground.
        /// Handles both body-part-aware and legacy equip modes.
        /// </summary>
        private static void DropInventoryOnDeath(Entity target, InventoryPart inventory, Zone zone)
        {
            var pos = zone.GetEntityPosition(target);
            if (pos.x < 0 || pos.y < 0) return;

            // Drop any remaining equipped items (legacy equip mode, or items
            // not on body parts). Body.DropAllEquipment already handles body-part items.
            var equipped = inventory.GetAllEquipped();
            for (int i = 0; i < equipped.Count; i++)
            {
                var item = equipped[i];
                var physics = item.GetPart<PhysicsPart>();
                if (physics != null)
                {
                    physics.Equipped = null;
                    physics.InInventory = null;
                }
                zone.AddEntity(item, pos.x, pos.y, zone.LevelOf(target));
            }
            inventory.EquippedItems.Clear();

            // Drop carried items
            var items = new List<Entity>(inventory.Objects);
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                inventory.RemoveObject(item);
                zone.AddEntity(item, pos.x, pos.y, zone.LevelOf(target));
            }
        }

        // --- Body Part Targeting ---

        /// <summary>
        /// Damage must exceed this fraction of max HP to have any dismemberment chance.
        /// </summary>
        public const float DISMEMBER_DAMAGE_THRESHOLD = 0.25f;

        /// <summary>
        /// Base percentage chance for dismemberment when threshold is met.
        /// </summary>
        public const int DISMEMBER_BASE_CHANCE = 5;

        // Keep the selected part for armor and reactions. The log describes the
        // physical contact without inspecting the item occupying a shared slot.
        private static string DescribeHitLocation(Body body, BodyPart part)
        {
            if (part == null) return "";
            // A legacy equipment slot can drive a natural weapon or armor roll without
            // representing a limb the creature actually has. Keep the roll unchanged.
            string detail = body?.ParentEntity?.GetTag("HitLocationDetail");
            if (detail == "BodyOnly" && part.Type != "Body") return "";
            if (detail == "HeadAndBody" && part.Type is not ("Head" or "Body" or "Back")) return "";
            if (part.Type == "Handwear" && part.Name == "handwear")
            {
                int hands = body?.CountParts("Hand") ?? 0;
                return hands == 0 ? "" : hands == 1 ? " on the hand" : " on the hands";
            }
            if (part.Type == "Feet" && part.Name == "feet")
            {
                int position = part.GetLaterality();
                int side = position & (Laterality.LEFT | Laterality.RIGHT);
                int row = position & (Laterality.FORE | Laterality.MID | Laterality.HIND);
                if ((side == Laterality.LEFT || side == Laterality.RIGHT)
                    && (row == Laterality.FORE || row == Laterality.MID || row == Laterality.HIND))
                    return $" on the {Laterality.GetAdjective(position)} foot";
            }
            return $" in the {part.GetDisplayName()}";
        }

        // Both hit rolls and equipment previews must ignore the same positions.
        internal static bool IsHitLocation(BodyPart part) => !part.Abstract && part.TargetWeight > 0;

        private static readonly List<BodyPart> _selectHitLocationScratch = new List<BodyPart>(16);

        /// <summary>
        /// Select a random body part to be hit, weighted by TargetWeight.
        /// Excludes abstract parts and parts with TargetWeight &lt;= 0.
        /// Returns null if no valid targets (fallback to global AV).
        /// </summary>
        public static BodyPart SelectHitLocation(Body body, Random rng)
        {
            _selectHitLocationScratch.Clear();
            var parts = body.GetParts(_selectHitLocationScratch);
            int totalWeight = 0;

            for (int i = 0; i < parts.Count; i++)
            {
                if (!IsHitLocation(parts[i])) continue;
                totalWeight += parts[i].TargetWeight;
            }

            if (totalWeight <= 0) return null;

            int roll = rng.Next(totalWeight);
            int cumulative = 0;

            for (int i = 0; i < parts.Count; i++)
            {
                if (!IsHitLocation(parts[i])) continue;
                cumulative += parts[i].TargetWeight;
                if (roll < cumulative)
                    return parts[i];
            }

            return null;
        }

        /// <summary>
        /// Get Armor Value for a specific body part hit.
        /// Checks armor equipped on that body part plus the entity's natural armor.
        /// </summary>
        public static int GetPartAV(Entity entity, BodyPart hitPart)
        {
            int av = 0;

            if (hitPart._Equipped != null)
            {
                var armor = hitPart._Equipped.GetPart<ArmorPart>();
                if (armor != null)
                    av += armor.AV;
            }

            // Natural armor always applies
            var naturalArmor = entity.GetPart<ArmorPart>();
            if (naturalArmor != null)
                av += naturalArmor.AV;

            return ApplyShatterArmorReduction(entity, av);
        }

        /// <summary>
        /// Check if a combat hit should sever the struck body part.
        /// Only triggers on severable appendages. Chance scales with damage.
        ///
        /// Phase H: when the chance roll passes, fires <c>CanBeDismembered</c>
        /// on the defender. Listeners can VETO by returning false from
        /// HandleEvent. Mirrors Qud's <c>CanBeDismemberedEvent</c>
        /// (`IGameSystem.cs:637`).
        ///
        /// Test-callable: kept public so unit tests can target the dismember
        /// probability path directly without going through PerformMeleeAttack.
        /// </summary>
        public static void CheckCombatDismemberment(Entity defender, Body body,
            BodyPart hitPart, int damage, Zone zone, Random rng, Entity source = null)
        {
            // Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM6/A4. An on-hit item
            // enhancement dispatched earlier in the same attack's on-hit
            // block (e.g. EnhancementPaleSalt/EnhancementChoirIron's bonus
            // damage) can independently kill the defender before this runs --
            // dismembering an already-dead target would still unequip/drop a
            // severed limb and log a nonsensical message, and (for a Mortal
            // part) re-invoke HandleDeath via Body.Dismember.
            if (IsDeathHandled(defender) || defender.GetStatValue("Hitpoints", 0) <= 0) return;

            // Source-owned capability follows a pursuing actor across zones. Never
            // veto the defender's general dismember event or alter HP/bleeding.
            if (source?.GetPart<MeleeTraumaProfilePart>()?.AllowIncidentalDismemberment == false)
            {
                EmitDismembermentDiag(defender, hitPart, "source_profile", 0f, 0f, 0, 0);
                return;
            }

            if (!hitPart.IsSeverable())
            {
                EmitDismembermentDiag(defender, hitPart, "not_severable", 0f, 0f, 0, 0);
                return;
            }

            float threshold = DISMEMBER_DAMAGE_THRESHOLD;
            if (hitPart.Mortal)
                threshold *= 2.0f;

            int maxHP = defender.GetStat("Hitpoints")?.Max ?? 1;
            float damageRatio = (float)damage / maxHP;
            if (damageRatio < threshold)
            {
                EmitDismembermentDiag(defender, hitPart, "below_threshold", damageRatio, threshold, 0, 0);
                return;
            }

            float excessRatio = damageRatio - threshold;
            int chance = DISMEMBER_BASE_CHANCE + (int)(excessRatio * 50);
            chance = Math.Min(chance, 50);

            int roll = rng.Next(100);
            if (roll >= chance)
            {
                // chance roll failed — no event, no dismember
                EmitDismembermentDiag(defender, hitPart, "roll_failed", damageRatio, threshold, chance, roll);
                return;
            }

            // Phase H: fire CanBeDismembered to give listeners a chance to veto.
            // Vetoing leaves the body part intact even though the chance roll
            // would otherwise have severed it.
            var canBeDismembered = GameEvent.New("CanBeDismembered");
            canBeDismembered.SetParameter("Defender", (object)defender);
            canBeDismembered.SetParameter("BodyPart", (object)hitPart);
            canBeDismembered.SetParameter("Damage", damage);
            if (!defender.FireEventAndRelease(canBeDismembered))
            {
                // veto — skip the actual dismemberment
                EmitDismembermentDiag(defender, hitPart, "vetoed", damageRatio, threshold, chance, roll);
                return;
            }

            // The permission callback can independently finish death. Preserve
            // that lifecycle instead of starting a new cut on its removed victim.
            if (IsDeathHandled(defender) || defender.GetStatValue("Hitpoints", 0) <= 0)
                return;

            EmitDismembermentDiag(defender, hitPart, "fired", damageRatio, threshold, chance, roll);
            body.Dismember(hitPart, zone, source);
        }

        /// <summary>
        /// Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM10/D5. Single unified
        /// diag kind for all 4 CheckCombatDismemberment outcomes (previously
        /// the single largest observability gap this project's own
        /// COMBAT-BRANCH-MAP.md had flagged) — a debugger can answer "why
        /// didn't my crit dismember that arm" with one query instead of
        /// re-deriving the threshold/chance math by hand.
        /// </summary>
        private static void EmitDismembermentDiag(Entity defender, BodyPart hitPart,
            string outcome, float damageRatio, float threshold, int chance, int roll)
        {
            if (!Diag.IsChannelEnabled("damage")) return;
            Diag.Record(
                category: "damage",
                kind: "Dismemberment",
                target: defender,
                payload: new
                {
                    bodyPart = hitPart?.GetDisplayName() ?? "(unknown)",
                    outcome = outcome,
                    damageRatio = damageRatio,
                    threshold = threshold,
                    chance = chance,
                    roll = roll,
                    fired = outcome == "fired"
                });
        }


        /// <summary>
        /// Tracks a weapon and which body part it's on for multi-weapon combat.
        /// Docs/COMBAT-AUDIT-BUGFIX-PLAN-2026-07.md SM13/E3: struct (was class)
        /// to avoid a heap allocation per weapon slot on every melee attack --
        /// short-lived, value-copied data with no identity semantics needed.
        /// </summary>
        internal struct WeaponSlot
        {
            public MeleeWeaponPart Weapon;
            public BodyPart BodyPart;
            public bool IsPrimary;
        }
    }
}
