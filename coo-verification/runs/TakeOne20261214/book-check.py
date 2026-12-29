from browse import *
w='open-book';start(w,'whole-direct-saved')
try:
 pack(w);print(inventory_rows(w),flush=True);select(w,'god recipe book')
 q=n.snap(w,'before-drop');print('book in pack',q,flush=True)
 n.cmd(r/'play.py','pick',w,'Drop');game(w);n.archive(w,'book-on-ground')
 q=n.cm(w,'Numpad5','underfoot')
 if not any('god recipe' in x.lower() for x in q) and any('everything here' in x for x in q):
  n.pick(w,q,'everything here');q=n.snap(w,'things')
 if 'God Recipe Book' in q:
  n.pick(w,q,'God Recipe Book');q=n.snap(w,'book')
 print('at book',q,flush=True)
 capture(w,'book-in-reach');game(w)
finally:n.step(w,'quit')
