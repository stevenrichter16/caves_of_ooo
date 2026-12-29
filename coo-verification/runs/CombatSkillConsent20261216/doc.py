from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatSkillConsent20261216')
link='[Play record and screenshots](Verification/MachineSystems/CombatSkillConsent20261216/README.md).'
title='## December 16 · How much armor actually changed?'
prior='## December 16 · Stay clear until the dive ends'
texts={
'MACHINE-SYSTEMS-DESIGN':'The equipment screen and temporary armor losses share the range over real hit locations. Show the immediate change when observed and the current value separately from the remaining penalty. A creature already at zero can still receive an effect. A refused effect cannot spend a skill whose sole result was that effect. A completed attack with a secondary effect keeps its cost.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'At the frost trap, the northern sari-snake has no protection to lose. The player can inspect the live penalty, see why no armor fell and recover the same combat state after Continue. No new ability or machine dependency.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'Rend Armor and the shared armor messages verified in private Mac play. Three effect reloads, mouse and simulated controller, a controlled refusal and retry, PASSCOUNT focused passes and one skip. The traveler copy retained its equipment and progress. Public Mac remains at fbe40f122.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Use Rend Armor beside two sari-snakes. **Before.** Zero armor still cracked. A forced refusal cost the turn and cooldown. **Change.** Report current protection, actual loss and the timed penalty separately. Refusing the sole effect leaves the action ready. **Example.** Two armor fell to zero. A refused cast left 3820 unchanged and the retry advanced once to 3830. **Coverage.** Nine, two and zero armor, stacking, visible and hidden owners, cancel, empty direction and missing equipment. The refusal used a test listener. **Next.** Check reputation after defending a guest at the limit.'}
root=ET.parse(d/'label.xml').getroot()
assert root.get('failed')=='0' and root.get('skipped')=='1' and int(root.get('passed'))>=674
passes=root.get('passed')
def check(name,*terms):
 s=(d/name).read_text()
 for term in terms:assert term in s,(name,term)
check('before-natural/cast.txt',"armor cracks!")
check('before-veto/cast.obs','3830 ','cd=29','hp=14 av=9 stacks= cd=')
check('verified-pointer/north.txt','cue=DirectionOnly 40,11 tick=3820')
check('verified-pointer/confirmed.obs','3830 ','cd=29','hp=14 av=3 stacks=3')
check('verified-low/cast.txt','loses 2 AV for 6 turns')
check('verified-natural/look.txt','Now 0 AV.', 'already at 0 AV')
check('verified-stack/cast.txt','6 more AV for 10 turns')
check('verified-stack/cast.obs','Now 1 AV. Armor penalty up to 8 AV for 9 turns.')
check('verified-veto/cast.txt','You can still act.')
check('verified-veto/retry.obs','3830 ','cd=29','hp=14 av=3 stacks=3')
check('verified-missing/cast.txt','You need an axe')
check('verified-empty/cast.txt','No visible target')
for s in ['veto','cancel','missing','empty']:
 p=d/('verified-'+s)
 assert (p/'ready.obs').read_bytes()==(p/('cancel.obs' if s=='cancel' else 'cast.obs')).read_bytes(),s
for s in ['natural','low','stack']:
 assert (d/('verified-'+s)/'cast.obs').read_bytes()==(d/('recheck-'+s)/'loaded.obs').read_bytes(),s
check('verified-plays.log','Verified original save 24337 11/43 32','4 save hashes match')
check('last.log','Verified original save 24337 11/43 32','4 save hashes match')
assert (d/'label-natural/cast.obs').read_bytes()==(d/'label-reload/loaded.obs').read_bytes()
assert (d/'verified-stack/cast.obs').read_bytes()==(d/'prior-continue/loaded.obs').read_bytes()
notes={}
for k,v in texts.items():
 p=Path('Docs')/(k+'.md');s=p.read_text();assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 a=s.index(prior)
 if k.startswith('PLAYER'):
  lead=s[:s.index('## Next combat checks')]+'''## Next combat checks

Check the reward for defending a guest when faction standing has already reached its limit. Compare losses at the floor and a partial gain.

'''
 else:assert a==0;lead=''
 notes[p]=lead+title+'\n\n'+v.replace('PASSCOUNT',passes)+' '+link+'\n\n'+s[a:]
shots=[('before-natural/cast','01-before'),('label-natural/cast','02-zero'),('verified-low/look','03-low'),('verified-stack/look','04-stacked'),('verified-veto/cast','05-refusal')]
body=(d/'record.body').read_text().replace('PASSCOUNT',passes)
for s,n in shots:assert (d/(s+'.png')).is_file() and n+'.png' in body
rec.mkdir(exist_ok=False)
for s,n in shots:shutil.copyfile(d/(s+'.png'),rec/(n+'.png'))
for p,s in notes.items():p.write_text(s)
(rec/'README.md').write_text(body)
files=(d/'owned').read_text().splitlines()+[str(p) for p in notes]+sorted(str(p) for p in rec.iterdir())
assert len(files)==19
(d/'all').write_text('\n'.join(files)+'\n')
