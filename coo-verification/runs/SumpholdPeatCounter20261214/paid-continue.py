import navigate as n
w=n.w='paid-return';n.cmd(n.r/'play.py','start',w,'paid-final-stocked');n.step(w,'wait 0.55;tap C;wait 1.15')
n.archive(w,'reloaded-contract')
d=n.seek('23118');rows=n.chat(w,d,'cutter');n.pick(w,rows,'trade');rows=n.snap(w,'contract-remains')
i=rows.index('dried peat brick');assert rows[i+1]=='×1';print('Continue kept the one-brick contract lot.',rows[i:i+3])
n.step(w,'tap Escape;wait 0.25;quit')
