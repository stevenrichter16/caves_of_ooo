from browse import *
def props(src,bp):
 a=read(r/src); ent=[(k,i,b) for k,(i,blue,b) in a['entries'].items() if blue==bp and k in a['cells'] and a['cells'][k]==a['cells'][a['pid']]]
 assert len(ent)==1,(src,bp,len(ent))
 k,i,b=ent[0]; p=a['player']; flag=a['string']('KnowsAll'); j=p.find(flag)
 return {'blueprint':bp,'book':i,'cell':a['cells'][k],'inventoryOwner':a['field_ref'](b,'InInventory') or 0,'tick':a['metadata']['Turn'],'hp':a['metadata']['HPSummary'],'all':j>=0 and p[j+len(flag)]==1,'oil':b'make_ward_oil' in p}
def under(w,tag,item):
 rows=n.cm(w,'Numpad5',tag)
 if not any(l.lower().startswith('read') for l in rows):
  if any('everything here' in l for l in rows):n.pick(w,rows,'everything here');rows=n.snap(w,tag+'-choose')
  n.pick(w,rows,item);rows=n.snap(w,tag+'-item')
 return rows
def branch(w,src,bp,item,action):
 before=props(src,bp);start(w,src)
 try:
  if bp=='GodRecipeBook':
   n.step(w,'tap Q;rep 2 Tab;rep 7 Down;wait .25');directions=n.snap(w,'journal');print('JOURNAL',directions[-10:],flush=True);assert 'Use C on the recipe book' in ' '.join(directions),directions;game(w)
  q=under(w,'ground',item);print(w,'ACTION',q,flush=True);capture(w,'read-on-the-ground');n.pick(w,q,action)
  print(state(w).splitlines()[:12],flush=True);game(w);after=props_save(w,w+'-learned',bp)
  assert after['tick']==before['tick']+10 and after['book']==before['book'] and after['cell']==before['cell'] and after['inventoryOwner']==0 and not before['all'] and not before['oil'],(before,after)
  assert after['all']==(bp=='GodRecipeBook') and (after['all'] or after['oil']),after
 finally:n.step(w,'quit')
 work=w+'-continue';start(work,w+'-learned')
 try:
  q=under(work,'reopened',item);print('REOPENED',q,flush=True)
  assert any('read recipe book' in s.lower() for s in q),q
  game(work);n.step(work,'tap I;wait .18');ix=int(re.search(r'inventory pane=(\d+)',state(work)).group(1))
  if ix!=4:n.step(work,'rep '+str((4-ix)%7)+' Tab;wait .18')
  n.step(work,'tap P;wait .20');rows=n.snap(work,'recipes')
  print('RECIPES',rows,flush=True)
  if bp=='LanternOilRecipe':n.step(work,'tap Enter;tap Down;wait .22');rows=n.snap(work,'oil-method');print('OPEN CATEGORY',rows,flush=True)
  assert (bp=='GodRecipeBook' and any('Reclamation' in l for l in rows)) or ('ward oil' in ' '.join(rows).lower()),rows
  capture(work,'known-crafting');game(work);again=props_save(work,w+'-reloaded',bp);assert again==after,(again,after)
 finally:n.step(work,'quit')
 (r/(w+'-receipt.json')).write_text(json.dumps({'before':before,'after':after,'freshContinue':again},indent=2))
def props_save(w,name,bp):n.archive(w,name);return props(name,bp)
if __name__=='__main__':
 cases={'master':('ground-master','../TakeOne20261214/book-on-ground','GodRecipeBook','God Recipe Book','read recipe book'), 'regional':('sill-book','sill-paper-ground','LanternOilRecipe','lantern oil recipe','read (1 new recipe)')}
 import sys
 for key in sys.argv[1:]:branch(*cases[key])
