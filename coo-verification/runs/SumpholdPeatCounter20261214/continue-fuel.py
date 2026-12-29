import navigate as n
w=n.w='fuel-return';n.cmd(n.r/'play.py','start',w,'clear-market-fed')
n.step(w,'wait 0.55;tap C;wait 1.15')
n.archive(w,'reloaded-fuel')
for d in ['S','Numpad1','A','Numpad3','D','Numpad7','W','Numpad9']:
 rows=n.cm(w,d,'camp-'+d)
 if rows and 'campfire' in rows[0].lower() and any(t.lower()=='examine' for t in rows):
  n.pick(w,rows,'examine');rows=n.snap(w,'hearth-after-continue')
  assert 'Fuel: 10 / 30' in rows and 'Flame remaining: 0 turns' in rows,rows;break
 n.step(w,'tap Escape;wait 0.22')
else:raise RuntimeError('campfire missing')
n.step(w,'tap Escape;wait 0.3')
d=n.seek('23118');rows=n.chat(w,d,'cutter');n.pick(w,rows,'trade');rows=n.snap(w,'remaining-stock')
i=rows.index('dried peat brick');assert rows[i+1]=='×1',rows[i:i+3]
print('Continue kept the cold fire and one unsold brick', rows[i:i+3],flush=True)
n.step(w,'tap Escape;wait 0.3;quit')
