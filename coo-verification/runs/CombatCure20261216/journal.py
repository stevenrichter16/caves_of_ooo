import subprocess, json, shutil, html
from pathlib import Path
root=Path('/Users/steven/caves-of-ooo')
dv=root/'Docs/Verification/MachineSystems'
dest=Path('dist')
def git(*args):
 return subprocess.check_output(['git','-C',str(root),*args],text=True).strip()
items=[]
notes=[]
def add(id,kind,group,title,before,fix,example,captions,detail,lead):
 dir=dv/('Combat'+kind+'20261216')
 data=git('log','-1','--format=%h %cd','--date=format:%H:%M','--',str(dir)).split()
 sha,time=data
 assert len(sha)>=9 and sha in ('17744e883','48e5af6d0',(Path(__file__).parent/'pushed-commit').read_text().strip()[:9])
 files=sorted(dir.glob('*.png'))
 assert len(files)==len(captions)
 pics=[];links=[]
 for n,(src,caption) in enumerate(zip(files,captions),1):
  out='screens/%d-%d.png'%(id,n)
  assert not (dest/out).exists()
  shutil.copyfile(src,dest/out);pics.append([out,caption])
  links.append(f'<li><a href="{out}" data-src="{out}">{html.escape(caption)}</a></li>')
 items.append(dict(id=id,topic=group,title=title,before=before,fix=fix,example=example,pics=pics,lead=lead,time=time,ref=sha,build="new"))
 notes.append('<h3>In the screenshots</h3><ol>'+''.join(links)+'</ol><h3>What the test covered</h3><p>'+html.escape(detail)+'</p>')
add(158,'GlacialWall','Aim','See the gaps in Glacial Wall',
'The aiming preview described the ground. A broken wall could sound solid, and you could still see enemies through newly formed ice until you moved.',
'Aim in a direction to see where ice could form and where a gap would remain. When a wall rises, moves or melts, the view updates even if you stand still.',
'A snake in the middle blocked one section. It moved through the opening and set off a frost trap. The trap froze the snake. Both pieces of ice and the spent trap survived Continue.',
['The preview shows ice on either side of the snake and a gap in the middle.',
'The snake moves into the gap and springs the trap. Both ice sections stand.',
'Before the sight fix, two snakes were still visible through solid ice.',
'The same full wall now blocks the view immediately.',
'In a separate thaw test, both snakes come back into view as the ice melts.'],
'The North Works test supplied the spell. We compared aiming, cancelling, gaps, solid cover and thawing. In one trial a snake came around the south end. Cover can buy time without closing every approach.',0)
add(159,'Confusion','Health','Walking out of confusion vapor',
'Look suggested the traveler would stagger in random directions. A second breath could announce a recovery and immediately put the traveler back under the effect.',
'Confusion lowers Agility and dodge. You can still choose where to walk. More vapor can extend the effect without announcing another onset or cutting a longer effect short.',
'The traveler caught in a murmurpod cloud walked west with dodge 8. Walking clear and waiting out the effect restored dodge to 11 and saved the absentmint leaf.',
['The old description promised unpredictable movement. The log showed a false recovery.',
'The traveler points one square west. The gas can reach the thrower, too.',
'Look shows four turns of confusion, lower Agility and lower dodge.',
'Another step west lands where intended while confusion is still active.',
'The traveler has walked clear. Dodge is back to 11.'],
'In separate copies we supplied vapor and compared an ordinary thrown bladder, a leaf and walking in a chosen direction. Repeated breaths renewed the effect. The shape of the cloud varied. Older encounter saves also recovered.',2)
add(160,'Cure','Care','One leaf, one recovery',
'One absentmint leaf announced recovery twice. Antidote could imply it cured someone with no poison. Even a hidden enemy’s returned flask could sound like it went into your pack.',
'The log reports the item used and each condition that actually cleared. An enemy can drink behind cover without giving itself away. The empty flask stays with the drinker.',
'One leaf restored dodge from 8 to 11. After Continue, a new burst of vapor dropped it back to 8. This time the second onset was real.',
['Before the fix, a single leaf produced two messages saying confusion ended.',
'The same step and leaf now give one recovery and one use message.',
'A fresh cloud reaches the traveler after Continue. Four turns of confusion appear.',
'Panacea clears ordinary poison, gas poisoning and charring. Stoneskin remains and an empty flask returns.',
'In view, a patchbearer takes one point of poison damage and drinks its antidote.',
'Behind sandstone, the patchbearer also drinks its antidote. The player sees no message about it.'],
'The paired test gave the patchbearer a remembered position before adding cover to one copy. Both patients ended with 19 HP, a healing tonic and an empty flask. In another test, walking onto water relieved two levels of thirst with one message. Nine saved outcomes survived Continue. The ten authored remedies were also checked in automated tests.',1)
assert [i['id'] for i in items]==[158,159,160]
with (dest/'dec16.js').open('a') as f:
 f.write('\n// Later North Works observations in private Mac tests.\n')
 for a,b in [('fixes',items),('notes',notes)]:f.write(a+'.push(...'+json.dumps(b,ensure_ascii=False,separators=(',',':'))+');\n')
p=dest/'index.html';s=p.read_text()
assert s.count('157')==3 and s.count('658')==2 and s.count('<span>55</span>')==1
p.write_text(s.replace('157','160').replace('658','674').replace('<span>55</span>','<span>58</span>'))
