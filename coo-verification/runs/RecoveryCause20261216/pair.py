from packbed import *
src='../DrenchDirection20261215/southeast-kept'
def proof(src):
 a=read(r/src);f=a['field_ref'];m=a['metadata'];x,y=a['cells'][a['pid']]
 snakes=sorted((i,a['cells'][k],b'WetEffect' in b) for k,(i,bp,b) in a['entries'].items() if bp=='SariSnake' and k in a['cells'] and abs(a['cells'][k][0]-x)<4 and abs(a['cells'][k][1]-y)<4)
 inv=sorted((i,bp,f(b,'StackCount') or 1,f(b,'Volume')) for i,bp,b in a['entries'].values() if f(b,'InInventory')==a['pid'])
 res=(m['ActiveZoneID'],m['Turn'],(x,y),m['HPSummary'],snakes,inv)
 print(str(res)[:770],flush=True);return res
def view(w,keys,tag):
 n.step(w,keys+';wait 0.28')
 ls=n.snap(w,tag)
 print(tag,state(w)[:111],'|'.join(l for l in ls if any(k in l.lower() for k in ['snake','wet','health','bleed','hp','target','hostile','look']))[:432],flush=True)
def compare(w,source):
 base=proof(source);start(w,source)
 try:
  view(w,'tap L;wait 0.22;tap S','south')
  view(w,'tap D','southeast')
  view(w,'tap Escape;wait 0.21;tap C;tap Numpad3','touch')
  game(w);pack(w);print('pack',inventory_rows(w)[:24],flush=True);game(w)
  view(w,'tap Alpha2','choose')
  n.step(w,'tap Escape;wait 0.25');log(w);n.archive(w,w+'-back');assert base==proof(w+'-back')
 finally:n.step(w,'quit')
if __name__=='__main__':compare('baseline',src)
