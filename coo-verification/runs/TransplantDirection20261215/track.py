from choice import *
def readings(s):
 a=read(r/s);f=a['field_ref'];e=a['entries']
 print(s,a['metadata']['Turn'],flush=True)
 for k,(i,b,t) in e.items():
  p=a['cells'].get(k)
  if p in [(34,13),(35,13),(35,12)] and b in ('Grass','SumpsieveCrop'):
   print(p,i,b,*[(key,f(t,key)) for key in ['LastNaturalRainWindow','MoistureTicks','TicksInStage'] if f(t,key)!=None])
for s in ['prior-beds','test-cancel','test-watered','test-southeast','returned-after','dry-south','dry-standing','dry-underfoot']:readings(s)
