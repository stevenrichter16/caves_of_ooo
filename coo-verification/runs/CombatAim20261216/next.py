from waits import *
near='../DrenchDirection20261215/southeast-kept'
def watch(s):
 return [l for l in s.splitlines() if (l.startswith('actor: ') and ('sari-snake' in l or 'you at' in l)) or l.startswith('tracked ') and 'sari-snake' in l]
def look():
 for label,keys in [('south','paddirected 0 -1 LeftShoulder'),('diagonal','paddirected 1 -1 LeftShoulder'),('free','pad LeftShoulder')]:
  with session('next-'+label,near) as w:
   a=state(w)
   assert tick(a)==3610 and 'at=59,9 ' in a
   print(w,location(a),watch(a),flush=True)
   n.step(w,keys+';wait .55');b=state(w)
   print(w,location(b),watch(b),brief(b)[-8:],flush=True)
   if label!='free':capture_scene(w,'contact')
   assert tick(b)>tick(a)
if __name__=='__main__':look()
