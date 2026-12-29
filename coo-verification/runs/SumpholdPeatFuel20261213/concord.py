import navigate as n
w=n.w='contract'
n.cmd(n.r/'play.py','start',w,'pest-purse');n.step(w,'wait 0.55;tap C;wait 1.1')
d=n.seek('23118');rows=n.chat(w,d,'intro');rows=n.choose(w,rows,'Is something wrong','offer');rows=n.choose(w,rows,'see to it','accept')
rows=n.choose(w,rows,'About the east cut','work');print(rows,flush=True)
for j in range(5):
 options=[(k,t) for k,t in enumerate(rows) if k and n.re.fullmatch('[a-z]',rows[k-1])]
 term=next((t for k,t in options if any(v in t.lower() for v in ('pay the concord','collect reward','about the east cut'))),None)
 if not term:break
 rows=n.choose(w,rows,term,'outcome'+str(j));print(rows,flush=True)
 if 'input=Normal' in (n.r/w/'state.txt').read_text():break
n.step(w,'tap Escape;wait 0.35');n.archive(w,'after-contract');n.step(w,'quit')
