from coalsfood import *
old='../FireCookRows20261215/earlier-near'
new='../VentCamp20261215/east-built'
cue='Cooking needs no flame here.'
def initial(w,src=old,d='Numpad9',step='world'):
 before=check(src);start(w,src)
 try:
  home=src==old;rows=look(w,d,'fire')
  t=capturetext(w,'state');assert (cue in t)==home and 'Flame remaining:' in t
  n.pick(w,rows,'examine');t=capturetext(w,'examine');print('EXAMINE',t[:351],flush=True);assert (cue in t)==home;game(w)
  if src==new:assert not any('cook [' in t or 'cook >>' in t for t in rows)
  if home:
   assert 'cook >>' in rows and 'Flame remaining: 0 turns' in t
   if step=='pack':
    pack(w);select(w,'hearthbulb');opts=itemopts(w);print('PACK',opts,flush=True)
    cmd=next(a for a in opts if a.lower().startswith('cook'))
    choose(w,cmd);capture(w,'held');n.step(w,'tap Enter;wait 0.34')
   else:
    rows=look(w,d,'menu');n.pick(w,rows,'cook >>');options=n.snap(w,'recipes');n.pick(w,options,'hearthbulb')
   watch(w);game(w)
  n.archive(w,w+'-seen');after=check(w+'-seen')
  if home:assert after[0]==before[0]+10 and any(bp=='RoastedHearthbulb' for _,bp,c in after[2])
  else:assert after==before
 finally:n.step(w,'quit')
def returntrip(w,src):
 start(w,src)
 try:
  rows=look(w,'Numpad9','available');assert 'cook [lake perch x2]' in rows and cue in ' '.join(rows)
  game(w);n.archive(w,w+'-returned');assert check(src)==check(w+'-returned')
 finally:n.step(w,'quit')
if __name__=='__main__':
 initial('service')
 returntrip('again','service-seen')
 initial('food',step='pack')
 initial('unlit',new,'D')
 initial('hearth',hearth,'D')
