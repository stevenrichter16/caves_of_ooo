import navigate as n
for w,save in [('cut-quote-before','by-peat-cutter'),('cut-quote-after','cut-reward-paid')]:
 n.w=w;n.cmd(n.r/'play.py','start',w,save);n.step(w,'wait 0.55;tap C;wait 1.08')
 d=n.seek('23118');rows=n.chat(w,d,'talk')
 n.pick(w,rows,'trade')
 rows=n.snap(w,'wares');print(w,rows[:57],flush=True)
 n.step(w,'tap Escape;wait 0.35;quit')
