from landplay import *
src='../CombatYard20261216/checked-haul-save'
def mark(w,name,keys=None):
 s=act(w,keys+';wait .36',name) if keys else state(w)
 capture(w,name); f=(r/w/(name+'.labels.txt')).read_text()
 print(name,[x[:135] for x in f.splitlines() if any(st in x.lower() for st in ['equip','slot','place','turn','dagger','hatchet','choose','body part'])][-13:],flush=True)
 return s
def setup(w):
 a=state(w);assert 'tick=497 hp=40' in a
 (r/w/'before.txt').write_text(a)
 h=mark(w,'body','tap I;wait .35;tap Down')
 assert 'inventory pane=0 equip=4' in h and '12$ [E]' in h
def run(w,k):
 with session(w,src) as j:
  if k=='pack':
   pair.pack(w);pair.select(w,'dagger');mark(w,'item')
   pair.choose(w,'(manual)');mark(w,'choose','tap Enter');pair.game(w)
   pair.pack(w);pair.select(w,'hatchet');mark(w,'worn');pair.choose(w,'Unequip')
   mark(w,'takeoff','tap Enter');pair.game(w)
  else:
   setup(w);mark(w,'auto','tap Space;wait .27;tap Enter')
   if k=='manual':
    mark(w,'picked','tap Down;tap Enter')
    mark(w,'confirm','tap Enter')
    mark(w,'equipped','tap Enter')
   elif k=='slot':
    pair.game(w);setup(w)
   else:mark(w,'equipped','tap Enter')
   pair.game(w)
  z=state(w);(r/w/'out.txt').write_text(z);print('out',place(z),packline(z),brief(z)[-2:],flush=True)
  n.archive(w,w+'-save')
if __name__=='__main__':run(sys.argv[1],sys.argv[2])
