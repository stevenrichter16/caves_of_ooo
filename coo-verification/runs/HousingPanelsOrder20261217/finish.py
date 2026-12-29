from use import *
def packed(src):
 d=read(r/src); ids={}
 for k,(id,bp,b) in d['entries'].items():
  if bp!=P: continue
  if d['field_ref'](b,'InInventory')==d['pid']:ids[id]='pack'
  elif k in d['cells']:ids[id]=d['cells'][k]
 print(src,d['metadata']['Turn'],ids,flush=True)
 return ids
def resume(w,src):
 first=packed(src)
 after=packed(w+'-built')
 assert len(after)==22 and set(first)<=set(after) and set(after)-set(first)=={str(i) for i in range(17604,17615)}
 k=next(i for i,a in after.items() if a==(39,11))
 j=next(i for i,a in after.items() if a==(40,11))
 print('Placed',k,j)
 assert int(k)>=17658 and int(j)<17658
 w2=w+'-return'
 launch(w2,w+'-built')
 a=n.cm(w2,'Numpad7','contact')
 if not any('take up' in q for q in a):
  n.pick(w2,a,'manage')
  a=n.snap(w2,'manage')
 print('Menu',a)
 t=show(w2,'tap '+n.key(a,'take up')+';wait .3')
 assert 'tick=5380 ' in t
 n.archive(w2,w+'-raised');finish(w2)
 final=packed(w+'-raised')
 assert final=={**after,k:'pack'}
 w3=w+'-last'
 launch(w3,w+'-raised');n.archive(w3,w+'-again');finish(w3)
 assert packed(w+'-again')==final
 print('OK recovered')
if __name__=='__main__':resume('building','match-exact-continued')
