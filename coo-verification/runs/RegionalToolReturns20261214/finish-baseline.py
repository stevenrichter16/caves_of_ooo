from loan import *
w='outbound';rows=n.dialog(w,'at-refund');print(rows,flush=True)
row=next(t for i,t in enumerate(rows) if i and re.fullmatch('[a-z]',rows[i-1]) and 'back' in t.lower() and ('ink' in t.lower() or 'loan' in t.lower()))
rows=choose(w,row,'returned');print(rows,flush=True);capture(w,'after-return-choices')
rows=choose(w,'fishing net','shore-before-fix');print('shore',rows,flush=True);assert not any('sieve' in t.lower() for t in rows);capture(w,'net-only-after-sieve-return')
close(w);n.archive(w,'returned-at-lake');overview(w,'returned-at-lake');n.step(w,'quit')
