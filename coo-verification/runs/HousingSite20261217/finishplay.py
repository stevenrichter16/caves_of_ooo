from lastplay import *
def tightpointer(w):
 job(w,tight=True)
 old=held(w)
 a=brief(w,'first','cook-click make steam condenser')
 assert 'Confirm' in a
 a=brief(w,'over','cook-click Box west')
 assert held(w)==old and 'Confirm' not in a and 'slot' in a[-1]
 a=brief(w,'unavailable','cook-click make steam condenser')
 assert held(w)==old and 'slot' in a[-1]
 a=brief(w,'to-door','cook-click Box northeast')
 assert held(w)==old and 'Orders' in a[-1] and 'Confirm' in a
 payment(w,key='cook-click Confirm')
def compacttwo(w):
 start(w,'compact-ready');do(w,'wait .15')
 do(w,'tap I;wait .35;tap Tab;wait .2;rep 7 Down;tap Enter')
 a=n.snap(w,'timber')
 k=next(i[0] for i in a if ') make camp box' in i)
 assert 'salvaged timber (x5)' in a
 do(w,'tap '+k.upper()+';wait .33')
 leave(w)
 place(w,0,0,0,1,'camp box','handoff')
 n.step(w,'scene boxes')
 a=reveal(w,'Numpad3','spike')
 idx=a.index('make steam condenser')
 steps=sum(1 for x in a[:idx] if len(x)==1)-1
 rows=brief(w,'preview',f'rep {steps} Down')
 assert 'Box south' in rows
 opts=[s for s in rows if s=='Pack' or s.startswith('Box ')]
 rows=brief(w,'dest',f'rep {opts.index("Box south")} RightArrow')
 assert 'in the camp box (south)' in rows[-1]
 do(w,'tap Enter;wait .23')
 record(w,'worked')
 assert 'SteamCondenserx1' in held(w).split(' box=')[2]
 n.archive(w,'compact-two-result')
 closebuild(w)
if __name__=='__main__':
 tightpointer('doorbox')
 checked('doorcheck','doorbox-paid')
