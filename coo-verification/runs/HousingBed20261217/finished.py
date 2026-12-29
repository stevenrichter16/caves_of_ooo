from tryhere import *
def outcome(w,tag,keys=None):
 if keys:do(w,keys)
 a=n.snap(w,'proof-'+tag)
 print(w,tag,now(w),[i for i in a if 'Outside step' in i or 'Door ' in i or 'in place' in i or 'extra' in i or 'more part' in i or 'Try plan' in i or 'Unseen' in i or 'Blocked' in i],flush=True)
 return a
def finished(w,east):
 openat(w,prev+('east-again' if east else 'north-again'))
 move(w,0,0)
 trace(w)
 openplan(w,how='key')
 outcome(w,'closed','tap Enter' if east else 'wait .1')
 leave(w);move(w,1 if east else 0,0 if east else -1)
 turnDoor(w,'D' if east else 'W','open','door')
 move(w,0,0)
 openplan(w,tag='return')
 outcome(w,'open','tap Enter' if east else 'wait .1')
 leave(w)
 trace(w)
 rest(w,w+'-open')
if __name__=='__main__':
 finished('northbuilt',False)
 finished('eastbuilt',True)
