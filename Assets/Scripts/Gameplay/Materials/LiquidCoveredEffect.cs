using System.Collections.Generic;
using System.Text;
using CavesOfOoo.Diagnostics;

namespace CavesOfOoo.Core
{
    /// <summary>
    /// LQ.4 — the on-creature liquid coating (closes plan gap (b): a
    /// creature stepping into a <see cref="LiquidPoolPart"/> cell now
    /// actually carries the liquid). Mirrors Qud's
    /// <c>XRL.World.Effects.LiquidCovered</c> reduced to CoO's phase-1
    /// single-liquid scalar model.
    ///
    /// <para><b>Divergence #1 (no parts-per-1000 mixing).</b> A second,
    /// different liquid merging via <see cref="OnStack"/> does NOT blend
    /// into a ratio. Instead the larger contact pool wins the surface id
    /// (the dominant liquid is what reacts downstream in LQ.5+); the
    /// scalar amounts add. Same-liquid re-entry just accumulates.</para>
    ///
    /// <para><b>Divergence #3 (water also keeps you wet).</b> A water
    /// coat additionally ensures a <see cref="WetEffect"/> so the
    /// pre-existing wet→electric coupling in
    /// <see cref="ElectrifiedEffect"/> — and the pinned
    /// ElectrifiedEffectDamageTests — keep working untouched. No other
    /// liquid applies WetEffect.</para>
    ///
    /// <para><b>Divergence #5 (once-on-enter + persistent dry-down).</b>
    /// The coat is applied once when the creature steps into the cell
    /// (the <c>EntityEnteredCell</c> dispatch in
    /// <see cref="LiquidPoolPart.HandleEvent"/>); standing still does not
    /// re-coat. It then dries down each end-of-turn by the liquid's
    /// Fluidity+Evaporativity (heat-accelerated, mirroring
    /// <see cref="WetEffect.OnTurnEnd"/>) and removes itself at zero.</para>
    ///
    /// <para><b>Flyweight contract (LQ.3 review finding F3).</b>
    /// <see cref="LiquidRegistry.Get"/> returns the shared mutable
    /// <see cref="LiquidDefinition"/>. This effect only ever reads
    /// scalars out of it — never holds-and-mutates.</para>
    ///
    /// <para>Fields are plain public so the effect round-trips through
    /// the reflection save path with no <c>FormatVersion</c> bump
    /// (plan §A5), and the optional-arg ctor doubles as the
    /// parameterless ctor reflection deserialization needs.</para>
    /// </summary>
    public class LiquidCoveredEffect : Effect
    {
        /// <summary>Registry id of the dominant liquid on the
        /// creature (e.g. "water", "oil", "acid").</summary>
        public string LiquidId;

        /// <summary>Optional finite-spill source ID. Mixed/unknown exposure clears credit;
        /// Effect.Owner remains the wearer and is never mistaken for the attacker.</summary>
        public string SourceActorId = "";

        /// <summary>Scalar contact amount. Drives dry-down and the
        /// downstream consequence hooks (LQ.5+). Clamped to ≥ 0.</summary>
        public int Amount;

        /// <summary>
        /// LQ.6: flat record of EXACTLY the stat deltas currently pushed
        /// onto the wearer ("StatName:delta,StatName:delta") so removal
        /// reverses precisely — even after a stronger-wins id swap
        /// (<see cref="OnStack"/>) changes <see cref="LiquidId"/>, or the
        /// shared flyweight changes. A plain <c>string</c> rather than a
        /// <c>List</c> deliberately: it round-trips through the same
        /// reflection save path that already carries
        /// <see cref="LiquidId"/> (proven LQ.4) with no
        /// <c>FormatVersion</c> bump and no <c>List</c>-round-trip risk,
        /// mirroring the <c>EquipBonuses</c> flat-string convention.
        /// Empty = nothing applied. <see cref="OnApply"/> is never re-run
        /// on load, so a non-empty value loaded from a save means the
        /// deltas are already baked into the (separately round-tripped)
        /// <c>Stat.Bonus</c> — never double-applied.
        /// </summary>
        public string AppliedModsRaw = "";

        /// <summary>
        /// LB.4 attachment-tracking flag for the lantern-beetle ichor
        /// path. True iff <see cref="OnApply"/> *added* a fresh
        /// <see cref="LightSourcePart"/> to the wearer (because the
        /// liquid def declared <c>LightRadius &gt; 0</c> AND the wearer
        /// did not already have a LightSourcePart — held lanterns are
        /// respected). <see cref="OnRemove"/> only strips the
        /// LightSourcePart when this flag is set, so a player carrying
        /// their own lantern keeps it after the coat ends. Public for
        /// reflection save round-trip (mirrors AppliedModsRaw).
        /// </summary>
        public bool AddedLightSource;
        // A different light can replace ours during play. Earlier saves carry
        // the ownership flag but do not retain a reference to the attached Part.
        [System.NonSerialized] private LightSourcePart _coatLight;

