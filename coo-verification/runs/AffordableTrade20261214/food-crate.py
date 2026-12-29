from store import *
w='food-crate';start(w,'../PickupWeight20261201/exact-fit-continued')
def op(w,suffix):
 d=approach(w,'18295');q=n.cm(w,d,'crate-'+suffix);print('actions',q,flush=True)
 if not any('store' in t.lower() or t.lower().startswith('open') for t in q):
  n.pick(w,q,'everything here');q=n.snap(w,'cooccupants-'+suffix);n.pick(w,q,'crate');q=n.snap(w,'crate-alone-'+suffix);print('specific',q,flush=True)
 return q
try:
 q=op(w,'deposit');n.pick(w,q,'open');n.step(w,'tap Right;wait .18');q=n.snap(w,'pack-for-crate');print('deposit rows',q,flush=True)
 n.pick(w,q,'dried meat');q=n.snap(w,'stored');print('stored',q,flush=True)
 game(w);n.step(w,'tap G;wait .15');q=n.snap(w,'ground');n.pick(w,q,'fire clay');game(w);n.archive(w,'space-for-one-in-crate')
 q=op(w,'withdraw');n.pick(w,q,'open');q=n.snap(w,'withdraw');print('take rows',q,flush=True);n.pick(w,q,'dried meat')
 q=n.snap(w,'refused');print('result',q,flush=True);game(w);n.archive(w,'after-crate-refusal')
finally:n.step(w,'quit')
