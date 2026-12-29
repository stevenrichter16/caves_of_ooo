from shadeplay import *
def cisstate(archive):
 a=read(r/archive);e=[(i,a['field_ref'](body,'Stock'),pos)for k,(i,bp,body) in a['entries'].items() if bp=='Cistern' and (pos:=a['cells'].get(k))==(75,15)]
 print('cistern',archive,pose(archive,False),e,flush=True)
 return e
def trywater(w,src,drink=False):
 start(w,src)
 try:
  cisstate(src)
  rows=look(w,'Numpad7','offer')
  if 'drink water here' not in ' '.join(rows).lower() and drink:return
  n.pick(w,rows,'examine');print('details',capturetext(w,'reader')[:518],flush=True);game(w)
  if drink:
   for j in range(3):
    rows=look(w,'Numpad7','before'+str(j))
    if 'drink water here' not in ' '.join(rows).lower():break
    n.pick(w,rows,'drink water here');watch(w);game(w);n.archive(w,w+'-'+str(j));cisstate(w+'-'+str(j))
   rows=look(w,'Numpad7','empty');n.pick(w,rows,'examine')
   print('last',capturetext(w,'emptyread')[:487],flush=True);game(w)
 finally:n.step(w,'quit')
if __name__=='__main__':trywater('before-water','cistern-east',True)
