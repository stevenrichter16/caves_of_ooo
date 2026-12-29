from settle import *
w='delivery-return'
close(w);rows=say(w);term=next(t for t in rows if "It's done: the third retreat" in t);rows=n.choose(w,rows,term,'road-report')
assert any('collect reward' in t.lower() for t in rows),rows
capture(w,'report-reward');rows=n.choose(w,rows,'collect reward','paid');close(w);a=snap_save(w,'reported-cloak');print(a['metadata']['Turn'],a['field_ref'](a['player'],'Drams'),a['metadata']['HPSummary'],flush=True);n.step(w,'quit')
