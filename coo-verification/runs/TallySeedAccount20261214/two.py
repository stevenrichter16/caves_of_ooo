from visit import *
def letters(name):
 a=read(r/name);f=a['field_ref'];return [(i,f(b,'StackCount') or 1,'tally' if b'tally.account|notice' in b else 'wellmeet' if b'wellmeet.guest|keepers' in b else 'other') for i,bp,b in a['entries'].values() if bp=='SealedLetter' and f(b,'InInventory')==a['pid']]
def get_second():
 w='two-errands';start(w,'letter-committed');travel(w,-2,2);a=snap_save(w,'wellmeet-with-notice');hosts=entities(a,'TentRightHost');print('hosts',hosts,flush=True);rows=known(w,hosts[0][0],'first')
 print('host',rows,flush=True);rows=chooseLine(w,rows,'something wrong','offer');print('offered',rows,flush=True);rows=chooseLine(w,rows,'see to it','accepted');close(w)
 rows=known(w,hosts[0][0],'back');rows=chooseLine(w,rows,'About under the cloth','decision');print('choices',rows,flush=True);rows=chooseLine(w,rows,"I'll carry",'two');close(w)
 n.archive(w,'two-envelopes');print('two live consignments',letters('two-envelopes'),flush=True);assert set(l[2] for l in letters('two-envelopes'))=={'tally','wellmeet'}
 n.step(w,'quit');w='letters-continue';start(w,'two-envelopes');n.archive(w,'two-envelopes-continued');assert letters('two-envelopes')==letters('two-envelopes-continued')
 travel(w,2,-6);a=snap_save(w,'two-at-sill');rows=known(w,entities(a,'Farmer')[0][0],'farmer');rows=chooseLine(w,rows,'seed account','delivered');print('actual delivery',rows,flush=True);end(w,'kept-other-letter')
 remain=letters('kept-other-letter');assert remain==[v for v in letters('two-envelopes') if v[2]=='wellmeet'];print('kept',remain,flush=True)
def seeds(w,src):
 start(w,src);rows=known(w,'52942','farmer');rows=chooseLine(w,rows,'Trade','seeds');print('stock',rows[:72],flush=True)
 item=next(t for t in rows if 'gladroot' in t.lower() and 'seed' in t.lower());buy(w,item,'seed');n.archive(w,w+'-bought');receipt(w+'-bought');n.step(w,'quit')
if __name__=='__main__':seeds('seed-repaid','cleared-memory-continued');seeds('seed-reminded','notice-memory-continued');get_second()
