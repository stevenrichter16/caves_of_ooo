from outfit import *
from again import check
frog='../CombatRange20261216/marsh-out'
def hit(w,kind,key='tap Numpad6',doSave=True):
 base=frog if kind=='frog' else '../CombatGear20261216/proof-'+kind+'-save'
 with session(w,base) as j:
  a=state(w);(r/w/'before.txt').write_text(a)
  if kind=='frog':assert 'at=66,15 tick=24407' in a and 'reedfrog at 67,15' in a
  else:assert 'at=62,16 tick=497 hp=40' in a and 'marlback scrabbler at 63,16 HP 9/15' in a
  z=act(w,key+';wait .78','result',True)
  old=brief(a);post=brief(z); idx=max([k for k in range(1,len(old)+1) if old[-k:]==post[:k]] or [0])
  print(w,mode(z),place(z),post[idx:],flush=True)
  if doSave and mode(z)=='Normal' and ' hp=0 ' not in z:n.archive(j,w+'-save')
 return z
if __name__=='__main__':
 prefix=sys.argv[1];ks=sys.argv[2:]
 for k in ks:hit(prefix+'-'+k,k)
