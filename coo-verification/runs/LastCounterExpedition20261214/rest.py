from counter import *
w='prepare'
close(w)
for i in ('80827','80370','80366','80834','79024'):
 d=approach(w,i);rows=n.cm(w,d,'rest-'+i);print(i,rows,flush=True)
 terms=[s for j,s in enumerate(rows) if j and re.fullmatch('[a-z]',rows[j-1]) and ('sleep' in s.lower() or 'rest' in s.lower()) and 'until' not in s.lower()]
 if terms:
  n.pick(w,rows,terms[0]);log(w);close(w)
  if int(re.search(r' hp=(\d+)',state(w)).group(1))>=40:break
 else: close(w)
a=snap_save(w,'rested');print(a['metadata']['HPSummary'],flush=True)
