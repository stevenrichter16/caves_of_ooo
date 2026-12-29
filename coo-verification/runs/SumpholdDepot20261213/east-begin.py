import navigate as n
w=n.w='east-walk'
n.cmd(n.r/'play.py','start',w,'by-peat-cutter')
n.step(w,'wait 0.55;tap C;wait 1.1')
d=n.seek('23118')
rows=n.chat(w,d,'opening');rows=n.choose(w,rows,'Is something wrong','job')
rows=n.choose(w,rows,'see to it','undertake');print(rows,flush=True)
for i in range(3):
 s=(n.r/w/'state.txt').read_text()
 if s.startswith('input=Normal'):break
 if any('Clear the bandfrogs' in row for row in rows) and any(n.re.fullmatch('[a-z]',row) and 'Clear the bandfrogs' in rows[j+1] for j,row in enumerate(rows[:-1])):
  rows=n.choose(w,rows,'Clear the bandfrogs','approach');continue
 n.step(w,'tap Escape;wait 0.25');rows=[]
assert (n.r/w/'state.txt').read_text().startswith('input=Normal')
n.archive(w,'east-accepted')
n.step(w,'tap LeftShift Comma;wait 0.35;tap D;wait 0.4;tap LeftShift Period;wait 1')
n.archive(w,'east-arrived')
print((n.r/w/'state.txt').read_text().split('map:')[0],flush=True)
n.step(w,'quit')
