from counter import *
import json
w='east-ledger';start(w,'east-control-no-payment');n.step(w,'tap LeftShift Comma;wait 0.4;tap D;tap LeftShift Period;wait 0.85')
assert 'zone=Overworld.19.18.0' in state(w),state(w)[:175]
a=snap_save(w,'abandoned-counter')
db=json.loads((Path('/Users/steven/caves-of-ooo')/'Assets/Resources/Content/Data/Documents/CodexDocuments.json').read_text())
documents=next(v for v in db.values() if isinstance(v,list));bp=next(q['Blueprint'] for q in documents if q['Id']=='lastcounter-ledger')
i=entities(a,bp)[0][0];print('ledger',bp,i,flush=True)
d=approach(w,i);rows=n.cm(w,d,'ledger-menu');print(rows,flush=True);n.pick(w,rows,'read');print(n.snap(w,'first-ledger')[:17],flush=True)
close(w);n.step(w,'tap Period;wait 0.35');n.archive(w,'after-reading');log(w)
n.step(w,'tap LeftShift Comma;wait 0.45;tap A;tap LeftShift Period;wait 1.15')
assert 'zone=Overworld.18.18.0' in state(w),state(w)[:175]
quote(w,'price-after-ledger');n.archive(w,'ledger-returned');n.step(w,'quit')
