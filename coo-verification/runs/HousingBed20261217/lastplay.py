from recheckrooms import *
import sys
def slow(w,button):
 job(w)
 before=held(w)
 rows=brief(w,'first','cook-click make steam condenser')
 assert held(w)==before and 'Confirm' in rows
 rows=brief(w,'outgoing','cook-click Box northeast')
 assert held(w)==before and 'northeast' in rows[-1] and 'Confirm' in rows
 payment(w,key='cook-click '+button)
def checked(w,src):
 check(w,src)
 assert 'Orders' in n.snap(w,'header')[0],n.snap(w,'error')[:1]
 brief(w,'store','tap RightArrow')
 assert 'Orders' in n.snap(w,'storetitle')[0]
 leave(w)
 a=stock(w)
 assert 'Workshop' in a[0],a[:1]
 leave(w)
 for name,tag in [('orders','Orders'),('materials','Workshop')]:
  assert tag in (r/w/(name+'-menu.labels.txt')).read_text().splitlines()[0]
 closebuild(w)
def allchecks():
 slow('finalpoint','make steam condenser')
 picked('finalexit','finalpoint-paid')
 slow('confirm','Confirm')
 tight('finished')
 checked('finishedcheck','finished-paid')
 hand('finalpad')
 visit('finalpadcheck','finalpad-paid')
 job('yardbench','outside-two',True)
 payment('yardbench')
 checked('yardcheck','yardbench-paid')
if __name__=='__main__':allchecks()
