import navigate as n,sys
w=n.w=sys.argv[1]
n.step(w,'tap Y;wait 0.3;tap Escape;wait 0.25');n.archive(w,w+'-purchased')
print((n.r/w/'state.txt').read_text()[:250],flush=True)
for d in ['S','Numpad1','A','Numpad3','D','Numpad7','W','Numpad9']:
 rows=n.cm(w,d,'build-'+d)
 if any('build unlit campfire' in s.lower() for s in rows):
  n.pick(w,rows,'build unlit campfire');break
 n.step(w,'tap Escape;wait 0.3')
else:raise RuntimeError(rows)
n.archive(w,w+'-unlit');rows=n.cm(w,d,'fire')
print(rows,flush=True)
if not any('peat' in s.lower() for s in rows):
 t=next((s for s in rows if any(a in s.lower() for a in ('fuel fire','feed','tend fire','campfire')) and s not in rows[:1]),None)
 if t:n.pick(w,rows,t);rows=n.snap(w,'feed')
print(rows,flush=True)
if any('peat' in s.lower() for s in rows):
 n.pick(w,rows,'peat');n.archive(w,w+'-fed');rows=n.cm(w,d,'after-use');print(rows,flush=True)
 if any(s.lower()=='examine' for s in rows):
  n.pick(w,rows,'examine');print(n.snap(w,'examine-fuel')[:40],flush=True)
 n.step(w,'tap Escape;wait 0.25');n.step(w,'quit')
