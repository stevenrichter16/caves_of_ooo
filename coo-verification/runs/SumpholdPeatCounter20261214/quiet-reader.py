import navigate as n,sys
w=n.w=sys.argv[1];target='69310'
if w!='quiet-baseline':
 n.cmd(n.r/'traveler-keys.py','start',w,'quiet-doorstep');n.step(w,'wait 0.65;tap C;wait 1.1')
d=n.seek(target)
if w=='quiet-baseline':n.archive(w,'quiet-doorstep')
rows=n.chat(w,d,'elder');print(rows,flush=True)
rows=n.choose(w,rows,'Is something wrong','directions')
print(rows,flush=True)
if w=='quiet-baseline':assert any('whole meal' in t for t in rows)
else:assert 'Olderdeep' in ' '.join(rows) and 'tepuibone' in ' '.join(rows)
n.step(w,'tap Escape;wait 0.25')
if w!='quiet-baseline':n.archive(w,'quiet-after-directions')
n.step(w,'quit')
