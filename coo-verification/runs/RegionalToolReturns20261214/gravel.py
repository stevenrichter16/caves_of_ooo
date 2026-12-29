from revisit import *
from equip import buy
def have(src,bp):
 a=read(r/src);return [(i,body) for i,b,body in a['entries'].values() if b==bp and a['field_ref'](body,'InInventory')==a['pid']]
def prep():
 w='gravel-work';start(w,'at-pocket');rows=merchant(w,'52934');print('shop',rows[:32],flush=True)
 buy(w,'liquid flask','empty-flask');n.archive(w,'empty-flask');assert have('empty-flask','LiquidFlask');d=approach(w,'53073');rows=n.cm(w,d,'fill-choices');print('fill',rows,flush=True)
 if any('fill' in t.lower() and ('>>' in t or 'liquid flask' in t.lower()) for t in rows):
  term=next(t for t in rows if 'fill' in t.lower() and ('>>' in t or 'liquid flask' in t.lower()))
  n.pick(w,rows,term);rows=n.snap(w,'fill-confirm');print('next',rows,flush=True)
  if any('flask' in t.lower() for t in rows):
   term=next(t for j,t in enumerate(rows) if j and re.fullmatch('[a-z]',rows[j-1]) and 'flask' in t.lower())
   n.pick(w,rows,term);print(n.snap(w,'after-fill'),flush=True)
 close(w);n.archive(w,'after-fill');rows=n.cm(w,d,'open-gravel');print('new choices',rows,flush=True)
 if any('whole bank gravel' in t.lower() for t in rows):
  n.pick(w,rows,'whole bank gravel');close(w);n.archive(w,'packet');assert have('packet','SillBankGravel')
  print('have packet',[(i,bp) for i,bp,body in read(r/'packet')['entries'].values() if bp=='SillBankGravel'],flush=True)
 close(w);n.step(w,'quit')
if __name__=='__main__':prep()
