import navigate as n,sys
w=n.w=sys.argv[1];save=sys.argv[2];n.cmd(n.r/'play.py','start',w,save);n.step(w,'wait 0.55;tap C;wait 1.15')
def shelf(prefix):
 d=n.seek('23118');rows=n.chat(w,d,prefix+'-chat')
 if any("It's done" in t for t in rows):
  rows=n.choose(w,rows,"It's done",prefix+'-claim')
  if any("Collect reward" in t for t in rows):
   n.pick(w,rows,'Collect reward');n.step(w,'tap Escape;wait 0.25');n.archive(w,w+'-reward');d=n.seek('23118');rows=n.chat(w,d,prefix+'-chat2')
 n.pick(w,rows,'trade'); return n.snap(w,prefix+'-wares')
rows=shelf('first')
if 'dried peat brick' not in [t.lower() for t in rows]:
 n.step(w,'tap Escape;wait 0.3;tap LeftShift Comma;wait 0.35;tap D;wait 0.35;tap LeftShift Period;wait 0.8;tap LeftShift Comma;wait 0.35;tap A;wait 0.35;tap LeftShift Period;wait 0.8')
 rows=shelf('return')
print(w,rows[:38],flush=True)
assert 'dried peat brick' in rows,rows
if 'concord' in w:
 n.step(w,'tap Escape;wait 0.3');n.archive(w,'concord-stocked');n.step(w,'quit');sys.exit()
start=rows.index('Drams')+1;inds=rows[start:rows.index('Sell from your pack'):3];i=inds.index('dried peat brick')
if i:n.step(w,f'rep {i} Down;wait 0.2')
print(n.snap(w,'picked')[-9:],flush=True)
n.step(w,'tap Enter;wait 0.3');pr=n.snap(w,'purchase')
print(pr[-24:],flush=True)
