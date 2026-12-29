from pathlib import Path
d=Path(__file__).parent
tests,keys,projectile,ember,draw,line,cell,hot,ledger,classic,sidebar,renderer,inp,pad,snapshot=map(Path,(d/'owned').read_text().splitlines())
def sub(path,old,new,count=1):
 s=path.read_text();assert s.count(old)==count,(path,old[:30],s.count(old));path.write_text(s.replace(old,new))
s=tests.read_text();i=s.index('            var method = typeof(CavesOfOoo.Rendering.SidebarStateBuilder)');j=s.index('\n        }',i)
tests.write_text(s[:i]+'            return CavesOfOoo.Rendering.SidebarStateBuilder.BuildSpellFocus(caster, zone, ability);'+s[j:])
s=line.read_text();line.write_text(s[:s.index('            blockedByWall = false;')]+(d/'line.txt').read_text())
sub(cell,'''        public bool IsSolid()
        {
            if (MorrowfastSceneRuntime.BlockingOwner(this) != null) return true;
            for (int i = 0; i < Occupants.Count; i++)
            {
                if (Occupants[i].HasTag("Solid") || Occupants[i].GetPart<DoorPart>()?.IsClosed == true || Occupants[i].GetPart<SealedLibraryBarrierPart>()?.IsClosed == true)
                    return true;
            }
            return false;
        }''','''        public bool IsSolid() => IsSolid(visibleOnly: false);

        internal static bool IsVisibleOccupant(Entity entity)
        {
            var anchor = entity?.SpatialZone?.GetEntityCell(entity);
            return anchor != null && anchor.IsVisible && anchor.Explored
                && entity.GetPart<RenderPart>()?.Visible == true;
        }

        internal bool IsSolid(bool visibleOnly)
        {
            var owner = MorrowfastSceneRuntime.BlockingOwner(this);
            if (owner != null && (!visibleOnly || IsVisibleOccupant(owner))) return true;
            var occupants = Occupants;
            for (int i = 0; i < occupants.Count; i++)
            {
                var entity = occupants[i];
                if (visibleOnly && !IsVisibleOccupant(entity)) continue;
                if (entity.HasTag("Solid") || entity.GetPart<DoorPart>()?.IsClosed == true
                    || entity.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true)
                    return true;
            }
            return false;
        }''')
sub(projectile,'namespace CavesOfOoo.Skills\n{','''namespace CavesOfOoo.Skills
{
    /// <summary>Opt in only when the first elemental contact stops the spell.
    /// Piercing lines, ground effects and chains have different rules.</summary>
    public interface IFirstContactSpell
    {
        string FirstContactHint { get; }
    }
''')
for f,hint in [(projectile,'Misses cost a turn.'),(ember,'No target, no turn spent.'),(draw,'Needs a corroding target.')]:
 sub(f,': SpellSkillPart\n    {',': SpellSkillPart, IFirstContactSpell\n    {\n        public string FirstContactHint => "'+hint+'";')
sub(projectile,'MessageLog.Add(actor.GetDisplayName() + " " + ImpactVerb + " " +','''string subject = actor.HasTag("Player") ? "Your " + DisplayName : actor.GetDisplayName();
                    MessageLog.Add(subject + " " + ImpactVerb + " " +''')
sub(sidebar,'using CavesOfOoo.Core;','using CavesOfOoo.Core;\nusing CavesOfOoo.Skills;')
sub(sidebar,'        public static SidebarSnapshot Build(',(d/'focus.txt').read_text()+'        public static SidebarSnapshot Build(')
sub(renderer,'                    PlayerEntity, CurrentZone, _currentLookSnapshot,','''                    PlayerEntity, CurrentZone, _currentLookSnapshot ??
                        SidebarStateBuilder.BuildSpellFocus(PlayerEntity, CurrentZone, _pendingHotbarAbility),''')
sub(snapshot,'            int pendingSlot)','            int pendingSlot,\n            bool unboundTargeting = false)')
sub(snapshot,'            PendingSlot = pendingSlot;', '''            PendingSlot = pendingSlot;
            IsTargeting = pendingSlot >= 0 || unboundTargeting;''')
sub(snapshot,'        public int PendingSlot { get; }','        public int PendingSlot { get; }\n        public bool IsTargeting { get; }')
sub(hot,'? "Move cursor  [Enter] vault  [Esc] cancel" : "[] cycle  [Enter] cast";','''? "Move cursor  [Enter] vault  [Esc] cancel"
                : pendingAbility != null ? "Direction keys  Cast now   [Esc] Cancel" : "[] cycle  [Enter] cast";''')
sub(hot,'            if (_cachedSnapshot != null && _cachedSnapshot.SelectedSlot == selectedSlot &&','''            bool unbound = pendingAbility != null && pendingSlot < 0;
            string unboundText = unbound ? pendingAbility.DisplayName + " | AIM" : null;
            if (_cachedSnapshot != null && _cachedSnapshot.SelectedSlot == selectedSlot &&
                (!unbound || _cachedSnapshot.SummaryText == unboundText) &&''')
sub(hot,'string summaryText = BuildSummaryText(slots, summarySlot);','string summaryText = unboundText ?? BuildSummaryText(slots, summarySlot);')
sub(hot,'                pendingSlot);','                pendingSlot, unbound);')
sub(ledger,'snapshot.PendingSlot >= 0','snapshot.IsTargeting',3)
sub(ledger,'Direction keys  Aim','Direction keys  Cast now')
sub(classic,'hint = snapshot.PendingSlot >= 0','hint = snapshot.IsTargeting')
sub(pad,'if (connected) StringAssert.DoesNotContain("[Enter]", ReadHint(renderer));','''if (connected || pending) StringAssert.DoesNotContain("[Enter]", ReadHint(renderer));''')
sub(pad,'            else StringAssert.Contains("[Enter]", ReadHint(renderer));','''            else StringAssert.Contains("[Enter]", ReadHint(renderer));
            if (pending && !connected) StringAssert.Contains("Cast now", ReadHint(renderer));''')
sub(inp,'''            _pendingAbility = ability;
            _inputState = InputState.AwaitingDirection;
            SyncHotbarState();
            MessageLog.Add(GetAbilityDisplayName(ability) + " - choose a direction.");''','            BeginDirectionalAbility(ability);',2)
sub(inp,'        private void HandleAwaitingDirection()','''        private void HandleAwaitingDirection()''')
sub(inp,'''        /// <summary>
        /// Handle input while awaiting a direction for ability targeting.''','''        private void BeginDirectionalAbility(ActivatedAbility ability)
        {
            _pendingAbility = ability;
            _inputState = InputState.AwaitingDirection;
            SyncHotbarState();
            MessageLog.Add(GetAbilityDisplayName(ability) + (NativeGamepadInput.IsConnected
                ? " - aim, then confirm." : " - press a direction to cast."));
        }

        /// <summary>
        /// Handle input while awaiting a direction for ability targeting.''')
