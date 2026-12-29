from pathlib import Path
import xml.etree.ElementTree as ET
d=Path(__file__).parent
assert ET.parse(d/'red.xml').getroot().get('failed')=='16'
assert ET.parse(d/'extrared.xml').getroot().get('failed')=='1'
root=Path('Assets/Scripts/Gameplay')
def replace(p,a,b):
 p=root/p
 s=p.read_text();assert s.count(a)==1,(p,a)
 p.write_text(s.replace(a,b))
replace('Effects/EffectDescriber.cs','''                    return "Berserk - lashing out at anything near" + ForTurns(bz.Duration) + ".";''','''                {
                    bool strength = bz.Owner == null || bz.Owner.GetStat("Strength") != null;
                    bool dodge = bz.Owner == null || bz.Owner.GetStat("DV") != null;
                    string modifiers = strength ? $" +{BerserkEffect.STR_BONUS} Strength" : "";
                    if (dodge) modifiers += (strength ? ", " : " ") + $"-{BerserkEffect.DV_PENALTY} dodge";
                    if (modifiers.Length > 0) modifiers += ".";
                    return "Berserk" + ForTurns(bz.Duration) + "." + modifiers + " No forced attacks.";
                }''')
b='Effects/Concrete/BerserkEffect.cs'
replace(b,'ReportOnset(target,','ReportObservedOnset(target,')
replace(b,'ReportRemoval(target.GetDisplayName()', 'ReportObservedRemoval(target, target.GetDisplayName()')
replace(b,'''                if (berserk.Duration > Duration) Duration = berserk.Duration;''','''                if (Duration != DURATION_INDEFINITE
                    && (berserk.Duration == DURATION_INDEFINITE || berserk.Duration > Duration))
                    Duration = berserk.Duration;''')
replace('Effects/Concrete/HearthAuraEffect.cs','ReportOnset(target,','ReportObservedOnset(target,')
base='Skills/BaseSkillPart.cs'
anchor='        /// <summary>\n        /// Emit a per-skill'
replace(base,anchor,'''        /// <summary>
        /// For abilities whose entire action is applying one effect to the caster.
        /// An accepted refresh counts. A refusal leaves the turn and cooldown free.
        /// Movement and attacks with secondary effects have their own costs.
        /// </summary>
        protected bool TryApplySelfEffect(SkillEventContext ctx, Effect effect, string abilityName)
        {
            var actor = ctx.Attacker;
            if (actor.ApplyEffect(effect, actor, ctx.Zone)) return true;
            EmitSkillRejectedDiag(ctx, "buff_refused");
            if (actor.HasTag("Player"))
                MessageLog.Add(abilityName + " did not take effect. You can still act.");
            return false;
        }

'''+anchor)
a='Skills/Axe_Berserk.cs'
replace(a,'''                MessageLog.Add(actor.GetDisplayName() + " needs an axe equipped to go berserk.");''','''                if (actor.HasTag("Player"))
                    MessageLog.Add("Equip an axe to use Berserk.");''')
for name,effect,label in [('Axe_Berserk','BerserkEffect(DURATION)','Berserk'),('Cryomancy_Hibernate','HibernatingEffect(HIBERNATE_DURATION)','Hibernate')]:
 p='Skills/'+name+'.cs'
 s=(root/p).read_text()
 left=s.index('            actor.ApplyEffect(' if name=='Axe_Berserk' else '            var actor = ctx.Attacker;')
 right=s.index('            return true;',left)+len('            return true;')
 replace(p,s[left:right],f'            return TryApplySelfEffect(ctx, new {effect}, "{label}");')
replace('Skills/Pyromancy_Hearthwarm.cs','''            SpellFxCapture.AffectCell(ctx.Zone, ctx.TargetCell.X, ctx.TargetCell.Y);
            ctx.Attacker.ApplyEffect(
                new HearthAuraEffect(ctx.TargetCell.X, ctx.TargetCell.Y,
                    duration: AURA_DURATION, joulesPerPulse: JOULES_PER_PULSE),
                ctx.Attacker,
                ctx.Zone);''','''            var aura = new HearthAuraEffect(ctx.TargetCell.X, ctx.TargetCell.Y,
                duration: AURA_DURATION, joulesPerPulse: JOULES_PER_PULSE);
            if (!TryApplySelfEffect(ctx, aura, "Hearthwarm")) return false;
            SpellFxCapture.AffectCell(ctx.Zone, aura.TargetX, aura.TargetY);''')
p=Path("Assets/Tests/EditMode/Gameplay/Skills/SkillActiveAbilityBehaviorTests.cs")
s=p.read_text()
j=s.index('public void Berserk_WithoutAxe_FailsWithMessage_NoEffect()')
k=s.index('            // No Axe equipped',j)
s=s[:k]+'            actor.SetTag("Player");\n'+s[k:]
s=s.replace('Expected a \'needs an axe equipped\' message in the log.', 'Expected the equipment requirement in the log.')
p.write_text(s)
