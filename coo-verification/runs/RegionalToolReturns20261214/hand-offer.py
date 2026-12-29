from revisit import *
# Read-only navigation to the finite Sill pocket with the borrowed tool.
w='borrowed-in-sill';start(w,'rented-through-continue');travel(w,-3,3);n.archive(w,'at-sill');a=read(r/'at-sill')
print('pocket',entities(a,'SillSettlingDeposit'),flush=True)
d=approach(w,entities(a,'SillSettlingDeposit')[0][0]);rows=n.cm(w,d,'pocket-choices');print(rows,flush=True);capture(w,'sill-pocket');close(w);n.archive(w,'at-pocket');n.step(w,'quit')
