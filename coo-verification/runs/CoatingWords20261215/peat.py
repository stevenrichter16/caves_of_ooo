from plants import *
src='../TimberReader20261214/release-traveler-copy'
def profile(src):
 a=read(r/src);f=a['field_ref'];pid=a['pid']
 saved=sorted((i,bp,f(b,'StackCount') or 1,('held' if f(b,'InInventory')==pid else str(a['cells'].get(k)))) for k,(i,bp,b) in a['entries'].items() if bp=='FrogOil' or i in ('71870','78576'))
 result=(a['metadata']['Turn'],a['cells'][pid],saved);print('status',src,result,flush=True);return result
def capturetext(w,name):
 capture(w,name)
 return ' '.join((r/w/(name+'.labels.txt')).read_text().split())
def row(w,rows,term,label):
 i=next(i for i,t in enumerate(rows) if term.lower() in t.lower())
 step=sum(len(v)==1 and v.isalpha() for v in rows[:i])-1
 if step>0:n.step(w,f'rep {step} Down;wait 0.2')
 text=capturetext(w,label)
 print(label,text[-420:],flush=True);return text
def evidence(w):
 start(w,src)
 try:
  key=approach(w,'71870');print('direction',key,flush=True);n.archive(w,w+'-bank');profile(w+'-bank')
  rows=n.cm(w,key,'first');print('menu',rows,flush=True)
  row(w,rows,'harvest','harvest')
  n.pick(w,rows,'examine');print('read',capturetext(w,'read')[:525],flush=True);game(w)
  rows=n.cm(w,key,'pickup');n.pick(w,rows,'take');log(w);game(w);n.archive(w,w+'-held');profile(w+'-held')
  pack(w);print('corpses',[a for a in inventory_rows(w) if 'corpse' in a],flush=True)
  select(w,'reedfrog corpse');print(itemopts(w),flush=True);choose(w,'harvest');print(capturetext(w,'pack')[-340:],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':evidence('before')
