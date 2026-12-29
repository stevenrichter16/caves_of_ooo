import navigate as n
w=n.w='contract-tick';n.cmd(n.r/'play.py','start',w,'after-contract')
n.step(w,'wait 0.55;tap C;wait 1.1;tap Period;wait 0.3')
d=n.seek('23118');rows=n.chat(w,d,'visit');print(rows,flush=True)
for j in range(3):
 vals=[t for k,t in enumerate(rows) if k and n.re.fullmatch('[a-z]',rows[k-1])]
 term=next((t for t in vals if any(v in t.lower() for v in ('collect','about the east cut','reward'))),None)
 if not term:break
 rows=n.choose(w,rows,term,'visit'+str(j));print(rows,flush=True)
n.step(w,'tap Escape;wait 0.4');n.archive(w,'paid-concord');print((n.r/w/'state.txt').read_text()[:260],flush=True);n.step(w,'quit')
