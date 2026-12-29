from pathlib import Path
import re
base=Path('Assets/Scripts/Gameplay/Skills')
p=base/'SkillCombatHelpers.cs'
s=p.read_text()
at=s.index('    /// <summary>')
s=s[:at]+'''    /// A direct attack on the creature returned by FindAdjacentSkillTarget.
    /// Check requirements without dispatching an event, spending a resource or rolling.
    /// Other uses of adjacent cells (movement, help, area effects) are separate.
    public interface IAdjacentAttackSkill
    {
        bool CanAttemptAttack(Entity actor, Entity target);
    }

    public abstract class AdjacentWeaponSkill : BaseSkillPart, IAdjacentAttackSkill
    {
        protected abstract string WeaponAttribute { get; }
        protected MeleeWeaponPart EquippedWeapon(Entity actor) =>
            SkillCombatHelpers.FindEquippedWeaponOfClass(actor, WeaponAttribute);

        public virtual bool CanAttemptAttack(Entity actor, Entity target) => EquippedWeapon(actor) != null;
    }

'''+s[at:]
p.write_text(s)
for name in 'Axe_HookAndDrag Axe_RendArmor Cudgel_Conk Cudgel_Slam Cudgel_Disarm ShortBlades_Shank ShortBlades_Backstab ShortBlades_Flurry LongBlades_FollowThrough'.split():
 p=base/(name+'.cs')
 s=p.read_text()
 m=re.search(r'SkillCombatHelpers.FindEquippedWeaponOfClass\(actor, *"(\w+)"\)',s)
 assert m,name
 s=s.replace(m[0],'EquippedWeapon(actor)')
 old='class '+name+' : BaseSkillPart\n    {'
 assert old in s
 s=s.replace(old,old.replace('BaseSkillPart','AdjacentWeaponSkill')+'\n        protected override string WeaponAttribute => "'+m[1]+'";')
 if name=='Cudgel_Disarm':
  a=s.index('            // Find the target')
  b=s.index('            if (weaponEntity == null)',a)
  helper='''        public override bool CanAttemptAttack(Entity actor, Entity target) =>
            base.CanAttemptAttack(actor, target) && HeldWeapon(target) is Entity item && !item.HasPart<SpatialFootprintPart>();

        static Entity HeldWeapon(Entity target)
        {
'''+s[a:b]+'''            return weaponEntity;
        }

'''
  s=s[:a]+'            var weaponEntity = HeldWeapon(target);\n'+s[b:]
  a=s.index('        public override bool OnCommand')
  s=s[:a]+helper+s[a:]
 p.write_text(s)
p=base/'Cryomancy_Frostbind.cs'
s=p.read_text().replace('class Cryomancy_Frostbind : SpellSkillPart\n    {','''class Cryomancy_Frostbind : SpellSkillPart, IAdjacentAttackSkill
    {
        public bool CanAttemptAttack(Entity actor, Entity target) => true;
''')
assert 'IAdjacentAttackSkill' in s
p.write_text(s)
p=base/'SkillsPart.cs'
s=p.read_text()
a=s.index('        /// <summary>\n        /// WSP3.5 — Route')
s=s[:a]+'''        // Input previews and execution must agree on the first registered owner,
        // including equipment grants and skills restored from older saves.
        internal BaseSkillPart FindCommandSkill(string command, out ActivatedAbility ability)
        {
            ability = null;
            var abilities = ParentEntity?.GetPart<ActivatedAbilitiesPart>();
            if (abilities == null || string.IsNullOrEmpty(command)) return null;
            foreach (var skill in SkillList)
            {
                if (skill == null || skill.ActivatedAbilityID == Guid.Empty) continue;
                var entry = abilities.GetAbility(skill.ActivatedAbilityID);
                if (entry == null || entry.Command != command) continue;
                ability = entry;
                return skill;
            }
            return null;
        }

'''+s[a:]
a=s.index('            for (int i = 0; i < SkillList.Count; i++)',s.index('            blocksTurnAdvance = false;'))
b=s.index('                // Cooldown gate.',a)
s=s[:a]+'''            var skill = FindCommandSkill(command, out var ability);
            if (skill != null)
            {
'''+s[b:]
p.write_text(s)

