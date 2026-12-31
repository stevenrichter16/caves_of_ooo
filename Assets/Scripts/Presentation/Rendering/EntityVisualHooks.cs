using System;

namespace CavesOfOoo.Core
{
    internal enum WildlifeGesture { Listen, Graze, Tear, Bristle, Flare, Emerge, Litter }

    public enum ToolGesture
    {
        CastNet, Chop, Till, Scrape, FillSkin,
        CutWithDagger, CutWithSword, Screen, Winnow, SetTray, GatherTray,
        SetFishTrap, TakeTrapFish, FillGourd, DrinkGourd,
        FillFlask, FillClayFlask, FillTonicFlask, PourCup, HandPump,
        SetIntake, PumpMire, CondenseSteam, DressWithHammer, DressWithMallet, ShapeNozzle,
        SetBench, WindRod, PatchRig, BrewWardOil, SetStill, SettleMire, SetTrough, ProofGarment,
        BottleInk, ReinkGrimoire, StrikeFlint, LightTorch, LightCandle,
        SetCampFixture, CookMeal, DirectHeat, PlaceLantern, CrackQuartz, SleepOnRoll,
        StoreInBox, StoreInChest, AssignGuard, SwingDoor, SpikeDoor, WedgeDoor, FitSled,
        SoundFloor, MarkTrail, PushCloud, FanCloud, ChargeRod, Discharge, GroundCharge,
        BraceWall, PlantBoots, LayHush, LoadTrap, LayTrap, SaltMeat
    }

    internal static class ToolPlacement
    {
        internal static bool IsPlacement(this ToolGesture gesture) => gesture is ToolGesture.SetTray
            or ToolGesture.SetFishTrap or ToolGesture.SetIntake or ToolGesture.SetBench
            or ToolGesture.SetStill or ToolGesture.SetTrough or ToolGesture.SetCampFixture
            or ToolGesture.CrackQuartz or ToolGesture.LayHush or ToolGesture.LayTrap;
    }

    // A slide can turn a corner or come back to its starting cell. Preserve
    // the actual landings, including the direction of a failed last attempt.
    internal sealed class SlipTrail
    {
        internal readonly Cell[] Cells = new Cell[LiquidSlipSystem.MAX_SLIDE_CHAIN + 1];
        internal int Steps, BlockedX, BlockedY;
        internal Cell End => Cells[Steps];
        internal SlipTrail(Cell start) { Cells[0] = start; }
    }

    public delegate void EntityMovedVisualHandler(
        Entity entity,
        Zone zone,
        int oldX,
        int oldY,
        int newX,
        int newY,
        bool forced);

    public delegate void EntityInteractionVisualHandler(Entity actor, Entity target, Zone zone);
    public delegate void EntitySelfUseVisualHandler(Entity actor, Zone zone);
    public delegate void EntityAttackVisualHandler(Entity attacker, Entity defender, Zone zone);
    public delegate void EntityCastVisualHandler(
        Entity caster, Zone zone, string spellID,
        int sourceX, int sourceY, int targetX, int targetY, float duration);
    public delegate void EntityDamageVisualHandler(Entity target, Entity source, Zone zone, int amount, bool lethal);
    public delegate void EntityDeathVisualHandler(Entity target, Entity killer, Zone zone, int x, int y);

    internal enum MeleeAbility
    {
        Shank, Flurry, Backstab, Lunge, Disengage, EnGarde, FollowThrough,
        Berserk, HookAndDrag, RendArmor, Whirlwind, Conk, Disarm, ChargingStrike,
        Slam, GroundPound
    }

    // The simulation resolves all strikes before the next frame. Capture the
    // disclosed contact up front, then append only the direct rolls the skill
    // actually made. A reactive attack never adds a beat to the sequence.
    internal sealed class MeleeSequence
    {
        internal readonly Entity Actor, Target, Weapon;
        internal readonly Cell Contact, Origin;
        internal readonly Entity Dropped;
        internal bool Rider;
        internal bool Self => Actor == Target;
        internal bool EffectOnly => Ability is MeleeAbility.RendArmor or MeleeAbility.Disarm;
        internal bool RequiresRoll => !Self && !EffectOnly && Ability != MeleeAbility.Slam;

        // Both cudgel pushes resolve without a to-hit roll. Track each
        // disclosed owner through its own committed forced movement.
        internal sealed class Knockback
        {
            internal Entity Target;
            internal Cell From, To;
            internal bool Moving, Collision, Secondary, Stunned, Lethal, Damaged, Cancelled;
            internal int Distance => System.Math.Max(System.Math.Abs(To.X - From.X), System.Math.Abs(To.Y - From.Y));
        }
        internal readonly System.Collections.Generic.List<Knockback> Pushes;

