from inspectiron import *
import re
def receipt(src):
 a=read(r/src);p=a['pid'];f=a['field_ref']
 raw=a['raw'];vals=[a['int_at'](s.end()) for s in re.finditer(a['string']('RotChoir'),raw) if -200<=a['int_at'](s.end())<=200 and raw[s.end()+4:].startswith(a['string']('Palimpsest'))]
 assert len(vals)==1,vals
 ore=sorted((i,bp,f(body,'StackCount') or 1) for i,bp,body in a['entries'].values() if bp in ('ChoirIron','PaleSalt','SalvagedTimber','Tepuibone') and f(body,'InInventory')==p)
 data=(a['metadata']['Turn'],vals[0],a['metadata']['ActiveZoneID'],a['cells'][p],a['metadata']['HPSummary'],ore,sorted((i,c,b) for i,c,b in entities(a,None) if b.endswith('Vein')))
 print('receipt',src,data,flush=True);return data
def law(w):
 src='iron-beside'
 before=receipt(src)
 start(w,src)
 try:
  d='Numpad7';rows=n.cm(w,d,'menu')
  c=row(w,rows,'harvest','action');assert '15 standing with the Rot Choir' in c
  n.pick(w,rows,'examine');e=capturetext(w,'details');print('examine',e[:595],flush=True);assert '15 standing with the Rot Choir' in e
  game(w);n.archive(w,w+'-back');assert receipt(w+'-back')==before
  rows=n.cm(w,d,'again');n.pick(w,rows,'harvest')
  print(state(w)[:930],flush=True)
  if 'hp=0 ' in state(w):return False
  game(w);n.archive(w,w+'-paid');after=receipt(w+'-paid');assert after[1]==before[1]-15 and after[0]==before[0]+10 and not after[-1]
  return True
 finally:n.step(w,'quit')
def recall(w,src):
 start(w,src)
 try:
  d=receipt(src);n.archive(w,w+'-fresh');assert d==receipt(w+'-fresh')
  rows=n.cm(w,'Numpad7','spent');print('after Continue',rows[:15],flush=True);assert 'harvest' not in rows
 finally:n.step(w,'quit')
if __name__=='__main__':
 for w in ['local','second']:
  if law(w):
   recall(w+'-continue',w+'-paid');break
 try:
  beside('salt','../StumpFoundingTrust20261214/after-reading','PaleSaltVein',True)
  assert receipt('salt-beside')==receipt('salt-back')
  assert receipt('salt-paid')[1]==receipt('salt-beside')[1]
 except Exception:
  import traceback;traceback.print_exc()
