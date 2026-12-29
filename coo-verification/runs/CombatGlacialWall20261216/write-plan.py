from pathlib import Path
import shutil,subprocess
d=Path(__file__).parent
rec=Path('Docs/Verification/MachineSystems/CombatGlacialWall20261216')
ref='[Play record, screenshots and limits](Verification/MachineSystems/CombatGlacialWall20261216/README.md).'
title='## December 16 · Where will Glacial Wall leave a gap?'
entries={
'MACHINE-SYSTEMS-DESIGN':"A caster sees the three places ice could form in each direction. Read left and right facing the cast. A creature keeps its space. Stone on the approach stops the cast, while stone on the side clips one end. Aim uses visible body cells and resolution checks the live board again. When a wall enters, leaves, moves or changes shape, refresh sight for the stationary traveler on the next world frame. Ordinary actor movement still uses local painting.",
'WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP':"At North Works a snake could pass between two sections of ice and spring a trap. Three sections broke sight and made the snake go around. Retreating without casting saved the cooldown and let the trap do the work. The preview describes where ice can form, without promising safety.",
'MACHINE-SYSTEMS-EXECUTION-PLAN':"Glacial Wall now previews all eight directions, explains a blocked cast and counts sections. A failed Continue comparison exposed stale sight through new walls. Zone wall changes now refresh distant visibility without waiting for a player step. Private Mac only. The original traveler’s four save hashes matched. The three older spell showcase and catalog failures reproduced at a57ce379d. Check confusion next.",
'PLAYER-ACTION-AUDIT-PLAN':"**Attempt.** Decide whether a wall buys time to retreat. **Before.** Focus showed grass. Two separated sections read as a continuous width. A center pillar failed without a reason. The traveler could still see snakes behind a new wall until moving or reloading. **Change.** Aim forecasts three places per direction using sight alone. Casting checks the actual line. A zone change to wall positions also refreshes the view beyond them. **Example.** In the center gap a snake ran onto an armed trap. Behind a full wall it vanished from view and came around the south end. **Coverage.** Keyboard, mouse hotbar, controller direction, occupied and clipped slots, diagonal, cancellation, alternate retreat, meltwater, isolated Continue and an existing traveler copy. Synchronous callbacks before the next frame and live edits to wall tags are separate questions."
}
previous='## December 16 · Step aside as soon as the chase ends'
paths=[]
for name,body in entries.items():
 p=Path('Docs')/(name+'.md');s=p.read_text();paths.append(str(p))
 assert subprocess.check_output(['git','show','HEAD:'+str(p)])==p.read_bytes()
 section=title+'\n\n'+body+' '+ref+'\n\n'
 assert title not in s
 if name.startswith('PLAYER'):
  a=s.index('## Next combat checks');b=s.index(previous,a)
  assert 'Glacial Wall' in s[a:b]
  s=s[:a]+'''## Next combat checks

Will a confused traveler follow my next step? Can I slip past a confused enemy? Compare what the condition reader says with actual control, defense and special behavior. Test repeat exposure, recovery or relief, then Continue. Keep the older spell showcase failures separate.

'''+section+s[b:]
 else:
  assert s.startswith(previous)
  s=section+s
 p.write_text(s)
rec.mkdir(exist_ok=False)
for src,dst in [('live-center/aim','01-east-gap'),('live-center/cast','02-sprung-trap'),('before-sight/still','03-stale-sight'),('live-clear/cast','04-blocked-sight'),('live-thaw-again/melt','05-thaw')]:
 shutil.copyfile(d/(src+'.png'),rec/(dst+'.png'))
shutil.copyfile(d/'receipt.md',rec/'README.md')
files=(d/'owned').read_text().splitlines()+paths+sorted(str(f) for f in rec.iterdir())
assert len(files)==16
(d/'all').write_text('\n'.join(files)+'\n')
