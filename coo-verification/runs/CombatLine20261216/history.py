from landplay import *
with session('slip-history','fresh1-step-save') as w:
 a=state(w);assert 'You slip on the ice!' in a
 b=act(w,'tap F2;wait .42','history')
 capture(w,'slip')
 print('reader',mode(b),place(b),flush=True)
 c=act(w,'tap Escape','return')
 assert mode(c)=='Normal' and essentials(a)==essentials(c)