        internal Knockback WatchPush(Entity target, bool secondary = false)
        {
            var cell = Contact.ParentZone.GetEntityCell(target);
            if (cell == null || !cell.IsVisible || !cell.Explored || !cell.ShowsOccupant(target)) return null;
            var push = new Knockback { Target = target, From = cell, To = cell, Secondary = secondary };
            Pushes.Add(push);
            return push;
        }

        // A spin may resolve in a different order from the visible sweep.
        // Keep its recipients separate from Flurry's successive hand strikes.
        internal sealed class SweepContact
        {
            internal Entity Target;
            internal Cell Cell;
            internal MeleeStrikeResult Result;
        }
        internal readonly System.Collections.Generic.List<SweepContact> Sweep;

        internal SweepContact Watch(Entity target)
        {
            var cell = SpatialQuery.ClosestCell(Contact.ParentZone, target, Contact.X, Contact.Y);
            if (cell == null || !cell.IsVisible || !cell.Explored || !cell.ShowsOccupant(target)) return null;
            var cut = new SweepContact { Target = target, Cell = cell };
            Sweep.Add(cut);
            return cut;
        }
        internal readonly MeleeAbility Ability;
        internal string FlankStrikeId;
        private readonly MeleeStrikeResult[] strikes;
        internal int Count { get; private set; }
        internal MeleeStrikeResult this[int index] => strikes[index];

        internal MeleeSequence(Entity actor, Entity target, Entity weapon, Cell contact, MeleeAbility ability,
            Cell origin = null, Entity dropped = null)
        {
            Actor = actor;
            Target = target;
            Weapon = weapon;
            Contact = contact;
            Ability = ability;
            Origin = origin ?? contact.ParentZone?.GetEntityCell(actor);
            Dropped = dropped;
            if (ability == MeleeAbility.Whirlwind)
                Sweep = new System.Collections.Generic.List<SweepContact>(8);
            if (ability is MeleeAbility.Slam or MeleeAbility.GroundPound)
                Pushes = new System.Collections.Generic.List<Knockback>(ability == MeleeAbility.Slam ? 2 : 8);
            strikes = new MeleeStrikeResult[ability == MeleeAbility.Flurry ? Skills.ShortBlades_Flurry.FLURRY_STRIKE_COUNT : 1];
        }

        internal void Record(MeleeStrikeResult strike)
        {
            if (strike.Outcome != MeleeStrikeOutcome.Cancelled && Count < strikes.Length)
                strikes[Count++] = strike;
        }
    }

    /// <summary>
    /// Presentation-only event surface for resolved simulation actions. Gameplay calls
    /// these null-safe hooks without knowing whether Unity visuals are present. Nothing
    /// queued here is serialized; load reconstructs views from stable entity state.
    /// </summary>
    public static class EntityVisualHooks
    {
        public static Action<Entity, Zone, Cell, ToolGesture, string> ToolCallback { get; set; }

        // A carried pump routes around the player. A mounted one routes around
        // its bank fitting, so the outlet can be two cells from the player.
        public static Action<Entity, Zone, Cell, Cell, string, Cell> PumpCallback { get; set; }

        private static bool InReach(Zone zone, Cell origin, Cell target, int range = 1)
            => target != null && zone.GetCell(target.X, target.Y, target.Level) == target && origin.Level == target.Level
                && Math.Abs(origin.X - target.X) <= range && Math.Abs(origin.Y - target.Y) <= range;

        public static void EmitPump(Entity actor, Zone zone, Cell from, Cell to, string liquid, Cell fitting = null)
        {
            if (PumpCallback == null || actor?.HasTag("Player") != true || zone?.GetEntityCell(actor) is not Cell origin) return;
            if (fitting != null && (fitting == origin || !InReach(zone, origin, fitting))) return;
            var pivot = fitting ?? origin;
            if (from == to || from == pivot || to == pivot || !InReach(zone, pivot, from) || !InReach(zone, pivot, to)) return;
            PumpCallback(actor, zone, from, to, liquid, fitting);
        }

