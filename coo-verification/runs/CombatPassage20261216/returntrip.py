from walkcheck import *
import contextlib
@contextlib.contextmanager
def session(w,src):
 start(w,src)
 try:yield w
 finally:n.step(w,'quit')
def panel(w,cmd,name):
 n.step(w,cmd+';wait .33')
 capture(w,name)
 s=state(w)
 (r/w/(name+'.txt')).write_text(s)
 l=(r/w/(name+'.labels.txt')).read_text()
 print(name,s.splitlines()[1],l.replace('\n',' ')[:440],flush=True)
 return s,l
def walkin(w):
 n.archive(w,w+'-entry')
 cmd=n.cmd(r/'walk.py',r/(w+'-entry'),62,16).strip()
 assert cmd and 'seen-role=haul-bypass FallenBeam at 63,16' in state(w)
 s=checkpoint(w,cmd+';wait .34','at-beam','at=62,16')
 assert s.startswith('input=Normal\n')
 n.archive(w,w+'-ready')
def old():
 with session('checked-old','missed') as w:
  s=checkpoint(w,'wait .1','kept','world=64 disposition=1')
  assert 'tick=140 hp=40' in s and 'seen-role=haul-bypass' not in s
  n.archive(w,'unchanged-old')
def free():
 with session('checked-light','approach') as w:
  s=checkpoint(w,'tap S;wait .57','south','zone=Overworld.11.11.0 at=40,0 tick=140')
  assert 'world=64 disposition=2' in s
  walkin(w)
  s,l=panel(w,'tap C;tap D;wait .24;tap Down','no-tool')
  assert 'haul' in l and 'hatchet' in l.lower()
  n.step(w,'tap Escape')
  assert 'tick=360 hp=40' in state(w)
def equip():
 with session('checked-path','approach') as w:
  checkpoint(w,'rep 4 W','drop','at=40,20')
  s,l=panel(w,'tap G;wait .43','pickup')
  assert 'hatchet' in l and 'marlback remains' in l
  s=checkpoint(w,'tap B;wait .2;tap Escape;wait .36;rep 5 S;wait .62','south','tick=230')
  assert 'You pick up hatchet.' in s and 'world=64 disposition=2' in s
  walkin(w)
  s,l=panel(w,'tap C;tap D;wait .31;tap X','read')
  assert l.count('hatchet')==1 and '2 salvaged timber' in l and 'step aside' in l and 'blocks the' not in l
  n.step(w,'tap Escape')
  assert 'tick=450 hp=40' in state(w)
def wood():
 with session('checked-cut','checked-path-ready') as w:
  s,l=panel(w,'tap C;tap D;wait .3;tap Down','choice')
  assert 'uses up the whole beam' in l and 'cut up beam for timber (2)' in l and 'haul' in l
  s=checkpoint(w,'tap Escape;wait .23','back','tick=450 hp=40')
  assert s.startswith('input=Normal') and 'seen-role=haul-bypass FallenBeam at 63,16' in s
  s=checkpoint(w,'tap C;tap D;wait .3;tap H;wait .77','cut','tick=460')
  assert 'salvaged timber (x2)' in s and 'seen-role=haul-bypass' not in s
  n.archive(w,'checked-cut-save')
 with session('checked-cut-again','checked-cut-save') as w:
  s=checkpoint(w,'tap D;wait .52','wood-open','at=63,16 tick=470')
  assert 'salvaged timber (x2)' in s and 'seen-role=haul-bypass' not in s and 'seen-role=trap SpikeTrap' in s
  n.archive(w,'checked-wood-open')
def haul():
 with session('checked-return','checked-path-ready') as w:
  s=checkpoint(w,'tap C;tap D;wait .25;tap G;wait .45;tap A;wait .3;tap W;wait .54','grip','at=61,15')
  s,l=panel(w,'tap C;tap S;wait .28;tap Down','in-use')
  assert 'let go' in l and 'Unavailable' in l
  s,l=panel(w,'tap G;wait .46;tap C;tap S;wait .3;tap X','parked')
  assert 'seen-role=haul-bypass FallenBeam at 61,16' in s and 'You let go of fallen beam.' in s and 'blocks the' not in l and 'step aside' in l
  n.step(w,'tap Escape;wait .19')
  s=checkpoint(w,'tap Numpad3;tap D;wait .68','whole-open','tick=497')
  assert 'at=63,16 ' in s or ('at=62,16 ' in s and 'seen-role=melee MarlbackScrabbler at 63,16' in s)
  matched=s.splitlines()[1]
  assert 'seen-role=haul-bypass FallenBeam at 61,16' in s and 'salvaged timber (x2)' not in s
  n.archive(w,'checked-haul-save')
 with session('checked-haul-again','checked-haul-save') as w:
  s=checkpoint(w,'wait .2','whole-kept',matched)
  assert 'seen-role=haul-bypass FallenBeam at 61,16' in s and 'salvaged timber (x2)' not in s
  n.archive(w,'checked-whole-kept')
if __name__=='__main__':
 for a in sys.argv[1:]:
  print(a,flush=True)
  globals()[a]()
