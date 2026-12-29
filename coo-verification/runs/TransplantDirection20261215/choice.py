from basket import *
home='../GardenCamp20261215/home-home'
def show(w,di,tag):
 rows=n.cm(w,di,tag);print(tag,'|'.join(rows)[:575],flush=True);return rows
def trace(src):
 a=read(r/src);p=a['pid'];e=a['entries'];f=a['field_ref']
 crops=[(i,bp,a['cells'].get(k),f(t,'GrowthStage'),f(t,'MoistureTicks')) for k,(i,bp,t) in e.items() if i in ['23330','15138']]
 print(src,a['metadata']['Turn'],a['cells'][p],crops,flush=True)
 return (a['metadata']['Turn'],a['cells'][p],crops)
def prior(w):
 trace(home)
 start(w,home)
 try:
  rows=show(w,'D','single');assert 'move to bed (34, 13)' in rows[rows.index(next(z for z in rows if 'move to bed' in z))];back(w)
  rows=show(w,'Numpad3','prepare');n.pick(w,rows,'Till soil');log(w);back(w);n.archive(w,w+'-beds');trace(w+'-beds')
  rows=show(w,'D','double');capture(w,'old-choices');back(w);n.archive(w,w+'-cancel');trace(w+'-cancel')
 finally:n.step(w,'quit')
if __name__=='__main__':prior('prior')
