from cutcheck import *
def second(w,src):
 start(w,src)
 try:
  assert check(src)[4]==[('15341','Hatchet',1),('15344','SalvagedTimber',2)]
  feed(w,'W','salvaged timber')
  end=snap(w,'second');assert end[0]==3650 and end[4][0][3]==20 and ('15344','SalvagedTimber',1) in end[5]
  look(w,'W','burn');capture(w,'two-lengths')
 finally:n.step(w,'quit')
def onreturn(w,src):
 start(w,src)
 try:
  rows=look(w,'W','camp-once-more');assert 'Fuel: 20 / 30' in rows and 'Flame remaining: 0 turns' in rows
  capture(w,'still-twenty');assert snap(w,'revisited')==sample(src)
  assert check(w+'-revisited')==check(src)
 finally:n.step(w,'quit')
if __name__=='__main__':second('next-length','beam-fire-paid');onreturn('next-visit','next-length-second')
