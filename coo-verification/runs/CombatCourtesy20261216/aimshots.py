from target import *
def point(w,x,y,name,confirm=False):
 n.step(w,'paddirected %d %d LeftShoulder %s%s;wait .35'%(x,y,name,'' if confirm else ' release'))
 info=(r/w/(name+'.txt')).read_text().strip()
 a=state(w)
 print(w, name, info,location(a),watch(a)[:3],contacts(w)[:2],flush=True)
 (r/w/(name+'-after.txt')).write_text(a)
 return info,a
def compare(label):
 pre=None
 with session(label,near) as w:
  a=state(w)
  assert tick(a)==3610 and 'at=59,9 ' in a
  n.step(w,'watch')
  for x,y,shot,coord in ((0,-1,'wounded','59,10'),(1,-1,'soaked','60,10'),(0,1,'empty','59,8')):
   q,s=point(w,x,y,shot)
   assert 'cue=InspectTarget '+coord in q and location(s)==location(a) and watch(s)==watch(a) and not contacts(w)
  capture_scene(w,'released')
  q,s=point(w,1,-1,'picked',True)
  assert 'cue=InspectTarget 60,10' in q and tick(s)==3620 and '60,10 hp=14' in contacts(w)[0]
  print('paid',location(s),brief(s)[-8:],flush=True)
  pre=s
  n.archive(w,w+'-after')
 with session(label+'-return',label+'-after') as w:
  a=state(w)
  (r/w/'restored.txt').write_text(a)
  print('restored',location(a),watch(a),flush=True)
  assert location(a)==location(pre)
  actors=lambda s:sorted(l for l in watch(s) if l.startswith('actor:'))
  assert actors(a)==actors(pre)
  if any('60,10 HP' in l for l in actors(a)):
   q,s=point(w,1,-1,'again')
   assert 'cue=InspectTarget 60,10' in q and location(s)==location(a)
 with session(label+'-friendly',at_yard+'next-adjacent') as w:
  a=state(w)
  n.step(w,'watch')
  assert 'Kesset Rillpost, warden at 39,19' in a
  q,s=point(w,0,-1,'warden',True)
  assert '39,19' in q and location(s)==location(a) and not contacts(w) and 'No visible enemy there.' in brief(s)[-1]
  print('ordinary LB',brief(s)[-1],flush=True)
if __name__=='__main__':compare(sys.argv[1])
