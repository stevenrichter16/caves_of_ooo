from verify import *
def check(w,src,wait):
 start(w,src)
 try:
  if wait:
   n.step(w,'tap Period;wait 0.32');log(w)
  rows=show(w,'D' if wait else 'S','spot')
  assert 'sumpsieve' in rows[0]
  n.pick(w,rows,'examine');capture(w,'reading');back(w)
  print('read', (r/w/'reading.labels.txt').read_text()[:381],flush=True)
  mo=snapspot(w,'result',7640,(35,12) if wait else (34,13))
  assert mo==(0 if wait else 9),mo
  a=read(r/(w+'-result'));e=a['entries'];f=a['field_ref']
  for k,(i,b,t) in e.items():
   if i in ['19151','19261','23330']:
    print(w,i,b,a['cells'][k],[(q,f(t,q)) for q in ['LastNaturalRainWindow','LastNaturalRainWorldTick','MoistureTicks','TicksInStage'] if f(t,q)!=None],flush=True)
 finally:n.step(w,'quit')
if __name__=='__main__':
 check('wait',base,True);check('rain','dry-south',False)
