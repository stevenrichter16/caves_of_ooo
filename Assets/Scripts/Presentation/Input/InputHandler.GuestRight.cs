using CavesOfOoo.Core;

namespace CavesOfOoo.Rendering
{
    public partial class InputHandler
    {
        enum ContactKind { Bump, Deliberate, BreakCalm }

        // A single, transient decision about this particular visible contact.
        // No turn, hostility, or change to the oath until the player consents.
        sealed class GuestStrike
        {
            readonly Entity actor, target;
            readonly Zone zone;
            readonly Cell source, anchor, contact;
            readonly UnderTheClothEffect bond;
            internal readonly ContactKind Kind;

            internal GuestStrike(Entity actor, Entity target, Zone zone, Cell contact, UnderTheClothEffect bond, ContactKind kind)
            {
                this.actor = actor;
                this.target = target;
                this.zone = zone;
                source = zone.GetEntityCell(actor);
                anchor = zone.GetEntityCell(target);
                this.contact = contact;
                this.bond = bond;
                Kind = kind;
            }

            internal bool Current(InputHandler input, Entity expected) =>
                input.PlayerEntity == actor && input.CurrentZone == zone && expected == target
                && WorldResourceActions.ActorCurrent(actor, zone) && zone.GetEntityCell(actor) == source
                && zone.GetEntityCell(target) == anchor && actor.GetPart<PhysicsPart>().VisibleMeleeContact(zone, contact) == target
                && UnderTheClothEffect.AtStake(actor, target) == bond
                && (Kind != ContactKind.Bump || input.CanBumpAttack(target))
                && (Kind != ContactKind.BreakCalm || WorldInteractionSystem.CanStrikeCalmed(actor, target, contact));
        }

        GuestStrike _guestStrike;
        bool OathAtRisk => _guestStrike != null;

        bool WarnGuestStrike(Entity other, ContactKind kind, Cell selected = null)
        {
            var bond = UnderTheClothEffect.AtStake(PlayerEntity, other);
            if (bond == null) return false;
            if (other.SpatialZone == CurrentZone && WorldResourceActions.ActorCurrent(PlayerEntity, CurrentZone))
            {
                foreach (var cell in CurrentZone.GetOccupiedCells(other))
                {
                    if (selected != null && cell != selected) continue;
                    if (PlayerEntity.GetPart<PhysicsPart>().VisibleMeleeContact(CurrentZone, cell) != other) continue;
                    _guestStrike = new GuestStrike(PlayerEntity, other, CurrentZone, cell, bond, kind);
                    OpenAttackConfirmation(other);
                    return true;
                }
            }
            // A concealed contact may not name a creature or disclose its affiliation.
            MessageLog.Add("You have no clear strike there.");
            if (_inputState == InputState.DialogueOpen)
            {
                _inputState = InputState.Normal;
                ExitCenteredPopupOverlayViewToGameplay();
            }
            return true;
        }

        void ResolveGuestStrike(GuestStrike strike, Entity target, bool confirmed)
        {
            _guestStrike = null;
            _inputState = InputState.Normal;
            ExitCenteredPopupOverlayViewToGameplay();
            if (!confirmed) MessageLog.Add("You hold your blow.");
            else if (!strike.Current(this, target)) MessageLog.Add("The situation changed. Choose your target again.");
            else if (strike.Kind == ContactKind.Deliberate) ExecuteAttackOnNPC(target);
            else StrikeContact(target);
            TryOpenAnnouncement();
        }

        void StrikeContact(Entity target)
        {
            CombatSystem.PerformMeleeAttack(PlayerEntity, target, CurrentZone, _combatRng);
            EndTurnAndProcess();
        }
    }
}
