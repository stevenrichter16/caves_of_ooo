from use import *
def packed(src):
 d=read(r/src); ids={}
 for k,(id,bp,b) in d['entries'].items():
  if bp!=P: continue
  if d['field_ref'](b,'InInventory')==d['pid']:ids[id]='pack'
  elif k in d['cells']:ids[id]=d['cells'][k]
 print(src,d['metadata']['Turn'],ids,flush=True)
 return ids
def site(w,src):
 launch(w,src)
 first=packed(src)
 assert len(first)==11
 t=show(w,'tap LeftShift Comma;wait .4');assert 'zone=WorldMap' in t
 t=show(w,'tap Numpad9;wait .2;tap D;wait .3;tap LeftShift Period;wait .7');assert 'zone=Overworld.12.9.0' in t
 keys=';'.join('tap '+letter.upper() for letter in 'panel')
 n.step(w,'tap I;wait .2')
 rows=n.snap(w,'current')
 if 'AVAILABLE GEAR' in rows:n.step(w,'tap Tab')
 a=step(w,'tap Slash;'+keys+';tap Enter;tap End;tap Enter;wait .28','proof-eleven')
 assert 'build with panels (11)' in a,a[-530:]
 t=show(w,'tap Enter;tap Numpad7;tap Enter;wait .2')
 print([q for q in t.splitlines() if q.startswith('placement=')])
 assert 'tick=5360 ' in t and t.startswith('input=AwaitingDirection')
 t=show(w,'tap RightArrow;tap Enter;wait .2;tap Escape')
 assert 'tick=5370 ' in t and t.startswith('input=Normal')
 n.archive(w,w+'-built');finish(w)
 after=packed(w+'-built')
 assert len(after)==11 and set(after)==set(first)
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
if __name__=='__main__':site('building','match-exact-continued')
