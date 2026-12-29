from finished import *
def small(w):
 openat(w,'../HousingPlan20261217/final-purchase')
 openplan(w,term='trail',how='pad')
 for i in range(4):
  a=outcome(w,'abcd'[i],None if i==0 else "pad South")
  assert "Door "+['north','east','south','west'][i] in a
 do(w,'pad East')
 a=n.snap(w,'close')
 print('back',a[-10:])
 leave(w);trace(w);closebuild(w)
if __name__=='__main__':
 small('small')
