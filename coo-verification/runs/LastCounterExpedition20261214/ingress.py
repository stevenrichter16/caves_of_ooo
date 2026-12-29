from fight import *
def cast_throw(w,item,direction,steps=1):
 close(w);open_food(w,item);n.cmd(r/'play.py','pick',w,'Throw')
 n.step(w,f'rep {steps} {direction};wait 0.18;tap Enter;wait 0.22')
 if 'input=Throw' in state(w):n.step(w,'tap Enter;wait 0.35')
 log(w)
if __name__=='__main__':
 w='ranged';n.step('plume','quit');start(w,'healthy-east');cast_throw(w,'sleep gas grenade','Numpad7',2)