        /// <summary>
        /// LB.5 one-shot guard: true once the coat has consumed itself
        /// to anchor a killing blow (Memory-Bath). Prevents re-trigger
        /// within the same turn (e.g. two fatal hits in one round)
        /// while <c>Duration=0</c> waits for the EndTurn cleanup. Public
        /// for reflection save round-trip (mirrors AppliedModsRaw /
        /// AddedLightSource).
        /// </summary>
        public bool AnchorConsumed;

        /// <summary>
        /// LA.4 felling-counter snapshot. The HP value to write back at
        /// <c>OnTurnEnd</c> when <see cref="LiquidDefinition.HpRewindOnTurnEnd"/>
        /// is true. Set by <c>OnApply</c> and refreshed by <c>OnTurnStart</c>
        /// (so each turn snapshots independently). The sentinel <c>-1</c>
        /// means "no snapshot taken yet" — rewind early-outs. Public for
        /// reflection save round-trip (mirrors AppliedModsRaw /
        /// AddedLightSource / AnchorConsumed).
        /// </summary>
        public int RewindSnapshotHp = -1;

        /// <summary>A coat at/above this <see cref="LiquidDefinition.Conductivity"/>
        /// amplifies incoming Lightning damage, and lets a conductive
        /// NON-water coat double an <see cref="ElectrifiedEffect"/>'s
        /// charge the same way <see cref="WetEffect"/> does. 0–100 scale.</summary>
        public const int CONDUCTIVITY_AMPLIFY_THRESHOLD = 50;

        /// <summary>A coat at/above this <see cref="LiquidDefinition.Combustibility"/>
        /// amplifies incoming Fire damage (oil, pitch). 0–100 scale.</summary>
        public const int COMBUSTIBLE_AMPLIFY_THRESHOLD = 50;

        public LiquidCoveredEffect(string liquidId = "", int amount = 0)
        {
            LiquidId = liquidId ?? "";
            Amount = amount < 0 ? 0 : amount;
            Duration = DURATION_INDEFINITE;
        }

        public override int GetEffectType() => TYPE_CONTACT | TYPE_REMOVABLE;

        /// <summary>
        /// Pulled live from the liquid definition's
        /// <see cref="LiquidDefinition.Adjective"/> so a new liquid only
        /// needs a JSON row. Falls back to a generic label when the
        /// registry is uninitialized or the id is unknown.
        /// </summary>
        public override string DisplayName
        {
            get
            {
                if (LiquidRegistry.IsInitialized)
                {
                    var def = LiquidRegistry.Get(LiquidId);
                    if (def != null && !string.IsNullOrEmpty(def.Adjective))
                        return def.Adjective;
                }
                return "liquid-covered";
            }
        }

        // An inventory action can still be vetoed after the effect is installed.
        // Only that particular coat is silent until its payment commits.
        [System.NonSerialized] internal bool PendingPayment;

        // A fresh coat can evaporate every step while the same drenching lasts.
        // Only ordinary pool contact can opt out of that repeated pair of lines.
        [System.NonSerialized] internal bool QuietWaterRefresh;

        internal static bool IsDrenchedBystander(Entity target)
        {
            if (target.HasTag("Player") || target.GetEffect<WetEffect>()?.SuppressesIgnition != true
                || target.HasEffect<BurningEffect>() || target.HasEffect<ElectrifiedEffect>()) return false;
            var brain = target.GetPart<BrainPart>();
            if (brain == null) return true;
            if (brain.PartyLeader != null || brain.Target != null) return false;
            // A shaken witness can pace above a finished fight until the brain pops it.
            for (int i = 0; i < brain.GoalCount; i++)
            {
                var goal = brain.PeekGoalAt(i);
                if ((goal is KillGoal || goal is FleeGoal) && !goal.Finished()) return false;
            }
            return true;
        }

        internal string LiquidName
        {
            get
            {
                string name = LiquidRegistry.IsInitialized ? LiquidRegistry.Get(LiquidId)?.DisplayName : null;
                return string.IsNullOrWhiteSpace(name) ? "liquid" : name;
            }
        }

        internal void ReportCoating(Entity target, bool removed = false)
        {
            if (PendingPayment || target == null) return;
            if (QuietWaterRefresh && (!removed || (LastRemovalCause == CAUSE_DURATION_EXPIRED
                && IsDrenchedBystander(target)))) return;
            string subject = target.HasTag("Player") ? "You are" : target.GetDisplayName() + " is";
            string change = removed ? " no longer coated in " : " coated in ";
            string message = subject + change + LiquidName + ".";
            if (removed) ReportObservedRemoval(target, message);
            else ReportObservedOnset(target, message);
        }

        public override void OnApply(Entity target)
        {
            ReportCoating(target);
            RefreshWaterCoupling(target, QuietWaterRefresh);
            ApplyStatModifiers(target);
            ApplyLightSource(target);
            SnapshotHpForRewind(target);
        }

