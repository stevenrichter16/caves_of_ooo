from fieldcheck import *
from peat import capturetext
def facts(path):
 a=read(r/path);f=a['field_ref'];p=a['pid'];stock={i:(f(b,'Available'),f(b,'Capacity'),f(b,'LastTick')) for k,(i,bp,b) in a['entries'].items() if i in ('2383','2384','2385','2386','2396','2397','2398','2399','2400','2401','2402','2403') and f(b,'Available')!=None}
 stuff=sorted((i,bp,f(b,'StackCount') or 1) for k,(i,bp,b) in a['entries'].items() if f(b,'InInventory')==p and bp in ('Scraper','VentScale','AcidCrust'))
 result=(a['metadata']['Turn'],a['cells'][p],stock,stuff);print(path,result,flush=True);return result
def menu(w,label,term=''):
 pack(w);select(w,'scraper');actions=itemopts(w);print(w,label,actions,flush=True)
 if term:choose(w,term)
 capturetext(w,label);return [t for t in actions if t.startswith('scrape')]
def compare(w,bag):
 start(w,'spent')
 try:
  base=facts('spent')
  if bag:
   opts=menu(w,'deposits');assert len(opts)==2 and '(NE)' in opts[0] and '(SE)' in opts[1] and 'unavailable' in opts[1]
   n.step(w,'tap Down;wait 0.15');capturetext(w,'reason');game(w);n.archive(w,w+'-back');assert facts(w+'-back')==base
   menu(w,'take','hot ash');n.step(w,'tap Enter;wait 0.29')
  else:
   rows=n.cm(w,'Numpad9','inspect');row(w,rows,'scrape vent','ash');n.pick(w,rows,'scrape vent')
  game(w);log(w);capturetext(w,'paid');n.archive(w,w+'-after')
  result=facts(w+'-after');assert result==facts('oldpaid') and result[0]==2630
 finally:n.step(w,'quit')
 f=w+'-fresh';start(f,w+'-after')
 try:
  n.archive(f,f+'-kept');assert facts(f+'-kept')==result
  if bag:
   n.step(f,'tap A;wait 0.27');rows=n.cm(f,'D','east');assert not any('scrape ' in l for l in rows);game(f)
   opts=menu(f,'further');assert len(opts)==2 and '1N 2E' in opts[0] and '1S 2E' in opts[1]
   n.step(f,'tap Enter;wait 0.29');game(f);n.archive(f,f+'-two');t,xy,stock,out=facts(f+'-two');assert (t,xy)==(2650,(46,6)) and stock['2385'][0]==1 and stock['2383'][0]==0 and ('2755','VentScale',7) in out
 finally:n.step(f,'quit')
def pools(w):
 start(w,'between')
 try:
  n.step(w,'rep 10 S;rep 3 D;wait 0.33');log(w);n.archive(w,w+'-bank');t,xy,stock,out=facts(w+'-bank');assert xy==(50,16)
  opts=menu(w,'pools');assert len(opts)==2 and all('acid crust' in t for t in opts)
  print('second',opts[1]);n.step(w,'tap Down;wait 0.18');capturetext(w,'second');n.step(w,'tap Enter;wait 0.28');game(w);log(w);n.archive(w,w+'-after')
  result=facts(w+'-after');assert result[0]==t+10 and any(a[1]=='AcidCrust' and a[2]==1 for a in result[-1])
  anchor='2400' if 'mire' in opts[1] else '2396';assert set(result[2])-set(stock)=={anchor}
 finally:n.step(w,'quit')
 f=w+'-fresh';start(f,w+'-after')
 try:
  n.archive(f,f+'-kept');assert facts(f+'-kept')==result
 finally:n.step(f,'quit')
if __name__=='__main__':
 compare('ground',False);compare('pack',True);pools('water')
