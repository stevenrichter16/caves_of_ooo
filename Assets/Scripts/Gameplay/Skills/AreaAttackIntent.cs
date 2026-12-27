using System.Collections.Generic;
using CavesOfOoo.Core;

namespace CavesOfOoo.Skills
{
    /// <summary>
    /// Snapshot the visible people exposed to a action or a sweeping attack.
    /// This is a warning, never the hit list. Unseen contacts still resolve.
    /// </summary>
    internal sealed class AreaAttackIntent
    {
        readonly BaseSkillPart action;
        readonly Entity actor;
        readonly Zone zone;
        readonly string command;
        readonly int range;
        readonly AbilityTargetingMode mode;
        readonly List<(Entity person, Cell at, UnderTheClothEffect bond)> bystanders;
        public bool OathAtRisk => bystanders.Exists(p => p.bond != null);
        public bool IsSpell => action is SpellSkillPart;
        readonly bool hasInk;
        readonly Cell lobLanding;
        bool confirmed;

        public readonly ActivatedAbility Ability;
        public readonly Cell Source, Selection;
        public readonly int DX, DY;
        public bool NeedsConfirmation => hasInk && Count > 0 && !confirmed;
        public int Count => bystanders.Count;
        public Entity First => Count == 0 ? null : bystanders[0].person;

        public AreaAttackIntent(BaseSkillPart action, ActivatedAbility ability,
            Entity actor, Zone zone, Cell source, Cell selection, int dx, int dy)
        {
            this.action = action;
            this.actor = actor;
            this.zone = zone;
            Source = source;
            Selection = selection;
            Ability = ability;
            command = ability.Command;
            range = ability.Range;
            mode = ability.TargetingMode;
            DX = dx;
            DY = dy;
            hasInk = InkAvailable();
            lobLanding = LobLanding();
            bystanders = InReach();
        }

        Cell LobLanding() => action is Hydromancy_DrenchLob
            ? Hydromancy_DrenchLob.Preview(zone, actor, Selection, DX, DY).Impact : null;

        bool InkAvailable() => !(action is ConsumingRiteSkillBase) || GrimoireInk.FindInked(actor) != null;