        // Report the worksite even if the resource was consumed by this transaction.
        public static void EmitTool(Entity actor, Zone zone, Cell target, ToolGesture gesture, string material = null)
        {
            if (ToolCallback == null || actor == null || target == null
                || zone?.GetEntityCell(actor) is not Cell origin || !InReach(zone, origin, target, gesture == ToolGesture.Discharge ? 2 : 1)) return;
            if (gesture == ToolGesture.SaltMeat)
            {
                if (origin != target || material != "PaleSalt" || !actor.HasTag("IntakeProvisioner")
                    || TurnManager.World?.GetPart<PreservationPart>() is not { } work || work.Customer != actor
                    || !LocalLabor.AtStation(actor, work.Rack)
                    || work.Counter?.GetPart<PaidCounterWorkPart>()?.LastWorked != WorldClock.CurrentTick) return;
            }
            else if (!actor.HasTag("Player") && gesture == ToolGesture.BottleInk)
            {
                if (origin != target || material != MeasuredGrimoireInk.LiquidId
                    || actor.GetPart<LocalProducerPart>() is not { Goods: "InkVial" } job
                    || string.IsNullOrEmpty(job.MerchantID)
                    || !target.Objects.Exists(e => e.GetPart<ProductionBenchPart>() is { Goods: "InkVial" } bench
                        && bench.MerchantID == job.MerchantID)) return;
            }
            else if (!actor.HasTag("Player"))
            {
                var visit = actor.GetPart<GatheringVisitPart>();
                if (visit?.Source == null || visit.Goods != material) return;
                bool allowed = gesture switch
                {
                    ToolGesture.FillGourd => visit.Source.GetPart<TendedPenPart>()?.CanReach(actor) == true,
                    ToolGesture.Till => zone.GetEntityCell(visit.Source) == target
                        && visit.Source.GetPart<CultivatedBedPart>()?.CanReach(actor) == true,
                    ToolGesture.Scrape => zone.GetEntityCell(visit.Source) == target
                        && visit.Source.GetPart<EvaporationBedPart>()?.CanReach(actor) == true,
                    _ => false
                };
                if (!allowed) return;
            }
            ToolCallback.Invoke(actor, zone, target, gesture, material);
        }

        public static EntityMovedVisualHandler MovedCallback { get; set; }
        internal static Action<Entity, SlipTrail> SlipCallback { get; set; }

        internal static void EmitSlip(Entity mover, SlipTrail trail)
        {
            try { SlipCallback?.Invoke(mover, trail); }
            catch (Exception) { /* A presentation failure cannot undo a committed slip. */ }
        }
        public static EntityInteractionVisualHandler InteractionCallback { get; set; }
        public static EntitySelfUseVisualHandler SelfUseCallback { get; set; }
        public static EntityAttackVisualHandler AttackCallback { get; set; }
        internal static Action<MeleeSequence> MeleeSequenceCallback { get; set; }

        internal static MeleeSequence BeginMeleeSequence(Entity actor, Entity target, Entity weapon, Cell contact, MeleeAbility ability,
            Cell origin = null, Entity dropped = null)
        {
            if (MeleeSequenceCallback == null || actor?.HasTag("Player") != true || weapon == null ||
                contact == null || !contact.IsVisible || !contact.Explored || !contact.ShowsOccupant(target)) return null;
            var attack = new MeleeSequence(actor, target, weapon, contact, ability, origin, dropped);
            try { MeleeSequenceCallback.Invoke(attack); }
            catch (Exception) { /* Presentation observers cannot cancel an accepted action. */ }
            return attack;
        }
        public static EntityCastVisualHandler CastCallback { get; set; }
        public static EntityDamageVisualHandler DamageCallback { get; set; }
        internal static Action<Entity, Entity, Zone, Entity, bool> WeaponHitCallback { get; set; }
        public static Action<Entity, Entity, Zone, Anatomy.BodyPart, Entity> DismemberCallback { get; set; }
        internal static Action<Entity, Entity, Zone, Damage, Entity> FatalHitCallback { get; set; }
        public static EntityDeathVisualHandler DeathCallback { get; set; }

        public static void EmitMoved(
            Entity entity,
            Zone zone,
            int oldX,
            int oldY,
            int newX,
            int newY,
            bool forced = false)
        {
            MovedCallback?.Invoke(entity, zone, oldX, oldY, newX, newY, forced);
        }

        /// <summary>Presentation-only gesture after a native interaction commits. Both physical owners must still be current;
        /// this does not execute an interaction, spend energy, inflict damage or manufacture an attack.</summary>
        public static void EmitInteraction(Entity actor, Entity target, Zone zone)
        {
            if (!IsCurrentInteraction(actor, target, zone)) return;
            var a = zone.GetEntityCell(actor); var b = zone.GetEntityCell(target);
            int dx = b.X - a.X, dy = b.Y - a.Y;
            var render = actor.GetPart<RenderPart>();
            if (render != null && render.ParentEntity == actor && (dx != 0 || dy != 0))
                render.VisualFacing = Math.Abs(dx) > Math.Abs(dy)
                    ? (dx > 0 ? EntityVisualFacing.East : EntityVisualFacing.West)
                    : (dy > 0 ? EntityVisualFacing.South : EntityVisualFacing.North);
            InteractionCallback?.Invoke(actor, target, zone);
        }

