from farm import *
def end(w,name):
 close(w);n.archive(w,name);receipt(name);n.step(w,'quit')
def switched():
 w='changed-mind';start(w,'letter-committed');rows=status(w);rows=chooseLine(w,rows,'25 drams','gave-cash');print('payment',rows,flush=True)
 txt=' '.join(rows).lower();assert '[x]' in txt and 'next turn' in txt and 'no longer need' in txt and 'giving this up' not in txt
 capture(w,'payment-and-notice');end(w,'still-has-notice')
def remembered(w,src,expect):
 start(w,src);a=read(r/src);ident=entities(a,'Farmer')[0][0];rows=known(w,ident,'met');print('root',rows,flush=True);assert sum('seed account at tally' in t.lower() for t in rows)==1
 rows=chooseLine(w,rows,'seed account at Tally','answer');print('farmer',rows,flush=True);assert expect in ' '.join(rows).lower()
 capture(w,'farmers-answer');end(w,w+'-continued')
def oldpaid():
 w='honored-payment';start(w,'paid-committed');rows=status(w);print('rescued',rows,flush=True)
 assert '[x]' in ' '.join(rows) and not any('giving this up' in l for l in rows)
 close(w);n.step(w,'tap Period;wait 0.25');report(w);end(w,'restored-pay-report')
def finalletter():
 w='final-delivery';start(w,'letter-sill');a=read(r/'letter-sill');ident=entities(a,'Farmer')[0][0];rows=known(w,ident,'first');rows=chooseLine(w,rows,'seed account','given')
 print('returned receipt',rows,flush=True);t=' '.join(rows).lower();assert 'after harvest' in t and 'tally' in t and '[x]' in t
 capture(w,'received-and-return');end(w,'revised-letter-delivered')
def pitcher():
 w='new-offer';start(w,src);rows=known(w,povra,'root');rows=chooseLine(w,rows,'something wrong','new-pitch');print('pitch',rows,flush=True);capture(w,'two-ways');close(w);n.step(w,'quit')
if __name__=='__main__':pitcher();switched();oldpaid();finalletter();remembered('cleared-memory','paid-farmer-compared','paid for');remembered('notice-memory','notice-farmer-compared','wait for harvest')
