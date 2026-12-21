using System;

namespace CavesOfOoo.Core
{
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
            else if (!actor.HasTag("Player"))
            {
                var visit = actor.GetPart<GatheringVisitPart>();
                if (visit?.Source == null || visit.Goods != material) return;
                bool allowed = gesture switch
                {
                    ToolGesture.FillGourd => visit.Source.GetPart<TendedPenPart>()?.CanReach(actor) == true,
                    ToolGesture.Scrape => zone.GetEntityCell(visit.Source) == target
                        && visit.Source.GetPart<EvaporationBedPart>()?.CanReach(actor) == true,
                    _ => false
                };
                if (!allowed) return;
            }
            ToolCallback.Invoke(actor, zone, target, gesture, material);
        }

        public static EntityMovedVisualHandler MovedCallback { get; set; }
        public static EntityInteractionVisualHandler InteractionCallback { get; set; }
        public static EntitySelfUseVisualHandler SelfUseCallback { get; set; }
        public static EntityAttackVisualHandler AttackCallback { get; set; }
        public static EntityCastVisualHandler CastCallback { get; set; }
        public static EntityDamageVisualHandler DamageCallback { get; set; }
        public static Action<Entity, Entity, Zone, Anatomy.BodyPart, Entity> DismemberCallback { get; set; }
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

        public static void EmitDamage(
            Entity target,
            Entity source,
            Zone zone,
            int amount,
            bool lethal)
        {
            DamageCallback?.Invoke(target, source, zone, amount, lethal);
        }

        public static void EmitDeath(Entity target, Entity killer, Zone zone, int x, int y)
        {
            DeathCallback?.Invoke(target, killer, zone, x, y);
        }

        public static void EmitDismember(Entity target, Entity source, Zone zone, Anatomy.BodyPart part, Entity limb)
            => DismemberCallback?.Invoke(target, source, zone, part, limb);

        public static void Reset()
        {
            ToolCallback = null;
            PumpCallback = null;
            MovedCallback = null;
            AttackCallback = null;
            InteractionCallback = null;
            SelfUseCallback = null;
            CastCallback = null;
            DamageCallback = null;
            DismemberCallback = null;
            DeathCallback = null;
        }
    }
}
