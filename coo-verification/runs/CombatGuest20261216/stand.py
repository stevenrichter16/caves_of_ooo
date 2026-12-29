from controlled import *
def stand(w,src=seed):
 with entered(w,src):
  n.step(w,'watch;guest-setup person;wait .25')
  name='clothclaim:65:Overworld.5.18.0'
  s=readguest(w,'start')
  for i in range(1,13):
   pos={ident:(int(x),int(y)) for ident,x,y in re.findall(r'\| (\S+)@(\d+),(\d+)',s)}
   if '2699' not in pos or 'You are dead.' in state(w):return
   if name+':p0' not in pos:k='Period'
   else:
    a,b=pos['2699'];x,y=pos[name+':p0']
    k={(1,0):'D',(-1,0):'A',(0,1):'S',(0,-1):'W',(-1,-1):'Numpad7',(-1,1):'Numpad1',(1,-1):'Numpad9',(1,1):'Numpad3'}.get((x-a,y-b),'A' if i==1 else 'Period')
   n.step(w,'tap '+k+';wait .45')
   s=readguest(w,'turn'+str(i),i==1)
   if 'paid=True' in s:
    n.step(w,'wait 1.2')
    capture(w,'thanks')
    clear(w)
    s=readguest(w,'defended',True)
    assert 'money=40' in s and 'paid=True' in s
    n.archive(w,w+'-saved')
    print('RESOLVED',flush=True);return
   if not state(w).startswith('input=Normal'):clear(w)
if __name__=='__main__':stand(*sys.argv[1:])
