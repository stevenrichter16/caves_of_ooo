#if ENABLE_MONO && !ENABLE_IL2CPP && (UNITY_EDITOR || UNITY_STANDALONE)
using System;
using System.Collections;
using System.Reflection;
using CavesOfOoo.Core;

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

        internal static IEnumerator AfterLaunch()
        {
            yield return null;
            foreach (var target in Targets)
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