        // Match each cast's actual shape. A direction alone cannot distinguish
        // a bolt from a piercing line or a cone. Utility and self spells, pure
        // coatings and speculative secondary reactions have no direct victims.
        IEnumerable<Entity> VisibleContacts()
        {
            if (Source.Level == WalkLevel.Upper && action is SpellSkillPart { RequiresGroundLevel: true }) return null;
            switch (action)
            {
                case Axe_Whirlwind _:
                    return SkillCombatHelpers.FindEquippedWeaponOfClass(actor, "Axe") == null ? null
                        : MultiCellAbilityQueries.SnapshotOccupants(MultiCellAbilityQueries.AdjacentCells(zone, actor),
                            actor, visibleOnly: true);
                case ConsumingRiteSkillBase rite:
                    return rite.GetVisiblePreviewTargets(zone, actor, DX, DY);
                case Cryomancy_ChillDraft _:
                    // One dose can freeze an ordinary villager. Never consult
                    // current temperature, resistance or the predicted outcome.
                    var draft = MultiCellAbilityQueries.SnapshotOccupants(
                        MultiCellAbilityQueries.RadiusCells(zone, Source.X, Source.Y, Cryomancy_ChillDraft.RADIUS),
                        actor, reverse: true, visibleOnly: true);
                    draft.RemoveAll(e => !e.HasPart<ThermalPart>());
                    return draft;
                case Galvanism_BacklashCoil _:
                    return MultiCellAbilityQueries.SnapshotOccupants(
                        MultiCellAbilityQueries.AdjacentCells(zone, actor), actor, visibleOnly: true);
                case Cryomancy_RimeNova _:
                case Cryomancy_ColdSnap _:
                case Pyromancy_Conflagration _:
                case Galvanism_Thunderclap _:
                    return SpellTargeting.GetCreaturesInRadius(zone, Source.X, Source.Y, range, actor,
                        recordFx: false, visibleOnly: true);
                case Hydromancy_DrenchLob _:
                    // Aiming over a villager can stop the lob early. Warn
                    // about the visible splash, never a hidden interceptor.
                    return lobLanding == null ? null : SpellTargeting.GetCreaturesInRadius(
                        zone, lobLanding.X, lobLanding.Y, Hydromancy_DrenchLob.LOB_RADIUS, actor,
                        recordFx: false, visibleOnly: true);
                case Hydromancy_JetBlast _:
                case Pyromancy_FlameJet _:
                case Pyromancy_Backdraft _:
                    return SpellTargeting.GetCreaturesInCone(zone, actor, Source.X, Source.Y, DX, DY, range,
                        recordFx: false, visibleOnly: true);
                case Pyromancy_Pyroclasm _:
                    if (!Pyromancy_Pyroclasm.HasVisibleFuel(actor, zone, Selection)) return null;
                    return SpellTargeting.GetCreaturesInRadius(zone, Selection.X, Selection.Y, 1, actor,
                        recordFx: false, visibleOnly: true);
                case Pyromancy_FlamingHands _:
                    if (Selection == null || !Selection.IsVisible || !Selection.Explored) return null;
                    var adjacent = new List<Entity>();
                    foreach (var owner in Selection.Occupants)
                        if (Selection.ShowsOccupant(owner) && AbilityTargeting.IsElementalTarget(owner, actor))
                            adjacent.Add(owner);
                    return adjacent;
                case Pyromancy_EmberVein _:
                    return SpellTargeting.TraceBeam(zone, actor, Source.X, Source.Y, DX, DY, range,
                        visibleOnly: true).HitEntities;
                case Galvanism_Overload overload:
                    return overload.VisibleChain(zone, actor, Source, DX, DY);
                case Spellcraft_Calm _:
                case Pyromancy_Oilmark _:
                    return null;
                case IWholeLineSpell _:
                    var contacts = new List<(Entity Target, int Distance)>();
                    SkillLine.VisibleContacts(Source, actor, DX, DY, range, contacts, out _, out _);
                    return contacts.ConvertAll(contact => contact.Target);
                case IFirstContactSpell _:
                case Cryomancy_RimeGrip _:
                    var first = SkillLine.FirstVisibleContact(Source, actor, DX, DY, range,
                        out _, out _, aimAtCoals: action is Pyromancy_Kindle);
                    if (action is Corrosion_CausticDraw && !(first?.GetEffect<AcidicEffect>()?.Corrosion > 0))
                        return null;
                    return new[] { first };
                default:
                    return null;
            }
        }

        List<(Entity person, Cell at, UnderTheClothEffect bond)> InReach()
        {
            var people = new List<(Entity, Cell, UnderTheClothEffect)>();
            var contacts = VisibleContacts();
            if (contacts == null) return people;
            // Only a direct blow or damage attempt risks the oath. Do not
            // infer a break from an effect, coating or secondary reaction.
            bool strikes = action is not (Cryomancy_ChillDraft or Cryomancy_ColdSnap
                or Hydromancy_DrenchLob or ConsumingRiteSkillBase { BaseDamage: 0 });
            foreach (var target in contacts)
            {
                if (!AbilityTargeting.IsCreatureTarget(target, actor)
                    || target.GetStatValue("Hitpoints", 0) <= 0 || CombatSystem.IsDeathHandled(target)) continue;
                var bond = strikes ? UnderTheClothEffect.AtStake(actor, target) : null;
                if (bond != null || !FactionManager.IsHostile(actor, target) || CompanionCombat.UnderCalm(target))
                    people.Add((target, zone.GetEntityCell(target), bond));
            }
            return people;
        }

        public void Confirm() => confirmed = true;

        public bool IsCurrent(Entity caster, Zone current, string id, Cell source, Cell selection, int dx, int dy)
        {
            if (caster != actor || current != zone || source != Source || zone.GetEntityCell(actor) != Source
                || selection != Selection || id != command || Ability.Command != command || dx != DX || dy != DY
                || !Ability.IsUsable || Ability.Range != range || Ability.TargetingMode != mode || InkAvailable() != hasInk)
                return false;
            var skills = actor.GetPart<SkillsPart>();
            if (skills == null || skills.FindCommandSkill(command, out var registered) != action
                || registered != Ability) return false;
            if (LobLanding() != lobLanding) return false;
            var now = InReach();
            if (now.Count != bystanders.Count) return false;
            for (int i = 0; i < now.Count; i++)
                if (now[i] != bystanders[i]) return false;
            return true;
        }
    }
}
