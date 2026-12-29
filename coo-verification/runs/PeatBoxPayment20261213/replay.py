from drive import *
import json
def rd(base):return json.loads(cmd(r.parent/'RessaSoftRoute20261201/read-order.py',base))
def start(w,src):
 cmd(r/'play.py','start',w,src);s=step(w,'wait 0.6;tap C;wait 1.3')
 assert 'input=Normal' in s,s[:180]
def box(w):
 step(w,'tap C;tap S;wait 0.3');labels=snap(w,'box-menu' if not (r/w/'box-menu.png').exists() else 'box-after-claim')
 print(w,' | '.join(labels)[:750],flush=True);return labels
if __name__=='__main__':
 tag=sys.argv[1];w=tag+'-field';start(w,'earned' if tag=='before' else 'standing-by-box')
 if tag=='before':
  walk(w,'earned',57,14,'at-box')
  now=rd(r/'at-box');print(now,flush=True)
  if max(abs(now['buyerAt'][0]-57),abs(now['buyerAt'][1]-14))<=1:
   step(w,'rep 8 Period;wait 0.3')
  archive(w,'standing-by-box')
 before=rd(r/'standing-by-box');rows=box(w)
 if tag=='before':
  assert not any('collect clay payment' in x.lower() for x in rows),rows
  step(w,'tap Escape;wait 0.25;quit');sys.exit()
 assert any('collect clay payment' in x.lower() for x in rows),rows
 step(w,'tap '+key(rows,'collect clay payment')+';wait 0.4')
 archive(w,'verified-field-paid');a=rd(r/'verified-field-paid');print(a,flush=True)
 assert a['drams']==before['drams']+16 and a['tick']==before['tick'] and a['order']['Payout']==0 and a['cargoID']==before['cargoID']
 rows=box(w);assert not any('collect clay payment' in x.lower() for x in rows);step(w,'tap Escape;wait 0.3;quit')
 w='verified-return';start(w,'verified-field-paid');archive(w,'verified-field-paid-returned');after=rd(r/'verified-field-paid-returned')
 assert a==after
 rows=box(w);assert not any('collect clay payment' in x.lower() for x in rows)
 step(w,'tap Escape;wait 0.25;quit')
 (r/'verified-pay.json').write_text(json.dumps({'before':before,'collected':a,'continued':after},indent=2)+'\n')
