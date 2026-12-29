from proofs import *
def branch(s):
 w,kind,*args=s.split(':')
 origin=args[0] if args else 'earned-save'
 with session(w,origin) as j:
  def read(tag,keys,snap=True):
   z=act(j,keys+';wait .19;vault',tag,snap)
   print(tag,mode(z),(r/j/'vault.txt').read_text().splitlines()[-1],flush=True)
   print(*[l for l in z.splitlines() if l.startswith(('cursor=','patch frame='))],brief(z)[-3:],flush=True)
   return z
  before=read('before','watch;wait .15',False)
  if kind=='reload':
   prev=origin[:-5]
   old=(r/prev/'result.txt').read_text()
   def front(x):return [l for l in x.splitlines() if l.startswith(('zone=','effects=','patch frame=','subject '))]
   assert front(old)==front(before),(front(old),front(before))
   assert (r/prev/'vault.txt').read_text().splitlines()[-1]==(r/j/'vault.txt').read_text().splitlines()[0]
   if prev in ('live-strike','live-normal'):
    history=read('history','tap F2;wait .49')
    if mode(history)=='LogHistoryOpen':read('return','tap Escape;wait .18',False)
   n.archive(j,j+'-saved')
   assert compare(origin)==compare(j+'-saved')
   print("reloaded",origin,flush=True)
   return
  keys='tap Digit3;wait .24;tap Numpad6;wait .18'
  if kind in ['strike','hide','cancel','normal']:keys+=';tap Numpad9'
  if kind=='over':keys+=';tap Numpad6'
  if kind=='plain':keys+=';tap Numpad2'
  if kind=='normal':keys='tap Digit3;wait .21;tap Numpad8'
  if kind=='hide':keys='veil hide;wait .25;'+keys
  aim=read('aim',keys)
  if kind=='hide':
   read('reveal','veil show;wait .3')
   read('conceal','veil hide;wait .3')
  result=read('result',('pad East' if kind=='cancel' else 'pad South' if kind=='over' else 'tap Enter')+';wait 1.22')
  print(brief(result)[-11:],flush=True)
  if mode(result)!='Normal':
   left=read('leave','tap Escape;wait .30',False)
   assert mode(left)=='Normal' and place(left)==place(before)
  elif not w.startswith('old') and 'hp=0 ' not in place(result):
   assert kind!='hide' or place(before)==place(result)
   n.archive(j,j+'-save')
if __name__=='__main__':branch(sys.argv[1])
