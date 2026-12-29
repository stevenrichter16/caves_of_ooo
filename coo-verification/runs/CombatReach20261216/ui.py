from pathlib import Path
base=Path('Assets/Scripts/Presentation/Input')
p=base/'InputHandler.cs'
s=p.read_text().replace('using CavesOfOoo.Diagnostics;','using CavesOfOoo.Diagnostics;\nusing CavesOfOoo.Skills;')
a=s.index('        private void ResolveAbilityCommand(')
b=s.index('            var cmd = GameEvent.New(ability.Command);',a)
s=s[:a]+'''        // A direction is not consent to attack a friendly contact. Preserve the
        // original skill and both physical cells until the player answers.
        private sealed class PendingSkillAttack
        {
            public Entity Actor;
            public Zone Zone;
            public Cell Source, Contact;
            public ActivatedAbility Ability;
            public BaseSkillPart Skill;
            public string Command;
        }

        private PendingSkillAttack _skillAttack;

        private void CancelDirectionalAttack(string message)
        {
            _pendingAbility = null;
            _inputState = InputState.Normal;
            MessageLog.Add(message);
            SyncHotbarState();
        }

        private void ResolveAbilityCommand(ActivatedAbility ability, Cell sourceCell, int dx, int dy, Cell targetCell)
        {
            if (ability == null || sourceCell == null || CurrentZone == null) return;
            var skills = PlayerEntity?.GetPart<SkillsPart>();
            if (skills != null && skills.FindCommandSkill(ability.Command, out var registered) is IAdjacentAttackSkill attack)
            {
                if (registered != ability || !ability.IsUsable || ability.TargetingMode != AbilityTargetingMode.AdjacentCell
                    || CurrentZone.GetEntityCell(PlayerEntity) != sourceCell || targetCell == null)
                {
                    CancelDirectionalAttack("Choose the skill and direction again.");
                    return;
                }
                var target = SkillCombatHelpers.FindAdjacentSkillTarget(PlayerEntity, CurrentZone, targetCell, out _);
                if (!WorldResourceActions.DisclosedGroundOccupant(target, CurrentZone, targetCell))
                {
                    CancelDirectionalAttack("No visible target there.");
                    return;
                }
                // Let the original skill explain a missing requirement for free.
                if (!FactionManager.IsHostile(PlayerEntity, target) && attack.CanAttemptAttack(PlayerEntity, target))
                {
                    _skillAttack = new PendingSkillAttack
                    {
                        Actor = PlayerEntity, Zone = CurrentZone, Source = sourceCell, Contact = targetCell,
                        Ability = ability, Command = ability.Command, Skill = (BaseSkillPart)attack
                    };
                    OpenAttackConfirmation(target);
                    return;
                }
            }
            DispatchAbilityCommand(ability, sourceCell, dx, dy, targetCell);
        }

        private void ResolveSkillAttackConfirmation(bool confirmed, Entity expected)
        {
            var request = _skillAttack;
            _skillAttack = null;
            ExitCenteredPopupOverlayViewToGameplay();
            if (!confirmed)
            {
                CancelDirectionalAttack("You decide against it.");
                return;
            }

            var skills = PlayerEntity?.GetPart<SkillsPart>();
            if (PlayerEntity != request.Actor || CurrentZone != request.Zone || skills == null
                || CurrentZone.GetEntityCell(PlayerEntity) != request.Source
                || _pendingAbility != request.Ability || !request.Ability.IsUsable
                || request.Ability.Command != request.Command || request.Ability.TargetingMode != AbilityTargetingMode.AdjacentCell
                || skills.FindCommandSkill(request.Command, out var registered) != request.Skill || registered != request.Ability
                || !WorldResourceActions.DisclosedGroundOccupant(expected, CurrentZone, request.Contact)
                || SkillCombatHelpers.FindAdjacentSkillTarget(PlayerEntity, CurrentZone, request.Contact, out _) != expected
                || FactionManager.IsHostile(PlayerEntity, expected))
            {
                CancelDirectionalAttack("The situation changed. Choose your target again.");
                return;
            }

            // Never fall through to the dialogue attack. The original command
            // owns equipment checks, provocation, effects, time and cooldown.
            DispatchAbilityCommand(request.Ability, request.Source, request.Contact.X - request.Source.X,
                request.Contact.Y - request.Source.Y, request.Contact);
        }

        private void DispatchAbilityCommand(ActivatedAbility ability, Cell sourceCell, int dx, int dy, Cell targetCell)
        {
'''+s[b:]
a=s.index('            if(_vaultAttackConfirmation)')
s=s[:a]+'''            if (_skillAttack != null)
            {
                ResolveSkillAttackConfirmation(confirmed, target);
                return;
            }
'''+s[a:]
a=s.index('        private void RenderAttackConfirmation(Entity target)')
s=s[:a]+'''        private string AttackQuestion(Entity target)
        {
            string name = target != null ? target.GetDisplayName() : "this creature";
            return _skillAttack == null ? $"Attack {name}?" : $"Use {GetAbilityDisplayName(_skillAttack.Ability)} on {name}?";
        }

'''+s[a:]
s=s.replace('''            string name = target != null ? target.GetDisplayName() : "this creature";
            string prompt = "Really attack " + name + (NativeGamepadInput.IsConnected ? "? (A yes / B no)" : "? (y/n)");''','''            string prompt = AttackQuestion(target) + (NativeGamepadInput.IsConnected ? " (A yes / B no)" : " (y/n)");''')
p.write_text(s)
p=base/'InputHandler.LedgerModals.cs'
s=p.read_text().replace('''            string name = target != null ? target.GetDisplayName() : "this creature";
            _attackLedger.Label(new Rect(24, 74, 576, 47), $"Attack {name}?", LInk, 22, fit: true);''','''            _attackLedger.Label(new Rect(24, 74, 576, 47), AttackQuestion(target), LInk, 22, fit: true);''')
p.write_text(s)

