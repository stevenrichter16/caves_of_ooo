from refitplay import *
exec(open('compare.py').read().split('orig,stock=')[0])
def confirm(w,src):
 openat(w,src)
 assert 'door=17654@34,15 closed=True' in held(w)
 assert room.panels(w)==26
 openplan(w,how='key')
 a=outcome(w,'continued','tap Enter;wait .2;tap Enter')
 assert '18 in place' in a and 'No extra parts needed' in a
 leave(w)
 rest(w,w+'-kept')
def audit():
 final,bags=at('south-finished')
 for name in ('early-side','shifted'):
  parts,pack=at(name)
  assert set(parts)==set(final) and bags==pack
  assert sorted(parts.values())==sorted(final.values())
  print(name,'same installed parts, positions by kind and carried identities')
 p,b=at('firstdoor-last')
 f,g=at('shifted')
 corner,=[i for i,t in p.items() if t==('TimberWallPanel',(36,15))]
 assert f[corner]==('TimberWallPanel',(36,14))
 print('corner',corner,'same id moved to east gap')
 assert at('shift-check-kept')==(f,g)
 assert at('earlier-check-kept')==at('early-side')
if __name__=='__main__':
 confirm('shift-check','shifted')
 confirm('earlier-check','early-side')
 audit()
