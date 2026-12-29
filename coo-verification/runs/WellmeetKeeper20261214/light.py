from visit import *
def inspect(w,src,ident,expected=None):
 start(w,src);d=approach(w,ident);n.archive(w,w+'-at-post');rows=n.cm(w,d,'contacts')
 if not any(s=='examine' for s in rows):raise RuntimeError(rows)
 n.pick(w,rows,'examine');rows=n.snap(w,'read-lantern');print(w,rows,flush=True);capture(w,'lantern-state')
 if expected:assert expected in ' '.join(rows).lower(),rows
 close(w);n.step(w,'quit')
if __name__=='__main__':
 inspect('lamp-before','../WardOil20261214/made-again','52884');inspect('lamp-stable','../WardOil20261214/steady-continued','52884')