        internal static bool IsCurrentInteraction(Entity actor, Entity target, Zone zone)
        {
            if (actor == null || target == null || zone == null || ReferenceEquals(actor, target)) return false;
            var a = zone.GetEntityCell(actor); var b = zone.GetEntityCell(target);
            var ap = actor.GetPart<PhysicsPart>(); var bp = target.GetPart<PhysicsPart>();
            return a != null && b != null && a.Objects.Contains(actor) && b.Objects.Contains(target)
                && ap != null && ap.ParentEntity == actor && ap.InInventory == null && ap.Equipped == null
                && bp != null && bp.ParentEntity == target && bp.InInventory == null && bp.Equipped == null;
        }

        /// <summary>
        /// Presentation-only gesture after a self-directed use commits. The living
        /// actor must still be physically present; no world target, spell, facing
        /// change or additional simulation action is manufactured.
        /// </summary>
        public static void EmitSelfUse(Entity actor, Zone zone)
        {
            if (IsCurrentSelfUse(actor, zone)) SelfUseCallback?.Invoke(actor, zone);
        }

        internal static bool IsCurrentSelfUse(Entity actor, Zone zone)
        {
            if (actor == null || zone == null || actor.GetStatValue("Hitpoints") <= 0
                || CombatSystem.IsDeathHandled(actor)) return false;
            var cell = zone.GetEntityCell(actor); var physical = actor.GetPart<PhysicsPart>();
            return actor.SpatialZone == zone && cell != null && cell.Objects.Contains(actor)
                && physical?.ParentEntity == actor && physical.InInventory == null && physical.Equipped == null;
        }

        public static void EmitAttack(Entity attacker, Entity defender, Zone zone)
        {
            AttackCallback?.Invoke(attacker, defender, zone);
        }

        /// <summary>
        /// Begins a resolved spell's casting pose using captured aim coordinates.
        /// The target may already have moved or died; self-casts retain their facing.
        /// Works without a renderer, including non-humanoid and CP437-only actors.
        /// </summary>
        public static void EmitCast(
            Entity caster, Zone zone, string spellID,
            int sourceX, int sourceY, int targetX, int targetY, float duration = 0.16f)
        {
            if (caster == null) return;
            RenderPart render = caster.GetPart<RenderPart>();
            int dx = targetX - sourceX;
            int dy = targetY - sourceY;
            if (render != null && (dx != 0 || dy != 0))
            {
                render.VisualFacing = Math.Abs(dx) > Math.Abs(dy)
                    ? (dx > 0 ? EntityVisualFacing.East : EntityVisualFacing.West)
                    : (dy > 0 ? EntityVisualFacing.South : EntityVisualFacing.North);
            }
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0f)
                duration = 0.16f;
            CastCallback?.Invoke(caster, zone, spellID, sourceX, sourceY, targetX, targetY, duration);
        }

        internal static void EmitWeaponHit(Entity attacker, Entity target, Zone zone, Entity weapon, bool critical)
        {
            try { WeaponHitCallback?.Invoke(attacker, target, zone, weapon, critical); }
            catch (Exception e) { UnityEngine.Debug.LogException(e); }
        }

        public static void EmitDamage(
            Entity target,
            Entity source,
            Zone zone,
            int amount,
            bool lethal)
            => EmitHealthLoss(target,source,zone,amount,lethal,null);

        // The inflictor can still be the original scorpion several rooms
        // later. Describe this particular tick to presentation listeners.
        // Restore the outer cause if a listener triggers a separate hit.
        internal static string PeriodicCause { get; private set; }
        internal static void EmitHealthLoss(Entity target, Entity source, Zone zone,
            int amount, bool lethal, string periodicCause)
        {
            string previous = PeriodicCause;
            PeriodicCause = periodicCause;
            try { DamageCallback?.Invoke(target, source, zone, amount, lethal); }
            finally { PeriodicCause = previous; }
        }

        public static void EmitDeath(Entity target, Entity killer, Zone zone, int x, int y)
        {
            DeathCallback?.Invoke(target, killer, zone, x, y);
        }

        public static void EmitDismember(Entity target, Entity source, Zone zone, Anatomy.BodyPart part, Entity limb)
            => DismemberCallback?.Invoke(target, source, zone, part, limb);

        internal static Action<Entity, Zone, WildlifeGesture, Entity> WildlifeCallback;

        internal static void EmitWildlife(Entity actor, Zone zone, WildlifeGesture gesture, Entity source = null)
        {
            try { WildlifeCallback?.Invoke(actor, zone, gesture, source); }
            catch (Exception e) { UnityEngine.Debug.LogException(e); }
        }

        public static void Reset()
        {
            WildlifeCallback = null;
            ToolCallback = null;
            PumpCallback = null;
            MovedCallback = null;
            SlipCallback = null;
            AttackCallback = null;
            MeleeSequenceCallback = null;
            InteractionCallback = null;
            SelfUseCallback = null;
            CastCallback = null;
            DamageCallback = null;
            WeaponHitCallback = null;
            DismemberCallback = null;
            FatalHitCallback = null;
            DeathCallback = null;
        }
    }
}
