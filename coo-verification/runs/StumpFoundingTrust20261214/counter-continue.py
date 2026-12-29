from counter import *
def report(w,src):
 start(w,src);rows=talk(w);term=next(s for s in rows if "It's done" in s)
 rows=choose(w,term,'report');print(w,'report choices',rows[-18:],flush=True)
 ts=[l for i,l in enumerate(rows) if i and re.fullmatch('[a-z]',rows[i-1]) and any(t in l.lower() for t in ('collect','take the','claim','accept','finish','reward'))]
 if ts:rows=choose(w,ts[0],'paid-reward')
 close(w);n.archive(w,w+'-final');print(w,state(w).splitlines()[1],flush=True)
 quote(w,'continued-price');n.step(w,'quit')
if __name__=='__main__':report('paid-continue','east-paid-after-payment');report('free-continue','ledger-returned')
