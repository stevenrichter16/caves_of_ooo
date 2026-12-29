from pathlib import Path
s=Path('Assets/Scripts/Gameplay/Skills')
ih=Path('Assets/Scripts/Presentation/Input/InputHandler.cs')
for p in [ih,s/'SkillsPart.cs',s/'SkillCombatHelpers.cs',s/'Cryomancy_Frostbind.cs']:
 x=p.read_text().replace('IAdjacentAttackSkill','IDirectedAttackSkill').replace('AdjacentAttackIntent','DirectedAttackIntent')
 p.write_text(x)
p=s/'SkillCombatHelpers.cs'
x=p.read_text().replace('A direct attack on the creature returned by FindAdjacentSkillTarget.', 'A direct attack on one specific creature, either adjacent or first in reach.')
a=x.index('    public abstract class AdjacentWeaponSkill')
x=x[:a]+'''    public interface IReachAttackSkill : IDirectedAttackSkill
    {
        int MeleeReach { get; }
        string MissingRequirement(Entity actor);
    }

'''+x[a:]
a=x.index('        public readonly Cell Source, Contact;')
x=x[:a]+'''        // A line action has no selected cell. Keep its direction distinct from
        // the impact square, which may be two or more unit steps away.
        public readonly Cell Source, Selection, Contact;
        public readonly int DX, DY;
'''+x[x.index('        public readonly ActivatedAbility Ability;',a):]
x=x.replace('public DirectedAttackIntent(Entity actor, Zone zone, Cell source, Cell contact, Entity target,','private DirectedAttackIntent(Entity actor, Zone zone, Cell source, Cell selection, int dx, int dy, Cell contact, Entity target,')
x=x.replace('            Source = source;','''            Source = source;
            Selection = selection;
            DX = dx;
            DY = dy;''')
a=x.index('        public bool IsCurrent(')
b=x.index('\n    }\n',a)
x=x[:a]+'''        public static DirectedAttackIntent Choose(Entity actor, Zone zone, Cell source, Cell selection, int dx, int dy,
            ActivatedAbility ability, IDirectedAttackSkill skill, out string reason)
        {
            reason = "Choose the skill and direction again.";
            if (zone.GetEntityCell(actor) != source || !ability.IsUsable
                || dx < -1 || dx > 1 || dy < -1 || dy > 1 || (dx == 0 && dy == 0)) return null;
            Cell contact;
            Entity target;
            if (skill is IReachAttackSkill line)
            {
                if (ability.TargetingMode != AbilityTargetingMode.DirectionLine || selection != null) return null;
                reason = line.MissingRequirement(actor);
                if (reason != null) return null;

                var trace = LineTargeting.TraceMeleeReach(zone, actor, source.X, source.Y, dx, dy, line.MeleeReach);
                contact = trace.ImpactCell;
                target = trace.HitEntity;
                reason = $"No visible target within {line.MeleeReach} cells.";
                foreach (var point in trace.Path)
                {
                    var cell = zone.GetCell(point.X,point.Y);
                    if (!cell.IsVisible || !cell.Explored) return null;
                }
                if (trace.BlockedBySolid)
                {
                    foreach (var item in contact.Occupants)
                        if (WorldResourceActions.DisclosedGroundOccupant(item, zone, contact)
                            && (item.HasTag("Solid") || item.GetPart<PhysicsPart>()?.Solid == true
                                || item.GetPart<DoorPart>()?.IsClosed == true || item.GetPart<SealedLibraryBarrierPart>()?.IsClosed == true))
                        {
                            reason = "The way is blocked.";
                            break;
                        }
                    return null;
                }
            }
            else
            {
                if (ability.TargetingMode != AbilityTargetingMode.AdjacentCell
                    || selection == null || zone.GetCell(source.X + dx, source.Y + dy) != selection) return null;
                target = SkillCombatHelpers.FindAdjacentSkillTarget(actor, zone, selection, out contact);
                reason = "No visible target there.";
            }
            if (!WorldResourceActions.DisclosedGroundOccupant(target, zone, contact)
                || !SkillCombatHelpers.IsPlacedSkillOwner(actor, zone)
                || !SkillCombatHelpers.IsPlacedSkillOwner(target, zone)) return null;
            reason = null;
            return new DirectedAttackIntent(actor, zone, source, selection, dx, dy, contact, target, ability, skill);
        }

        public bool IsCurrent(Entity actor, Zone zone, string command, Cell source, Cell selection, int dx, int dy)
        {
            if (actor != Actor || zone != Zone || command != Command || Source != source || Selection != selection
                || dx != DX || dy != DY || Ability.Command != Command) return false;
            var skills = actor.GetPart<SkillsPart>();
            if (skills == null || !ReferenceEquals(skills.FindCommandSkill(Command, out var entry), skill)
                || entry != Ability) return false;
            var now = Choose(actor, zone, source, selection, dx, dy, Ability, skill, out _);
            return now != null && now.Contact == Contact && now.Target == Target
                && now.hostile == hostile && now.ready == ready;
        }'''+x[b:]
