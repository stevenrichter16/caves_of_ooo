from passage import *
with session('next-witness',at_yard+'first-walk') as w:
 print(state(w).splitlines()[1])
 n.step(w,'rep 4 S;wait .42')
 s=state(w);print(s.splitlines()[1],brief(s)[-4:])
 n.archive(w,'next-last-step')
 n.step(w,'tap S;wait .43')
 s=state(w)
 print(s.splitlines()[1],brief(s)[-6:])
 (r/w/'observed.txt').write_text(s)