        public override void OnRemove(Entity target)
        {
            RemoveLightSource(target);
            ReverseStatModifiers(target);
            // Observability contract (every gate emits a record):
            // LQ.4 emits liquid/Coated on apply; this is the paired
            // terminal record so a query can confirm a coat's full
            // lifecycle (Coated → … → CoatExpired) without a grep.
            Diag.Record("liquid", "CoatExpired", target, null,
                new { liquidId = LiquidId, cause = LastRemovalCause });
            ReportCoating(target, removed: true);
        }

        /// <summary>
        /// Divergence #1: same-liquid re-entry accumulates; a
        /// different liquid with a larger contact amount takes over the
        /// surface id, and the amounts add either way. Always returns
        /// true so <see cref="StatusEffectsPart"/> never stacks a second
        /// instance (merge-not-stack — pinned by
        /// LiquidCoatingTests.ReEnterPool_Merges_NotStacks).
        /// </summary>
        public override bool OnStack(Effect incoming)
        {
            if (incoming is LiquidCoveredEffect other)
            {
                if (string.IsNullOrEmpty(SourceActorId)
                    || !string.Equals(SourceActorId, other.SourceActorId, System.StringComparison.Ordinal)) SourceActorId = "";
                QuietWaterRefresh &= other.QuietWaterRefresh;
                bool different = other.LiquidId != LiquidId;
                bool idChanges = different && other.Amount > Amount;
                bool report = different && other.Amount > 0 && !PendingPayment && !other.PendingPayment
                    && MessageLog.CanObserve(Owner);
                string prior = report ? LiquidName : null;
                if (idChanges)
                {
                    // Swap only liquid-specific modifiers. The coat itself,
                    // accumulated amount and spent death anchor stay intact.
                    RemoveLightSource(Owner);
                    ReverseStatModifiers(Owner);
                    RewindSnapshotHp = -1;
                    LiquidId = other.LiquidId;
                }
                Amount += other.Amount;
                if (idChanges)
                {
                    ApplyStatModifiers(Owner);
                    ApplyLightSource(Owner);
                    SnapshotHpForRewind(Owner);
                }
                if (report)
                {
                    string incomingName = other.LiquidName;
                    bool player = Owner.HasTag("Player");
                    string who = player ? "you" : Owner.GetDisplayName();
                    string message = idChanges
                        ? char.ToUpperInvariant(incomingName[0]) + incomingName.Substring(1)
                            + " replaces the " + prior + " coating on " + who + "."
                        : "Too little " + incomingName + ". " + (player ? "You are" : who + " is")
                            + " still coated in " + prior + ".";
                    ReportObservedOnset(Owner, message);
                }
                RefreshWaterCoupling(Owner, !different && other.QuietWaterRefresh);
                return true;
            }
            return false;
        }

        public override void OnTurnEnd(Entity target)
        {
            // LA.4: rewind FIRST, before dry-down. The lore intent is
            // "this turn didn't happen" — so the dry-down still runs
            // (a turn of liquid evaporating IS metabolic, not damage),
            // but the HP delta is undone. ApplyHpRewind is a no-op if
            // the def doesn't declare HpRewindOnTurnEnd.
            ApplyHpRewind(target);

            int dry = 1;
            if (LiquidRegistry.IsInitialized)
            {
                var def = LiquidRegistry.Get(LiquidId);
                if (def != null)
                {
                    dry = def.Fluidity + def.Evaporativity;
                    if (dry < 1) dry = 1; // never-zero so a coat always dries
                }
            }

            // Heat accelerates dry-down, mirroring WetEffect's
            // temperature coupling (WetEffect.OnTurnEnd:49-54).
            var thermal = target?.GetPart<ThermalPart>();
            if (thermal != null && thermal.Temperature > 50f)
                dry += (int)((thermal.Temperature - 50f) * 0.05f);

            Amount -= dry;
            if (Amount <= 0)
            {
                Amount = 0;
                Duration = 0; // StatusEffectsPart.HandleEndTurn cleans up
            }
        }

        /// <summary>
        /// LQ.5: a coat with a <see cref="LiquidDefinition.PerTurnDamage"/>
        /// (acid) deals that damage at the owner's turn start, attributed
        /// by Type so it routes through the matching resistance in
        /// <see cref="CombatSystem.ApplyResistances"/>. Mirrors
        /// <see cref="ElectrifiedEffect.OnTurnStart"/>'s tick shape.
        ///
        /// <para><b>FollowOnEffect deferred (⚪).</b> No shipped liquid
        /// sets it; "oil coat near fire → BurningEffect" needs
        /// reaction-system coupling (the existing untouched
        /// <c>oil_plus_fire.json</c>) that is bigger than LQ.5 — see
        /// §11 LQ.5 scope-prune.</para>
        /// </summary>
        public override void OnTurnStart(Entity target, GameEvent context)
        {
            if (target == null) return;
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null) return;

