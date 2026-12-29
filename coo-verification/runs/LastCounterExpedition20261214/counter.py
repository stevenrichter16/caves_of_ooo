from replay import *
def talk(w):
 d=approach(w,'80806');return n.chat(w,d,'envoy')
def choose(w,term,tag):
 rows=n.dialog(w,tag+'-before')
 matches=[i for i,t in enumerate(rows) if term.lower() in t.lower() and i>0 and re.fullmatch('[a-z]',rows[i-1])]
 if term=='Trade': matches=[rows.index('Trade')]
 assert len(matches)==1,(term,rows)
 n.step(w,'tap '+rows[matches[0]-1].upper()+';wait 0.65')
 return n.dialog(w,tag)
def close(w):
 for i in range(5):
  if state(w).startswith('input=Normal'):return
  n.step(w,'tap Escape;wait 0.35')
 assert state(w).startswith('input=Normal'),state(w)[:125]
def quote(w,name):
 talk(w);rows=choose(w,'Trade',name);print(name,rows[:80],flush=True);close(w)
def active(w):
 rows=talk(w)
 if any('something wrong' in t for t in rows):
  choose(w,'something wrong','pitch');choose(w,"I'll see to it",'agreed');close(w);rows=talk(w)
 print('working rows',rows[-23:],flush=True);assert any('About the third retreat' in t for t in rows),rows
 return choose(w,'About the third retreat','status-terms')
def trial(w,src,settle=False):
 start(w,src);quote(w,'before-price')
 rows=active(w);print('payment',rows,flush=True);capture(w,'actual-payment-menu')
 if settle:
  choose(w,'continuity surcharge','receipt');close(w);n.step(w,'tap Period;wait 0.4');n.archive(w,w+'-after-payment');quote(w,'after-price')
 else:close(w);n.archive(w,w+'-no-payment')
 n.step(w,'quit')
if __name__=='__main__':trial(*sys.argv[1:3],settle='pay' in sys.argv[3:])
