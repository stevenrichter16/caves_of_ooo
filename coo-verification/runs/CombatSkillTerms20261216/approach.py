from probe import *
w='marsh';start(w,seed)
try:
 for k,t in [('rep 7 Numpad1;wait 0.55','southwest'),('tap Digit4','ready')]:
  st=shot(w,k,t);show(st);print(next((x[:317] for x in st.splitlines() if x.startswith('see:')),''),flush=True)
 n.step(w,'tap Escape;wait 0.4')
 if state(w).startswith('input=Normal\n'):n.archive(w,w+'-out')
finally:n.step(w,'quit')
