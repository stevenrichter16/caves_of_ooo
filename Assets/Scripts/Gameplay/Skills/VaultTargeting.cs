using System;
using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>Preview only disclosed occupants. Execution always checks the physical footprint.</summary>
    public static class VaultTargeting
    {
        public static bool TryPlan(Entity actor, Zone zone, int x, int y, out Cell landing, out Entity target, out string reason)
            => Plan(actor, zone, x, y, false, out landing, out target, out reason);

        public static bool TryPreview(Entity actor, Zone zone, int x, int y, out Cell landing, out Entity target)
            => TryPreview(actor, zone, x, y, out landing, out target, out _);

        internal static bool TryPreview(Entity actor, Zone zone, int x, int y,
            out Cell landing, out Entity target, out string reason)
            => Plan(actor, zone, x, y, true, out landing, out target, out reason);

        static bool Plan(Entity actor, Zone zone, int x, int y, bool observedOnly,
            out Cell landing, out Entity target, out string reason)
        {
            landing = null;
            target = null;
            reason = "invalid_context";
            var source = zone?.GetEntityCell(actor);
            if (source == null || actor.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(actor)
                || !zone.InBounds(x, y)) return false;
            int dx = x - source.X, dy = y - source.Y;
            int distance = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (distance < 1 || distance > Acrobatics_Vault.VAULT_DISTANCE)
            {
                reason = "out_of_range";
                return false;
            }
            // TryMoveTo keeps the actor on the same level. Traffic under
            // a bridge must not become a target on its deck.
            var selected = zone.GetCell(x, y, source.Level);
            if (selected == null)
            {
                reason = "no_surface";
                return false;
            }
            if (observedOnly && (!selected.IsVisible || !selected.Explored))
            {
                reason = "unseen";
                return false;
            }
            foreach (var e in selected.Occupants)
            {
                if (!AbilityTargeting.IsCreatureTarget(e, actor) || (observedOnly && !selected.ShowsOccupant(e))
                    || e.GetStatValue("Hitpoints") <= 0 || CombatSystem.IsDeathHandled(e)) continue;
                target = e;
                break;
            }
            int lx = target == null ? x : x - Math.Sign(dx);
            int ly = target == null ? y : y - Math.Sign(dy);
            int moveX = lx - source.X, moveY = ly - source.Y;
            if (Math.Max(Math.Abs(moveX), Math.Abs(moveY)) == 2)
            {
                foreach (var cell in zone.GetOccupiedCells(actor, source.X + Math.Sign(moveX), source.Y + Math.Sign(moveY)))
                {
                    if (cell?.HasClosedArchiveBarrier(observedOnly) != true) continue;
                    reason = "sealed_barrier";
                    return false;
                }
            }
            if (!zone.CanPlaceFootprintForView(actor, lx, ly, observedOnly)
                || MultiCellAbilityQueries.CreatureAtPlacement(zone, actor, lx, ly, observedOnly) != null)
            {
                reason = "landing_blocked";
                return false;
            }
            landing = zone.GetCell(lx, ly, source.Level);
            reason = null;
            return true;
        }
    }

    // Bind both an empty landing and a deliberate strike to the choice the player made.
    // A change during a confirmation or an earlier event handler cannot redirect it.
    internal sealed class VaultIntent
    {
        public readonly Cell Source, Selection;
        public readonly Entity Target;
        public readonly ActivatedAbility Ability;
        readonly Entity actor;
        readonly Zone zone;
        readonly Cell landing;
        readonly bool hostile, calmed;
        internal readonly UnderTheClothEffect Bond;

        VaultIntent(Entity actor, Zone zone, ActivatedAbility ability, Cell selection, Cell landing, Entity target)
        {
            this.actor = actor;
            this.zone = zone;
            this.landing = landing;
            Ability = ability;
            Source = zone.GetEntityCell(actor);
            Selection = selection;
            Target = target;
            hostile = target != null && FactionManager.IsHostile(actor, target);
            calmed = CompanionCombat.UnderCalm(target);
            Bond = UnderTheClothEffect.AtStake(actor, target);
        }

        public bool NeedsConfirmation => Target != null && (!hostile || calmed || Bond != null);

        internal static VaultIntent Choose(Entity actor, Zone zone, ActivatedAbility ability, Cell selected)
        {
            if (selected == null || !selected.IsVisible || !selected.Explored || !SkillCombatHelpers.IsPlacedSkillOwner(actor, zone)
                || zone.GetCell(selected.X, selected.Y, zone.LevelOf(actor)) != selected
                || !VaultTargeting.TryPlan(actor, zone, selected.X, selected.Y, out var landing, out var target, out _)
                || (target != null && !WorldResourceActions.DisclosedGroundOccupant(target, zone, selected))) return null;
            return new VaultIntent(actor, zone, ability, selected, landing, target);
        }

        internal bool IsCurrent(Entity owner, Zone currentZone, string command, Cell source, Cell selection)
        {
            if (owner != actor || zone != currentZone || source != Source || selection != Selection
                || zone.GetEntityCell(actor) != Source || command != "CommandVault" || !Ability.IsUsable
                || !Selection.IsVisible || !Selection.Explored || !SkillCombatHelpers.IsPlacedSkillOwner(actor, zone)) return false;
            var skills = actor.GetPart<SkillsPart>();
            if (skills == null || !(skills.FindCommandSkill(command, out var entry) is Acrobatics_Vault)
                || entry != Ability) return false;
            return VaultTargeting.TryPlan(actor, zone, selection.X, selection.Y, out var now, out var contact, out _)
                && now == landing && contact == Target
                && (Target == null || (WorldResourceActions.DisclosedGroundOccupant(Target, zone, selection)
                    && Bond == UnderTheClothEffect.AtStake(actor, Target)
                    && hostile == FactionManager.IsHostile(actor, Target) && calmed == CompanionCombat.UnderCalm(Target)));
        }
    }
}
