from wash import *
w='early-payment'
start(w,prior+'two-envelopes')
rows=converse(w,'95028','original');rows=pickline(w,rows,'About under the cloth','opened')
rows=pickline(w,rows,'Pay Harl','payment');close(w)
n.step(w,'tap Period;wait 0.22')
rows=converse(w,'95028','turn-in');rows=pickline(w,rows,"It's done",'paid-report')
assert '45 drams' in ' '.join(rows);capture(w,'host-after-payment');print('reward',rows,flush=True)
rows=pickline(w,rows,'Collect reward','claimed');close(w);a=summary(w,'early-pay-reported');assert a['field_ref'](a['player'],'Drams')==624
travel(w,0,1);a=summary(w,'wash-first-visit-after-pay');print('kin on first visit after payment',kin(a),flush=True)
n.step(w,'quit')
