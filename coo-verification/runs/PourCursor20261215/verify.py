from bank import *
src='../FlaskBank20261215/west-filled'
base=(3060,(16,12),'40/40',{'8822':60,'10327':66,'10346':4})
def shot(w,keys,tag,xy=None):
 n.step(w,(keys+';' if keys else '')+'wait 0.24;scene '+tag+';wait 0.17')
 info=state(w)
 print(tag,' '.join(t for t in info.splitlines() if t.startswith(('input=','zone=','cursor=','focus=','effects=')))[:570],flush=True)
 (r/w/(tag+'.txt')).write_text(info)
 if xy:assert ('cursor=PlaceTarget %d,%d '%xy) in info,info[:490]
 return info
def ground_state(src):
 a=read(r/src);f=a['field_ref']
 return sorted((i,bp,a['cells'].get(k),f(b,'Volume')) for k,(i,bp,b) in a['entries'].items() if k in a['cells'] and f(b,'Volume') and max(abs(a['cells'][k][0]-16),abs(a['cells'][k][1]-12))<=1)
def aim(w,show=False):
 ls=glass(w);assert ls.count('Pour >>')==1 and sum(x.lower().startswith('pour') for x in ls)==1 and 'drench yourself (1 water)' in ls
 choose(w,'pour >>')
 if show:capture(w,'menu')
 talk=shot(w,'tap Enter;wait 0.25','center'+str(show),(16,12))
 assert 'underfoot' in talk
def trygrid(w):
 start(w,src)
 try:
  aim(w,True)
  for name,key,x,y in [('north','Up',16,11),('ne','Right',17,11),('east','Down',17,12),('se','Down',17,13),('south','Left',16,13),('sw','Left',15,13),('west','Up',15,12),('nw','Up',15,11)]:
   data=shot(w,'tap '+key,name,(x,y));assert 'tick=3060 ' in data
  data=shot(w,'tap Numpad7;wait 0.16;tap Enter','blocked',(15,11));assert 'tick=3060 ' in data
  data=shot(w,'tap Numpad3;wait 0.15;tap Numpad3;wait 0.15;tap Tab','all',(17,13));assert 'All 4' in data
  n.step(w,'tap Escape;wait 0.31');assert 'Pour >>' in itemopts(w);game(w);n.archive(w,w+'-back');assert stats(w+'-back')==base
  aim(w);data=shot(w,'tap Numpad3','one',(17,13));assert '1 of 4' in data
  shot(w,'tap Enter;wait 0.5','paid');log(w);game(w);n.archive(w,w+'-paid')
  values=stats(w+'-paid');assert values[0]==3070 and values[-1]['10346']==3
  print(ground_state(w+'-paid'),flush=True)
 finally:n.step(w,'quit')
def compare(w,kind):
 start(w,src)
 try:
  if kind=='self':
   ls=glass(w);choose(w,'drench yourself');capture(w,'self')
  else:
   aim(w)
   if kind=='all':shot(w,'tap Left;wait 0.18;tap Tab','all-west',(15,12))
  data=shot(w,'tap Enter;wait 0.52','outcome');log(w);game(w);n.archive(w,w+'-paid')
  values=stats(w+'-paid');assert values[0]==3070 and values[-1]['10346']==(0 if kind=='all' else 3)
  print('outcome',kind,ground_state(w+'-paid'),flush=True)
 finally:n.step(w,'quit')
def kept(w,source):
 start(w,source)
 try:
  data=shot(w,'','loaded')
  n.archive(w,w+'-return');assert stats(w+'-return')==stats(source) and ground_state(w+'-return')==ground_state(source)
 finally:n.step(w,'quit')
if __name__=='__main__':
 assert stats(src)==base
 print('before ground',ground_state(src),flush=True)
 trygrid('grid')
 compare('floor','here');compare('body','self');compare('pool','all')
 for w in ('grid','floor','body','pool'):kept(w+'-check',w+'-paid')
