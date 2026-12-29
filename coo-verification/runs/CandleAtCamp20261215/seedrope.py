from rope import *
def status(src):
 a=read(r/src);f=a['field_ref'];print(src,pose(src,False),a['metadata']['ActiveZoneID'],[(i,bp,f(b,'StackCount'),b'RopeShortcut'in b,b'StairsUp'in b or b'StairsDown' in b)for k,(i,bp,b)in a['entries'].items()if bp=='RopeAnchor'and b'RopeShortcut'in b or bp=='KnotflaxCord' and f(b,'InInventory')==a['pid']],flush=True)
def prep(w,mode):
 start(w,'before-beside')
 try:
  n.step(w,'ropefixture '+mode+';wait 0.25');result=(r/w/'fixture.txt').read_text();print(result);assert 'bundle='in result
  n.archive(w,w+'-one');status(w+'-one')
  rows=look(w,'W','north');capture(w,'bundle')
  if any('gather' in s.lower() for s in rows):n.pick(w,rows,'gather')
  elif any('harvest' in s.lower()for s in rows):n.pick(w,rows,'harvest')
  else:raise AssertionError(rows)
  watch(w);game(w);n.archive(w,w+'-three');status(w+'-three')
 finally:n.step(w,'quit')
if __name__=='__main__':
 prep('paired','paired')
 prep('unpaired','empty')
