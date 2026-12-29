from make import *
src='../WardOil20261214/tally-account-offered'
povra='92715'
def headings(w,who,tag):return known(w,who,tag)
def receipt(name):
 a=read(r/name);f=a['field_ref'];print(name,a['metadata']['ActiveZoneID'],a['metadata']['Turn'],a['metadata']['HPSummary'],f(a['player'],'Drams'),[(i,bp) for i,bp,b in a['entries'].values() if bp=='SealedLetter' and f(b,'InInventory')==a['pid']],flush=True)
def accept():
 w='offer';start(w,src);rows=known(w,povra,'hello');rows=chooseLine(w,rows,'something wrong','pitch');rows=chooseLine(w,rows,"see to it",'yes');close(w);n.archive(w,'accepted');receipt('accepted');n.step(w,'quit')
def status(w):
 rows=known(w,povra,'intro');return chooseLine(w,rows,'About an outstanding account','terms')
def report(w):
 rows=known(w,povra,'offer-report');print('report options',rows,flush=True);rows=chooseLine(w,rows,"It's done",'terms-reward');print(rows,flush=True);rows=chooseLine(w,rows,'Collect reward','reported');close(w)
def both(w,term):
 start(w,'accepted')
 rows=status(w);print('status',rows,flush=True)
 rows=chooseLine(w,rows,term,'after-choice');print('after',rows,flush=True);close(w);n.archive(w,w+'-committed');receipt(w+'-committed')
 if w=='paid':
  n.step(w,'tap Period;wait 0.25');report(w);n.archive(w,'paid-reported');receipt('paid-reported')
 travel(w,0,-4);a=snap_save(w,w+'-sill');print('farmers',entities(a,'Farmer'),flush=True);n.step(w,'quit')
if __name__=='__main__':
 accept();both('paid','25 drams')