            // LA.4: re-snapshot HP at every turn start (overwrites any
            // OnApply snapshot from the same instance). The rewind that
            // fires at OnTurnEnd will then undo any damage taken DURING
            // this turn. Runs BEFORE the PerTurnDamage tick below so the
            // snapshot is the pre-tick HP — a tick that damages (acid)
            // gets rewound; a tick that heals (convalessence) does not
            // (because rewind only undoes NET damage; see ApplyHpRewind).
            SnapshotHpForRewind(target);

            if (def.PerTurnDamage == null) return;
            int amt = def.PerTurnDamage.Amount;
            if (amt == 0) return;
            if (target.GetStatValue("Hitpoints", 0) <= 0) return;

            if (amt > 0)
            {
                // Damage path (existing — acid/lava/ink/choir/bog).
                var dmg = new Damage(amt);
                if (!string.IsNullOrEmpty(def.PerTurnDamage.Type))
                    dmg.AddAttribute(def.PerTurnDamage.Type);
                var zone = context?.GetParameter<Zone>("Zone");
                var source = FiniteLiquidFilmPart.ResolveSource(zone, SourceActorId);
                ApplyPeriodicDamage(target, dmg, source, zone, kind: null, reportZero: false, coating: LiquidName);
                return;
            }

            // LB.3 heal path: signed PerTurnDamage (convalessence). The
            // Damage.Amount setter clamps ≥ 0 so we can't route through
            // ApplyDamage — heal via direct HP add, capped to Max
            // (mirrors how Stat.Bonus modifications respect Max via
            // Stat.Value's compute). Emit liquid/HealTick for symmetry
            // with the damage tick's observability.
            int heal = -amt;
            var hp = target.GetStat("Hitpoints");
            if (hp == null) return;
            int visibleBefore = hp.Value;
            int before = hp.BaseValue;
            int after = System.Math.Min(before + heal, hp.Max);
            int gained = after - before;
            hp.BaseValue = after;
            int recovered = hp.Value - visibleBefore;
            if (recovered > 0)
                Tell(target, def, $"{target.GetDisplayName()} recovers {recovered} HP from {LiquidName}.");
            Diag.Record("liquid", "HealTick", actor: target, target: null,
                payload: new { liquidId = LiquidId, requested = heal, gained,
                               hpBefore = before, hpAfter = after });
        }

        /// <summary>
        /// LQ.5: a coat changes how elemental damage lands, BEFORE
        /// resistance. Verified blocking-step-0: CombatSystem fires
        /// <c>BeforeTakeDamage</c> then re-reads <c>Damage.Amount</c>
        /// for the HP decrement (<see cref="CombatSystem"/>:751-836;
        /// dispatch <see cref="StatusEffectsPart"/>:491-497 fires this
        /// for every effect). The <c>Damage.Amount</c> setter clamps
        /// ≥ 0, so an over-dampen can never heal.
        ///
        /// <para><b>Divergence #6 (no double-amplify).</b> When an
        /// <see cref="ElectrifiedEffect"/> is present it OWNS electric
        /// amplification (doubles its own Charge on apply when
        /// wet/conductive, ticks its own Lightning damage).
        /// LiquidCovered only amplifies *direct* Lightning when no
        /// ElectrifiedEffect is on the target — prevents the 4× bug.</para>
        /// </summary>
        public override void OnBeforeTakeDamage(Entity target, GameEvent e)
        {
            if (target == null || e == null) return;
            var damage = e.GetParameter<Damage>("Damage");
            if (damage == null || damage.Amount <= 0) return;
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null) return;

            // LA.2 element immunity (veined-pulse-mycelium): a coat
            // declaring ImmuneElement nullifies (Amount→0) damage carrying
            // the matching element flag — distinct from resistance, which
            // scales. Match via Damage.Is{Element}Damage() so aliases
            // (Lightning→Electric, Fire→Heat) collapse the same way Fix-1
            // (LQ.5) established. Fires BEFORE death-anchor: an immune
            // element shouldn't burn the one-shot resurrection.
            if (!string.IsNullOrEmpty(def.ImmuneElement))
            {
                // LA-followup fix: case-insensitive compare. Content
                // authors will type "electric" / "Electric" / "ELECTRIC"
                // interchangeably; canonical PascalCase ("Electric") is
                // the convention, but a typo shouldn't silently disable
                // immunity. Mirrors the spirit of Damage attribute alias
                // collapse (Lightning→Electric) even though the Damage
                // helpers themselves are case-sensitive.
                bool immuneHit =
                    (IsElementMatch(def.ImmuneElement, "Electric") && damage.IsElectricDamage()) ||
                    (IsElementMatch(def.ImmuneElement, "Heat")     && damage.IsHeatDamage())     ||
                    (IsElementMatch(def.ImmuneElement, "Cold")     && damage.IsColdDamage())     ||
                    (IsElementMatch(def.ImmuneElement, "Acid")     && damage.IsAcidDamage());
                if (immuneHit)
                {
                    damage.Amount = 0;
                    Diag.Record("liquid", "ElementImmunity", target, null,
                        new { liquidId = LiquidId, element = def.ImmuneElement });
                    Tell(target, def, "The " + LiquidName + " on " + Whom(target) + " takes all of it, and nothing gets through.");
                    return; // hit fully consumed; no further branches
                }
            }

