from loan import *
import time,json
def ready(w,name):
 for i in range(12):
  rows=n.snap(w,name)
  if any('Select response' in v for v in rows):return rows
  time.sleep(.16)
 raise RuntimeError(rows)
def select(w,rows,term,tag):
 n.step(w,'tap '+n.key(rows,term)+';wait 0.45')
 return ready(w,tag)
def snapshot(w,src):
 a=overview(w,src);f=a['field_ref'];ids=a['entries']
 loan={}
 for i,bp,body in ids.values():
  if (b'FieldToolLoan' in body and bp in ('HandSieve','Scraper','KnotflaxCastNet')):
   owner=f(body,'InInventory');loan[i]={'item':bp,'owner':ids[owner][0] if owner in ids else None,'onLoan':b'CavesOfOoo.Core.RentalPart,' in body}
 return {'tick':a['metadata']['Turn'],'zone':a['metadata']['ActiveZoneID'],'ink':f(a['player'],'Ink'),'tools':loan}
def dialogue(w,src):
 a=read(r/src);identifier=entities(a,'Quartermaster')[0][0];d=approach(w,identifier)
 n.step(w,'tap C;tap '+d+';wait 0.25');opts=n.snap(w,'counter-contact');n.step(w,'tap '+n.key(opts,'chat')+';wait 0.45');return ready(w,'at-counter')
def menu(w,rows,kind):
 # A real desk that carries an unexpected loan must expose it in the visible dialogue.
 if any(t.startswith(kind+' |') for t in rows):return rows
 terms=['work tools','returned tool','tools can I','fishing net','tools on','on the tool','tool rack','borrow']
 for term in terms:
  matching=[t for i,t in enumerate(rows) if i and re.fullmatch('[a-z]',rows[i-1]) and term in t.lower()]
  if matching:return select(w,rows,matching[0],'tool-shelf')
 raise RuntimeError(rows)
def visit():
 w='lake-rack';start(w,'returned-at-lake');rows=dialogue(w,'returned-at-lake');print('start',rows,flush=True)
 rows=menu(w,rows,'Hand sieve');print('offers',rows,flush=True);assert any('hand sieve' in t.lower() for t in rows),rows
 capture(w,'tine-returned-sieve');quote=next(t for t in rows if 'hand sieve' in t.lower() and 'ink' in t.lower());inkcost=int(re.search(r'(\d+) ink',quote.lower()).group(1))
 rows=select(w,rows,quote,'after-sieve-loan');close(w);n.archive(w,'rented-from-lake');loan=snapshot(w,'rented-from-lake');assert loan['ink']==46-inkcost and loan['tools']['95219']=={'item':'HandSieve','owner':'2703','onLoan':True}
 n.step(w,'quit');start('loaded-rental','rented-from-lake');n.archive('loaded-rental','rented-through-continue');again=snapshot('loaded-rental','rented-through-continue');assert loan==again
 rows=dialogue('loaded-rental','rented-through-continue');print('after exact sieve left',rows,flush=True)
 close('loaded-rental');n.step('loaded-rental','quit')
 (r/'lake-proof.json').write_text(json.dumps({'quote':quote,'before':snapshot(w,'returned-at-lake'),'paid':loan,'continued':again},indent=2))
if __name__=='__main__':visit()
