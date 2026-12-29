from pathlib import Path
p=Path('Assets/Tests/EditMode/Gameplay/Skills/Wsp6IntegrationTests.cs')
s=p.read_text()
s=s.replace('''        [Test]
        public void SlamStunsTarget_ThenStunBlocksActionOnRealBeginTakeAction()''','''        [TestCase(true)]
        [TestCase(false)]
        public void SlamStunsTarget_ThenStunBlocksActionOnRealBeginTakeAction(bool visible)''')
a=s.index('            // Now fire BeginTakeAction', s.index('public void SlamStunsTarget_Then'))
s=s[:a]+'''            // Observe the actual landing square. The stun still blocks an unseen
            // NPC, but only visible subjects should disclose the skipped action.
            zone.GetEntityCell(defender).IsVisible = visible;
            defender.GetPart<RenderPart>().Visible = true;
            MessageLog.Clear();

'''+s[a:]
a=s.index('            // Sanity: the message-log carries the "cannot act" line.')
b=s.index('\n        }',a)
s=s[:a]+'''            int reports = 0;
            foreach (var msg in MessageLog.GetRecent(20))
                if (msg.Contains("stunned and cannot act")) reports++;
            Assert.AreEqual(visible ? 1 : 0, reports);'''+s[b:]
p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Skills/SkillCombatHelpers.cs')
s=p.read_text()
a=s.index('    /// <summary>')
s=s[:a]+'''    // Transient player input only. Nothing about targeting is written to a save.
    // Check again inside the command event because earlier Parts may change the
    // occupant, grant equipment or change relationships during dispatch.
    internal sealed class AdjacentAttackIntent
    {
        public readonly Entity Actor, Target;
        public readonly Zone Zone;
        public readonly Cell Source, Contact;
        public readonly ActivatedAbility Ability;
        public readonly string Command;
        readonly IAdjacentAttackSkill skill;
        readonly bool hostile, ready;
        public bool NeedsConfirmation => !hostile && ready;

        public AdjacentAttackIntent(Entity actor, Zone zone, Cell source, Cell contact, Entity target,
            ActivatedAbility ability, IAdjacentAttackSkill attack)
        {
            Actor = actor;
            Zone = zone;
            Source = source;
            Contact = contact;
            Target = target;
            Ability = ability;
            Command = ability.Command;
            skill = attack;
            hostile = FactionManager.IsHostile(actor, target);
            ready = attack.CanAttemptAttack(actor, target);
        }

        public bool IsCurrent(Entity actor, Zone zone, string command, Cell source, Cell contact)
        {
            if (actor != Actor || zone != Zone || command != Command || Source != source || Contact != contact
                || zone.GetEntityCell(actor) != source || Ability.Command != Command || !Ability.IsUsable
                || Ability.TargetingMode != AbilityTargetingMode.AdjacentCell) return false;
            var skills = actor.GetPart<SkillsPart>();
            return skills != null && ReferenceEquals(skills.FindCommandSkill(Command, out var entry), skill)
                && entry == Ability && WorldResourceActions.DisclosedGroundOccupant(Target, zone, contact)
                && SkillCombatHelpers.FindAdjacentSkillTarget(actor, zone, contact, out _) == Target
                && hostile == FactionManager.IsHostile(actor, Target) && ready == skill.CanAttemptAttack(actor, Target);
        }
    }

'''+s[a:]
p.write_text(s)
p=Path('Assets/Scripts/Gameplay/Skills/SkillsPart.cs')
s=p.read_text()
a=s.index('            // Route to the skill-command dispatcher.')
s=s[:a]+'''            var intent = e.GetParameter<AdjacentAttackIntent>("AdjacentAttackIntent");
            if (intent != null && !intent.IsCurrent(ParentEntity, zone, e.ID, sourceCell, targetCell))
            {
                MessageLog.Add("The situation changed. Choose your target again.");
                return false; // Stop propagation without marking the action paid.
            }

'''+s[a:]
p.write_text(s)
p=Path('Assets/Scripts/Presentation/Input/InputHandler.cs')
s=p.read_text()
a=s.index('        // A direction is not consent')
b=s.index('        private void CancelDirectionalAttack',a)
s=s[:a]+'''        private AdjacentAttackIntent _skillAttack;

'''+s[b:]
s=s.replace('            var skills = PlayerEntity?.GetPart<SkillsPart>();\n            if (skills != null && skills.FindCommandSkill', '''            AdjacentAttackIntent intent = null;
            var skills = PlayerEntity?.GetPart<SkillsPart>();
            if (skills != null && skills.FindCommandSkill''')
a=s.index('                if (!FactionManager.IsHostile(PlayerEntity, target) && attack.CanAttemptAttack')
b=s.index('                    OpenAttackConfirmation(target);',a)
s=s[:a]+'''                intent = new AdjacentAttackIntent(PlayerEntity, CurrentZone, sourceCell, targetCell, target, ability, attack);
                if (intent.NeedsConfirmation)
                {
                    _skillAttack = intent;
'''+s[b:]
s=s.replace('            DispatchAbilityCommand(ability, sourceCell, dx, dy, targetCell);','            DispatchAbilityCommand(ability, sourceCell, dx, dy, targetCell, intent);')
a=s.index('            var skills = PlayerEntity?.GetPart<SkillsPart>();',s.index('        private void ResolveSkillAttackConfirmation'))
b=s.index('            {\n                CancelDirectionalAttack("The situation changed.',a)
s=s[:a]+'''            if (expected != request.Target || _pendingAbility != request.Ability
                || !request.IsCurrent(PlayerEntity, CurrentZone, request.Command, request.Source, request.Contact))
'''+s[b:]
s=s.replace('request.Contact.Y - request.Source.Y, request.Contact);','request.Contact.Y - request.Source.Y, request.Contact, request);')
s=s.replace('''        private void DispatchAbilityCommand(ActivatedAbility ability, Cell sourceCell, int dx, int dy, Cell targetCell)
        {
            var cmd = GameEvent.New(ability.Command);''','''        private void DispatchAbilityCommand(ActivatedAbility ability, Cell sourceCell, int dx, int dy, Cell targetCell,
            AdjacentAttackIntent intent)
        {
            var cmd = GameEvent.New(ability.Command);
            if (intent != null) cmd.SetParameter("AdjacentAttackIntent", (object)intent);''')
p.write_text(s)