            // LA.6 PreventDeath (held-breath-lacquer): nullify any
            // lethal hit, permanently, with NO consumption — distinct
            // from DeathAnchorPercent (one-shot). The wearer is undying
            // for as long as the coat persists. Pairs with BlockAction
            // for the "I cannot die, but I will not strike" config.
            // Fires BEFORE the death-anchor so a coat with both wouldn't
            // burn its anchor on a hit that PreventDeath already
            // nullifies (no shipped liquid has both today; ordering
            // documented for future multi-mechanic coats).
            if (def.PreventDeath)
            {
                int hp = target.GetStatValue("Hitpoints", 0);
                if (hp > 0 && damage.Amount >= hp)
                {
                    int wouldHaveDealt = damage.Amount; // capture before zero-ing
                    damage.Amount = 0;
                    Diag.Record("liquid", "DeathPrevented", target, null,
                        new { liquidId = LiquidId,
                              wouldHaveDealt,
                              hpAtPrevention = hp });
                    Tell(target, def, "That blow would have killed " + Whom(target) + ". The " + LiquidName + " does not let it through.");
                    return; // hit fully consumed
                }
            }

            // LB.5 death-anchor: if the coat declares DeathAnchorPercent
            // and this hit is lethal, consume the coat to restore HP to
            // Max*pct/100 and fully nullify the damage. The existing
            // damage/PreDamageMutation diag fires automatically because
            // CombatSystem re-reads damage.Amount after the event
            // (verified BLOCKING-STEP-0 in LX.5). Duration=0 queues the
            // coat for EndTurn cleanup; AnchorConsumed prevents
            // re-trigger inside the same dispatch window (two fatal
            // hits one turn must NOT both anchor).
            if (def.DeathAnchorPercent > 0 && !AnchorConsumed)
            {
                int hp = target.GetStatValue("Hitpoints", 0);
                if (hp > 0 && damage.Amount >= hp)
                {
                    var hpStat = target.GetStat("Hitpoints");
                    int restored = (hpStat.Max * def.DeathAnchorPercent) / 100;
                    if (restored < hp) restored = hp; // never reduce
                    damage.Amount = 0;
                    hpStat.BaseValue = restored;
                    AnchorConsumed = true;
                    Duration = 0; // EndTurn cleanup will remove the (now-spent) coat
                    Diag.Record("liquid", "DeathAnchored", target, null,
                        new { liquidId = LiquidId, restoredTo = restored,
                              percent = def.DeathAnchorPercent });
                    Tell(target, def, "That blow would have killed " + Whom(target) + ". The " + LiquidName + " undoes it, and is spent.");
                    return; // skip the element branches — the hit is consumed
                }
            }

            // Detect element by the alias-collapsing FLAG, not a literal
            // string: real spells/weapons tag "Electric"/"Heat"/"Ice"
            // (ArcBolt→Electric, Conflagration→Heat, IceSword→Ice), and
            // Damage.HasAttribute is a raw List.Contains. Mirror the
            // canonical detector CombatSystem.ApplyResistances:983-985
            // uses (IsHeatDamage/IsElectricDamage) so the coat layer and
            // the resistance layer agree on what "fire"/"electric" means.
            // ("Lightning"/"Fire" still collapse to these flags, so the
            // pre-fix LQ.5 suite stays green.)
            if (damage.IsElectricDamage())
            {
                // Divergence #6: yield to a present ElectrifiedEffect.
                if (target.GetEffect<ElectrifiedEffect>() != null) return;
                if (def.Conductivity >= CONDUCTIVITY_AMPLIFY_THRESHOLD)
                    damage.Amount = (int)System.Math.Round(
                        damage.Amount * (1.0 + def.Conductivity / 100.0));
                return; // a strike is one element; skip the Fire branch
            }

