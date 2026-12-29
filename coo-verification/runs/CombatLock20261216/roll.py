from proofs import *
from field import capture
def readout(j,tag,key='wait .15',shot=False):
 a=act(j,key+';wait .35;roll-read',tag,shot);b=(r/j/'roll.txt').read_text().splitlines()[-1];(r/j/(tag+'.roll')).write_text(b+'\n')
 print(b, [l for l in brief(a) if any(t in l.lower() for t in ['roll','bleed','turns remaining','poison','stun','acid','frozen'])][-6:],flush=True);return a
def detail(j,tag,cast=False):
 a=readout(j,tag+'-menu','tap M')
 menu=next(l for l in a.splitlines() if l.startswith('UI Abilities Ledger:'))
 print(menu[:465],flush=True)
 if tag=='before':capture(j,tag+'-menu')
 words=menu.split('Readiness | ',1)[1].split(' | ')
 ix=words.index('Evasive Roll')//4
 assert ix in (0,1,2)
 key=('rep '+str(ix)+' Down;wait .23;' if ix else '')+'tap D;wait .32'
 b=readout(j,tag,key)
 capture(j,tag)
 texts=(r/j/(tag+'.labels.txt')).read_text()
 print(texts[:405],flush=True)
 assert 'Evasive Roll' in texts
 q=act(j,'tap Escape;wait .34',tag+'-back')
 assert place(b)==place(q)==place(a) and mode(q)=='AbilityManagerOpen'
 if not cast:
  home=act(j,'tap Escape;wait .27',tag+'-home');assert mode(home)=='Normal' and place(home)==place(a)
def trial(w):
 name=w.split('-')[-1]
 with session(w,'../CombatThaw20261216/learn-save' if name in ('clear','acid','solo','roots','plain','none') else '../DrenchDirection20261215/southeast-kept') as j:
  how=dict(mix='acid slow poison bleed',clear='',acid='acid',stun='stun bleed',roots='roots slow',manager='acid slow poison bleed',solo='slow',plain='acid slow poison',none='',wound='bleed poison')[name]
  a=readout(j,'initial','roll-start '+how)
  if name=='mix':
   readout(j,'bar','tap RightBracket;wait .2;tap RightBracket;wait .3',True)
  if name in ('mix','manager','clear','acid','solo','roots','stun'):detail(j,'before',name=='manager')
  b=readout(j,'use',('tap Enter' if name=='manager' else 'tap Digit3')+';wait .45',True)
  if mode(b)=='Normal':n.archive(j,j+'-save')
  if name in ('mix','manager','acid','solo','plain'):readout(j,'repeat','tap Digit3',True)
def back(w,src):
 with session(w,src) as j:
  base=src[:-5]
  a=readout(j,'loaded')
  assert frame(a)==frame((r/base/'use.txt').read_text())
  assert (r/j/'loaded.roll').read_text()==(r/base/'use.roll').read_text()
  n.archive(j,j+'-archive');assert compare(src)==compare(j+'-archive')
  (r/j/'matched').write_text('Matched clock, HP, actors, inventory, effects, gear and cooldown.\n')
  detail(j,'again')
  readout(j,'attempt','tap Digit3')
if __name__=='__main__':
 for j in sys.argv[1:]:
  if ':' in j:back(*j.split(':'))
  else:trial(j)
