import navigate as n
w=n.w='cut-report'
n.cmd(n.r/'play.py','start',w,'cut-after-contact');n.step(w,'wait 0.55;tap C;wait 1.10')
n.step(w,'tap LeftShift Comma;wait 0.35;tap A;wait 0.35;tap LeftShift Period;wait 1')
d=n.seek('23118');n.archive(w,'cut-before-report')
rows=n.chat(w,d,'dovrin');print(rows,flush=True)
if any('east cut' in t.lower() for t in rows):
 rows=n.choose(w,rows,'east cut','complete');print(rows,flush=True)
for i in range(3):
 s=(n.r/w/'state.txt').read_text()
 if s.startswith('input=Normal'):break
 if any(k in str(rows).lower() for k in ('take the pay','collect my','report back','claim reward')):
  term=next(k for k in ('take the pay','collect my','report back','claim reward') if k in str(rows).lower());rows=n.choose(w,rows,term,'receipt');print(rows,flush=True)
 else:n.step(w,'tap Escape;wait 0.3');rows=[]
n.archive(w,'cut-report-saved')
print((n.r/w/'state.txt').read_text().split('see:')[0],flush=True)
n.step(w,'quit')
