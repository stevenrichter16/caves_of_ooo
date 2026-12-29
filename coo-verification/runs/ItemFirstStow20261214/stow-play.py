from browse import *
from outfit import close
def brief(s):
 a=read(r/s); f=a['field_ref'];e=a['entries'];byid={i:(k,bp,b) for k,(i,bp,b) in e.items()}; specs={}
 for ident in ['11460','52775','95219','2707','15194','15199','15197']:
  if ident not in byid:continue
  k,bp,b=byid[ident];owner=f(b,'InInventory');specs[ident]=(bp,e[owner][0] if owner in e else None,f(b,'StackCount') or 1)
 return dict(tick=a['metadata']['Turn'],hp=a['metadata']['HPSummary'],loc=a['cells'][a['pid']],items=specs)
def take(w,name):n.archive(w,name);x=brief(name);print(name,x,flush=True);return x
def run(w,src,item,choice):
 start(w,src)
 try:
  base=brief(src);pack(w);select(w,item)
  options=next(l for l in state(w).splitlines() if l.startswith('item menu')).split(': ',1)[1].split(' | ')
  row=next(t for t in options if t.startswith('Stow in '));print('selected',item,options,flush=True);capture(w,'selected-item-action')
  n.cmd(r/'play.py','pick',w,row);many=choice in ('box','chest')
  if many:
   opts=n.snap(w,'destinations');print('destinations',opts,flush=True);capture(w,'two-destinations')
   n.step(w,'tap Escape;wait 0.18');assert row in state(w)
   n.cmd(r/'play.py','pick',w,row);opts=n.snap(w,'destinations-again')
   i=next(j for j,x in enumerate(opts) if ('camp box' if choice=='box' else 'chest') in x.lower() and 'stow' not in x.lower())
   dests=[x for x in opts[:i] if 'camp box' in x.lower() or 'chest' in x.lower()];idx=len(dests)
   if idx:n.step(w,f'rep {idx} Down')
   n.step(w,'tap Enter;wait 0.3')
  assert state(w).startswith('input=Inventory'),state(w)[:100]
  n.snap(w,'pack-after');capture(w,'pack-still-open');close(w)
  post=take(w,w+'-packed');assert base['tick']==post['tick'] and base['hp']==post['hp'] and base['loc']==post['loc']
  ide='2707' if many else '11460';expected={'box':'15194','chest':'15199','satchel':'52775'}[choice]
  assert post['items'][ide][1]==expected and base['items'][ide][2]==post['items'][ide][2]
 finally:n.step(w,'quit')
 start(w+'-reload',w+'-packed')
 try:
  post2=take(w+'-reload',w+'-continued');assert post2==post
 finally:n.step(w+'-reload','quit')
if __name__=='__main__':run(*sys.argv[1:5])
