from browse import *
import sys
def snapshot(src):
 a=read(r/src); f=a['field_ref']; p=a['pid']
 return {'tick':a['metadata']['Turn'],'hp':a['metadata']['HPSummary'],'cell':a['cells'][p],'drams':f(a['player'],'Drams'),'inventory':sorted((i,bp,f(b,'StackCount') or 1) for i,bp,b in a['entries'].values() if f(b,'InInventory')==p)}
cases={
 'well':('../SillRepairManuals20261214/sill-keeper-done','10009','well','well ring is repaired','well manual say'),
 'after-continue':('well-consulted','10009','well','well ring is repaired','well manual say'),
 'oven':('../SillRepairManuals20261214/wellmeet-farmer-done','12507','village oven','firebox is rebuilt','oven guide you mentioned'),
 'sill-oven':('../SillRepairManuals20261214/oven-repaired','10013','village oven','firebox is rebuilt','oven guide you mentioned'),
 'lantern-care':('../TallySeedAccount20261214/warden-caretaker','52890','watch lantern','warden knows how to maintain','about the lantern oil recipe'),
 'lantern':('../TallySeedAccount20261214/trained-warden','52890','watch lantern','burns steady','about the lantern oil recipe'),
 'before-work':('../GroundRecipeBooks20261214/well-manual-given','10009','well','water tastes bitter',None)}
def field(w):
 src,who,subject,expect,absent=cases[w];start(w,src)
 try:
  d=approach(w,who);n.archive(w,w+'-arrived')
  q=n.chat(w,d,'greeting');root=' '.join(q).lower();print(w,'greeting',root,flush=True)
  assert ('well has made that harder' not in root and ('well manual say' in root if w=='before-work' else True)),q
  if absent:assert absent not in root,q
  answer=n.choose(w,q,'How is the '+subject+' holding up?','answer');txt=' '.join(answer).lower()
  print(w,'answer',txt,flush=True);assert expect in txt,answer
  if w in ('well','sill-oven','lantern-care'):capture(w,'reply')
  game(w);n.archive(w,w+'-consulted');before=snapshot(w+'-arrived');after=snapshot(w+'-consulted');assert before==after,(before,after)
  if w=='after-continue':assert snapshot('well-consulted')==after
  (r/(w+'-result.json')).write_text(json.dumps({'branch':w,'input':src,'result':txt,'saved':after},indent=2))
 finally:n.step(w,'quit')
if __name__=='__main__':
 for name in sys.argv[1:]:field(name)
