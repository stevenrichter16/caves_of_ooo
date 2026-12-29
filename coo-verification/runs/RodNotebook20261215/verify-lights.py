from field import read,r
def lights(s):
 a=read(r/s)
 result={}
 for i,bp,b in a['entries'].values():
  if i not in ('15341','15347'):continue
  k=a['string']('Enabled')
  j=b.index(k,b.index(b'LightSource'))+len(k)
  result[i]=b[j]
 print(s,result)
 return result
for s in ['supply-wick-start','camp-return-kept','camp-return-out']+[f'{prefix}-{how}-{state}' for prefix in ['before','camp'] for how in ['moss','flame'] for state in ['cancel','lit','out']]:
 assert lights(s)=={'15341':1,'15347':int(s.endswith(('-lit','-kept')))}
