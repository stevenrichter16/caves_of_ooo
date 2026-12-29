from onsets import *
hot=at_yard+'checked-haul-save'
quiet=at_yard+'approach'
waitkey='padmod East;wait .15'
def tick(s):return int(re.search(r' tick=(\d+)',location(s))[1])
def do(w,keys,tag,shot=False):
 n.step(w,keys+';wait .29')
 s=state(w)
 print(w,tag,s.splitlines()[0][:110],location(s),brief(s)[-3:],flush=True)
 (r/w/(tag+'.txt')).write_text(s)
 if shot:capture_scene(w,tag)
 return s
def first(w,initial,record=False):
 with session(w,initial) as w:
  a=state(w);print(w,'start',location(a),[x for x in a.splitlines() if x.startswith('actor:')][:6],flush=True)
  s=do(w,waitkey,'menu')
  assert s.startswith('input=ControllerMenu')
  if record: capture(w,'wait-menu')
  b=do(w,'pad East','back')
  assert tick(a)==tick(b) and b.startswith('input=Normal')
  c=do(w,waitkey+';pad DpadDown;pad South;wait .51','ten',record)
  assert c.startswith('input=Normal')
  d=do(w,waitkey+';pad South;wait .27','one')
  assert tick(d)>tick(c)
  return a,b,c,d
def prior():
 for w,initial in [('before-threat',hot),('before-quiet',quiet)]:
  first(w,initial,w=='before-threat')
if __name__=='__main__':
 for arg in sys.argv[1:]:globals()[arg]()
