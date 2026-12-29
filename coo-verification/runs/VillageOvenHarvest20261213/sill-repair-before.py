from drive import *
who='sill-repair-before'
cmd(r/'play.py','start',who,'sill-guide-and-crop')
step(who,'wait 0.6;tap C;wait 0.75')
cp='sill-guide-and-crop'
for j in range(4):
 try:
  d=approach(who,cp,25,11,'sill-oven-walk-'+str(j))
  print('direction',d,flush=True);break
 except AssertionError:
  cp='sill-oven-walk-'+str(j)
  assert 'hp=0 ' not in (r/who/'state.txt').read_text()
else:raise RuntimeError('Could not get to oven')
step(who,'tap C;tap '+d+';wait 0.3')
print(snap(who,'sill-cracked'),flush=True)