x=x.replace('private static bool IsPlacedSkillOwner', 'internal static bool IsPlacedSkillOwner')
p.write_text(x)
p=s/'LongBlades_Lunge.cs'
x=p.read_text().replace('class LongBlades_Lunge : BaseSkillPart','class LongBlades_Lunge : BaseSkillPart, IReachAttackSkill')
a=x.index('        public override ActivatedAbilitySpec')
x=x[:a]+'''        public int MeleeReach => LUNGE_RANGE;
        static MeleeWeaponPart EquippedWeapon(Entity actor) => SkillCombatHelpers.FindEquippedWeaponOfClass(actor, "LongBlades");
        public bool CanAttemptAttack(Entity actor, Entity target) => EquippedWeapon(actor) != null;
        public string MissingRequirement(Entity actor) => EquippedWeapon(actor) == null ? MissingWeapon(actor) : null;
        static string MissingWeapon(Entity actor) => actor.GetDisplayName() + " needs a long-blade-class weapon to lunge.";

'''+x[a:]
x=x.replace('var weapon = SkillCombatHelpers.FindEquippedWeaponOfClass(actor, "LongBlades");','var weapon = EquippedWeapon(actor);')
x=x.replace('MessageLog.Add(actor.GetDisplayName() + " needs a long-blade-class weapon to lunge.");','MessageLog.Add(MissingWeapon(actor));')
a=x.index('            // Line-trace LUNGE_RANGE')
b=x.index('            var trace =',a)
x=x[:a]+'''            // Use the same first contact as the player preview, including
            // occupied footprint cells, loose gear and movement blockers.
'''+x[b:]
p.write_text(x)
p=s/'SkillsPart.cs'
p.write_text(p.read_text().replace('!intent.IsCurrent(ParentEntity, zone, e.ID, sourceCell, targetCell)', '!intent.IsCurrent(ParentEntity, zone, e.ID, sourceCell, targetCell, dx, dy)'))
x=ih.read_text()
a=x.index('                if (registered != ability || !ability.IsUsable')
b=x.index('                if (intent.NeedsConfirmation)',a)
x=x[:a]+'''                if (registered != ability)
                {
                    CancelDirectionalAttack("Choose the skill and direction again.");
                    return;
                }
                intent = DirectedAttackIntent.Choose(PlayerEntity, CurrentZone, sourceCell, targetCell, dx, dy,
                    ability, attack, out var reason);
                if (intent == null)
                {
                    CancelDirectionalAttack(reason);
                    return;
                }
'''+x[b:]
x=x.replace('                    _skillAttack = intent;\n                    OpenAttackConfirmation(target);','                    _skillAttack = intent;\n                    OpenAttackConfirmation(intent.Target);')
x=x.replace('request.Command, request.Source, request.Contact)', 'request.Command, request.Source, request.Selection, request.DX, request.DY)')
x=x.replace('''DispatchAbilityCommand(request.Ability, request.Source, request.Contact.X - request.Source.X,
                request.Contact.Y - request.Source.Y, request.Contact, request);''','''DispatchAbilityCommand(request.Ability, request.Source, request.DX, request.DY, request.Selection, request);''')
ih.write_text(x)

p=Path('Assets/Tests/EditMode/Presentation/Input/VaultCursorInputTests.cs')
x=p.read_text();a=x.index('        [Test] public void ReachKeepsMissingEquipmentRefusal')
p.write_text(x[:a]+'''        [TestCase("dark")] [TestCase("concealed")] [TestCase("concealed blocker")]
        public void ReachCannotLookPastAnUndisclosedFirstCell(string kind)
        {
            if (kind == "dark") East.IsVisible = false;
            else
            {
                var hidden = AbilityClarityTestSupport.Actor("unknown");
                hidden.Tags.Remove("Player");
                if (kind == "concealed blocker")
                {
                    hidden.Tags.Remove("Creature");
                    hidden.GetPart<PhysicsPart>().Solid = true;
                }
                hidden.GetPart<RenderPart>().Visible = false;
                zone.AddEntity(hidden,11,10);
            }
            Reach(1,0,2);
            Unspent();
            Assert.AreEqual("No visible target within 2 cells.",MessageLog.GetLast());
        }

        [Test] public void ReachCanSelectADisclosedEdgeWithHiddenAnchor()
        {
            zone.RemoveEntity(other);
            other.AddPart(new SpatialFootprintPart { CellsRaw = "0,0;-1,0" });
            Assert.True(zone.AddEntity(other,13,10));
            zone.GetCell(13,10).IsVisible = false;
            zone.GetCell(12,10).IsVisible = zone.GetCell(12,10).Explored = true;
            Equip(actor,"LongBlades");
            Assert.True(actor.GetPart<SkillsPart>().AddSkill(new LongBlades_Lunge()));
            ability = actor.GetPart<ActivatedAbilitiesPart>().GetAbilityBySlot(0);
            Call("TryActivateAbility",0);
            Call("ResolveAbilityCommand",ability,zone.GetEntityCell(actor),1,0,null);
            Unspent("AwaitingAttackConfirm");
            Call("ResolveAttackConfirmation",false);
            Unspent();
        }

'''+x[a:])
