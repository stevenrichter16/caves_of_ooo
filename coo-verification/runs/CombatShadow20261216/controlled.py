from encounter import *
def readguest(w,label,pic=False):
 n.step(w,'guest-read '+label)
 o=readout(w,label,pic)
 s=(r/w/'guest.txt').read_text().splitlines()[-1]
 print(s[:445],flush=True)
 return s
def control(w,mode,src=seed):
 with entered(w,src):
  n.step(w,'watch')
  if mode!='reload' and mode!='natural': n.step(w,'guest-setup '+mode+';wait .25')
  s=readguest(w,'atstart')
  if mode=='natural':
   mark(w,'focus','tap L;rep 2 Numpad1')
   clear(w)
  for i in range(1, 7 if mode=='expire' else (4 if mode in ('snake','person','natural') else 3)):
   n.step(w,'tap Period;wait .33')
   tag='after'+str(i)
   x=readguest(w,tag,i in (1,3,5))
   if 'You are dead.' in state(w) or '2699@' not in x:break
   if state(w).startswith('input=Announcement'):
    n.step(w,'wait 1.15');capture(w,'notice')
   if not state(w).startswith('input=Normal'):clear(w)
   if i==1:
    n.archive(w,w+'-saved')
   if i==3 and mode=='expire':
    n.archive(w,w+'-thawed')
if __name__=='__main__':control(*sys.argv[1:])
