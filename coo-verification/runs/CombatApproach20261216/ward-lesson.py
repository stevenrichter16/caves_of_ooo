from yard import *
import packbed as bag
import os,re
def trial(case):
 key=os.getenv('PROOF','ward-learn-') + case
 with session(key,'north-save') as w:
  a=act(w,'gleam-observe '+case+';wait .26','kit')
  assert tick(a)==3820 and mode(a)=='Normal'
  if case=='study':
   s=act(w,'tap X;wait .28;rep 13 E;wait .34','show')
   capture(w,'show')
   t=(r/w/'show.labels.txt').read_text()
   print('tree',t[:390],flush=True)
   assert '> Spellcraft' in t
   s=act(w,'tap Enter;wait .19;tap Right;tap Enter;wait .3;rep 4 Down;wait .4','ward')
   capture(w,'ward')
   t=(r/w/'ward.labels.txt').read_text();print(t[-640:],flush=True)
   assert '> Ward Gleam' in t
   z=act(w,'tap Enter;wait .24;tap Right;tap Enter;wait .3;tap Escape;wait .36;gleam-observe check','learned')
  else:
   bag.pack(w);rows=bag.inventory_rows(w);print(rows,flush=True)
   match=next(line.strip() for line in rows if 'ward gleam' in line.lower())
   bag.select(w,match.lower());print(bag.itemopts(w),flush=True);bag.choose(w,'read')
   z=act(w,'tap Enter;wait .66;gleam-observe check','learned')
   for i in range(3):
    if mode(z)=='Normal':break
    z=act(w,'tap Escape;wait .27','return-'+str(i))
  l=(r/w/'gleam.txt').read_text().splitlines()[-1];print(case,l,flush=True)
  slot=int(re.search('slot=(-?[0-9]+)',l)[1]);assert mode(z)=='Normal' and slot>=0 and 'cd=0 ' in l
  z=act(w,'tap Digit'+str(slot+1)+';wait 1.55;gleam-observe check','cast')
  print(case,brief(z)[-11:],flush=True)
  l=(r/w/'gleam.txt').read_text().splitlines()[-1];print(l,flush=True)
  assert 'cd=14 ' in l and 'char=False,fuel=0.4' in l and 'char=True,fuel=0.27' in l and 'cleared charring' in z
  n.archive(w,w+'-save')
for case in sys.argv[1:]:trial(case)
