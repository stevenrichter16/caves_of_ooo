from outfit import *
from again import check
def bump(w,base):
 with session(w,base) as j:
  a=state(j);(r/w/'before.txt').write_text(a)
  assert 'at=62,16 tick=497 hp=40' in a and 'marlback scrabbler at 63,16 HP 9/15' in a
  z=act(w,'tap Numpad6;wait .88','result',w.endswith('pack'))
  assert mode(z)=='Normal'
  old=brief(a);post=brief(z)
  idx=max([k for k in range(1,len(old)+1) if old[-k:]==post[:k]] or [0])
  print(w,place(z),post[idx:],flush=True)
  n.archive(j,w+'-save')
 assert check(base)['worn']==check(w+'-save')['worn']
if __name__=='__main__':
 for k in sys.argv[1:]:bump('bump-'+k,'proof-'+k+'-save')
