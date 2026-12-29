from pathlib import Path
import shutil, subprocess, xml.etree.ElementTree as ET
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatShadow20261216')
link='[Play record and screenshots](Verification/MachineSystems/CombatShadow20261216/README.md).'
title='## December 16 · Stay clear until the dive ends'
prior='## December 16 · Who is safe under the cloth?'
texts={
'MACHINE-SYSTEMS-DESIGN':'A visible danger on the ground should be readable even when an actor covers the sprite. Look and Examine now check the same marked position and overhead cover as a dive. The warning does not identify a hidden source. Machine dependencies and acceptance remain unchanged.',
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':'South of the First Tent the player can inspect the shadow underfoot, step off it and check when it clears. Stepping away and immediately returning can still be fatal. This is a combat cue change. All 45 acceptance states remain unchanged.',
'MACHINE-SYSTEMS-EXECUTION-PLAN':'A sky-sari marked the traveler during the hunted guest incident. Waiting was fatal. Returning drew a dive that could hit or miss. Staying away left 29 HP. Look now reports the active mark, and the immediate message explains when to move. PASSCOUNT focused passes, one opt-in skip, private Mac and traveler copy. Public build remains fbe40f122.',
'PLAYER-ACTION-AUDIT-PLAN':'**Attempt.** Read the danger underfoot after Continue. **Before.** The traveler hid the shadow and Look showed only thirst. **Change.** The new message says to move off and stay clear. The current tile warning stays on the mark, clears after the dive and respects visibility. **Example.** East twice left 29 HP. Waiting was fatal. Stepping back drew the dive, including one miss. **Coverage.** Both bird types tested natively. Ordinary bird in private play, a fresh mark, Continue, separate traveler copy and PASSCOUNT focused passes with one opt-in skip. The old fire test now checks preview intensity and applied duration separately.'}
root=ET.parse(d/'revised.xml').getroot()
assert root.get('failed')=='0' and root.get('skipped')=='1' and int(root.get('passed'))>=319
passes=root.get('passed')
def check(name,*terms):
 s=(d/name).read_text()
 for word in terms:assert word in s,(name,word)
check('revised-fresh/loaded.txt','Move off this spot')
check('revised-evade/self.txt','tick=4020')
check('revised-evade/clear.txt','at=20,0 tick=4040 hp=29','Talons close on empty ground.')
check('revised-wait/turn2.txt','You are dead.','drops out of the sky onto you!')
check('test-return/turn2.txt','You are dead.','drops out of the sky onto you!')
check('revised-return/turn2.txt','sky-sari misses you!','drops out of the sky onto you!','tick=4040 hp=29')
check('revised-play.log','Verified original save 24337 11/43 32','4 save hashes match')
notes={}
for k,v in texts.items():
 p=Path('Docs')/(k+'.md');s=p.read_text();assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 a=s.index(prior)
 if k.startswith('PLAYER'):
  lead=s[:s.index('## Next combat checks')]+'''## Next combat checks

Check a refused target in an adjacent skill such as Rend Armor. Compare the intended result, actual effect, cost and explanation. Revisit a separate reputation message at the cap after a combat rescue.

'''
 else:assert a==0;lead=''
 notes[p]=lead+title+'\n\n'+v.replace('PASSCOUNT',passes)+' '+link+'\n\n'+s[a:]
shots=[('../CombatGuest20261216/shadow-evade/self','01-before'),('revised-evade/self','02-on-mark'),('revised-evade/mark','03-stepped-off'),('revised-evade/clear','04-clear'),('revised-fresh/loaded','05-new-mark')]
body=(d/'record.body').read_text().replace('PASSCOUNT',passes)
for s,n in shots:assert (d/(s+'.png')).is_file() and n+'.png' in body
rec.mkdir(exist_ok=False)
for s,n in shots:shutil.copyfile(d/(s+'.png'),rec/(n+'.png'))
for p,s in notes.items():p.write_text(s)
(rec/'README.md').write_text(body)
files=(d/'owned').read_text().splitlines()+[str(p) for p in notes]+sorted(str(p) for p in rec.iterdir())
assert len(files)==14
(d/'all').write_text('\n'.join(files)+'\n')
