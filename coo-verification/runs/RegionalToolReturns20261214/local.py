from revisit import *
w='local-return';start(w,'borrowed');rows=dialogue(w,'borrowed');rows=select(w,rows,"return a loan",'return-offer');print(rows,flush=True);rows=select(w,rows,'Return 1 loan','local-refund')
rows=select(w,rows,'work tools','same-sieve');print(rows,flush=True);assert any('Hand sieve | 8 Ink, 4 back' in t for t in rows)
close(w);n.archive(w,'returned-at-tally');local=snapshot(w,'returned-at-tally');assert local['ink']==46 and local['tools']['95219']['owner']=='95125';print(local,flush=True);n.step(w,'quit')