            if (damage.IsHeatDamage())
            {
                if (def.FireDampen > 0)
                    damage.Amount = (int)System.Math.Round(
                        damage.Amount * (1.0 - def.FireDampen / 100.0));
                if (def.Combustibility >= COMBUSTIBLE_AMPLIFY_THRESHOLD)
                    damage.Amount = (int)System.Math.Round(
                        damage.Amount * (1.0 + def.Combustibility / 200.0));
            }
        }

        /// <summary>
        /// Post-damage event hook (CombatSystem.cs:824-829). The damage
        /// has already passed BeforeTakeDamage + ApplyResistances; an
        /// Amount &gt; 0 means the hit is about to land. Dispatches to
        /// each absurd-mechanic branch in turn — both can fire on the
        /// same hit (a coat that both reflects AND knocks back would do
        /// both; no shipped liquid declares both today).
        /// </summary>
        public override void OnTakeDamage(Entity target, GameEvent e)
        {
            if (target == null || e == null) return;
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null) return;

            TryReflectDamage(target, e, def);
            TryKnockback(target, e, def);
        }

        /// <summary>
        /// LA.3 damage-reflect (choir-mirror-mucilage). The reflected
        /// damage is dealt as a fresh untyped <see cref="Damage"/> with
        /// <c>source: null</c> — the null source is the cycle-breaker
        /// that prevents two mirror-coated entities from infinitely
        /// bouncing damage. Self-damage (Source==Target) does not
        /// reflect. Reflect amount is the POST-resistance value (a
        /// fully-resisted hit early-outs at CombatSystem.cs:803 and
        /// never reaches us — sensible: nothing to mirror).
        /// </summary>
        private void TryReflectDamage(Entity target, GameEvent e, LiquidDefinition def)
        {
            if (def.ReflectPercent <= 0) return;
            var source = e.GetParameter<Entity>("Source");
            if (source == null) return;
            if (ReferenceEquals(source, target)) return;
            var damage = e.GetParameter<Damage>("Damage");
            if (damage == null || damage.Amount <= 0) return;
            int reflect = (damage.Amount * def.ReflectPercent) / 100;
            if (reflect <= 0) return;
            var reflectDmg = new Damage(reflect);
            // Emit BEFORE the recursive ApplyDamage so diag order reads
            // chronologically (reflect-from-A then damage-on-B).
            Diag.Record("liquid", "DamageReflected", target, source,
                new
                {
                    liquidId = LiquidId,
                    originalAmount = damage.Amount,
                    reflectedAmount = reflect,
                    percent = def.ReflectPercent
                });
            string returned = "The " + LiquidName + " on " + Whom(target) + " throws " + reflect + " damage back at " + Whom(source) + ".";
            Tell(target, def, returned);
            CombatSystem.ApplyDamage(source, reflectDmg, source: null,
                SettlementRuntime.ActiveZone);
        }

        /// <summary>
        /// LA.5 knockback (pebble-sundew-dew). Threshold-greeting (§L6):
        /// every hit shoves the wearer 1 cell directly opposite the
        /// attacker. Computes dx/dy as <c>sign(targetPos - sourcePos)</c>
        /// — diagonals included (a hit from the NW shoves SE). Uses
        /// <see cref="SettlementRuntime.ActiveZone"/> to resolve the
        /// zone (the TakeDamage event doesn't carry one); null zone =
        /// silent no-op so EditMode tests without a scene don't crash.
        /// <see cref="Zone.MoveEntity"/> returns false if the
        /// destination is out-of-bounds or has a non-walkable cell —
        /// also a silent no-op (the diag's <c>moved</c> field records
        /// whether it landed).
        /// </summary>
        private void TryKnockback(Entity target, GameEvent e, LiquidDefinition def)
        {
            if (!def.KnockbackOnHit) return;
            var source = e.GetParameter<Entity>("Source");
            if (source == null) return;
            if (ReferenceEquals(source, target)) return;
            var zone = SettlementRuntime.ActiveZone;
            if (zone == null) return;
            var tPos = zone.GetEntityPosition(target);
            var sPos = zone.GetEntityPosition(source);
            // GetEntityPosition returns (-1,-1) when not found — bail on
            // either: knockback requires both to be placed in the zone.
            if (tPos.x < 0 || sPos.x < 0) return;
            int dx = SignOf(tPos.x - sPos.x);
            int dy = SignOf(tPos.y - sPos.y);
            if (dx == 0 && dy == 0) return; // same cell — no direction
            int nx = tPos.x + dx, ny = tPos.y + dy;
            if (MaterialTraits.Steady(target, 1) == 0) return;
            bool moved = zone.MoveEntity(target, nx, ny);
            Diag.Record("liquid", "Knockback", target, source,
                new
                {
                    liquidId = LiquidId,
                    fromX = tPos.x, fromY = tPos.y,
                    toX = nx, toY = ny,
                    moved
                });
            if (moved) Tell(target, def, "The blow sends " + Whom(target) + " sliding on " + LiquidName + ".");
        }

        /// <summary>S54: these liquids act without a hand being laid on anyone, so what they did is said
        /// aloud to whoever can see it, and the journal keeps it.</summary>
        private static void Tell(Entity target, LiquidDefinition def, string line)
        {
            if (!MessageLog.CanObserve(target)) return;
            MessageLog.Add(line);
            WorldLessons.WitnessLiquid(target, def);
        }
        private static string Whom(Entity who) => who.HasTag("Player") ? "you" : who.GetDisplayName();

        private static int SignOf(int n) => n > 0 ? 1 : (n < 0 ? -1 : 0);

        /// <summary>
        /// LA-followup case-insensitive compare for LA.2's
        /// <see cref="LiquidDefinition.ImmuneElement"/>. Caught by an
        /// adversarial test (lowercase/uppercase variants) — see
        /// LiquidAbsurdAdversarialTests.Adversarial_ImmuneElement_*Case_StillMatches.
        /// Empty/null on either side returns false (an unset
        /// ImmuneElement is "no immunity," not "match all").
        /// </summary>
        private static bool IsElementMatch(string declared, string canonical)
        {
            if (string.IsNullOrEmpty(declared) || string.IsNullOrEmpty(canonical))
                return false;
            return string.Equals(declared, canonical, System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// LA.6 BlockAction (held-breath-lacquer): when the def declares
        /// <c>BlockAction</c>, the wearer cannot take any action. Pairs
        /// with <c>PreventDeath</c> for the "Held Breath / Apatheia"
        /// configuration: cannot be killed, cannot strike (§L8).
        /// Returning false here mirrors the contract documented at
        /// <see cref="Effect.AllowAction"/> — the AI / input pipeline
        /// reads this through <c>StatusEffectsPart.AllowAction</c>.
        /// </summary>
        public override bool AllowAction(Entity target)
        {
            if (target == null) return true;
            if (!LiquidRegistry.IsInitialized) return true;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null) return true;
            return !def.BlockAction;
        }

        /// <summary>
        /// LQ.6: push the coat's <see cref="LiquidDefinition.StatModifiers"/>
        /// + <see cref="LiquidDefinition.ResistanceModifiers"/> onto the
        /// wearer's stats using the symmetric <c>Stat.Bonus</c> pattern
        /// (mirrors <c>EquipBonusUtility.ApplyEquipBonuses</c>), recording
        /// EXACTLY what landed into <see cref="AppliedModsRaw"/> so
        /// <see cref="ReverseStatModifiers"/> nets it to zero on removal.
        /// Idempotent: a non-empty <see cref="AppliedModsRaw"/> means the
        /// deltas are already applied (re-coat / post-load), so this is a
        /// no-op — guarantees no double-apply.
        /// </summary>
        private void ApplyStatModifiers(Entity target)
        {
            if (target == null) return;
            if (!string.IsNullOrEmpty(AppliedModsRaw)) return; // already applied
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null) return;

            var applied = new StringBuilder();
            AccumulateMods(target, def.StatModifiers, applied);
            AccumulateMods(target, def.ResistanceModifiers, applied);
            AppliedModsRaw = applied.ToString();

            if (AppliedModsRaw.Length > 0)
                Diag.Record("liquid", "StatModApplied", target, null,
                    new { liquidId = LiquidId, mods = AppliedModsRaw });
        }

        private static void AccumulateMods(
            Entity target, List<LiquidStatMod> mods, StringBuilder applied)
        {
            if (mods == null) return;
            for (int i = 0; i < mods.Count; i++)
            {
                var m = mods[i];
                if (m == null || string.IsNullOrEmpty(m.Stat) || m.Delta == 0)
                    continue;
                var stat = target.GetStat(m.Stat);
                if (stat == null) continue; // stat absent on this entity — skip
                stat.Bonus += m.Delta;
                if (applied.Length > 0) applied.Append(',');
                applied.Append(m.Stat).Append(':').Append(m.Delta);
            }
        }

        /// <summary>
        /// LQ.6: undo exactly the deltas recorded in
        /// <see cref="AppliedModsRaw"/> (NOT re-derived from the def —
        /// exact even after an id swap or registry reset) and clear the
        /// record. Symmetric with <see cref="ApplyStatModifiers"/> so the
        /// wearer's stats net to zero when the coat ends (dry-down,
        /// cure, save→load→expire).
        /// </summary>
        private void ReverseStatModifiers(Entity target)
        {
            if (target == null || string.IsNullOrEmpty(AppliedModsRaw)) return;
            string[] pairs = AppliedModsRaw.Split(',');
            for (int i = 0; i < pairs.Length; i++)
            {
                string p = pairs[i];
                int colon = p.IndexOf(':');
                if (colon < 0) continue;
                string name = p.Substring(0, colon);
                if (!int.TryParse(p.Substring(colon + 1), out int delta)) continue;
                var stat = target.GetStat(name);
                if (stat != null) stat.Bonus -= delta;
            }
            string undone = AppliedModsRaw;
            AppliedModsRaw = "";
            Diag.Record("liquid", "StatModRemoved", target, null,
                new { liquidId = LiquidId, mods = undone });
        }

        /// <summary>
        /// Divergence #3: a water coat ALSO ensures a
        /// <see cref="WetEffect"/> (full moisture) so the existing
        /// wet→electric amplification in <see cref="ElectrifiedEffect"/>
        /// keeps working. Non-water liquids never apply WetEffect.
        /// Null-safe: a stack-merge on an orphaned effect (no Owner) is
        /// a no-op rather than a crash.
        /// </summary>
        /// <summary>
        /// LB.4: if the liquid def declares a <c>LightRadius &gt; 0</c>
        /// (lantern-beetle ichor) and the wearer doesn't already have a
        /// <see cref="LightSourcePart"/>, attach a fresh one. Sets
        /// <see cref="AddedLightSource"/> so <see cref="RemoveLightSource"/>
        /// only strips a LightSourcePart we added (don't pickpocket a
        /// player's held lantern). Idempotent: re-coat with non-empty
        /// AppliedModsRaw doesn't re-attach (OnApply guard upstream;
        /// here we additionally guard with the flag).
        /// </summary>
        private void ApplyLightSource(Entity target)
        {
            if (target == null) return;
            if (AddedLightSource) return;
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null || def.LightRadius <= 0) return;
            if (target.GetPart<LightSourcePart>() != null) return; // respect held lantern
            _coatLight = new LightSourcePart
            {
                Radius = def.LightRadius,
                LightColor = string.IsNullOrEmpty(def.LightColor) ? "&Y" : def.LightColor,
            };
            target.AddPart(_coatLight);
            AddedLightSource = true;
            Diag.Record("liquid", "LightApplied", target, null,
                new { liquidId = LiquidId, radius = def.LightRadius,
                      color = def.LightColor });
        }

        /// <summary>
        /// LB.4: paired terminal of <see cref="ApplyLightSource"/>.
        /// Only strips the LightSourcePart if we added it (AddedLightSource
        /// flag). Round-tripped via save reflection (the flag is public).
        /// </summary>
        internal void LightDetached(LightSourcePart light)
        {
            if (!AddedLightSource || (_coatLight != null && !ReferenceEquals(light, _coatLight))) return;
            AddedLightSource = false;
            _coatLight = null;
        }

        private void RemoveLightSource(Entity target)
        {
            if (target == null || !AddedLightSource) return;
            var light = _coatLight ?? target.GetPart<LightSourcePart>();
            // Existing saves have only the ownership flag. Leave a conflicting
            // light alone if its properties no longer match the liquid.
            var def = _coatLight == null && LiquidRegistry.IsInitialized ? LiquidRegistry.Get(LiquidId) : null;
            if (light != null && light.ParentEntity == target && (_coatLight != null
                || (def != null && def.LightRadius == light.Radius
                    && light.LightColor == (string.IsNullOrEmpty(def.LightColor) ? "&Y" : def.LightColor))))
            {
                target.RemovePart(light);
                Diag.Record("liquid", "LightRemoved", target, null,
                    new { liquidId = LiquidId });
            }
            _coatLight = null;
            AddedLightSource = false;
        }

        private void RefreshWaterCoupling(Entity target, bool quiet)
        {
            if (target == null) return;
            if (LiquidId != "water") return;
            target.ApplyEffect(new WetEffect(1.0f) { QuietWaterRefresh = quiet }, null, null);
        }

        /// <summary>
        /// LA.4: record the wearer's current HP into
        /// <see cref="RewindSnapshotHp"/> when the def declares
        /// <c>HpRewindOnTurnEnd</c>. Called from OnApply and OnTurnStart
        /// — each fresh snapshot overwrites the previous so the rewind
        /// always targets "the start of this turn" (or apply-time if no
        /// turn has elapsed yet). No-op when the def is missing /
        /// doesn't declare rewind / the wearer has no Hitpoints stat.
        /// </summary>
        private void SnapshotHpForRewind(Entity target)
        {
            if (target == null) return;
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null || !def.HpRewindOnTurnEnd) return;
            var hp = target.GetStat("Hitpoints");
            if (hp == null) return;
            RewindSnapshotHp = hp.BaseValue;
        }

        /// <summary>
        /// LA.4: write <see cref="RewindSnapshotHp"/> back to the wearer's
        /// Hitpoints at OnTurnEnd, capped at <c>Stat.Max</c>. Only undoes
        /// NET damage: if current HP is already at/above the snapshot
        /// (e.g. mid-turn potion), the rewind is a no-op so the intra-
        /// turn heal is preserved. Refuses to resurrect a wearer who
        /// died this turn (current HP ≤ 0 → no rewind). Emits
        /// <c>liquid/HpRewound</c> on every actual write.
        /// </summary>
        private void ApplyHpRewind(Entity target)
        {
            if (target == null) return;
            if (!LiquidRegistry.IsInitialized) return;
            var def = LiquidRegistry.Get(LiquidId);
            if (def == null || !def.HpRewindOnTurnEnd) return;
            if (RewindSnapshotHp <= 0) return; // no snapshot, or snapshot was already dead
            var hp = target.GetStat("Hitpoints");
            if (hp == null) return;
            if (hp.BaseValue <= 0) return; // don't resurrect (current iteration: dead stays dead)
            int before = hp.BaseValue;
            int restored = System.Math.Min(RewindSnapshotHp, hp.Max);
            if (restored <= before) return; // current HP at/above snapshot — preserve intra-turn heal
            hp.BaseValue = restored;
            Diag.Record("liquid", "HpRewound", target, null,
                new
                {
                    liquidId = LiquidId,
                    hpBefore = before,
                    hpAfter = restored,
                    snapshot = RewindSnapshotHp,
                    gained = restored - before
                });
            Tell(target, def, "The " + LiquidName + " has wound back the turn: " + Whom(target) + (target.HasTag("Player") ? " recover " : " recovers ") + (restored - before) + " HP.");
        }
    }
}
