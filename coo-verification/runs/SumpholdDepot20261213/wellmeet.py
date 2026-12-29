import navigate as n
w=n.w='parrit-terms'
n.cmd(n.r/'play.py','start',w,str(n.r.parent/'WellmeetFilterDelivery20261201/fixture'))
n.step(w,'wait 0.6;tap C;wait 1.1')
d=n.seek('14569');n.cm(w,d,'counter')
n.step(w,'tap Down;wait 0.22')
rows=n.snap(w,'filter-offer')
if not any('filter-sand' in t and '6 lb' in t for t in rows):
 for i in range(8):
  n.step(w,'tap Down;wait 0.15');rows=n.snap(w,'filter-offer')
  if any('filter-sand' in t and '6 lb' in t for t in rows):break
assert '6 lb' in str(rows) and '12 drams' in str(rows) and 'fire clay' in str(rows) and 'marked banks' not in str(rows), rows
print(rows,flush=True)
n.step(w,'tap Escape;wait 0.25;quit')
