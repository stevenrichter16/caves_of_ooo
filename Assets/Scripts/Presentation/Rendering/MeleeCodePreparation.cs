#if ENABLE_MONO && !ENABLE_IL2CPP && (UNITY_EDITOR || UNITY_STANDALONE)
using System;
using System.Collections;
using System.Reflection;
using CavesOfOoo.Core;
using CavesOfOoo.Diagnostics;
using Newtonsoft.Json;

namespace CavesOfOoo.Rendering
{
    // Desktop Mono pays for compiling these methods on the first real strike.
    // Spread that cost over frames after startup. The player can still attack
    // immediately. No entities, simulated rolls, render events or textures.
    internal static class MeleeCodePreparation
    {
        // GetFunctionPointer can initialize the declaring type. Keep this list
        // explicit and limited to types with data-only static initialization.
        internal static readonly (Type Owner, string Method)[] Targets =
        {
            (typeof(CombatSystem), nameof(CombatSystem.PerformSingleAttack)),
            (typeof(CombatSystem), "ApplyDamageCore"),
            // Resolving even a fist enters the full weapon switch. On hit
            // the target pose also needs the visible sprite's silhouette.
            (typeof(ToolFieldGuide), nameof(ToolFieldGuide.ResolveMeleeWeapon)),
            (typeof(AnimatedEntityRenderer), "TryStartMeleeSwing"),
            (typeof(AnimatedEntityRenderer), "OnDamage"),
            (typeof(BodySample), nameof(BodySample.Read)),
            (typeof(MeleeTargetBody), nameof(MeleeTargetBody.Prepare)),
            (typeof(AnimatedEntityRenderer), "LocateMeleeEntry"),
            (typeof(AnimatedEntityRenderer), "EndMeleeSwing"),
            (typeof(AnimatedEntityRenderer), "OnWeaponHit"),
            (typeof(AnimatedEntityRenderer), "OnAttack"),
            (typeof(CombatSystem), "PerformMeleeAttackCore"),
            (typeof(CombatSystem), "PerformBodyPartAwareAttack"),
            (typeof(CombatSystem), "CollectHandAttacks"),
            (typeof(CombatMomentum), nameof(CombatMomentum.Attack)),
            (typeof(CombatSystem), nameof(CombatSystem.GetPartAV)),
            (typeof(CombatSystem), nameof(CombatSystem.CheckCombatDismemberment)),
            (typeof(OnHitClassEffects), nameof(OnHitClassEffects.Apply)),
            (typeof(OnHitWeaponEffects), nameof(OnHitWeaponEffects.Apply)),
            (typeof(OnHitGasEmit), nameof(OnHitGasEmit.Apply)),
            (typeof(AnimatedEntityRenderer), "AdvanceMeleeSwing"),
            (typeof(ToolFieldGuide.WorkArt), nameof(ToolFieldGuide.WorkArt.MeleeFrame)),
            (typeof(ToolFieldGuide.WorkArt), "ArticulatedMelee"),
            (typeof(PeatWorksFigures.MeleeBodies), "Paint"),
        };

        // A first paid step enters movement, NPCs and tile propagation
        // together. Desktop Mono can spend longer compiling those methods
        // than processing the turn. As with combat, only request code for
        // measured hot spots. Never issue a move or advance the world.
        internal static readonly (Type Owner, string Method)[] WalkingTargets =
        {
            (typeof(InputHandler), "ExecuteMovementStep"),
            (typeof(AnimatedEntityRenderer), "MoveFlatView"),
            (typeof(CellStride), nameof(CellStride.Offset)),
            (typeof(CellStride), nameof(CellStride.Start)),
            (typeof(InputHandler), "EndTurnAndProcessChecked"),
            (typeof(MaterialSimSystem), nameof(MaterialSimSystem.TickMaterialEntities)),
            (typeof(WorldRemarks), nameof(WorldRemarks.TryEmit)),
            (typeof(WorldRemarks), "Eligible"),
            (typeof(PlaceConsequences), nameof(PlaceConsequences.TryRemark)),
            (typeof(GatheringVisitPart), nameof(GatheringVisitPart.Depart)),
            (typeof(GuardContractPart), "Settle"),
            (typeof(TilePropagationSystem), nameof(TilePropagationSystem.PropagateCharge)),
            (typeof(TilePropagationSystem), nameof(TilePropagationSystem.PropagateFire)),
            (typeof(GasSystem), nameof(GasSystem.OnTickEnd)),
            (typeof(InputHandler), "HeldContact"),
            (typeof(WorldAudioEventRouter), "Footstep"),
            (typeof(EnvironmentSpriteRenderer), "WaterStep"),
            (typeof(EnvironmentSpriteRenderer), "Brush"),
            (typeof(EnvironmentSpriteRenderer), nameof(EnvironmentSpriteRenderer.RetainsBed)),
            (typeof(ZoneTileState), nameof(ZoneTileState.Tick)),
            (typeof(ZoneTileStateSystem), nameof(ZoneTileStateSystem.SeedTerrainSources)),
            (typeof(CropRain), nameof(CropRain.Water)),
            (typeof(PeatWorksFog), "Frame"),
            (typeof(LiquidSourceSafety), "Unmixed"),
            (typeof(TileReactionSystem), "ResolveZoneInFrame"),
            (typeof(FlatPixelGrovelandsMaterialsCatalog), nameof(FlatPixelGrovelandsMaterialsCatalog.TryResolveRemembered)),
            (typeof(SpatialGasExposure), nameof(SpatialGasExposure.Apply)),
            (typeof(RegionalAtmosphere.FootDust), nameof(RegionalAtmosphere.FootDust.Step)),
            (typeof(AnimatedEntityRenderer), "BeginState"),
            (typeof(WorkReceipt), nameof(WorkReceipt.TrySettle)),
            (typeof(CellStride), nameof(CellStride.IsSmall)),
            (typeof(EnvironmentSpriteRenderer), nameof(EnvironmentSpriteRenderer.MoveWalkingFooting)),
            (typeof(CellStride), "Advance"),
            (typeof(ForwardStockPart), nameof(ForwardStockPart.HasOutstanding)),
            (typeof(ZoneRenderer), "RenderDirtyCells"),
            (typeof(GatheringVisitPart), "CavesOfOoo.Core.IJourneyReaction.TryReact"),
            (typeof(CommercialHistoryPart), nameof(CommercialHistoryPart.Reduce)),
            (typeof(GatheringVisitPart), "Path"),
            (typeof(WorkEscrowPart), "Settle"),
            (typeof(GardenIrrigationPart), "CavesOfOoo.Core.IWorldAppointment.Review"),
            (typeof(AnimatedEntityRenderer), "ApplyStride"),
            (typeof(FlatPixelFallbackCatalog), "CanRemember"),
            (typeof(FiniteLiquidFilmPart), nameof(FiniteLiquidFilmPart.OnPlayerTurnEnd)),
            (typeof(PeatWorksClayOrderPart), "Notice"),
            (typeof(AnimatedEntityRenderer), "StartStride"),
            (typeof(ZoneTileStateSystem), nameof(ZoneTileStateSystem.ResolveWorld)),
            (typeof(FlatPixelGrovelandsMaterialsCatalog), nameof(FlatPixelGrovelandsMaterialsCatalog.TryBareNeighbor)),
            (typeof(TileReactionSystem), nameof(TileReactionSystem.ResolveCell)),
            (typeof(CropSystem), nameof(CropSystem.AdvanceWetUnits)),
            (typeof(LiquidSourceSafety), nameof(LiquidSourceSafety.IsUnmixedSource)),
            (typeof(InputHandler), "TryBumpAttack"),
        };

