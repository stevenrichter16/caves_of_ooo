from proofs import *
def read(j,name,keys,photo=False):
 s=act(j,keys+';wait .54;ice-read',name,photo)
 l=(r/j/'ice.txt').read_text().splitlines()[-1]
 (r/j/(name+'.ice')).write_text(l+'\n')
 print(name,l,flush=True)
 print([w for w in brief(s) if any(x in w.lower() for x in ('froz','thaw','paraly','hibernat','cannot act'))][-6:],flush=True)
 return s
def checkpoint(j,source):
 n.archive(j,j+'-save')
 for ext in ['ice','txt']:(r/j/('saved.'+ext)).write_bytes((r/j/(source+'.'+ext)).read_bytes())
def trial(k):
 with session(k,'learn-save') as j:
  key=k.split('-')[-1]
  how={'step':'','double':'both','pad':'long','stick':'long','scribe':'npc','lost':'npc hidden','warm':'long','rest':'sleep','skip':'','mist':'npc long'}[key]
  initial=read(j,'start','ice-start '+how+';wait .1',False)
  move='padstep 1 0' if key=='stick' else 'pad DpadRight' if key=='pad' else 'tap Numpad6'
  a=read(j,'turn','ice-heat' if key=='warm' else 'tap Period' if key in ('scribe','lost','skip','mist') else move,True)
  checkpoint(j,'turn')
  b=read(j,'next',move,True)
  if key in ('double','pad','rest','stick'):read(j,'third',move,True)
  if key=='double':read(j,'fourth',move,True)
def resume(k,src):
 with session(k,src) as j:
  a=read(j,'loaded','wait .2',False)
  orig=src.removesuffix('-save')
  assert frame(a)==frame((r/orig/'saved.txt').read_text())
  assert (r/j/'loaded.ice').read_text()==(r/orig/'saved.ice').read_text()
  n.archive(j,j+'-archive');assert compare(src)==compare(j+'-archive')
  (r/j/'matched').write_text('Continue matched time, position, visible actors, HP, status, heat, actions blocked, pack and equipment.\n')
  b=read(j,'next','padstep 1 0' if orig.endswith('-stick') else 'pad DpadRight' if orig.endswith('-pad') else 'tap Numpad6',True)
  assert (r/j/'next.ice').read_text()==(r/orig/'next.ice').read_text()
  if orig.endswith(('-double','-pad','-rest','-stick')):read(j,'third','tap Numpad6',False)
  if orig.endswith('-double'):read(j,'fourth','tap Numpad6',False)
if __name__=='__main__':
 for k in sys.argv[1:]:
  if ':' in k:resume(*k.split(':'))
  else:trial(k)
