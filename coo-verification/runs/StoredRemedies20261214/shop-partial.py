from baseline import *
w='key-farmer-small-purse'
def labels(name):return n.snap(w,name)
def quote(name):
 n.step(w,'rep 22 Up;wait .1')
 a=labels('list');j=a.index('Sell from your pack');i=a.index('Drams',j)+1
 titles=[]
 while i+2<len(a) and a[i+1].startswith('×'):
  titles.append(a[i]);i+=3
 d=titles.index(name)
 if d:n.step(w,f'rep {d} Down')
 n.step(w,'tap Enter;wait .2');q=labels('offer-'+name.replace(' ','-'));print(name,' '.join(q[-13:]),flush=True);return q
start(w,'shopper-at-sill-farmer')
try:
 d=approach(w,'52942');m=n.cm(w,d,'tile');n.pick(w,m,'everything here');m=labels('occupants');n.pick(w,m,'Ostrel');m=labels('farmer');n.pick(w,m,'chat');n.step(w,'wait 1.2');m=n.dialog(w,'choices');n.pick(w,m,'Trade');n.step(w,'wait .25;tap Tab;wait .2')
 for name in ['antidote','poison tonic','sleep gas grenade','oak haft','willow haft','steel blade','healing tonic','hatchet','dagger','spear']:
  quote(name);n.step(w,'tap Y;wait .22')
 q=quote('fire tonic');capture(w,'whole-stack-quote')
 n.step(w,'tap Y;wait .25');m=labels('after-refusal');print('REFUSAL',m[-12:],flush=True)
 game(w);n.archive(w,'farmer-after-stack-refusal')
finally:n.step(w,'quit')