        // The first night ambush enters the attack and all eight diagnostic
        // layouts on the same frame. Prepare only data and method bodies,
        // one per frame, after a first visit to open desert. No zone, die
        // rolls, traces or other presentation references survive a step.
        internal static readonly (Type Owner, string Method)[] DesertTargets =
        {
            (typeof(EnvironmentSpriteRenderer), "OnDesertStrike"),
            (typeof(CombatSystem), "GatherMeleeWeapons"),
            (typeof(CombatSystem), "EmitDismembermentDiag"),
            (typeof(CombatSystem), "SelectHitLocation"),
            (typeof(CombatSystem), "FaceToward"),
            (typeof(MeleeStrikeScope), nameof(MeleeStrikeScope.BeginAction)),
            (typeof(WorldAudioCombat), nameof(WorldAudioCombat.Begin)),
            (typeof(WorldAudioCombat), nameof(WorldAudioCombat.Classify)),
            (typeof(WorldAudioCombat), nameof(WorldAudioCombat.Impact)),
            (typeof(WorldAudioCombat), "Emit"),
            (typeof(EntityVisualHooks), nameof(EntityVisualHooks.EmitAttack)),
            (typeof(EntityVisualHooks), nameof(EntityVisualHooks.EmitDamage)),
            (typeof(Damage), nameof(Damage.AddAttribute)),
            (typeof(CompanionCombat), nameof(CompanionCombat.AfterHostileDamage))
        };

        static IEnumerator desert;

        internal static bool AdvanceDesert()
        {
            desert ??= DesertSteps();
            return !desert.MoveNext();
        }

        internal static IEnumerator DesertSteps()
        {
            // Compile the normal parsing pattern without invoking Roll.
            DiceRoller.Parse("1d2");
            yield return null;
            if (Diag.IsChannelEnabled("damage"))
            {
                Contract(new MeleeTrace.DamageDealt { attributes=new System.Collections.Generic.List<string>() });
                yield return null;
                Contract(new MeleeTrace.StrikeStarted());
                yield return null;
                Contract(new MeleeTrace.HitRoll());
                yield return null;
                Contract(new MeleeTrace.Penetration());
                yield return null;
                Contract(new MeleeTrace.DamageRoll());
                yield return null;
                Contract(new MeleeTrace.WeaponEffectRolled());
                yield return null;
                Contract(new MeleeTrace.Dismemberment());
                yield return null;
                Contract(new MeleeTrace.ClassEffectRolled());
                yield return null;
            }
            foreach (var target in DesertTargets)
            {
                Prepare(target);
                yield return null;
            }
        }

        static void Contract(object sample)
        {
            // Warm the normal JSON serializer, outside the diagnostic ring.
            try { JsonConvert.SerializeObject(sample); }
            catch (JsonException) { }
        }

        internal static IEnumerator AfterLaunch()
        {
            yield return null;
            foreach (var target in Targets)
            {
                yield return null;
                Prepare(target);
            }
            foreach (var target in WalkingTargets)
            {
                yield return null;
                Prepare(target);
            }
        }

        internal static bool Prepare((Type Owner, string Method) target)
        {
            const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public |
                BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            try
            {
                var method = target.Owner.GetMethod(target.Method, flags);
                return method != null && !method.ContainsGenericParameters &&
                    method.MethodHandle.GetFunctionPointer() != IntPtr.Zero;
            }
            // Optional optimization. A stripped or unsupported method can
            // still compile normally on its first call.
            catch (NotSupportedException) { return false; }
            catch (MemberAccessException) { return false; }
            catch (AmbiguousMatchException) { return false; }
        }
    }
}
#endif
