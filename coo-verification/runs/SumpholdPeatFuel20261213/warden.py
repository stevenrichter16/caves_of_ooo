import navigate as n,sys
w=n.w='village-supplies';n.cmd(n.r/'play.py','start',w,'first-market-fed');n.step(w,'wait 0.55;tap C;wait 1.15')
d=n.seek('23167');rows=n.chat(w,d,'warden');print(rows,flush=True)
n.pick(w,rows,'trade');rows=n.snap(w,'supplies');print(rows[:75],flush=True)
for term in ['torch','mushroom']:
 rows=n.snap(w,'before-'+term);assert term in rows[:rows.index('Sell from your pack')],(term,rows)
 n.step(w,'rep 18 Up;wait 0.2');start=rows.index('Drams')+1;index=rows[start:rows.index('Sell from your pack'):3].index(term)
 if index:n.step(w,f'rep {index} Down;wait 0.15')
 n.step(w,'tap Enter;wait 0.2');print(n.snap(w,'quote-'+term)[-9:],flush=True);n.step(w,'tap Y;wait 0.35')
n.step(w,'tap Escape;wait 0.3');n.archive(w,'fire-supplies');n.step(w,'quit')
