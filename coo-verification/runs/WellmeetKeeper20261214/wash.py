from court import *
def kin(a):
 return sorted((i,bp) for i,bp,b in a['entries'].values() if bp=='DesertBandit' and b"wellmeet.guest|stand" in b and any(id==i for id,_,_ in entities(a,bp)))
def branch():
 w='under-oath';start(w,prior+'two-envelopes')
 rows=converse(w,'95028','host');rows=pickline(w,rows,'I sit, and I am','oath')
 print('oath',rows,flush=True);close(w)
 travel(w,0,1);a=summary(w,'wash-before');before=kin(a);print('kin before',before,flush=True);assert len(before)==3
 travel(w,0,-1);rows=converse(w,'95028','back')
 rows=pickline(w,rows,'About under the cloth','open');print('options',rows,flush=True)
 rows=pickline(w,rows,'Pay Harl','price');print('price',rows,flush=True);close(w);a=summary(w,'forty-five-paid')
 assert a['field_ref'](a['player'],'Drams')==624
 n.step(w,'tap Period;wait 0.2');rows=converse(w,'95028','reporting')
 rows=pickline(w,rows,"It's done",'paid-report');print('account',rows,flush=True)
 assert '45 drams' in ' '.join(rows);capture(w,'host-after-payment')
 rows=pickline(w,rows,'Collect reward','claimed');close(w);summary(w,'paid-and-reported')
 travel(w,0,1);a=summary(w,'wash-after');print('kin afterward',kin(a),flush=True);assert before==kin(a)
 n.step(w,'quit')
if __name__=='__main__':branch()
