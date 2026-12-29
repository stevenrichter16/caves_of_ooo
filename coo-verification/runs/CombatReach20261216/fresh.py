from rangeplay import *
from pathlib import Path
import subprocess,time,shutil
w=sys.argv[1]
assert not (r/w).exists()
assert not any('Wellmeet Keeper Field -batchmode' in x and ' -c ' not in x for x in subprocess.check_output(['ps','-axo','command='],text=True).splitlines())
cur=n.cur
assert str(cur).endswith('/CavesOfOooPlaytests/Wellmeet Keeper Field/Saves')
assert {i.name for i in cur.iterdir()}<={'d7b0103b7d1e435eb34962bece31b0bb','.DS_Store'}
if next(cur.glob('*/Quick.sav.gz'),None):
 slot=next(cur.glob('*/Quick.sav.gz')).parent
 target=r/('isolated-before-'+w)/slot.name;target.parent.mkdir()
 shutil.move(slot,target)
p=subprocess.Popen(['bash',str(r/'run.sh'),w],cwd='/Users/steven/caves-of-ooo',stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,start_new_session=True)
for i in range(300):
 if (r/w/'ready').is_file():break
 assert p.poll()==None;time.sleep(.12)
assert str(cur.parent) in (r/w/'ready').read_text()
n.step(w,'wait 0.55;tap N;wait 0.5;tap Enter;wait 1.6');s=state(w);print([x[:156] for x in s.splitlines() if x.startswith(('UI','world=','input=','zone='))][:8])
