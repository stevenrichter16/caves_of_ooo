from replay import *
def talk(w):
 a=read(n.cur);d=approach(w,entities(a,'SaccharineEnvoy')[0][0]);return n.chat(w,d,'hello')
def offer(w,src):
 start(w,src);rows=talk(w);rows=n.choose(w,rows,'Is something wrong','proposal');n.step(w,'tap Right;wait 0.25');print('page2:',n.snap(w,'terms-right')[:18],flush=True)
 rows=n.choose(w,rows,"I'll see to it",'accepted');print('accepted',rows[:22],flush=True)
 if not any('continuity surcharge' in l for l in rows):
  terms=[l for l in rows if 'Third Retreat' in l or 'troubles this place' in l or 'work coming' in l or 'wrong here' in l]
  print('exact status options',rows,flush=True)
  if terms:rows=n.choose(w,rows,terms[0],'active-job')
 print('status',rows,flush=True);capture(w,'live-payment-terms');n.step(w,'tap Escape;wait 0.3');n.archive(w,'active-'+w);n.step(w,'quit')
if __name__=='__main__':offer('east-baseline','envoy-doorstep')
