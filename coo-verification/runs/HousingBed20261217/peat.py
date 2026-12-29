from porch import *
from field import read
room.X,room.Y=57,14
def check(w,cmd='wait .05'):
 do(w,cmd+';wait .13;peatlog')
 print((r/w/'clay.txt').read_text().splitlines()[-1],xy(w),room.panels(w),flush=True)
def seed(w):
 openat(w,'../HousingPorch20261217/peat-stocked')
 check(w,'peatkit');print((r/w/'controls.txt').read_text()[:105],flush=True)
 print(held(w)[:289]);rest(w,'equipped')
def take(w):
 room.lift(w,'D','box')
 room.lift(w,'A','still')
 check(w);print(held(w)[:250]);n.archive(w,'load')
def bank(w):
 do(w,'rep 6 S');check(w);print(state(w)[:175]);n.step(w,'scene bank')
if __name__=='__main__':seed('site')
