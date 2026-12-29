from make import *
w='tally-account-start';start(w,'at-tally')
try:
 for ident in ('92715','92796'):
  rows=known(w,ident,'elder-'+ident)
  print(ident,rows,flush=True)
  opt=next((s for i,s in enumerate(rows) if i and re.fullmatch('[a-z]',rows[i-1]) and ('something wrong' in s.lower() or 'troubles' in s.lower())),None)
  if opt:
   rows=chooseLine(w,rows,opt,'terms-'+ident);print('terms',rows,flush=True)
   if 'farmer' in ' '.join(rows).lower():
    capture(w,'seed-account-terms');close(w);n.archive(w,'tally-account-offered');break
  close(w)
finally:
 n.step(w,'quit')
