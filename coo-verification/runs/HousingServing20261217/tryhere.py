from steps import *
from worktest import inv
prev="../HousingBenchPlan20261217/"
def openplan(w,term='workroom',how='mouse',tag='plan'):
 a=inv(w,term,tag)
 print("ITEM",a[-24:],flush=True)
 if how=='mouse':do(w,'ledger-click b) Try plan here')
 if how=='key': do(w,'tap B')
 if how=='pad':do(w,'pad DpadDown;pad South')
def survey(w,tag,keys=None):
 if keys:do(w,keys)
 a=n.snap(w,tag)
 print(tag, now(w), a[-31:],flush=True)
 return a
if __name__=='__main__':
 w='ten'
 openat(w,prev+'ten-with-plan')
 openplan(w)
 a=survey(w,'proof-half')
