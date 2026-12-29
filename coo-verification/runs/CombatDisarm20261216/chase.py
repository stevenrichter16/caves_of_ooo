from contact import *
def seen(z):return [l for l in brief(z) if 'loses sight' in l or 'sees ' in l or 'searches ' in l]
def show(w,a):print(w,place(a),mode(a),seen(a),[l for l in a.splitlines() if l.startswith('actor: marlback scrabbler')],brief(a)[-2:],flush=True)
def beam(w,reload=False):
 with session(w,'../CombatYard20261216/checked-path-ready') as j:
  a=state(w);(r/w/'before.txt').write_text(a);show('initial',a)
  b=act(w,'tap C;tap D;wait .25;tap G;wait .45;tap A;wait .3;tap W;wait .54','grip',True);show('grip',b)
  assert 'at=61,15' in b
  c=act(w,'tap C;tap S;wait .33;tap G;wait .47','let-go',True);show('free',c)
  assert mode(c)=='Normal' and 'You let go' in c
  q=act(w,'tap Numpad3;wait .66','cross',True);show('cross',q)
  z=act(w,'tap D;wait .68','east',True);show('east',z)
  n.archive(w,w+'-save')
 if reload:
  with session(w+'-again',w+'-save') as j:
   b=state(j);(r/j/'continued.txt').write_text(b);show('continued',b)
   assert snapshots(z)==snapshots(b)
   n.archive(j,w+'-resaved')
  assert check(w+'-save')==check(w+'-resaved')
if __name__=='__main__':beam(sys.argv[1],len(sys.argv)>2)
