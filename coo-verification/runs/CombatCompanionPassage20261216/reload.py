from verify import *
def carried(path):
 a=read(r/path); p=a['pid'];vi=next(key for key,(i,b,bod) in a['entries'].items() if i=='10070')
 owners={p:'player',vi:'companion'}
 f=a['field_ref']; ent=a['entries']
 def cargo(k):
  return sorted((owners[token],i,bp,f(body,'StackCount') or 1,f(body,'Volume'),f(body,'Capacity')) for i,bp,body in ent.values() if (token:=f(body,k)) in owners)
 return {'tick':a['metadata']['Turn'],'place':a['metadata']['ActiveZoneID'],'pack':cargo('InInventory'),'equipment':cargo('Equipped'),'hp':a['metadata']['HPSummary'],'drams':f(a['player'],'Drams'),'cells':[a['cells'][p],a['cells'][vi]]}
def visible(s):
 return [x for x in s.splitlines() if x.startswith(('zone=','actor: Kesset Lowbank','actor: sari-snake','pack:','slots:'))]
def verify(w):
 u=w+'-again'
 with session(u,w+'-save'):
  o=rec(u,'continued','wait .25',True)
  old=(r/w/'saved.order').read_text().strip()
  assert old==o,(old,o)
  left=visible((r/w/'saved.txt').read_text());right=visible(state(u))
  assert left==right,(left,right)
  n.archive(u,w+'-resaved')
  a,b=carried(w+'-save'),carried(w+'-resaved')
  assert a==b,(a,b)
  (r/u/'match.json').write_text(json.dumps({'before':old,'after':o,'held':a},indent=2)+'\n')
  print('MATCH',w,o[:171],len(a['pack']),len(a['equipment']),flush=True)
if __name__=='__main__':
 for arg in sys.argv[1:]:verify(arg)
